using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

/// QA_MODE=coins: coins, save, tasks and badges, first the rules alone with a made-up clock and folder, then ads and real finishes in the game.
/// QA_MODE=cointime: what three made-up players would have after 1, 7 and 30 days. A simulation, not people.
public partial class QaProbe
{
    IEnumerator Coins()
    {
        Unplayed(); RemoteConfigService.Recall(); yield return ToMenu(); QaCoins.Rules(Path.Combine(Out, "coinsave"), Check); Save.Clock = () => DateTime.Now; Save.breakAt = 0; Save.Use(Out); Unplayed(); RemoteConfigService.Recall();
        // ---- ads: a network that does what the test says ----
        var ads = new PlayAds(); M.Use(ads); ConsentService.Know(true, true, true, false); var said = new List<string>(); void Ear(string s) => said.Add(s); AnalyticsService.Noted += Ear; int Heard(string s) => said.Count(x => x.StartsWith(s)); RewardService.Outcome? how = null; void Told(RewardService.Outcome o) => how = o;
        IEnumerator Begin() { how = null; M.wantsGift = true; yield return Wait(() => M.Gift == AdPlacementManager.Stock.Ready, 8); RewardService.EarnCoins(Told); }
        yield return Begin(); Check("Ad: nothing before the reward is due", Wallet.Coins == 0 && RewardService.Busy, ""); ads.Open(AdKind.Rewarded); var twice = ads.earned; ads.earned(); ads.earned(); ads.closed(true); ads.closed(true); twice(); yield return Sleep(1.2f); twice(); Check("Ad watched, five callbacks: 50 coins once", Wallet.Coins == 50 && how == RewardService.Outcome.Granted && Wallet.AdsLeft == 4 && Heard("coins_earned source=ad") == 1 && Heard("rewarded_ad_completed item=coins") == 1, $"{Wallet.Coins} coins, {Wallet.AdsLeft} left");
        yield return Begin(); ads.Open(AdKind.Rewarded); ads.closed(true); yield return Sleep(1.4f); Check("Ad closed early: nothing", Wallet.Coins == 50 && how == RewardService.Outcome.ClosedEarly && Wallet.AdsLeft == 4 && !RewardService.Busy, $"{how}"); ads.earned(); ads.earned(); Check("Its reward comes much later, twice: paid once", Wallet.Coins == 100 && Wallet.AdsLeft == 3, $"{Wallet.Coins}");
        yield return Begin(); ads.closed(false); yield return null; Check("Ad cannot be shown: nothing, not stuck", Wallet.Coins == 100 && how == RewardService.Outcome.Failed && !RewardService.Busy, $"{how}");
        for (int i = 0; i < 3; i++) { yield return Begin(); ads.Open(AdKind.Rewarded); ads.earned(); ads.closed(true); yield return null; } int shows = ads.shows; how = null; RewardService.EarnCoins(Told); Check("Five a day, the sixth is not even shown", Wallet.Coins == 250 && Wallet.AdsLeft == 0 && how == RewardService.Outcome.Failed && ads.shows == shows, $"{Wallet.Coins}");
        foreach (var i in Cosmetics.All) if (i.ad) Cosmetics.Grant(i); int loads = ads.loads.Count; ads.Drop(AdKind.Rewarded); M.Use(ads); yield return Sleep(.5f); Check("Nothing left that an ad could bring: none is loaded", ads.loads.Count == loads && !RewardService.Offers, ""); M.wantsGift = false; Wallet.Settle(); Check("Badge for five looks came with them", Achievements.All.First(b => b.id == "fashion_rider").Got, "");
        // ---- real finishes ----
        Unplayed(); int first = 0; IEnumerator Level(int i) { yield return Wait(() => !Curtain.Busy); LevelFlow.Play(i); yield return Wait(() => Now == $"Level_{i + 1:00}" && LevelFlow.It && !Curtain.Busy, 40); yield return Wait(() => !R.hold, 20); }
        IEnumerator Win(float time, int falls) { var r = R; r.autopilot = true; r.input = default; r.runTime = time; r.falls = falls; var d = FindObjectsByType<Platform>().First(p => p.finish); Put(r, d.transform.position + Vector3.up * .55f, d.transform.eulerAngles.y); yield return Wait(() => r.finished, 4); yield return null; first = LevelFlow.result.haul.total; }
        IEnumerator Restarted() { yield return Wait(() => !Curtain.Busy); var old = R; LevelFlow.Restart(); yield return Wait(() => R && R != old && !Curtain.Busy && !R.hold, 20); }
        yield return Level(0); for (int i = 0; i < 3; i++) yield return Restarted(); Check("Three restarts bring nothing", Wallet.Coins == 0, $"{Wallet.Coins}"); float par = LevelFlow.It.level.par; yield return Win(par + 20, 5); int daily = Save.D.ledger.Where(e => e.key.StartsWith("daily")).Sum(e => e.amount); Check("First finish, one star: 65 coins", first == 65 && LevelFlow.result.haul.first == 50 && LevelFlow.result.haul.stars == 15 && Wallet.Coins == 65 + daily, $"{first}, {Wallet.Coins}");
        yield return Restarted(); yield return Win(par - 5, 0); Check("Again with three stars: 10 and 30", first == 40 && LevelFlow.result.haul.newStars == 2, $"{first}"); yield return Restarted(); R.input = new RideInput { jump = true }; R.autopilot = true; yield return null; R.input = default; yield return Wait(() => R.grounded, 3); yield return Sleep(.2f); int before = Wallet.Coins; yield return Win(par - 5, 0); Check("Again: 10 only", first == 10 && Wallet.Coins == before + 10, $"{first}"); Check("The jump was counted", Save.D.counts.Any(c => c.id == "jumps" && c.n == 1), string.Join(" ", Save.D.counts.Select(c => $"{c.id}={c.n}")));
        yield return Restarted(); before = Wallet.Coins; int tasks = Save.D.done.Sum(); LevelFlow.It.shared = true; yield return Win(par - 5, 0); Check("A ride with others brings nothing", Wallet.Coins == before && Save.D.done.Sum() == tasks, ""); yield return ToMenu(); yield return Level(0); LevelFlow.automated = true; yield return Win(par - 5, 0); Check("A bot's ride brings nothing", Wallet.Coins == before && Save.D.done.Sum() == tasks, ""); LevelFlow.automated = false;
        int had = Wallet.Coins; Save.Use(Out); Wallet.Settle(); Check("Next start: the same coins", Wallet.Coins == had, $"{had}"); AnalyticsService.Noted -= Ear; Unplayed(); yield return ToMenu();
    }

    /// QA_MODE=journey QA_STORY=1: filmed from the first start: a real ride, its coins, a challenge, the badges, a hat bought with them, and the next ride with it. Nothing is given: the coins are those the ride earned. QA_DAY: the day whose challenges are shown.
    IEnumerator CoinStory()
    {
        System.IO.Directory.CreateDirectory(Out + "/frames"); Save.Clock = () => new DateTime(2027, 1, 1, 12, 0, 0).AddDays(Num("QA_DAY", 0)); Unplayed(); RemoteConfigService.Recall(); Save.Use(Out); Wallet.Settle(); QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1; Time.captureFramerate = 60; yield return ToMenu(); int f = 0; bool on = true; using var tape = new Tape(); MusicAt(0);
        IEnumerator Roll() { while (on) { yield return new WaitForEndOfFrame(); tape.Frame(true); fingerShown -= 1 / 60f; if (f++ % 2 == 0) { var pic = ScreenCapture.CaptureScreenshotAsTexture(); System.IO.File.WriteAllBytes($"{Out}/frames/{f / 2:00000}.jpg", pic.EncodeToJPG(93)); Destroy(pic); } } }
        void Say(string s) => Line($"{f / 60f:F2}|{s}"); IEnumerator For(float s) { yield return new WaitForSeconds(s); }
        IEnumerator Press(Component b, float then) { var t = (RectTransform)b.transform; finger = t.TransformPoint(t.rect.center); fingerShown = .5f; yield return For(.16f); bool hit = Tap(b); if (!hit) Check($"Tap on {b.name}", false, ""); yield return For(then); }
        void Go(int seed) { var r = R; r.autopilot = true; var t = r.GetComponent<TouchInput>(); t.Fed = true; Phone(r); t.Place(); var bot = r.gameObject.AddComponent<AutoPlay>(); bot.enabled = false; bot.Setup(); var hand = new Hand(t, 5, .04f); var th = r.gameObject.AddComponent<Thumbs>(); th.player = new Player(r, bot, seed, .16f, .02f, .05f) { hand = hand }; th.rider = r; th.glass = hand.glass; }
        StartCoroutine(Roll()); Say("menu"); yield return For(3); yield return Press(U.play, .1f); yield return Ready(U.welcome); yield return For(1); yield return Press(U.welcome.GetComponent<Welcome>().go, .1f);
        yield return Wait(() => Now == "Level_01" && !Curtain.Busy, 30); yield return Wait(() => !R.hold, 30); Say("ride"); Go((int)Num("QA_SEED", 1)); var r1 = R; yield return Wait(() => r1.finished, 240); Say("finish"); yield return For(7); Say($"ride paid {LevelFlow.result.haul.total}, falls {r1.falls}, stars {LevelFlow.result.stars}, coins {Wallet.Coins}");
        yield return Press(U.victory.GetComponent<Victory>().map, .1f); yield return Ready(U.map); yield return For(1.2f); Ui.Back(); yield return Ready(U.menu); yield return For(1);
        Say("challenges"); yield return Press(U.daily, .1f); yield return Ready(U.tasks); yield return For(1.8f); int took = 0; foreach (var c in U.tasks.GetComponent<Tasks>().cards) if (c.collect.gameObject.activeInHierarchy) { took++; yield return Press(c.collect, 2.2f); } Say($"collected {took}, coins {Wallet.Coins}"); yield return For(.8f); Ui.Back(); yield return Ready(U.menu);
        Say("badges"); yield return Press(U.medals, .1f); yield return Ready(U.badges); yield return For(3); Ui.Back(); yield return Ready(U.menu);
        Say("wardrobe"); yield return Press(U.looks, .1f); yield return Ready(U.wardrobe); var w = U.wardrobe.GetComponent<Wardrobe>(); yield return For(1); yield return Press(w.tabs[2], .9f); foreach (string id in new[] { "hat_crown", "hat_party", "hat_straw" }) yield return Press(w.cards[Array.FindIndex(Cosmetics.All, x => x.id == id)], 1.5f);
        int had = Wallet.Coins; Say("buy"); yield return Press(w.act, .1f); yield return Ready(U.dialog); yield return For(1.1f); yield return Press(U.yes, 4); Say("bought"); Check("The hat was paid with the ride's own coins", had >= 150 && Wallet.Coins == had - 150 && Cosmetics.Worn(Cosmetics.Slot.Hat).id == "hat_straw", $"{had} before, {Wallet.Coins} after");
        Ui.Back(); yield return Ready(U.menu); yield return For(.8f); Say("next ride"); yield return Press(U.play, .1f); yield return Wait(() => Now == "Level_02" && !Curtain.Busy, 30); yield return Wait(() => !R.hold, 30); Go(3); yield return For(Num("QA_TAIL", 12)); on = false; yield return null; tape.Save($"{Out}/sound.wav"); Say("end"); Save.Clock = () => DateTime.Now; Unplayed();
    }

    void CoinTime() { Unplayed(); RemoteConfigService.Recall(); QaCoins.Time(Out, Line, Check); Save.Clock = () => DateTime.Now; Save.Use(Out); Unplayed(); }
}

public static class QaCoins
{
    static LevelData[] All => Wallet.Levels.levels; static DateTime now; static string dir;
    static void Forgotten() { foreach (var l in All) { PlayerPrefs.DeleteKey("best." + l.id); PlayerPrefs.DeleteKey("stars." + l.id); } foreach (var i in Cosmetics.All) PlayerPrefs.DeleteKey("own." + i.id); foreach (var s in new[] { "Scarf", "Cheese", "Hat", "Trail" }) PlayerPrefs.DeleteKey("wear." + s); }
    /// Somebody who has just installed the game. where: "" keeps everything in memory.
    static void New(string where) { Forgotten(); Save.breakAt = 0; Save.Use(where); if (where != "") { Directory.CreateDirectory(where); foreach (var f in Directory.GetFiles(where, "save.*")) File.Delete(f); } PlayerPrefs.DeleteKey("ads.config"); RemoteConfigService.Recall(); now = new DateTime(2027, 1, 10, 12, 0, 0); Save.Clock = () => now; Wallet.Settle(); }
    /// The game was closed (or died) and starts again.
    static void Start() { Save.breakAt = 0; Save.Use(dir); Wallet.Settle(); }
    static void Config(string text) { var c = MonetizationConfig.Parse(text).ToString(); var d = c.Split(';').Select(p => p.Split('=')).ToDictionary(p => p[0], p => p[1]); RemoteConfigService.Receive(k => d.TryGetValue(k, out string v) ? v : null); RemoteConfigService.Apply(); Wallet.Settle(); }

    /// One finished ride, as LevelFlow does it.
    static Wallet.Haul Ride(int i, float pace = 1.2f, int falls = 5, int jumps = 0, int checks = 0, bool wobble = true)
    {
        var l = All[i]; Challenges.Began(); Course(jumps, checks, wobble); float was = Progress.Best(l), time = l.par * pace; int had = Progress.Stars(l); bool record = Progress.Finish(l, time, falls); Wallet.Haul h = default;
        var r = new LevelFlow.Result { level = l, time = time, best = Progress.Best(l), falls = falls, stars = Progress.Rate(l, time, falls), record = record, first = was <= 0 }; Save.Commit(() => { h = Wallet.Finished(r, had); Challenges.Finished(r, was); }); return h;
    }
    static void Course(int jumps, int checks, bool wobble) { for (int k = 0; k < jumps; k++) { Challenges.Saw(RideEvent.Jump, false); Challenges.Saw(RideEvent.Land, true); } for (int k = 0; k < checks; k++) Challenges.Saw(RideEvent.Checkpoint, true); if (wobble) Challenges.Saw(RideEvent.Critical, true); }
    static int Paid(string start) => Save.D.ledger.Where(e => e.key.StartsWith(start)).Sum(e => e.amount);
    static Challenges.Task Task(string id) => Challenges.Today.FirstOrDefault(t => t.id == id);
    /// The next day that offers this task.
    static Challenges.Task Until(string id) { for (int i = 0; i < 200 && Task(id) == null; i++) now = now.AddDays(1); return Task(id); }

    public static void Rules(string folder, Action<string, bool, string> check)
    {
        dir = folder; string file = Path.Combine(dir, "save.json"), old = Path.Combine(dir, "save.old");
        // ---- payments ----
        New(dir); Check("New player: no coins, nothing owned, three tasks", Wallet.Coins == 0 && Save.D.owned.Count == 0 && Challenges.Today.Count == 3); Check("A key pays once", Wallet.Pay("test.a", 5, "x") && !Wallet.Pay("test.a", 5, "x") && Wallet.Coins == 5); Start(); Check("...also after a restart", !Wallet.Pay("test.a", 5, "x") && Wallet.Coins == 5);
        New(dir); var h = Ride(0); Check("First finish with one star: 50 and 15", h.first == 50 && h.stars == 15 && h.newStars == 1 && h.repeat == 0 && h.total == 65, $"{h.total}"); h = Ride(0, .9f, 0); Check("Then three stars: 10 and 30", h.first == 0 && h.repeat == 10 && h.stars == 30 && h.newStars == 2, $"{h.total}"); h = Ride(0, .8f, 0); Check("Then nothing new: 10", h.total == 10 && !h.capped, $"{h.total}");
        for (int i = 0; i < 20; i++) h = Ride(0); Check("Ten repeats a day are paid, not more", Paid("repeat.") == 100 && h.capped && h.total == 0, $"{Paid("repeat.")}"); Start(); h = Ride(0); Check("...also after a restart", h.capped); now = now.AddDays(1); h = Ride(0); Check("...and again the next day", h.repeat == 10);
        New(dir); for (int i = 0; i < 50; i++) { Challenges.Began(); Course(3, 2, false); Challenges.Keep(); } Check("50 rides given up: no coins", Wallet.Coins == 0); Check("Their jumps count for the badge", Achievements.All.First(b => b.id == "jump_master").Got);
        New(dir); Challenges.Began(); Challenges.Saw(RideEvent.Jump, true); Challenges.Saw(RideEvent.Fall, false); Challenges.Saw(RideEvent.Respawn, false); Challenges.Saw(RideEvent.Land, true); Challenges.Saw(RideEvent.Jump, true); Challenges.Saw(RideEvent.Land, false); Challenges.Keep(); Check("A jump into the void or onto an island is no landing", Save.D.counts.All(c => c.id != "jumps"));
        bool seen = false; void Hear(int n, string w) => seen = File.ReadAllText(file).Contains("test.b"); Wallet.Changed += Hear; Wallet.Pay("test.b", 1, "x"); Wallet.Changed -= Hear; Check("Pages hear of coins after they are on the disk", seen); void Broken(int n, string w) => throw new Exception("on purpose (a page that fails)"); Wallet.Changed += Broken; bool on = Wallet.Pay("test.c", 1, "x"); Wallet.Changed -= Broken; Check("A page that fails does not stop the payment", on && Wallet.Coins == 2);
        // ---- shop ----
        New(dir); var rare = Cosmetics.All.First(i => i.rarity == Cosmetics.Rarity.Rare); Wallet.Pay("test.s", 399, "x"); Check("399 coins do not buy a rare look", !Wallet.Buy(rare) && Wallet.Coins == 399); Wallet.Pay("test.t", 1, "x"); Check("400 do, exactly", Wallet.Buy(rare) && Wallet.Coins == 0 && Cosmetics.Owned(rare) && Save.D.spent == 400); Wallet.Pay("test.u", 400, "x"); Check("Not twice", !Wallet.Buy(rare) && Wallet.Coins == 400); var other = Cosmetics.All.Last(i => i.rarity == Cosmetics.Rarity.Rare); Config("coin_shop_enabled=false"); Check("Shop closed: no buying, what is owned stays", !Wallet.Buy(other) && Cosmetics.Owned(rare) && Wallet.Coins == 400);
        New(dir); Save.D.coins = 9_999_990; Save.D.earned = int.MaxValue - 5; Wallet.Pay("test.o", 1000, "x"); Check("Never more than 9,999,999, no overflow", Wallet.Coins == 9_999_999 && Save.D.earned == int.MaxValue, $"{Wallet.Coins}"); Wallet.Pay("test.n", -500, "x"); Check("A negative payment takes nothing", Wallet.Coins == 9_999_999);
        // ---- killed while writing ----
        for (int step = 1; step <= 5; step++)
        {
            New(dir); Wallet.Pay("test.k", 400, "x"); Wallet.Pay("test.l", 1, "x"); Save.breakAt = step; Wallet.Buy(rare); Start(); bool got = Cosmetics.Owned(rare); Check($"Killed while buying, step {step}: price and look together or not at all", got ? Wallet.Coins == 1 : Wallet.Coins == 401, $"{(got ? "bought" : "not bought")}, {Wallet.Coins} coins"); if (!got) Wallet.Buy(rare); Start(); Check($"  and then it works", Cosmetics.Owned(rare) && Wallet.Coins == 1);
            New(dir); foreach (var f in Directory.GetFiles(dir, "save.*")) File.Delete(f); Save.Use(dir); Save.breakAt = step; Wallet.Settle(); Ride(0); Start(); int sum = Wallet.Coins - Paid("daily."); Check($"Killed at the very first writing, step {step}: the finish is paid once all the same", sum == 65, $"{sum}"); Start(); Check("  and stays so", Wallet.Coins - Paid("daily.") == 65);
        }
        New(dir); Save.breakAt = 1; Ride(0); int kept = Wallet.Coins; Check("Full disk: the game goes on, coins are there", kept >= 65 && !Save.Flush()); Save.breakAt = 0; Check("...and are written once there is room", Save.Flush()); Start(); Check("...and are there at the next start", Wallet.Coins == kept, $"{Wallet.Coins}");
        // ---- damaged ----
        foreach (var (what, hurt) in new (string, Func<string, string>)[] { ("one digit changed", s => s.Replace("\"coins\":", "\"coins\":9")), ("cut in half", s => s[..(s.Length / 2)]), ("empty", _ => ""), ("rubbish", _ => "\0\0\0{{{\n]") })
        {
            New(dir); Wallet.Pay("test.d", 100, "x"); Wallet.Pay("test.e", 1, "x"); File.WriteAllText(file, hurt(File.ReadAllText(file))); Start(); Check($"Damaged ({what}): the backup counts", Wallet.Coins is 100 or 101, $"{Wallet.Coins}"); Check("  the damaged file is kept aside", Directory.GetFiles(dir, "save.damaged-*").Length == 1);
        }
        New(dir); Ride(0); Ride(1); Wallet.Pay("test.f", 5, "x"); foreach (var f in new[] { file, old }) File.WriteAllText(f, "x"); Start(); Check("Both damaged: levels and stars are paid again from what Progress knows", Wallet.Coins == 130 && Directory.GetFiles(dir, "save.damaged-*").Length == 2, $"{Wallet.Coins}");
        New(dir); Wallet.Pay("test.v", 7, "x"); Save.Commit(() => Save.D.version = 2); Start(); Check("A save from a newer game: read, and a copy of it is kept", Wallet.Coins == 7 && Save.D.version == 1 && Directory.GetFiles(dir, "save.v2-*").Length == 1);
        // ---- from Phase 14 ----
        New(dir); foreach (var f in Directory.GetFiles(dir, "save.*")) File.Delete(f); for (int i = 0; i < 7; i++) Progress.Finish(All[i], All[i].par * (i < 4 ? .9f : 1.3f), i < 4 ? 0 : 9); PlayerPrefs.SetInt("own.scarf_sky", 1); PlayerPrefs.SetInt("own.cheese_wax", 1); PlayerPrefs.SetString("wear.Scarf", "scarf_sky"); PlayerPrefs.SetString("wear.Cheese", "cheese_blue"); Wallet.Welcomed = 0; Start();
        Check("Phase 14 player: looks and scarf kept, a look never owned is not worn", Cosmetics.Owned(Of("scarf_sky")) && Cosmetics.Owned(Of("cheese_wax")) && Cosmetics.Worn(Cosmetics.Slot.Scarf).id == "scarf_sky" && Cosmetics.Worn(Cosmetics.Slot.Cheese).Free); Check("Phase 14 player: 7 levels and 15 stars are 575 coins, in one go", Wallet.Coins == 575 && Wallet.Welcomed == 575 && Save.D.ledger.Count == 1 && Save.D.ledger[0].key == "welcome", $"{Wallet.Coins}"); Start(); Check("  once", Wallet.Coins == 575 && Save.D.ledger.Count == 1); Check("  the old keys are still there", PlayerPrefs.GetInt("own.scarf_sky") == 1 && PlayerPrefs.GetString("wear.Scarf") == "scarf_sky");
        var got1 = Achievements.All.Where(b => b.Got).Select(b => b.id).OrderBy(x => x).ToArray(); Check("Phase 14 player: the badges already proven", got1.SequenceEqual(new[] { "first_roll", "sky_explorer", "speed_rider", "star_collector" }), string.Join(" ", got1)); Check("Riding level 1 again pays as a repeat", Ride(0, .9f, 0).total == 10);
        // ---- badges ----
        New(dir); int told = 0; void Earned(Achievements.Badge b) => told++; Achievements.Earned += Earned; for (int i = 0; i < 10; i++) Ride(i, .8f, 0, 10, 4, false); Achievements.Earned -= Earned; string open = string.Join(" ", Achievements.All.Where(b => !b.Got).Select(b => b.id)); Check("Ten perfect levels with 100 jumps (950 coins): ten badges, each told once", open == "cheese_collector fashion_rider" && told == 10 && Achievements.All.Length == 12, $"open: {open}, told {told}"); Check("Badges are for good", Achievements.All.Where(b => b.Got).All(b => b.Now == b.goal));
        // ---- tasks ----
        New(""); var start = new[] { "finish", "clean", "jumps", "stars", "checks" }; bool three = true, able = true, stable = true; var kinds = new HashSet<string>(); int alike = 0; string last = "";
        for (int i = 0; i < 400; i++) { now = now.AddDays(1); var t = Challenges.Today; string ids = string.Join(" ", t.Select(x => x.id)); three &= t.Count == 3 && t.Select(x => x.id).Distinct().Count() == 3; able &= t.All(x => start.Contains(x.id)); foreach (var x in t) kinds.Add(x.id); if (ids == last) alike++; last = ids; }
        Check("400 days, new player: three different ones every day, all possible with level 1", three && able && kinds.Count == 5, $"{string.Join(" ", kinds)}; same as the day before on {alike} days"); for (int i = 0; i < 10; i++) Ride(i, .95f, 0); kinds.Clear(); for (int i = 0; i < 400; i++) { now = now.AddDays(1); foreach (var x in Challenges.Today) kinds.Add(x.id); } Check("400 days, everything open: all eight kinds turn up", kinds.Count == 8, string.Join(" ", kinds));
        New(dir); for (int i = 0; i < 30; i++) { now = now.AddDays(1); string a = string.Join(" ", Challenges.Today.Select(x => x.id)); Start(); stable &= a == string.Join(" ", Challenges.Today.Select(x => x.id)); } Check("A restart does not change today's tasks", stable); Check("Time left today", Math.Abs(Challenges.Left.TotalHours - 12) < .01, $"{Challenges.Left}");
        bool every = true; foreach (string id in start.Concat(new[] { "best", "quick", "steady" })) { New(""); if (!start.Contains(id)) Ride(0, id == "best" ? 1.4f : .95f, 0); var t = Until(id); for (int i = 0; i < 6 && !t.Done; i++) Ride(0, id == "best" ? 1.2f : .95f, 0, 1, 1, false); every &= t.Done && Challenges.Claim(t) && t.claimed && !Challenges.Claim(t); if (!t.Done) check($"Task {id}", false, $"{t.now}/{t.goal}"); } Check("Each of the eight can be done riding level 1 only, and is paid once", every);
        New(dir); var done = Until("finish"); Ride(0); Ride(0); int before = Wallet.Coins; Check("Done but not collected", done.Done && Challenges.Waiting >= 1 && Paid("daily.") == 0); int wait = Challenges.Waiting; now = now.AddDays(1); _ = Challenges.Today; Check("It is paid when the day ends", Wallet.Coins == before + 75 * wait, $"{Wallet.Coins - before}"); before = Wallet.Coins; now = now.AddDays(9); _ = Challenges.Today; Check("Days away cost nothing, tasks not done bring nothing", Wallet.Coins == before);
        // ---- the clock ----
        New(dir); for (int i = 0; i < 5; i++) { now = now.AddDays(1); _ = Challenges.Today; } Save.D.leap = 0; int day = Save.D.day; foreach (int back in new[] { 1, 2, 3, 30, 4000 }) { now = now.AddDays(-back); _ = Challenges.Today; Check($"Clock {back} days back: no new day", Save.D.day == day); now = now.AddDays(back); }
        var right = now; now = now.AddYears(10); _ = Challenges.Today; now = now.AddDays(1); _ = Challenges.Today; Start(); now = right; _ = Challenges.Today; Check("Clock ten years ahead for two days, then right again: today counts at once", Save.D.day == day, $"{Save.D.day}"); now = right.AddDays(1); Until("finish"); Ride(0); Ride(0); Check("...and the days after pay", Challenges.Claim(Task("finish")));
        New(dir); var here = now; for (int i = 0; i < 60; i++) { now = i % 2 == 0 ? here : here.AddDays(40); foreach (var t in Challenges.Today.ToArray()) { for (int k = 0; k < 6; k++) Ride(0, .9f, 0, 2, 2, false); Challenges.Claim(t); } } int dates = Save.D.paid.Where(k => k.StartsWith("daily.")).Select(k => k.Split('.')[1]).Distinct().Count(), times = Save.D.paid.Count(k => k.StartsWith("daily.")); Check("Clock moved to and fro 60 times: two dates, three tasks and ten repeats each", dates == 2 && times == 6 && Save.D.paid.Count(k => k.StartsWith("repeat.")) == 20, $"{dates} dates, {times} tasks");
        // ---- a long time ----
        New(""); for (int i = 0; i < 730; i++) { now = now.AddDays(1); for (int k = 0; k < 11; k++) Ride(k % 10, .8f, 0, 1, 2, false); foreach (var t in Challenges.Today) Challenges.Claim(t); while (Wallet.AdsLeft > 0) Wallet.PayAd(Wallet.AdKey()); } int size = Encoding.UTF8.GetByteCount(JsonUtility.ToJson(Save.D)); Check("Two years at the limit: the file stays small", Save.D.ledger.Count <= 300 && Save.D.paid.Count <= 660 && size < 80_000, $"{size / 1024} KB, {Save.D.paid.Count} keys, {Save.D.ledger.Count} lines"); int have = Wallet.Coins; Check("A forgotten day is never paid again", !Wallet.Pay("daily.20270115.finish", 75, "daily") && !Wallet.Pay("repeat.20270301.1", 10, "repeat") && Wallet.Coins == have && Save.D.floor > 20280000, $"nothing up to {Save.D.floor}");
        // ---- switches ----
        New(dir); var on1 = Until("finish"); Ride(0); Ride(0); Challenges.Claim(on1); int was = Wallet.Coins; Config("economy_enabled=false"); h = Ride(1); Check("Coins off: nothing is paid, no tasks, no ads for coins", h.total == 0 && Wallet.Coins == was && Challenges.Today.Count == 0 && Challenges.Waiting == 0 && Wallet.AdsLeft == 0 && !Wallet.Pay("test.off", 5, "x")); now = now.AddDays(3); Start(); Config("economy_enabled=true"); Check("Coins on again: the level finished meanwhile is paid once", Paid("welcome") == 65 && Wallet.Coins == was + 65 + (Paid("daily.") - 75), $"{Wallet.Coins - was}");
        New(dir); Until("finish"); Ride(0); Ride(0); was = Wallet.Coins; wait = Challenges.Waiting; Config("daily_challenges_enabled=false"); Check("Tasks off: gone", Challenges.Today.Count == 0 && !Challenges.On && Wallet.On); now = now.AddDays(1); Config("daily_challenges_enabled=true"); _ = Challenges.Today; Check("...what was done is still paid", Wallet.Coins == was + 75 * wait, $"{Wallet.Coins - was}"); Config("rewarded_coins_enabled=false"); Check("Coins for ads off", Wallet.AdsLeft == 0); Config("rewarded_cosmetics_enabled=false"); Check("Looks for ads off", !RewardService.For(Of("scarf_sky"))); Config(""); Check("Looks for ads: only those marked", RewardService.For(Of("scarf_sky")) && !RewardService.For(rare));
        var bare = new MonetizationConfig(); var c = MonetizationConfig.Parse("ads_enabled=true;interstitial_ads_enabled=false"); Check("Settings kept by Phase 14 have no coins in them: the usual values", c.economy && c.shop && c.daily && c.coinsFirst == 50 && c.priceEpic == 800 && c.ToString() == bare.ToString()); c = MonetizationConfig.Parse("economy_enabled=yes;coin_shop_enabled=;coins_new_star=lots;price_common=0;price_rare=-5;price_epic=free;coin_ad_daily_limit=999;coins_first_completion=999999;interstitial_ads_enabled=true;interstitial_level_interval=3;interstitial_cooldown_seconds=180;interstitial_min_level=4;interstitial_max_per_session=3;interstitial_rollout_percentage=100");
        Check("Unreadable switches are off, unreadable numbers the usual, prices never 0", !c.economy && !c.shop && c.coinsStar == 15 && c.priceCommon == 150 && c.priceRare == 400 && c.priceEpic == 800 && c.adsADay == 20 && c.coinsFirst == 1000, c.problem); Check("...and do not touch the ads", c.interstitials); New(dir); Forgotten();
        void Check(string what, bool ok, string more = "") => check("Coins: " + what, ok, more);
    }
    static Cosmetics.Item Of(string id) => Cosmetics.All.First(i => i.id == id);

    // ---------- time ----------
    /// Made up, not measured. days: of ten, on which one plays; ends: share of rides that reach the finish; falls: on average in a finished ride; pace: time over star time in the first rides, better by "learns" with every ride down to "best".
    class Sort { public string name; public int days, rides, ads; public double ends, falls, pace, learns, best; }
    static readonly Sort[] Sorts =
    {
        new() { name = "casual", days = 5, rides = 4, ads = 0, ends = .6, falls = 3, pace = 1.4, learns = .003, best = 1.05 },
        new() { name = "regular", days = 9, rides = 8, ads = 1, ends = .75, falls = 1.8, pace = 1.25, learns = .003, best = .92 },
        new() { name = "eager", days = 10, rides = 20, ads = 5, ends = .85, falls = 1, pace = 1.1, learns = .002, best = .85 }
    };

    public static void Time(string folder, Action<string> line, Action<string, bool, string> check)
    {
        const int people = 10; var csv = new StringBuilder("player,day,earned,first,stars,repeat,daily,ads,spent,balance,looks,levels,stars_owned,badges\n"); var reach = new StringBuilder("player,rarity,price,day_earned_enough,day_first_bought,players_who_bought\n"); bool sound = true;
        line("A simulation with made-up players, not people. Ten of each kind, average. Everyone collects finished tasks and buys the cheapest look as soon as possible; no look is taken for an ad. Rides are 60% on the next open level, else on any open one.");
        foreach (var s in Sorts) line($"{s.name}: plays on {s.days * 10}% of days, {s.rides} rides a day, {s.ends:P0} reach the finish, {s.falls} falls each on average, time {s.pace} x star time at first and {s.best} x at best, up to {s.ads} ads for coins a day");
        foreach (var s in Sorts)
        {
            var sums = new Dictionary<int, double[]> { [1] = new double[12], [7] = new double[12], [30] = new double[12] }; var enough = new double[3]; var bought = new double[3]; var buyers = new int[3];
            for (int who = 0; who < people; who++)
            {
                New(""); var dice = new System.Random(who * 977 + s.rides); int ridden = 0; var by = new Dictionary<string, int>(); void Count(int n, string why) { if (n > 0) by[why] = by.GetValueOrDefault(why) + n; } Wallet.Changed += Count; var e = new int[3]; var b = new int[3];
                for (int day = 1; day <= 30; day++)
                {
                    if (day == 1 || dice.Next(10) < s.days)
                    {
                        for (int r = 0; r < s.rides; r++)
                        {
                            int open = Enumerable.Range(0, 10).Count(i => Progress.Open(Wallet.Levels, i)), next = Array.FindIndex(All, l => !Progress.Done(l)), i = next >= 0 && dice.NextDouble() < .6 ? next : dice.Next(open); ridden++;
                            if (dice.NextDouble() > s.ends) { Challenges.Began(); Course(dice.Next(4), 1, true); Challenges.Keep(); continue; }
                            double pace = Math.Max(s.best, s.pace - s.learns * ridden) * (.9 + dice.NextDouble() * .25); int falls = 0; while (falls < 12 && dice.NextDouble() < s.falls / (s.falls + 1)) falls++; Ride(i, (float)pace, falls, 2 + dice.Next(5), 3, dice.NextDouble() < .7);
                        }
                        foreach (var t in Challenges.Today) if (t.Done) Challenges.Claim(t); for (int a = 0; a < s.ads && Wallet.AdsLeft > 0; a++) Wallet.PayAd(Wallet.AdKey());
                        while (Cosmetics.All.Where(x => !Cosmetics.Owned(x)).OrderBy(x => x.Price).FirstOrDefault() is { } want && Wallet.Buy(want)) if (b[(int)want.rarity] == 0) b[(int)want.rarity] = day;
                    }
                    for (int k = 0; k < 3; k++) if (e[k] == 0 && Save.D.earned >= RemoteConfigService.Now.Price((Cosmetics.Rarity)k)) e[k] = day;
                    if (sums.TryGetValue(day, out var sum)) { var d = Save.D; var v = new double[] { d.earned, by.GetValueOrDefault("first"), by.GetValueOrDefault("star"), by.GetValueOrDefault("repeat"), by.GetValueOrDefault("daily"), by.GetValueOrDefault("ad"), d.spent, d.coins, d.owned.Count, All.Count(Progress.Done), Progress.Total(Wallet.Levels), d.badges.Count }; for (int k = 0; k < 12; k++) sum[k] += v[k] / people; sound &= d.earned - d.spent == d.coins && by.Values.Sum() == d.earned; }
                    now = now.AddDays(1);
                }
                Wallet.Changed -= Count; for (int k = 0; k < 3; k++) { enough[k] += e[k] == 0 ? 31 : e[k]; if (b[k] > 0) { bought[k] += b[k]; buyers[k]++; } }
            }
            foreach (var (day, v) in sums) csv.AppendLine($"{s.name},{day},{string.Join(",", v.Select(x => x.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture)))}");
            for (int k = 0; k < 3; k++) reach.AppendLine(FormattableString.Invariant($"{s.name},{(Cosmetics.Rarity)k},{RemoteConfigService.Now.Price((Cosmetics.Rarity)k)},{enough[k] / people:0.#},{(buyers[k] == 0 ? "-" : (bought[k] / buyers[k]).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture))},{buyers[k]}/{people}"));
        }
        File.WriteAllText(Path.Combine(folder, "cointime.csv"), csv.ToString()); File.WriteAllText(Path.Combine(folder, "cointime_rarity.csv"), reach.ToString()); line(csv.ToString()); line(reach.ToString());
        line($"All {Cosmetics.All.Count(x => !x.Free)} looks together cost {Cosmetics.All.Sum(x => x.Price)} coins."); check("Coin simulation: earned minus spent is the balance, and every source adds up", sound, ""); Forgotten();
    }
}
