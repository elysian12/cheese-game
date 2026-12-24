using System;
using UnityEngine;
#if UNITY_ANDROID && !UNITY_EDITOR
using GoogleMobileAds.Common;
using GoogleMobileAds.Ump.Api;
#endif

/// Asks where the law wants it, through Google's User Messaging Platform. No remote switch can get past this: without an answer there are no ads and no statistics.
public static class ConsentService
{
    /// The question has been answered or does not arise.
    public static bool Settled { get; private set; }
    public static bool Ads { get; private set; }
    public static bool Statistics { get; private set; }
    /// The player must be able to change the answer: Settings, Privacy.
    public static bool Options { get; private set; }
    public static bool Showing { get; private set; }
    public static event Action Changed;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] public static void Clear() { Settled = Ads = Statistics = Options = Showing = false; Changed = null; }
    public static void Know(bool settled, bool ads, bool statistics, bool options) { Settled = settled; Ads = ads; Statistics = statistics; Options = options; Debug.Log($"MONEY consent: settled {settled}, ads {ads}, statistics {statistics}, options {options}"); Changed?.Invoke(); }

    /// Google answers "not required" also when no message is published for this app or the account is not approved. Then nobody was asked, and in Europe silence is a no. By the clock of the phone: too many zones rather than too few.
    public static bool Europe(string zone) => zone.StartsWith("Europe/", StringComparison.Ordinal) || zone is "GB" or "Eire" or "Portugal" or "Poland" or "Iceland" or "CET" or "EET" or "MET" or "WET" or "Arctic/Longyearbyen" or "Atlantic/Reykjavik" or "Atlantic/Azores" or "Atlantic/Madeira" or "Atlantic/Canary" or "Atlantic/Faroe" or "Atlantic/Faeroe" or "Asia/Nicosia" or "Asia/Famagusta" or "Africa/Ceuta" or "Indian/Reunion" or "Indian/Mayotte" or "America/Martinique" or "America/Guadeloupe" or "America/Cayenne";

#if UNITY_ANDROID && !UNITY_EDITOR
    static void Main(Action a) => MobileAdsEventExecutor.ExecuteInUpdate(a);

    /// ask: called when a form has to be shown; it runs the action it is given once the menu is free.
    public static void Gather(Action<Action> ask)
    {
        MobileAdsEventExecutor.Initialize(); var q = new ConsentRequestParameters { TagForUnderAgeOfConsent = AdBuild.It.childDirected }; if (AdBuild.Test && Geography() is { } g) { ConsentInformation.Reset(); q.ConsentDebugSettings = new ConsentDebugSettings { DebugGeography = g }; }
        ConsentInformation.Update(q, e => Main(() =>
        {
            if (e != null) Debug.Log("MONEY consent could not be updated: " + e.Message);
            if (e == null && ConsentInformation.ConsentStatus == ConsentStatus.Required) ask(() => { Showing = true; ConsentForm.LoadAndShowConsentFormIfRequired(f => Main(() => { Showing = false; if (f != null) Debug.Log("MONEY consent form: " + f.Message); Look(); })); });
            else Look();
        }));
    }

    public static void Open(Action<bool> done) { Showing = true; ConsentForm.ShowPrivacyOptionsForm(e => Main(() => { Showing = false; if (e != null) Debug.Log("MONEY privacy form: " + e.Message); Look(); done(e == null); })); }

    static void Look()
    {
        var s = ConsentInformation.ConsentStatus; bool ads = ConsentInformation.CanRequestAds();
        if (s == ConsentStatus.NotRequired && Europe(TimeZone())) { Debug.Log("MONEY no consent question although the phone is in Europe: nothing is collected"); PlayerPrefs.SetInt("consent.stats", 0); Know(true, false, false, false); return; }
        bool statistics = s == ConsentStatus.NotRequired || s == ConsentStatus.Obtained && Storage() || s == ConsentStatus.Unknown && PlayerPrefs.GetInt("consent.stats", 0) == 1;
        if (s != ConsentStatus.Unknown) PlayerPrefs.SetInt("consent.stats", statistics ? 1 : 0); Know(s != ConsentStatus.Required && (s != ConsentStatus.Unknown || ads), ads, statistics, ConsentInformation.PrivacyOptionsRequirementStatus == PrivacyOptionsRequirementStatus.Required);
    }

    static string TimeZone() { if (AdBuild.Test && Array.IndexOf(Dev.Args, "-zone") is var i and >= 0) return Dev.Args[i + 1]; using var c = new AndroidJavaClass("java.util.TimeZone"); using var z = c.CallStatic<AndroidJavaObject>("getDefault"); return z.Call<string>("getID"); }

    /// The first purpose of the European standard: keeping things on the phone.
    static bool Storage()
    {
        using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"); using var a = player.GetStatic<AndroidJavaObject>("currentActivity"); using var p = a.Call<AndroidJavaObject>("getSharedPreferences", a.Call<string>("getPackageName") + "_preferences", 0);
        return p.Call<string>("getString", "IABTCF_PurposeConsents", "").StartsWith("1");
    }

    static DebugGeography? Geography() { string[] a = Dev.Args; int i = Array.IndexOf(a, "-geo"); return i < 0 || i + 1 >= a.Length ? null : a[i + 1] switch { "eea" => DebugGeography.EEA, "us" => DebugGeography.RegulatedUSState, _ => DebugGeography.Other }; }
#else
    public static void Gather(Action<Action> ask) { }
    public static void Open(Action<bool> done) => done(false);
#endif
}
