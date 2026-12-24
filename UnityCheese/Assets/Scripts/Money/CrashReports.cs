using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
#if UNITY_ANDROID && !UNITY_EDITOR
using Firebase.Crashlytics;
#endif

/// Crash reports for Firebase Crashlytics: what broke, on which level, with which graphics, and how the connection was. Never who. Kept on the phone and not sent until the consent question is settled, and never sent once the player has said no.
/// Crashes of the engine and "not responding" are caught by Google's library from the first moment (Android tells about the latter from version 11 on). This adds the exceptions of our own code and the circumstances.
public static class CrashReports
{
    const string Choice = "crashes.share"; const int Most = 5;
    static readonly List<(string text, string trace)> early = new(); static bool connected;
    public static bool On { get; private set; }
    /// Everything that is handed over, sent or not. For tests.
    public static event Action<string> Noted;

    /// The player's own switch in the settings.
    public static bool Share { get => PlayerPrefs.GetInt(Choice, 1) == 1; set { PlayerPrefs.SetInt(Choice, value ? 1 : 0); PlayerPrefs.Save(); Decide(); } }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Clear() { early.Clear(); connected = On = false; Noted = null; Application.logMessageReceived -= Hear; Application.logMessageReceived += Hear; SceneManager.activeSceneChanged -= Moved; SceneManager.activeSceneChanged += Moved; }

    public static void Connected() { connected = true; Decide(); }

    public static void Decide()
    {
        if (!connected || !ConsentService.Settled) return; bool was = On; On = ConsentService.Statistics && Share;      // until it is settled, last time's answer stands
#if UNITY_ANDROID && !UNITY_EDITOR
        Crashlytics.IsCrashlyticsCollectionEnabled = On; Crashlytics.ReportUncaughtExceptionsAsFatal = true;
#endif
        if (!On) { early.Clear(); return; } if (was) return;
        Around(); foreach (var (text, trace) in early) Send(new Early(text, trace)); early.Clear();
    }

    /// From before Firebase was ready.
    class Early : Exception { readonly string trace; public Early(string text, string trace) : base(text) => this.trace = trace; public override string StackTrace => trace; }
    /// Not an exception of the program, but something that should not happen: a room in which no race ever starts.
    class Trouble : Exception { public Trouble(string text) : base(text) { } }

    static void Hear(string text, string trace, LogType type)
    {
        if (type == LogType.Exception) { if (!connected && early.Count < Most) early.Add((text, trace)); }      // later ones Google's library hears by itself
        else if (text.StartsWith("NET ", StringComparison.Ordinal) || text.StartsWith("PACE ", StringComparison.Ordinal) || text.StartsWith("MONEY no", StringComparison.Ordinal)) Say(text);
    }

    /// A line in the diary that goes with the next report. No names, no room codes.
    static void Say(string line)
    {
        Noted?.Invoke("line " + line);
#if UNITY_ANDROID && !UNITY_EDITOR
        if (connected) Crashlytics.Log(line);
#endif
    }
    static void Key(string key, object value)
    {
        Noted?.Invoke($"key {key}={value}");
#if UNITY_ANDROID && !UNITY_EDITOR
        if (connected) Crashlytics.SetCustomKey(key, Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture));
#endif
    }
    static void Send(Exception e)
    {
        Noted?.Invoke("report " + e.Message);
#if UNITY_ANDROID && !UNITY_EDITOR
        if (On) Crashlytics.LogException(e);
#endif
    }

    /// Went wrong, but the game goes on.
    public static void Odd(string what) { Around(); Send(new Trouble(what)); }

    static void Moved(Scene a, Scene b) => Around();
    /// Where the player is. At every change of scene and of the connection.
    public static void Around()
    {
        var l = LevelFlow.It; Key("level", l && l.level ? l.level.number : 0); Key("build", AdBuild.Test ? "test" : "store");
        Key("graphics", QualitySettings.names[QualitySettings.GetQualityLevel()]); Key("graphics_api", SystemInfo.graphicsDeviceType); Key("fps_wanted", Application.targetFrameRate); Key("controls", Controls.scheme);
        Key("net", Net.Now); if (Net.Now == Net.Phase.Off) return; Key("net_mode", Net.Mode); Key("net_public", Net.Public); Key("net_riders", Link.All.Count); Key("net_ping_ms", Net.Trip);
    }
}
