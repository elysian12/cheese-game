using System;

/// An ad the player chose to watch, and what it is for: a look or coins. The reward is given when Google says it is due, once, and is saved in the same moment.
public static class RewardService
{
    public enum Outcome { Granted, ClosedEarly, Failed }
    public static bool Busy { get; private set; }
    /// What the last ad was for: look or coins.
    public static string What { get; private set; } = "";
    [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)] static void Clear() => Busy = false;

    /// This look can be had for an ad now.
    public static bool For(Cosmetics.Item i) => i.ad && RemoteConfigService.Now.lookAds && !Cosmetics.Owned(i);
    /// Is there anything an ad could bring? Without that none is loaded.
    public static bool Offers { get { if (Wallet.AdsLeft > 0) return true; foreach (var i in Cosmetics.All) if (For(i)) return true; return false; } }

    public static void Earn(Cosmetics.Item item, Action<Outcome> done)
    {
        if (Busy || Cosmetics.Owned(item)) return; if (!For(item)) { done(Outcome.Failed); return; }
        Watch(item.id, "look", () => { bool got = false; Save.Commit(() => { got = Cosmetics.Grant(item); Achievements.Check(); }); if (got) AnalyticsService.Log("cosmetic_unlocked", ("item", item.id), ("how", "ad")); return got; }, done);
    }

    public static void EarnCoins(Action<Outcome> done)
    {
        if (Busy) return; if (Wallet.AdsLeft <= 0) { done(Outcome.Failed); return; } string key = Wallet.AdKey(); Watch("coins", "coins", () => Wallet.PayAd(key), done);
    }

    static void Watch(string item, string what, Func<bool> give, Action<Outcome> done)
    {
        var ads = AdPlacementManager.It; if (!ads) { done(Outcome.Failed); return; }
        Busy = true; What = what; bool given = false, told = false; AnalyticsService.Log("rewarded_ad_accepted", ("item", item), ("for", what));
        void Tell(Outcome o) { if (told) return; told = true; Busy = false; if (o != Outcome.Granted) AnalyticsService.Log("rewarded_ad_missed", ("item", item), ("for", what), ("how", o == Outcome.Failed ? "failed" : "closed_early")); done(o); }
        ads.Watch(() =>
        {
            if (given) return; given = true; AnalyticsService.Log("rewarded_ad_completed", ("item", item), ("for", what));              // a second call for the same ad is worth nothing
            if (give()) AnalyticsService.Log("reward_granted", ("item", item), ("for", what));
        }, shown => { if (given) Tell(Outcome.Granted); else if (!shown) Tell(Outcome.Failed); else ads.After(1, () => Tell(given ? Outcome.Granted : Outcome.ClosedEarly)); });      // the reward may come just after the ad is gone
    }
}
