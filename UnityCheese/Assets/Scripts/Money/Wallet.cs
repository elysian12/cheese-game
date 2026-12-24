using System;
using UnityEngine;

/// Cheese Coins. Every payment has a key and is made once. Nothing from multiplayer.
public static class Wallet
{
    const int Most = 9_999_999, Lines = 300, Dated = 600;                                                  // coins; lines of history; dated keys kept, more than a month of the busiest days
    public static bool On => RemoteConfigService.Now.economy;
    public static int Coins => Save.D.coins;
    /// By how much, and what for: "first", "repeat", "star", "daily", "ad", "shop", "welcome". Raised once it is saved.
    public static event Action<int, string> Changed;
    /// What the settling at this start brought, for a page that wants to say so (and then sets it to 0).
    public static int Welcomed;
    internal static LevelCatalog Levels => Ui.It ? Ui.It.catalog : null;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Clear() { Changed = null; Welcomed = 0; }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Begin() { if (LevelFlow.automated) return; RemoteConfigService.Changed += Settle; Settle(); }

    /// False when this key has been paid before.
    public static bool Pay(string key, int amount, string why)
    {
        if (!On || Paid(key)) return false; Save.Commit(() => { Mark(key); Book(key, Math.Max(0, amount), why); }); return true;
    }

    /// The day in "daily.20270103.jumps", 0 for keys that count for ever.
    static int DateOf(string key)
    {
        int i = key.IndexOf('.'); if (i < 0 || key.Length < i + 9 || !(key.StartsWith("daily.", StringComparison.Ordinal) || key.StartsWith("repeat.", StringComparison.Ordinal) || key.StartsWith("ad.", StringComparison.Ordinal))) return 0;
        return int.TryParse(key.AsSpan(i + 1, 8), out int day) ? day : 0;
    }
    internal static bool Paid(string key) { int day = DateOf(key); return day > 0 && day <= Save.D.floor || Save.D.paid.Contains(key); }

    /// The oldest days are forgotten whole, and from then on nothing up to them is paid.
    static void Mark(string key)
    {
        var d = Save.D; d.paid.Add(key); if (DateOf(key) == 0) return;
        while (true)
        {
            int n = 0, old = int.MaxValue; foreach (string k in d.paid) { int day = DateOf(k); if (day == 0) continue; n++; if (day != d.day && day < old) old = day; }
            if (n <= Dated || old == int.MaxValue) return; d.paid.RemoveAll(k => DateOf(k) == old); d.floor = Math.Max(d.floor, old);
        }
    }

    static void Book(string key, int amount, string why)
    {
        if (amount == 0) return; var d = Save.D; d.coins = (int)Math.Clamp((long)d.coins + amount, 0, Most); if (amount > 0) d.earned = (int)Math.Min((long)d.earned + amount, int.MaxValue); else d.spent = (int)Math.Min((long)d.spent - amount, int.MaxValue);
        int now = d.coins; d.ledger.Add(new Save.Entry { key = key, amount = amount, balance = now, at = new DateTimeOffset(Save.Clock()).ToUnixTimeSeconds() }); if (d.ledger.Count > Lines) d.ledger.RemoveRange(0, d.ledger.Count - Lines);
        Save.Then(() => { if (amount > 0) AnalyticsService.Log("coins_earned", ("source", why), ("amount", amount), ("balance", now)); Changed?.Invoke(amount, why); }); Achievements.Check();
    }

    /// At every start, and when the switches change: levels and stars that Progress knows and nobody has paid. Older players get all of theirs at once this way, and a save that was cut off gets the rest.
    public static void Settle()
    {
        var c = Levels; if (LevelFlow.automated || !c) return;
        Save.Commit(() =>
        {
            Achievements.Check(true);                                                                      // proven before: given without a celebration
            if (!On) return; Challenges.Turn(); var now = RemoteConfigService.Now; int sum = 0;
            foreach (var l in c.levels) { if (!Progress.Done(l)) continue; if (Due("first." + l.id)) sum += now.coinsFirst; sum += Stars(l) * now.coinsStar; }
            Book("welcome", sum, "welcome"); Welcomed += sum;
        });
    }
    static bool Due(string key) { if (Paid(key)) return false; Mark(key); return true; }
    static int Stars(LevelData l) { int n = 0, have = Progress.Stars(l); for (int i = 1; i <= have; i++) if (Due($"star.{l.id}.{i}")) n++; return n; }

    /// The price and the look in one write. False: owned, too few coins, or the shop is closed.
    public static bool Buy(Cosmetics.Item i)
    {
        int price = i.Price; if (!On || !RemoteConfigService.Now.shop || Cosmetics.Owned(i) || price <= 0 || Coins < price) return false;
        Save.Commit(() => { Save.D.owned.Add(i.id); Book("shop." + i.id, -price, "shop"); });
        AnalyticsService.Log("coins_spent", ("item", i.id), ("amount", price), ("balance", Coins)); AnalyticsService.Log("cosmetic_unlocked", ("item", i.id), ("how", "coins")); return true;
    }

    /// Coins for ads still to be had today.
    public static int AdsLeft { get { var c = RemoteConfigService.Now; if (!On || !c.coinAds || c.coinsAd <= 0) return 0; Challenges.Turn(); return Save.D.day <= Save.D.floor ? 0 : Math.Max(0, c.adsADay - Save.D.ads); } }
    /// A key for one showing of an ad.
    internal static string AdKey() => $"ad.{Save.D.day}.{Guid.NewGuid():N}";
    internal static bool PayAd(string key) { bool paid = false; Save.Commit(() => { paid = Pay(key, RemoteConfigService.Now.coinsAd, "ad"); if (paid) Save.D.ads++; }); return paid; }

    /// What one finished ride brought.
    public struct Haul { public int first, repeat, stars, newStars, total; public bool capped; }
    /// Called once per finished ride, after Progress.Finish.
    public static Haul Finished(LevelFlow.Result r, int starsBefore)
    {
        var h = new Haul(); if (!On || LevelFlow.automated) return h; var c = RemoteConfigService.Now; string id = r.level.id;
        Save.Commit(() =>
        {
            Challenges.Turn(); var d = Save.D;
            if (Pay("first." + id, c.coinsFirst, "first")) h.first = c.coinsFirst;
            else if (d.repeats >= c.repeatsADay || !Pay($"repeat.{d.day}.{d.repeats + 1}", c.coinsRepeat, "repeat")) h.capped = true;
            else { h.repeat = c.coinsRepeat; d.repeats++; }
            h.stars = Stars(r.level) * c.coinsStar; Book("star." + id, h.stars, "star");
        });
        h.newStars = Math.Max(0, Progress.Stars(r.level) - starsBefore); h.total = h.first + h.repeat + h.stars; return h;
    }
}
