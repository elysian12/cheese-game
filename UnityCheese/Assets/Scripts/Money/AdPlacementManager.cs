using System;
using System.Collections;
using UnityEngine;

/// Decides where and when ads are loaded and shown, and starts everything that has to do with money once the menu is up. There are two places: the wardrobe (the player asks for it) and between two levels (off unless the owner turns it on).
public class AdPlacementManager : MonoBehaviour
{
    public enum Stock { Off, Loading, Ready, Empty }
    const double Fresh = 55 * 60, Away = 30 * 60;                                                          // Google's ads expire after an hour
    public static AdPlacementManager It { get; private set; }
    public static bool Multiplayer;                                                                        // Phase 12 sets it: no ads there, whatever the switches say
    public readonly AdFrequencyController frequency = new();
    /// Set while the wardrobe is open. An ad is only fetched if it could bring something: a look or coins.
    public bool wantsGift;

    class Shelf { public bool loading, ready; public int fails, turn; public double since, again; }
    readonly Shelf[] shelves = { new(), new() }; IAdService ads; bool starting, started, showing, between, wantsFull; double left = -1, begun;
    static double Now => Time.realtimeSinceStartupAsDouble;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot() { It = null; Multiplayer = false; if (LevelFlow.automated) return; It = new GameObject("Money").AddComponent<AdPlacementManager>(); DontDestroyOnLoad(It.gameObject); }

    void Start()
    {
        AnalyticsService.SessionStarted(); RemoteConfigService.Changed += Tidy; ConsentService.Changed += () => { AnalyticsService.Decide(); CrashReports.Decide(); Tidy(); };
#if UNITY_ANDROID && !UNITY_EDITOR
        Use(new AdMobService()); StartCoroutine(Begin());
#endif
    }

    /// The network to use. Tests bring their own.
    public void Use(IAdService service)
    {
        ads = service; started = starting = showing = between = false; for (int i = 0; i < 2; i++) shelves[i] = new Shelf { turn = shelves[i].turn + 1 };
        ads.Seen += k => AnalyticsService.Log("ad_shown", ("format", Name(k)));
        ads.Paid += (k, micros, currency, exact) => AnalyticsService.Log("ad_paid", ("format", Name(k)), ("for", k == AdKind.Rewarded ? RewardService.What : "between"), ("value", micros / 1e6), ("currency", currency), ("precision", exact));
    }
    static string Name(AdKind k) => k == AdKind.Rewarded ? "rewarded" : "interstitial";

    IEnumerator Begin()
    {
        while (!Free) yield return null; yield return new WaitForSecondsRealtime(.5f);                      // first the menu, then the network
        RemoteConfigService.Connect(ok => { if (!ok) return; AnalyticsService.Connected(); CrashReports.Connected(); });
        ConsentService.Gather(form => StartCoroutine(WhenFree(form)));
    }
    static bool Free => Ui.It && Ui.Top == Ui.It.menu && Ui.It.menu.Ready && !Curtain.Busy;
    static IEnumerator WhenFree(Action act) { while (!Free) yield return null; act(); }                     // no form in the middle of a ride
    public void After(float seconds, Action act) { StartCoroutine(Wait()); IEnumerator Wait() { yield return new WaitForSecondsRealtime(seconds); act(); } }

    // ---------- loading ----------
    bool Allowed(AdKind k) { var c = RemoteConfigService.Now; return ads != null && ConsentService.Ads && !Multiplayer && c.ads && AdBuild.It.Unit(k) != null && (k == AdKind.Rewarded ? c.rewarded : c.interstitials && RemoteConfigService.Share < c.rollout && frequency.Shown < c.perSession); }
    bool Wanted(AdKind k) => k == AdKind.Rewarded ? wantsGift && RewardService.Offers : wantsFull;

    void Update()
    {
        if (ads == null || showing) return;
        for (int i = 0; i < 2; i++)
        {
            var k = (AdKind)i; var s = shelves[i]; if (s.ready && Now - s.since > Fresh) { ads.Drop(k); s.ready = false; }
            if (Wanted(k) && !s.loading && !s.ready && Now >= s.again && Allowed(k)) Load(k, s);
        }
    }

    void Load(AdKind k, Shelf s)
    {
        if (!started) { if (!starting) { starting = true; void Up(bool ok) { starting = false; started = ok; if (!ok) s.again = Now + 30; } Try(() => ads.Start(Up), () => Up(false)); } return; }
        s.loading = true; int turn = ++s.turn; Debug.Log($"MONEY loading {Name(k)}");
        void Done(bool ok, string why)
        {
            if (turn != s.turn) return; s.loading = false; s.ready = ok; Debug.Log($"MONEY {Name(k)} {(ok ? "loaded" : "not loaded: " + why)}"); if (ok) { s.fails = 0; s.since = Now; if (!Allowed(k)) Tidy(); return; }
            s.again = Now + Math.Min(300, 5 << Math.Min(s.fails++, 6)); AnalyticsService.Log("ad_load_failed", ("format", Name(k)), ("reason", why));         // 5 s, 10 s, 20 s ... 5 minutes
        }
        Try(() => ads.Load(k, AdBuild.It.Unit(k), Done), () => Done(false, "exception"));
    }
    /// Whatever goes wrong inside somebody else's library, no button stays stuck.
    static void Try(Action act, Action failed) { try { act(); } catch (Exception e) { Debug.LogException(e); failed(); } }

    /// Something was switched off: nothing stays on the shelf.
    void Tidy() { if (ads == null || showing) return; for (int i = 0; i < 2; i++) if (shelves[i].ready && !Allowed((AdKind)i)) { ads.Drop((AdKind)i); shelves[i].ready = false; Debug.Log($"MONEY {Name((AdKind)i)} dropped"); } }

    // ---------- the wardrobe ----------
    public Stock Gift { get { var s = shelves[0]; return !Allowed(AdKind.Rewarded) ? Stock.Off : s.ready && ads.Ready(AdKind.Rewarded) ? Stock.Ready : s.loading || starting || s.fails == 0 ? Stock.Loading : Stock.Empty; } }

    public void Watch(Action earned, Action<bool> closed)
    {
        RemoteConfigService.Apply(); if (showing || Gift != Stock.Ready) { closed(false); return; }
        showing = true; shelves[0].ready = false; void Over(bool shown) { showing = false; closed(shown); } Try(() => ads.Show(AdKind.Rewarded, () => frequency.AdShown(false, Now), earned, Over), () => Over(false));
    }

    // ---------- between two levels ----------
    /// A level begins: fetch an ad for later, if there is to be one.
    public void LevelStarted(int level) { RemoteConfigService.Apply(); wantsFull = level >= RemoteConfigService.Now.minLevel && Allowed(AdKind.Interstitial); }
    public void LevelFinished() => frequency.LevelFinished();

    /// Goes on, after an ad if one is due and ready. Never waits for one.
    public void Between(int level, Action go)
    {
        if (between) return; RemoteConfigService.Apply(); string no = frequency.Refuses(RemoteConfigService.Now, RemoteConfigService.Share, Multiplayer, level, Now) ?? (!Allowed(AdKind.Interstitial) ? "not allowed" : showing || !shelves[1].ready || !ads.Ready(AdKind.Interstitial) ? "none ready" : null);
        Debug.Log($"MONEY after level {level}: {no ?? "ad"}"); if (no != null) { go(); return; }
        between = showing = true; shelves[1].ready = false; bool open = false, gone = false;
        void On() { if (gone) return; gone = true; between = showing = false; go(); }
        Try(() => ads.Show(AdKind.Interstitial, () => { open = true; frequency.AdShown(true, Now); }, null, _ => On()), On); After(4, () => { if (!open) On(); });          // it never came up: the player does not notice
    }

    // ---------- coming and going ----------
    void OnApplicationPause(bool paused)
    {
        if (paused) { Save.Flush(); left = Now; if (!showing) AnalyticsService.SessionSoFar(Now - begun); return; }
        if (left < 0) return; if (Now - left > Away) { frequency.NewSession(); AnalyticsService.SessionStarted(); begun = Now; } left = -1;
    }
}
