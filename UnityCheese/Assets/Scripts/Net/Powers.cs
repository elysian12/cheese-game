using System;
using System.Collections.Generic;
using Fusion;
using UnityEngine;

public enum Power : byte { None, Slippery, Wind, Shield, Turbo }

/// The rules of one Cheese Chaos race. The host's game copies them from Firebase when the race starts; all read these and nothing else until the next race.
public struct PowerRules : INetworkStruct
{
    public byte on;                                                        // one bit for each power that may be handed out: 1 << (int)Power
    public float first, recharge, immunity, guard;                         // seconds: until the first power; after using one; without sabotage after a hit; and after a respawn
    public float shield, turbo, turboSpeed;                                // seconds, seconds, times the speed
    public float trapLife, slip, grip;                                     // seconds a trap lies; seconds it is slippery; share of the grip that is left
    public float range, push, warn;                                        // metres; how hard the wind pushes the balance (radians a second); seconds of warning before it arrives
    public float wSlippery, wWind, wShield, wTurbo, behind;                // weights of the draw; times the weight of Shield and Turbo for whoever trails
    /// What Firebase says now.
    public static PowerRules From(MonetizationConfig c) => new PowerRules
    {
        on = (byte)(!c.powers ? 0 : (c.slippery ? 1 << (int)Power.Slippery : 0) | (c.wind ? 1 << (int)Power.Wind : 0) | (c.shield ? 1 << (int)Power.Shield : 0) | (c.turbo ? 1 << (int)Power.Turbo : 0)),
        first = c.powerFirst, recharge = c.powerRecharge, immunity = c.powerImmunity, guard = c.powerGuard, shield = c.shieldTime, turbo = c.turboTime, turboSpeed = c.turboSpeed, trapLife = c.trapLife, slip = c.slipTime, grip = c.slipGrip,
        range = c.windRange, push = c.windPush, warn = c.windWarn, wSlippery = c.weightSlippery, wWind = c.weightWind, wShield = c.weightShield, wTurbo = c.weightTurbo, behind = c.weightBehind
    }.Clean();
    /// Bounded again, also when it comes from another game: whatever it says, one can still ride.
    public PowerRules Clean()
    {
        static float C(float v, float least, float most) => v >= least ? Mathf.Min(v, most) : least; var r = this;                               // not a number: the least
        r.first = C(first, 1, 120); r.recharge = C(recharge, 3, 120); r.immunity = C(immunity, 1, 15); r.guard = C(guard, 1, 15); r.shield = C(shield, .5f, 15); r.turbo = C(turbo, .5f, 6); r.turboSpeed = C(turboSpeed, 1, 1.5f); r.trapLife = C(trapLife, 1, 30); r.slip = C(slip, .2f, 5); r.grip = C(grip, .3f, 1);
        r.range = C(range, 1, 30); r.push = C(push, 0, 3); r.warn = C(warn, .4f, 3); r.wSlippery = C(wSlippery, 0, 100); r.wWind = C(wWind, 0, 100); r.wShield = C(wShield, 0, 100); r.wTurbo = C(wTurbo, 0, 100); r.behind = C(behind, 1, 5); return r;
    }
    public bool May(Power p) => p != Power.None && (on & 1 << (int)p) != 0;
}

/// What one rider holds and what is acting on it: one line for each line of the race table. All times are ticks since "Go!", so they stay right when another game becomes the host or the room has to be opened anew.
public struct Hand : INetworkStruct
{
    public Power holds; public byte drawn;                                 // drawn: how many it has received in this race
    public int next;                                                       // when the next power comes, while it holds none
    public int asked;                                                      // the number of its last press that has been judged: every press counts once
    public int shieldTo, turboTo, slipTo, safeTo;                          // until when. safe: no sabotage (after a hit, after a respawn). Shield and turbo turn negative once their end has been told; the number is still needed for reports that come late
    public int quiet;                                                      // no press is judged before this tick, after one that came to nothing
    public int windAt; public byte windFrom;                               // a gust arrives at this tick, 0 none; from this line
    public int falls;                                                      // falls already seen, to notice a new one
}

/// A trap on the course. On a sliding deck the place is as if the deck stood in its middle, like in Moment.
public struct Trap : INetworkStruct { public int id, from, to; public sbyte owner, deck; public Vector3 at; public float yaw; public bool There(int tick) => id != 0 && tick >= from && tick < to; }

/// Something that happened with powers. Every one has its own number, written once by the referee and shown once by every game.
public enum Deal : byte { None, Received, Used, NoTarget, NoRoom, Refused, Warned, Hit, Blocked, Spared, Expired }      // Warned: wind on its way. Spared: arrived at somebody who is safe, in the air or down. Expired: shield, turbo or trap at its end
/// from and to: Received, Expired shield or turbo: both the rider. Used: to is the target of the wind, the rider itself for shield and turbo, -1 for a trap. NoTarget, NoRoom, Refused: to -1. Warned, Hit, Blocked, Spared: attacker (owner of the trap) and victim. Expired trap: its owner and -1.
/// at: the trap, else the rider. way: where a gust pushes its victim, above 0 its right, below 0 its left, and how hard: 100 is the full push, less where there is little room.
public struct Act : INetworkStruct { public int id, tick; public Deal deal; public Power power; public sbyte from, to, way; public Vector3 at; }      // from, to: lines of the race table, -1 none

/// How a rider stands, as its own game reported it last (never as it is drawn). What the referee judges by.
public struct Seen { public bool racing, grounded, toppled, critical; public Vector3 at; public float yaw, speed, along; public int deck, falls, place; public int press, pressedAt; public Power presses; }      // pressedAt: when the last press was made, in ticks on the rider's own clock

/// The rules of the powers, without a network and without a scene, so they can be tested and played through quickly. The host's game feeds it, and copies what it says into Room.
/// It is no proof against cheating: in Shared Mode each rider's own game applies what is written here to its own ride.
public class PowerReferee
{
    public const int Rate = 32;                                            // ticks a second
    public PowerRules rules; public Course course;
    public readonly Hand[] hands = new Hand[Room.Most]; public readonly Trap[] traps = new Trap[Room.Traps];
    /// What has just happened. The caller empties it.
    public readonly List<Act> news = new();
    /// A number from 0 to 1 for the draw.
    public Func<float> dice = () => UnityEngine.Random.value;

    /// The number of the newest act. Goes on in the room, whoever is the host.
    public int act;
    const int Arm = 11, Pause = 8;                                         // ticks: a new trap is harmless for this long, so whoever rides close behind can see it; between two presses that come to nothing
    const float Behind = 1.5f, Back = 14, Apart = 4;                       // metres: a trap lies this far behind, at most this far; two traps are never closer, so there is always a way past
    readonly Seen[] was = new Seen[Room.Most];                             // only to see the way between two reports; a new host does without for one tick

    /// Ticks after which a press is too old to count: longer than any line that can still be raced on needs, and far shorter than a lost connection or a change of host.
    public const int Stale = Rate * 3 / 2;
    /// Not constants only so that a test can try other numbers. FullGust: seconds of riding, times the push, that must be free to the side for a full gust. FullTurn, NoTurn: degrees up to which a Turbo Roll keeps all of its extra speed, and from which it keeps none. Lead: seconds ahead that it looks for bends.
    public static float FullGust = .4f, FullTurn = 20, NoTurn = 45, Lead = 1;

    /// Before a race. The numbers of the acts go on.
    public void Reset(in PowerRules r)
    {
        rules = r; news.Clear(); Array.Clear(traps, 0, traps.Length); Array.Clear(was, 0, was.Length); for (int i = 0; i < hands.Length; i++) hands[i] = new Hand { next = Ticks(r.first) };
    }
    static int Ticks(float seconds) => Mathf.RoundToInt(seconds * Rate);
    void Tell(int now, Deal deal, Power power, int from, int to, Vector3 at, int way = 0) => news.Add(new Act { id = ++act, tick = now, deal = deal, power = power, from = (sbyte)from, to = (sbyte)to, at = at, way = (sbyte)way });

    /// One step. now: ticks since "Go!", some may be missing or come twice. seen: one for each line.
    public void Step(int now, Seen[] seen)
    {
        if (now < 0 || course == null) return; int n = hands.Length;
        for (int i = 0; i < n; i++)
        {
            ref var h = ref hands[i]; ref var s = ref seen[i];
            if (s.racing && s.falls != h.falls) { if (s.falls > h.falls) h.safeTo = Mathf.Max(h.safeTo, now + Ticks(rules.guard)); h.falls = s.falls; }
            if (h.shieldTo > 0 && now >= h.shieldTo) { h.shieldTo = -h.shieldTo; Tell(now, Deal.Expired, Power.Shield, i, i, s.at); }
            if (h.turboTo > 0 && now >= h.turboTo) { h.turboTo = -h.turboTo; Tell(now, Deal.Expired, Power.Turbo, i, i, s.at); }
        }
        for (int t = 0; t < traps.Length; t++) if (traps[t].id != 0 && now >= traps[t].to) { Tell(now, Deal.Expired, Power.Slippery, traps[t].owner, -1, traps[t].at); traps[t] = default; }
        for (int k = 0; k < n; k++) { int i = (k + now) % n; if (seen[i].racing && seen[i].press > hands[i].asked && now >= hands[i].quiet) Judge(now, i, seen); }          // a different one first at every tick: nobody has an advantage
        for (int t = 0; t < traps.Length; t++) if (traps[t].There(now)) for (int k = 0; k < n; k++) if (Caught(now, (k + now) % n, seen, traps[t])) { Strike(now, Power.Slippery, traps[t].owner, (k + now) % n, traps[t].at, 0); traps[t] = default; break; }
        for (int i = 0; i < n; i++)
        {
            ref var h = ref hands[i]; ref var s = ref seen[i];
            if (h.windAt != 0 && now >= h.windAt)
            {
                int from = Mathf.Min(h.windFrom, n - 1), way = Gust(i, s); h.windAt = 0; h.windFrom = 0;
                if (s.racing && now < h.shieldTo || Open(now, i, seen) && Fair(s, 0, SpaceLate)) Strike(now, Power.Wind, from, i, s.at, way); else Tell(now, Deal.Spared, Power.Wind, from, i, s.at, way);
            }
            if (!s.racing || h.holds != Power.None || now < h.next || rules.on == 0) continue;
            int racing = 0, ahead = 0; for (int o = 0; o < n; o++) if (seen[o].racing) { racing++; if (seen[o].along > s.along) ahead++; }
            var p = Draw(rules, dice(), ahead * 2 >= racing, ahead == 0, ahead == racing - 1); if (p == Power.None) continue; h.holds = p; h.next = 0; h.drawn++; Tell(now, Deal.Received, p, i, i, s.at);
        }
        Array.Copy(seen, was, n);
    }

    /// Can be blown at: on its wheel, on the ground, and nothing bad has just happened to it.
    bool Open(int now, int i, Seen[] seen) => seen[i].racing && seen[i].grounded && !seen[i].toppled && !seen[i].critical && now >= hands[i].safeTo && now >= hands[i].slipTo;
    /// Which way and how hard, see Act.way: towards the side with more room, and softer the less there is of it, here and on the decks reached before a rider has steered back.
    int Gust(int i, in Seen s)
    {
        int d = course.On(s.at, s.deck), way = course.Side(d, s.at, s.yaw, (hands[i].windAt & 1) == 0, out float room); float z = Vector3.Dot(s.at - course[d].at, course[d].ahead), left = Mathf.Max(3, s.speed) * 1.2f;
        while ((d = Next(course, d, ref z, ref left)) >= 0) room = Mathf.Min(room, course[d].side); return way * Mathf.RoundToInt(100 * Mathf.Clamp(room / Mathf.Max(.01f, FullGust * rules.push * Mathf.Max(3, s.speed)), .3f, 1));
    }
    /// The deck after this one, -1 when it is more than left metres away. z: metres past the middle of the deck. Both go on to the next one. A way that turns sharply leaves the deck in its middle.
    static int Next(Course c, int deck, ref float z, ref float left)
    {
        ref readonly var b = ref c[deck]; int n = b.plank ? b.joins : deck + 1; if (n < 0 || n >= c.Count || c[n].plank) return -1; bool side = Mathf.Abs(Vector3.Dot(b.ahead, c[n].ahead)) < .5f;
        left -= Mathf.Max(0, (side ? 0 : b.half) - z); if (!(left >= 0)) return -1; left -= c[n].gap + (side ? b.side : 0); z = -c[n].half; return n;
    }
    /// How much of its extra speed a Turbo Roll keeps here, 0 to 1. Less before a bend, in it, and until the rider looks along the way again. Never less than the normal speed: only the extra goes.
    public static float Ease(Course c, Vector3 at, int mover, float yaw, float speed)
    {
        int d = c.On(at, mover); float a = yaw * Mathf.Deg2Rad, z = Vector3.Dot(at - c[d].at, c[d].ahead), left = 1.5f + Lead * speed, worst = 1; Vector3 look = new(Mathf.Sin(a), 0, Mathf.Cos(a));          // left: room to lose the extra speed (coasting) and to begin the turn
        do { Vector3 to = c[d].ahead; to.y = 0; worst = Mathf.Min(worst, Vector3.Dot(look, to.normalized)); } while ((d = Next(c, d, ref z, ref left)) >= 0);
        return 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(FullTurn, NoTurn, Mathf.Acos(Mathf.Clamp(worst, -1, 1)) * Mathf.Rad2Deg));
    }
    /// May a gust that arrives in so many seconds hit this rider? Not on a beam, not before a jump, and only with enough room on the side it pushes to: at 6 m/s it carries a rider who answers after a third of a second about 1.6 m aside, at 10 m/s 2.3 m (worked out with Balance). share: of that room.
    bool Fair(in Seen v, float seconds, float share) { int d = course.On(v.at, v.deck); if (course.Calm(d, v.along, v.speed, seconds)) return false; course.Side(d, v.at, v.yaw, true, out float room); return room >= share * rules.push * Mathf.Max(3, v.speed); }
    const float Space = .15f, SpaceLate = .1f;                             // when aimed; when it arrives, for whoever has got faster or nearer to an edge meanwhile

    void Strike(int now, Power p, int from, int to, Vector3 at, int way)
    {
        ref var h = ref hands[to]; if (now < h.shieldTo) { Tell(now, Deal.Blocked, p, from, to, at, way); return; }
        if (p == Power.Slippery) h.slipTo = now + Ticks(rules.slip); h.safeTo = Mathf.Max(h.safeTo, now + Ticks(Mathf.Max(rules.immunity, rules.slip))); Tell(now, Deal.Hit, p, from, to, at, way);
    }

    /// A press is judged once: its number is written down whatever comes of it.
    void Judge(int now, int i, Seen[] seen)
    {
        ref var h = ref hands[i]; ref var s = ref seen[i]; h.asked = s.press; var p = h.holds; h.quiet = now + Pause; int to = i;
        bool old = (long)now - s.pressedAt > Stale || (long)s.pressedAt - now > Rate;                                                // made before or while the line was lost, or by a clock that cannot be right
        if (p == Power.None || s.presses != p || old) { Tell(now, Deal.Refused, s.presses <= Power.Turbo ? s.presses : Power.None, i, -1, s.at); return; }
        Vector3 at = s.at; if (p == Power.Wind && (to = Aim(now, i, seen)) < 0) { Tell(now, Deal.NoTarget, p, i, -1, at); return; }
        if (p == Power.Slippery) { to = -1; if (!Lay(now, i, s, act + 1, out at)) { Tell(now, Deal.NoRoom, p, i, -1, s.at); return; } }
        h.holds = Power.None; h.next = now + Ticks(rules.recharge); Tell(now, Deal.Used, p, i, to, at);
        if (p == Power.Shield) h.shieldTo = now + Ticks(rules.shield); else if (p == Power.Turbo) h.turboTo = now + Ticks(rules.turbo);
        else if (p == Power.Wind) { hands[to].windAt = now + Ticks(rules.warn); hands[to].windFrom = (byte)i; Tell(now, Deal.Warned, p, i, to, seen[to].at, Gust(to, seen[to])); }
    }

    /// Whom a gust from this line would reach: the nearest one ahead, -1 nobody. One metre more than the range, because every place is a moment old.
    public int Aim(int now, int i, Seen[] seen)
    {
        int best = -1; float least = rules.range + 1; if (course == null) return -1;
        for (int o = 0; o < hands.Length; o++)
        {
            if (o == i || hands[o].windAt != 0 || !Open(now, o, seen)) continue; ref var v = ref seen[o]; float ahead = v.along - seen[i].along, far = (v.at - seen[i].at).magnitude - (v.deck != seen[i].deck ? course.wobble : 0);
            if (ahead > 0 && ahead <= rules.range + 1 && far < least && Fair(v, rules.warn, Space)) { best = o; least = far; }
        }
        return best;
    }

    /// Behind the rider, or a little further back on the way just ridden where a trap is allowed.
    bool Lay(int now, int i, in Seen s, int id, out Vector3 at)
    {
        at = default; int slot = -1; for (int t = 0; t < traps.Length && slot < 0; t++) if (traps[t].id == 0) slot = t; if (slot < 0) return false;
        int on = course.On(s.at, s.deck); ref readonly var b = ref course[on]; float from = b.plank ? b.from : s.along, aside = Vector3.Dot(s.at - b.at, b.right); if (aside == 0) aside = (i & 1) == 0 ? .01f : -.01f;
        for (float back = Behind; back <= Back; back += .5f)
        {
            if (!course.Lies(from - back, on, aside, out int deck, out at)) continue; int mover = course[deck].mover - 1; bool near = false; foreach (var t in traps) near |= t.id != 0 && t.deck == mover && (t.at - at).sqrMagnitude < Apart * Apart; if (near) continue;
            Vector3 to = course[deck].ahead; traps[slot] = new Trap { id = id, from = now + Arm, to = now + Ticks(rules.trapLife), owner = (sbyte)i, deck = (sbyte)mover, at = at, yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg }; return true;
        }
        return false;
    }

    /// Did it roll over the trap since its last report? Only on the ground; whoever jumps is over it.
    bool Caught(int now, int i, Seen[] seen, in Trap t)
    {
        ref var s = ref seen[i]; if (i == t.owner || !s.racing || !s.grounded || s.toppled || s.deck != t.deck || now >= hands[i].shieldTo && (now < hands[i].safeTo || now < hands[i].slipTo)) return false;
        ref var w = ref was[i]; Vector3 b = s.at - t.at, a = w.racing && w.grounded && w.deck == s.deck && w.falls == s.falls && (w.at - s.at).sqrMagnitude < 36 ? w.at - t.at : b; if (Mathf.Abs(b.y) > 1.5f) return false; a.y = b.y = 0;
        Vector3 d = b - a; float u = d.sqrMagnitude > 1e-6f ? Mathf.Clamp01(-Vector3.Dot(a, d) / d.sqrMagnitude) : 0; return (a + d * u).sqrMagnitude < Course.Trap * Course.Trap;
    }

    /// roll: 0 to 1. trails: rides in the rear half, so Shield and Turbo are likelier. The first has nobody to blow at and the last nobody to lay a trap for: they get something else, unless nothing else is switched on.
    public static Power Draw(in PowerRules r, float roll, bool trails, bool first = false, bool last = false)
    {
        var x = r; if (first) x.on &= unchecked((byte)~(1 << (int)Power.Wind)); if (last) x.on &= unchecked((byte)~(1 << (int)Power.Slippery)); if (x.on != r.on) { var p = Draw(x, roll, trails); if (p != Power.None) return p; }
        static float W(in PowerRules r, Power p, bool trails) => !r.May(p) ? 0 : Mathf.Max(0, p switch { Power.Slippery => r.wSlippery, Power.Wind => r.wWind, Power.Shield => r.wShield, _ => r.wTurbo }) * (trails && p >= Power.Shield ? r.behind : 1);
        float sum = 0; for (var p = Power.Slippery; p <= Power.Turbo; p++) sum += W(r, p, trails); if (sum <= 0) return Power.None;
        roll = Mathf.Clamp01(roll) * sum; var end = Power.None; for (var p = Power.Slippery; p <= Power.Turbo; p++) { float w = W(r, p, trails); if (w <= 0) continue; end = p; if (roll < w) return p; roll -= w; } return end;
    }
}
