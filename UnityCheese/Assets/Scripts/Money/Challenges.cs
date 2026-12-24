using System;
using System.Collections.Generic;
using UnityEngine;

/// Three small tasks a day. Only what is ridden alone counts. A missed day costs nothing.
/// The day is the device's own date, there is no other clock: whoever turns it ahead gets the next day early, but every date pays once only.
public static class Challenges
{
    public class Task { public string id, text, icon; public int now, goal; public bool claimed; public int reward => RemoteConfigService.Now.coinsDaily; public bool Done => now >= goal; }        // icon: name of a sprite in UI/Sprites

    class Kind { public string id, text, icon; public int goal; public Func<LevelData, bool> level; }      // level: some level must be like this, or the task is not to be done yet
    static readonly Kind[] Pool =
    {
        K("finish", "Finish two levels", "i_flag", 2), K("clean", "Finish a level without falling", "i_shield", 1), K("jumps", "Land five jumps", "i_jump", 5), K("stars", "Earn three stars in today's rides", "i_star", 3), K("checks", "Reach six checkpoints", "i_flag", 6),
        K("best", "Beat one of your best times", "i_clock", 1, l => Progress.Best(l) > l.par * .85f), K("quick", "Earn the time star on any level", "i_clock", 1, l => Progress.Done(l) && Progress.Best(l) <= l.par), K("steady", "Finish a level without a big wobble", "i_wheel", 1, Progress.Done)
    };
    static Kind K(string id, string text, string icon, int goal, Func<LevelData, bool> level = null) => new() { id = id, text = text, icon = icon, goal = goal, level = level };
    static Kind Of(string id) { foreach (var k in Pool) if (k.id == id) return k; return null; }
    static bool Can(Kind k) => k.level == null || Wallet.Levels && Array.Exists(Wallet.Levels.levels, l => k.level(l));

    public static bool On => Wallet.On && RemoteConfigService.Now.daily;
    static readonly List<Task> today = new(); static Save.Data shown; static int shownDay;
    /// Today's three, always up to date; the same objects until the day changes.
    public static IReadOnlyList<Task> Today { get { if (!On) return Array.Empty<Task>(); Turn(); return today; } }
    /// Every step, every collection, and a new day.
    public static event Action Changed;
    /// How many wait to be collected.
    public static int Waiting { get { int n = 0; if (On) { Turn(); foreach (var t in today) if (t.Done && !t.claimed) n++; } return n; } }
    public static TimeSpan Left { get { if (!On) return TimeSpan.Zero; Turn(); var left = Date(Save.D.day).AddDays(1) - Save.Clock(); return left > TimeSpan.Zero ? left : TimeSpan.Zero; } }

    /// The coins, once. False: not done or collected before.
    public static bool Claim(Task t)
    {
        if (!On) return false; Turn(); int i = today.IndexOf(t); if (i < 0 || !t.Done || t.claimed) return false; bool paid = false;
        Save.Commit(() => { paid = Collect(i); Save.Then(() => Changed?.Invoke()); }); return paid;
    }
    static bool Collect(int i)
    {
        var d = Save.D; string id = d.tasks[i]; d.claimed[i] = true; if (shown == d && i < today.Count) today[i].claimed = true; if (!Wallet.Pay($"daily.{d.day}.{id}", RemoteConfigService.Now.coinsDaily, "daily")) return false;
        Save.Then(() => AnalyticsService.Log("challenge_claimed", ("id", id))); return true;
    }

    // ---------- the day ----------
    static int Stamp(DateTime t) => t.Year * 10000 + t.Month * 100 + t.Day;
    static DateTime Date(int day) => new(day / 10000, day / 100 % 100, day % 100);

    /// Which day counts now. Forward: always. Back: not, the old day goes on (a flight west, somebody trying); only when the clock had run more than two days ahead and is back where it had been or later, it is believed again.
    static int Day(Save.Data d, int real, out int leap)
    {
        leap = d.leap; if (d.day == 0 || real == d.day) return real; double days = (Date(real) - Date(d.day)).TotalDays;
        if (days > 0) { if (days > 2 && leap == 0) leap = d.day; return real; }
        if (days >= -2 || leap == 0 || real < leap) return d.day; leap = 0; return real;
    }

    /// Brings the day up to date. What was finished and not collected is paid when it ends. While coins are switched off time stands still, so nothing is lost.
    internal static void Turn()
    {
        if (!Wallet.On) return; var d = Save.D; int day = Day(d, Stamp(Save.Clock()), out int leap); if (day == d.day && shown == d && shownDay == day) return;
        bool same = day == d.day && d.tasks.Count == 3; foreach (string id in d.tasks) same &= Of(id) != null; if (same) { Draw(); return; }
        Save.Commit(() =>
        {
            if (d.day != 0) for (int i = 0; i < d.tasks.Count; i++) if (!d.claimed[i] && Of(d.tasks[i]) is { } k && d.done[i] >= k.goal) Collect(i);
            d.day = day; d.leap = leap; d.repeats = Count($"repeat.{day}."); d.ads = Count($"ad.{day}."); d.tasks.Clear(); d.done.Clear(); d.claimed.Clear();
            foreach (var k in Pick(day)) { bool had = Wallet.Paid($"daily.{day}.{k.id}"); d.tasks.Add(k.id); d.done.Add(had ? k.goal : 0); d.claimed.Add(had); }
            Draw(); Save.Then(() => Changed?.Invoke());
        });
    }
    static int Count(string start) { int n = 0; foreach (string k in Save.D.paid) if (k.StartsWith(start, StringComparison.Ordinal)) n++; return n; }

    /// The date shuffles, the player's levels leave out what cannot be done yet. A date that comes back shows first what it has paid already, so it never pays more than three.
    static List<Kind> Pick(int day)
    {
        var all = new List<Kind>(Pool); var dice = new System.Random(day); for (int i = all.Count - 1; i > 0; i--) { int j = dice.Next(i + 1); (all[i], all[j]) = (all[j], all[i]); }
        var three = all.FindAll(k => Save.D.paid.Contains($"daily.{day}.{k.id}")); foreach (var k in all) if (three.Count < 3 && !three.Contains(k) && Can(k)) three.Add(k); return three;
    }

    static void Draw()
    {
        var d = Save.D; shown = d; shownDay = d.day; today.Clear();
        for (int i = 0; i < d.tasks.Count; i++) { var k = Of(d.tasks[i]); today.Add(new Task { id = k.id, text = k.text, icon = k.icon, goal = k.goal, now = d.done[i], claimed = d.claimed[i] }); }
    }

    // ---------- the ride ----------
    static int jumps, checks; static bool flying, wobbled;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Clear() { Changed = null; shown = null; jumps = checks = 0; }
    internal static void Began() => flying = wobbled = false;

    /// course: the wheel stands on the course. Counts in memory only; written at the finish, on pause and on leaving.
    internal static void Saw(RideEvent what, bool course)
    {
        switch (what)
        {
            case RideEvent.Jump: flying = true; break;
            case RideEvent.Land: if (flying && course) jumps++; flying = false; break;                    // an island beside the course is no landing
            case RideEvent.Fall: case RideEvent.Respawn: flying = false; break;
            case RideEvent.Critical: case RideEvent.Topple: wobbled = true; break;
            case RideEvent.Checkpoint: checks++; break;
        }
    }

    /// What has been counted so far, into the save.
    internal static void Keep()
    {
        if (jumps + checks == 0) return; int j = jumps, c = checks; jumps = checks = 0;
        Save.Commit(() => { if (j > 0) Achievements.Add("jumps", j); Step("jumps", j); Step("checks", c); Achievements.Check(); });
    }

    /// After Progress.Finish. before: the best time until now, 0 for none.
    internal static void Finished(LevelFlow.Result r, float before) => Save.Commit(() =>
    {
        Keep(); if (!wobbled) Achievements.Add("steady", 1); if (r.falls == 0) Achievements.Add("clean." + r.level.id, 1);
        Step("finish", 1); Step("stars", r.stars); if (r.falls == 0) Step("clean", 1); if (!wobbled) Step("steady", 1); if (r.record && before > 0) Step("best", 1); if (r.time <= r.level.par) Step("quick", 1);
        Achievements.Check();
    });

    static void Step(string id, int n)
    {
        if (!On || n <= 0) return; Turn(); var d = Save.D; int i = d.tasks.IndexOf(id); if (i < 0 || today[i].Done) return;
        today[i].now = d.done[i] = Math.Min(today[i].goal, d.done[i] + n); if (today[i].Done) Save.Then(() => AnalyticsService.Log("challenge_completed", ("id", id))); Save.Then(() => Changed?.Invoke());
    }
}
