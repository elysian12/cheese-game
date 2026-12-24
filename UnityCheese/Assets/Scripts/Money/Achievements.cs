using System;
using System.Collections.Generic;
using UnityEngine;

/// Twelve badges for good. They bring no coins.
public static class Achievements
{
    public class Badge
    {
        public string id, name, text; public int goal; internal Func<int> count; public string Icon => "badge_" + id;
        public int Now => Got ? goal : Mathf.Clamp(count(), 0, goal); public bool Got => Save.D.badges.Contains(id);
    }
    public static readonly Badge[] All =
    {
        B("first_roll", "First Roll", "Finish a level", 1, () => Levels(Progress.Done)), B("perfect_balance", "Perfect Balance", "Finish a level without a big wobble", 1, () => Tally("steady")), B("sky_explorer", "Sky Explorer", "Finish five different levels", 5, () => Levels(Progress.Done)),
        B("jump_master", "Jump Master", "Land 100 jumps", 100, () => Tally("jumps")), B("cheese_collector", "Cheese Collector", "Earn 1,000 Cheese Coins", 1000, () => Save.D.earned), B("star_collector", "Star Collector", "Earn 15 stars", 15, () => Wallet.Levels ? Progress.Total(Wallet.Levels) : 0),
        B("speed_rider", "Speed Rider", "Earn the time star on three levels", 3, () => Levels(l => Progress.Done(l) && Progress.Best(l) <= l.par)), B("no_falls", "No Falls", "Finish five different levels without falling", 5, () => Levels(l => Tally("clean." + l.id) > 0)), B("fashion_rider", "Fashion Rider", "Own five new looks", 5, () => Save.D.owned.Count),
        B("village_explorer", "Village Explorer", "Earn three stars in Cheese Village", 1, () => Levels(l => l.id == "cheese-village" && Progress.Stars(l) == 3)), B("golden_rider", "Golden Rider", "Earn three stars on Golden Gateway", 1, () => Levels(l => l.id == "golden-gateway" && Progress.Stars(l) == 3)), B("champion", "Sky Meadows Champion", "Finish all ten levels", 10, () => Levels(Progress.Done))
    };
    static Badge B(string id, string name, string text, int goal, Func<int> count) => new() { id = id, name = name, text = text, goal = goal, count = count };
    static int Levels(Func<LevelData, bool> which) { int n = 0; if (Wallet.Levels) foreach (var l in Wallet.Levels.levels) if (which(l)) n++; return n; }

    /// A badge has just been earned (once ever, saved before this is raised). Not raised for those an older player had already proven at the first start.
    public static event Action<Badge> Earned;
    internal static void Tell(Badge b) => Earned?.Invoke(b);
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Clear() => Earned = null;

    static int Tally(string id) { foreach (var c in Save.D.counts) if (c.id == id) return c.n; return 0; }
    /// Inside a Save.Commit.
    internal static void Add(string id, int n) { foreach (var c in Save.D.counts) if (c.id == id) { c.n = (int)Math.Min((long)c.n + n, 1_000_000); return; } Save.D.counts.Add(new Save.Count { id = id, n = n }); }

    internal static void Check(bool quiet = false)
    {
        if (LevelFlow.automated) return; List<Badge> got = null; foreach (var b in All) if (!b.Got && b.count() >= b.goal) (got ??= new()).Add(b); if (got == null) return;
        Save.Commit(() => { foreach (var b in got) { Save.D.badges.Add(b.id); Save.Then(() => { AnalyticsService.Log("achievement_unlocked", ("id", b.id)); if (!quiet) Tell(b); }); } });
    }
}
