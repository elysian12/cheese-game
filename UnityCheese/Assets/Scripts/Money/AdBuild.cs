using UnityEngine;

/// Which advertisements this build may show (Assets/Resources/AdBuild.asset). Test builds always use Google's test units. A store build shows nothing until the owner has filled in the real ids and ticked "approved".
public class AdBuild : ScriptableObject
{
    [Tooltip("The owner has decided on audience and privacy and set up AdMob. Until then a store build has no ads")] public bool approved;
    [Tooltip("ca-app-pub-...~...")] public string appId = "";
    [Tooltip("ca-app-pub-.../...")] public string rewarded = "", interstitial = "";
    [Tooltip("Decision on the audience: treat every player as a child")] public bool childDirected;
    [Tooltip("Ask for personalised ads where the player agrees. Needs the AD_ID permission, see AndroidManifest.xml")] public bool personalised;

    // Google's public test ids: https://developers.google.com/admob/unity/test-ads
    public const string TestApp = "ca-app-pub-3940256099942544~3347511713", TestRewarded = "ca-app-pub-3940256099942544/5224354917", TestInterstitial = "ca-app-pub-3940256099942544/1033173712";
#if CHEESE_TESTS || UNITY_EDITOR || UNITY_STANDALONE
    public const bool Test = true;
#else
    public const bool Test = false;
#endif
#if CHEESE_REAL_ADS
    const bool Try = true;       // Builder.BuildAdTest: the owner's own ids in a test build, to see that the setup is right. Only for emulators and phones listed under AdMob, Settings, Test devices
#else
    const bool Try = false;
#endif
    static AdBuild it; public static AdBuild It => it ? it : it = Resources.Load<AdBuild>("AdBuild") ?? CreateInstance<AdBuild>();
    static bool Real(string id, char mark) => id.StartsWith("ca-app-pub-") && id.IndexOf(mark) > 0 && !id.Contains("3940256099942544");
    public bool Live => approved && Real(appId, '~') && Real(rewarded, '/');
    /// Null: this build must not ask for such an ad.
    public string Unit(AdKind kind) => Try && kind == AdKind.Rewarded ? rewarded : Test ? kind == AdKind.Rewarded ? TestRewarded : TestInterstitial : !Live ? null : kind == AdKind.Rewarded ? rewarded : Real(interstitial, '/') ? interstitial : null;                 // no unit for full-screen ads yet: the launch has rewarded ads only
}
