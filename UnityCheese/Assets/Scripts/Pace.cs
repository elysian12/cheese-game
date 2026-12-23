using System;
using UnityEngine;
using UnityEngine.SceneManagement;

/// Phones only: starts weak ones with lighter graphics, and steps down when rides are not fluent, also when a hot phone slows down. Changes come between two scenes, never during a ride.
/// Whoever picks a graphics level or a frame rate in Settings is in charge from then on.
public class Pace : MonoBehaviour
{
    public static readonly (string quality, int fps)[] Steps = { ("Medium", 60), ("Low", 60), ("Low", 30) };
    /// ponytail: a guess by memory until real phones have been measured. Phones sold with 3 GB report less than 3500.
    public static int First(int megabytes) => megabytes < 3500 ? 2 : 0;
    const float Late = 1.4f, Some = .2f, Many = .5f, Enough = 10;          // a frame this many times too long is late; shares of late frames; seconds of riding needed to judge

    public static int Step { get => Mathf.Clamp(PlayerPrefs.GetInt("pace.step", First(SystemInfo.systemMemorySize)), 0, Steps.Length - 1); private set { PlayerPrefs.SetInt("pace.step", value); PlayerPrefs.Save(); } }
    public static bool Chosen => PlayerPrefs.GetInt("pace.chosen", 0) == 1 || Controls.quality != "" || Controls.fps == 30;
    public static bool On { get; private set; }
    public static int Fps => On && !Chosen ? Steps[Step].fps : Controls.fps;
    public static string Look => On && !Chosen ? Steps[Step].quality : Controls.quality;

    float seconds; int frames, late; bool slowBefore;

    /// Called by Quality before the first scene. "-pace" switches it on for tests on a computer.
    public static void Boot()
    {
        On = Application.isMobilePlatform || Array.IndexOf(Environment.GetCommandLineArgs(), "-pace") >= 0;
        if (On) DontDestroyOnLoad(new GameObject("Pace").AddComponent<Pace>().gameObject);
    }

    /// The player picks something in Settings: what is on now becomes the player's own, then the pick changes it.
    public static void Choose() { if (Chosen) return; if (On) { Controls.fps = Steps[Step].fps; Controls.quality = Steps[Step].quality; } PlayerPrefs.SetInt("pace.chosen", 1); }
    public static void Reset() { PlayerPrefs.DeleteKey("pace.step"); PlayerPrefs.DeleteKey("pace.chosen"); PlayerPrefs.Save(); }

    void Awake() => SceneManager.activeSceneChanged += Changed;
    void OnDestroy() => SceneManager.activeSceneChanged -= Changed;

    void Update()
    {
        Steady(); var l = LevelFlow.It; if (Chosen || LevelFlow.automated || !l || LevelFlow.Paused || Curtain.Busy || l.rider.hold || l.rider.finished || l.rider.runTime < 2) return;
        Count(Time.unscaledDeltaTime);
    }
    void OnApplicationPause(bool paused) { seconds = 0; frames = late = 0; }

    public void Count(float dt) { seconds += dt; frames++; if (dt > Late / Fps) late++; }

    void Changed(Scene a, Scene b) { if (Judge()) { Quality.Use(Look); Application.targetFrameRate = Fps; } }

    /// True when it stepped down: at once when half the frames were late, after two rides when a fifth were.
    public bool Judge()
    {
        float share = frames > 0 ? late / (float)frames : 0; bool judged = seconds >= Enough, slow = judged && share > Some, down = slow && (share > Many || slowBefore) && !Chosen && Step < Steps.Length - 1;
        if (judged) slowBefore = slow && !down; seconds = 0; frames = late = 0; if (!down) return false;
        Step++; Debug.Log($"PACE {share * 100:0} % of the frames late: now {Steps[Step].quality}, {Steps[Step].fps} fps"); return true;
    }

    bool told;
    /// Ten seconds alive: this phone's graphics driver works (SafeStart.java).
    void Steady()
    {
        if (told || Time.realtimeSinceStartup < 10) return; told = true;
#if UNITY_ANDROID && !UNITY_EDITOR
        using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"); using var activity = player.GetStatic<AndroidJavaObject>("currentActivity"); activity.Call("steady");
#endif
    }
}
