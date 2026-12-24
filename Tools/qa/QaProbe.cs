using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.SceneManagement;

/// QA harness. Never put this in the game: copy it into Assets/Scripts of a throwaway clone (QaAudit.cs into Assets/Editor). QA_MODE = trace | tests | perf | keys | capture | view | film | stills | play | riders | rates (QaPlay.cs) | levels | flow (QaLevels.cs) | touch | thumbs (QaTouch.cs), QA_OUT = output folder, QA_SCENE = scene name (Sky, the approved old course, if not given).
[DefaultExecutionOrder(1000)]
public partial class QaProbe : MonoBehaviour
{
    public static readonly string Mode = Environment.GetEnvironmentVariable("QA_MODE") ?? "";
    static readonly string Out = Environment.GetEnvironmentVariable("QA_OUT") ?? ".";
    static readonly string Level = Environment.GetEnvironmentVariable("QA_SCENE") ?? "Sky";
    static CheeseRider R => LevelFlow.It ? LevelFlow.It.rider : FindAnyObjectByType<CheeseRider>();
    readonly StringBuilder log = new();
    int bad;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Boot()
    {
        if (Mode == "") return;
        Application.runInBackground = true; LevelFlow.automated = !Online && Mode is not ("flow" or "pages" or "ui" or "journey" or "money" or "coins" or "cointime") && Level != "Menu"; Save.Use(Env("QA_SAVE", Out)); if (Mode is "flow" or "ui" or "money" or "coins" or "cointime") Guard(); Dressed();
        if (Online) { PlayerPrefs.DeleteKey("ads.config"); RemoteConfigService.Recall(); }               // what config2 set in an earlier run must not count in the next
        if (Mode is "trace" or "tests" or "capture" or "view" or "film" or "stills" or "thumbs") Time.captureFramerate = 60;      // fixed step: both versions get identical frames
        if (Mode == "perf" && Environment.GetEnvironmentVariable("QA_VSYNC") == null) { QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1; }
        DontDestroyOnLoad(new GameObject("QaProbe").AddComponent<QaProbe>().gameObject);
    }

    IEnumerator Start()
    {
        yield return null;
        if (!Online && Mode is not ("flow" or "pages" or "ui" or "journey" or "money" or "coins" or "cointime") && SceneManager.GetActiveScene().name != Level) { SceneManager.LoadScene(Level); yield return null; yield return null; }     // two updates later, exactly as when it was the app's first scene
        if (Mode == "levels") yield return Levels();
        if (Mode == "flow") yield return Flow();
        if (Mode == "pages") yield return Pages();
        if (Mode == "ui") yield return Interface();
        if (Mode == "journey") yield return Env("QA_STORY") is { Length: > 0 } ? CoinStory() : Journey();
        if (Mode == "money") yield return Money();
        if (Mode == "coins") yield return Coins();
        if (Mode == "cointime") CoinTime();
        if (Mode == "net") yield return Together();
        if (Mode == "race") Referees();
        if (Mode == "netrace") yield return NetRace();
        if (Mode == "netquick") yield return NetQuick();
        if (Mode == "netalone") yield return NetAlone();
        if (Mode == "netwalk") yield return NetWalk();
        if (Mode == "netfilm") yield return NetFilm();
        if (Mode == "power") PowerRulesAlone();
        if (Mode == "puddle") yield return Puddle();
        if (Mode == "powerlevel") yield return PowerLevel();
        if (Mode == "balance") yield return BalanceRaces();
        if (Mode == "netchaos") yield return NetChaos();
        if (Mode == "netwish") yield return NetWish();
        if (Mode == "netwalk14") yield return NetWalk14();
        if (Mode == "netfilm14") yield return NetFilm14();
        if (Mode == "rooms") yield return RoomWalk();
        if (Mode == "party") yield return Party();
        if (Mode == "trace") yield return Trace();
        if (Mode == "tests") yield return Tests();
        if (Mode == "perf") yield return Perf();
        if (Mode == "keys") yield return Keys();
        if (Mode == "capture") yield return Capture();
        if (Mode == "view") { yield return View(); SameAtEveryFrameRate(); Wall(); }
        if (Mode is "film" or "stills") yield return Film();
        if (Mode == "play") yield return Play();
        if (Mode == "touch") yield return Fingers();
        if (Mode == "thumbs") yield return Filmed();
        if (Mode == "riders") yield return Riders();
        if (Mode == "rates") yield return Rates();
        if (Mode == "juice") yield return Juice();
        if (Mode == "mend") yield return Mend();
        if (Mode is "batcher" or "framedebug") yield break;
        File.WriteAllText($"{Out}/{Mode}{Env("QA_NAME")}.txt", log.ToString());
        Debug.Log($"QA {Mode} done, {bad} failed");
#if UNITY_EDITOR
        if (Mode == "capture") yield break;                                          // stay in play mode for the Stats and Profiler shots
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit(bad);
#endif
    }

    void Line(string s) { log.AppendLine(s); if (Online) Debug.Log("QA " + s); }
    void Check(string name, bool ok, string detail) { if (!ok) bad++; Line($"{(ok ? "PASS" : "FAIL")} | {name} | {detail}"); }
    static string V(Vector3 v) => $"{v.x:F4},{v.y:F4},{v.z:F4}";

    // ---- identical bot ride, every frame logged after the camera moved ----
    IEnumerator Trace()
    {
        for (int f = 0, tail = 0; f < 6000 && tail < 45; f++)
        {
            var r = R; var c = r.cam.transform;
            Line($"{f};{V(r.transform.position)};{r.transform.eulerAngles.y:F3};{r.balance.Lean:F4};{r.speed:F3};{(r.grounded ? 1 : 0)};{r.falls};{(r.finished ? 1 : 0)};{V(c.position)};{V(c.eulerAngles)}");
            if (r.finished) tail++;
            yield return new WaitForEndOfFrame();
        }
    }

    // ---- scripted checks, driving the same fields the keyboard writes ----
    IEnumerator Fresh() { SceneManager.LoadScene(Level); yield return null; yield return null; R.autopilot = true; for (int i = 0; i < 40; i++) yield return null; }
    static void Put(CheeseRider r, Vector3 p, float yaw) { var b = r.GetComponent<CharacterController>(); b.enabled = false; r.transform.SetPositionAndRotation(p, Quaternion.Euler(0, yaw, 0)); b.enabled = true; }
    static Platform P(string n) => FindObjectsByType<Platform>().First(p => p.name == n);

    IEnumerator Tests()
    {
        const float dt = 1 / 60f;
        yield return Fresh();
        var r = R; Vector3 a = r.transform.position;
        for (int i = 0; i < 30; i++) yield return null;
        Check("Rolls forward by itself", r.transform.position.z - a.z > 1 && Mathf.Abs(r.transform.position.x) < .01f && r.grounded, $"moved {r.transform.position.z - a.z:F3} m in 0.5 s, speed {r.speed:F2}");
        float w0 = r.wheel.localEulerAngles.x; Quaternion q = r.wheel.localRotation; a = r.transform.position; yield return null;
        float turned = Quaternion.Angle(q, r.wheel.localRotation) * Mathf.Deg2Rad * Tuning.WheelRadius, moved = (r.transform.position - a).magnitude;
        Check("Wheel rolls without slipping", Mathf.Abs(turned - moved) < .01f, $"surface {turned:F4} m vs travel {moved:F4} m per frame");

        foreach (int side in new[] { 1, -1 })
        {
            yield return Fresh(); r = R; r.input.steer = side;
            for (int i = 0; i < 20; i++) yield return null;
            Check(side > 0 ? "Steer right" : "Steer left", side * r.balance.Lean > .1f && side * Mathf.DeltaAngle(0, r.transform.eulerAngles.y) > 1, $"lean {r.balance.Lean:F4} rad, yaw {Mathf.DeltaAngle(0, r.transform.eulerAngles.y):F3} deg");
            r.input.steer = 0; for (int i = 0; i < 60 && !(Mathf.Abs(r.balance.Lean) < .02f); i++) yield return null;
            Check("  rights itself when released", Mathf.Abs(r.balance.Lean) < .05f && r.falls == 0, $"lean {r.balance.Lean:F4}");
        }
        yield return Fresh(); r = R; r.input.brake = true; for (int i = 0; i < 50; i++) yield return null;
        Check("Brake speed", Mathf.Abs(r.speed - r.settings.brakeSpeed) < .05f, $"{r.speed:F3} m/s");
        r.input.steer = 1; int t = 0; while (!r.Toppled && r.falls == 0 && t < 300) { t++; yield return null; }
        int topple = t; while (r.falls == 0 && t < 500) { t++; yield return null; }
        Check("Topples when slow and over-leaned, then respawns", r.falls == 1 && Mathf.Abs(r.balance.Lean) < .05f, $"toppled after {topple * dt:F2} s, respawned {(t - topple) * dt:F2} s later");

        yield return Fresh(); r = R; r.input.jump = true; float y0 = r.transform.position.y, top = y0; yield return null; r.input.jump = false; t = 1;
        while (!r.grounded && t < 200) { top = Mathf.Max(top, r.transform.position.y); t++; yield return null; }
        Check("Jump and land", Mathf.Abs(top - y0 - 2.07f) < .12f && r.grounded && r.falls == 0, $"apex {top - y0:F3} m (theory 2.066), air {t * dt:F2} s, landed on {(r.floor ? r.floor.name : "nothing")}");
        yield return Fresh(); r = R; r.input.sprint = true; for (int i = 0; i < 40; i++) yield return null;
        Check("Sprint speed", Mathf.Abs(r.speed - r.settings.sprintSpeed) < .05f, $"{r.speed:F3} m/s");

        yield return Fresh(); r = R; Vector3 home = r.transform.position; Put(r, new Vector3(-30, .5f, 0), 0); t = 0;
        while (r.falls == 0 && t < 400) { t++; yield return null; }
        Check("Fall into the void respawns", r.falls == 1 && r.transform.position.y > 0 && Mathf.Abs(r.transform.position.x) < .1f, $"after {t * dt:F2} s, back at {V(r.transform.position)}");
        yield return Fresh(); r = R; var cp = FindObjectsByType<Platform>().Where(p => p.checkpoint && p.index > 0).OrderBy(p => p.index).First();
        Put(r, cp.transform.position + Vector3.up * .55f, cp.transform.eulerAngles.y); for (int i = 0; i < 10; i++) yield return null;
        Put(r, new Vector3(-30, .5f, 0), 0); t = 0; while (r.falls == 0 && t < 400) { t++; yield return null; }
        Check("Checkpoint respawn", r.falls == 1 && Vector3.Distance(r.transform.position, cp.transform.position) < cp.length, $"{cp.name}: respawn {V(r.transform.position)}");
        yield return Fresh(); r = R;
        var isle = FindObjectsByType<MeshCollider>().OrderBy(m => m.bounds.center.x).ThenBy(m => m.bounds.center.z).First(m => !FindObjectsByType<Platform>().Any(p => Vector3.Distance(p.transform.position, m.bounds.center) < 14));
        Physics.Raycast(isle.bounds.center + Vector3.up * 40, Vector3.down, out var hit, 100); Put(r, hit.point + Vector3.up * 1.2f, 0); t = 0; while (r.falls == 0 && t < 200) { t++; yield return null; }
        Check("Landing on an island respawns", r.falls == 1 && t < 60, $"after {t * dt:F2} s");

        yield return Fresh(); r = R; var fin = FindObjectsByType<Platform>().First(p => p.finish); Put(r, fin.transform.position + Vector3.up * .55f, 0); for (int i = 0; i < 20; i++) yield return null;
        float ft = r.runTime; for (int i = 0; i < 120; i++) yield return null;
        Check("Finish ends the run", r.finished && r.speed == 0 && r.runTime == ft, $"clock stopped at {r.runTime:F3} s, speed {r.speed}");
        yield return Fresh(); r = R; Check("Scene reload resets state", !r.finished && r.falls == 0 && r.runTime < 1, $"falls {r.falls}, clock {r.runTime:F2} s");
        for (int i = 0; i < 120; i++) yield return null;
        Vector3 on = r.cam.WorldToViewportPoint(r.transform.position + Vector3.up * .38f); var view = r.cam.GetComponent<RideCamera>();
        Check("Camera follow", Mathf.Abs(on.x - .5f) < .02f && Mathf.Abs(on.y - view.settings.riderScreenY) < .03f && Mathf.Abs(Mathf.DeltaAngle(0, r.cam.transform.eulerAngles.z)) < .01f && Mathf.Abs(r.cam.fieldOfView - view.settings.fov) < .5f, $"character at {on.x:F3}, {on.y:F3} of the screen, roll {r.cam.transform.eulerAngles.z:F2}, pitch {r.cam.transform.eulerAngles.x:F2}, fov {r.cam.fieldOfView:F2}");

        double sum = 0, still = 0; int cols = 0, rays = 0;                                      // height map of every collider in the level, platforms and islands
        for (float x = -60; x <= 150; x += .75f) for (float z = -60; z <= 150; z += .75f) if (Physics.Raycast(new Vector3(x, 60, z), Vector3.down, out var g, 120)) { rays++; sum += g.point.y * (1 + (x * 13 + z * 7) % 5); if (g.collider is MeshCollider) cols++; if (g.collider is not CharacterController) still += g.point.y * (1 + (x * 13 + z * 7) % 5); }
        Check("Whole-level collision height map", rays > 0, $"{rays} hits ({cols} on islands), checksum {sum:F3}, without the rider {still:F3}");
        foreach (var p in FindObjectsByType<Platform>().OrderBy(p => p.index))
        {
            var b = p.GetComponent<BoxCollider>(); int hits = 0, n = 0; float worst = 0;
            for (float u = -.48f; u <= .481f; u += .06f) for (float v = -.48f; v <= .481f; v += .06f)
            {
                n++; Vector3 at = p.transform.TransformPoint(u * p.width, 0, v * p.length);
                if (!Physics.Raycast(at + Vector3.up * 2, Vector3.down, out var h, 4) || h.collider != b) continue;
                hits++; worst = Mathf.Max(worst, Mathf.Abs(h.point.y - at.y));
            }
            Check($"Collider {p.name}", hits == n && worst < .002f, $"size {V(b.size)} centre {V(b.center)} pos {V(p.transform.position)} rot {V(p.transform.eulerAngles)}; {hits}/{n} rays, error {worst * 1000:F2} mm");
        }
    }

    // ---- real keyboard: no autopilot, log what the player input did ----
    IEnumerator Keys()
    {
        string last = "";
        for (float end = Time.realtimeSinceStartup + 75; Time.realtimeSinceStartup < end;)
        {
            var r = R; if (!r) { yield return null; continue; }
            string s = $"steer {r.input.steer} sprint {r.input.sprint} brake {r.input.brake} jump {r.input.jump} R {Input.GetKeyDown(KeyCode.R)}";
            if (s != last) { Line($"{Time.realtimeSinceStartup:F2} run {r.runTime:F2} {s} y {r.transform.position.y:F2} speed {r.speed:F1}"); File.WriteAllText($"{Out}/keys.txt", log.ToString()); last = s; }
            yield return null;
        }
    }

    // ---- uncapped bot ride ----
    IEnumerator Perf()
    {
        if (Level == "Menu") { yield return Ready(U.menu); if (Environment.GetEnvironmentVariable("QA_PAGE") == "map") { Ui.Show(U.map); yield return Ready(U.map); } }
        if (TouchInput.Shown && Level != "Menu") R.GetComponent<TouchInput>().Fed = true;                 // with "-touch buttons" the controls are drawn as for a player
        foreach (var s in new[] { $"device {SystemInfo.deviceModel}, {SystemInfo.processorType}, {SystemInfo.systemMemorySize} MB, {SystemInfo.operatingSystem}", $"gpu {SystemInfo.graphicsDeviceName}, {SystemInfo.graphicsDeviceType}, {SystemInfo.graphicsDeviceVersion}",
            $"unity {Application.unityVersion}, debug build {Debug.isDebugBuild}, {Screen.width}x{Screen.height}, display {Screen.currentResolution.refreshRateRatio.value:F0} Hz, quality {QualitySettings.names[QualitySettings.GetQualityLevel()]}, vsync {QualitySettings.vSyncCount}, graphics jobs/threading {SystemInfo.renderingThreadingMode}" }) Line(s);
        (string, ProfilerRecorder) Rec(ProfilerCategory c, string n) => (n, ProfilerRecorder.StartNew(c, n));
        var rec = new List<(string n, ProfilerRecorder r)>();
        foreach (var n in new[] { "Draw Calls Count", "Batches Count", "SetPass Calls Count", "Triangles Count", "Vertices Count", "Shadow Casters Count", "Used Textures Count", "Used Textures Bytes", "Render Textures Count", "Render Textures Bytes" }) rec.Add(Rec(ProfilerCategory.Render, n));
        foreach (var n in new[] { "Total Used Memory", "Total Reserved Memory", "Gfx Used Memory", "GC Used Memory", "GC Allocated In Frame", "System Used Memory", "App Resident Memory", "Texture Memory", "Texture Count", "Mesh Memory", "Mesh Count", "Material Count" }) rec.Add(Rec(ProfilerCategory.Memory, n));
        float t0 = Time.realtimeSinceStartup; while (Time.realtimeSinceStartup < t0 + 2) yield return null;
        bool party = Environment.GetEnvironmentVariable("QA_FROM") is { };               // QA_FROM = deck near the end: only the five seconds after the finish are measured
        if (party) { var bot = R.GetComponent<AutoPlay>(); var d = Find(bot, Environment.GetEnvironmentVariable("QA_FROM")); Put(R, d.transform.position - d.transform.forward * (d.length / 2 - 1.5f) + Vector3.up * .53f, d.transform.eulerAngles.y); R.speed = R.settings.cruiseSpeed; bot.at = bot.Where(d); bot.benchmark = true; while (!R.finished) yield return null; t0 = Time.realtimeSinceStartup - Num("QA_SECS", 90) + 5; }
        var ms = new List<double>(); var val = rec.ToDictionary(x => x.n, _ => new List<double>());
        var tim = new[] { "CPU frame", "CPU main thread", "CPU render thread", "GPU frame" }.ToDictionary(x => x, _ => new List<double>()); var ft = new FrameTiming[1];
        while ((party || !R.finished) && Time.realtimeSinceStartup < t0 + Num("QA_SECS", 90))
        {
            yield return null; ms.Add(Time.unscaledDeltaTime * 1000);
            FrameTimingManager.CaptureFrameTimings();
            if (FrameTimingManager.GetLatestTimings(1, ft) == 1) { tim["CPU frame"].Add(ft[0].cpuFrameTime); tim["CPU main thread"].Add(ft[0].cpuMainThreadFrameTime); tim["CPU render thread"].Add(ft[0].cpuRenderThreadFrameTime); if (ft[0].gpuFrameTime > 0) tim["GPU frame"].Add(ft[0].gpuFrameTime); }
            foreach (var (n, r) in rec) if (r.Valid && r.LastValue > 0) val[n].Add(r.LastValue);
        }
        Line($"frames {ms.Count}, seconds {ms.Sum() / 1000:F1}, average fps {ms.Count / ms.Sum() * 1000:F1}, falls {R.falls}");
        void Stat(string n, List<double> v) { v.Sort(); Line(v.Count == 0 ? $"{n}: not measured" : $"{n}: mean {v.Average():F2}, median {v[v.Count / 2]:F2}, p95 {v[(int)(v.Count * .95)]:F2}, p99 {v[(int)(v.Count * .99)]:F2}, max {v[^1]:F2}"); }
        Stat("Frame time ms", ms); foreach (var k in tim) Stat(k.Key + " ms", k.Value); foreach (var k in val) Stat(k.Key, k.Value);
    }

    // ---- Game View stills and a 24 s clip ----
    IEnumerator Capture()
    {
        Directory.CreateDirectory(Out + "/frames");
        void Save(string p, bool jpg) { var t = ScreenCapture.CaptureScreenshotAsTexture(); File.WriteAllBytes(p, jpg ? t.EncodeToJPG(92) : t.EncodeToPNG()); if (!jpg) Line($"{Path.GetFileName(p)} {t.width}x{t.height}"); Destroy(t); }
        for (int f = 0; !R.finished && f < 4000; f++)
        {
            yield return new WaitForEndOfFrame();
            if (f < 24 * 60 && f % 2 == 0) Save($"{Out}/frames/{f / 2:0000}.jpg", true);
            if (f == 45) Save(Out + "/01_start_1920x1080.png", false);
            if (f == 800) Save(Out + "/03_midlevel_1920x1080.png", false);
        }
        SceneManager.LoadScene(Level); yield return null; yield return null; for (int i = 0; i < 40; i++) yield return null;
        var r = R; r.enabled = false; var bot = r.GetComponent<AutoPlay>(); if (bot) bot.enabled = false;
        var c = r.cam.transform; c.position = r.transform.position + new Vector3(-1.45f, .75f, 1.75f); c.LookAt(r.transform.position + Vector3.up * .3f);
        for (int i = 0; i < 5; i++) yield return new WaitForEndOfFrame();
        Save(Out + "/02_character_closeup_1920x1080.png", false);
        Time.captureFramerate = 0; SceneManager.LoadScene(Level);
    }

    // ---- framing numbers of the bot ride. Needs QaView.Build: exact colliders of everything drawn, on layer 30, touching nothing ----
    const int Drawn = 1 << 30;
    IEnumerator View()
    {
        Physics.IgnoreLayerCollision(0, 30); Physics.IgnoreLayerCollision(2, 30);
        var r = R; r.GetComponent<AutoPlay>().benchmark = true;                     // do not quit at the finish
        foreach (var kv in (Environment.GetEnvironmentVariable("QA_SET") ?? "").Split(',').Where(x => x != "").Select(x => x.Split('='))) typeof(CameraSettings).GetField(kv[0]).SetValue(r.cam.GetComponent<RideCamera>().settings, float.Parse(kv[1]));   // try settings without a rebuild
        var decks = FindObjectsByType<Platform>().OrderBy(p => p.index).ToArray(); var box = new GameObject("RiderBox") { layer = 29 }.AddComponent<BoxCollider>();
        box.transform.SetParent(r.leanPivot, false); box.center = new Vector3(0, .88f, 0); box.size = new Vector3(.55f, 1.7f, .8f); Physics.IgnoreLayerCollision(0, 29);
        Line("f;x;y;z;deck;state;height;midx;midy;feet;head;seen;next;after;clear;yaw;pitch;roll;fov;camx;camy;camz;speed;grounded;falls");
        var near = new Collider[8];
        for (int f = 0, tail = 0, at = 0; f < 6000 && tail < 420; f++)
        {
            yield return new WaitForEndOfFrame();
            Physics.SyncTransforms(); var c = r.cam; Vector3 eye = c.transform.position; if (r.floor) at = r.floor.index;
            Vector3 lo = c.WorldToViewportPoint(r.leanPivot.position), hi = c.WorldToViewportPoint(r.leanPivot.TransformPoint(0, 1.76f, 0)), mid = c.WorldToViewportPoint(r.transform.position + Vector3.up * .38f);
            int seen = 0; foreach (var q in new[] { new Vector3(0, .1f, 0), new Vector3(-.2f, .6f, 0), new Vector3(.2f, .6f, 0), new Vector3(0, 1.2f, 0), new Vector3(0, 1.6f, 0) }) if (!Physics.Linecast(eye, r.leanPivot.TransformPoint(q), Drawn)) seen++;
            // how much of a deck's landing area can be seen: a 5 x 3 grid over its first 3 metres
            float Seen(int i) { if (i >= decks.Length) return -1; var d = decks[i]; int n = 0; for (int u = -2; u <= 2; u++) for (int v = 0; v < 3; v++) { Vector3 w = d.transform.TransformPoint(u * .22f * d.width, .06f, -d.length / 2 + .15f + v * 1.4f), s = c.WorldToViewportPoint(w); if (s.z > 0 && s.x > 0 && s.x < 1 && s.y > 0 && s.y < 1 && !Physics.Linecast(eye, w, Drawn | 1 << 29)) n++; } return n / 15f; }
            float gap = 3; for (float rad = .1f; rad < 3; rad += .1f) if (Physics.OverlapSphereNonAlloc(eye, rad, near, Drawn) > 0) { gap = rad; break; }
            var e = c.transform.eulerAngles; var v2 = c.GetComponent<RideCamera>();
            Line($"{f};{V(r.transform.position).Replace(',', ';')};{decks[at].name};{(v2.previousCamera ? "Previous" : v2.mode.ToString())};{Vector2.Distance(new(lo.x * c.aspect, lo.y), new(hi.x * c.aspect, hi.y)):F4};{mid.x:F4};{mid.y:F4};{lo.y:F4};{hi.y:F4};{seen / 5f:F2};{Seen(at + 1):F3};{Seen(at + 2):F3};{gap:F1};{e.y:F4};{e.x:F4};{Mathf.DeltaAngle(0, e.z):F4};{c.fieldOfView:F3};{V(eye).Replace(',', ';')};{r.speed:F3};{(r.grounded ? 1 : 0)};{r.falls}");
            if (r.finished) tail++;
        }
    }

    /// The same made-up swerve with speed changes, stepped at 24 to 120 frames a second: the camera must end up in the same places.
    void SameAtEveryFrameRate()
    {
        var r = R; r.enabled = false; var view = r.cam.GetComponent<RideCamera>(); if (view.previousCamera) return; view.enabled = false; r.finished = false; r.grounded = true; r.floor = null; r.falls = 0;
        List<(Vector3 p, float yaw)> Run(int fps)
        {
            var at = new List<(Vector3, float)>(); Vector3 p = new(0, 500, 0); float yaw = 0; const int fine = 600;
            r.transform.SetPositionAndRotation(p, Quaternion.identity); r.speed = 6; view.Cut();
            for (int i = 1; i <= fine * 8; i++)
            {
                float t = i / (float)fine; r.speed = 6 + 4 * Mathf.Clamp01((t - 2) * 3) - 7 * Mathf.Clamp01((t - 5) * 3);
                yaw += 85 * Mathf.Sin(t * 2.4f) / fine; p += Quaternion.Euler(0, yaw, 0) * Vector3.forward * r.speed / fine;
                if (i % (fine / fps) == 0) { r.transform.SetPositionAndRotation(p, Quaternion.Euler(0, yaw, 0)); view.Step(1f / fps); }
                if (i % (fine / 2) == 0) at.Add((view.transform.position, view.transform.eulerAngles.y));
            }
            return at;
        }
        var best = Run(120);
        foreach (int fps in new[] { 60, 30 }) { var o = Run(fps); Line($"# {fps} fps against 120 fps: camera at most {o.Zip(best, (a, b) => Vector3.Distance(a.p, b.p)).Max() * 100:F1} cm and {o.Zip(best, (a, b) => Mathf.Abs(Mathf.DeltaAngle(a.yaw, b.yaw))).Max():F2} degrees apart"); }
        long before = GC.GetAllocatedBytesForCurrentThread(); for (int i = 0; i < 1000; i++) view.Step(1 / 60f); Line($"# memory allocated by 1000 camera steps: {GC.GetAllocatedBytesForCurrentThread() - before} bytes");
    }

    /// A wall appears 2 m behind the rider for a second, then goes: the camera must stay on the rider's side of it and ease back.
    void Wall()
    {
        var r = R; var view = r.cam.GetComponent<RideCamera>(); if (view.previousCamera) return;
        r.speed = 0; r.transform.SetPositionAndRotation(new Vector3(0, 500, 0), Quaternion.identity); view.Cut(); float open = -view.transform.position.z;
        var wall = new GameObject("Wall").AddComponent<BoxCollider>(); wall.size = new Vector3(20, 20, .5f); wall.transform.position = new Vector3(0, 500, -2.25f); Physics.SyncTransforms();
        float worst = 0, first = 0, step = 0, back = 0; Vector3 was = view.transform.position; int home = -1;
        for (int i = 0; i < 60; i++) { view.Step(1 / 60f); worst = Mathf.Max(worst, -view.transform.position.z); if (i == 0) first = Vector3.Distance(was, view.transform.position); }
        float held = -view.transform.position.z; DestroyImmediate(wall.gameObject); Physics.SyncTransforms();
        for (int i = 0; i < 240; i++) { was = view.transform.position; view.Step(1 / 60f); step = Vector3.Distance(was, view.transform.position); back = Mathf.Max(back, step); if (home < 0 && -view.transform.position.z > open - .05f) home = i; }
        Line($"# wall test: camera {open:F2} m behind; wall face at 2.00 m: camera never beyond {worst:F2} m, held {held:F2} m, first frame moved {first:F2} m; wall gone: back within 5 cm after {home / 60f:F2} s, fastest {back * 60:F1} m/s");
    }

    // ---- pictures of the real game view. film: every frame of a ride with one staged fall. stills: the frames named in QA_FRAMES ----
    IEnumerator Film()
    {
        Directory.CreateDirectory(Out + "/frames"); var want = (Environment.GetEnvironmentVariable("QA_FRAMES") ?? "").Split(',').Where(x => x != "").Select(int.Parse).ToHashSet();
        // For levels: QA_FROM starts at that deck (a name, or #place on the bot's route), QA_SKIP seconds ride unrecorded first, QA_SECS ends the take, QA_MUSIC sets where the music is, QA_SHOT = deck:metres past its middle takes one picture and stops. QA_MIX = "SFX=0,Ambience=0" changes the mix to measure one part of it. Every film take also writes sound.wav, mixed by the game in step with the pictures.
        float skip = Num("QA_SKIP", 0), secs = Num("QA_SECS", 0); var shot = Environment.GetEnvironmentVariable("QA_SHOT")?.Split(':'); if (shot != null) want.Add(99999);
        if (Environment.GetEnvironmentVariable("QA_FROM") is { } from) { var b0 = R.GetComponent<AutoPlay>(); var d = Find(b0, from); Put(R, d.transform.position - d.transform.forward * (d.length / 2 - 1.5f) + Vector3.up * .53f, d.transform.eulerAngles.y); R.speed = R.settings.cruiseSpeed; b0.at = b0.Where(d); R.cam.GetComponent<RideCamera>().Cut(); }
        Mix();
        using var tape = Mode == "film" ? new Tape() : null;
        bool film = Mode == "film"; int last = secs > 0 ? (int)(secs * 60) - 1 : film ? 6000 : want.Max(), falls = 0, turns = 0, fell = 0; string now = null;
        var plan = new Queue<string[]>((Environment.GetEnvironmentVariable("QA_PLAN") ?? (Level == "Sky" ? "beam1:slip" : "")).Split(',').Where(x => x != "").Select(x => x.Split(':')));   // staged mistakes: slip off the edge, topple, or a save at the last moment
        for (int f = -(int)(skip * 60), tail = 0; f <= last && tail < 300; f++)
        {
            var r = R; var bot = r.GetComponent<AutoPlay>(); bot.benchmark = true;
            if (f == 0 && Environment.GetEnvironmentVariable("QA_MUSIC") != null) MusicAt(Num("QA_MUSIC", 0));
            if (film && now == null && plan.Count > 0 && r.floor && r.floor == Find(bot, plan.Peek()[0]) && r.grounded && r.floor.transform.InverseTransformPoint(r.transform.position).z > (plan.Peek()[1] == "slip" ? -1 : 2.5f - r.floor.length / 2))
            { now = plan.Dequeue()[1]; bot.enabled = false; falls = r.falls; r.input = new RideInput { steer = 1, brake = now == "topple" }; Line($"{now} {f}"); }
            if (now == "save" && turns == 0 && r.balance.Lean > float.Parse(Environment.GetEnvironmentVariable("QA_TIP") ?? ".6")) { turns = 1; bot.enabled = true; Line($"counter {f}, lean {r.balance.Lean:F2}, {r.balance.State}"); }      // tipped too far; the bot has to catch it with the normal controls
            if (now != null && (r.falls > falls || now == "save" && turns == 1 && r.balance.Lean < .1f)) { Line($"{(r.falls > falls ? "respawn" : "saved")} {f}"); now = null; turns = 0; bot.enabled = true; }
            if (r.falls != fell) Line($"falls {fell = r.falls} {f}");
            yield return new WaitForEndOfFrame();
            tape?.Frame(f >= 0);
            if (shot != null) { var d = Find(bot, shot[0]); if (r.floor == d && d.transform.InverseTransformPoint(r.transform.position).z >= float.Parse(shot[1])) { File.WriteAllBytes($"{Out}/still.png", ScreenCapture.CaptureScreenshotAsTexture().EncodeToPNG()); Line($"still {f}"); break; } }
            if (film && f >= 0 || want.Contains(f)) { var t = ScreenCapture.CaptureScreenshotAsTexture(); File.WriteAllBytes($"{Out}/frames/{f:0000}.{(film ? "jpg" : "png")}", film ? t.EncodeToJPG(94) : t.EncodeToPNG()); Destroy(t); }
            if (r.finished && tail++ == 0) Line($"finish {f}");
        }
        tape?.Save($"{Out}/sound.wav");
    }
}
