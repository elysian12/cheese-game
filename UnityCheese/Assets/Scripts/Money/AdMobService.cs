#if UNITY_ANDROID && !UNITY_EDITOR
using System;
using GoogleMobileAds.Api;
using GoogleMobileAds.Common;

/// Google AdMob. Its events come on other threads: all of them are handed on in Unity's next frame.
public class AdMobService : IAdService
{
    RewardedAd gift; InterstitialAd full;
    public event Action<AdKind> Seen; public event Action<AdKind, long, string, string> Paid;
    static void Main(Action a) => MobileAdsEventExecutor.ExecuteInUpdate(a);

    public void Start(Action<bool> ready)
    {
        var b = AdBuild.It; var c = new RequestConfiguration
        {
            MaxAdContentRating = MaxAdContentRating.G, AgeRestrictedTreatment = b.childDirected ? AgeRestrictedTreatment.Child : AgeRestrictedTreatment.Unspecified,
            PublisherPrivacyPersonalizationState = b.personalised && !b.childDirected ? PublisherPrivacyPersonalizationState.Default : PublisherPrivacyPersonalizationState.Disabled
        };
        MobileAds.SetRequestConfiguration(c);
        MobileAds.Initialize(s => Main(() => { c.PublisherFirstPartyIdEnabled = false; MobileAds.SetRequestConfiguration(c); ready(s != null); }));      // that one is only taken once it runs
    }

    public void Load(AdKind kind, string unit, Action<bool, string> done)
    {
        MobileAds.SetApplicationMuted(Sound.Muted);
        if (kind == AdKind.Rewarded) RewardedAd.Load(unit, new AdRequest(), (ad, e) => Main(() => { if (e != null || ad == null) { done(false, Why(e)); return; } Drop(kind); gift = ad; ad.OnAdPaid += v => Pay(kind, v); ad.OnAdImpressionRecorded += () => Main(() => Seen?.Invoke(kind)); done(true, ""); }));
        else InterstitialAd.Load(unit, new AdRequest(), (ad, e) => Main(() => { if (e != null || ad == null) { done(false, Why(e)); return; } Drop(kind); full = ad; ad.OnAdPaid += v => Pay(kind, v); ad.OnAdImpressionRecorded += () => Main(() => Seen?.Invoke(kind)); done(true, ""); }));
    }
    static string Why(LoadAdError e) => e == null ? "unknown" : e.GetCode() switch { 0 => "internal", 1 => "invalid_request", 2 => "network", 3 => "no_fill", int n => "code_" + n };
    void Pay(AdKind kind, AdValue v) => Main(() => Paid?.Invoke(kind, v.Value, v.CurrencyCode, v.Precision.ToString()));

    public bool Ready(AdKind kind) => kind == AdKind.Rewarded ? gift != null && gift.CanShowAd() : full != null && full.CanShowAd();

    public void Show(AdKind kind, Action opened, Action earned, Action<bool> closed)
    {
        void Up() => Main(opened); void Over() => Main(() => closed(true)); void Failed(AdError e) => Main(() => { UnityEngine.Debug.Log("MONEY could not show: " + e.GetMessage()); closed(false); });
        if (kind == AdKind.Rewarded) { gift.OnAdFullScreenContentOpened += Up; gift.OnAdFullScreenContentClosed += Over; gift.OnAdFullScreenContentFailed += Failed; gift.Show(_ => Main(earned)); }
        else { full.OnAdFullScreenContentOpened += Up; full.OnAdFullScreenContentClosed += Over; full.OnAdFullScreenContentFailed += Failed; full.Show(); }
    }

    public void Drop(AdKind kind) { if (kind == AdKind.Rewarded) { gift?.Destroy(); gift = null; } else { full?.Destroy(); full = null; } }
}
#endif
