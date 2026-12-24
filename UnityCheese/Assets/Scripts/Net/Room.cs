using Fusion;
using UnityEngine;

/// What the next race of a quick match will be, as the host's game sees it. "Sure": settled, also by the draw after a tie; it stays so unless the start is called off.
public enum Lean : byte { Open, Classic, Chaos, Even, SureClassic, SureChaos }
public enum RoomState : byte { Lobby, Loading, Riding, Results }           // Results: a race is over, its table stands, and there is a vote for another one

/// What everybody in a room shares: who sits where, which level, and when the ride starts. Only the host's game can write it (Photon refuses the others); when the host leaves, Photon hands it to somebody who is still there.
public partial class Room : NetworkBehaviour
{
    public const int Most = 4;
    public static Room It { get; private set; }
    [Networked] public RoomState State { get; set; }
    /// Counts the rides of this room, so a late answer cannot be taken for the next one.
    [Networked] public int Ride { get; set; }
    [Networked] public byte Level { get; set; }
    [Networked] public byte Seats { get; set; }
    /// The tick of "Go!", for everybody the same.
    [Networked] public int Go { get; set; }
    [Networked] int Since { get; set; }
    /// One bit for each seat that takes part in this ride.
    [Networked] public byte Riders { get; set; }
    [Networked, Capacity(Most)] NetworkArray<PlayerRef> Places => default;
    /// A race, or a ride together without places. The host chooses in the lobby; rooms of quick match always race.
    [Networked] public NetworkBool Race { get; set; }
    /// A race with powers. Only together with Race.
    [Networked] public NetworkBool Chaos { get; set; }
    /// Only in quick match: what the pages may announce before the start.
    [Networked] public Lean Lean { get; set; }
    /// The tick at which a race closes for those still riding, 0 while nobody has finished. In Results: the tick at which the vote ends.
    [Networked] public int Closes { get; set; }
    [Networked, Capacity(Most)] public NetworkArray<Standing> Table => default;

    public const float Lead = 3.2f, Patience = 25;                                          // seconds from "all are there" to "Go!"; how long the others wait for a slow phone

    /// This game is the host's.
    public bool Mine => Object && Object.HasStateAuthority;
    public PlayerRef Host => Runner.GetMasterClient();
    public PlayerRef At(int seat) => Places[seat];
    public int Seat(PlayerRef p) { for (int i = 0; i < Most; i++) if (Places[i] == p) return i; return -1; }

    public override void Spawned() { DontDestroyOnLoad(gameObject); if (It && It != this && It.Runner == Runner && Mine) { Runner.Despawn(Object); return; } It = this; }
    public override void Despawned(NetworkRunner runner, bool still) { if (It != this) return; It = null; foreach (var r in FindObjectsByType<Room>()) if (r != this && r.Object && r.Object.IsValid) It = r; }          // after a change of host there can be two for a moment: the other one counts now

    /// Photon hands the room to the next host, but does not start running it there.
    public override void Render() { if (Mine && !Object.IsInSimulation) Runner.SetIsSimulated(Object, true); }

    /// Runs only in the host's game.
    public override void FixedUpdateNetwork()
    {
        if (It != this) { if (It && It.Mine) Runner.Despawn(Object); return; }                 // two rooms in one: others may be looking at this one, which nobody runs
        for (int i = 0; i < Most; i++) if (Places[i] != PlayerRef.None && !Runner.IsPlayerValid(Places[i])) { Places.Set(i, PlayerRef.None); Riders &= (byte)~(1 << i); }
        foreach (var p in Runner.ActivePlayers) if (Seat(p) < 0) for (int i = 0; i < Seats; i++) if (Places[i] == PlayerRef.None) { Places.Set(i, p); break; }
        if (State == RoomState.Riding) for (int i = 0; i < Most; i++) if (Link.Of(Places[i]) is { } back && back.Loaded == Ride) Riders |= (byte)(1 << i);          // back after a lost connection: part of the ride again
        float waited = (Runner.Tick - Since) * Runner.DeltaTime;
        if (State == RoomState.Loading && (All(l => l.Loaded == Ride) || waited > Patience)) { Turn(RoomState.Riding); Since = Runner.Tick; Go = Runner.Tick + Mathf.CeilToInt(Lead / Runner.DeltaTime); }
        else if (State == RoomState.Riding && Race) { if (Chaos) Deal(); Judge(); }
        else if (State == RoomState.Results) Count(waited);
        else if (State == RoomState.Riding && waited > Lead && All(l => l.Loaded != Ride || l.Finish > 0)) End();
    }

    bool All(System.Func<Link, bool> ok) { for (int i = 0; i < Most; i++) if ((Riders & 1 << i) != 0 && Link.Of(Places[i]) is { } l && !ok(l)) return false; return true; }

    /// Friends wait until all are ready. In quick match those who are not ready stay behind.
    public bool CanStart { get { if (!Mine || State != RoomState.Lobby) return false; int n = 0; foreach (var l in Link.All) if (Net.Public) { if (l.Ready && !l.Away) n++; } else { if (l.Object.StateAuthority != Host && !l.Ready) return false; n++; } return n >= 2; } }

    public void Choose(int level) { if (Mine && State == RoomState.Lobby) Level = (byte)level; }

    /// The host chooses between a race and a ride together.
    public void Compete(bool race, bool chaos = false) { if (Mine && State == RoomState.Lobby) { Race = race; Chaos = race && chaos; } }

    public bool Begin()
    {
        if (!CanStart) return false; byte who = 0; for (int i = 0; i < Most; i++) if (Link.Of(Places[i]) is { } l && (!Net.Public || l.Ready && !l.Away)) who |= (byte)(1 << i);
        if ((who & who - 1) == 0) return false; Launch(who); return true;                      // somebody has no seat yet: nobody races alone
    }

    void Launch(byte who)
    {
        if (Chaos) Shuffle(); Riders = who; Closes = 0; Ride++; Turn(RoomState.Loading);
        for (int i = 0; i < Most; i++) if (Race && (who & 1 << i) != 0 && Link.Of(Places[i]) is { } l) Table.Set(i, new Standing { who = Places[i], token = l.Token, scarf = l.Wears(Cosmetics.Slot.Scarf), cheese = l.Wears(Cosmetics.Slot.Cheese), how = Outcome.Racing, name = l.Name }); else if (Table[i].how != Outcome.None) Table.Set(i, default);
    }

    void Turn(RoomState to) { if (!Referee.May(State, to)) return; State = to; Since = Runner.Tick; if (to == RoomState.Lobby) Closes = 0; }

    /// Back to the lobby, for all.
    public void End() { if (Mine && State != RoomState.Lobby) Turn(RoomState.Lobby); }

    // ---------- the referee: the host's game, only in a race ----------
    const float Late = .75f, Longest = 900, Vote = 20;                                     // seconds: a finish just before the end may still be on its way; nobody rides for ever; the vote for another race
    int nextWrite; readonly Standing[] sheet = new Standing[Most];

    /// Whose line in the table is this? Known by the player, or after a lost connection by the token.
    public Link RiderOf(int row)
    {
        var s = Table[row]; if (s.how == Outcome.None) return null; Link back = null; foreach (var l in Link.All) if (l.Object && l.Token == s.token) { if (l.Object.StateAuthority == s.who) return l; back = l; }
        return Runner.IsPlayerValid(s.who) ? null : back;
    }

    void Judge()
    {
        var c = global::Race.CourseOf(this); if (c == null) { if (Runner.Tick >= nextWrite) { nextWrite = Runner.Tick + 64; foreach (var l in Link.All) if (l != Link.Mine && !l.Away && l.Loaded == Ride) { Runner.SetMasterClient(l.Object.StateAuthority); break; } } }          // this game never saw the level: somebody who is in it judges
        float now = Net.It.Since(Go), end = Closes > 0 ? (Closes - Go) * Runner.DeltaTime : 0; bool news = false, open = false;
        for (int i = 0; i < Most; i++)
        {
            var s = sheet[i] = Table[i]; if (s.how == Outcome.None) continue; var l = RiderOf(i); bool here = l && l.Loaded == Ride; if (l) s.who = l.Object.StateAuthority;
            if (s.how == Outcome.Left && here) s.how = Outcome.Racing; else if (s.how == Outcome.Racing && !here && now > 8) s.how = Outcome.Left;                              // the first seconds: a slow phone may still be loading
            var t = global::Race.TrailOf(i);
            if (c != null && s.how == Outcome.Racing)
            {
                s.along = Mathf.Round(Mathf.Min(t.along, c.goal) * 10) / 10; s.flags = (byte)t.passed;
                if (here && l.Finish != 0)
                {
                    var how = Referee.Finish(s.how, c, t, l.Finish, now); if (how == Outcome.Finished && end > 0 && l.Finish > end) how = Outcome.Racing;                         // after the window: too late
                    if (how == Outcome.Finished) { s.time = l.Finish; s.along = c.goal; if (Closes == 0) { end = Mathf.Max(s.time + RemoteConfigService.Now.finishWindow, now + 3); Closes = Go + Mathf.CeilToInt(end / Runner.DeltaTime); } }
                    if (how == Outcome.Invalid) Debug.Log($"RACE finish not accepted: {l.Finish:0.00} s at {now:0.00} s, {t.along:0} of {c.goal:0} m, {t.refused} samples refused"); s.how = how;
                }
            }
            open |= s.how == Outcome.Racing; news |= s.how != sheet[i].how || s.who != sheet[i].who; sheet[i] = s;
        }
        bool over = !open || end > 0 && now > end + Late || now > Longest; if (!over && !news && Runner.Tick < nextWrite) return; nextWrite = Runner.Tick + 8;                 // four times a second
        if (over) for (int i = 0; i < Most; i++) if (sheet[i].how == Outcome.Racing) sheet[i].how = Outcome.OutOfTime;
        if (over || now > 2) Referee.Rank(sheet, over); for (int i = 0; i < Most; i++) if (sheet[i].how != Outcome.None) Table.Set(i, sheet[i]);                                   // Fusion sends only what differs
        if (over) { Turn(RoomState.Results); Closes = Net.It.TickIn(Vote); }
    }

    /// Results: another race with those who want it, or back to the lobby.
    void Count(float waited)
    {
        int there = 0, yes = 0; byte who = 0; for (int i = 0; i < Most; i++) if (Link.Of(Places[i]) is { } l && l.Loaded == Ride) { there++; if (l.Again) { yes++; who |= (byte)(1 << i); } }
        bool late = Net.It.Since(Closes) >= 0; if (yes >= 2 && (yes == there || late)) Launch(who); else if (late || there == 0 && waited > 1) Turn(RoomState.Lobby);
    }
}
