using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// Runs one level from countdown to finish, saves the result and moves on. One in every level scene. What the player sees of it is in Ui.
public class LevelFlow : MonoBehaviour
{
    public LevelCatalog catalog;
    public LevelData level;
    public CheeseRider rider;

    /// How the last ride went.
    public struct Result { public LevelData level; public float time, best; public int falls, stars; public bool record, first, last; public Wallet.Haul haul; }
    public static Result result;

    public static bool automated;                    // bots and tests: no countdown, nothing saved, no pages
    public static string start = "";                 // a scene to go to at once instead of the menu: "-level 4" on the command line
    static bool counted;                             // this level has had its countdown, a restart rolls at once
    public static LevelFlow It { get; private set; }
    bool panel, counting; static bool together; [NonSerialized] public bool shared;      // shared: a ride with others in a room
    /// The ride stands still.
    public static bool Paused => It && It.panel;
    int Index => Array.IndexOf(catalog.levels, level);
    bool HasNext => Index + 1 < catalog.levels.Length;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Clear()
    {
        string[] args = Environment.GetCommandLineArgs(); int at = Array.IndexOf(args, "-level"); automated = Array.IndexOf(args, "-autotest") >= 0; counted = false; result = default;
        start = at >= 0 && at + 1 < args.Length && int.TryParse(args[at + 1], out int n) && n is >= 1 and <= 10 ? $"Level_{n:00}" : automated ? "Level_01" : "";
        if (Array.IndexOf(args, "-openall") >= 0) Progress.AllOpen = true; else if (Array.IndexOf(args, "-lock") >= 0) Progress.AllOpen = false;      // for testers: undone with -lock
    }

    void Awake() => It = this;

    void Start()
    {
        rider.Happened += OnRide; if (Ui.It) { Ui.Clear(true); Ui.It.hud.Bind(rider, level); if (!together) rider.gameObject.AddComponent<Coach>(); }
        shared = together; together = false; if (shared) { rider.hold = true; if (Net.Riding) Net.It.Enter(this); return; }                               // together: Net runs the ride
        if (automated) return;
        Challenges.Began(); Save.Flush(); Cosmetics.Dress(rider); Progress.Last = level.Scene; AnalyticsService.LevelStarted(level.number); if (AdPlacementManager.It) AdPlacementManager.It.LevelStarted(level.number);
        if (!counted) StartCoroutine(Countdown());
    }

    IEnumerator Countdown()
    {
        rider.hold = counted = counting = true; var hud = Ui.It ? Ui.It.hud : null;
        for (int n = 3; n > 0; n--) { Sound.Play(Cue.Count); hud?.Count(n); for (float t = .55f; t > 0; t -= Paused ? 0 : Time.deltaTime) yield return null; }
        Sound.Play(Cue.Go); hud?.Count(0); rider.hold = counting = false;
    }

    /// Stops the ride and opens the pause page.
    public static void Pause()
    {
        if (!It || automated || It.panel || Curtain.Busy || It.rider.finished) return;
        It.panel = true; Challenges.Keep(); if (!Net.Riding) It.rider.hold = true; Sound.Play(Cue.Click); if (Ui.It) Ui.Show(Ui.It.pause);
    }

    public static void Resume()
    {
        if (!Paused || Curtain.Busy) return; It.panel = false; Ui.Clear();
        if (TouchInput.Shown && Controls.scheme == Scheme.Tilt && !Controls.calibrated) TouchInput.It.Calibrate();
        if (!It.counting && !Net.Riding) It.StartCoroutine(It.Countdown());                     // time to get the thumbs back in place
    }

    void OnApplicationPause(bool paused) { if (paused) Pause(); }
    void OnApplicationFocus(bool focus) { if (!focus && Application.isMobilePlatform) Pause(); }

    void OnRide(RideEvent what, float amount)
    {
        if (Net.Riding || shared) return;                                                       // what is ridden together does not count: no stars, no coins, no tasks
        if (!automated) Challenges.Saw(what, rider.floor); if (what != RideEvent.Finish) return;
        float was = Progress.Best(level); int had = Progress.Stars(level); bool opens = HasNext && !Progress.Open(catalog, Index + 1);
        result = new Result { level = level, time = rider.runTime, falls = rider.falls, stars = Progress.Rate(level, rider.runTime, rider.falls), first = was <= 0, last = !HasNext };
        if (automated) return;
        result.record = Progress.Finish(level, rider.runTime, rider.falls); result.best = Progress.Best(level); AnalyticsService.LevelCompleted(level.number, result.time, result.falls, result.stars); if (AdPlacementManager.It) AdPlacementManager.It.LevelFinished();
        Save.Commit(() => { result.haul = Wallet.Finished(result, had); Challenges.Finished(result, was); });      // coins, tasks and badges in one write
        if (Ui.It) { Ui.Show(Ui.It.victory); Ui.It.victory.GetComponent<Victory>().Celebrate(result, opens); }
    }

    void Update() { if (!automated && !shared && rider.finished && Input.GetKeyDown(KeyCode.N)) Next(); }

    public static void Next() { if (It && It.HasNext && !Curtain.Busy) Leave(() => Play(It.Index + 1)); }
    /// Goes to a level if it is open.
    public static bool Play(int i)
    {
        var c = It ? It.catalog : Ui.It.catalog; if (!Progress.Open(c, i)) { Sound.Play(Cue.Locked); return false; }
        if (Curtain.Busy) return false; counted = false; Load(c.levels[i].Scene, $"{i + 1}. {c.levels[i].title}"); return true;
    }

    /// The same level again, straight away.
    public static void Restart() { if (Curtain.Busy || Net.Riding || It && It.shared) return; GiveUp("restart"); Load(SceneManager.GetActiveScene().name, null); }
    public static void ToMap() { if (Curtain.Busy) return; GiveUp("map"); Leave(() => { MenuStage.toMap = true; Load("Menu", "Sky Meadows"); }); }

    /// Together with others: the host may choose a level that is still locked here.
    public static void Ride(int i) { var c = Ui.It.catalog; if (i < 0 || i >= c.levels.Length) return; together = true; Load(c.levels[i].Scene, $"{i + 1}. {c.levels[i].title}"); }
    public static void ToRoom() { MenuStage.toRoom = true; Load("Menu", Net.Searching || Net.Public ? "Looking for riders" : Net.In ? "Back to the room" : "Sky Meadows"); }

    static void GiveUp(string how) { Challenges.Keep(); if (It && !automated && !It.shared && !It.rider.finished) AnalyticsService.LevelAbandoned(It.level.number, It.rider.runTime, It.rider.falls, how); }
    /// After a finished ride there may be an ad first. After any other there never is.
    static void Leave(Action go) { if (It && !automated && !It.shared && It.rider.finished && AdPlacementManager.It) AdPlacementManager.It.Between(It.level.number, go); else go(); }

    static void Load(string scene, string name) { if (Ui.It) Ui.It.curtain.Load(scene, name); else SceneManager.LoadScene(scene); }
}
