using System;
using UnityEngine;
#if UNITY_ANDROID && !UNITY_EDITOR
using Firebase;
using Firebase.Extensions;
using Firebase.RemoteConfig;
#endif

/// The owner's switches, from Firebase. The game starts with the last ones it heard of (or the built-in ones) and never waits for the network. News counts from the next safe moment: a new scene, the wardrobe, or the question whether an ad may come.
public static class RemoteConfigService
{
    const string Cache = "ads.config", Bucket = "ads.bucket";
    public static MonetizationConfig Now { get; private set; } = new();
    /// built in, kept, or firebase
    public static string From { get; private set; } = "built in";
    public static event Action Changed;
    static MonetizationConfig next;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Clear() { Changed = null; Recall(); }
    /// As at a start: what was kept from last time, else the built-in values.
    public static void Recall() { next = null; string kept = PlayerPrefs.GetString(Cache, ""); Now = kept == "" ? new MonetizationConfig() : MonetizationConfig.Parse(kept); From = kept == "" ? "built in" : "kept"; }

    /// 0 to 99, drawn once per installation: the first so many percent take part. It says nothing about the player and never leaves the phone.
    public static int Share { get { if (!PlayerPrefs.HasKey(Bucket)) PlayerPrefs.SetInt(Bucket, UnityEngine.Random.Range(0, 100)); return PlayerPrefs.GetInt(Bucket); } }

    /// get: a value as the server sent it, null when it sent none.
    public static void Receive(Func<string, string> get)
    {
        next = MonetizationConfig.Read(get); if (next.problem != "") Debug.LogWarning("MONEY config has unreadable values: " + next.problem); PlayerPrefs.SetString(Cache, next.ToString()); PlayerPrefs.Save(); From = "firebase"; Debug.Log("MONEY config received: " + next);
    }

    /// A safe moment: what has arrived counts from here on.
    public static void Apply() { Refresh(); if (next == null) return; Now = next; next = null; Debug.Log("MONEY config in use: " + Now); Changed?.Invoke(); }

#if UNITY_ANDROID && !UNITY_EDITOR
    /// Google's live line can drop without a word during a long session, so the game also asks by itself, at a safe moment, this many seconds after the last time. It is how long the emergency switch can take.
    const int Often = 300;
    static bool up, busy, heard; static double tried = -1e9;
    /// Afterwards Firebase can be used, or not: then everything stays as it was.
    public static void Connect(Action<bool> done)
    {
        FirebaseApp.CheckDependenciesAsync().ContinueWithOnMainThread(t =>
        {
            if (!t.IsCompletedSuccessfully || t.Result != DependencyStatus.Available) { Debug.Log("MONEY no Firebase: " + (t.IsCompletedSuccessfully ? t.Result.ToString() : t.Exception?.GetBaseException().Message)); done(false); return; }
            try
            {
                var c = FirebaseRemoteConfig.DefaultInstance; c.SetConfigSettingsAsync(new ConfigSettings { FetchTimeoutInMilliseconds = 10000, MinimumFetchIntervalInMilliseconds = AdBuild.Test ? 0 : Often * 1000 }).ContinueWithOnMainThread(_ => { up = true; Refresh(); });
                c.OnConfigUpdateListener += (_, e) => { if (e.Error != RemoteConfigError.None) Debug.Log("MONEY live news stopped: " + e.Error); else c.ActivateAsync().ContinueWithOnMainThread(a => { if (a.IsCompletedSuccessfully) Take(); }); };      // the console was changed while the game runs
                done(true);
            }
            catch (Exception e) { Debug.Log("MONEY no Firebase: " + e.Message); done(false); }
        });
    }

    static void Refresh()
    {
        double now = Time.realtimeSinceStartupAsDouble; if (!up || busy || now - tried < (heard ? Often : 60)) return; busy = true; tried = now;
        FirebaseRemoteConfig.DefaultInstance.FetchAsync(AdBuild.Test ? TimeSpan.Zero : TimeSpan.FromSeconds(Often)).ContinueWithOnMainThread(t =>
        {
            busy = false; if (!t.IsCompletedSuccessfully) { Debug.Log("MONEY config not reachable, going on with: " + From); return; }
            heard = true; FirebaseRemoteConfig.DefaultInstance.ActivateAsync().ContinueWithOnMainThread(a => { if (a.IsCompletedSuccessfully) Take(); });
        });
    }

    static void Take() { var c = FirebaseRemoteConfig.DefaultInstance; Receive(k => { var v = c.GetValue(k); return v.Source == ValueSource.RemoteValue ? v.StringValue : null; }); }
#else
    public static void Connect(Action<bool> done) => done(false);
    static void Refresh() { }
#endif
}
