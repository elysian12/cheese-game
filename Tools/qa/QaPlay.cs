using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

/// Gameplay measurements. They step the real rider directly (CheeseRider.Advance), so a whole ride takes a fraction of a second.
/// play: movement, balance, jumps, edges, falls. riders: simulated players with reaction time, keys only. rates: real frames at QA_FPS.
public partial class QaProbe
{
    static float Num(string name, float other) => float.TryParse(Environment.GetEnvironmentVariable(name), out var v) ? v : other;
    static readonly Vector3 Sky = new(0, 500, 0);
    readonly List<GameObject> made = new();

    static void Tweak(CheeseRider r) { foreach (var kv in (Environment.GetEnvironmentVariable("QA_RIDE") ?? "").Split(',').Where(x => x != "").Select(x => x.Split('='))) { var f = typeof(RideSettings).GetField(kv[0]); f.SetValue(r.settings, Convert.ChangeType(float.Parse(kv[1]), f.FieldType)); } }

    Platform Deck(Vector3 top, float width, float length)
    {
        var g = new GameObject("TestDeck"); g.transform.position = top; var b = g.AddComponent<BoxCollider>(); b.size = new Vector3(width, .4f, length); b.center = Vector3.down * .2f;
        var p = g.AddComponent<Platform>(); p.width = width; p.length = length; made.Add(g); return p;
    }

    /// A fresh rider rolling at the given speed on a test deck far above the level.
    IEnumerator Arena(float speed, Vector3 at)
    {
        foreach (var g in made) if (g) DestroyImmediate(g); made.Clear();
        SceneManager.LoadScene(Level); yield return null; yield return null;
        var r = R; Tweak(r); r.enabled = false; r.autopilot = true; r.cam.GetComponent<RideCamera>().enabled = false; Put(r, at + Vector3.up * .52f, 0); r.speed = speed;
    }

    static readonly System.Reflection.BindingFlags Any = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
    static void Set(CheeseRider r, string f, object v) => typeof(CheeseRider).GetField(f, Any).SetValue(r, v);
    static T Get<T>(CheeseRider r, string f) => (T)typeof(CheeseRider).GetField(f, Any).GetValue(r);

    void Reset(CheeseRider r, float speed, Vector3 at)
    {
        Put(r, at + Vector3.up * .5f, 0); r.speed = speed; r.balance = default; r.falls = 0; r.input = default; r.finished = false; r.grounded = true; r.floor = null; r.runTime = 0;
        Set(r, "vy", 0f); Set(r, "turnRate", 0f); Set(r, "toppleTime", -1f); Set(r, "shield", 0f); Set(r, "sinceJump", 1f); Set(r, "sinceGrounded", 0f); Set(r, "airTime", 0f); Set(r, "groundY", at.y + .5f); Set(r, "offCourse", false); Set(r, "lastFloor", null); Set(r, "scrambled", false);
        Physics.SyncTransforms();
        for (int i = 0; i < 6; i++) r.Advance(1 / 60f);
    }

    IEnumerator Play()
    {
        yield return Arena(6, Sky); var r = R; var s = r.settings; Line($"# preset {s.name}");
        Deck(Sky, 900, 900); Physics.SyncTransforms(); const float dt = 1 / 120f; int Frames(float t) => Mathf.RoundToInt(t / dt);
        void Hold(float v) { r.input.sprint = v > s.cruiseSpeed + .1f; r.input.brake = v < s.cruiseSpeed - .1f; r.speed = v; }   // keeps an in-between speed
        float Until(Func<bool> done, float most = 6) { float t = 0; while (!done() && t < most) { r.Advance(dt); t += dt; } return t; }

        Reset(r, 0, Sky); float go = Until(() => r.speed >= s.cruiseSpeed - .01f); r.input.sprint = true; float fast = Until(() => r.speed >= s.sprintSpeed - .01f); r.input.sprint = false; float ease = Until(() => r.speed <= s.cruiseSpeed + .01f); r.input.brake = true; float slow = Until(() => r.speed <= s.brakeSpeed + .01f);
        Line($"speed: stop to cruise {go:F2} s, cruise to sprint {fast:F2} s, sprint to cruise {ease:F2} s, cruise to brake speed {slow:F2} s");

        foreach (float v in new[] { s.brakeSpeed, 4, s.cruiseSpeed, s.sprintSpeed })
        {
            Reset(r, v, Sky); r.input.steer = 1; float un = -1, cr = -1, to = -1; for (float t = 0; t < 4 && to < 0; t += dt) { Hold(v); r.Advance(dt); if (un < 0 && r.balance.State != BalanceState.Stable) un = t; if (cr < 0 && r.balance.State == BalanceState.Critical) cr = t; if (r.Toppled) to = t; }
            float lim = to < 0 ? 3 : to;
            bool Saves(float held, float then) { Reset(r, v, Sky); for (float t = 0; t < held + 4; t += dt) { Hold(v); r.input.steer = t < held ? 1 : then; r.Advance(dt); if (r.Toppled || r.falls > 0) return false; if (t > held && r.balance.Lean < .08f) return true; } return false; }
            float Last(float then) { float best = 0; for (float h = .02f; h <= lim; h += .02f) if (Saves(h, then)) best = h; return best; }
            Reset(r, v, Sky); for (int i = 0; i < Frames(.2f); i++) { Hold(v); r.input.steer = 1; r.Advance(dt); } float peak = 0; r.input.steer = 0; for (int i = 0; i < Frames(1.5f); i++) { Hold(v); r.Advance(dt); peak = Mathf.Max(peak, r.balance.Lean); } float tap = Mathf.DeltaAngle(0, r.transform.eulerAngles.y);
            Reset(r, v, Sky); float most = Mathf.Min(s.stableLean, .5f), y0 = 0; for (int i = 0; i < Frames(2.5f); i++) { Hold(v); r.input.steer = Mathf.Clamp((most - r.balance.Lean) * 8 - r.balance.Rate, -1, 1); if (i == Frames(1.5f)) y0 = r.transform.eulerAngles.y; r.Advance(dt); } float rate = Mathf.Abs(Mathf.DeltaAngle(y0, r.transform.eulerAngles.y)) * Mathf.Deg2Rad;
            Line($"at {v:F1} m/s: steering held: unstable {un:F2} s, critical {cr:F2} s, topples {to:F2} s | recovers alone if released by {Last(0):F2} s, if countered by {Last(-1):F2} s | 0.2 s tap: lean {peak:F2}, turns {tap:F1} deg | turning radius at lean {most:F2}: {v / rate:F1} m");
        }

        foreach (float v in new[] { s.brakeSpeed, s.cruiseSpeed, s.sprintSpeed })
        {
            Reset(r, v, Sky); for (int i = 0; i < Frames(.4f); i++) { Hold(v); r.input.steer = 1; r.Advance(dt); } float lean = r.balance.Lean, over = 0, t0 = 0, h = r.transform.eulerAngles.y; bool up = false;
            for (float t = 0; t < 2 && !up; t += dt) { Hold(v); r.input.steer = -1; r.Advance(dt); over = Mathf.Max(over, Mathf.DeltaAngle(h, r.transform.eulerAngles.y)); if (r.balance.Lean <= 0) { up = true; t0 = t; } }
            Line($"sudden change at {v:F1} m/s: from lean {lean:F2} to upright {t0:F2} s after the reversal, carries on turning {over:F1} deg, toppled {r.Toppled}");
        }

        // held until critical, then steered back: how far off course does the save leave you?
        foreach (var level in new[] { BalanceState.Unstable, BalanceState.Critical }) foreach (float v in new[] { s.brakeSpeed, s.cruiseSpeed })
        {
            Reset(r, v, Sky); float t = 0, back = 0, wide = 0; Vector3 a = r.transform.position; while (r.balance.State != level && t < 4) { Hold(v); r.input.steer = 1; r.Advance(dt); t += dt; }
            while (back < 4 && (back == 0 || r.balance.Lean > .08f)) { Hold(v); r.input.steer = -1; r.Advance(dt); back += dt; } float drift = r.transform.position.x - a.x, turned = Mathf.DeltaAngle(0, r.transform.eulerAngles.y);
            for (float w = 0; w < 4 && Mathf.DeltaAngle(0, r.transform.eulerAngles.y) > 3; w += dt) { Hold(v); float e = -Mathf.DeltaAngle(0, r.transform.eulerAngles.y) * Mathf.Deg2Rad, want = Mathf.Clamp(e * 1.2f, -.4f, .4f); r.input.steer = Mathf.Clamp((want - r.balance.Lean - r.balance.Rate * .15f) * 6, -1, 1); r.Advance(dt); wide = Mathf.Max(wide, r.transform.position.x - a.x); }
            Line($"save from {level} at {v:F1} m/s: reached after {t:F2} s, upright {back:F2} s later, by then {turned:F0} deg and {drift:F1} m off course; back on heading at most {wide:F1} m to the side");
        }

        // jumps, at three frame rates, taking off at different moments of a step
        foreach (float v in new[] { s.cruiseSpeed, s.sprintSpeed })
        {
            var lens = new List<float>(); var tops = new List<float>(); var airs = new List<float>();
            foreach (int fps in new[] { 30, 60, 120 }) for (int k = 0; k < 5; k++)
            {
                Reset(r, v, Sky); for (int i = 0; i < 4 + k; i++) { Hold(v); r.Advance(1f / fps); }
                Vector3 a = r.transform.position; float top = 0; r.input.jump = true; Hold(v); r.Advance(1f / fps); r.input.jump = false; int n = 1; while (!r.grounded && n < 400) { top = Mathf.Max(top, r.transform.position.y - a.y); Hold(v); r.Advance(1f / fps); n++; }
                lens.Add(r.transform.position.z - a.z); tops.Add(top); airs.Add(n / (float)fps);
            }
            Line($"jump at {v:F1} m/s: length {lens.Min():F2} to {lens.Max():F2} m, height {tops.Min():F2} to {tops.Max():F2} m, air {airs.Min():F2} to {airs.Max():F2} s over 30/60/120 fps");
        }
        Reset(r, s.cruiseSpeed, Sky); int took = 0; float was = 0; for (int i = 0; i < 60 * 8; i++) { r.input.jump = true; r.Advance(1 / 60f); float vy = Get<float>(r, "vy"); if (vy > was + 3) took++; was = vy; }
        Line($"jump hammered every frame for 8 s: {took} jumps, {8f / took:F2} s apart (one jump lasts {2 * s.jumpSpeed / s.gravity:F2} s, so none in the air)");
        Reset(r, s.cruiseSpeed, Sky); r.input = default; float hop = 0; int hops = 0; for (int j = 0; j < 5; j++) { r.input.jump = true; float z = r.transform.position.z; r.Advance(dt); r.input.jump = false; while (!r.grounded) r.Advance(dt); hop = r.transform.position.z - z; hops++; }
        Line($"five jumps in a row: all landed {r.falls == 0 && hops == 5}, speed after {r.speed:F2} m/s, last length {hop:F2} m");
        Reset(r, s.cruiseSpeed, Sky); r.input.jump = true; r.Advance(dt); r.input.jump = false; r.input.steer = 1; while (!r.grounded && r.falls == 0) r.Advance(dt); Line($"steering held through a jump: turned {Mathf.DeltaAngle(0, r.transform.eulerAngles.y):F1} deg, sideways {r.transform.position.x:F2} m, lean at landing {r.balance.Lean:F2}, speed {r.speed:F2}");
        Reset(r, s.cruiseSpeed, Sky); for (int i = 0; i < 100; i++) r.Advance(1 / 60f); long before = GC.GetAllocatedBytesForCurrentThread(); for (int i = 0; i < 1000; i++) r.Advance(1 / 60f); Line($"memory allocated by 1000 frames of riding: {GC.GetAllocatedBytesForCurrentThread() - before} bytes");
        DestroyImmediate(made[0]); made.Clear();

        // the edge: how late and how early a press still counts
        Deck(Sky, 6, 40); var far = Deck(Sky + Vector3.down * 30, 200, 200); Physics.SyncTransforms(); Vector3 near = Sky + Vector3.forward * 17;
        bool Jumped(float after) { Reset(r, s.cruiseSpeed, near); float t = -99; bool up = false; for (int i = 0; i < 400; i++) { if (t < -9 && !r.grounded) t = 0; if (t > -9) t += dt; r.input.jump = t >= after && t < after + dt * 1.01f; r.Advance(dt); if (Get<float>(r, "vy") > 3) up = true; } return up; }
        float late = 0; for (float a = 0; a < .4f; a += .01f) if (Jumped(a)) late = a; Line($"late jump still works up to {late:F2} s after the edge ({late * s.cruiseSpeed:F2} m at cruise)");
        float early = 0; for (float e = .01f; e < .4f; e += .01f) { Reset(r, s.cruiseSpeed, Sky + Vector3.back * 10); r.input.jump = true; r.Advance(dt); r.input.jump = false; float land = 2 * s.jumpSpeed / s.gravity; bool again = false, down = false; for (float t = dt; t < 1.5f; t += dt) { r.input.jump = t >= land - e && t < land - e + dt * 1.01f; r.Advance(dt); if (r.grounded) down = true; if (down && Get<float>(r, "vy") > 3) again = true; } if (again) early = e; } Line($"early press is remembered for {early:F2} s before landing");
        float side = 0; for (float x = 2.4f; x < 4; x += .02f) { Reset(r, s.cruiseSpeed, Sky + new Vector3(x, 0, -15)); for (int i = 0; i < 120; i++) r.Advance(dt); if (r.transform.position.y > Sky.y + .4f) side = x; } Line($"rolling along the side: the wheel's middle can be {(side - 3) * 100:F0} cm past the edge of the deck");
        DestroyImmediate(made[0]); DestroyImmediate(made[1]); made.Clear();

        // the longest gap that can be jumped from the very edge onto a level deck
        foreach (float v in new[] { s.cruiseSpeed, s.sprintSpeed })
        {
            float best = 0, clean = 0;
            for (float gap = 3; gap < 13; gap += .05f)
            {
                var a = Deck(Sky, 6, 40); var b = Deck(Sky + Vector3.forward * (40 + gap), 6, 40); Physics.SyncTransforms(); Reset(r, v, Sky + Vector3.forward * 15); bool pressed = false, helped = false;
                for (int i = 0; i < 480 && r.falls == 0; i++) { Hold(v); r.input.jump = !pressed && r.transform.position.z >= 20 - v * dt; pressed |= r.input.jump; r.Advance(dt); helped |= Get<bool>(r, "scrambled"); if (r.grounded && r.transform.position.z > 20 + gap + 1) break; }
                bool ok = r.falls == 0 && r.grounded && r.transform.position.y > Sky.y + .4f && r.transform.position.z > 20 + gap; if (ok) best = gap; if (ok && !helped) clean = gap; DestroyImmediate(a.gameObject); DestroyImmediate(b.gameObject); made.Clear();
            }
            Line($"longest gap at {v:F1} m/s: {best:F2} m (without the edge scramble {clean:F2} m)");
        }

        // hung on the front edge: let go at every height around the deck's top, rolling at it
        int hung = 0, over2 = 0, tries = 0; for (float y = -.5f; y < .1f; y += .01f) { var a = Deck(Sky, 6, 20); Physics.SyncTransforms(); Reset(r, s.cruiseSpeed, Sky + new Vector3(0, y, -10.9f)); Put(r, Sky + new Vector3(0, .5f + y, -10.6f), 0); r.grounded = false; Set(r, "vy", -1f); r.falls = 0; for (int i = 0; i < 180 && r.falls == 0; i++) r.Advance(1 / 60f); tries++; float z = r.transform.position.z; if (r.falls == 0 && z < -9 && r.grounded) hung++; if (r.falls > 0 || z > -9) { if (r.falls == 0) over2++; } DestroyImmediate(a.gameObject); made.Clear(); }
        Line($"meeting a deck's front edge at {tries} heights from 50 cm short to 10 cm over: got onto it {over2}, stuck on the edge {hung}, the rest fell and respawned");

        // tunnelling: dropped from high up, and sprinting into the side of a deck, at 30 frames a second
        Deck(Sky, 20, 20); Physics.SyncTransforms(); int through = 0; for (int i = 0; i < 40; i++) { Reset(r, s.sprintSpeed, Sky + new Vector3(0, 40 + i * .37f, -9)); r.speed = .1f; Set(r, "groundY", 999f - 460); r.grounded = false; for (int k = 0; k < 120 && !r.grounded; k++) { r.speed = .1f; r.Advance(1 / 30f); Set(r, "groundY", r.transform.position.y); } if (!r.grounded || r.transform.position.y < Sky.y + .4f) through++; }
        int inside = 0; for (int i = 0; i < 40; i++) { Reset(r, s.sprintSpeed, Sky + new Vector3(0, -.3f - i * .01f, -12 - i * .02f)); r.grounded = false; for (int k = 0; k < 8; k++) { r.speed = s.sprintSpeed; r.Advance(1 / 30f); } Vector3 p = r.transform.position; if (r.falls == 0 && p.z > -9.9f && p.y < Sky.y + .3f && p.y > Sky.y - .4f) inside++; }
        Line($"tunnelling: fell through {through} of 40 drops from 40 to 54 m, ended inside a deck in {inside} of 40 sprints into its side"); DestroyImmediate(made[0]); made.Clear();

        yield return Falls();
    }

    IEnumerator Falls()
    {
        for (int i = 0; ; i++)
        {
            yield return Arena(6, Sky); var r = R; var s = r.settings; var bot = r.gameObject.AddComponent<AutoPlay>(); bot.enabled = false; bot.Setup(); var cps = bot.course.Where(p => p.checkpoint).ToArray(); if (i >= cps.Length) break;
            var c = cps[i]; const float dt = 1 / 60f; Put(r, c.transform.position + Vector3.up * .55f, c.transform.eulerAngles.y); for (int k = 0; k < 10; k++) r.Advance(dt);
            float Lost(Action how) { int f = r.falls; float t = 0; how(); while (r.falls == f && t < 6) { r.Advance(dt); t += dt; } return t; }
            float off = Lost(() => { Put(r, r.transform.position + r.transform.right * (c.width / 2 + .8f), r.transform.eulerAngles.y); r.input = default; });
            float roll = 0; while (r.speed < s.cruiseSpeed - .01f && roll < 3) { r.Advance(dt); roll += dt; }
            float over = Lost(() => { r.input.brake = true; r.input.steer = 1; r.speed = s.brakeSpeed; });
            r.input.brake = false; int before = r.falls; float held = 0; while (held < .5f) { r.Advance(dt); held += dt; } bool safe = r.falls == before;            // key still held after respawning
            float t = 0; r.input = default; bot.at = bot.Where(c); for (; !r.finished && t < 90; t += dt) { if (r.floor) bot.at = bot.Where(r.floor); bot.Drive(); r.Advance(dt); }
            Line($"checkpoint {c.name}: off the side and back {off:F2} s, rolling again {roll:F2} s, braked and steering held until back {over:F2} s | key held 0.5 s after the respawn: {(safe ? "no fall" : "FELL AGAIN")} | bot then finishes {r.finished} with {r.falls - before} falls");
        }
    }

    /// People press keys, not analogue values; they see late, aim roughly and jump at slightly wrong moments. Seeded, so a run can be repeated.
    class Player
    {
        readonly System.Random rnd; readonly CheeseRider r; readonly AutoPlay bot; readonly float react, jitter, aim; readonly Queue<(float e, float l, float w)> seen = new(); float drift, late; int planned = -1; float key, next;
        public Hand hand;                                                          // thumbs instead of keys
        public Player(CheeseRider r, AutoPlay bot, int seed, float react, float jitter, float aim) { rnd = new System.Random(seed); this.r = r; this.bot = bot; this.react = react; this.jitter = jitter; this.aim = aim; }
        float Gauss() => Mathf.Sqrt(-2 * Mathf.Log(1 - (float)rnd.NextDouble())) * Mathf.Cos(2 * Mathf.PI * (float)rnd.NextDouble());
        public void Drive(float dt) { Keys(dt); if (hand != null) r.input = hand.Act(r.input, wish, dt); }
        public float wish; static readonly float Calm = Num("QA_CALM", .6f), Fix = Num("QA_FIX", 0), See = Num("QA_SEE", .5f), Look = Num("QA_LOOK", .3f);      // how sharply people turn a stick or a phone
        void Keys(float dt)
        {
            if (r.floor) bot.at = bot.Where(r.floor);
            seen.Enqueue((bot.Error(3 + r.speed * (hand != null && hand.analog ? react + Look : react)), r.balance.Lean, r.balance.Rate)); var (e, l, w) = seen.Count > react / dt ? seen.Dequeue() : seen.Peek();
            drift += (-drift * 1.5f + Gauss() * aim * Mathf.Sqrt(3 / dt)) * dt; next -= dt;
            float want = Mathf.Clamp((e + drift) * 1.1f, -.4f, .4f), off = want - (l + w * react * .7f);     // people judge where the lean is going
            float aimed = Mathf.Clamp((e + drift - (l + w * react * .7f) * r.settings.turnPerLean * (react + See)) * Calm, -.4f, .4f); wish = aimed * 1.75f + (aimed - l - w * react * .7f) * Fix;                                        // a stick or a tilted phone: hold about what the lean needs, plus a correction
            if (next <= 0) { float k = off > .13f ? 1 : off < -.13f ? -1 : 0; if (k != key) { key = k; next = .07f; } }     // a key press lasts at least 70 ms
            r.input = new RideInput { steer = key, brake = Mathf.Abs(e) > .75f && r.speed > 4 };
            if (bot.course[bot.at].gate)                                        // sails: judged react seconds late and a little wrongly, so some players roll into them
            {
                if (gate != bot.at) { gate = bot.at; misjudged = Gauss() * jitter * 3; blocked.Clear(); }
                blocked.Enqueue(bot.Blocked(misjudged)); r.input.brake |= blocked.Count > react / dt ? blocked.Dequeue() : blocked.Peek();
            }
            var c = bot.course; int n = bot.at + 1; if (n >= c.Length || bot.Gap(n) <= 0) return;
            r.input.sprint = bot.Gap(n) > 5; if (planned != n) { planned = n; late = Gauss() * jitter; }
            float edge = bot.ToEdge(); r.input.jump = !done && edge < r.speed * (.09f - late); done = r.input.jump || done && (edge < 1.5f || !r.grounded);
        }
        bool done; int gate = -1; float misjudged; readonly Queue<bool> blocked = new();
    }

    IEnumerator Riders()
    {
        int rides = (int)Num("QA_RIDES", 30); const float dt = 1 / 60f; bool named = false;
        foreach (var (who, react, jitter, aim) in new[] { ("practised", .16f, .025f, .05f), ("average", .22f, .045f, .09f), ("newcomer", .3f, .07f, .14f) }.Where(x => (Environment.GetEnvironmentVariable("QA_WHO") ?? x.Item1).Contains(x.Item1)))
        {
            int done = 0; var falls = new List<int>(); var clocks = new List<float>(); int decks = FindObjectsByType<Platform>().Length; float[] at = new float[decks], tilt = new float[3]; var tries = new float[decks]; string[] names = null; int stuck = 0;
            for (int i = 0; i < rides; i++)
            {
                SceneManager.LoadScene(Level); yield return null; yield return null; var r = R; Tweak(r); r.enabled = false; r.cam.GetComponent<RideCamera>().enabled = false; if (!named) { Line($"# preset {r.settings.name}, {rides} rides each"); named = true; }
                var bot = r.gameObject.AddComponent<AutoPlay>(); bot.enabled = false; bot.Setup(); names = bot.course.Select(p => p.name).ToArray(); Player Someone(int seed) => new(r, bot, seed, react, jitter, aim) { hand = Hands == "" ? null : new Hand(Phone(r), seed, aim) }; var p = Someone(1000 + i); int f = 0, same = 0, worst = 0, lastAt = -1, deck = -1; float t = 0;
                for (; !r.finished && t < (Level == "Sky" ? 180 : 300); t += dt)
                {
                    p.Drive(dt); r.Advance(dt); if (i == 0 && t < 4 && Environment.GetEnvironmentVariable("QA_TRACE") != null) Line($"#t {t:F2} x {r.transform.position.x:F2} yaw {Mathf.DeltaAngle(0, r.transform.eulerAngles.y):F1} err {bot.Error():F2} lean {r.balance.Lean:F2} wish {p.wish:F2} steer {r.input.steer:F2} v {r.speed:F1} falls {r.falls}"); if (r.grounded) tilt[(int)r.balance.State] += dt; if (bot.at != deck) { deck = bot.at; tries[deck]++; }
                    if (r.falls > f) { f = r.falls; at[bot.at]++; same = bot.at == lastAt ? same + 1 : 1; lastAt = bot.at; worst = Mathf.Max(worst, same); r.GetComponent<TouchInput>().Release(); p = Someone(1000 + i + f * 7919); deck = -1; }
                }
                if (!r.finished) Line($"#  unfinished {who} {i}: last deck {names[bot.at]}, at {V(r.transform.position)} yaw {r.transform.eulerAngles.y:F0}, speed {r.speed:F1}, grounded {r.grounded}, on {(r.floor ? r.floor.name : "-")}, lean {r.balance.Lean:F2}, falls {r.falls}, brake {r.input.brake}, error {bot.Error():F2}, edge {bot.ToEdge():F1}");
                if (r.finished) { done++; clocks.Add(r.runTime); } falls.Add(r.falls); if (worst >= 4) stuck++;
            }
            falls.Sort(); clocks.Sort(); float all = tilt.Sum();
            Line($"{who}: finished {done}/{rides}, falls median {falls[rides / 2]} mean {falls.Average():F1} worst {falls[^1]}, clean rides {falls.Count(x => x == 0)}, clock median {(clocks.Count > 0 ? clocks[clocks.Count / 2] : 0):F0} s, stable/unstable/critical {tilt[0] / all * 100:F0}/{tilt[1] / all * 100:F0}/{tilt[2] / all * 100:F0} %, fell 4+ times running on one deck in {stuck} rides");
            Line("   falls per 100 visits: " + string.Join(" ", names.Select((n, i) => $"{n}:{at[i] / Mathf.Max(1, tries[i]) * 100:F0}")));
        }
    }

    /// Real frames at 30, 60 or 120 a second: a fixed key script, then a whole bot ride.
    IEnumerator Rates()
    {
        int fps = (int)Num("QA_FPS", 60); Time.captureFramerate = fps; SceneManager.LoadScene(Level); yield return null; yield return null; var r = R; r.autopilot = true; yield return new WaitForEndOfFrame(); Reset(r, 0, Vector3.back * 6);
        float[] steer = { 0, 1, -1, 0, -.4f, .4f, 0 };
        for (int i = 0; i < fps * 3.5f; i++) { int half = i * 2 / fps; r.input = new RideInput { steer = i * 30 / fps % 15 >= 9 ? 0 : steer[half], sprint = half == 3, jump = i == fps * 57 / 30 }; yield return new WaitForEndOfFrame(); if ((i + 1) % (fps / 2) == 0) Line($"{(i + 1) / (float)fps:F1};{V(r.transform.position)};{r.transform.eulerAngles.y:F3};{r.balance.Lean:F4};{r.speed:F3};{r.falls}"); }
        SceneManager.LoadScene(Level); yield return null; yield return null; r = R; r.gameObject.AddComponent<AutoPlay>().benchmark = true; for (int i = 0; i < fps * 90 && !r.finished; i++) yield return null;
        Line($"# bot ride at {fps} fps: finished {r.finished}, falls {r.falls}, clock {r.runTime:F2} s");
    }
}
