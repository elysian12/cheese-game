using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// The way from the start to the finish as numbers: metres along the main decks, checkpoints, shortcuts. A copy, so the referee can go on after its own player has left the level.
public class Course
{
    /// One deck. from, to: metres at its two ends. A shortcut's plank spans the metres it skips.
    public struct Bit { public Vector3 at, ahead, right, up; public float half, side, from, to, gap; public int index, joins, mover; public bool flag, plank, sails; }      // gap: before it. mover: 1 + the number of the sliding deck, 0 lies still
    readonly Bit[] bits; readonly int main; public readonly int[] flags; readonly List<(int from, int to, int plank)> forks = new();
    /// Metres at the front edge of the last deck; the most a sliding deck is off its middle.
    public readonly float goal, wobble; public float First => bits[0].to;

    /// Main decks in riding order, then the planks. gap: before each deck.
    public Course(IEnumerable<(Bit bit, float gap)> decks, float wobble = 0)
    {
        this.wobble = wobble; var all = decks.ToArray(); main = all.Count(d => !d.bit.plank); bits = all.Select(d => { var b = d.bit; b.gap = d.gap; return b; }).ToArray(); float at = 0;
        for (int i = 0; i < main; i++) { at += i > 0 ? all[i].gap : 0; bits[i].from = at; bits[i].to = at += bits[i].half * 2; if (bits[i].joins > i) { int to = Mathf.Min(bits[i].joins, main - 1); forks.Add((i, to, Array.FindIndex(bits, b => b.plank && b.joins == to))); } }
        goal = main > 0 ? bits[main - 1].from : 0; flags = Enumerable.Range(1, Mathf.Max(0, main - 2)).Where(i => bits[i].flag).ToArray();
        for (int i = main; i < bits.Length; i++) { int to = Mathf.Clamp(bits[i].joins, 1, main - 1), from = forks.Where(f => f.to == to).Select(f => f.from).DefaultIfEmpty(to - 1).First(); bits[i].from = bits[from].to; bits[i].to = bits[to].from; }
        edges = new (float, float)[main]; for (int i = main - 1; i >= 0; i--) edges[i] = i == main - 1 ? (float.MaxValue, 0) : bits[i + 1].gap <= 0 ? edges[i + 1] : (Sideways(i) ? (bits[i].from + bits[i].to) / 2 : bits[i].to, bits[i + 1].gap);
    }

    public static Course Read()
    {
        var all = UnityEngine.Object.FindObjectsByType<Platform>().OrderBy(p => p.shortcut).ThenBy(p => p.index).ToArray(); if (all.Length == 0 || all[0].shortcut) return null;
        var movers = UnityEngine.Object.FindObjectsByType<SlidingDeck>().OrderBy(d => d.Home.z).ThenBy(d => d.Home.x).ToList();                                               // the same order as in Net.Enter
        return new Course(all.Select(p => (new Bit { at = p.slider ? p.slider.Home : p.transform.position, ahead = p.transform.forward, right = p.transform.right, up = p.transform.up, half = p.length / 2, side = p.width / 2, index = p.index, joins = p.joins, flag = p.checkpoint, plank = p.shortcut, sails = p.gate, mover = p.slider ? movers.IndexOf(p.slider) + 1 : 0 }, p.gap)), all.Max(p => p.slider ? p.slider.slide.magnitude : 0));
    }

    static float Off(in Bit b, Vector3 p) { Vector3 d = p - b.at; float x = Mathf.Max(0, Mathf.Abs(Vector3.Dot(d, b.right)) - b.side), y = Mathf.Abs(Vector3.Dot(d, b.up)), z = Mathf.Max(0, Mathf.Abs(Vector3.Dot(d, b.ahead)) - b.half); return Mathf.Sqrt(x * x + y * y + z * z); }

    /// Metres along the course at the nearest deck. was: where the rider was, so a deck passing underneath cannot pull it over; negative if not known. off: metres away from that deck.
    public float Along(Vector3 p, float was, out float off)
    {
        float best = float.MaxValue, along = 0; off = float.MaxValue;
        foreach (var b in bits) { float o = Off(b, p), a = Mathf.Lerp(b.from, b.to, (Vector3.Dot(p - b.at, b.ahead) + b.half) / (2 * b.half)), score = o + (was < 0 ? 0 : Mathf.Min(3, Mathf.Abs(a - was) * .15f)); if (score < best) { best = score; along = a; off = o; } }
        return along;
    }

    /// Did the way from a to b lead over this deck, or closely past it?
    public bool Past(int deck, Vector3 a, Vector3 b, float margin)
    {
        int n = Mathf.Max(1, Mathf.CeilToInt((b - a).magnitude)); var d = bits[deck];
        for (int i = 0; i <= n; i++) { Vector3 p = Vector3.Lerp(a, b, i / (float)n) - d.at; if (Mathf.Abs(Vector3.Dot(p, d.right)) < d.side + margin && Mathf.Abs(Vector3.Dot(p, d.ahead)) < d.half + margin && Mathf.Abs(Vector3.Dot(p, d.up)) < 8) return true; }
        return false;
    }

    public float At(int deck) => bits[deck].from;
    public IReadOnlyList<(int from, int to, int plank)> Forks => forks;
    /// Metres that shortcuts can still save from here on.
    public float Saved(float along) { float s = 0; foreach (var (a, b, _) in forks) if (bits[a].to >= along - 1) s += bits[b].from - bits[a].to; return s; }

    // ---------- where powers may act ----------
    readonly (float at, float gap)[] edges;
    /// Metres: size of a trap; what must stay free beside it; a deck too narrow for a trap or a gust; around the place of a trap: after a jump, before a jump, before a jump that needs a sprint.
    public const float Trap = .55f, Free = 1.4f, Narrow = 2.5f, Land = 3.5f, Leave = 3, RunUp = 8;
    bool Sideways(int i) => i + 1 < main && Mathf.Abs(Vector3.Dot(bits[i].ahead, bits[i + 1].ahead)) < .5f;
    public ref readonly Bit this[int i] => ref bits[i];
    public int Count => bits.Length;

    /// The deck a rider rolls on. mover: the sliding deck it reports, -1 none.
    public int On(Vector3 p, int mover) { int best = 0; float least = float.MaxValue; for (int i = 0; i < bits.Length; i++) { if (bits[i].mover != mover + 1) continue; float o = Off(bits[i], p); if (o < least) { least = o; best = i; } } return best; }

    /// No gust here: on a narrow beam, or so close to the next jump that there would be no time to steer back. seconds: until it arrives.
    public bool Calm(int deck, float along, float speed, float seconds)
    {
        if (deck >= main || bits[deck].side * 2 < Narrow) return true; var (at, gap) = edges[deck]; return at - along < Mathf.Max(3, speed) * (seconds + (gap > 5 ? .8f : .3f));
    }

    /// The side with more room for a rider that looks along yaw: 1 its right, -1 its left. even: which one when both are alike. room: metres to the edge there.
    public int Side(int deck, Vector3 p, float yaw, bool even, out float room)
    {
        ref readonly var b = ref bits[deck]; float a = yaw * Mathf.Deg2Rad; Vector3 to = new(Mathf.Cos(a), 0, -Mathf.Sin(a)), d = p - b.at; float x = Vector3.Dot(d, b.right), z = Vector3.Dot(d, b.ahead), dx = Vector3.Dot(to, b.right), dz = Vector3.Dot(to, b.ahead), wide = b.side, half = b.half;
        float Way(float s) => Mathf.Min((wide - x * Mathf.Sign(dx * s)) / Mathf.Max(.001f, Mathf.Abs(dx)), (half - z * Mathf.Sign(dz * s)) / Mathf.Max(.001f, Mathf.Abs(dz)));
        float r = Way(1), l = Way(-1), more = r - l; room = Mathf.Max(r, l); return Mathf.Abs(more) < .1f ? even ? 1 : -1 : more > 0 ? 1 : -1;
    }

    /// A trap on the main way at this metre, aside metres to the right of the middle? It moves aside until there is a way past. Never on the start, a checkpoint, the finish or a beam, where a jump starts or lands, or in front of sails.
    public bool Lies(float metre, int on, float aside, out int deck, out Vector3 at)
    {
        at = default; for (deck = 1; deck < main - 1; deck++) if (metre >= bits[deck].from && metre <= bits[deck].to) break; if (deck >= main - 1) return false;
        ref readonly var b = ref bits[deck]; if (b.flag || b.side * 2 < Narrow) return false; ref readonly var n = ref bits[deck + 1]; float z = metre - b.from - b.half; if (b.sails && z < 2.5f || Sideways(deck) && z > 0) return false;
        if (z + b.half < (b.gap > 0 ? Land : 1)) return false; float x = deck == on ? aside : 0; x = (x < 0 ? -1 : 1) * Mathf.Clamp(Mathf.Abs(x), Mathf.Max(0, Free + Trap - b.side), b.side - Trap); at = b.at + b.ahead * z + b.right * x;
        return Vector3.Dot(n.at - at, n.ahead) - n.half - n.gap >= (n.gap > 5 ? RunUp : n.gap > 0 ? Leave : 1);
    }
}

public enum Doubt { None, Clock, Speed, Skipped }

/// What one rider has shown of its race. Every game in the room keeps one for each rider, so whoever becomes the host can go on judging at once.
public class Trail
{
    /// Metres believed, the farthest of them, checkpoints passed.
    public float along, best; public int passed;
    /// On the last deck, with everything before it in order.
    public bool Home { get; private set; }
    /// The last sample before the last deck: a finish cannot be much earlier than the way from here takes.
    public float leftAt, leftAlong;
    /// Samples not believed. For the measurements.
    public int refused; public float asked; int tooFast, samples;
    Vector3 last; float at, heard, sent = float.NaN, room = Referee.Slack; int deck = -1, falls, forks; bool seen, silent;
    /// The newest place that was believed, and the sliding deck it was on.
    public Vector3 Last => last; public int Deck => deck;
    /// What a granted Turbo Roll multiplied the limit with at the last sample. 1 without.
    public float fast = 1;

    /// Too fast again and again: more than three seconds of the ride, and more than a fifth of it. A clock put right or a lost connection costs an honest rider a second or two at most.
    public bool Speeding => tooFast > 96 && tooFast * 5 > samples;

    /// One sample as the rider's game sent it. time: seconds since "Go!" by the rider's clock, clock: by this one. Refused samples change nothing; what is true becomes believable again by itself as time passes. fast: times the speed, only while the referee itself has granted Turbo Roll.
    public Doubt Feed(Course c, float time, Vector3 p, int onDeck, int fallen, float clock, float fast = 1)
    {
        if (time == sent) return Doubt.None; sent = time; samples++; this.fast = fast;                                    // nothing new
        if (time > clock + Referee.Early) { refused++; return Doubt.Clock; }
        time = Mathf.Max(0, time); silent |= !seen || time - heard > Referee.Silence; heard = Mathf.Max(heard, time);
        float dt = Mathf.Max(0, time - at), can = room + Referee.Fast * fast * dt, to = c.Along(p, silent ? -1 : along, out float off); if (off > 4) to = along;           // far below or beside everything: falling
        if (silent) { if (to - along > can + c.Saved(along) + (seen ? 0 : c.First)) { refused++; tooFast++; return Doubt.Speed; } can = Referee.Slack; }                                                // nothing heard for a while: nobody saw the way, only its length can be judged
        else if (fallen != falls) { float gain = Mathf.Max(0, to - best); if (gain > can) { refused++; tooFast++; return Doubt.Speed; } can -= gain; }                                                  // back at the checkpoint: any distance backwards is right, forwards it is not
        else { Vector3 d = p - last; d.y = 0; float went = Mathf.Max(0, d.magnitude - (onDeck != deck ? c.wobble : 0)); if (went > can) { refused++; tooFast++; return Doubt.Speed; } can -= went; }

        Vector3 a = silent || fallen != falls ? p : last; if (silent) while (passed < c.flags.Length && c.At(c.flags[passed]) <= to) passed++;
        while (passed < c.flags.Length && c.Past(c.flags[passed], a, p, Referee.Beside)) passed++;
        for (int i = 0; i < c.Forks.Count && i < 31; i++) { var (from, end, plank) = c.Forks[i]; if (c.Past(from, a, p, 3)) forks |= 1 << i; else if ((forks & 1 << i) != 0 && (c.Past(end, a, p, 3) || plank >= 0 && c.Past(plank, a, p, 2))) while (passed < c.flags.Length && c.flags[passed] < end) passed++; }      // a shortcut may leave checkpoints out
        float most = passed < c.flags.Length ? c.At(c.flags[passed]) : float.MaxValue; bool skipped = to > most + 1;
        along = Mathf.Min(to, most); best = Mathf.Max(best, along); last = p; at = time; room = Mathf.Min(Referee.Slack, can); deck = onDeck; falls = fallen; seen = true; silent = false;
        if (!skipped && along >= c.goal - 2) Home = true; else if (!Home) { leftAt = time; leftAlong = along; } if (skipped) refused++; return skipped ? Doubt.Skipped : Doubt.None;
    }
}

/// The rules of a race, without a network, so they can be tested. They catch the plain cheats and mistakes. They are no proof: in Shared Mode each rider's game works out its own ride,
/// so whoever changes the game can still ride a little faster than allowed or steer without error, and a changed host could write any table it likes. That is why nothing of value hangs on a race.
public static class Referee
{
    /// Metres a second. A sprint is 10, a sliding deck adds up to 2.3, a clock catching up 6 %. Slack: metres on top, for bumps, bunched samples and corners.
    public const float Fast = 13, Slack = 4;
    /// Seconds: a rider's clock may be ahead by; silence after which the way itself was not seen. Metres past a checkpoint that still count: a jump over its corner is fair.
    public const float Early = 1, Silence = 1, Beside = 6;

    public static bool May(RoomState from, RoomState to) => (from, to) is (RoomState.Lobby, RoomState.Loading) or (RoomState.Loading, RoomState.Riding) or (RoomState.Riding, RoomState.Results) or (RoomState.Results, RoomState.Loading) or (_, RoomState.Lobby) && from != to;         // the host may send everybody back to the lobby at any time

    /// The quickest ride that could be true, with every shortcut and corner cut.
    public static float Earliest(Course c) => Mathf.Max(0, c.goal - c.Saved(0) - c.First) * .7f / 10;

    /// A rider reports its finish. Racing: not decided yet, ask again. Whatever has been decided stays, so a second finish changes nothing.
    public static Outcome Finish(Outcome now, Course c, Trail t, float time, float clock)
    {
        if (now != Outcome.Racing) return now; if (!float.IsFinite(time) || time <= 0 || time > clock + Early || time < Earliest(c)) return Outcome.Invalid;
        if (!t.Home) { if (t.asked == 0) t.asked = clock; return clock - t.asked < 1.5f ? Outcome.Racing : Outcome.Invalid; }                                                                        // its last steps may still be on the way
        return t.Speeding || time < t.leftAt + (c.goal - t.leftAlong - c.Saved(t.leftAlong) - Slack) / (Fast * t.fast) - .6f ? Outcome.Invalid : Outcome.Finished;
    }

    /// Finished ones by time, then seat; then the others by metres. While riding somebody must be ahead by half a metre to overtake, so two side by side do not flicker. Who has left or is invalid has no place.
    public static void Rank(Standing[] t, bool final)
    {
        var home = Enumerable.Range(0, t.Length).Where(i => t[i].how == Outcome.Finished).OrderBy(i => t[i].time).ThenBy(i => i);
        var way = Enumerable.Range(0, t.Length).Where(i => t[i].how is Outcome.Racing or Outcome.OutOfTime).OrderBy(i => final ? -t[i].along : t[i].place == 0 ? 9 : t[i].place).ThenBy(i => i).ToArray();
        if (!final) for (int a = 1; a < way.Length; a++) for (int b = a; b > 0 && t[way[b]].along > t[way[b - 1]].along + .5f; b--) (way[b], way[b - 1]) = (way[b - 1], way[b]);
        for (int i = 0; i < t.Length; i++) t[i].place = 0; byte n = 0; foreach (int i in home.Concat(way).ToArray()) t[i].place = ++n;
    }
}
