using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Unity.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// levels: is the level in QA_SCENE sound? The bot rides both routes, at three frame rates, at other moments of the moving parts and from every checkpoint.
/// flow: saving, unlocking and moving between levels, in two runs of the app (QA_STEP 1, then 2).
public partial class QaProbe
{
    /// A deck by name, or by place on the bot's route: "#3".
    static Platform Find(AutoPlay bot, string s) => s[0] == '#' ? bot.course[int.Parse(s[1..])] : FindObjectsByType<Platform>().First(p => p.name == s);

    // ---------- levels ----------
    CheeseRider rides; AutoPlay driver;
    IEnumerator Ready(bool shortcuts, float clock)
    {
        SceneManager.LoadScene(Level); yield return null; yield return null;
        rides = R; Tweak(rides); rides.enabled = false; rides.clock = clock; rides.cam.GetComponent<RideCamera>().enabled = false;
        driver = rides.gameObject.AddComponent<AutoPlay>(); driver.enabled = false; driver.shortcuts = shortcuts; driver.Setup();
    }

    /// Rides on to the finish. Returns the falls by deck.
    List<string> Ride(float dt, float most = 200)
    {
        var fell = new List<string>(); int f = rides.falls;
        for (float t = 0; !rides.finished && t < most; t += dt)
        {
            if (rides.floor) driver.at = driver.Where(rides.floor); driver.Drive(); rides.Advance(dt);
            if (rides.falls > f) { f = rides.falls; fell.Add(driver.course[driver.at].name); if (fell.Count > 5) break; }
        }
        return fell;
    }
    static string Many(List<string> l) => l.Count == 0 ? "no falls" : "FELL " + string.Join(" ", l.GroupBy(x => x).Select(g => $"{g.Key}:{g.Count()}"));

    IEnumerator Levels()
    {
        yield return Ready(false, 0); var flow = FindAnyObjectByType<LevelFlow>(); var s = rides.settings; float par = flow && flow.level ? flow.level.par : 0;
        var all = FindObjectsByType<Platform>().OrderBy(p => p.index).ToArray(); bool two = all.Any(p => p.joins > 0), moves = all.Any(p => p.slider || p.gate);     // asked now: these decks are gone after the next load
        Line($"# {Level} \"{(flow && flow.level ? flow.level.title : "")}\" preset {s.name}");
        var main = all.Where(p => !p.shortcut).ToArray();
        Check("Level is wired up", flow && flow.level && flow.catalog && flow.rider == rides, flow ? "" : "no LevelFlow in the scene");
        Check("Course is complete", main.Select((p, i) => p.index == i).All(x => x) && main.Count(p => p.finish) == 1 && main[^1].finish && main[0].checkpoint, $"{main.Length} decks, {all.Length - main.Length} shortcut decks, {main.Count(p => p.checkpoint)} checkpoints, {FindObjectsByType<SlidingDeck>().Length} sliding, {FindObjectsByType<SailGate>().Length} sail gates, narrowest {all.Min(p => p.width):F1} m");

        foreach (bool cuts in two ? new[] { false, true } : new[] { false })
        {
            if (cuts) yield return Ready(true, 0);
            string route = cuts ? "shortcut" : "main"; var c = driver.course; int points = 0, marks = c.Count(p => p.checkpoint && p.index > 0), sprints = 0; float tightest = 99; string worst = "-";
            var land = new Dictionary<int, (float front, float side)>();
            rides.Happened += (e, x) =>
            {
                if (e == RideEvent.Checkpoint) points++;
                if (e == RideEvent.Land && rides.floor && !land.ContainsKey(driver.Where(rides.floor))) { var p = rides.floor; Vector3 q = p.transform.InverseTransformPoint(rides.transform.position); Vector3 d = p.transform.InverseTransformDirection(rides.transform.forward); bool across = Mathf.Abs(d.x) > Mathf.Abs(d.z); land[driver.Where(p)] = across ? (p.width / 2 + q.x * Mathf.Sign(d.x), p.length / 2 - Mathf.Abs(q.z)) : (p.length / 2 + q.z, p.width / 2 - Mathf.Abs(q.x)); }     // some shortcuts come in through the side
            };
            var fell = Ride(1 / 60f); float time = rides.runTime;
            Check($"{route}: bot finishes without a fall", rides.finished && fell.Count == 0, $"{(rides.finished ? $"{time:F1} s" : $"stopped on {c[driver.at].name} at {V(rides.transform.position)}")}, {Many(fell)}");
            if (!cuts) Check("Time in range", time is >= 30 and <= 90, $"{time:F1} s, wanted 30 to 90, par {par:F0} s ({(par > 0 ? time / par * 100 : 0):F0} %)");
            Check($"{route}: checkpoints counted", points == marks, $"{points} of {marks}");
            for (int i = 1; i < c.Length; i++)
            {
                if (driver.Gap(i) <= 0) continue;
                Vector3 from = (c[i - 1].slider ? c[i - 1].slider.Home : c[i - 1].transform.position) + driver.Exit(i - 1), to = (c[i].slider ? c[i].slider.Home : c[i].transform.position) - c[i].transform.forward * c[i].length / 2;
                Vector3 a = c[i - 1].slider ? c[i - 1].slider.slide : default, b = c[i].slider ? c[i].slider.slide : default;       // moving decks: the worst moment
                float gap = driver.Gap(i) + Mathf.Abs(a.z) + Mathf.Abs(b.z), rise = to.y - from.y + Mathf.Abs(a.y) + Mathf.Abs(b.y), root = s.jumpSpeed * s.jumpSpeed - 2 * s.gravity * rise;
                bool sprint = driver.Gap(i) > 5; float reach = root < 0 ? 0 : (sprint ? s.sprintSpeed : s.cruiseSpeed) * (s.jumpSpeed + Mathf.Sqrt(root)) / s.gravity, spare = reach - gap; if (sprint) sprints++;
                if (spare < tightest) { tightest = spare; worst = c[i].name; }
                Line($"  jump {c[i - 1].name} > {c[i].name}: gap {gap:F1} m, rise {rise:F1} m, {(sprint ? "sprint" : "cruise")} reach {reach:F1} m, spare {spare:F1} m{(land.TryGetValue(i, out var l) ? $"; landed {l.front:F1} m in, {l.side:F1} m from the side" : "; not landed on")}");
            }
            Check($"{route}: every jump in reach", tightest > .4f, tightest > 98 ? "no jumps" : $"least to spare {tightest:F1} m, at {worst}; {sprints} sprint jumps");
        }

        var other = new List<string>(); int good = 0, runs = 0;
        foreach (var (dt, clock) in new[] { (1 / 30f, 0f), (1 / 120f, 0f) }.Concat(moves ? new[] { (1 / 60f, 1.3f), (1 / 60f, 2.7f), (1 / 60f, 4.1f), (1 / 60f, 5.9f), (1 / 60f, 7.7f) } : new (float, float)[0]))
        { yield return Ready(false, clock); var fell = Ride(dt); runs++; if (rides.finished && fell.Count == 0) good++; else other.Add($"{1 / dt:F0} fps, clock {clock}: {(rides.finished ? "" : "not finished, ")}{Many(fell)}"); }
        Check("Other frame rates and moments", good == runs, $"{good} of {runs} clean {string.Join("; ", other)}");

        foreach (int mark in main.Where(p => p.checkpoint).Select(p => p.index).ToArray())
        {
            yield return Ready(false, 0); var c = driver.course[mark]; const float dt = 1 / 60f;
            Put(rides, c.transform.position + Vector3.up * .55f, c.transform.eulerAngles.y); driver.at = mark; for (int k = 0; k < 10; k++) rides.Advance(dt);
            rides.input = default; Put(rides, rides.transform.position + rides.transform.right * (c.width / 2 + .8f), rides.transform.eulerAngles.y); int before = rides.falls; float back = 0; while (rides.falls == before && back < 6) { rides.Advance(dt); back += dt; }
            Vector3 at = c.transform.InverseTransformPoint(rides.transform.position); for (int k = 0; k < 30; k++) rides.Advance(dt); bool solid = rides.grounded && rides.floor == c && rides.falls == before + 1;
            driver.at = mark; var fell = Ride(dt);
            Check($"Respawn at {c.name}", solid && rides.finished && fell.Count == 0, $"back after {back:F1} s, {at.z + c.length / 2:F1} m from the front edge, {(solid ? "stands on it" : "NOT ON IT")}, rides on to the finish: {rides.finished}, {Many(fell)}");
        }
    }

    // ---------- flow ----------
    static string Kept => $"{Out}/prefs.txt";
    static readonly string[] Fixed = { "last", "dev.allopen", "mute", "volume.Master", "volume.Music", "volume.SFX", "volume.Ambience", "volume.UI" };
    static bool Second => Environment.GetEnvironmentVariable("QA_STEP") == "2";

    /// Before any scene starts: remember every value this test may change, so the second run can put them back. (The test app has its own store anyway.)
    static void Guard()
    {
        if (Second) return;
        Keep(Fixed, false); foreach (var k in Fixed) PlayerPrefs.DeleteKey(k); PlayerPrefs.Save();
    }
    static void Keep(IEnumerable<string> keys, bool add)
    {
        var l = keys.Select(k => { if (!PlayerPrefs.HasKey(k)) return k + "\t-"; float f = PlayerPrefs.GetFloat(k, float.NaN); if (!float.IsNaN(f)) return $"{k}\tf\t{f:R}"; int i = PlayerPrefs.GetInt(k, int.MinValue); return i != int.MinValue ? $"{k}\ti\t{i}" : $"{k}\ts\t{PlayerPrefs.GetString(k)}"; }).ToArray();
        if (add) File.AppendAllLines(Kept, l); else File.WriteAllLines(Kept, l);
    }
    static bool PutBack()
    {
        var kept = File.ReadAllLines(Kept).Select(l => l.Split('\t')).ToArray();
        foreach (var p in kept) { if (p[1] == "-") PlayerPrefs.DeleteKey(p[0]); else if (p[1] == "f") PlayerPrefs.SetFloat(p[0], float.Parse(p[2])); else if (p[1] == "i") PlayerPrefs.SetInt(p[0], int.Parse(p[2])); else PlayerPrefs.SetString(p[0], p[2]); }
        PlayerPrefs.Save(); return kept.All(p => PlayerPrefs.HasKey(p[0]) == (p[1] != "-"));
    }

    static LevelFlow F => FindAnyObjectByType<LevelFlow>();
    static string Now => SceneManager.GetActiveScene().name;
    static void Call(string method, params object[] a) => typeof(LevelFlow).GetMethod(method, Any).Invoke(F, a);
    IEnumerator Until(Func<bool> ok, float most = 8) { for (float end = Time.realtimeSinceStartup + most; !ok() && Time.realtimeSinceStartup < end;) yield return null; yield return null; yield return null; }
    IEnumerator Rolling() => Until(() => F && R && !R.hold && !Curtain.Busy);
    IEnumerator FinishIn(float time)
    {
        var r = R; r.autopilot = true; r.runTime = time; var d = FindObjectsByType<Platform>().First(p => p.finish); Put(r, d.transform.position + Vector3.up * .55f, d.transform.eulerAngles.y); yield return Until(() => r.finished, 3);
    }
    IEnumerator Again() { var old = R; LevelFlow.Restart(); yield return Until(() => R && R != old); yield return Rolling(); }

    IEnumerator Flow()
    {
        if (!F) { yield return new WaitForSecondsRealtime(.5f); if (!Second) SceneManager.LoadScene("Level_01"); else { yield return Until(() => U.menu.Ready); Check("After a restart: menu offers to continue", U.play.label.text == "Continue", U.where.text); Tap(U.play); } } yield return Until(() => F); var c = F.catalog; int n = c.levels.Length;
        if (Second)
        {
            yield return Until(() => Now == c.levels[^1].Scene);
            Check("After a restart: opens the level played last", Now == c.levels[^1].Scene, Now);
            Check("After a restart: best times are kept", c.levels.Select((l, i) => Mathf.Abs(Progress.Best(l) - (i == 0 ? 40 : 50)) < .5f).All(x => x), string.Join(" ", c.levels.Select(l => Progress.Best(l).ToString("F1"))));
            Check("After a restart: all levels are open", Enumerable.Range(0, n).All(i => Progress.Open(c, i)), "");
            Check("After a restart: volume and mute are kept", Mathf.Abs(Sound.Volume("Music") - .4f) < .001f && Sound.Muted, $"music {Sound.Volume("Music")}, muted {Sound.Muted}");
            Progress.Reset(c); Check("Forget all progress", c.levels.All(l => !Progress.Done(l)) && !Progress.Open(c, 1) && Progress.Open(c, 0), "");
            Check("Test values put back", PutBack(), $"{File.ReadAllLines(Kept).Length} values"); yield break;
        }
        Keep(c.levels.Select(l => "best." + l.id), true); foreach (var l in c.levels) PlayerPrefs.DeleteKey("best." + l.id); PlayerPrefs.Save();
        Check("Level names and numbers", c.levels.Select((l, i) => l.number == i + 1 && l.id != "" && Application.CanStreamedLevelBeLoaded(l.Scene)).All(x => x) && c.levels.Select(l => l.id).Distinct().Count() == n, $"{n} levels: {string.Join(", ", c.levels.Select(l => l.id))}");
        Check("First level only at the start", Progress.Open(c, 0) && !Progress.Open(c, 1), "");
        bool held = R.hold; float t0 = Time.time; yield return Rolling(); Check("Countdown holds the wheel", held && R.runTime < .2f, $"rolled after {Time.time - t0:F1} s");
        LevelFlow.Play(n > 2 ? 2 : n - 1); yield return Until(() => Now != "Level_01", 1.5f); Check("Locked level refuses", Now == "Level_01", Now);
        yield return FinishIn(50); float first = Progress.Best(c.levels[0]); Check("Finish saves the time", Mathf.Abs(first - 50) < .5f && LevelFlow.result.record, $"{first:F2} s");
        if (n > 1) Check("Finish opens the next level, not the one after", Progress.Open(c, 1) && (n < 3 || !Progress.Open(c, 2)), "");
        var was = R; LevelFlow.Restart(); yield return Until(() => R && R != was); bool waits = R.hold; yield return Rolling(); Check("Restart: same level, no countdown", Now == "Level_01" && !waits && R.runTime < 1 && R.falls == 0, $"{Now}, clock {R.runTime:F2}");
        yield return FinishIn(60); Check("A slower time is not saved", Progress.Best(c.levels[0]) == first && !LevelFlow.result.record, $"best {Progress.Best(c.levels[0]):F2}");
        yield return Again(); yield return FinishIn(40); Check("A faster time is saved", Mathf.Abs(Progress.Best(c.levels[0]) - 40) < .5f, $"{Progress.Best(c.levels[0]):F2}");
        var order = new List<string>(); bool right = true;
        for (int i = 1; i < n; i++)
        {
            LevelFlow.Play(i); yield return Until(() => Now == c.levels[i].Scene); right &= R.hold; yield return Rolling(); right &= Now == c.levels[i].Scene && Progress.Last == Now && (i + 1 >= n || !Progress.Open(c, i + 1));
            yield return FinishIn(50); right &= i + 1 >= n || Progress.Open(c, i + 1); order.Add($"{Now}{(right ? "" : "!")}");
        }
        Check("Next level: right scene, countdown, opens in order", right, string.Join(" ", order)); Check("Last level says so", LevelFlow.result.last, "");
        Sound.SetVolume("Music", .4f); Sound.Muted = true;
        yield return Events();
    }

    /// Each thing that happens is reported once, not every frame.
    IEnumerator Events()
    {
        LevelFlow.automated = true; const float dt = 1 / 60f; var log = new Dictionary<RideEvent, int>(); CheeseRider r = null;
        IEnumerator On(string scene) { SceneManager.LoadScene(scene); yield return null; yield return null; r = R; r.enabled = false; r.autopilot = true; r.Happened += (e, x) => log[e] = log.GetValueOrDefault(e) + 1; for (int i = 0; i < 30; i++) r.Advance(dt); log.Clear(); }
        void Go(int frames, Func<bool> until = null) { for (int i = 0; i < frames && !(until?.Invoke() ?? false); i++) r.Advance(dt); }
        void Expect(string what, params RideEvent[] once) => Check("Events: " + what, once.All(e => log.GetValueOrDefault(e) == 1) && log.Keys.All(once.Contains), string.Join(" ", log.Select(x => $"{x.Key}:{x.Value}")));
        void On2(Platform p) => Put(r, p.transform.position + Vector3.up * .53f, p.transform.eulerAngles.y);
        yield return On("Level_01"); var top = new Vector3(0, 500, 0); Deck(top, 400, 400); Physics.SyncTransforms();
        Reset(r, 6, top); log.Clear(); r.input.jump = true; r.Advance(dt); r.input.jump = false; Go(120); Expect("a jump", RideEvent.Jump, RideEvent.Land);
        Reset(r, 6, top); log.Clear(); r.input.steer = 1; Go(300, () => r.balance.State == BalanceState.Critical); r.input.steer = -1; Go(200, () => r.balance.Lean < .05f); r.input.steer = 0; Go(90); Expect("a save", RideEvent.Critical, RideEvent.Recover);
        Reset(r, 3, top); log.Clear(); r.input.steer = 1; r.input.brake = true; Go(600, () => r.falls > 0); r.input = default; Expect("a topple", RideEvent.Critical, RideEvent.Topple, RideEvent.Respawn);
        yield return On("Level_01"); var decks = FindObjectsByType<Platform>().Where(p => !p.shortcut).OrderBy(p => p.index).ToArray(); var cp = decks.First(p => p.checkpoint && p.index > 0);
        for (int i = 0; i < 2; i++) { On2(cp); Go(20); } log.Remove(RideEvent.Land); Expect("a checkpoint, touched twice", RideEvent.Checkpoint);
        log.Clear(); Put(r, r.transform.position + Vector3.right * 400, 0); Go(400, () => r.falls > 0); Expect("a fall", RideEvent.Fall, RideEvent.Respawn);
        yield return On("Level_01"); On2(FindObjectsByType<Platform>().First(p => p.finish)); Go(200); log.Remove(RideEvent.Land); Expect("the finish", RideEvent.Finish);
        foreach (var l in Enumerable.Range(1, 10).Select(i => $"Level_{i:00}").Where(Application.CanStreamedLevelBeLoaded))
        {
            yield return On(l); var gate = FindAnyObjectByType<SailGate>(); if (!gate) continue;
            On2(gate.GetComponentInParent<Platform>()); Put(r, gate.transform.position + Vector3.up * .5f, gate.transform.eulerAngles.y); r.grounded = true; for (int i = 0; i < 600 && !log.ContainsKey(RideEvent.Bump); i++) { r.speed = 0; r.Advance(dt); }
            int hits = log.GetValueOrDefault(RideEvent.Bump); Go(30); Check($"Events: a sail in {l}", hits == 1 && log[RideEvent.Bump] == 1, $"pushed {log.GetValueOrDefault(RideEvent.Bump)} time in the next half second"); break;
        }
    }

    // ---------- sound for the film ----------
    static void Mix()
    {
        foreach (var kv in (Environment.GetEnvironmentVariable("QA_MIX") ?? "").Split(',').Where(x => x != "").Select(x => x.Split('='))) ((SoundBank)typeof(Sound).GetField("bank", Any).GetValue(FindAnyObjectByType<Sound>())).mixer.SetFloat(kv[0], float.Parse(kv[1]) < .001f ? -80 : 20 * Mathf.Log10(float.Parse(kv[1])));
    }
    static void MusicAt(float t)
    {
        var it = FindAnyObjectByType<Sound>(); if (!it) return; var on = (int)typeof(Sound).GetField("on", Any).GetValue(it); var src = ((AudioSource[])typeof(Sound).GetField("deck", Any).GetValue(it))[on]; if (src.clip) src.time = t % src.clip.length;
    }

    /// Takes the game's own mix out frame by frame instead of sending it to the speaker.
    class Tape : IDisposable
    {
        readonly List<short> data = new(); readonly int channels; float loudest;
        public Tape() { channels = AudioSettings.speakerMode == AudioSpeakerMode.Mono ? 1 : 2; AudioRenderer.Start(); }
        public void Frame(bool keep)
        {
            int n = AudioRenderer.GetSampleCountForCaptureFrame() * channels; if (n == 0) return; using var b = new NativeArray<float>(n, Allocator.Temp); if (!AudioRenderer.Render(b) || !keep) return;
            foreach (float x in b) { loudest = Mathf.Max(loudest, Mathf.Abs(x)); data.Add((short)(Mathf.Clamp(x, -1, 1) * 32767)); }
        }
        public void Save(string path)
        {
            using var w = new BinaryWriter(File.Create(path)); int rate = AudioSettings.outputSampleRate, size = data.Count * 2; var a = System.Text.Encoding.ASCII;
            w.Write(a.GetBytes("RIFF")); w.Write(36 + size); w.Write(a.GetBytes("WAVEfmt ")); w.Write(16); w.Write((short)1); w.Write((short)channels); w.Write(rate); w.Write(rate * channels * 2); w.Write((short)(channels * 2)); w.Write((short)16); w.Write(a.GetBytes("data")); w.Write(size);
            foreach (short x in data) w.Write(x); Debug.Log($"QA sound {data.Count / channels / (float)rate:F2} s, peak {loudest:F2}");
        }
        public void Dispose() => AudioRenderer.Stop();
    }
}
