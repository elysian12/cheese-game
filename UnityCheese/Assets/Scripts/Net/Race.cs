using System;
using System.Collections.Generic;
using Fusion;
using UnityEngine;

/// How a rider's race stands or ended. The host's game writes it, everybody reads the same.
public enum Outcome : byte { None, Racing, Finished, OutOfTime, Left, Invalid }

/// One line of the table that the host's game keeps for everybody. It stays when the rider leaves, so the name and the looks are in it.
public struct Standing : INetworkStruct
{
    public PlayerRef who; public int token; public byte place, scarf, cheese; public Outcome how; public byte flags;      // place: 1 to 4, 0 none yet. flags: checkpoints the referee has accepted
    public float along, time;                                                                          // metres on the course; seconds, once finished
    public NetworkString<_16> name;
}

/// The race as this game sees it: live places, the finish window, watching the others, results and the vote for another race. Pages and sounds read only this; the rules are in Room and Referee.
public static class Race
{
    public struct Row { public Link link; public string name; public Cosmetics.Item scarf, cheese; public bool mine; public int place; public float share, along, time; public Outcome how; }      // link: null once the rider has left. share: 0 to 1 of the course

    /// The ride under way, or just ended, is a race.
    public static bool On => Net.Riding && (Room.It ? (bool)Room.It.Race : kept);
    /// Best first. Refilled several times a second, never replaced.
    public static readonly List<Row> Rows = new();
    /// This rider's place, 0 while there is none.
    public static int Place { get; internal set; }
    /// Seconds until the race closes, -1 while nobody has finished.
    public static float Left { get; internal set; } = -1;
    /// The results are final.
    public static bool Settled { get; internal set; }
    public static event Action<int, int> PlaceChanged; public static event Action Ended;                // old and new place, only while riding; the results have just become final
    internal static void Moved(int from, int to) => PlaceChanged?.Invoke(from, to);
    internal static void End() => Ended?.Invoke();

    // ---------- watching the others after the own finish ----------
    /// Whom the camera follows instead of the own rider, or null.
    public static Link Watched { get; internal set; }
    public static event Action WatchedChanged;
    internal static void Watching(Link l) { if (Watched == l) return; Watched = l; WatchedChanged?.Invoke(); }
    /// To the next or the one before of those still riding. 0: the first of them. False when nobody is left to watch.
    public static bool Watch(int way)
    {
        if (Settled || !Link.rider || !Link.rider.finished) return false; int n = 0; Link first = null, last = null, before = null, after = null; bool found = false;
        foreach (var r in Rows) { if (r.mine || r.how != Outcome.Racing || !r.link || !r.link.shown) continue; n++; first ??= r.link; if (r.link == Watched) { found = true; before = last; } else if (found && !after) after = r.link; last = r.link; }
        if (n == 0) { StopWatching(); return false; } Watching(way == 0 || !found ? first : way > 0 ? after ? after : first : before ? before : last); return true;
    }
    public static void StopWatching() => Watching(null);

    // ---------- once more? ----------
    public static int Votes { get; internal set; }
    public static int Voters { get; internal set; }
    public static bool Voted { get; internal set; }
    /// Seconds in which the vote ends, -1 when there is none.
    public static float VoteLeft { get; internal set; } = -1;
    public static void Vote(bool yes) { if (Settled && Link.Mine) Link.Mine.Again = Voted = yes; }

    // ---------- what every game keeps, so that any of them can go on as the host ----------
    static Course course; static int courseRide, trailRide; static string courseRoom = "", trailRoom = ""; static Trail[] trails = New(); static float next, lost;
    static bool kept, keptFinal; static float keptCloses; static readonly Standing[] keptTable = new Standing[Room.Most];
    static Trail[] New() { var t = new Trail[Room.Most]; for (int i = 0; i < t.Length; i++) t[i] = new Trail(); return t; }
    internal static Course CourseOf(Room r) => courseRide == r.Ride && courseRoom == Net.Code ? course : null;
    internal static Trail TrailOf(int row) => trails[row];

    /// Metres along the main decks of the level at this place, and their share of the way to the finish.
    public static float Metres(Vector3 p) => course?.Along(p, -1, out _) ?? 0;
    public static float Share(float metres) => course is { goal: > 0 } ? Mathf.Clamp01(metres / course.goal) : 0;

    /// How something lies on the deck at this place.
    internal static Quaternion Turn(Vector3 p, int mover) { if (course == null) return Quaternion.identity; ref readonly var b = ref course[course.On(p, mover)]; return Quaternion.LookRotation(b.ahead, b.up); }

    /// The level stands. Its decks are written down.
    internal static void Enter() { course = Course.Read(); courseRide = Net.It.Ridden; courseRoom = Net.Code; }
    /// Before the next race.
    internal static void Fresh() { Rows.Clear(); Place = 0; Left = VoteLeft = -1; Settled = Voted = keptFinal = false; Votes = Voters = 0; next = 0; StopWatching(); Chaos.Fresh(); }

    /// Every frame in a room. True once: the results have just become final.
    internal static bool Tick(Room room, CheeseRider own)
    {
        kept = room.Race; if (!room.Race) return false;
        if (trailRide != room.Ride || trailRoom != Net.Code) { trailRide = room.Ride; trailRoom = Net.Code; trails = New(); }
        if (room.State == RoomState.Riding && CourseOf(room) is { } c) for (int i = 0; i < Room.Most; i++) if (room.RiderOf(i) is { } l && l.Loaded == room.Ride && l.Raw(out var m)) trails[i].Feed(c, m.at, m.place, m.Deck, m.Falls, Net.It.Since(room.Go), room.Chaos ? Chaos.Fast(room.Hands[i], room.Rules, m.at) : 1);
        if (!Net.Riding || !own || room.Ride != Net.It.Ridden) return false;
        keptCloses = room.State == RoomState.Riding && room.Closes > 0 ? (room.Closes - room.Go) * room.Runner.DeltaTime : 0; Left = keptCloses > 0 ? Mathf.Max(0, -Net.It.Since(room.Closes)) : -1;
        VoteLeft = room.State == RoomState.Results ? Mathf.Max(0, -Net.It.Since(room.Closes)) : -1; Votes = Voters = 0; if (Settled) Voted = Link.Mine && Link.Mine.Again; if (room.State == RoomState.Results) foreach (var l in Link.All) if (l.Loaded == room.Ride) { Voters++; if (l.Again) Votes++; }
        if (Settled || room.State is not (RoomState.Riding or RoomState.Results)) return false;
        if (Watched && !Rows.Exists(r => r.link == Watched && r.how == Outcome.Racing) && Time.unscaledTime > lost || Watched is not null && !Watched) Watch(0); else if (Rows.Exists(r => r.link == Watched && r.how == Outcome.Racing)) lost = Time.unscaledTime + 1.5f;          // stays long enough to see the finish
        if (room.State == RoomState.Riding) { if (Time.unscaledTime >= next) { next = Time.unscaledTime + .1f; Fill(room); } return false; }
        for (int i = 0; i < Room.Most; i++) if (room.Table[i].how == Outcome.Racing) return false;                                          // the table has not arrived yet
        Fill(room); Settled = keptFinal = true; Left = -1; StopWatching(); var text = new System.Text.StringBuilder($"RACE final ride {room.Ride}:"); foreach (var r in Rows) text.Append(FormattableString.Invariant($" | {r.place} {r.name} {r.how} {r.time:0.000} s {r.along:0.0} m")); Debug.Log(text); return true;
    }

    /// The table is somebody else's word too: names cleaned, numbers bounded.
    static void Fill(Room room)
    {
        Rows.Clear(); int mine = 0; bool racing = false;
        for (int i = 0; i < Room.Most; i++)
        {
            var s = keptTable[i] = room.Table[i]; if (s.how is Outcome.None or > Outcome.Invalid) continue; var l = room.RiderOf(i); bool me = l && l == Link.Mine; int place = s.place <= Room.Most ? s.place : 0; float along = float.IsFinite(s.along) ? Mathf.Clamp(s.along, 0, course?.goal ?? 0) : 0;
            Rows.Add(new Row { link = l && l.Loaded == room.Ride ? l : null, name = Link.Known(s.name.Value), scarf = Link.Look(Cosmetics.Slot.Scarf, s.scarf), cheese = Link.Look(Cosmetics.Slot.Cheese, s.cheese), mine = me, place = place, along = along, share = s.how == Outcome.Finished ? 1 : Share(along), time = s.how == Outcome.Finished && float.IsFinite(s.time) ? Mathf.Clamp(s.time, 0, 9999) : 0, how = s.how });
            if (me) { mine = place; racing = s.how == Outcome.Racing; }
        }
        for (int a = 1; a < Rows.Count; a++) for (int b = a; b > 0 && Key(Rows[b]) < Key(Rows[b - 1]); b--) (Rows[b], Rows[b - 1]) = (Rows[b - 1], Rows[b]);
        int was = Place; Place = mine; if (racing && was > 0 && mine > 0 && was != mine && room.State == RoomState.Riding) Moved(was, mine);
    }
    static int Key(Row r) => r.place > 0 ? r.place : 9;

    /// Everybody was thrown out and the room is new: the race goes on from what this game knows. Players have new numbers, so the lines are matched by token.
    static void Lines(Room r) { for (int i = 0; i < Room.Most; i++) { var s = keptTable[i]; s.who = PlayerRef.None; r.Table.Set(i, s); } }
    internal static void Restore(Room r) { if (!r.Race) return; Lines(r); Chaos.Restore(r); r.Closes = keptCloses > 0 ? r.Go + Mathf.CeilToInt(keptCloses / Net.It.Runner.DeltaTime) : 0; }
    internal static bool Results(Room r, int votesUntil) { if (!r.Race || !keptFinal) return false; Lines(r); r.State = RoomState.Results; r.Closes = votesUntil; return true; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    internal static void Clear() { Fresh(); course = null; courseRide = trailRide = 0; kept = false; Array.Clear(keptTable, 0, keptTable.Length); PlaceChanged = null; Ended = WatchedChanged = null; }
}
