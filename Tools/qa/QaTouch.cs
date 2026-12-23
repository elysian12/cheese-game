using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

/// Touch controls. The real TouchInput gets made-up fingers and a made-up gravity; the wheel gets only what TouchInput makes of them.
/// touch: layouts on many screens, several fingers, sliding, cancelled touches, letting go, frame rates. riders with QA_SCHEME = Buttons | Stick | Tilt: the simulated players use thumbs. thumbs: a filmed ride (QaProbe film settings) with the fingers shown.
public partial class QaProbe
{
    static readonly string Hands = Environment.GetEnvironmentVariable("QA_SCHEME") ?? "";

    class Glass                                                                     // a phone screen with fingers on it
    {
        readonly TouchInput t; readonly Dictionary<int, Finger> on = new(); readonly Finger[] buf = new Finger[10]; public Vector3 gravity = new(0, -.7f, -.7f);
        public Glass(TouchInput t) => this.t = t;
        public IEnumerable<Vector2> Fingers => on.Values.Select(f => f.at);
        public void Put(int id, Vector2? p)
        {
            bool was = on.TryGetValue(id, out var f) && f.phase != TouchPhase.Ended;
            if (p is { } at) on[id] = new Finger { id = id, at = at, phase = was ? TouchPhase.Moved : TouchPhase.Began }; else if (was) { f.phase = TouchPhase.Ended; on[id] = f; }
        }
        public void Take(int id) { var f = on[id]; f.phase = TouchPhase.Canceled; on[id] = f; }
        public void Vanish(int id) => on.Remove(id);
        public RideInput Frame(float dt)
        {
            int n = 0; foreach (var f in on.Values) buf[n++] = f; t.Step(buf, n, gravity, dt);
            foreach (var id in on.Where(x => x.Value.phase is TouchPhase.Ended or TouchPhase.Canceled).Select(x => x.Key).ToArray()) on.Remove(id);
            foreach (var id in on.Keys.ToArray()) { var f = on[id]; f.phase = TouchPhase.Stationary; on[id] = f; }
            return t.mine;
        }
    }

    /// Turns what a simulated player wants into thumbs. They are not perfect: a thumb needs time to move, wavers, and touch adds a delay of its own.
    class Hand
    {
        public readonly Glass glass; readonly TouchInput t; readonly System.Random rnd; readonly float shake; readonly Queue<(RideInput i, float s)> late = new(); float pos, waver, pedalSince = 9; bool rolled;
        public bool analog => t.Active != Scheme.Buttons;
        const float Lag = .05f;                                                     // screen, system and one frame
        public Hand(TouchInput t, int seed, float shake) { this.t = t; glass = new Glass(t); rnd = new System.Random(seed); this.shake = shake; }
        float Gauss() => Mathf.Sqrt(-2 * Mathf.Log(1 - (float)rnd.NextDouble())) * Mathf.Cos(2 * Mathf.PI * (float)rnd.NextDouble());
        public RideInput Act(RideInput want, float analog, float dt)
        {
            late.Enqueue((want, analog)); (want, analog) = late.Count > Lag / dt ? late.Dequeue() : (default, 0);
            waver += (-waver * 3 + Gauss() * shake * Mathf.Sqrt(6 / dt)) * dt; var a = t.at; pedalSince += dt;
            if (t.Active == Scheme.Buttons) glass.Put(0, want.steer == 0 ? null : want.steer > 0 ? a.steerR : a.steerL);
            else pos = Mathf.Lerp(Mathf.Clamp(analog, -1, 1), pos, Mathf.Exp(-dt / (t.Active == Scheme.Stick ? .06f : .1f)));
            if (t.Active == Scheme.Stick) glass.Put(0, a.stick + new Vector2(Mathf.Clamp(pos + waver, -1, 1), want.sprint ? .85f : want.brake ? -.85f : 0) * a.reach);
            if (t.Active == Scheme.Tilt) { float r = (Mathf.Clamp(pos + waver, -1.2f, 1.2f) * 20) * Mathf.Deg2Rad; glass.gravity = new Vector3(Mathf.Sin(r), -.7f * Mathf.Cos(r), -.7f * Mathf.Cos(r)); }
            Vector2? thumb = want.jump ? a.jump : null;
            if (t.Active != Scheme.Stick)
            {
                Vector2? pedal = want.brake ? a.brake : want.sprint ? a.go : null;
                if (t.Active == Scheme.Tilt) glass.Put(2, pedal);
                else { if (want.jump) rolled = true; else if (rolled && !want.sprint) rolled = false; thumb = rolled ? a.jump : pedal; if (want.jump && !want.sprint) thumb = a.jump; }      // one thumb: rolls from GO onto JUMP
            }
            if (want.jump) tap = .08f; else if ((tap -= dt) > 0 && thumb == null) thumb = a.jump;
            glass.Put(1, thumb); return glass.Frame(dt);
        }
        float tap;
    }

    static TouchInput Phone(CheeseRider r, float w = 2400, float h = 1080, float dpi = 420)
    {
        var t = r.GetComponent<TouchInput>(); Controls.scheme = Enum.Parse<Scheme>(Hands == "" ? "Buttons" : Hands); Controls.neutral = 0; Controls.dead = .12f; Controls.left = false; for (int i = 0; i < 3; i++) Controls.sense[i] = Num("QA_SENSE", 1);
        if (!t.Fed) t.at = TouchLayout.For(new Rect(0, 0, w, h), dpi, Controls.scheme, false); return t;
    }

    IEnumerator Fingers()
    {
        yield return Arena(6, Sky); var r = R; var t = Phone(r); Deck(Sky, 900, 900); Physics.SyncTransforms(); const float dt = 1 / 60f; Glass g = null;
        void New(Scheme s) { t.Release(); Controls.scheme = s; t.at = TouchLayout.For(new Rect(0, 0, 2400, 1080), 420, s, Controls.left); g = new Glass(t); }
        RideInput Run(int n) { RideInput x = default; for (int i = 0; i < n; i++) x = g.Frame(dt); return x; }

        // every button on the screen, none on top of another, none on the balance bar, all big enough
        var screens = new (string n, float w, float h, float dpi, Rect safe)[] { ("20:9 phone with a camera hole", 2400, 1080, 420, new Rect(118, 0, 2164, 1080)), ("21:9 phone", 2520, 1080, 450, new Rect(90, 0, 2340, 1017)), ("16:9 small phone", 1280, 720, 320, new Rect(0, 0, 1280, 720)), ("16:9 old phone", 1920, 1080, 480, new Rect(0, 0, 1920, 1080)), ("notch on one side", 2340, 1080, 400, new Rect(132, 63, 2208, 1017)), ("16:10 tablet", 2560, 1600, 280, new Rect(0, 48, 2560, 1552)), ("4:3 tablet", 2048, 1536, 264, new Rect(0, 0, 2048, 1536)), ("foldable, open", 2176, 1812, 374, new Rect(0, 0, 2176, 1812)), ("unknown size", 1600, 720, 0, new Rect(0, 0, 1600, 720)) };
        foreach (var (n, w, h, dpi, safe) in screens)
        {
            var bad = new List<string>(); float mm = 99, close = 99;
            foreach (Scheme s in Enum.GetValues(typeof(Scheme))) foreach (bool left in new[] { false, true })
            {
                var a = TouchLayout.For(safe, dpi, s, left); var c = new List<(string, Vector2, float)> { ("jump", a.jump, a.big), ("pause", a.pause, 34 * a.u) };
                if (s == Scheme.Buttons) { c.Add(("left", a.steerL, a.small)); c.Add(("right", a.steerR, a.small)); if (a.steerL.x >= a.steerR.x) bad.Add("arrows swapped"); } if (s == Scheme.Stick) c.Add(("stick", a.stick, a.reach * 1.25f)); else { c.Add(("go", a.go, a.small)); c.Add(("brake", a.brake, a.small)); }
                foreach (var (m, p, rad) in c) if (p.x - rad < safe.xMin - .5f || p.x + rad > safe.xMax + .5f || p.y - rad < safe.yMin - .5f || p.y + rad > safe.yMax + .5f) bad.Add($"{s} {m} off the safe area");
                for (int i = 0; i < c.Count; i++) for (int j = 0; j < i; j++) { float room = (c[i].Item2 - c[j].Item2).magnitude - c[i].Item3 - c[j].Item3; close = Mathf.Min(close, room / a.u / 10); if (room < 0) bad.Add($"{s} {c[i].Item1} on {c[j].Item1}"); }
                float k = h / 720; var bar = new Rect(w / 2 - 146 * k, 27 * k, 292 * k, 30 * k); foreach (var (m, p, rad) in c) { Vector2 near = new(Mathf.Clamp(p.x, bar.xMin, bar.xMax), Mathf.Clamp(p.y, bar.yMin, bar.yMax)); if ((p - near).magnitude < rad) bad.Add($"{s} {m} on the balance bar"); }
                if (dpi > 0) mm = Mathf.Min(mm, a.small * 2 / dpi * 25.4f);
            }
            Check($"Layout: {n}", bad.Count == 0 && mm > 9, $"{w}x{h}, smallest riding button {(dpi > 0 ? $"{mm:F1} mm" : "?")} {string.Join(", ", bad.Distinct())}");
        }

        New(Scheme.Buttons); g.Put(0, t.at.steerL); var x = Run(1); Check("Buttons: steers in the frame of the touch", x.steer == -1, $"{x.steer}"); g.Put(1, t.at.jump); x = Run(1); Check("Buttons: steer and jump together", x.steer == -1 && x.jump, $"steer {x.steer}, jump {x.jump}");
        g.Put(0, t.at.steerR); x = Run(1); Check("Buttons: thumb slides to the other arrow", x.steer == 1, $"{x.steer}"); g.Put(0, null); g.Put(1, null); x = Run(20); Check("Buttons: letting go stops everything", x.steer == 0 && !x.jump && !x.brake && !x.sprint, "");
        g.Put(0, t.at.steerL); g.Put(3, t.at.steerR); x = Run(1); Check("Buttons: both arrows cancel out", x.steer == 0, ""); g.Put(0, null); g.Put(3, null); Run(1);
        g.Put(0, t.at.steerL); g.Put(1, t.at.go); x = Run(40); bool fast = x.sprint; g.Put(1, t.at.jump); x = Run(1); bool leap = x.jump && x.sprint && x.steer == -1; x = Run(30); Check("Buttons: thumb rolls from GO onto JUMP, sprint goes on, one jump", fast && leap && x.sprint && !x.jump, $"fast {fast}, leap {leap}, after {x.sprint} {x.jump}"); g.Put(1, null); x = Run(10); bool on = x.sprint; x = Run(6); Check("Buttons: sprint outlives its button by about 0.2 s only", on && !x.sprint, ""); g.Put(0, null); Run(1);
        g.Put(1, t.at.go); Run(5); g.Put(1, null); Run(2); g.Put(1, t.at.jump); x = Run(1); Check("Buttons: lift GO, tap JUMP, still sprinting", x.jump && x.sprint, ""); g.Put(1, null); Run(30);
        g.Put(1, t.at.go); g.Put(2, t.at.brake); x = Run(1); Check("Buttons: brake beats GO", x.brake && !x.sprint, ""); g.Put(1, null); g.Put(2, null); Run(30);
        g.Put(5, new Vector2(1200, 900)); g.Put(6, new Vector2(700, 1000)); x = Run(3); Check("Buttons: touches elsewhere do nothing", x.steer == 0 && !x.jump && !x.brake && !x.sprint, ""); g.Put(5, null); g.Put(6, null); Run(1);
        g.Put(0, t.at.steerL); g.Put(1, t.at.jump); g.Take(1); x = Run(1); Check("Cancelled touch is not a tap", !x.jump && x.steer == -1, ""); g.Take(0); x = Run(1); Check("Cancelled touch lets go", x.steer == 0, "");
        g.Put(0, t.at.steerL); g.Put(1, t.at.brake); Run(2); g.Vanish(0); g.Vanish(1); x = Run(1); Check("A finger that vanishes without a word is let go", x.steer == 0 && !x.brake, "");
        g.Put(0, t.at.steerL); g.Put(1, t.at.go); Run(5); t.Release(); x = Run(20); Check("After a pause a finger still down does nothing until lifted", x.steer == 0 && !x.sprint, ""); g.Put(0, null); g.Put(1, null); Run(1); g.Put(0, t.at.steerL); x = Run(1); Check("...and then works again", x.steer == -1, "");
        New(Scheme.Buttons); for (int i = 0; i < 12; i++) g.Put(i < 9 ? i : 8, t.at.steerL + Vector2.up * i); x = Run(2); Check("Nine fingers at once", x.steer == -1, $"{x.steer}");

        Controls.left = true; New(Scheme.Buttons); g.Put(0, t.at.steerL); g.Put(1, t.at.jump); x = Run(1); Check("Left-handed: mirrored, left is still left", x.steer == -1 && x.jump && t.at.jump.x < 1200 && t.at.steerL.x > 1200, ""); Controls.left = false;

        New(Scheme.Stick); Vector2 home = new(420, 380); float R1(float v) { g.Put(0, home + Vector2.right * v * t.at.reach); return Run(1).steer; }
        R1(0); float half = R1(.56f), small = R1(.1f), full = R1(1); Check("Stick: starts wherever the thumb lands; dead zone, half, full", small == 0 && Mathf.Abs(half - .5f) < .01f && Mathf.Abs(full - 1) < .001f, $"{small:F2} {half:F2} {full:F2}");
        R1(3); float back = R1(2.3f); Check("Stick: the ring follows a far thumb, so turning back works at once", back < .35f, $"{back:F2} after moving back 0.7 of the way"); g.Put(0, null); Run(1);
        g.Put(0, home); Run(1); g.Put(0, home + new Vector2(.5f, .8f) * t.at.reach); g.Put(1, t.at.jump); x = Run(1); Check("Stick: forward, steering and jump together", x.sprint && x.steer > .3f && x.jump, $"steer {x.steer:F2}"); g.Put(0, home + new Vector2(0, -.8f) * t.at.reach); x = Run(1); Check("Stick: back brakes", x.brake && !x.sprint, ""); g.Put(0, null); g.Put(1, null); Run(1);
        Controls.sense[1] = 1.5f; R1(0); float eager = R1(.56f); Controls.sense[1] = .5f; float calm = R1(.56f); Controls.sense[1] = 1; Check("Stick: sensitivity", Mathf.Abs(eager - .75f) < .01f && Mathf.Abs(calm - .25f) < .01f, $"{calm:F2} to {eager:F2} at half way");

        New(Scheme.Tilt); void Lean(float deg, float pitch = 45) { float a = deg * Mathf.Deg2Rad, p = pitch * Mathf.Deg2Rad; g.gravity = new Vector3(Mathf.Sin(a), -Mathf.Cos(a) * Mathf.Sin(p), -Mathf.Cos(a) * Mathf.Cos(p)); }
        Lean(20); float right = Run(60).steer; Lean(-20); float leftward = Run(60).steer; Lean(1.5f); float rest = Run(60).steer; Check("Tilt: 20 degrees is full, a little is nothing", Mathf.Abs(right - 1) < .01f && Mathf.Abs(leftward + 1) < .01f && rest == 0, $"{leftward:F2} {rest:F2} {right:F2}");
        var pitches = new[] { 5f, 30, 60, 89 }.Select(p => { Lean(10, p); return Run(60).steer; }).ToArray(); Check("Tilt: the same lying flat or held upright", pitches.Max() - pitches.Min() < .01f, string.Join(" ", pitches.Select(p => p.ToString("F2"))));
        Controls.neutral = 12; Lean(12); float mid = Run(60).steer; Lean(22); float tilted = Run(60).steer; Controls.neutral = 0; Check("Tilt: calibrated middle", mid == 0 && Mathf.Abs(tilted - pitches[0]) < .02f, $"{mid:F2} {tilted:F2}");
        var rates = new[] { 30, 60, 120 }.Select(f => { Lean(0); Run(60); Lean(15); float s = 0; for (int i = 0; i < f / 10; i++) s = g.Frame(1f / f).steer; return s; }).ToArray(); Check("Tilt: smoothing is the same at 30, 60 and 120 frames a second", rates.Max() - rates.Min() < .02f, string.Join(" ", rates.Select(p => p.ToString("F3"))));
        Lean(0); Run(60); Lean(20); int f90 = 0; while (g.Frame(dt).steer < .87f && f90 < 60) f90++; Check("Tilt: follows within 0.15 s", f90 * dt < .15f, $"90 % after {f90 * dt * 1000:F0} ms");
        g.Put(1, t.at.jump); g.Put(2, t.at.brake); x = Run(1); Check("Tilt: brake and jump by touch while tilting", x.jump && x.brake && x.steer > .9f, ""); g.gravity = Vector3.zero; g.Put(1, null); g.Put(2, null); x = Run(20); Check("Tilt: a dead sensor does not steer", x.steer == 0, "");
        t.noTilt = true; Check("Tilt: without a sensor the arrows come back", t.Active == Scheme.Buttons, ""); New(Scheme.Buttons); g.Put(0, t.at.steerL); x = Run(1); Check("...and steer", x.steer == -1, ""); t.noTilt = false;

        // on the wheel: the same thumbs at 30, 60 and 120 frames a second; a tap a little early still jumps; nothing allocated
        New(Scheme.Buttons); var ends = new List<Vector3>(); foreach (int fps in new[] { 30, 60, 120 }) { Reset(r, 6, Sky); New(Scheme.Buttons); for (int i = 0; i < fps * 3; i++) { float s = i / (float)fps; g.Put(0, s < .299f ? t.at.steerR : s is > .999f and < 1.299f ? t.at.steerL : null); g.Put(1, s is > .499f and < 1.899f ? t.at.go : s is > 1.899f and < 2.199f ? t.at.jump : null); r.input = g.Frame(1f / fps); r.Advance(1f / fps); } ends.Add(r.transform.position); }
        float apart = ends.Max(a => ends.Max(b => Vector3.Distance(a, b))); Check("Same thumbs, same ride at 30, 60 and 120 frames a second", apart < .6f, $"{apart * 100:F0} cm apart after 3 s and {ends[0].z - Sky.z:F0} m: {string.Join(" ", ends.Select(V))}");
        float early = 0; for (float e = .02f; e < .5f; e += .02f) { Reset(r, 6, Sky); New(Scheme.Buttons); int jumps = 0; Action<RideEvent, float> count = (k, _) => { if (k == RideEvent.Jump) { jumps++; typeof(TouchInput).GetField("jumpLeft", Any).SetValue(t, 0f); } }; r.Happened += count; float air = 2 * r.settings.jumpSpeed / r.settings.gravity; for (float s = 0; s < 1.6f; s += dt) { g.Put(1, s < .05f || s > air - e && s < air - e + .05f ? t.at.jump : null); r.input = g.Frame(dt); r.Advance(dt); } r.Happened -= count; if (jumps == 2) early = e; } Check("A jump tapped before landing still counts", early is > .12f and < .3f, $"up to {early:F2} s early (keyboard 0.12)");
        New(Scheme.Stick); g.Put(0, home); g.Put(1, t.at.jump); Run(5); var raw = new[] { new Finger { id = 0, at = home, phase = TouchPhase.Moved }, new Finger { id = 1, at = t.at.jump, phase = TouchPhase.Moved } }; long before = GC.GetAllocatedBytesForCurrentThread(); for (int i = 0; i < 1000; i++) t.Step(raw, 2, g.gravity, dt); long used = GC.GetAllocatedBytesForCurrentThread() - before; Check("No memory allocated by reading fingers", used == 0, $"{used} bytes in 1000 frames");
    }

    // ---- a ride by simulated thumbs in real frames, for the film ----
    [DefaultExecutionOrder(-50)]
    class Thumbs : MonoBehaviour
    {
        public Player player; public Glass glass; public CheeseRider rider; static Texture2D dot; readonly Dictionary<int, float> x = new();
        void Update() { if (rider.finished) { rider.input = default; return; } player.Drive(Time.deltaTime); }
        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || rider.finished) return; GUI.depth = -5; float r = Screen.height * .035f;
            if (!dot) { const int N = 64; dot = new Texture2D(N, N); for (int i = 0; i < N * N; i++) { float d = new Vector2(i % N - 31.5f, i / N - 31.5f).magnitude / 32; dot.SetPixel(i % N, i / N, new Color(1, 1, 1, d > .98f ? 0 : d > .8f ? .95f : .35f)); } dot.Apply(); }
            foreach (var p in glass.Fingers) GUI.DrawTexture(new Rect(p.x - r, Screen.height - p.y - r, 2 * r, 2 * r), dot);
        }
    }
    IEnumerator Filmed()
    {
        Directory.CreateDirectory(Out + "/frames"); var r = R; r.autopilot = true; var t = r.GetComponent<TouchInput>(); t.Fed = true; Phone(r); Controls.opacity = Num("QA_OPACITY", .75f); yield return null;
        if (Environment.GetEnvironmentVariable("QA_LEFT") == "1") { Controls.left = true; yield return null; }
        var bot = r.gameObject.AddComponent<AutoPlay>(); bot.enabled = false; bot.Setup();
        if (Environment.GetEnvironmentVariable("QA_FROM") is { } from) { var d = Find(bot, from); Put(r, d.transform.position - d.transform.forward * (d.length / 2 - 1.5f) + Vector3.up * .53f, d.transform.eulerAngles.y); r.speed = r.settings.cruiseSpeed; bot.at = bot.Where(d); r.cam.GetComponent<RideCamera>().Cut(); }
        var hand = new Hand(t, 5, .04f); var p = new Player(r, bot, (int)Num("QA_SEED", 1), Num("QA_REACT", .16f), Num("QA_REACT", .16f) > .25f ? .07f : .02f, Num("QA_REACT", .16f) > .25f ? .14f : .05f) { hand = hand }; var th = r.gameObject.AddComponent<Thumbs>(); th.player = p; th.rider = r; th.glass = hand.glass;
        if (Environment.GetEnvironmentVariable("QA_MUSIC") != null) MusicAt(Num("QA_MUSIC", 0));
        using var tape = new Tape(); int last = (int)(Num("QA_SECS", 6) * 60), still = (int)Num("QA_STILL", -1), skip = (int)(Num("QA_SKIP", 0) * 60);
        for (int f = -skip; f < last; f++)
        {
            yield return new WaitForEndOfFrame(); tape.Frame(f >= 0); if (f < 0 || still >= 0 && f != still) continue;
            var pic = ScreenCapture.CaptureScreenshotAsTexture(); File.WriteAllBytes($"{Out}/{(still >= 0 ? "still.png" : $"frames/{f:0000}.jpg")}", still >= 0 ? pic.EncodeToPNG() : pic.EncodeToJPG(94)); Destroy(pic); if (still >= 0) break;
        }
        Line($"falls {r.falls}, finished {r.finished}, last deck {bot.course[bot.at].name}"); tape.Save($"{Out}/sound.wav");
    }
}
