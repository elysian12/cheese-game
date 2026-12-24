using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
#if UNITY_ANDROID && !UNITY_EDITOR
using Firebase.Analytics;
#endif

/// Play statistics for Firebase: what happened to which level, never who. Nothing is sent before the consent question is settled, and nothing at all once the player has said no.
public static class AnalyticsService
{
    const string Choice = "stats.share", Open = "stats.level", Played = "stats.seconds", Fell = "stats.falls", Rode = "stats.ride", Learning = "stats.tutorial";
    static readonly List<(string name, (string key, object value)[] with)> waiting = new(); static bool connected;
    public static bool On { get; private set; }
    /// Every event, sent or not. For tests.
    public static event Action<string> Noted;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Clear() { waiting.Clear(); connected = On = false; Noted = null; }

    /// The player's own switch in the settings.
    public static bool Share { get => PlayerPrefs.GetInt(Choice, 1) == 1; set { PlayerPrefs.SetInt(Choice, value ? 1 : 0); PlayerPrefs.Save(); Decide(); } }

    public static void Connected() { connected = true; Decide(); }

    public static void Decide()
    {
        if (!connected) return; bool was = On; On = ConsentService.Settled && ConsentService.Statistics && Share;
#if UNITY_ANDROID && !UNITY_EDITOR
        if (On != was || !On) FirebaseAnalytics.SetConsent(new Dictionary<ConsentType, ConsentStatus> { [ConsentType.AnalyticsStorage] = On ? ConsentStatus.Granted : ConsentStatus.Denied, [ConsentType.AdStorage] = ConsentStatus.Denied, [ConsentType.AdUserData] = ConsentStatus.Denied, [ConsentType.AdPersonalization] = ConsentStatus.Denied });
        if (On != was || !On) FirebaseAnalytics.SetAnalyticsCollectionEnabled(On); if (was && !On) FirebaseAnalytics.ResetAnalyticsData();
#endif
        if (On) { foreach (var (name, with) in waiting) Send(name, with); waiting.Clear(); } else if (ConsentService.Settled) waiting.Clear();
    }

    public static void Log(string name, params (string key, object value)[] with)
    {
        if (LevelFlow.automated) return; Noted?.Invoke(with.Length == 0 ? name : $"{name} {string.Join(" ", with.Select(w => $"{w.key}={w.value}"))}");
        if (On) Send(name, with); else if (Share && !(connected && ConsentService.Settled) && waiting.Count < 100) waiting.Add((name, with));
    }

    static void Send(string name, (string key, object value)[] with)
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        FirebaseAnalytics.LogEvent(name, with.Select(w => w.value switch { int i => new Parameter(w.key, (long)i), long l => new Parameter(w.key, l), float f => new Parameter(w.key, Math.Round(f, 1)), double d => new Parameter(w.key, d), var o => new Parameter(w.key, o.ToString()) }).ToArray());
        if (AdBuild.Test) Debug.Log($"MONEY sent {name} {string.Join(" ", with.Select(w => $"{w.key}={w.value}"))}");
#endif
    }

    // ---------- rides and sessions ----------
    public static void LevelStarted(int level) { Forget(); PlayerPrefs.SetInt(Open, level); Log("level_started", ("level", level)); }
    public static void LevelCompleted(int level, float seconds, int falls, int stars) { Forget(); Log("level_completed", ("level", level), ("falls", falls), ("seconds", seconds), ("stars", stars)); if (PlayerPrefs.GetInt(Learning, 0) == 1) { PlayerPrefs.SetInt(Learning, 2); Log("tutorial_complete", ("falls", falls), ("seconds", seconds)); } }
    public static void LevelAbandoned(int level, float seconds, int falls, string how) { Forget(); Log("level_abandoned", ("level", level), ("falls", falls), ("seconds", seconds), ("how", how)); }

    /// The session before this one: its length is only known once it is over.
    public static void SessionStarted()
    {
        int level = PlayerPrefs.GetInt(Open, 0), seconds = PlayerPrefs.GetInt(Played, 0), falls = PlayerPrefs.GetInt(Fell, 0); float ridden = PlayerPrefs.GetFloat(Rode, 0); Forget(); PlayerPrefs.DeleteKey(Played);
        if (level > 0) Log("level_abandoned", ("level", level), ("falls", falls), ("seconds", ridden), ("how", "closed")); if (seconds > 0) Log("play_session", ("seconds", seconds));
    }
    /// The player leaves, perhaps for good: how long it was, and how far the ride under way has come.
    public static void SessionSoFar(double seconds)
    {
        var l = LevelFlow.It; if (l && !l.shared && PlayerPrefs.HasKey(Open)) { PlayerPrefs.SetInt(Fell, l.rider.falls); PlayerPrefs.SetFloat(Rode, l.rider.runTime); }
        PlayerPrefs.SetInt(Played, (int)seconds); PlayerPrefs.Save();
    }
    static void Forget() { PlayerPrefs.DeleteKey(Open); PlayerPrefs.DeleteKey(Fell); PlayerPrefs.DeleteKey(Rode); }

    // ---------- learning: from the first question to the first finish. Who has begun and never completes it has given up ----------
    public static void TutorialBegun() { if (PlayerPrefs.GetInt(Learning, 0) != 0) return; PlayerPrefs.SetInt(Learning, 1); Log("tutorial_begin", ("controls", Controls.scheme)); }
    public static void TutorialStep(string tip) { if (PlayerPrefs.GetInt(Learning, 0) == 1) Log("tutorial_step", ("step", tip.ToLowerInvariant())); }
}
