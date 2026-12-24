using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;

/// QA_MODE=power: the rules of Cheese Chaos alone, without a network and without a scene. Riders are points on a straight made-up course, one report a tick.
/// The levels themselves (places for traps, jumps with turbo, pushes everywhere) are in QaPowerLevels.cs.
public partial class QaProbe { void PowerRulesAlone() { foreach (var (what, ok, more) in QaPowers.Run()) Check(what, ok, more); }
    /// QA_MODE=puddle: how a trap of somebody else looks from 20, 15, 10 and 6 m behind it, before any race: pictures only.
    System.Collections.IEnumerator Puddle()
    {
        yield return new WaitForSecondsRealtime(1); var r = R; var f = FindAnyObjectByType<PowerFeel>(FindObjectsInactive.Include); Line($"rider {(bool)r}, feel {(bool)f}, puddles {(f && f.puddles != null ? f.puddles.Length : -1)}"); foreach (float far in new[] { 22f, 14f, 10f, 6f })
        {
            var g = Instantiate(f.signs[0]); g.enabled = true; var t = Instantiate(f.puddles[0]); t.enabled = true; Physics.Raycast(r.transform.position + r.transform.forward * far + r.transform.right * .5f + Vector3.up * 3, Vector3.down, out var hit, 9, ~0, QueryTriggerInteraction.Ignore);
            t.transform.SetPositionAndRotation(hit.point + Vector3.up * .01f, r.transform.rotation); t.transform.localScale = Vector3.one * .58f; t.material.SetFloat("_Fade", 0); t.material.SetColor("_Edge", new Color(1.5f, .28f, .06f)); t.material.SetColor("_Tint", new Color(1, .74f, .2f));
            { float d = Vector3.Distance(r.cam.transform.position, hit.point); g.transform.SetPositionAndRotation(hit.point + Vector3.up * 1.3f, r.cam.transform.rotation); g.transform.localScale = Vector3.one * (Mathf.Clamp(d * .08f, .6f, 1.6f) / g.sprite.bounds.size.y); }
            yield return null; yield return new WaitForEndOfFrame(); var p = ScreenCapture.CaptureScreenshotAsTexture(); System.IO.File.WriteAllBytes($"{Out}/puddle{far:00}.png", p.EncodeToPNG()); Destroy(p); Destroy(t.gameObject); Destroy(g.gameObject); Line($"{far} m: on {(hit.collider ? hit.collider.name : "nothing")}");
        }
    }
}

public static class QaPowers
{
    public const int Sec = PowerReferee.Rate; const int Four = 4;
    static string N(FormattableString s) => FormattableString.Invariant(s);
    /// The values of the brief and the design, written down here once more on purpose.
    public static PowerRules Usual() => new() { on = 0b11110, first = 10, recharge = 15, immunity = 3, guard = 3, shield = 5, turbo = 3, turboSpeed = 1.25f, trapLife = 8, slip = 2, grip = .55f, range = 10, push = 1.8f, warn = .7f, wSlippery = 1, wWind = 1, wShield = 1, wTurbo = 1, behind = 1.5f };

    /// Start 12, 60, 60, checkpoint 12, 60, a gap of 5, 60, 60, finish 12. Eight metres wide.
    public static Course Straight()
    {
        var l = new List<(Course.Bit, float)>(); float z = 0; void Deck(float length, float gap = 0, bool flag = false) { z += gap; l.Add((new Course.Bit { at = new Vector3(0, 0, z + length / 2), ahead = Vector3.forward, right = Vector3.right, up = Vector3.up, half = length / 2, side = 4, index = l.Count, flag = flag }, gap)); z += length; }
        Deck(12, flag: true); Deck(60); Deck(60); Deck(12, flag: true); Deck(60); Deck(60, 5); Deck(60); Deck(12); return new Course(l);
    }

    /// A race on that course. Riders stand where they are put, or roll with v.
    public class Board
    {
        public readonly PowerReferee p; public readonly Seen[] s = new Seen[Four]; public readonly float[] v = new float[Four]; public int now = -1; public readonly List<Act> acts = new(); public Action each;
        public Board(int riders = 4, Course c = null, PowerRules? r = null, int seed = 1)
        {
            var dice = new System.Random(seed); p = new PowerReferee { rules = r ?? Usual(), course = c ?? Straight(), dice = () => (float)dice.NextDouble() }; p.Reset(p.rules);
            for (int i = 0; i < riders; i++) { s[i] = new Seen { racing = true, grounded = true, deck = -1, place = i + 1, speed = 6 }; At(i, 60 - i * 15); }
        }
        public void At(int i, float z, float x = 0) { s[i].at = new Vector3(x, .5f, z); s[i].along = p.course.Along(s[i].at, -1, out _); }
        public void Tick() { now++; for (int i = 0; i < Four; i++) if (v[i] != 0) At(i, s[i].at.z + v[i] / Sec, s[i].at.x); each?.Invoke(); p.Step(now, s); acts.AddRange(p.news); p.news.Clear(); }
        public Board Go(float seconds) { for (int k = Mathf.RoundToInt(seconds * Sec); k > 0; k--) Tick(); return this; }
        public void Give(int i, Power w) { p.hands[i].holds = w; if (p.hands[i].drawn == 0) p.hands[i].drawn = 1; }
        /// Gives the power and presses, judged in the next tick.
        public void Use(int i, Power w) { Give(i, w); Press(i, w); }
        public void Press(int i, Power w) { s[i].press++; s[i].presses = w; s[i].pressedAt = now; }
        public int Count(Deal d, Power w = Power.None, int from = -9, int to = -9) => acts.Count(a => a.deal == d && (w == Power.None || a.power == w) && (from == -9 || a.from == from) && (to == -9 || a.to == to));
        public int When(Deal d, Power w = Power.None) => acts.Where(a => a.deal == d && (w == Power.None || a.power == w)).Select(a => a.tick).DefaultIfEmpty(-1).First();
        public string Said => string.Join(", ", acts.Where(a => a.deal != Deal.Received).Select(a => $"{a.tick}:{a.deal} {a.power} {a.from}>{a.to}").TakeLast(8));
        public Hand H(int i) => p.hands[i];
        /// Without draws of their own: only what the test hands out.
        public Board Quiet() { for (int i = 0; i < Four; i++) p.hands[i].next = int.MaxValue / 2; return this; }
    }
    /// After the first seconds, nobody holds anything, no draws in between. Rider 0 at 60 m, the others where the test puts them.
    static Board Duel(int riders = 2, PowerRules? r = null) { var b = new Board(riders, r: r); b.Go(1); b.Quiet(); return b; }

    public static IEnumerable<(string, bool, string)> Run() => Distribution().Concat(Presses()).Concat(Late()).Concat(Gentle()).Concat(Winds()).Concat(Traps()).Concat(Shields()).Concat(Mixed()).Concat(Hosts()).Concat(Speeds()).Concat(Config()).Select(x => ("Powers: " + x.Item1, x.Item2, x.Item3));

    // ---------- who gets what, and when ----------
    static IEnumerable<(string, bool, string)> Distribution()
    {
        { var b = new Board(); b.Go(9.9f); bool early = b.Count(Deal.Received) > 0; b.Go(.3f); yield return ("first power 10 s after Go, for all", !early && b.Count(Deal.Received) == 4 && Mathf.Abs(b.When(Deal.Received) - 320) <= 1, $"tick {b.When(Deal.Received)}, {b.Count(Deal.Received)} riders"); }
        { var b = new Board(); b.Go(70); yield return ("one at a time, however long it is kept", b.Count(Deal.Received) == 4 && Enumerable.Range(0, 4).All(i => b.H(i).drawn == 1 && b.H(i).holds != Power.None), $"{b.Count(Deal.Received)} received in 70 s"); }
        { var b = new Board(1); b.Go(12); b.Use(0, Power.Turbo); b.Tick(); int at = b.now; b.acts.Clear(); b.Go(14.9f); bool early = b.Count(Deal.Received) > 0; b.Go(.3f); yield return ("the next one 15 s after using, not before", !early && b.Count(Deal.Received) == 1 && Mathf.Abs(b.When(Deal.Received) - at - 480) <= 1, $"{(b.When(Deal.Received) - at) / (float)Sec:0.00} s"); }
        { var b = new Board(2); b.each = () => { if (b.now % 40 == 0) b.s[0].falls++; }; b.Go(12); int a = b.acts.First(x => x.to == 0 || x.from == 0).tick; var h = b.H(0); b.Go(30); yield return ("falling again and again brings nothing sooner or more", a >= 319 && a <= 321 && b.H(0).drawn == 1 && b.H(0).holds == h.holds, $"first at {a}, {b.H(0).drawn} drawn after {b.s[0].falls} falls"); }
        { var b = new Board(2); b.Go(12); var h = b.H(0); b.s[0].racing = false; b.Go(8); b.s[0].racing = true; b.Go(1); yield return ("gone and back: the same power, no second one", b.H(0).holds == h.holds && b.H(0).drawn == 1, $"{h.holds}, then {b.H(0).holds}"); }
        { var b = new Board(2); b.Go(12); b.Use(0, Power.Turbo); b.Tick(); int next = b.H(0).next; b.s[0].racing = false; b.Go(5); b.s[0].racing = true; b.s[0].falls++; b.Go(5); yield return ("gone, back and fallen: the wait does not restart or shorten", b.H(0).holds == Power.None && b.H(0).next == next, $"{next}, then {b.H(0).next}"); }
        { var b = new Board(4); b.s[2].racing = b.s[3].racing = false; b.Go(30); yield return ("finished, left and watching riders get nothing", b.H(2).drawn == 0 && b.H(3).drawn == 0 && b.H(0).drawn == 1, $"{b.H(2).drawn} and {b.H(3).drawn}"); }
        { var b = new Board(2); b.Go(12); b.Give(0, Power.Turbo); b.s[0].racing = false; b.Press(0, Power.Turbo); b.Go(1); yield return ("nobody uses a power after the finish", b.Count(Deal.Used) == 0 && b.H(0).turboTo == 0, b.Said); }

        foreach (Power off in new[] { Power.Slippery, Power.Wind, Power.Shield, Power.Turbo })
        { var r = Usual(); r.on = (byte)(r.on & ~(1 << (int)off)); bool seen = false; for (int k = 0; k <= 4000; k++) foreach (bool t in new[] { false, true }) { var d = PowerReferee.Draw(r, k / 4000f, t); seen |= d == off || d == Power.None || !Enum.IsDefined(typeof(Power), d); } yield return ($"{off} switched off is never drawn", !seen, "4001 rolls, leading and trailing"); }
        foreach (Power one in new[] { Power.Slippery, Power.Wind, Power.Shield, Power.Turbo }) { var r = Usual(); r.on = (byte)(1 << (int)one); yield return ($"only {one} switched on: always drawn", Enumerable.Range(0, 1001).All(k => PowerReferee.Draw(r, k / 1000f, false) == one), ""); }
        { var r = Usual(); r.on = 0; var z = Usual(); z.wSlippery = z.wWind = z.wShield = z.wTurbo = 0; bool none = Enumerable.Range(0, 1001).All(k => PowerReferee.Draw(r, k / 1000f, true) == Power.None); var zero = PowerReferee.Draw(z, .5f, false); var b = new Board(4, r: r); b.Go(30); yield return ("all switched off: nobody gets anything, nothing breaks", none && b.Count(Deal.Received) == 0 && b.acts.Count == 0, $"all weights 0 gives {zero}"); }
        {
            var r = Usual(); r.wSlippery = 1; r.wWind = 2; r.wShield = 3; r.wTurbo = 4; const int n = 20000;
            foreach (bool trails in new[] { false, true })
            {
                var c = new int[5]; for (int k = 0; k < n; k++) c[(int)PowerReferee.Draw(r, (k + .5f) / n, trails)]++; float f = trails ? 1.5f : 1, sum = 3 + 7 * f; var want = new[] { 0, 1 / sum, 2 / sum, 3 * f / sum, 4 * f / sum };
                yield return ($"the weights 1:2:3:4 {(trails ? "with 1.5 for a trailing rider" : "of a leading rider")}", Enumerable.Range(0, 5).All(i => Mathf.Abs(c[i] / (float)n - want[i]) < .002f), string.Join(" ", c.Select(x => N($"{100f * x / n:0.0}%"))));
            }
        }
        {
            var got = new int[4, 5]; var luck = new System.Random(5); const int races = 3000; for (int k = 0; k < races; k++) { var b = new Board(4, seed: luck.Next()); b.p.dice = () => (float)luck.NextDouble(); b.now = 318; b.Go(.1f); for (int i = 0; i < 4; i++) got[i, (int)b.H(i).holds]++; }
            float Help(int i) => (got[i, 3] + got[i, 4]) / (float)races; yield return ("Shield or Turbo: place 1 two of three (no Wind), 2 half, 3 more often, 4 three of four (no Slippery)", Mathf.Abs(Help(0) - 2 / 3f) < .03f && Mathf.Abs(Help(1) - .5f) < .03f && Mathf.Abs(Help(2) - .6f) < .03f && Mathf.Abs(Help(3) - .75f) < .03f, N($"{Help(0):P1} {Help(1):P1} {Help(2):P1} {Help(3):P1} in {races} races, wanted 67 50 60 75"));
            yield return ("the leader never gets Wind Blast, the last never Slippery Cheese, both appear elsewhere", got[0, (int)Power.Wind] == 0 && got[3, (int)Power.Slippery] == 0 && got[0, (int)Power.Slippery] > 0 && got[3, (int)Power.Wind] > 0 && got[1, (int)Power.Wind] > 0 && got[2, (int)Power.Slippery] > 0, $"Wind by place {got[0, 2]} {got[1, 2]} {got[2, 2]} {got[3, 2]}, Slippery {got[0, 1]} {got[1, 1]} {got[2, 1]} {got[3, 1]}");
            bool Only(Power one, bool first, bool last) { var w = Usual(); w.on = (byte)(1 << (int)one); return Enumerable.Range(0, 1001).All(k => PowerReferee.Draw(w, k / 1000f, last, first, last) == one); } yield return ("nothing else switched on: then the leader gets Wind Blast and the last Slippery Cheese after all", Only(Power.Wind, true, false) && Only(Power.Slippery, false, true), "");
        }
    }

    // ---------- the button ----------
    static IEnumerable<(string, bool, string)> Presses()
    {
        { var b = Duel(1); b.Use(0, Power.Turbo); b.Go(2); yield return ("one press counts once, however often it is reported", b.Count(Deal.Used) == 1 && b.H(0).holds == Power.None, b.Said); }
        { var b = Duel(1); b.Use(0, Power.Turbo); b.Tick(); b.Give(0, Power.Shield); b.s[0].press--; b.s[0].presses = Power.Shield; b.s[0].pressedAt = b.now; b.Go(1); yield return ("an old press number does nothing", b.H(0).holds == Power.Shield && b.Count(Deal.Used) == 1, b.Said); }
        { var b = Duel(1); b.Give(0, Power.Turbo); b.s[0].press += 5; b.s[0].pressedAt = b.now; b.s[0].presses = Power.Turbo; b.Go(1); yield return ("lost presses in between: the newest counts, once", b.Count(Deal.Used) == 1, b.Said); }
        { var b = Duel(1); b.Give(0, Power.Shield); b.Press(0, Power.Turbo); b.Go(1); yield return ("another power claimed than held: refused, the held one stays", b.Count(Deal.Used) == 0 && b.H(0).holds == Power.Shield && b.H(0).turboTo == 0, b.Said); }
        { var b = Duel(1); foreach (Power w in Enum.GetValues(typeof(Power))) { b.Press(0, w); b.Go(.2f); } yield return ("pressing with an empty hand does nothing", b.Count(Deal.Used) == 0 && b.H(0).turboTo == 0 && b.H(0).shieldTo == 0 && b.p.traps.All(t => t.id == 0), b.Said); }
        {
            string broke = "none"; var b = Duel(2); try { foreach (int n in new[] { int.MinValue, -1, 0, int.MaxValue }) { b.Give(0, Power.Turbo); b.s[0].press = b.s[0].pressedAt = n; b.s[0].presses = (Power)200; b.Go(.1f); } b.s[1].at = new Vector3(float.NaN, float.PositiveInfinity, 0); b.s[1].along = float.NaN; b.s[1].deck = 99; b.s[1].falls = -7; b.Use(0, Power.Wind); b.Go(1); b.Use(0, Power.Slippery); b.Go(1); } catch (Exception e) { broke = e.GetType().Name; }
            yield return ("rubbish numbers from another game break nothing", broke == "none" && b.Count(Deal.Used, (Power)200) == 0 && b.p.traps.All(t => float.IsFinite(t.at.x + t.at.y + t.at.z + t.yaw)), $"error: {broke}");
        }
        { var b = new Board(1); b.now = -100; b.Give(0, Power.Turbo); b.Press(0, Power.Turbo); b.Go(2); yield return ("nothing works before Go", b.Count(Deal.Used) == 0, b.Said); }
        { var b = Duel(1); b.Use(0, Power.Turbo); b.Go(2.9f); bool on = b.H(0).turboTo > b.now; b.Go(.3f); yield return ("Turbo lasts 3 s and says when it ends", on && b.H(0).turboTo <= b.now && b.Count(Deal.Expired, Power.Turbo) == 1 && Mathf.Abs(b.When(Deal.Expired) - b.When(Deal.Used) - 96) <= 1, $"{(b.When(Deal.Expired) - b.When(Deal.Used)) / 32f:0.00} s"); }
    }

    // ---------- a press that arrives late ----------
    static IEnumerable<(string, bool, string)> Late()
    {
        foreach (var (late, counts) in new[] { (.3f, true), (1.4f, true), (1.6f, false), (12, false) })
        { var b = Duel(1); b.Go(13); b.Give(0, Power.Turbo); b.Press(0, Power.Turbo); b.s[0].pressedAt -= Mathf.RoundToInt(late * Sec); b.Go(1); yield return (N($"a press that arrives {late:0.0} s late {(counts ? "counts" : "does nothing, the power is kept")}"), counts ? b.Count(Deal.Used) == 1 : b.Count(Deal.Used) == 0 && b.H(0).holds == Power.Turbo && b.Count(Deal.Refused) == 1, b.Said); }
        { var b = Duel(1); b.Give(0, Power.Turbo); b.s[0].racing = false; b.Press(0, Power.Turbo); b.Go(9); b.s[0].racing = true; b.Go(1); bool kept = b.Count(Deal.Used) == 0 && b.H(0).holds == Power.Turbo; b.Press(0, Power.Turbo); b.Go(1); yield return ("pressed, line lost for 9 s, back: nothing fires; a new press then works", kept && b.Count(Deal.Used, Power.Turbo) == 1, b.Said); }
        { var b = Duel(1); b.Give(0, Power.Shield); b.Press(0, Power.Shield); var c = Copy(b.p); var acts = new List<Act>(); int now = b.now + 7 * Sec; for (int k = 0; k < 64; k++) { c.Step(++now, b.s); acts.AddRange(c.news); c.news.Clear(); } yield return ("pressed while the host was leaving, the next host starts 7 s later: nothing fires", acts.All(a => a.deal != Deal.Used) && c.hands[0].holds == Power.Shield && c.hands[0].asked == b.s[0].press, string.Join(", ", acts.Select(a => $"{a.tick}:{a.deal}"))); }
        { var b = Duel(1); b.Give(0, Power.Turbo); b.Press(0, Power.Turbo); b.s[0].pressedAt = int.MaxValue; b.Go(1); yield return ("a press from the future does nothing", b.Count(Deal.Used) == 0 && b.H(0).holds == Power.Turbo, b.Said); }
    }

    // ---------- less turbo before a bend, a softer gust where it is narrow ----------
    static IEnumerable<(string, bool, string)> Gentle()
    {
        static Course.Bit Deck(float x, float z, float yaw, float length, float width) { float a = yaw * Mathf.Deg2Rad; return new Course.Bit { at = new Vector3(x, 0, z), ahead = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)), right = new Vector3(Mathf.Cos(a), 0, -Mathf.Sin(a)), up = Vector3.up, half = length / 2, side = width / 2 }; }
        // 60 m straight, a square, out of its right side, 40 m to the right
        var bend = new Course(new[] { (Deck(0, 30, 0, 60, 8), 0f), (Deck(0, 64.5f, 0, 9, 9), 0f), (Deck(24.5f, 64.5f, 90, 40, 6), 0f) }); float E(float x, float z, float yaw, float v = 7.5f) => PowerReferee.Ease(bend, new Vector3(x, .5f, z), -1, yaw, v);
        yield return ("turbo: all of it on a straight", E(0, 20, 0) == 1 && E(0, 20, 10) == 1 && E(0, 45, 0, 12.5f) == 1, N($"{E(0, 20, 0)} {E(0, 20, 10)} {E(0, 45, 0, 12.5f)}"));
        yield return ("turbo: nothing extra close before a right-angled bend, in it, and until the wheel looks along the way", E(0, 59, 0) == 0 && E(0, 64, 45) == 0 && E(8, 64.5f, 30) == 0, N($"{E(0, 59, 0)} {E(0, 64, 45)} {E(8, 64.5f, 30)}"));
        yield return ("turbo: back after the bend", E(12, 64.5f, 88) == 1, N($"{E(12, 64.5f, 88)}")); yield return ("turbo: a faster wheel eases earlier", E(0, 54, 0) == 1 && E(0, 54, 0, 12.5f) == 0, N($"{E(0, 54, 0)} {E(0, 54, 0, 12.5f)}"));
        { bool ok = true; for (float z = 0; z < 70; z += .5f) for (int yaw = -180; yaw <= 180; yaw += 15) foreach (float v in new[] { 0f, 6, 15 }) { float e = E(0, z, yaw, v); ok &= e >= 0 && e <= 1; } ok &= PowerReferee.Ease(bend, new Vector3(float.NaN, 0, 0), 9, float.NaN, float.NaN) is var n && !(n < 0) && !(n > 1); yield return ("turbo: never below the normal speed and never above turbo", ok, ""); }

        // rider 1 on a deck this wide, 5 m before the next one
        (int way, string said) Blown(float width, float next, float x = 0)
        {
            var c = new Course(new[] { (Deck(0, 6, 0, 12, 8), 0f), (Deck(0, 42, 0, 60, width), 0f), (Deck(0, 102, 0, 60, next), 0f), (Deck(0, 138, 0, 12, 9), 0f) }); var b = new Board(2, c); b.Go(1); b.Quiet(); b.At(0, 61); b.At(1, 67, x); b.Use(0, Power.Wind); b.Go(1.2f); return (b.acts.Where(a => a.deal == Deal.Hit).Select(a => (int)a.way).DefaultIfEmpty(0).First(), b.Said);
        }
        { var a = Blown(9, 9); var l = Blown(9, 9, 1); var r = Blown(9, 9, -1); yield return ("wind: the full push where it is wide, towards the side with more room", Mathf.Abs(a.way) == 100 && l.way == -100 && r.way == 100, $"{a.way} {l.way} {r.way}; {a.said}"); }
        { var a = Blown(4, 4); yield return ("wind: softer on a deck of 4 m", Mathf.Abs(a.way) is >= 40 and <= 60, $"{a.way}; {a.said}"); }
        { var a = Blown(8, 2.4f); yield return ("wind: softer just before a narrow deck", Mathf.Abs(a.way) is >= 30 and <= 50, $"{a.way}; {a.said}"); }
    }

    // ---------- Wind Blast ----------
    static IEnumerable<(string, bool, string)> Winds()
    {
        Board Blow(float ahead, Action<Board> how = null, float seconds = 1.2f) { var b = Duel(); b.At(0, 40); b.At(1, 40 + ahead); how?.Invoke(b); b.Go(.2f); b.Use(0, Power.Wind); b.Go(seconds); return b; }
        { var b = Blow(6); yield return ("wind: a warning, then the hit 0.7 s later", b.Count(Deal.Warned, Power.Wind, 0, 1) == 1 && b.Count(Deal.Hit, Power.Wind, 0, 1) == 1 && Mathf.Abs(b.When(Deal.Hit) - b.When(Deal.Warned) - 22.4f) < 1.5f && b.H(0).holds == Power.None && b.H(1).windAt <= b.now, b.Said); int hit = b.When(Deal.Hit); yield return ("a hit is followed by 3 s without sabotage", Mathf.Abs(b.H(1).safeTo - hit - 96) <= 1, $"{(b.H(1).safeTo - hit) / 32f:0.00} s"); }
        foreach (float far in new[] { 3, 9.5f }) { var b = Blow(far); yield return ($"wind reaches {far} m", b.Count(Deal.Hit) == 1, b.Said); }
        (string, bool, string) Kept(string what, Board b) => ($"wind: {what}: no target, the power is kept", b.Count(Deal.NoTarget, Power.Wind, 0) >= 1 && b.Count(Deal.Warned) == 0 && b.Count(Deal.Hit) == 0 && b.H(0).holds == Power.Wind, b.Said);
        yield return Kept("13 m ahead", Blow(13)); yield return Kept("behind", Blow(-6)); yield return Kept("finished", Blow(6, b => b.s[1].racing = false)); yield return Kept("in the air", Blow(6, b => b.s[1].grounded = false)); yield return Kept("lying down", Blow(6, b => b.s[1].toppled = true)); yield return Kept("already close to toppling", Blow(6, b => b.s[1].critical = true)); yield return Kept("safe after a respawn", Blow(6, b => { b.Go(.1f); b.s[1].falls++; }));
        { var b = Duel(); b.At(1, 200.5f); b.At(0, 194); b.Go(.2f); b.Use(0, Power.Wind); b.Go(1.2f); yield return ("wind: nobody is blown just before a gap", b.Count(Deal.Hit) == 0 && b.H(0).holds == Power.Wind, b.Said); }
        { var b = Duel(4); b.At(0, 40); b.At(1, 49); b.At(2, 44); b.At(3, 30); b.Go(.2f); b.Use(0, Power.Wind); b.Go(1.2f); yield return ("wind takes the nearest one ahead", b.Count(Deal.Hit, Power.Wind, 0, 2) == 1 && b.Count(Deal.Hit) == 1, b.Said); }
        { var b = Duel(3); b.At(0, 40); b.At(1, 45); b.At(2, 48); b.s[1].grounded = false; b.Go(.2f); b.Use(0, Power.Wind); b.Go(1.2f); yield return ("wind passes over one it may not hit, to the next", b.Count(Deal.Hit, Power.Wind, 0, 2) == 1, b.Said); }
        foreach (var (what, how) in new (string, Action<Board>)[] { ("jumped", b => b.s[1].grounded = false), ("fell over", b => b.s[1].toppled = true), ("got close to toppling", b => b.s[1].critical = true), ("fell and is back", b => b.s[1].falls++) })
        { var b = Blow(6, seconds: .3f); how(b); b.Go(1); yield return ($"wind arrives at somebody who {what} meanwhile: spared", b.Count(Deal.Spared, Power.Wind, 0, 1) == 1 && b.Count(Deal.Hit) == 0, b.Said); }
        { var b = Blow(6, seconds: .3f); b.s[1].racing = false; b.Go(1); yield return ("wind arrives at somebody who has finished meanwhile: no hit", b.Count(Deal.Hit) == 0, b.Said); }
        { var b = Blow(6, seconds: .3f); b.s[0].racing = false; b.Go(1); yield return ("wind on its way arrives although its sender is home", b.Count(Deal.Hit) + b.Count(Deal.Spared) == 1, b.Said); }
        { var b = Blow(6); b.Use(0, Power.Wind); b.Go(1); bool no = b.Count(Deal.Hit) == 1 && b.H(0).holds == Power.Wind; b.Go(2.5f); b.Press(0, Power.Wind); b.Go(1); yield return ("no second gust during the 3 s, afterwards it works again", no && b.Count(Deal.Hit) == 2, b.Said); }
    }

    // ---------- Slippery Cheese ----------
    static IEnumerable<(string, bool, string)> Traps()
    {
        // rider 0 rolls at 6 m/s from 30 m and drops its trap at 48 m
        Board Drop(int riders = 2, float gone = .5f) { var b = Duel(riders); b.At(0, 30); for (int i = 1; i < riders; i++) b.At(i, 14 - 2 * i); b.v[0] = 6; b.Go(3); b.Use(0, Power.Slippery); b.Go(gone); return b; }
        Trap The(Board b) => b.p.traps.FirstOrDefault(t => t.There(b.now));
        { var b = Drop(); var t = The(b); float back = 48 - t.at.z; yield return ("trap: lies on the deck, behind the rider", b.Count(Deal.Used, Power.Slippery, 0) == 1 && t.id != 0 && t.owner == 0 && back is > 0 and < 8 && Mathf.Abs(t.at.y) < .3f && b.H(0).holds == Power.None, $"{back:0.0} m behind, {t.at.y:0.00} m above the deck"); }
        { var b = Drop(); var t = The(b); b.At(1, t.at.z - 3, t.at.x); b.v[1] = 6; b.Go(1); yield return ("trap: slips whoever rolls over it, for 2 s, once", b.Count(Deal.Hit, Power.Slippery, 0, 1) == 1 && Mathf.Abs(b.H(1).slipTo - b.When(Deal.Hit) - 64) <= 1 && b.H(1).safeTo - b.When(Deal.Hit) >= 95 && The(b).id == 0, $"{(b.H(1).slipTo - b.When(Deal.Hit)) / 32f:0.00} s slippery, {(b.H(1).safeTo - b.When(Deal.Hit)) / 32f:0.00} s safe"); }
        { var b = Drop(3); var t = The(b); b.At(1, t.at.z - 3, t.at.x); b.At(2, t.at.z - 4, t.at.x); b.v[1] = b.v[2] = 6; b.Go(1.5f); yield return ("trap: the second rider over it finds nothing", b.Count(Deal.Hit) == 1 && b.H(2).slipTo == 0, b.Said); }
        { var b = Drop(3); var t = The(b); b.At(1, t.at.z - 3, t.at.x); b.At(2, t.at.z - 3, t.at.x); b.v[1] = b.v[2] = 6; b.Go(1.5f); yield return ("trap: two at the same moment, still only one", b.Count(Deal.Hit) == 1, b.Said); }
        { var b = Drop(); var t = The(b); b.v[0] = 0; b.Go(.2f); b.At(0, t.at.z - 3, t.at.x); b.v[0] = 6; b.Go(1); yield return ("trap: harmless to its owner", b.Count(Deal.Hit) == 0 && b.H(0).slipTo == 0 && The(b).id == t.id, b.Said); }
        { var b = Drop(); b.Go(7.3f); bool there = The(b).id != 0; b.Go(.4f); yield return ("trap: gone after 8 s", there && The(b).id == 0 && Mathf.Abs(b.When(Deal.Expired, Power.Slippery) - b.When(Deal.Used) - 256) <= 1, $"{(b.When(Deal.Expired, Power.Slippery) - b.When(Deal.Used)) / 32f:0.00} s"); }
        { var b = Drop(); var t = The(b); b.At(1, t.at.z - 3, t.at.x); b.v[1] = 6; b.s[1].grounded = false; b.Go(1); yield return ("trap: nothing happens in the air above it", b.Count(Deal.Hit) == 0 && The(b).id == t.id, b.Said); }
        { var b = Drop(); var t = The(b); b.At(1, t.at.z - 3, t.at.x > 0 ? t.at.x - 1.5f : t.at.x + 1.5f); b.v[1] = 6; b.Go(1); yield return ("trap: 1.5 m beside it is far enough", b.Count(Deal.Hit) == 0, b.Said); }
        { var b = Drop(); var t = The(b); b.At(1, t.at.z - 1.1f, t.at.x); b.Tick(); b.At(1, t.at.z + 1.1f, t.at.x); b.Tick(); yield return ("trap: judged on the way between two reports, not only at them", b.Count(Deal.Hit) == 1, b.Said); }
        { var b = Drop(); var t = The(b); b.At(1, t.at.z + 5, t.at.x); b.Tick(); b.At(1, 14, 0); b.s[1].falls++; b.Go(.3f); yield return ("trap: a respawn does not roll over what lies between", b.Count(Deal.Hit) == 0, b.Said); }
        { var b = Drop(); var t = The(b); b.At(1, t.at.z - 3, t.at.x); b.Tick(); b.s[1].falls++; b.v[1] = 6; b.Go(1); yield return ("trap: cannot hurt right after a respawn", b.Count(Deal.Hit) == 0 && b.H(1).slipTo == 0, b.Said); }
        { var b = Duel(1); b.At(0, 2); b.v[0] = 2; b.Go(1); b.Use(0, Power.Slippery); b.Go(.3f); var t = The(b); yield return ("trap: none on the start deck; without room the power is kept", t.id == 0 && b.Count(Deal.NoRoom, Power.Slippery, 0) >= 1 && b.H(0).holds == Power.Slippery || t.id != 0 && t.at.z > 12, b.Said); }
        { var b = Duel(1); b.Use(0, Power.Slippery); b.s[0].grounded = false; b.Go(.5f); var t = The(b); yield return ("trap: pressed in the air, it lies on a deck or is kept", t.id == 0 ? b.H(0).holds == Power.Slippery : Mathf.Abs(t.at.y) < .3f, b.Said); }
        { var b = Duel(4); b.v[0] = b.v[1] = b.v[2] = b.v[3] = 6; for (int i = 0; i < 4; i++) b.At(i, 14 + i); bool ok = true; for (int k = 0; k < 14; k++) { b.Go(.4f); b.Use(k % 4, Power.Slippery); ok &= b.p.traps.Length == Room.Traps; } b.Go(.1f); int lie = b.p.traps.Count(t => t.There(b.now)), used = b.Count(Deal.Used, Power.Slippery); yield return ("more traps asked for than there is room: nothing is lost or broken", ok && lie <= Room.Traps && b.p.traps.Where(t => t.id != 0).Select(t => t.id).Distinct().Count() == b.p.traps.Count(t => t.id != 0), $"{used} dropped, {lie} lying"); }
    }

    // ---------- Cheese Shield ----------
    static IEnumerable<(string, bool, string)> Shields()
    {
        Board Two() { var b = Duel(); b.At(0, 40); b.At(1, 46); b.Go(.1f); return b; }
        { var b = Duel(1); b.Use(0, Power.Shield); b.Go(4.9f); bool on = b.H(0).shieldTo > b.now; b.Go(.3f); yield return ("shield: 5 s, then it says that it ends", on && b.H(0).shieldTo <= b.now && Mathf.Abs(b.When(Deal.Expired, Power.Shield) - b.When(Deal.Used) - 160) <= 1, $"{(b.When(Deal.Expired) - b.When(Deal.Used)) / 32f:0.00} s"); }
        { var b = Two(); b.Use(1, Power.Shield); b.Go(.3f); b.Use(0, Power.Wind); b.Go(1.2f); yield return ("shield blocks wind", b.Count(Deal.Blocked, Power.Wind, 0, 1) == 1 && b.Count(Deal.Hit) == 0, b.Said); }
        { var b = Two(); b.Use(0, Power.Wind); b.Go(.4f); b.Use(1, Power.Shield); b.Go(1); yield return ("shield raised during the warning still blocks", b.Count(Deal.Blocked, Power.Wind, 0, 1) == 1 && b.Count(Deal.Hit) == 0, b.Said); }
        { var b = Two(); b.Use(1, Power.Shield); b.Go(4.8f); b.Use(0, Power.Wind); b.Go(1.2f); yield return ("shield ends during the warning: the wind hits", b.Count(Deal.Hit) == 1 && b.Count(Deal.Blocked) == 0, b.Said); }
        { var b = Duel(); b.At(0, 30); b.At(1, 14); b.v[0] = 6; b.Go(3); b.Use(0, Power.Slippery); b.Go(.5f); var t = b.p.traps.First(x => x.There(b.now)); b.Use(1, Power.Shield); b.At(1, t.at.z - 3, t.at.x); b.v[1] = 6; b.Go(1); yield return ("shield blocks a trap, which is used up", b.Count(Deal.Blocked, Power.Slippery, 0, 1) == 1 && b.Count(Deal.Hit) == 0 && b.H(1).slipTo == 0 && !b.p.traps.Any(x => x.There(b.now)), b.Said); }
        { var b = Duel(3); b.At(0, 40); b.At(1, 46); b.At(2, 38); b.Go(.1f); b.Use(1, Power.Shield); b.Go(.2f); b.Use(0, Power.Wind); b.Go(1); b.Use(2, Power.Wind); b.Go(1); yield return ("shield stands for its whole time, not for one attack", b.Count(Deal.Hit, to: 1) == 0 && b.Count(Deal.Blocked, to: 1) >= 1, b.Said); }
        { var b = Duel(1); b.Use(0, Power.Shield); b.Go(.5f); b.s[0].falls++; b.Go(.5f); yield return ("shield does not stop a fall from being seen", b.H(0).falls == b.s[0].falls, ""); }
    }

    // ---------- all together ----------
    static IEnumerable<(string, bool, string)> Mixed()
    {
        { var b = Duel(3); b.At(0, 40); b.At(1, 40, 2); b.At(2, 46); b.Go(.1f); b.Use(0, Power.Wind); b.Use(1, Power.Wind); b.Go(1.5f); int kept = (b.H(0).holds == Power.Wind ? 1 : 0) + (b.H(1).holds == Power.Wind ? 1 : 0); yield return ("two gusts at one rider in the same moment: one hits", b.Count(Deal.Hit, to: 2) == 1, $"{b.Said}; {kept} kept"); }
        { var b = Duel(2); b.At(0, 40); b.At(1, 40.3f); b.Go(.1f); b.Use(0, Power.Wind); b.Use(1, Power.Wind); b.Go(1.5f); yield return ("two riders blow at each other side by side: each is hit at most once", b.Count(Deal.Hit, to: 0) <= 1 && b.Count(Deal.Hit, to: 1) <= 1, b.Said); }
        {
            var b = Duel(3); b.At(0, 30); b.At(1, 14); b.At(2, 13); b.v[0] = 6; b.Go(3); b.Use(0, Power.Slippery); b.Go(.5f); var t = b.p.traps.First(x => x.There(b.now)); b.At(1, t.at.z - 4.4f, t.at.x); b.At(2, t.at.z - 9, 3); b.v[1] = 6; b.Go(.05f); b.Use(2, Power.Wind); b.Go(2);
            yield return ("wind and trap reach one rider together: only one takes effect", b.Count(Deal.Hit, to: 1) == 1, b.Said);
        }
        { var b = Duel(); b.At(0, 30); b.At(1, 14); b.v[0] = 6; b.Go(3); b.Use(0, Power.Slippery); b.Go(.5f); var t = b.p.traps.First(x => x.There(b.now)); b.At(1, t.at.z - 1.5f, t.at.x); b.v[1] = 6; b.Go(.5f); bool slips = b.H(1).slipTo > b.now; b.Use(1, Power.Turbo); b.Go(.2f); yield return ("Turbo can be used on slippery cheese", slips && b.H(1).turboTo > b.now && b.H(1).slipTo > b.now, b.Said); }
        { var b = Duel(1); b.Use(0, Power.Turbo); b.Go(.5f); int to = b.H(0).turboTo; b.Use(0, Power.Turbo); b.Go(.1f); yield return ("a second Turbo never lasts longer than its own 3 s", b.H(0).turboTo - b.now <= 96, $"{to}, then {b.H(0).turboTo}"); }

        int races = 200, hits = 0, blocked = 0, used = 0; var wrong = new List<string>();
        for (int k = 0; k < races; k++) { var b = Storm(k, out var w); wrong.AddRange(w); hits += b.Count(Deal.Hit); blocked += b.Count(Deal.Blocked); used += b.Count(Deal.Used); }
        yield return ($"{races} wild races of 90 s keep every rule", wrong.Count == 0 && hits > races && blocked > 0, $"{used} used, {hits} hits, {blocked} blocked; {string.Join("; ", wrong.Distinct().Take(5))}");
    }

    /// Four riders who fall, jump, topple, vanish, return and press at random, also when they should not. after: what else to do each tick.
    static Board Storm(int seed, out List<string> wrong, Action<Board> after = null, bool luck = false)
    {
        var d = new System.Random(seed); var b = new Board(seed: seed); var bad = new List<string>(); var air = new int[4]; var gone = new int[4]; var slipWas = new int[4]; float R() => (float)d.NextDouble(); for (int i = 0; i < 4; i++) { b.At(i, 3 + i, i - 1.5f); b.v[i] = 5.4f + R(); }
        var before = new Hand[4]; int seen = 0;
        b.each = () =>
        {
            Array.Copy(b.p.hands, before, 4); if (luck) b.p.dice = Luck(b.now);
            for (int i = 0; i < 4; i++)
            {
                if (b.s[i].at.z > 320) b.s[i].racing = false; if (R() < .004f) { b.s[i].falls++; b.At(i, Mathf.Max(3, b.s[i].at.z - 8), 0); } if (R() < .01f) air[i] = b.now + 25; b.s[i].grounded = b.now >= air[i]; b.s[i].toppled = R() < .002f; b.s[i].critical = R() < .01f; b.v[i] = b.s[i].racing ? Mathf.Clamp(b.v[i] + (R() - .5f) * .6f, 4, 10) : 0;
                if (R() < .001f) gone[i] = b.now + 200; if (b.s[i].at.z <= 320) b.s[i].racing = b.now >= gone[i]; if (R() < .03f) { b.s[i].press++; b.s[i].pressedAt = b.now; b.s[i].presses = R() < .8f ? b.H(i).holds : (Power)d.Next(6); }
            }
        };
        for (int t = 0; t < 90 * Sec; t++)
        {
            b.Tick(); foreach (var a in b.acts.Skip(seen))
            {
                if (a.deal == Deal.Hit && a.to is >= 0 and < 4) { var h = before[a.to]; if (h.safeTo > a.tick) bad.Add("a hit on somebody safe"); if (h.shieldTo > a.tick) bad.Add("a hit through a shield"); if (h.slipTo > a.tick) bad.Add("a hit on somebody slipping"); if (!b.s[a.to].racing) bad.Add("a hit on somebody not racing"); if (a.from == a.to) bad.Add("hit by oneself"); if (a.power is not (Power.Wind or Power.Slippery)) bad.Add("a hit by " + a.power); }
                if (a.deal == Deal.Used && a.from is >= 0 and < 4 && before[a.from].holds != a.power) bad.Add("used without holding it");
            }
            seen = b.acts.Count; for (int i = 0; i < 4; i++) { if (b.H(i).drawn < before[i].drawn) bad.Add("a draw taken back"); if (b.H(i).drawn > before[i].drawn + 1 || b.H(i).drawn > before[i].drawn && (before[i].holds != Power.None || !b.s[i].racing)) bad.Add("a power too many"); } if (after != null) after(b);
        }
        var ids = b.acts.Select(a => a.id).ToList(); if (!ids.Zip(ids.Skip(1), (x, y) => y == x + 1).All(x => x)) bad.Add("act numbers are not one after the other");
        foreach (var g in b.acts.Where(a => a.deal == Deal.Hit).GroupBy(a => a.to)) { var l = g.Select(a => a.tick).ToList(); if (l.Zip(l.Skip(1), (x, y) => y - x).Any(x => x < 95)) bad.Add("two hits within 3 s"); }
        for (int i = 0; i < 4; i++)
        {
            int got = b.H(i).drawn, n = b.Count(Deal.Used, from: i) + b.Count(Deal.Warned, from: i) - b.acts.Count(a => a.deal == Deal.Used && a.power == Power.Wind && a.from == i); if (n > got) bad.Add($"{n} used of {got} received"); int last = -1;
            foreach (var a in b.acts) { if (a.from == i && (a.deal == Deal.Used || a.deal == Deal.Warned)) last = a.tick; if (a.deal == Deal.Received && (a.from == i || a.to == i)) { if (a.tick < 319) bad.Add("a power before 10 s"); if (last >= 0 && a.tick < last + 479) bad.Add("a power less than 15 s after the last use"); } }
        }
        wrong = bad; return b;
    }

    // ---------- another host in the middle ----------
    static PowerReferee Copy(PowerReferee a) { var b = new PowerReferee { rules = a.rules, course = a.course, dice = a.dice, act = a.act }; Array.Copy(a.hands, b.hands, 4); Array.Copy(a.traps, b.traps, a.traps.Length); return b; }
    static IEnumerable<(string, bool, string)> Hosts()
    {
        {
            var b = Duel(); b.At(0, 40); b.At(1, 46); b.Go(.1f); b.Use(0, Power.Wind); b.Go(.3f); var c = Copy(b.p); var hit = new List<Act>(); int now = b.now; for (int k = 0; k < 64; k++) { c.Step(++now, b.s); hit.AddRange(c.news); c.news.Clear(); }
            yield return ("new host while the wind is on its way: it still arrives, once", hit.Count(a => a.deal == Deal.Hit) == 1 && hit.Count(a => a.deal is Deal.Used or Deal.Warned) == 0, string.Join(", ", hit.Select(a => $"{a.tick}:{a.deal}")));
        }
        {
            int wrong = 0, races = 60, all = 0, changed = 0; string first = "";
            for (int k = 0; k < races; k++)
            {
                // the race itself has one host. Beside it another game judges the same reports, and is replaced every 5 to 9 s by a new one that knows only what is written in the room
                var plan = new System.Random(k + 77); int next = 0, begun = 0; PowerReferee host = null; var acts = new List<Act>();
                var b = Storm(k, out _, b => { if (host == null) { host = Copy(b.p); begun = b.acts.Count; next = b.now + plan.Next(160, 288); return; } if (b.now >= next) { next = b.now + plan.Next(160, 288); host = Copy(host); changed++; } host.dice = Luck(b.now); host.Step(b.now, b.s); acts.AddRange(host.news); host.news.Clear(); }, true);
                var plain = b.acts.Skip(begun).ToList(); all += plain.Count; string Text(IEnumerable<Act> l) => string.Join(",", l.Select(a => $"{a.id}/{a.tick}/{a.deal}/{a.power}/{a.from}/{a.to}")); if (Text(acts) == Text(plain) && host.hands.SequenceEqual(b.p.hands)) continue;
                wrong++; if (first == "") { int i = acts.Zip(plain, (x, y) => (x.id, x.tick, x.deal, x.to) == (y.id, y.tick, y.deal, y.to)).TakeWhile(x => x).Count(); first = $"; race {k}, act {i}: {(i < acts.Count ? $"{acts[i].tick}:{acts[i].deal} {acts[i].power}" : "none")} instead of {(i < plain.Count ? $"{plain[i].tick}:{plain[i].deal} {plain[i].power}" : "none")}"; }
            }
            yield return ($"a new host again and again: the same race to the last act ({races} races)", wrong == 0, $"{changed} changes of host, {all} acts, {wrong} races differ{first}");
        }
    }
    static Func<float> Luck(int tick) { var d = new System.Random(tick * 7919 + 13); return () => (float)d.NextDouble(); }

    // ---------- the race referee and the faster wheel ----------
    static IEnumerable<(string, bool, string)> Speeds()
    {
        // granted: seconds in which the referee itself has given Turbo Roll. Classic: never.
        (int refused, float along) Ride(float speed, float from, float to, float grantFrom = -1, float grantTo = -1, float delay = 0, int seed = 1, float loss = 0)
        {
            var c = Straight(); var t = new Trail(); var d = new System.Random(seed); float z = 6; int no = 0;
            for (int k = 0; k < 32 * 22; k++) { float at = k / 32f; bool fast = at >= from && at < to; if (k > 0) z += (fast ? speed : 6) / 32; if (z > 300) break; if (d.NextDouble() < loss) continue; if (t.Feed(c, at, new Vector3(0, .5f, z), -1, 0, at + delay, at >= grantFrom && at < grantTo ? 1.25f : 1) != Doubt.None) no++; }
            return (no, t.along);
        }
        { var x = Ride(12.5f, 5, 8, 5, 8); yield return ("race referee: Turbo Roll at 12.5 m/s is accepted when granted", x.refused == 0, $"{x.refused} refused"); }
        { var x = Ride(12.5f, 5.2f, 8.2f, 5, 8, .2f, 3, .05f); yield return ("race referee: the same with 200 ms delay and 5 % loss", x.refused == 0, $"{x.refused} refused"); }
        { var x = Ride(15.5f, 5, 9); yield return ("race referee: 15.5 m/s without Turbo Roll is refused", x.refused > 10, $"{x.refused} refused"); }
        { var x = Ride(15.5f, 9, 13, 5, 8); yield return ("race referee: 15.5 m/s after Turbo Roll has ended is refused", x.refused > 10, $"{x.refused} refused"); }
        { var x = Ride(20, 5, 9, 5, 9); yield return ("race referee: twice the speed is refused even with Turbo Roll", x.refused > 10, $"{x.refused} refused"); }
        { var a = Ride(12.9f, 5, 9); var b = Ride(14.5f, 5, 9); yield return ("race referee: the limits of Classic Race are where they were (13 m/s)", a.refused == 0 && b.refused > 0 && Referee.Fast == 13 && Referee.Slack == 4 && Referee.Early == 1 && Referee.Silence == 1 && Referee.Beside == 6, $"12.9 m/s: {a.refused} refused, 14.5 m/s: {b.refused}"); }
    }

    // ---------- Firebase ----------
    static IEnumerable<(string, bool, string)> Config()
    {
        var all = new MonetizationConfig().ToString().Split(';').Select(x => x.Split('=')).ToDictionary(x => x[0], x => x[1]); string[] keys = all.Keys.Where(k => k.StartsWith("power_") || k.StartsWith("slippery_") || k.StartsWith("wind_") || k.StartsWith("shield_") || k.StartsWith("turbo_")).Where(k => !k.EndsWith("enabled")).ToArray();
        float F(string s) => float.Parse(s, CultureInfo.InvariantCulture); PowerRules Of(string key, string value) => PowerRules.From(MonetizationConfig.Read(k => k == key ? value : null));
        string Bad(PowerRules r) { var l = new List<string>(); void In(string n, float v, float a, float b) { if (!(v >= a && v <= b)) l.Add(N($"{n} {v}")); } In("first", r.first, 1, 120); In("recharge", r.recharge, 1, 120); In("immunity", r.immunity, 1, 30); In("guard", r.guard, .5f, 30); In("shield", r.shield, .5f, 20); In("turbo", r.turbo, .5f, 10); In("turboSpeed", r.turboSpeed, 1, 1.5f); In("trapLife", r.trapLife, 1, 30); In("slip", r.slip, .2f, 5); In("grip", r.grip, .3f, 1); In("range", r.range, 1, 30); In("push", r.push, 0, 3); In("warn", r.warn, .3f, 3); In("behind", r.behind, 1, 5); foreach (float w in new[] { r.wSlippery, r.wWind, r.wShield, r.wTurbo }) In("weight", w, 0, 100); return string.Join(" ", l); }
        { var a = PowerRules.From(new MonetizationConfig()); var b = Usual(); yield return ("config: the built-in rules are those of the brief", a.Equals(b), a.Equals(b) ? "" : $"on {a.on} first {a.first} recharge {a.recharge} immunity {a.immunity} guard {a.guard} shield {a.shield} turbo {a.turbo} x{a.turboSpeed} trap {a.trapLife} slip {a.slip} grip {a.grip} range {a.range} push {a.push} warn {a.warn} weights {a.wSlippery} {a.wWind} {a.wShield} {a.wTurbo} x{a.behind}"); }
        yield return ("config: all numbers of the powers are there", keys.Length == 18, $"{keys.Length}");
        { var bad = new List<string>(); int n = 0; foreach (string k in keys) foreach (string v in new[] { "", " ", "abc", "NaN", "Infinity", "-Infinity", "-1", "0", "1e9", "-1e30", "1,5", "999999999999999999999", "0x10", "null", "true", "10;turbo=9" }) { n++; string w = Bad(Of(k, v)); if (w != "") bad.Add($"{k}=\"{v}\": {w}"); } yield return ("config: rubbish values never leave sensible bounds", bad.Count == 0, $"{n} values tried; {string.Join("; ", bad.Take(4))}"); }
        { var bad = keys.Where(k => { float usual = F(all[k]); var c = MonetizationConfig.Read(x => x == k ? "abc" : null); return c.ToString() != new MonetizationConfig().ToString() || c.problem == ""; }).ToArray(); yield return ("config: an unreadable number means the built-in one, and is reported", bad.Length == 0, string.Join(" ", bad)); }
        { var c = MonetizationConfig.Read(k => k.EndsWith("_enabled") ? "maybe" : null); yield return ("config: an unreadable switch is off", !c.chaos && !c.chaosQuick && !c.powers && !c.slippery && !c.wind && !c.shield && !c.turbo && PowerRules.From(c).on == 0, c.problem.Length > 80 ? c.problem[..80] : c.problem); }
        { var c = new MonetizationConfig(); yield return ("config: Cheese Chaos is off in a store build until somebody switches it on", !c.chaos && !c.chaosQuick, ""); }
        { var c = MonetizationConfig.Read(k => k switch { "power_recharge_seconds" => "12.5", "turbo_speed_multiplier" => "1.3", "power_weight_turbo" => "0", "wind_blast_enabled" => "false", _ => null }); var r = PowerRules.From(c); yield return ("config: good values arrive in the rules", r.recharge == 12.5f && r.turboSpeed == 1.3f && r.wTurbo == 0 && !r.May(Power.Wind) && r.May(Power.Shield), $"{r.recharge} {r.turboSpeed} {r.wTurbo} {r.on}"); yield return ("config: kept text reads back the same", MonetizationConfig.Parse(c.ToString()).ToString() == c.ToString(), ""); }
        { var was = CultureInfo.CurrentCulture; bool ok; try { CultureInfo.CurrentCulture = new CultureInfo("de-DE"); var c = MonetizationConfig.Read(k => k == "turbo_speed_multiplier" ? "1.3" : null); ok = c.turboSpeed == 1.3f && MonetizationConfig.Parse(c.ToString()).turboSpeed == 1.3f; } finally { CultureInfo.CurrentCulture = was; } yield return ("config: the same on a German phone", ok, ""); }
    }
}

/// When a test pilot uses its power: like a player with some sense, not a perfect one. Shared by the simulation and the copies in a real room.
public static class QaWill
{
    /// held: seconds it has been holding it. behind: metres to the nearest rider behind, or a large number. room: metres of deck left before the next jump. straight: the way ahead bends little.
    public static bool Wants(Power p, float held, bool target, float behind, bool warned, float room, bool straight, bool near) => held > .4f && p switch
    {
        Power.Wind => target, Power.Slippery => behind is > 2 and < 12 || held > 12, Power.Shield => warned || held > 9 && near || held > 16, Power.Turbo => straight && room > 14 || held > 14 && room > 8, _ => false
    };
}
