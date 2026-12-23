#if CHEESE_BENCHMARK
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.SceneManagement;

/// Test APK only (Builder.BuildApk defines CHEESE_BENCHMARK): the bot rides the course once per phone quality level.
/// Results show on screen, in logcat ("BENCHMARK") and in benchmark.txt in the app's data folder.
public class Benchmark : MonoBehaviour
{
    string report = "";
    bool done;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Boot() { LevelFlow.automated = true; DontDestroyOnLoad(new GameObject("Benchmark").AddComponent<Benchmark>().gameObject); }

    IEnumerator Start()
    {
        Screen.sleepTimeout = SleepTimeout.NeverSleep;
        Say($"{SystemInfo.deviceModel}, {SystemInfo.graphicsDeviceName}, {SystemInfo.graphicsDeviceType}, {Screen.width}x{Screen.height}, target {Application.targetFrameRate} fps");
        foreach (string level in new[] { "Low", "Medium", "High" })
        {
            Quality.Set(level); SceneManager.LoadScene("Level_05");           // the course every earlier measurement was made on
            yield return null; yield return null;
            var rider = FindAnyObjectByType<CheeseRider>();
            var bot = rider.gameObject.AddComponent<AutoPlay>(); bot.benchmark = true;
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
            Say($"{level}: {(rider.finished ? "finished" : "TIMEOUT")}, falls {rider.falls}, {1000 / frame.Average():0.0} fps average, frame ms median {P(frame, .5f):0.0} p95 {P(frame, .95f):0.0} p99 {P(frame, .99f):0.0}, "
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
