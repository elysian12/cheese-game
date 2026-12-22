using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.SceneManagement;

/// QA harness. Never put this in the game: copy it into Assets/Scripts of a throwaway clone (QaAudit.cs into Assets/Editor). QA_MODE = trace | tests | perf | keys | capture, QA_OUT = output folder.
[DefaultExecutionOrder(1000)]
public class QaProbe : MonoBehaviour
{
    public static readonly string Mode = Environment.GetEnvironmentVariable("QA_MODE") ?? "";
    static readonly string Out = Environment.GetEnvironmentVariable("QA_OUT") ?? ".";
    static CheeseRider R => FindAnyObjectByType<CheeseRider>();
    readonly StringBuilder log = new();
    int bad;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Boot()
    {
        if (Mode == "") return;
        Application.runInBackground = true;
        if (Mode is "trace" or "tests" or "capture") Time.captureFramerate = 60;      // fixed step: both versions get identical frames
        if (Mode == "perf" && Environment.GetEnvironmentVariable("QA_VSYNC") == null) { QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1; }
        DontDestroyOnLoad(new GameObject("QaProbe").AddComponent<QaProbe>().gameObject);
    }

    IEnumerator Start()
    {
        yield return null;
        if (Mode == "trace") yield return Trace();
        if (Mode == "tests") yield return Tests();
        if (Mode == "perf") yield return Perf();
        if (Mode == "keys") yield return Keys();
        if (Mode == "capture") yield return Capture();
        if (Mode is "batcher" or "framedebug") yield break;
        File.WriteAllText($"{Out}/{Mode}.txt", log.ToString());
        Debug.Log($"QA {Mode} done, {bad} failed");
#if UNITY_EDITOR
        if (Mode == "capture") yield break;                                          // stay in play mode for the Stats and Profiler shots
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit(bad);
#endif
    }

    void Line(string s) => log.AppendLine(s);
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
    IEnumerator Fresh() { SceneManager.LoadScene(0); yield return null; yield return null; R.autopilot = true; for (int i = 0; i < 40; i++) yield return null; }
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
            yield return Fresh(); r = R; r.steer = side;
            for (int i = 0; i < 20; i++) yield return null;
            Check(side > 0 ? "Steer right" : "Steer left", side * r.balance.Lean > .1f && side * Mathf.DeltaAngle(0, r.transform.eulerAngles.y) > 1, $"lean {r.balance.Lean:F4} rad, yaw {Mathf.DeltaAngle(0, r.transform.eulerAngles.y):F3} deg");
            r.steer = 0; for (int i = 0; i < 60 && !(Mathf.Abs(r.balance.Lean) < .02f); i++) yield return null;
            Check("  rights itself when released", Mathf.Abs(r.balance.Lean) < .05f && r.falls == 0, $"lean {r.balance.Lean:F4}");
        }
        yield return Fresh(); r = R; r.brake = true; for (int i = 0; i < 50; i++) yield return null;
        Check("Brake speed", Mathf.Abs(r.speed - Tuning.BrakeSpeed) < .05f, $"{r.speed:F3} m/s");
        r.steer = 1; int t = 0; while (r.balance.Lean < Tuning.ToppleLean && r.falls == 0 && t < 300) { t++; yield return null; }
        int topple = t; while (r.falls == 0 && t < 500) { t++; yield return null; }
        Check("Topples when slow and over-leaned, then respawns", r.falls == 1 && r.balance.Lean == 0, $"toppled after {topple * dt:F2} s, respawned {(t - topple) * dt:F2} s later");

        yield return Fresh(); r = R; r.jump = true; float y0 = r.transform.position.y, top = y0; yield return null; r.jump = false; t = 1;
        while (!r.grounded && t < 200) { top = Mathf.Max(top, r.transform.position.y); t++; yield return null; }
        Check("Jump and land", Mathf.Abs(top - y0 - 2.07f) < .12f && r.grounded && r.falls == 0, $"apex {top - y0:F3} m (theory 2.066), air {t * dt:F2} s, landed on {(r.floor ? r.floor.name : "nothing")}");
        yield return Fresh(); r = R; r.sprint = true; for (int i = 0; i < 25; i++) yield return null;
        Check("Sprint speed", Mathf.Abs(r.speed - Tuning.SprintSpeed) < .05f, $"{r.speed:F3} m/s");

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

        yield return Fresh(); r = R; var fin = P("finish"); Put(r, fin.transform.position + Vector3.up * .55f, 0); for (int i = 0; i < 20; i++) yield return null;
        float ft = r.runTime; for (int i = 0; i < 120; i++) yield return null;
        Check("Finish ends the run", r.finished && r.speed == 0 && r.runTime == ft, $"clock stopped at {r.runTime:F3} s, speed {r.speed}");
        yield return Fresh(); r = R; Check("Scene reload resets state", !r.finished && r.falls == 0 && r.runTime < 1, $"falls {r.falls}, clock {r.runTime:F2} s");
        for (int i = 0; i < 120; i++) yield return null;
        Vector3 rel = Quaternion.Inverse(r.transform.rotation) * (r.cam.transform.position - r.transform.position);
        Check("Camera follow", r.cam.fieldOfView == 60 && Mathf.Abs(r.cam.transform.eulerAngles.x - 16) < .01f, $"offset {V(rel)}, pitch {r.cam.transform.eulerAngles.x:F2}, fov {r.cam.fieldOfView}");

        double sum = 0; int cols = 0, rays = 0;                                      // height map of every collider in the level, platforms and islands
        for (float x = -60; x <= 150; x += .75f) for (float z = -60; z <= 150; z += .75f) if (Physics.Raycast(new Vector3(x, 60, z), Vector3.down, out var g, 120)) { rays++; sum += g.point.y * (1 + (x * 13 + z * 7) % 5); if (g.collider is MeshCollider) cols++; }
        Check("Whole-level collision height map", rays > 0, $"{rays} hits ({cols} on islands), checksum {sum:F3}");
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
            string s = $"steer {r.steer} sprint {r.sprint} brake {r.brake} jump {r.jump} R {Input.GetKeyDown(KeyCode.R)}";
            if (s != last) { Line($"{Time.realtimeSinceStartup:F2} run {r.runTime:F2} {s} y {r.transform.position.y:F2} speed {r.speed:F1}"); File.WriteAllText($"{Out}/keys.txt", log.ToString()); last = s; }
            yield return null;
        }
    }

    // ---- uncapped bot ride ----
    IEnumerator Perf()
    {
        foreach (var s in new[] { $"device {SystemInfo.deviceModel}, {SystemInfo.processorType}, {SystemInfo.systemMemorySize} MB, {SystemInfo.operatingSystem}", $"gpu {SystemInfo.graphicsDeviceName}, {SystemInfo.graphicsDeviceType}, {SystemInfo.graphicsDeviceVersion}",
            $"unity {Application.unityVersion}, debug build {Debug.isDebugBuild}, {Screen.width}x{Screen.height}, display {Screen.currentResolution.refreshRateRatio.value:F0} Hz, quality {QualitySettings.names[QualitySettings.GetQualityLevel()]}, vsync {QualitySettings.vSyncCount}, graphics jobs/threading {SystemInfo.renderingThreadingMode}" }) Line(s);
        (string, ProfilerRecorder) Rec(ProfilerCategory c, string n) => (n, ProfilerRecorder.StartNew(c, n));
        var rec = new List<(string n, ProfilerRecorder r)>();
        foreach (var n in new[] { "Draw Calls Count", "Batches Count", "SetPass Calls Count", "Triangles Count", "Vertices Count", "Shadow Casters Count", "Used Textures Count", "Used Textures Bytes", "Render Textures Count", "Render Textures Bytes" }) rec.Add(Rec(ProfilerCategory.Render, n));
        foreach (var n in new[] { "Total Used Memory", "Total Reserved Memory", "Gfx Used Memory", "GC Used Memory", "System Used Memory", "App Resident Memory", "Texture Memory", "Texture Count", "Mesh Memory", "Mesh Count", "Material Count" }) rec.Add(Rec(ProfilerCategory.Memory, n));
        float t0 = Time.realtimeSinceStartup; while (Time.realtimeSinceStartup < t0 + 2) yield return null;
        var ms = new List<double>(); var val = rec.ToDictionary(x => x.n, _ => new List<double>());
        var tim = new[] { "CPU frame", "CPU main thread", "CPU render thread", "GPU frame" }.ToDictionary(x => x, _ => new List<double>()); var ft = new FrameTiming[1];
        while (!R.finished && Time.realtimeSinceStartup < t0 + 90)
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
        SceneManager.LoadScene(0); yield return null; yield return null; for (int i = 0; i < 40; i++) yield return null;
        var r = R; r.enabled = false; var bot = r.GetComponent<AutoPlay>(); if (bot) bot.enabled = false;
        var c = r.cam.transform; c.position = r.transform.position + new Vector3(-1.45f, .75f, 1.75f); c.LookAt(r.transform.position + Vector3.up * .3f);
        for (int i = 0; i < 5; i++) yield return new WaitForEndOfFrame();
        Save(Out + "/02_character_closeup_1920x1080.png", false);
        Time.captureFramerate = 0; SceneManager.LoadScene(0);
    }
}
