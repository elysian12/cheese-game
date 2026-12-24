using System;
using System.Collections.Generic;
using System.Linq;
using Fusion;
using UnityEngine;

/// Quick match: finds an open room with strangers in it, or opens one and waits. What the searching page shows is here.
public partial class Net
{
    public enum Line { Unknown, Good, Fair, Poor }
    /// A room found by quick match, not one of friends. Names in it are made up by the game.
    public static bool Public { get; private set; }
    /// Looking for others: from the press until a race is about to start.
    public static bool Searching { get; private set; }
    /// Seconds since the search began; riders found so far, this one included; milliseconds to the servers, 0 unknown.
    public static float Searched { get; private set; }
    public static int Found => Mathf.Max(Link.All.Count, Searching ? 1 : 0);
    public static int Trip { get; private set; }
    public static Line Quality => Trip <= 0 ? Line.Unknown : Trip < 120 ? Line.Good : Trip < 220 ? Line.Fair : Line.Poor;
    /// Seconds until the race starts with those who are there, -1 while there are too few.
    public static float StartsIn { get; private set; } = -1;
    /// The search has gone on for long without finding anybody. The page offers to go on or to play alone.
    public static event Action Nobody;

    /// Shown in the menu of this build? Store builds follow Firebase: multiplayer, quick match and racing all have to be on.
    public static bool QuickOffered => open || RemoteConfigService.Now.online && RemoteConfigService.Now.quick && RemoteConfigService.Now.racing;
    public static bool RaceOffered => open || RemoteConfigService.Now.online && RemoteConfigService.Now.racing;

    public static bool ChaosOffered => open || RaceOffered && RemoteConfigService.Now is { chaos: true, powers: true } c && (c.slippery || c.wind || c.shield || c.turbo);
    public static bool ChaosQuick => open || QuickOffered && ChaosOffered && RemoteConfigService.Now.chaosQuick;

    /// What the ride under way or being prepared is, in one word for the statistics.
    public static string Mode => !It || !(Room.It ? (bool)Room.It.Race : It.race) ? "ride" : (Room.It ? (bool)Room.It.Chaos : It.chaos) ? "chaos" : "classic";
    /// What this player would like in a quick match: 0 either, 1 classic, 2 chaos. Kept on the device.
    public static byte Wish { get => wish ??= (byte)Mathf.Clamp(PlayerPrefs.GetInt(Liked, 0), 0, 2); set { wish = value > 2 ? (byte)0 : value; PlayerPrefs.SetInt(Liked, wish.Value); PlayerPrefs.Save(); } }
    static byte? wish; const string Liked = "net.wish";
    /// Riders who are ready and would like the one or the other. Everybody counts the same, so all pages say the same.
    public static (int classic, int chaos) Wishes { get { int a = 0, b = 0; foreach (var l in Link.All) if (l.Object && l.Ready && !l.Away) { if (l.Wish == 1) a++; else if (l.Wish == 2) b++; } return (a, b); } }
    /// With powers? What more riders want; roll, 0 to 1, when it is even.
    public static bool Decide(int classic, int chaos, float roll) => classic == chaos ? roll < .5f : chaos > classic;

    /// For tests: only games with the same word here find one another. Seconds alone until Nobody, and until another room is tried (up to six more by chance).
    public static string pool = ""; public static float lonelyAfter = 30, hopAfter = 3;                                   // hop: in a model of four who press together, one is left over in 24 of 100 cases instead of 36 with 8 seconds
    /// Seconds with others in a room and still no race, without a room that works, connecting, and in a level without "Go!": then something is broken, and the search goes on elsewhere. The first is longer than any countdown.
    public static float patience = 40; const float NoRoom = 10, NoLine = 60, NoGo = 45;
    /// How often that has happened. For the measurements.
    public static int restarts;
    const string Kind = "match"; const float Short = 8, Long = 15; const int Easy = 3;
    static Dictionary<string, SessionProperty> Mark => new() { [Kind] = Version + pool };

    float lonely, hop, missed, nextShow, stuck, limbo, waits; Phase stage; double startAt, startLast; int startSeen, rolled;

    static void Forget() { Lay(); wish = null; Nobody = null; Trip = 0; Searched = 0; pool = ""; lonelyAfter = 30; hopAfter = 3; patience = 40; restarts = 0; }
    static void Lay() { Public = Searching = false; StartsIn = -1; }

    /// Also from a room of quick match: in its lobby this player is ready again, otherwise the search begins anew.
    public void Quick()
    {
        if (Now != Phase.Off && !Public || Searching) return; bool stay = Now == Phase.In && !Riding && Room.It && Room.It.State == RoomState.Lobby; if (Now != Phase.Off && !stay) Leave();
        Public = Searching = true; Searched = lonely = missed = stuck = limbo = 0; StartsIn = -1; hop = Soon; AnalyticsService.Log("quick_match_started"); if (stay) { Changed?.Invoke(); return; }
        level = Roll(-1); RiderName.Another(); Find();
    }

    /// After Nobody: keep looking.
    public void KeepLooking() => lonely = 0;

    float Soon => hopAfter + UnityEngine.Random.Range(0, 6f);
    /// The first levels only: rolling, small jumps, bends. Somebody who has just installed the game can finish them, whatever the others have unlocked.
    static int Roll(int but) { int i; do i = UnityEngine.Random.Range(0, Easy); while (i == but); return i; }

    /// to: the room to meet in again, if there is one.
    async void Find(string to = null)
    {
        int me = ++attempt; leaving = false; StartsIn = -1; race = true; chaos = false; ridden = rolled = 0; missed = stuck = limbo = 0; startAt = startLast = 0; startSeen = 0; known.Clear(); wanted = Mathf.Clamp(RemoteConfigService.Now.seats, 2, Room.Most); Set(Phase.Connecting);
        string region; try { region = await Nearest(); } catch (Exception e) { Debug.Log("NET no regions: " + e.GetType().Name); if (me == attempt) Fail(Explain(ShutdownReason.PhotonCloudTimeout, false, true), false); return; }
        if (me != attempt) return; if (Trip == 0) Trip = trip; var r = ShutdownReason.Ok;
        for (int i = 0; i < 2; i++) { r = await Connect(i == 0 ? to : null, true, region); if (me != attempt) return; if (r == ShutdownReason.Ok || r == ShutdownReason.MaxCcuReached || Application.internetReachability == NetworkReachability.NotReachable) break; }
        if (r != ShutdownReason.Ok) { Fail(Explain(r, false, true), false); return; }
        if (to != null && runner.SessionInfo.Name == to && runner.SessionInfo.Properties?.ContainsKey(Kind) != true) { Find(); return; }          // by a rare chance a room of friends: none of our business
        Code = runner.SessionInfo.Name; hop = Soon + (to != null ? 8 : 0); Set(Phase.In);
    }

    /// Every frame, connected or not.
    void Hunt()
    {
        if (!Public) return; float dt = Time.unscaledDeltaTime; if (Searching) Searched += dt; if (Link.Mine && Link.Mine.Ping > 0) Trip = Link.Mine.Ping;
        if (Searching && Riding) { Searching = false; AnalyticsService.Log("quick_match_found", ("seconds", (int)Searched), ("players", Link.All.Count), ("mode", Mode)); if (ChaosQuick) AnalyticsService.Log("race_mode_selected", ("mode", Wish == 1 ? "classic" : Wish == 2 ? "chaos" : "either"), ("where", "quick")); }
        var room = Room.It; bool there = Now == Phase.In && runner && runner.IsRunning && room && Link.Mine, lobby = there && !Riding && room.State == RoomState.Lobby; int ready = 0;
        if (there) { byte w = ChaosQuick ? Wish : (byte)0; if (Link.Mine.Wish != w) Link.Mine.Wish = w; }
        if (lobby)
        {
            if (Searching && !Curtain.Busy && !Link.Mine.Ready) Link.Mine.Ready = true;
            foreach (var l in Link.All) if (l != Link.Mine && l.Name == Link.Mine.Name && l.Object.StateAuthority.PlayerId < Link.Mine.Object.StateAuthority.PlayerId) { Link.Mine.Call(RiderName.Another()); break; }          // the same name twice: whoever came later takes another
            ready = Link.All.Count(l => l.Ready && !l.Away);
        }
        if (there && room.Mine) Host(room, lobby, ready);
        StartsIn = lobby && ready >= 2 && room.Closes > 0 ? Mathf.Clamp((float)(room.Closes * (double)runner.DeltaTime - Server), 0, Long) : -1;

        // Nobody waits for ever, whatever has gone wrong. dt is bounded: a phone that has slept has not waited.
        float tick = Mathf.Min(dt, .5f); waits = Riding && !going ? waits + tick : 0; if (waits > NoGo) { waits = 0; Broken("level"); Quick(); return; }
        if (!Searching) return; if (stage != Now) { stage = Now; stuck = limbo = 0; }
        stuck = lobby && Link.All.Count < 2 ? 0 : stuck + tick; limbo = Now == Phase.In && !there ? limbo + tick : 0;
        if (limbo > NoRoom || stuck > (Now == Phase.In ? patience : NoLine)) { Broken(limbo > NoRoom ? "room" : Now == Phase.In ? "start" : "line"); Find(Now == Phase.In && RoomCode.Region(Code) != null ? RoomCode.After(Code) : null); return; }

        if (ready >= 2) { lonely = 0; hop = Soon; } else if ((lonely += dt) > lonelyAfter) { lonely = 0; Nobody?.Invoke(); }
        if (!there) return;
        // Two who pressed at the same moment can each sit in a room of their own. Whoever is alone gives the room up now and then and searches again; the waits are drawn by chance, so the two do not miss each other for long, and nobody moves any more once two are together.
        if (lobby && ready < 2 && (hop -= dt) < (runner.SessionInfo.PlayerCount > 1 ? -4 : 0)) { Find(); return; }                          // -4: somebody is just coming in
        bool taken = room.State == RoomState.Loading && room.Seat(runner.LocalPlayer) is var s && s >= 0 && (room.Riders & 1 << s) != 0;
        missed = lobby || taken ? 0 : missed + dt; if (missed > 1) Find();                                // came in while the others were starting, or was away until they had gone
    }

    static void Broken(string what) { restarts++; Debug.Log($"NET stuck ({what}), looking again"); AnalyticsService.Log("quick_match_retried", ("reason", "stuck_" + what)); CrashReports.Odd("quick match stuck: " + what); }

    /// Only in the host's game: the countdown, and whether strangers can still find the room.
    void Host(Room room, bool lobby, int ready)
    {
        // Hidden, not closed: a closed room would also refuse a racer who comes back after a lost connection. It can be found again when all are back in its lobby and the host wants another race.
        bool show = lobby && Link.Mine.Ready && (StartsIn < 0 || StartsIn > 1.5f);
        if (runner.SessionInfo.IsVisible != show && Time.unscaledTime > nextShow) { nextShow = Time.unscaledTime + 1; runner.SessionInfo.IsVisible = show; }
        if (!lobby) { startAt = 0; startSeen = 0; return; }
        if (room.Ride > rolled) { rolled = room.Ride; room.Choose(Roll(room.Level)); }
        double now = Server, step = runner.DeltaTime; if (startSeen == 0 && ready >= 2 && room.Closes * step > now) { startAt = startLast = room.Closes * step; startSeen = ready; }          // the host has changed: the countdown goes on
        // In the last moments the kind of race is settled and told, so nothing is put off any more: only a full room starts sooner, and with one rider nothing starts.
        bool Near() => startAt > 0 && startAt - now < Told; if (!Near() || ready < 2 || ready >= room.Seats) Plan(ready, room.Seats, now, ref startAt, ref startLast, ref startSeen);
        var lean = room.Lean; if (!Near() || lean < Lean.SureClassic || !ChaosQuick) { var (a, b) = Wishes; lean = Leaning(a, b, ChaosQuick, Near(), UnityEngine.Random.value); } if (room.Lean != lean) room.Lean = lean;
        int tick = (int)Math.Round(startAt / step); if (room.Closes != tick) room.Closes = tick;
        if (startAt > 0 && now >= startAt && room.CanStart) { room.Compete(true, lean == Lean.SureChaos); room.Begin(); }
    }

    const float Told = 1.5f;                                                                 // seconds before the start in which the kind of race is settled
    /// What the host's game may announce. offered: this game has Cheese Chaos in quick match at all; near: now it is settled.
    public static Lean Leaning(int classic, int chaos, bool offered, bool near, float roll) => !offered ? Lean.SureClassic : near ? Decide(classic, chaos, roll) ? Lean.SureChaos : Lean.SureClassic : classic == chaos ? Lean.Even : chaos > classic ? Lean.Chaos : Lean.Classic;

    /// When to start, in seconds of the server, 0: not yet. Two ready riders wait a little for a third, a third gives a fourth a chance, a full room does not wait.
    public static void Plan(int ready, int seats, double now, ref double at, ref double last, ref int seen)
    {
        if (ready < 2) { at = 0; seen = 0; }
        else if (ready >= seats) { at = at == 0 ? now : Math.Min(at, now); seen = ready; }
        else if (at == 0) { at = now + Short; last = now + Long; seen = ready; }
        else if (seen == 2 && ready > 2) { at = Math.Min(now + Short, last); seen = ready; }
    }
}
