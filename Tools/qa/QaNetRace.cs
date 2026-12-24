using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using Unity.Profiling;
using UnityEngine;

/// Phase 13, several real copies of the game in one Photon room. QA_MODE=netrace: races in a private room. netquick: quick match. netalone: the same ride without a network, to compare the load. Started by race13.sh, judged by racecmp.py: lines with | between the values are for it.
/// QA_RACES races one after the other (rematch by vote), QA_WINDOW seconds of the finish window, QA_STUCK=10 a rider who never gets home, QA_QUIT / QA_QUITLAST (seconds after "Go!" / after the first finish), QA_CUT and QA_CUTFOR (0: for good), QA_CHEAT=<race 1>;<race 2> of early, teleport, skip, speed, double, state. QA_VOTE=no, or leave: gone right after the results.
public partial class QaProbe
{
    /// These start in the menu, not in a level.
    static bool Online => Mode is "race" or "rooms" or "party" || Mode.StartsWith("net");
    static readonly string[] Crew = { "Mia", "Leo", "Ana", "Tom" }; static int Me => Mathf.Max(0, Array.IndexOf(Crew, Name));
    static string N(FormattableString s) => FormattableString.Invariant(s);
    [DllImport("libc", EntryPoint = "clock")] static extern ulong CpuTime();                   // microseconds of processor time of this copy, all threads
    int lastRide; bool gone;

    /// Never far to the left: there the pilot leaves the bends of level 3 at a slant and misses the next deck, again and again.
    /// The test pilot, but with a pace of its own: a sprint here, a careful stretch there, never at the same time as the others. So places change.
    class Driver : MonoBehaviour
    {
        public float stuck; bool stood = true; int fell; CheeseRider r; AutoPlay bot; float turn;
        void Awake() { r = GetComponent<CheeseRider>(); bot = GetComponent<AutoPlay>(); if (!bot) bot = gameObject.AddComponent<AutoPlay>(); bot.benchmark = true; bot.enabled = false; bot.Setup(); bot.side = Env("QA_LANE") is { Length: > 0 } ? EnvF("QA_LANE") : new[] { -.5f, .5f, 0, 1.1f }[Me]; turn = Me * 3.5f; }
        void Update()
        {
            if (r.grounded != stood || r.falls != fell) { var d = bot.course[bot.at].transform; Vector3 q = d.InverseTransformPoint(transform.position); Debug.Log(N($"QA track|{r.clock:0.00}|{(r.falls != fell ? "fell" : r.grounded ? "lands" : "leaves")}|deck {bot.at}|side {q.x * d.lossyScale.x:0.00}|along {q.z * d.lossyScale.z:0.00}|high {transform.position.y - d.position.y:0.00}|speed {r.speed:0.0}|lean {r.balance.Lean:0.00}|error {bot.Error():0.00}")); stood = r.grounded; fell = r.falls; }
            if (r.finished || r.hold) return; if (r.floor) bot.at = bot.Where(r.floor); bot.Drive(); if (stuck > 0 && r.clock > stuck) { r.input = new RideInput { steer = 1 }; return; }
            bool room = bot.at + 1 >= bot.course.Length || bot.Gap(bot.at + 1) <= 0 || bot.ToEdge() > 10; if (!room || !r.grounded || r.input.brake) return; float p = Mathf.Repeat(r.clock + turn, 14);
            if (p < 3.5f && Mathf.Abs(bot.Error(8)) < .12f) r.input.sprint = true; else if (p is > 7 and < 9) r.input.brake = true;
        }
    }

    static IEnumerable<Race.Row> Final => Race.Rows.OrderBy(x => x.place).ThenBy(x => x.name, StringComparer.Ordinal);
    static string Sum() => Hash128.Compute(string.Join("\n", Final.Select(x => N($"{x.place}|{x.name}|{x.how}|{x.time:0.000}")))).ToString();
    static void Windowed() { if (EnvF("QA_WINDOW") > 0) RemoteConfigService.Now.finishWindow = (int)EnvF("QA_WINDOW"); }

    IEnumerator Prepare()
    {
        Fair(); QualitySettings.vSyncCount = 0; Application.targetFrameRate = 60; RiderName.Mine = Name; Clothes(); Progress.AllOpen = true; Net.Failed += t => { trouble = t.why; Line($"trouble|{t.why}|{t.title}"); }; Net.Said += s => Line($"said|{watch.Elapsed.TotalSeconds:0.0}|{s}"); Windowed();
        for (int i = 0; i < 40; i++) yield return null;
    }

    IEnumerator NetRace()
    {
        yield return Prepare(); int n = int.Parse(Env("QA_PLAYERS", "2")), races = Mathf.Max(1, (int)EnvF("QA_RACES")); bool host = Env("QA_ROLE") == "host"; string note = $"{Dir}/code", stars = Stars();
        if (host) { Net.Get().Create(n, int.Parse(Env("QA_LEVEL", "1")) - 1); yield return Wait(() => Net.Now == Net.Phase.In && Room.It && Link.Mine, 25, "room opened"); if (Net.Now != Net.Phase.In) yield break; File.WriteAllText(note, Net.Code); }
        else { yield return Wait(() => File.Exists(note), 45); if (!File.Exists(note)) { Check("a room to join", false, "the host never opened one"); yield break; } Net.Get().Join(File.ReadAllText(note)); yield return Wait(() => Net.Now == Net.Phase.In && Room.It && Link.Mine && Room.It.Seat(Net.It.Runner.LocalPlayer) >= 0, 25, "room joined"); if (Net.Now != Net.Phase.In) yield break; }
        yield return Wait(() => Link.All.Count == n, 40, $"{n} players in the room"); if (host) Room.It.Compete(true);
        yield return Wait(() => Room.It && Room.It.Race, 8, "the room is set to a race"); if (!Link.Mine) yield break; if (Env("QA_LOOKS") == "1") { yield return LobbyLooks(n); StartCoroutine(RaceLooks()); } if (!Link.Mine) yield break; Link.Mine.Ready = true;
        if (host) { yield return Wait(() => Room.It.CanStart, 15, "all ready"); Check("started", Room.It.Begin(), ""); }
        for (int k = 1; k <= races && !gone; k++)
        {
            yield return OneRace(k); if (gone || !Room.It || k == races && races > 1 || Env("QA_VOTE") == "leave") break;
            bool yes = Env("QA_VOTE") != "no"; yield return Wait(() => Race.VoteLeft >= 0, 12, $"race {k}: vote open"); Race.Vote(yes); yield return Sleep(1.2f); Line($"votes|{k}|{Race.Votes}|{Race.Voters}|{Race.Voted}");
            yield return Wait(() => Room.It && (Room.It.State == RoomState.Lobby || Room.It.Ride != lastRide), 45); bool again = Room.It && Room.It.Ride != lastRide; Line($"vote|{k}|{(again ? "again" : Room.It ? Room.It.State.ToString() : "no room")}"); if (races > 1) { Check("everybody said yes: another race", again, ""); if (!again) break; }
        }
        yield return Away(); Check("a race does not count for stars and best times", Stars() == stars, stars);
    }
    static string Stars() => string.Join(",", U.catalog.levels.Select(l => N($"{PlayerPrefs.GetFloat("best." + l.id):0.0}")));
    IEnumerator Away() { if (Net.Now != Net.Phase.Off) { yield return Sleep(1.5f); Net.It.Leave(); yield return Sleep(1); } Check("out of the room", Net.Now == Net.Phase.Off && Link.All.Count == 0 && !Race.On, $"{Net.Now}, {Link.All.Count} riders"); }

    IEnumerator OneRace(int k)
    {
        yield return Wait(() => LevelFlow.It && Net.Riding && Link.Mine && Net.It.Ridden != lastRide && Link.Mine.Loaded == Net.It.Ridden, 45, $"race {k}: level loaded"); if (!Net.Riding || !LevelFlow.It) { gone = true; yield break; }
        lastRide = Net.It.Ridden; var r = R; Windowed(); Check($"race {k}: this is a race", Race.On, $"level {LevelFlow.It.level.number}"); Check($"race {k}: fair ride, no help", r.fair && r.settings.name.StartsWith("Ride_Balanced"), r.settings.name);
        int changes = 0, ended = 0; void Moved(int a, int b) { changes++; Line(N($"place|{k}|{Net.Clock:0.00}|{a}|{b}")); } void End() => ended++; Race.PlaceChanged += Moved; Race.Ended += End;
        yield return Wait(() => !r || !r.hold, 45, $"race {k}: go"); if (!r) { gone = true; yield break; } Line(N($"go|{k}|{Utc - Net.Clock:0.0000}")); r.gameObject.AddComponent<Driver>().stuck = k == 1 ? EnvF("QA_STUCK") : 0;
        string cheat = Env("QA_CHEAT").Split(';').ElementAtOrDefault(k - 1) ?? ""; if (cheat != "") StartCoroutine(Cheat(cheat, r, k));
        float quit = k == 1 ? EnvF("QA_QUIT") : 0, last = k == 1 ? EnvF("QA_QUITLAST") : 0, cutAt = k == 1 ? EnvF("QA_CUT") : 0, cutFor = EnvF("QA_CUTFOR"), nextRow = 0, nextWatch = 0, home = -1, first = -1; bool cut = false, watched = false, away = false; double cutWhen = 0; var live = new StringBuilder(); var phase = Net.Now; StartLoad();
        for (float t0 = Time.realtimeSinceStartup; Time.realtimeSinceStartup - t0 < 170;)
        {
            yield return new WaitForEndOfFrame(); float now = Net.Clock; if (r && !r.finished) Load();
            if (Net.Now != phase) { phase = Net.Now; Line(N($"phase|{phase}|{now:0.0}")); } if (Net.Now == Net.Phase.Off || !Net.Riding) { away = true; break; }
            if (now >= nextRow) { nextRow = now + .2f; live.AppendLine(N($"{k};{now:0.000};{Race.Left:0.0};{(Net.Now == Net.Phase.In ? 1 : 0)};") + string.Join(";", Race.Rows.Select(x => N($"{x.name}={x.place}={x.along:0.0}={x.how}")))); }
            if (first < 0 && Race.Left >= 0) { first = now; Line(N($"window|{k}|{now:0.00}|{Race.Left:0.0}")); }
            if (r && r.finished && home < 0) { home = now; Line(N($"own|{k}|{r.runTime:0.000}|{r.falls}|{now:0.000}")); }
            if (home >= 0 && now > home + 1.5f && now > nextWatch && !Race.Settled && Race.Rows.Any(x => !x.mine && x.how == Outcome.Racing && x.link))
            {
                nextWatch = now + 3; bool on = Race.Watch(Race.Watched ? 1 : 0); yield return Sleep(1); var w = Race.Watched;
                if (w && w.shown && r) { float far = Vector3.Distance(r.cam.transform.position, w.shown.transform.position); Line(N($"watch|{k}|{w.Name}|{far:0.0}")); if (!watched) { watched = true; Check($"race {k}: watching another rider", w != Link.Mine && far < 15, N($"camera {far:0.0} m away")); } } else Line($"watch|{k}|nobody|{on}");
            }
            if (quit > 0 && now > quit || last > 0 && first >= 0 && now > first + last) { Line(N($"quit|{k}|{now:0.0}")); Net.It.Leave(); away = true; break; }
            if (cutAt > 0 && !cut && now > cutAt) { cut = true; cutWhen = Utc; Rain(0, 0, 0, true); Line(N($"cut|{k}|{now:0.0}")); } if (cut && cutFor > 0 && Utc > cutWhen + cutFor) { cut = false; cutAt = 0; Fair(); Line(N($"mended|{k}|{now:0.0}")); }
            if (Race.Settled && !cut) break;                                                    // a rider without a line may think so too early
        }
        Race.PlaceChanged -= Moved; File.AppendAllText($"{Out}/live_{Name}.csv", live.ToString()); EndLoad(k); foreach (var l in Link.All) if (l.shown) { var pu = l.shown.GetComponent<Puppet>(); Line(N($"shows|{k}|{l.Name}|{pu.Delay * 1000:0}|{100f * pu.guessed / Mathf.Max(1, pu.frames):0.0}|{pu.jumps}")); }
        if (away) { Race.Ended -= End; gone = true; Line($"away|{k}"); if (cut) Rain(0, 0, 0); yield break; }
        Check($"race {k}: results are final", Race.Settled, N($"clock {Net.Clock:0.0}")); if (!Race.Settled) { Race.Ended -= End; Line("rows " + string.Join(", ", Race.Rows.Select(x => $"{x.name} {x.how} {x.along:0}"))); gone = true; yield break; }
        Line(N($"settled|{k}|{Net.Clock:0.00}")); yield return Sleep(.5f); foreach (var x in Final) Line(N($"result|{k}|{x.place}|{x.name}|{x.how}|{x.time:0.000}|{x.along:0.0}|{(x.mine ? 1 : 0)}")); string sum = Sum(); Line($"hash|{k}|{sum}"); Line($"changes|{k}|{changes}");
        yield return Sleep(2); Check($"race {k}: final results stay as they are", Sum() == sum || Race.Rows.Count == 0, sum); Race.Ended -= End; Check($"race {k}: the end is told once", ended == 1, $"{ended} times"); Check($"race {k}: nobody is left racing", Race.Rows.All(x => x.how is not (Outcome.Racing or Outcome.None)), "");
    }

    /// What somebody with a changed game could send. The tests run this in the cheater's own copy.
    IEnumerator Cheat(string kind, CheeseRider r, int k)
    {
        yield return null; var bot = r.GetComponent<AutoPlay>(); void Tell() => Line(N($"cheat|{k}|{kind}|{Net.Clock:0.0}"));
        if (kind == "early") { yield return Wait(() => r.clock > 6, 20); Tell(); Link.Mine.Finish = 6; }
        if (kind == "teleport") { yield return Wait(() => r.clock > 8 && r.grounded, 20); Tell(); var d = bot.course[bot.course.Length * 3 / 4]; Put(r, d.transform.position + Vector3.up * .6f, d.transform.eulerAngles.y); }
        if (kind == "skip") { yield return Wait(() => r.clock > 7, 20); Tell(); var d = bot.course[^1]; Put(r, d.transform.position + Vector3.up * .6f, d.transform.eulerAngles.y); }                       // straight to the finish, past every checkpoint
        if (kind == "speed") { yield return Wait(() => r.clock > 4 && r.grounded, 20); Tell(); for (float end = r.clock + 5; r.clock < end && !r.finished;) { Vector3 to = bot.Ahead(1); to.y = r.transform.position.y; Put(r, Vector3.MoveTowards(r.transform.position, to, 20 * Time.deltaTime), r.transform.eulerAngles.y); yield return null; } }
        if (kind == "double") { yield return Wait(() => r.finished, 120); yield return Sleep(1); Tell(); Link.Mine.Finish = Mathf.Max(1, r.runTime - 10); yield return Sleep(1); Link.Mine.Finish = r.runTime - 5; }
        if (kind == "state") { yield return Wait(() => r.clock > 6, 20); Tell(); try { Room.It.State = RoomState.Results; Room.It.Closes = 1; var t = Room.It.Table[Me]; t.place = 1; t.how = Outcome.Finished; t.time = 3; Room.It.Table.Set(Me, t); } catch (Exception e) { Line("refused: " + e.GetType().Name); } }
    }

    // ---------- quick match. QA_POOL: only copies with the same word can meet. QA_DO = find | alone | cancel | friend; QA_SAME=1: everybody presses at the same moment; QA_LATE seconds later ----------
    static string Which => Net.It && Net.It.Runner && Net.It.Runner.SessionInfo.IsValid ? Hash128.Compute(Net.It.Runner.SessionInfo.Name).ToString()[..8] : "-";
    IEnumerator Barrier(int n) { Mark("up" + Me); yield return Wait(() => Directory.GetFiles(Dir, "up?").Length >= n, 60, "all copies up"); string f = $"{Dir}/start"; if (Env("QA_ROLE") == "host") { File.WriteAllText(f + "_", N($"{Utc + 2:0.000}")); File.Move(f + "_", f); } yield return Wait(() => File.Exists(f), 20); double at = double.Parse(File.ReadAllText(f), System.Globalization.CultureInfo.InvariantCulture); while (Utc < at) yield return null; }

    IEnumerator NetQuick()
    {
        yield return Prepare(); int n = int.Parse(Env("QA_PLAYERS", "2")), nobody = 0; string act = Env("QA_DO", "find"); float lonely = EnvF("QA_LONELY"); Net.pool = Env("QA_POOL", "qa"); if (lonely > 0) Net.lonelyAfter = lonely; else lonely = Net.lonelyAfter; Net.Nobody += () => { nobody++; Line(N($"nobody|{Net.Searched:0.0}")); };
        if (Env("QA_JAM") != "") { Net.hopAfter = 60; StartCoroutine(Jam(Env("QA_JAM"), n)); } yield return Barrier(n); yield return Sleep(EnvF("QA_LATE"));
        if (act == "friend")                                                                    // a room of friends is open: no stranger may land in it
        {
            Net.Get().Create(4, 0); yield return Wait(() => Net.Now == Net.Phase.In && Room.It, 25, "private room opened"); Check("a room of friends is not public", !Net.Public && Net.It.Runner.SessionInfo.IsVisible == false, ""); Line($"match|{Which}|1|private"); Mark("friend"); int most = 0; for (float t = Time.realtimeSinceStartup + 30; Time.realtimeSinceStartup < t;) { most = Mathf.Max(most, Link.All.Count); yield return null; } Check("no stranger came in", most == 1, $"{most} at most"); yield return Away(); yield break;
        }
        if (act == "seek") { yield return Wait(() => File.Exists($"{Dir}/friend"), 40, "the friends' room is open"); Net.Get().Quick(); int most = 0; for (float t = Time.realtimeSinceStartup + 22; Time.realtimeSinceStartup < t;) { most = Mathf.Max(most, Net.Found); yield return null; } Check("only an own room found, not the friends' one", most <= 1 && Net.Searching, $"{most} riders at most"); Line($"match|{Which}|{Net.Found}|public"); yield return Away(); yield break; }
        if (act == "alone")
        {
            float t0 = Time.realtimeSinceStartup; Net.Get().Quick(); yield return null; Check("searching at once", Net.Searching, $"{Net.Now}"); yield return Wait(() => nobody == 1, lonely + 12, "told that nobody is there"); Check("told at the right time", Mathf.Abs(Time.realtimeSinceStartup - t0 - lonely) < 3, N($"after {Time.realtimeSinceStartup - t0:0.0} s, wanted {lonely:0}")); Check("no invented riders", Net.Found <= 1 && Net.StartsIn < 0 && !Net.Riding, $"{Net.Found} found");
            Check("connection quality known", Net.Trip > 0 && Net.Quality != Net.Line.Unknown, $"{Net.Trip} ms, {Net.Quality}"); Net.It.KeepLooking(); yield return Wait(() => nobody == 2, lonely + 12, "keeps looking, told again"); Check("still searching", Net.Searching, ""); yield return Away(); Check("search is over", !Net.Searching && Net.StartsIn < 0, ""); yield break;
        }
        if (act == "cancel")                                                                    // in every phase, then for real. The other copy (find) stays and must not mind
        {
            string pool = Net.pool; Net.pool = pool + "-own"; Net.Get().Quick(); yield return null; Check("cancel 1: while connecting", Net.Now == Net.Phase.Connecting, $"{Net.Now}"); Net.It.Leave(); yield return Sleep(.5f); Check("cancel 1: over", Net.Now == Net.Phase.Off && !Net.Searching && Link.All.Count == 0, $"{Net.Now}");
            Net.It.Quick(); yield return Wait(() => Net.Now == Net.Phase.In && Net.Found == 1, 25, "cancel 2: in an own room, alone"); Net.It.Leave(); yield return Sleep(.5f); Check("cancel 2: over", Net.Now == Net.Phase.Off && !Net.Searching && Link.All.Count == 0, $"{Net.Now}");
            Net.pool = pool; Net.It.Quick(); yield return Wait(() => Net.Found == 2 && Net.StartsIn >= 0, 45, "cancel 3: another rider there, counting down"); Net.It.Leave(); Mark("left"); yield return Sleep(3); Check("cancel 3: over, no race", Net.Now == Net.Phase.Off && !Net.Riding && !LevelFlow.It && Net.StartsIn < 0, $"{Net.Now}");
        }
        float s0 = Time.realtimeSinceStartup; Net.Get().Quick(); int was = -1; bool counting = false; float met = -1;
        while (!Net.Riding && Time.realtimeSinceStartup - s0 < 140 && !jammed && (Net.Now != Net.Phase.Off || trouble == ""))
        {
            yield return null; if (Net.Found != was || Net.StartsIn >= 0 != counting) { was = Net.Found; counting = Net.StartsIn >= 0; if (was > 1 && met < 0) met = Time.realtimeSinceStartup - s0; Line(N($"found|{Time.realtimeSinceStartup - s0:0.0}|{was}|{Net.StartsIn:0.0}|{Which}")); if (was < 2 && counting) Check("no countdown without a second rider", false, ""); }
        }
        Line($"restarts|{Net.restarts}"); if (jammed) { yield return Away(); yield break; }
        Check("a race was found", Net.Riding, N($"after {Time.realtimeSinceStartup - s0:0.0} s")); if (!Net.Riding) { yield return Away(); yield break; }
        Line(N($"match|{Which}|{Net.Found}|public|{met:0.0}|{Time.realtimeSinceStartup - s0:0.0}|{Net.Trip}|{Net.Quality}")); Check("at least two riders", Net.Found >= 2, $"{Net.Found}"); yield return null; yield return null; Check("a public race", Net.Public && Room.It && Room.It.Race && !Net.Searching, $"public {Net.Public}, room {(bool)Room.It}, race {Room.It && Room.It.Race}, searching {Net.Searching}");
        var names = Link.All.Select(l => l.Name).ToArray(); Check("made-up names only", names.All(x => RiderName.Known(x) == x && x != "Rider") && !names.Any(Crew.Contains), string.Join(", ", names)); Line($"name|{Link.Mine.Name}");
        if (EnvF("QA_RACES") > 0) yield return OneRace(1); yield return Away();
    }

    // ---------- load: the seconds between "Go!" and the own finish ----------
    readonly List<double> mainMs = new(), drawMs = new(); readonly FrameTiming[] timing = new FrameTiming[1]; ulong cpu0, cpu1; float load0, load1; int loadFrames; long garbage; ProfilerRecorder gc;
    void StartLoad() { mainMs.Clear(); drawMs.Clear(); garbage = 0; loadFrames = 0; load0 = load1 = Time.realtimeSinceStartup; cpu0 = cpu1 = CpuTime(); if (!gc.Valid) gc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame"); }
    void Load() { load1 = Time.realtimeSinceStartup; cpu1 = CpuTime(); loadFrames++; garbage += gc.Valid ? gc.LastValue : 0; FrameTimingManager.CaptureFrameTimings(); if (FrameTimingManager.GetLatestTimings(1, timing) > 0) { mainMs.Add(timing[0].cpuMainThreadFrameTime); drawMs.Add(timing[0].cpuRenderThreadFrameTime); } }
    static double Pct(List<double> l, float p) { if (l.Count == 0) return 0; l.Sort(); return l[Mathf.Min(l.Count - 1, (int)(l.Count * p))]; }
    void EndLoad(int k) { float s = Mathf.Max(.1f, load1 - load0); Line(N($"load|{k}|{Mathf.Max(1, Link.All.Count)}|{s:0.0}|{(cpu1 - cpu0) / 1e4 / s:0.0}|{loadFrames / s:0.0}|{Pct(mainMs, .5f):0.00}|{Pct(mainMs, .95f):0.00}|{Pct(drawMs, .5f):0.00}|{UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() / 1048576f:0.0}|{garbage / Mathf.Max(1, loadFrames)}")); }

    IEnumerator NetAlone()
    {
        yield return Prepare(); yield return ToMenu(); LevelFlow.Play(int.Parse(Env("QA_LEVEL", "1")) - 1); yield return Wait(() => LevelFlow.It && !Curtain.Busy, 20, "level loaded"); var r = R; r.fair = true; r.settings = r.presets.FirstOrDefault(p => p.name == "Ride_Balanced") ?? r.settings; yield return Wait(() => !r.hold, 20, "go"); r.gameObject.AddComponent<Driver>(); StartLoad();
        for (float t = Time.realtimeSinceStartup; !r.finished && Time.realtimeSinceStartup - t < 100;) { yield return new WaitForEndOfFrame(); Load(); } EndLoad(1); Check("no network", !Net.It, ""); Check("finished", r.finished, N($"{r.runTime:0.0} s"));
    }
}
