using System.Collections;
using System.Linq;
using Fusion;
using UnityEngine;

/// The shared ride: everybody loads the same level, "Go!" comes at the same moment, and all that moves runs on one clock. Each game works out its own rider exactly as in a ride alone; the others are shown as they report themselves.
public partial class Net
{
    /// This game is in a level together with others.
    public static bool Riding { get; private set; }
    /// Seconds since "Go!", for everybody the same. Negative before it.
    public static float Clock { get; private set; }
    /// Steps of the clock that were too big to be smoothed, and the greatest difference that was. For the measurements.
    public static int snaps; public static float drift;
    int ridden; float done; LevelFlow flow; CheeseRider rider, model; Moving[] decks = System.Array.Empty<Moving>(); bool started, going; int go; Coroutine counting;
    public int Ridden => ridden;

    /// Where a sliding deck is, measured from its middle.
    public static Vector3 Slide(int deck, float time) => It && deck >= 0 && deck < It.decks.Length ? ((SlidingDeck)It.decks[deck]).Offset(time) : Vector3.zero;

    /// Called by the level when it is ready.
    public void Enter(LevelFlow f)
    {
        flow = f; rider = f.rider; done = 0; going = false; snaps = 0; drift = 0; rider.hold = true; rider.Happened += Mine;
        rider.fair = true; rider.settings = rider.presets.FirstOrDefault(p => p.name == "Ride_Balanced") ?? rider.settings;                                        // the same ride for everybody, no help for some
        decks = FindObjectsByType<SlidingDeck>().OrderBy(d => d.Home.z).ThenBy(d => d.Home.x).ToArray<Moving>(); foreach (var l in Link.All) l.Forget();
        var box = new GameObject("Others"); box.SetActive(false); model = Instantiate(rider, box.transform); model.name = "Other rider"; Bare(model);
        int seat = Room.It ? Mathf.Max(0, Room.It.Seat(runner.LocalPlayer)) : 0; rider.Place(new Vector3((seat - 1.5f) * .95f, 0, 0)); Cosmetics.Dress(rider); Link.Take(rider, decks); if (Link.Mine) { Link.Mine.Finish = 0; Link.Mine.Flags = 0; Link.Mine.Ready = false; Link.Mine.Loaded = ridden; }
        counting = StartCoroutine(Countdown());
    }

    /// What only the player's own rider needs.
    static void Bare(CheeseRider r)
    {
        r.enabled = false; r.puppet = true; r.GetComponent<CharacterController>().enabled = false;
        foreach (var c in r.GetComponentsInChildren<MonoBehaviour>(true)) if (c is KeyboardInput or TouchInput or Haptics or Coach or AutoPlay) DestroyImmediate(c);
        r.gameObject.AddComponent<Puppet>().rider = r;
    }

    IEnumerator Countdown()
    {
        var hud = Ui.It ? Ui.It.hud : null; int said = 4;
        while (Curtain.Busy) yield return null; bool told = false; while (!Room.It || Room.It.State == RoomState.Loading) { if (!told && Ui.It) { told = true; Ui.It.rooms.Say("Waiting for the others...", true); } yield return null; } if (told) Ui.It.rooms.Hush();
        while (Clock < 0) { int n = Mathf.CeilToInt(-Clock / .55f); if (n < said && n is >= 1 and <= 3) { said = n; Sound.Play(Cue.Count); hud?.Count(n); } yield return null; }
        going = true; rider.clock = Clock; rider.hold = false; Sound.Play(Cue.Go); hud?.Count(0); Debug.Log($"NET go at {System.DateTime.UtcNow:HH:mm:ss.fff}, clock {Clock:0.000}");
        AnalyticsService.Log("multiplayer_session_started", ("level", flow.level.number), ("players", Link.All.Count));
    }

    readonly System.Collections.Generic.List<(double at, double ahead, float trip)> ticks = new(); readonly System.Collections.Generic.List<float> trips = new(); int heard; NetworkRunner heardFrom;
    /// The server's time in seconds, the same moment for everybody. Photon's own local time depends on each player's line and runs ahead when that gets worse.
    /// The ticks arriving from the server do not: the earliest arrival of the last seconds counts, plus half of a quick round trip (the lower quarter: a single reading can be nonsense).
    double Server
    {
        get { double early = double.MinValue; trips.Clear(); foreach (var x in ticks) { early = System.Math.Max(early, x.ahead); if (x.trip > 0) trips.Add(x.trip); } trips.Sort(); return ticks.Count == 0 ? runner.Tick.Raw * (double)runner.DeltaTime : Time.realtimeSinceStartupAsDouble + early + (trips.Count > 0 ? trips[trips.Count / 4] / 2 : 0); }
    }
    void Hear()
    {
        if (heardFrom != runner) { heardFrom = runner; ticks.Clear(); heard = 0; } if (!runner || !runner.IsRunning) return; int tick = runner.LatestServerTick; if (tick <= heard) return; heard = tick;
        double now = Time.realtimeSinceStartupAsDouble; ticks.Add((now, (double)tick * runner.DeltaTime - now, (float)runner.GetPlayerRtt(runner.LocalPlayer))); ticks.RemoveAll(x => x.at < now - 8);
    }

    /// Every frame, connected or not.
    void Tock()
    {
        Hear();
        if (!Riding) return; float dt = Time.unscaledDeltaTime; Clock += dt;
        if (Now == Phase.In && runner && runner.IsRunning && Room.It && Room.It.Ride == ridden && Room.It.State == RoomState.Riding)
        {
            if (go != Room.It.Go) { go = Room.It.Go; started = false; }
            float off = (float)(Server - (double)go * runner.DeltaTime) - Clock;
            if (!started || Mathf.Abs(off) > .4f) { if (started) snaps++; Clock += off; started = true; } else { if (going) drift = Mathf.Max(drift, Mathf.Abs(off)); Clock += Mathf.Clamp(off, -dt * .05f, dt * .05f); }
        }
        else if (!started) Clock = -9;
        if (!going || !rider) return; float behind = Clock - rider.clock; if (Mathf.Abs(behind) > .4f) { rider.clock = Clock; rider.slip = 0; } else rider.slip = Mathf.Clamp(behind * 3, -.06f, .06f);          // the decks catch up, the ride itself never changes speed
    }

    /// Keeps the game where the room is, and shows whoever is on the course.
    void Follow()
    {
        var room = Room.It; if (!room) return;
        if (room.State != RoomState.Lobby && room.Ride != ridden && !Curtain.Busy && !Riding && (room.Riders & 1 << room.Seat(runner.LocalPlayer)) != 0 && room.State == RoomState.Loading) { ridden = room.Ride; Riding = true; started = going = false; go = 0; Clock = -9; LevelFlow.Ride(room.Level); }
        if (!Riding || !rider || !model) return;
        if (room.Ride != ridden || room.State == RoomState.Lobby && done <= 0 && going) { if (!room.Mine) Said?.Invoke(Ended); ToLobby(); return; }                                                  // the host has ended it
        foreach (var l in Link.All) if (l != Link.Mine && l.Loaded == ridden && l.past.Count > 0 && !l.shown) { l.shown = Instantiate(model); l.shown.name = "Other rider"; l.shown.GetComponent<Puppet>().link = l; }
    }

    void Mine(RideEvent what, float amount)
    {
        if (Link.Mine) { Link.Mine.Tell(what, amount); if (what == RideEvent.Checkpoint) Link.Mine.Flags++; }
        if (what != RideEvent.Finish) return; done = rider.runTime; if (Link.Mine) Link.Mine.Finish = done; AnalyticsService.Log("multiplayer_session_completed", ("level", flow.level.number), ("seconds", done), ("falls", rider.falls)); Finished?.Invoke();
    }
    public static event System.Action Finished;

    /// Out of the level, still in the room.
    public void ToLobby() { if (!Curtain.Busy) Out(); }                                         // Rooms sees it and changes the scene
    void Out() { Riding = false; if (counting != null) StopCoroutine(counting); counting = null; Link.rider = null; rider = model = null; if (Link.Mine) { Link.Mine.Loaded = 0; Link.Mine.Ready = false; } }

    /// The connection was lost and everybody was thrown out: whoever is back first opens the room as it was.
    void Restore(Room r)
    {
        r.Level = (byte)level; r.Ride = ridden; if (!Riding || !going || done > 0) return; r.State = RoomState.Riding; r.Go = (int)System.Math.Round((Server - Clock) / runner.DeltaTime); for (int i = 0; i < Room.Most; i++) r.Riders |= (byte)(1 << i);
    }
}
