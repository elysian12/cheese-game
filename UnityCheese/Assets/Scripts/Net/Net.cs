using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Fusion;
using Fusion.Photon.Realtime;
using Fusion.Sockets;
using UnityEngine;

/// The connection to a room of friends: open one, join one, come back after a lost connection, leave. Nothing of this exists, and nothing goes over the network, until the player asks for a room.
[DefaultExecutionOrder(-200)]
public partial class Net : MonoBehaviour
{
    public enum Phase { Off, Connecting, In, Back }                                         // Back: the connection was lost and is being looked for
    public static Net It { get; private set; }
    public static Phase Now { get; private set; }
    public static string Code { get; private set; } = "";
    public static bool In => Now is Phase.In or Phase.Back;
    /// Only games that ride alike may meet: count this up whenever levels, physics or messages change.
    public const string Version = "15";
    const float Retry = 25;                                                                  // seconds the game keeps looking for a lost room

    /// Why it did not work, in the player's words, and in one word for the statistics.
    public struct Trouble { public string title, words, why, code; public bool quick; }      // code: "Try again" joins this room; quick: "Try again" searches again
    public const string Ended = "The host has ended the ride.";
    public static event Action Changed; public static event Action<Trouble> Failed; public static event Action<string> Said;

    /// Test builds show the entry whatever Firebase says. In a store build this is always false.
    public static bool open = AdBuild.Test;
    /// The entry in the menu: there is something behind it.
    public static bool Offered => RoomsOffered || QuickOffered;
    public static bool RoomsOffered => (RemoteConfigService.Now.online || open) && RemoteConfigService.Now.rooms;

    NetworkRunner runner; CancellationTokenSource stop; int attempt, wanted = Room.Most, level; bool leaving, race, chaos; float orphan;
    readonly Dictionary<Link, string> known = new(); float quiet;             // names; until when nobody is announced: after coming back, the others have not come or gone
    public NetworkRunner Runner => runner;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Clear() { It = null; Now = Phase.Off; Code = ""; Changed = null; Failed = null; Said = null; open = AdBuild.Test; Link.All.Clear(); Forget(); }
    public static Net Get() { if (!It) { It = new GameObject("Net").AddComponent<Net>(); DontDestroyOnLoad(It.gameObject); } return It; }

    bool background; void Set(Phase p) { if (Now == Phase.Off && p != Phase.Off) background = Application.runInBackground; Now = p; bool on = p != Phase.Off; AdPlacementManager.Multiplayer = on; if (!Application.isMobilePlatform) Application.runInBackground = on || background; CrashReports.Around(); Changed?.Invoke(); }

    // ---------- in and out ----------
    public async void Create(int seats, int firstLevel)
    {
        if (Now != Phase.Off) return; int me = ++attempt; leaving = false; Public = race = chaos = false; wanted = Mathf.Clamp(seats, 2, Mathf.Min(Room.Most, RemoteConfigService.Now.seats)); level = firstLevel; Set(Phase.Connecting);
        string region; try { region = await Nearest(); } catch (Exception e) { Debug.Log("NET no regions: " + e.GetType().Name); if (me == attempt) Fail(Explain(ShutdownReason.PhotonCloudTimeout, false, true), false); return; }
        for (int i = 0; i < 3 && me == attempt; i++)
        {
            Code = RoomCode.Make(region); var r = await Connect(Code, true); if (me != attempt) return; if (r != ShutdownReason.Ok) { Fail(Explain(r, false, true), false); return; }
            if (runner.SessionInfo.PlayerCount <= 1) { Set(Phase.In); AnalyticsService.Log("room_created", ("seats", wanted)); return; }                        // else: the code was already somebody's, one in thirty million
        }
        if (me == attempt) Fail(Explain(ShutdownReason.Error, false, true), false);
    }

    public async void Join(string code)
    {
        if (Now != Phase.Off) return; int me = ++attempt; leaving = false; Public = race = chaos = false; Code = code; if (RoomCode.Region(code) == null) { Fail(Explain(ShutdownReason.GameNotFound, true), true); return; }
        Set(Phase.Connecting); var r = await Connect(code, false); if (me != attempt) return; if (r != ShutdownReason.Ok) { Fail(Explain(r, true), true); return; }
        Set(Phase.In); AnalyticsService.Log("room_joined", ("players", runner.SessionInfo.PlayerCount));
    }

    /// Always works, whatever is going on.
    public void Leave() { if (Searching) AnalyticsService.Log("quick_match_cancelled", ("seconds", (int)Searched)); attempt++; leaving = true; Drop(); Out(); known.Clear(); Code = ""; ridden = 0; Lay(); if (Now != Phase.Off) Set(Phase.Off); }

    void Fail(Trouble t, bool joining) { if (t.why is "setup" or "server_full" or "version") CrashReports.Odd("multiplayer: " + t.why); if (Public) t.quick = true; else if (Now == Phase.Back) t.code = Code; if (Searching) { AnalyticsService.Log("quick_match_failed", ("reason", t.why)); if (t.why == "timeout") t.words = "The search did not get through. Check your connection and try again."; } Out(); ridden = 0; known.Clear(); Drop(); Code = ""; Lay(); Set(Phase.Off); if (joining) AnalyticsService.Log("room_join_failed", ("reason", t.why)); Failed?.Invoke(t); }

    void Drop() { stop?.Cancel(); stop = null; Link.rider = null; if (runner) { var r = runner; runner = null; if (r.IsRunning || r.State == NetworkRunner.States.Starting) _ = r.Shutdown(); else Destroy(r.gameObject); } }

    static string nearest; static int trip;
    static async Task<string> Nearest()
    {
        if (nearest != null) return nearest; var all = await NetworkRunner.GetAvailableRegions(cancellationToken: new CancellationTokenSource(10000).Token);
        var best = all.Where(r => RoomCode.Knows(r.RegionCode)).OrderBy(r => r.RegionPing <= 0 ? 9999 : r.RegionPing).First(); trip = Mathf.Max(0, best.RegionPing); return nearest = best.RegionCode;
    }

    /// Without a code: any open room of quick match in this region, or a new one.
    async Task<ShutdownReason> Connect(string code, bool create, string region = null)
    {
        Drop(); var mine = stop = new CancellationTokenSource(); var go = new GameObject("Photon"); DontDestroyOnLoad(go); var r = runner = go.AddComponent<NetworkRunner>(); r.ProvideInput = false;
        r.AddCallbacks(new NetworkDelegates { OnShutdown = (x, why) => { if (x == runner) Lost(why); } });
        var app = PhotonAppSettings.Global.AppSettings.GetCopy(); app.FixedRegion = region ?? RoomCode.Region(code); app.AppVersion = Version;
        var c = NetworkProjectConfig.Global; c.AllowMasterClientReassignRequest = true; c.MasterClientRequestReassignThreshold = 5; c.Simulation.TickRateSelection = new TickRate.Selection { Client = 32, ClientSendInterval = 1, ServerTickInterval = 1, ServerSendInterval = 1 };          // positions leave 32 times a second instead of 16: riders are seen 60 ms earlier
        mine.CancelAfter(20000);
        try
        {
            var done = await r.StartGame(new StartGameArgs { GameMode = GameMode.Shared, SessionName = code, SessionNameGenerator = () => RoomCode.Make(region), PlayerCount = wanted, EnableClientSessionCreation = create, IsVisible = Public && !Riding, SessionProperties = Public ? Mark : null, MatchmakingMode = Photon.Realtime.MatchmakingMode.FillRoom, CustomPhotonAppSettings = app, Config = c, StartGameCancellationToken = mine.Token });
            if (!done.Ok) { Debug.Log($"NET no: {done.ShutdownReason}"); return done.ShutdownReason == ShutdownReason.OperationCanceled ? ShutdownReason.OperationTimeout : done.ShutdownReason; }
            if (r != runner) return ShutdownReason.OperationCanceled;
            mine.CancelAfter(-1); orphan = 0; Public |= r.SessionInfo.Properties?.ContainsKey(Kind) ?? false; r.Spawn(Resources.Load<GameObject>("Net/Link"), flags: NetworkSpawnFlags.SharedModeStateAuthLocalPlayer | NetworkSpawnFlags.DontDestroyOnLoad); return ShutdownReason.Ok;
        }
        catch (Exception e) { Debug.Log("NET no: " + e.GetType().Name); return ShutdownReason.PhotonCloudTimeout; }
    }

    // ---------- the connection breaks ----------
    void Lost(ShutdownReason why)
    {
        if (leaving || Now != Phase.In) return; Debug.Log("NET lost: " + why); AnalyticsService.Log("player_disconnected", ("reason", Explain(why, false).why), ("where", Riding ? "ride" : "lobby")); StartCoroutine(Search());
    }

    IEnumerator Search()
    {
        int me = ++attempt; string code = Code; Set(Phase.Back); float until = Time.realtimeSinceStartup + Retry; var last = ShutdownReason.PhotonCloudTimeout;
        while (Time.realtimeSinceStartup < until)
        {
            var t = Connect(code, true); while (!t.IsCompleted) yield return null; if (me != attempt) yield break; last = t.Result;                       // may open the room again if everybody was thrown out of it
            if (last == ShutdownReason.Ok) { Debug.Log("NET back"); Set(Phase.In); quiet = Time.realtimeSinceStartup + 1.5f; Said?.Invoke("You're back!"); yield break; }
            yield return new WaitForSecondsRealtime(1.5f); if (me != attempt) yield break;                                                                  // full: the room still keeps the old seat for a few seconds
        }
        Fail(Explain(last, false), false);
    }

    /// Called by the own link as soon as it stands in the room, at first and after every return.
    public void Joined(Link l) { if (Riding && rider) Link.Take(rider, decks); if (ridden != 0 && Riding) l.Loaded = ridden; if (Riding && done > 0) l.Finish = done; }

    void Update()
    {
        Tock(); Hunt(); if (Now != Phase.In || !runner || !runner.IsRunning) return;
        // the host's game brings the room object, and brings it again if it ever got lost
        if (!Room.It && runner.IsSharedModeMasterClient) { orphan += Time.unscaledDeltaTime; if (orphan > (Link.All.Count > 1 ? 1.5f : 0)) { orphan = -5; int seats = Mathf.Clamp(runner.SessionInfo.MaxPlayers, 2, Room.Most); runner.Spawn(Resources.Load<GameObject>("Net/Room"), flags: NetworkSpawnFlags.SharedModeStateAuthMasterClient | NetworkSpawnFlags.DontDestroyOnLoad, onBeforeSpawned: (_, o) => { var x = o.GetComponent<Room>(); x.Seats = (byte)seats; x.Race = Public || race; x.Chaos = x.Race && chaos; Restore(x); }); } } else if (Room.It) orphan = 0;
        if (Room.It) { level = Room.It.Level; wanted = Room.It.Seats; race = Room.It.Race; chaos = Room.It.Chaos; }
        // The host's phone is in a pocket, or its game has not shown itself at all, not even with a room: somebody else keeps the room going. Photon agrees only once nothing has come from the host for 5 seconds.
        var h = Link.Of(runner.GetMasterClient()); bool led = runner.IsSharedModeMasterClient || Room.It && Room.It.Mine; mute = led || h ? 0 : mute + Mathf.Min(Time.unscaledDeltaTime, .5f);
        if (!led && (h ? h.Silent > 6 : mute > 6) && Time.unscaledTime > ask) { ask = Time.unscaledTime + 3; runner.RequestMasterClientReassign(); }
        foreach (var l in Link.All) if (l != Link.Mine && !known.ContainsKey(l) && l.Name != "Rider") { known[l] = l.Name; if (Time.realtimeSinceStartup > quiet) Said?.Invoke($"{l.Name} is here"); }
        foreach (var k in known.Keys.Where(k => !k).ToArray()) { if (Time.realtimeSinceStartup > quiet) Said?.Invoke($"{known[k]} left"); known.Remove(k); }
        Follow();
    }
    float ask, mute;

    static Trouble Explain(ShutdownReason r, bool joining, bool opening = false)
    {
        Trouble T(string title, string words, string why) => new() { title = title, words = words, why = why };
        return r switch
        {
            ShutdownReason.GameNotFound => T("No such room", "Check the code with your friend. A room closes when everybody has left.", "invalid_code"), ShutdownReason.GameIsFull => T("The room is full", "Every seat is taken. Ask your friend to open a bigger room.", "room_full"), ShutdownReason.GameClosed => T("The room is closed", "Nobody can join it any more.", "room_closed"),
            ShutdownReason.MaxCcuReached => T("Too many riders", "The servers are full right now. Try again in a few minutes.", "server_full"), ShutdownReason.IncompatibleConfiguration => T("Different versions", "You and your friend need the same version of the game.", "version"),
            ShutdownReason.InvalidAuthentication or ShutdownReason.CustomAuthenticationFailed or ShutdownReason.InvalidRegion => T("Not available", "Playing together does not work at the moment. The rest of the game does.", "setup"),
            _ => Application.internetReachability == NetworkReachability.NotReachable ? T("No internet", "Playing together needs a connection. Everything else works without one.", "offline") : joining ? T("Could not connect", "The room did not answer. Check your connection and try again.", "timeout") : opening ? T("Could not connect", "The room could not be opened. Check your connection and try again.", "timeout") : T("Connection lost", "The room could not be reached any more. Check your connection and try again.", "timeout")
        };
    }
}
