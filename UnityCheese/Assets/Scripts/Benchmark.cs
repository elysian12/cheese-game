#if CHEESE_TESTS
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.SceneManagement;

/// Test APK only (Builder.BuildApk defines CHEESE_TESTS). Tapped open, the app is the plain game. Started with an extra it measures:
///   adb shell am start -n com.cheeserider.game/.SafeStart -e cheese "bench levels=5 fps=60 quality=Low,Medium,High"
/// (with minutes=20 it rides on for that long and tells battery and heat) lets the bot ride and reports on screen, in logcat ("BENCHMARK") and in benchmark.txt in the app's data folder.
///   -e cheese "log level=4 scheme=Buttons" is the plain game at that level, telling logcat ("PLAY") what the fingers do and what the wheel does. With bot=1 the bot rides, and progress is saved as for a player.
public class Benchmark : MonoBehaviour
{
    string report = "";
    bool done;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Boot()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"); using var activity = player.GetStatic<AndroidJavaObject>("currentActivity"); using var intent = activity.Call<AndroidJavaObject>("getIntent");
        words = (intent.Call<string>("getStringExtra", "cheese") ?? "").Split(' ');
#endif
        if (words[0] == "crash" && System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-force-gles30") < 0) { Debug.Log("PLAY crashing on purpose"); UnityEngine.Diagnostics.Utils.ForceCrash(UnityEngine.Diagnostics.ForcedCrashCategory.AccessViolation); }      // plays a bad Vulkan driver, for SafeStart.java
        SceneManager.sceneLoaded += Tell;
        if (words[0] is not ("bench" or "log")) return;
        LevelFlow.automated = words[0] == "bench";
        if (words[0] == "log") { if (Word("level", "") != "") LevelFlow.start = $"Level_{int.Parse(Word("level", "1")):00}"; if (System.Enum.TryParse(Word("scheme", "Buttons"), out Scheme s)) Controls.scheme = s; }
        var b = new GameObject("Benchmark").AddComponent<Benchmark>(); DontDestroyOnLoad(b.gameObject); if (Word("fail", "") != "") b.StartCoroutine(Fail(Word("fail", "")));
    }
    static void Tell(Scene s, LoadSceneMode m) { SceneManager.sceneLoaded -= Tell; Debug.Log($"PLAY gfx {SystemInfo.graphicsDeviceType} quality {QualitySettings.names[QualitySettings.GetQualityLevel()]} fps {Application.targetFrameRate} step {Pace.Step} chosen {Pace.Chosen}"); }
    /// Crash reports, tried on purpose:  -e cheese "log fail=odd" (handled), "log fail=exception", "log fail=native", "log fail=hang" (then touch the screen: Android reports "not responding")
    static IEnumerator Fail(string how)
    {
        while (!CrashReports.On) yield return null; CrashReports.Around(); yield return new WaitForSecondsRealtime(4); Debug.Log("PLAY failing on purpose: " + how);
        if (how == "odd") CrashReports.Odd("test: handled report");
        if (how == "exception") throw new System.InvalidOperationException("test: exception of our own code");
        if (how == "native") UnityEngine.Diagnostics.Utils.ForceCrash(UnityEngine.Diagnostics.ForcedCrashCategory.AccessViolation);
#if UNITY_ANDROID && !UNITY_EDITOR
        if (how == "hang") { using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"); using var a = player.GetStatic<AndroidJavaObject>("currentActivity"); a.Call("runOnUiThread", new AndroidJavaRunnable(() => System.Threading.Thread.Sleep(40000))); }
#endif
    }
    static string[] words = { "" };
    static string Word(string name, string other) => words.FirstOrDefault(w => w.StartsWith(name + "="))?[(name.Length + 1)..] ?? other;

    CheeseRider seen; string last = "";
    void LateUpdate()
    {
        if (words[0] != "log") return; Page(); if (!TouchInput.It) return; var t = TouchInput.It; var r = t.GetComponent<CheeseRider>();
        if (r != seen)
        {
            seen = r; var a = t.at; string P(Vector2 v) => $"{v.x:0},{Screen.height - v.y:0}";
            Debug.Log($"PLAY scene {SceneManager.GetActiveScene().name} screen {Screen.width}x{Screen.height} dpi {Screen.dpi:0} safe {Screen.safeArea} scheme {t.Active} left {P(a.steerL)} right {P(a.steerR)} stick {P(a.stick)} jump {P(a.jump)} go {P(a.go)} brake {P(a.brake)} pause {P(a.pause)} button {a.small * 2 / Mathf.Max(1, Screen.dpi) * 25.4f:0.0} mm");
            if (Word("bot", "") != "") r.gameObject.AddComponent<AutoPlay>().benchmark = true;
            r.Happened += (e, x) => Debug.Log($"PLAY {Time.unscaledTime:0.00} event {e} steer {r.input.steer:0.00} lean {r.balance.Lean:0.00} speed {r.speed:0.0}");
        }
        string now = $"touches {Input.touchCount} steer {r.input.steer:0.0} go {r.input.sprint} brake {r.input.brake} jump {r.input.jump} hold {r.hold} paused {LevelFlow.Paused} speed {(r.speed > 8 ? "fast" : r.speed < 4 ? "slow" : "cruise")}{(t.Active == Scheme.Tilt ? $" roll {t.Roll:0}" : "")}";
        if (now != last) Debug.Log($"PLAY {Time.unscaledTime:0.00} {last = now}");
    }

    /// Which page is open and where its buttons are, once it stands still.
    void Page()
    {
        var top = Ui.Top; string name = !top ? "none" : top.Ready && !Curtain.Busy ? top.name : page; if (name == page) return; page = name;
        Debug.Log($"PLAY page {name}{(top ? string.Concat(top.GetComponentsInChildren<UiButton>().Where(b => b.isActiveAndEnabled).Select(b => { var t = (RectTransform)b.transform; Vector2 p = t.TransformPoint(t.rect.center); return $" {b.name} {p.x:0},{Screen.height - p.y:0}"; })) : "")}");
    }
    string page = "";

    IEnumerator Start()
    {
        if (words[0] != "bench") yield break;
        Screen.sleepTimeout = SleepTimeout.NeverSleep;
        int fps = Application.targetFrameRate = int.Parse(Word("fps", "60"));    // after Quality has set the player's own choice
        Say($"{SystemInfo.deviceModel}, {SystemInfo.graphicsDeviceName}, {SystemInfo.graphicsDeviceType}, {Screen.width}x{Screen.height}, target {Application.targetFrameRate} fps");
        Say($"started in {Time.realtimeSinceStartup:0.0} s, memory {SystemInfo.systemMemorySize} MB, step {Pace.Step} for this device");
        string[] numbers = Word("levels", "5").Split(','), looks = Word("quality", "Low,Medium,High").Split(','); float until = float.Parse(Word("minutes", "0"), System.Globalization.CultureInfo.InvariantCulture) * 60 + Time.realtimeSinceStartup;
        do
            foreach (string number in numbers) foreach (string level in looks) yield return Ride(number, level, fps);
        while (Time.realtimeSinceStartup < until);                               // "minutes=20": round and round, for heat, battery and leaks
        done = true; Say("done");
    }

    IEnumerator Ride(string number, string level, int fps)
    {
        Quality.Set(level); Application.targetFrameRate = fps; float began = Time.realtimeSinceStartup; SceneManager.LoadScene($"Level_{int.Parse(number):00}");
        yield return null; yield return null; float load = Time.realtimeSinceStartup - began;
        var rider = FindAnyObjectByType<CheeseRider>();
        var bot = rider.gameObject.AddComponent<AutoPlay>(); bot.benchmark = true; rider.GetComponent<TouchInput>().Fed = true;      // the touch controls are drawn as for a player
        yield return new WaitForSecondsRealtime(2);                              // shaders and shadows settle first
        using var draws = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
        using var tris = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count");
        using var heap = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Used Memory");
        using var used = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "Total Used Memory");
        List<double> New() => new(8000); List<double> frame = New(), gpu = New(), main = New(), rend = New(), d = New(), t = New(); var ft = new FrameTiming[1];
        int gc = System.GC.CollectionCount(0); long grown = 0, before = 0; float from = Time.realtimeSinceStartup;
        for (float end = from + 100; !rider.finished && Time.realtimeSinceStartup < end;)
        {
            yield return null;
            FrameTimingManager.CaptureFrameTimings();
            frame.Add(Time.unscaledDeltaTime * 1000); d.Add(draws.LastValue); t.Add(tris.LastValue);
            if (before > 0 && heap.LastValue > before) grown += heap.LastValue - before; before = heap.LastValue;
            if (FrameTimingManager.GetLatestTimings(1, ft) == 0) continue;
            main.Add(ft[0].cpuMainThreadFrameTime); rend.Add(ft[0].cpuRenderThreadFrameTime); if (ft[0].gpuFrameTime > 0) gpu.Add(ft[0].gpuFrameTime);
        }
        Destroy(bot); string M(List<double> l, string f = "0.0") => l.Count > 0 ? P(l, .5f).ToString(f) : "not reported"; double late = frame.Count(x => x > 1500.0 / fps) * 100.0 / frame.Count;
        Say($"level {number} {level}: {(rider.finished ? "finished" : "TIMEOUT")}, falls {rider.falls}, {1000 / frame.Average():0.0} fps average, frame ms median {P(frame, .5f):0.0} p95 {P(frame, .95f):0.0} p99 {P(frame, .99f):0.0} worst {P(frame, 1):0}, late {late:0.0} %, "
            + $"CPU main ms {M(main)} render {M(rend)}, GPU ms {M(gpu)}, draws {M(d, "0")}, triangles {M(t, "0")}, load {load * 1000:0} ms, memory {used.LastValue / 1048576} MB, GC {System.GC.CollectionCount(0) - gc} times, heap {heap.LastValue / 1048576f:0.0} MB growing {grown / 1024f / (Time.realtimeSinceStartup - from):0} KB/s, {Phone()}");
    }

    /// Battery and heat, as Android tells them.
    static string Phone()
    {
        string s = $"minute {Time.realtimeSinceStartup / 60:0.0} battery {SystemInfo.batteryLevel * 100:0} %";
#if UNITY_ANDROID && !UNITY_EDITOR
        using var version = new AndroidJavaClass("android.os.Build$VERSION"); using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"); using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
        using var filter = new AndroidJavaObject("android.content.IntentFilter", "android.intent.action.BATTERY_CHANGED"); using var state = activity.Call<AndroidJavaObject>("registerReceiver", null, filter); if (state != null) s += $" {state.Call<int>("getIntExtra", "temperature", 0) / 10f:0.0} C";
        if (version.GetStatic<int>("SDK_INT") >= 29) { using var power = activity.Call<AndroidJavaObject>("getSystemService", "power"); s += $" thermal status {power.Call<int>("getCurrentThermalStatus")}"; }
#endif
        return s;
    }

    static double P(List<double> l, float p) => l.OrderBy(x => x).ElementAt((int)((l.Count - 1) * p));

    void Say(string s)
    {
        report += s + "\n"; Debug.Log("BENCHMARK " + s);
        File.WriteAllText(Application.persistentDataPath + "/benchmark.txt", report);
    }

    void OnGUI()
    {
        if (!done) return;
        var style = new GUIStyle(GUI.skin.box) { fontSize = Screen.height / 36, alignment = TextAnchor.MiddleLeft, wordWrap = true, normal = { textColor = Color.white } };
        GUI.Box(new Rect(Screen.width * .05f, Screen.height * .2f, Screen.width * .9f, Screen.height * .5f), report, style);
    }
}
#endif
