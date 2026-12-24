using System;
using System.Collections.Generic;
using UnityEngine;

/// Cheese Chaos as this game sees it. Pages, effects and sounds read only this. The judging is in PowerReferee, the network part in Room.
/// It reads a copy taken in every frame, so it goes on while the connection is lost, and any game can open the room again as it was.
public static partial class Chaos
{
    /// The race under way is one with powers.
    public static bool On => Race.On && (Room.It ? (bool)Room.It.Chaos : kept);
    internal static bool kept;
    static readonly Hand[] hands = new Hand[Room.Most]; static readonly Trap[] traps = new Trap[Room.Traps]; static readonly CheeseRider[] riders = new CheeseRider[Room.Most]; static readonly int[] ways = new int[Room.Most]; static PowerRules rules; static int told = -1; static string room = "";
    static readonly PowerReferee guess = new(); static readonly Seen[] seen = new Seen[Room.Most]; static float nextAim; static int aim = -1;
    public static PowerRules Rules => rules;
    /// Ticks since "Go!", on the clock that is the same for everybody.
    static float Tick => Net.Clock * PowerReferee.Rate;

    /// The line of the race table (and of Room.Hands) of a rider on the course, -1 none. Mine: this player's own.
    public static int Mine { get; internal set; } = -1;
    public static int Line(CheeseRider r) { if (r) for (int i = 0; i < riders.Length; i++) if (riders[i] == r) return i; return -1; }
    public static CheeseRider Rider(int line) => line >= 0 && line < riders.Length && riders[line] ? riders[line] : null;
    static bool Can => On && Mine >= 0 && !Race.Settled && Link.rider && !Link.rider.finished;
    /// The own hand: what it holds; seconds until the next power, 0 when one is held; the share of the wait that is over, 0 to 1.
    public static Power Held => Can && hands[Mine].holds <= Power.Turbo ? hands[Mine].holds : Power.None;
    public static float Wait => Can && hands[Mine].holds == Power.None ? Mathf.Clamp((hands[Mine].next - Tick) / PowerReferee.Rate, 0, 999) : 0;
    public static float Charge => !Can ? 0 : hands[Mine].holds != Power.None ? 1 : Mathf.Clamp01(1 - Wait / Mathf.Max(1, hands[Mine].drawn == 0 ? rules.first : rules.recharge));
    /// Pressed, and the referee has not answered yet.
    public static bool Asking => Can && Room.It && Waiting && Link.pressed > hands[Mine].asked;
    /// The power that was pressed, while Asking. For the picture only: nothing has been granted yet.
    public static Power Asked => Asking ? asked : Power.None;
    /// Pressed a moment ago, and no answer has been told. Ends by itself, later than the referee would still accept the press (PowerReferee.Stale), so whoever presses again is not surprised by the old one.
    public static bool Waiting => waits && Time.realtimeSinceStartup - askedAt < 2;
    static Power asked; static float askedAt; static bool waits;
    /// The power button. False: nothing to use now.
    public static bool Use()
    {
        if (Held == Power.None || Asking || !Link.Mine || !Room.It || Room.It.State != RoomState.Riding || Room.It.Ride != Net.It.Ridden || Link.rider.hold || Link.rider.Toppled) return false; asked = Held; askedAt = Time.realtimeSinceStartup; waits = true; Link.Mine.Ask(asked); return true;
    }
    static float Left(int until) => until <= 0 ? 0 : Mathf.Clamp((until - Tick) / PowerReferee.Rate, 0, 60);          // 0: never given. The ticks before "Go!" are negative, so 0 would still lie ahead
    static bool Has(int line) => line >= 0 && line < hands.Length && On && !Race.Settled;
    /// Seconds left of what acts on a line, 0 nothing.
    public static float ShieldLeft(int line) => Has(line) ? Left(hands[line].shieldTo) : 0;
    public static float TurboLeft(int line) => Has(line) ? Left(hands[line].turboTo) : 0;
    public static float SlipLeft(int line) => Has(line) ? Left(hands[line].slipTo) : 0;
    public static float SafeLeft(int line) => Has(line) ? Left(hands[line].safeTo) : 0;
    /// Seconds until a gust arrives at this line, -1 none.
    public static float GustIn(int line) => Has(line) && hands[line].windAt != 0 ? Left(hands[line].windAt) : -1;
    /// Where the last gust pushes this line: 1 its right, -1 its left, 0 none yet. Right as soon as Acted tells of it.
    public static float Way(int line) => line >= 0 && line < ways.Length ? ways[line] : 0;
    /// Whom the own Wind Blast would reach now, -1 nobody. A hint only: the referee decides.
    public static int Target => Held == Power.Wind ? aim : -1;

    static readonly List<(Trap trap, Vector3 where, Quaternion turn)> lying = new(); static int lain = -1; static readonly int[] turned = new int[Room.Traps]; static readonly Quaternion[] turns = new Quaternion[Room.Traps];
    /// The traps on the course now. where: where to draw it, moving decks included. One list, filled anew in every frame.
    public static List<(Trap trap, Vector3 where, Quaternion turn)> Traps
    {
        get
        {
            if (lain == Time.frameCount) return lying; lain = Time.frameCount; lying.Clear(); if (!On || Race.Settled) return lying; var own = Link.rider; float decks = !own ? Net.Clock : own.hold ? own.clock : own.clock + Mathf.Min(Time.deltaTime, 1 / 30f) * (1 + own.slip);      // like Puppet: the decks move later in this frame
            for (int i = 0; i < traps.Length; i++) { var t = traps[i]; if (t.id == 0 || Tick >= t.to || !float.IsFinite(t.at.x + t.at.y + t.at.z)) continue; if (turned[i] != t.id) { turned[i] = t.id; turns[i] = Race.Turn(t.at, t.deck); } lying.Add((t, t.at + Net.Slide(t.deck, decks), turns[i])); }
            return lying;
        }
    }
    /// Told once in every game for every act, in order. Not told for acts older than two seconds (somebody who comes back is not flooded).
    public static event Action<Act> Acted;

    // ---------- what this game does with it ----------
    static int used, given, taken, level; static Power hitBy; static float hitAt;

    /// Before the next race.
    internal static void Fresh() { Array.Clear(hands, 0, hands.Length); Array.Clear(traps, 0, traps.Length); Array.Clear(riders, 0, riders.Length); Array.Clear(ways, 0, ways.Length); Array.Clear(turned, 0, turned.Length); Mine = aim = lain = -1; used = given = taken = 0; hitBy = Power.None; waits = false; lying.Clear(); }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Clear() { Fresh(); kept = false; told = -1; room = ""; Acted = null; }

    /// Every frame in a room.
    internal static void Look(Room r)
    {
        kept = r.Race && r.Chaos; if (!kept || r.Ride != Net.It.Ridden || !Net.Riding) return; level = r.Level + 1; if (room != Net.Code) { room = Net.Code; told = -1; }
        for (int i = 0; i < Room.Most; i++) { var l = r.RiderOf(i); if (l && l == Link.Mine) Mine = i; riders[i] = !l ? null : l == Link.Mine ? Link.rider : l.shown; }
        if (r.State != RoomState.Riding) return; rules = r.Rules.Clean(); for (int i = 0; i < hands.Length; i++) hands[i] = r.Hands[i]; for (int i = 0; i < traps.Length; i++) traps[i] = r.Laid[i]; if (Race.CourseOf(r) is { } way) guess.course = way;
        if (Held == Power.Wind && Time.unscaledTime >= nextAim) { nextAim = Time.unscaledTime + .1f; r.See(seen); guess.rules = rules; Array.Copy(hands, guess.hands, hands.Length); aim = guess.Aim((int)Tick, Mine, seen); }
        int newest = 0; for (int i = 0; i < Room.News; i++) newest = Mathf.Max(newest, r.Acts[i].id); int first = told; told = newest;
        for (int id = Mathf.Max(first + 1, newest - Room.News + 1, 1); id <= newest; id++) { var a = r.Acts[id % Room.News]; if (a.id == id && a.deal is not Deal.None and <= Deal.Expired && a.power <= Power.Turbo && Mathf.Abs(Tick - a.tick) < 2 * PowerReferee.Rate) Happen(a); }
    }

    static void Happen(Act a)
    {
        if (a.from is < -1 or >= Room.Most) a.from = -1; if (a.to is < -1 or >= Room.Most) a.to = -1; bool me = a.from == Mine && Mine >= 0, at = a.to == Mine && Mine >= 0; if (a.way != 0 && a.to >= 0) ways[a.to] = a.way > 0 ? 1 : -1;
        if (me && a.deal == Deal.Received) Log("power_received", a.power); else if (me && a.deal == Deal.Used) { used++; Log("power_activated", a.power); }
        else if (me && a.deal == Deal.Hit) { given++; Log("power_hit", a.power); } else if (at && a.deal == Deal.Blocked) Log("power_blocked", a.power);
        if (at && a.deal == Deal.Hit) { taken++; hitBy = a.power; hitAt = Time.unscaledTime; if (a.power == Power.Wind && Can && !Link.rider.hold) Link.rider.Blow(ways[Mine] * rules.push, Mathf.Min(1, Mathf.Abs(a.way) / 100f)); }
        Acted?.Invoke(a); if (me && a.deal is (Deal.Used or Deal.NoTarget or Deal.NoRoom or Deal.Refused)) waits = false;
    }
    static void Log(string what, Power p) => AnalyticsService.Log(what, ("power", p.ToString().ToLowerInvariant()), ("level", level), ("place", Race.Place));

    /// What Trail.Feed may allow a sample of that moment (seconds since "Go!"): more only while the referee has granted a turbo, and a second longer for rolling out of it. Judged by the time in the sample, so late ones are judged alike.
    internal static float Fast(in Hand h, in PowerRules r, float at) { float to = Mathf.Abs(h.turboTo) / (float)PowerReferee.Rate; var c = r.Clean(); return to > 0 && at > to - c.turbo - .4f && at < to + 1 ? c.turboSpeed : 1; }

    /// Every frame of the own ride, connected or not. Without powers both are 1, and the ride is the classic one.
    internal static void Ride(CheeseRider r) { bool on = Can && !r.hold; r.turbo = on && TurboLeft(Mine) > 0 ? rules.turboSpeed : 1; r.grip = on && SlipLeft(Mine) > 0 ? rules.grip : 1; r.ease = r.turbo > 1 ? Ease(r) : 1; }
    static float Ease(CheeseRider r)
    {
        var c = guess.course; if (c == null) return 1; Vector3 at = r.transform.position; int mover = -1;
        if (r.floor && r.floor.slider is { } deck && deck) { at -= deck.Offset(r.clock); for (int i = 0; i < c.Count; i++) if (c[i].mover > 0 && c[i].at == deck.Home) mover = c[i].mover - 1; }
        return PowerReferee.Ease(c, at, mover, r.transform.eulerAngles.y, r.speed);
    }
    /// The own rider falls: because of a power?
    internal static void Fell() { if (On && hitBy != Power.None && Time.unscaledTime - hitAt < 3) Log("power_fall", hitBy); hitBy = Power.None; }
    internal static void Over() => End("chaos_race_completed");
    internal static void Abandon() => End("chaos_race_abandoned");
    static void End(string how) { if (On) AnalyticsService.Log(how, ("level", level), ("place", Race.Place), ("players", Race.Rows.Count), ("powers", used), ("hits", given), ("hits_taken", taken)); }

    /// The room is opened anew: hands, traps and rules as this game saw them last. The lines are those of the table. The acts go on with higher numbers than anybody can have seen.
    internal static void Restore(Room r)
    {
        if (!r.Chaos) return; r.Rules = rules; for (int i = 0; i < hands.Length; i++) r.Hands.Set(i, hands[i]); for (int i = 0; i < traps.Length; i++) r.Laid.Set(i, traps[i]); int id = Mathf.Max(0, told) + 100; r.Acts.Set(id % Room.News, new Act { id = id });
    }
}
