#if CHEESE_TESTS
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.SceneManagement;

/// Test APK only (Builder.BuildApk defines CHEESE_TESTS). Tapped open, the app is the plain game. Started with an extra it measures:
///   adb shell am start -n com.cheeserider.game/com.unity3d.player.UnityPlayerGameActivity -e cheese "bench levels=5 fps=60 quality=Low,Medium,High"
/// lets the bot ride and reports on screen, in logcat ("BENCHMARK") and in benchmark.txt in the app's data folder.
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
        if (words[0] is not ("bench" or "log")) return;
        LevelFlow.automated = words[0] == "bench";
        if (words[0] == "log") { if (Word("level", "") != "") LevelFlow.start = $"Level_{int.Parse(Word("level", "1")):00}"; if (System.Enum.TryParse(Word("scheme", "Buttons"), out Scheme s)) Controls.scheme = s; }
        DontDestroyOnLoad(new GameObject("Benchmark").AddComponent<Benchmark>().gameObject);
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
        foreach (string number in Word("levels", "5").Split(','))                 // 5: the course every earlier measurement was made on
        foreach (string level in Word("quality", "Low,Medium,High").Split(','))
        {
            Quality.Set(level); Application.targetFrameRate = fps; SceneManager.LoadScene($"Level_{int.Parse(number):00}");
            yield return null; yield return null;
            var rider = FindAnyObjectByType<CheeseRider>();
            var bot = rider.gameObject.AddComponent<AutoPlay>(); bot.benchmark = true; rider.GetComponent<TouchInput>().Fed = true;      // the touch controls are drawn as for a player
            yield return new WaitForSecondsRealtime(2);                          // shaders and shadows settle first
            using var draws = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
            using var tris = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count");
            var frame = new List<double>(); var gpu = new List<double>(); var d = new List<double>(); var t = new List<double>(); var ft = new FrameTiming[1];
            for (float end = Time.realtimeSinceStartup + 100; !rider.finished && Time.realtimeSinceStartup < end;)
            {
                yield return null;
                FrameTimingManager.CaptureFrameTimings();
                frame.Add(Time.unscaledDeltaTime * 1000); d.Add(draws.LastValue); t.Add(tris.LastValue);
                if (FrameTimingManager.GetLatestTimings(1, ft) > 0 && ft[0].gpuFrameTime > 0) gpu.Add(ft[0].gpuFrameTime);
            }
            Destroy(bot);
            Say($"level {number} {level}: {(rider.finished ? "finished" : "TIMEOUT")}, falls {rider.falls}, {1000 / frame.Average():0.0} fps average, frame ms median {P(frame, .5f):0.0} p95 {P(frame, .95f):0.0} p99 {P(frame, .99f):0.0}, "
                + $"GPU ms {(gpu.Count > 0 ? P(gpu, .5f).ToString("0.0") : "not reported")}, draws {P(d, .5f):0}, triangles {P(t, .5f):0}");
        }
        done = true; Say("done");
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
