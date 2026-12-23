using System;

/// An ad the player chose to watch, and what it is for. The reward is given when Google says it is due, once, and is saved in the same moment.
public static class RewardService
{
    public enum Outcome { Granted, ClosedEarly, Failed }
    public static bool Busy { get; private set; }
    [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)] static void Clear() => Busy = false;

    public static void Earn(Cosmetics.Item item, Action<Outcome> done)
    {
        var ads = AdPlacementManager.It; if (Busy || !ads || Cosmetics.Owned(item)) return;
        Busy = true; bool given = false, told = false; AnalyticsService.Log("rewarded_ad_accepted", ("item", item.id));
        void Tell(Outcome o) { if (told) return; told = true; Busy = false; done(o); }
        ads.Watch(() =>
        {
            if (given) return; given = true; AnalyticsService.Log("rewarded_ad_completed", ("item", item.id));                             // a second call for the same ad is worth nothing
            if (Cosmetics.Grant(item)) { AnalyticsService.Log("reward_granted", ("item", item.id)); AnalyticsService.Log("cosmetic_unlocked", ("item", item.id)); }
        }, shown => { if (given) Tell(Outcome.Granted); else if (!shown) Tell(Outcome.Failed); else ads.After(1, () => Tell(given ? Outcome.Granted : Outcome.ClosedEarly)); });      // the reward may come just after the ad is gone
    }
}
