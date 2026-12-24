using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Fusion;
using Fusion.Statistics;
using UnityEngine;

/// QA_MODE=net: one of several real copies of the game in one real Photon room. QA_ROLE host or guest, QA_DIR where the copies leave notes for one another, QA_PLAYERS, QA_LEVEL (1 to 10), QA_NAME.
/// QA_DELAY, QA_JITTER (ms), QA_LOSS (%): bad weather, see weather.c.
public partial class QaProbe
{
    static string Env(string k, string usual = "") => Environment.GetEnvironmentVariable(k) ?? usual; static float EnvF(string k) => float.TryParse(Env(k), out float v) ? v : 0;
    static readonly string Name = Env("QA_NAME", "x"), Dir = Env("QA_DIR", "."); static readonly System.Diagnostics.Stopwatch watch = System.Diagnostics.Stopwatch.StartNew();
    static double Utc => (DateTime.UtcNow - DateTime.UnixEpoch).TotalSeconds;
    /// The weather layer under this copy (weather.c) reads its file five times a second. Numbers: ms added to the round trip, jitter ms, loss % each way, cut.
    static void Rain(float delay, float jitter, float loss, bool cut = false) => File.WriteAllText($"{Dir}/weather_{Name}", FormattableString.Invariant($"{delay} {jitter} {loss} {(cut ? 1 : 0)}\n"));
    static void Fair() => Rain(EnvF("QA_DELAY"), EnvF("QA_JITTER"), EnvF("QA_LOSS"));

    IEnumerator Wait(Func<bool> ok, float seconds, string what) { float t = Time.realtimeSinceStartup + seconds; while (!ok() && Time.realtimeSinceStartup < t) yield return null; Check(what, ok(), $"{seconds - (t - Time.realtimeSinceStartup):0.00} s"); }
    static void Clothes() { foreach (var id in Name switch { "Leo" => "scarf_sky,cheese_blue,hat_straw,trail_petals", "Ana" => "scarf_meadow,cheese_wax,hat_crown,trail_none", "Tom" => "scarf_cherry,cheese_blue,hat_none,trail_stars", _ => "scarf_cherry,cheese_golden,hat_none,trail_none" } is var w ? w.Split(',') : null) { var i = Cosmetics.All.First(x => x.id == id); Cosmetics.Grant(i); Cosmetics.Wear(i); } }
    static void Bot(CheeseRider r) { var b = r.gameObject.AddComponent<AutoPlay>(); b.benchmark = true; b.side = Name switch { "Mia" => -.5f, "Leo" => .5f, "Ana" => -1.1f, "Tom" => 1.1f, _ => 0 }; }
    static string trouble = "";

    IEnumerator Together()
    {
        Fair(); QualitySettings.vSyncCount = 0; Application.targetFrameRate = 60; RiderName.Mine = Name; Clothes(); Progress.AllOpen = true; int n = int.Parse(Env("QA_PLAYERS", "2")); bool host = Env("QA_ROLE") == "host"; Net.Failed += t => { trouble = t.why; Line($"trouble {t.why}: {t.title}"); }; Net.Said += s => Line($"said {watch.Elapsed.TotalSeconds:0.0} {s}"); string note = $"{Dir}/code"; double t0 = Time.realtimeSinceStartupAsDouble;
        for (int i = 0; i < 40; i++) yield return null;
        if (Env("QA_LOOP") is { Length: > 0 } lp)                         // open and leave again and again
        {
            var secs = new List<float>(); int ok = 0, times = int.Parse(lp); long mem0 = 0; for (int k = 0; k < times; k++) { float a = Time.realtimeSinceStartup; Net.Get().Create(4, 0); while (Net.Now == Net.Phase.Connecting || Net.Now == Net.Phase.In && !(Room.It && Link.Mine)) yield return null; if (Net.Now == Net.Phase.In) { ok++; secs.Add(Time.realtimeSinceStartup - a); } Net.It.Leave(); yield return new WaitForSecondsRealtime(.3f); if (k == 1) { GC.Collect(); mem0 = UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong(); } }
            yield return new WaitForSecondsRealtime(1); GC.Collect(); Check($"{times} rooms opened and left", ok == times && Link.All.Count == 0 && !Room.It && FindObjectsByType<NetworkRunner>().Length == 0, $"{ok} ok, median {secs.OrderBy(x => x).ElementAt(secs.Count / 2):0.00} s, slowest {secs.Max():0.00} s, memory {(UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() - mem0) / 1048576f:+0.0;-0.0} MB, {FindObjectsByType<NetworkRunner>().Length} runners left"); yield break;
        }
        if (Env("QA_ROLE2") == "extra") { while (!File.Exists(note)) yield return null; while (!File.Exists($"{Dir}/full")) yield return null; Net.Get().Join(File.ReadAllText(note)); float a = Time.realtimeSinceStartup; while (trouble == "" && Net.Now != Net.Phase.In) yield return null; Check("one too many is turned away", trouble == "room_full", $"{trouble}, {Time.realtimeSinceStartup - a:0.0} s"); yield break; }
        if (Env("QA_REGION") is { Length: > 0 } rg) typeof(Net).GetField("nearest", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).SetValue(null, rg);
        if (Env("QA_REGIONS") == "1") { var all = NetworkRunner.GetAvailableRegions(); while (!all.IsCompleted) yield return null; Line("regions " + string.Join(", ", all.Result.Select(r => $"{r.RegionCode} {r.RegionPing}"))); }
        if (host) { t0 = Time.realtimeSinceStartupAsDouble; Net.Get().Create(n, int.Parse(Env("QA_LEVEL", "1")) - 1); yield return Wait(() => Net.Now == Net.Phase.In && Room.It, 25, "room opened"); Line($"create seconds {Time.realtimeSinceStartupAsDouble - t0:0.00}, region {Net.It.Runner?.SessionInfo.Region}"); if (Net.Now != Net.Phase.In) yield break; File.WriteAllText(note, Net.Code); }
        else { while (!File.Exists(note)) yield return null; yield return new WaitForSecondsRealtime(EnvF("QA_LATE")); t0 = Time.realtimeSinceStartupAsDouble; Net.Get().Join(File.ReadAllText(note)); yield return Wait(() => Net.Now == Net.Phase.In && Room.It && Room.It.Seat(Net.It.Runner.LocalPlayer) >= 0, 25, "room joined"); Line($"join seconds {Time.realtimeSinceStartupAsDouble - t0:0.00}"); if (Net.Now != Net.Phase.In) yield break; }
        yield return Wait(() => Link.All.Count == n, 40, $"{n} players in the room"); if (host) File.WriteAllText($"{Dir}/full", ""); Line("players " + string.Join(", ", Link.All.Select(l => $"{l.Name}/{Room.It.Seat(l.Object.StateAuthority)}")));
        if (Env("QA_TAMPER") == "1")                                      // one player writes into things that are not theirs, by force; the other looks whether anything arrived
        {
            var o = Link.All.First(l => l != Link.Mine); if (!host) { yield return new WaitForSecondsRealtime(1); try { Room.It.Level = 7; Room.It.Seats = 1; Room.It.State = RoomState.Riding; o.Ready = true; o.Finish = 1; o.Loaded = 9; Line("wrote by force"); } catch (Exception e) { Line("write refused: " + e.GetType().Name); } try { Net.It.Runner.Despawn(o.Object); Line("tried to remove the other"); } catch (Exception e) { Line("removal refused: " + e.GetType().Name); } File.WriteAllText($"{Dir}/tampered", ""); yield return new WaitForSecondsRealtime(4); yield break; }
            byte lv = Room.It.Level; while (!File.Exists($"{Dir}/tampered")) yield return null; yield return new WaitForSecondsRealtime(3); Check("forced writes reach nobody", Room.It.Level == lv && Room.It.Seats == n && Room.It.State == RoomState.Lobby && Link.Mine && !Link.Mine.Ready && Link.Mine.Finish == 0 && Link.Mine.Loaded == 0, $"level {Room.It.Level}, seats {Room.It.Seats}, {Room.It.State}"); yield break;
        }
        Link.Mine.Ready = true; if (host) { yield return Wait(() => Room.It.CanStart, 15, "all ready"); Check("started", Room.It.Begin(), ""); }
        yield return Wait(() => LevelFlow.It && Link.Mine && Link.Mine.Loaded > 0, 30, "level loaded"); var r = R; bool late = false;
        Bot(r); yield return Wait(() => !r.hold, 40, "go"); double goWall = Utc - Net.Clock; Line($"go {goWall:0.0000}");
        // every frame: where I am, and where I show the others
        var own = new StringBuilder(); var seen = new StringBuilder(); var ms = new List<float>(); var phase = Net.Now; float limit = EnvF("QA_SECONDS"); if (limit == 0) limit = 150; double inB = 0, outB = 0, inP = 0, outP = 0; int stats = 0; float began = Time.realtimeSinceStartup, rtt = 0; int rtts = 0; float cutAt = EnvF("QA_CUT"), cutFor = EnvF("QA_CUTFOR"); bool cut = false; long mem = 0;
        while (Time.realtimeSinceStartup - began < limit && Net.Riding && r)
        {
            yield return new WaitForEndOfFrame(); if (!r) break; float now = Time.realtimeSinceStartup - began; ms.Add(Time.unscaledDeltaTime * 1000); var p = r.transform.position;
            own.AppendLine(FormattableString.Invariant($"{Utc:0.0000},{Net.Clock:0.0000},{r.clock:0.0000},{p.x:0.000},{p.y:0.000},{p.z:0.000},{r.falls},{(r.finished ? 1 : 0)}") + (Net.It.Runner is { IsRunning: true } nr && nr.LatestServerTick > 0 ? FormattableString.Invariant($",{nr.LocalRenderTime:0.0000},{nr.RemoteRenderTime:0.0000},{nr.LatestServerTick * nr.DeltaTime:0.0000},{nr.GetPlayerRtt(nr.LocalPlayer):0.0000}") : ""));
            foreach (var l in Link.All) if (l.shown) { var q = l.shown.transform.position; var pu = l.shown.GetComponent<Puppet>(); seen.AppendLine(FormattableString.Invariant($"{Utc:0.0000},{l.Name},{Net.Clock:0.0000},{pu.Delay:0.0000},{q.x:0.000},{q.y:0.000},{q.z:0.000},{l.shown.falls}")); }
            var run = Net.It.Runner; if (run && run.IsRunning) { if (run.TryGetFusionStatistics(out var m)) { var st = m.SimulationSnapshot.Stats; inB += st.GetValueOrDefault(FusionStatType.InBandwidth, 0); outB += st.GetValueOrDefault(FusionStatType.OutBandwidth, 0); inP += st.GetValueOrDefault(FusionStatType.InPackets, 0); outP += st.GetValueOrDefault(FusionStatType.OutPackets, 0); stats++; } rtt += (float)run.GetPlayerRtt(run.LocalPlayer); rtts++; }
            if (cutAt > 0 && !cut && now > cutAt) { cut = true; Rain(0, 0, 0, true); Line($"cut at {watch.Elapsed.TotalSeconds:0.0}"); } if (cut && cutFor > 0 && now > cutAt + cutFor) { cutAt = 0; cut = false; Fair(); Line($"mended at {watch.Elapsed.TotalSeconds:0.0}"); }
            if (Net.Now != phase) { phase = Net.Now; Line($"phase {phase} at ride second {now:0.0}"); }
            if (EnvF("QA_QUIT") > 0 && now > EnvF("QA_QUIT")) { Line("left on purpose"); break; }
            if (r.finished && (late = Link.All.All(l => l.Finish > 0))) break;
            if (r.finished && (int)(now / 5) != (int)((now - Time.unscaledDeltaTime) / 5)) Line($"waiting for: {string.Join(", ", Link.All.Select(l => $"{(l ? l.Name : "gone")}{(l == Link.Mine ? " (own)" : "")} finish {l.Finish:0.0} loaded {l.Loaded}"))}; own {Net.It.Ridden}, {r.runTime:0.0} s");
        }
        float took = Time.realtimeSinceStartup - began; ms.Sort(); foreach (var l in Link.All) if (l.shown) { var pu = l.shown.GetComponent<Puppet>(); Line($"shows {l.Name}: delay {pu.Delay * 1000:0} ms, guessed {100f * pu.guessed / Mathf.Max(1, pu.frames):0.0} % of {pu.frames} frames, jumps {pu.jumps}, correcting {100f * pu.wrongs / Mathf.Max(1, pu.frames):0.00} %"); }
        Line($"rtt {1000 * rtt / Mathf.Max(1, rtts):0} ms, clock snaps {Net.snaps}, drift {Net.drift * 1000:0.0} ms, region {(Net.It.Runner ? Net.It.Runner.SessionInfo.Region : "-")}");
        Line($"traffic in {inB / took:0} out {outB / took:0} bytes/s, packets in {inP / took:0.0} out {outP / took:0.0} /s, {took:0.0} s, {stats} samples"); Line($"frames {ms.Count / took:0.0} fps, median {ms[ms.Count / 2]:0.0} p95 {ms[(int)(ms.Count * .95f)]:0.0} p99 {ms[(int)(ms.Count * .99f)]:0.0} ms; memory {UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() >> 20} MB");
        Line($"ride {(r && r.finished ? "finished" : "not finished")} {(r ? r.runTime : 0):0.0} s, falls {(r ? r.falls : -1)}, everybody {late}"); File.WriteAllText($"{Out}/own_{Name}.csv", own.ToString()); File.WriteAllText($"{Out}/seen_{Name}.csv", seen.ToString());
        yield return new WaitForSecondsRealtime(1); Net.It.Leave(); yield return new WaitForSecondsRealtime(1);
    }

    // ---------- QA_MODE=rooms: the pages, pressed like a finger would, with a real friend on the other side ----------
    void Mark(string w) => File.WriteAllText($"{Dir}/{w}", ""); IEnumerator Till(string w, float most = 60) => Wait(() => File.Exists($"{Dir}/{w}"), most);
    IEnumerator Look(string page, Component root) { yield return Sleep(.35f); Audit(page, root); yield return Photo($"{Name}_{page.Replace(' ', '_')}"); }
    IEnumerator Do(string name, Component b, Func<bool> then, float most = 6) { yield return null; bool hit = Tap(b); float t = Time.realtimeSinceStartup; yield return Wait(then, most); Check(name, hit && then(), hit ? $"{Time.realtimeSinceStartup - t:0.00} s" : "not hit"); }

    IEnumerator RoomWalk()
    {
        Fair(); Net.Failed += t => trouble = t.why; bool host = Env("QA_ROLE") == "host"; Unplayed(); Played(5); RiderName.Mine = Name; Clothes(); yield return ToMenu(); var o = U.rooms; var lobby = o.lobby.GetComponent<Lobby>(); var ask = U.question.GetComponentInParent<UiScreen>();
        Line($"# {Name} {Screen.width}x{Screen.height}"); var told = new List<string>(); AnalyticsService.Noted += told.Add; Net.open = false; yield return null; yield return null; Check("store build: hidden while the switch is off", !o.entry.gameObject.activeSelf && !RemoteConfigService.Now.online && !Net.Offered, $"multiplayer_enabled {RemoteConfigService.Now.online}"); Net.open = true; yield return null; yield return null; Check("test build: shown", o.entry.gameObject.activeSelf, "");
        yield return Look("menu", U.menu); yield return Do("menu: ride together", o.entry, () => o.together.Ready); yield return Look("together", o.together);
        o.called.text = "<b>Zoe</b>\n  the very fast one"; o.called.onEndEdit.Invoke(o.called.text); Check("name cleaned", RiderName.Mine.Length <= RiderName.Longest && !RiderName.Mine.Contains('<'), RiderName.Mine); o.called.text = Name; o.called.onEndEdit.Invoke(Name);
        if (host)
        {
            yield return Do("open a room", o.open, () => o.create.Ready); yield return Look("create", o.create); int was = o.pick.At; Tap(o.pick.prev); yield return null; Check("level arrows", o.pick.At != was && Progress.Open(U.catalog, o.pick.At), $"{was} to {o.pick.At}"); while (o.pick.At != 0) { Tap(o.pick.prev); yield return null; } Tap(o.seats[0]);
            Tap(o.go); yield return Wait(() => o.wait.Ready, 3); yield return Look("connecting", o.wait); yield return Wait(() => o.lobby.Ready, 25, "room opened, lobby shown"); yield return Wait(() => Room.It && Link.Mine && !lobby.main.interactable, 5); yield return Look("lobby alone", o.lobby);
            yield return Do("copy", lobby.copy, () => Clipboard.Text == Net.Code); Ui.Escape(); yield return Ready(ask); yield return Look("leave question", ask); Ui.Escape(); yield return Ready(o.lobby); File.WriteAllText($"{Dir}/code", Net.Code);
            yield return Till("in"); yield return Wait(() => Link.All.Count == 2, 10, "guest arrived"); yield return Sleep(.5f); Check("cannot start before everybody is ready", !lobby.main.interactable && !Room.It.Begin(), ""); yield return Look("lobby two", o.lobby); yield return Till("ready"); yield return Wait(() => lobby.main.interactable, 5, "guest ready"); yield return Look("lobby ready", o.lobby); yield return Do("start", lobby.main, () => LevelFlow.It, 15);
        }
        else
        {
            yield return Do("join a room", o.enter, () => o.join.Ready); yield return Look("join", o.join); while (!File.Exists($"{Dir}/code")) yield return null; string code = File.ReadAllText($"{Dir}/code"); UiButton Key(char c) => o.keys[RoomCode.Letters.IndexOf(c)];
            string wrong = code[..^1] + (code[^1] == 'A' ? 'B' : 'A'); foreach (char c in wrong) { Tap(Key(c)); yield return null; } yield return Look("join full", o.join); Check("typed", string.Concat(o.boxes.Select(b => b.text)) == wrong, wrong.Length + " letters"); Tap(o.enterCode); yield return Wait(() => ask.Ready, 25, "wrong code answered"); yield return Look("no such room", ask); Check("wrong code explained", trouble == "invalid_code", trouble); Ui.Escape(); yield return Ready(o.join);
            Clipboard.Text = "nothing here"; Tap(o.paste); Check("paste without a code", o.hint.text.StartsWith("There is no"), o.hint.text); Clipboard.Text = $"Ride with me in Cheese Rider! Room code: {code}"; Tap(o.paste); yield return null; Check("paste", string.Concat(o.boxes.Select(b => b.text)) == code, "code found in the message");
            Tap(o.enterCode); yield return Wait(() => o.lobby.Ready && Room.It && Link.All.Count == 2, 25, "joined, lobby shown"); Mark("in"); yield return Sleep(.5f); yield return Look("lobby guest", o.lobby);
            byte lv = Room.It.Level; Room.It.Choose(4); bool begun = Room.It.Begin(); yield return Sleep(1); var h = Link.All.First(l => l != Link.Mine); Check("guest cannot choose or start", !begun && Room.It.Level == lv && Room.It.State == RoomState.Lobby && !h.Ready, $"level {Room.It.Level}, {Room.It.State}");
            Check("guest sees no arrows", !lobby.pick.prev.gameObject.activeSelf, ""); yield return Do("ready", lobby.main, () => Link.Mine.Ready); yield return Look("lobby guest ready", o.lobby); Mark("ready"); yield return Wait(() => LevelFlow.It, 30, "taken along into the level");
        }
        yield return Wait(() => !Curtain.Busy && LevelFlow.It, 20); yield return Wait(() => Net.Clock > -1.2f, 25); yield return Photo($"{Name}_countdown"); yield return Wait(() => !R.hold, 10, "go"); var r = R; Bot(r); yield return Sleep(4); yield return Photo($"{Name}_ride"); Check("the other rider is shown", Link.All.Any(l => l.shown), ""); Check("no ads while together", AdPlacementManager.Multiplayer, "");
        float before = r.clock, best = PlayerPrefs.GetFloat("best." + U.catalog.levels[0].id); Ui.Escape(); yield return Ready(U.pause); yield return Look("ride menu", U.pause); Check("the ride goes on behind the menu", r.clock > before + .3f && !r.hold, ""); Check(host ? "host may end the ride" : "guest may not end the ride", U.restart.gameObject.activeSelf == host, ""); yield return Do("resume", U.resume, () => !LevelFlow.Paused);
        yield return Wait(() => r.finished, 90, "finished"); yield return Wait(() => o.over.Ready, 6, "finish page"); yield return Look("finish", o.over); yield return Wait(() => Link.All.All(l => l.Finish > 0) || !Net.Riding, 40); yield return Look("finish all", o.over); yield return Do("back to the room", o.over.GetComponent<RideOver>().back, () => o == null || U && U.rooms.lobby.Ready && !Curtain.Busy, 12); o = U.rooms; lobby = o.lobby.GetComponent<Lobby>(); ask = U.question.GetComponentInParent<UiScreen>(); yield return Sleep(.5f); yield return Look("lobby again", o.lobby); Check("nothing counted for the stars", PlayerPrefs.GetFloat("best." + U.catalog.levels[0].id) == best, $"{best}");
        if (host) { yield return Sleep(1); Ui.Escape(); yield return Ready(ask); yield return Do("host leaves", U.yes, () => Net.Now == Net.Phase.Off && U.menu.Ready); Check("alone again", Link.All.Count == 0 && !Room.It, $"{Link.All.Count}"); }
        else { yield return Wait(() => Link.All.Count == 1 && Room.It && Room.It.Mine, 30, "host left, guest is the host now"); yield return Look("lobby inherited", o.lobby); Rain(0, 0, 0, true); yield return Wait(() => Net.Now == Net.Phase.Back, 30, "loss noticed"); yield return Look("reconnecting", o.wait); Fair(); yield return Wait(() => Net.Now == Net.Phase.In && Room.It, 25, "found the room again"); yield return Ready(o.lobby); yield return Look("lobby back", o.lobby);
            if (Env("QA_LONG") == "1") { Rain(0, 0, 0, true); yield return Wait(() => ask.Ready && U.question.text != "Leave the room?", 60, "given up after a long search"); yield return Look("connection lost", ask); Fair(); yield return Sleep(1); yield return Do("try again", U.no, () => Net.Now == Net.Phase.In && o.lobby.Ready && Room.It || Net.Now == Net.Phase.Off && ask.Ready && U.question.text == "No such room", 25); Line($"after a long loss, alone in the room: {(Net.In ? "back in the room" : U.question.text)}"); yield return Look("after try again", Net.In ? o.lobby : ask); }
            if (Net.Now == Net.Phase.Off) yield return Do("nothing to leave", U.no, () => !ask.Shown); else { Tap(lobby.leave); yield return Ready(ask); yield return Do("leave", U.yes, () => Net.Now == Net.Phase.Off && U.menu.Ready); } }
        string all = string.Join(" | ", told); Line("statistics: " + all); var need = host ? new[] { "room_created", "multiplayer_session_started", "multiplayer_session_completed" } : new[] { "room_joined", "room_join_failed", "player_disconnected", "multiplayer_session_started", "multiplayer_session_completed" }; string theCode = File.ReadAllText($"{Dir}/code");
        Check("statistics: all noted, no code, no name", need.All(all.Contains) && !all.Contains(theCode) && !all.Contains(theCode[..^1]) && !new[] { "Mia", "Leo" }.Any(all.Contains), string.Join(",", need.Where(x => !all.Contains(x)))); Check("ads allowed again outside", !AdPlacementManager.Multiplayer, "");
    }

    // ---------- QA_MODE=party: four players through the whole evening, filmed by every copy itself. The film shows what each of them really had on the screen at that moment ----------
    IEnumerator Party()
    {
        Fair(); int n = int.Parse(Env("QA_PLAYERS", "4")), me = Array.IndexOf(new[] { "Mia", "Leo", "Ana", "Tom" }, Name); bool host = me == 0; Unplayed(); Played(10); RiderName.Mine = Name; Clothes(); QualitySettings.vSyncCount = 0; Application.targetFrameRate = 60; yield return ToMenu(); if (Env("QA_FILM") == "1") StartCoroutine(Roll());
        Mark("up" + me); yield return Wait(() => Enumerable.Range(0, n).All(i => File.Exists($"{Dir}/up{i}")), 60, "all copies up"); yield return Sleep(1); Line($"film start {Utc:0.000}"); var o = U.rooms; Tap(o.entry); yield return Sleep(1.6f);
        if (host) { Tap(o.open); yield return Sleep(1); while (o.pick.At != 4) { Tap(o.pick.prev); yield return Sleep(.25f); } Tap(o.seats[n - 2]); yield return Sleep(.8f); Tap(o.go); yield return Wait(() => o.lobby.Ready && Room.It && Link.Mine, 25, "room open"); yield return Sleep(.6f); File.WriteAllText($"{Dir}/code", Net.Code); }
        else { Tap(o.enter); while (!File.Exists($"{Dir}/code")) yield return null; yield return Sleep(.7f * me); foreach (char c in File.ReadAllText($"{Dir}/code")) { Tap(o.keys[RoomCode.Letters.IndexOf(c)]); yield return Sleep(.2f); } yield return Sleep(.3f); Tap(o.enterCode); yield return Wait(() => o.lobby.Ready && Room.It && Link.Mine, 25, "in the room"); }
        for (int ride = 0; ride < 2; ride++)
        {
            o = U.rooms; var lobby = o.lobby.GetComponent<Lobby>(); yield return Wait(() => o.lobby.Ready && Link.All.Count == n, 40, $"ride {ride + 1}: {n} in the lobby"); Line($"lobby {ride + 1} {Utc:0.000}"); yield return Sleep(2);
            if (host) { if (ride == 1) for (int i = 0; i < 3; i++) { Tap(lobby.pick.prev); yield return Sleep(.35f); } yield return Wait(() => Room.It.CanStart, 20, "all ready"); yield return Sleep(1.5f); Tap(lobby.main); } else { yield return Sleep(.6f * me); Tap(lobby.main); }
            yield return Wait(() => LevelFlow.It && !Curtain.Busy, 30, "level there"); var r = R; yield return Wait(() => !r.hold, 40, "go"); Line($"go {ride + 1} {Utc - Net.Clock:0.0000}"); yield return Sleep(.25f * me); if (r) Bot(r);
            if (ride == 1 && me == 2) { yield return Wait(() => Net.Clock > 7, 20); Line($"cut {Utc:0.000}"); Rain(0, 0, 0, true); yield return Wait(() => Net.Now == Net.Phase.Back, 30, "loss noticed"); Line($"noticed {Utc:0.000}"); yield return Sleep(3); Fair(); yield return Wait(() => Net.Now == Net.Phase.In, 30, "back in the room"); Line($"back {Utc:0.000}"); }
            if (ride == 1 && host) { yield return Wait(() => Net.Clock > 13, 20); Line($"host leaves {Utc:0.000}"); Ui.Escape(); yield return Ready(U.pause); yield return Sleep(.8f); Tap(U.leave); var ask = U.question.GetComponentInParent<UiScreen>(); yield return Ready(ask); yield return Sleep(.8f); Tap(U.yes); yield return Wait(() => Net.Now == Net.Phase.Off, 5, "host has left"); yield return Sleep(14); break; }
            yield return Wait(() => r && r.finished, 120, "finished"); Line($"finished {Utc:0.000}, {r.runTime:0.0} s, falls {r.falls}"); yield return Wait(() => o.over.Ready, 8, "finish page"); yield return Wait(() => Link.All.All(l => l.Finish > 0), 40, "all home"); yield return Sleep(3); if (Room.It) { Line("seats " + string.Join(" ", Enumerable.Range(0, Room.Most).Select(i => $"{Room.It.At(i)}/{Link.Of(Room.It.At(i))?.Name}/{Net.It.Runner.IsPlayerValid(Room.It.At(i))}")) + $" riders {Room.It.Riders}"); Check("everybody has a seat", Link.All.All(l => Room.It.Seat(l.Object.StateAuthority) >= 0), $"{Link.All.Count} here"); } Tap(o.over.GetComponent<RideOver>().back);
            yield return Wait(() => !LevelFlow.It && U && U.rooms.lobby.Ready && !Curtain.Busy, 20, "back in the lobby");
        }
        if (!host) { yield return Sleep(3); Line($"the host is now {Link.Of(Room.It.Host)?.Name}"); Net.It.Leave(); } Line($"film end {Utc:0.000}"); rolling = false; yield return Sleep(1.5f);
    }

    bool rolling = true; int writing;
    IEnumerator Roll()
    {
        Directory.CreateDirectory($"{Dir}/film_{Name}"); int w = Screen.width, h = Screen.height; double next = 0;
        while (rolling)
        {
            yield return new WaitForEndOfFrame(); double t = Utc; if (t < next || writing > 6) continue; next = Math.Max(next + 1 / 30.0, t - .01); var rt = RenderTexture.GetTemporary(w, h, 0, UnityEngine.Experimental.Rendering.GraphicsFormat.R8G8B8A8_SRGB); ScreenCapture.CaptureScreenshotIntoRenderTexture(rt); writing++; string file = $"{Dir}/film_{Name}/{(long)(t * 1000)}.jpg";
            UnityEngine.Rendering.AsyncGPUReadback.Request(rt, 0, TextureFormat.RGBA32, q => { RenderTexture.ReleaseTemporary(rt); if (q.hasError) { writing--; return; } var d = q.GetData<byte>().ToArray(); System.Threading.Tasks.Task.Run(() => { try { File.WriteAllBytes(file, ImageConversion.EncodeArrayToJPG(d, UnityEngine.Experimental.Rendering.GraphicsFormat.R8G8B8A8_SRGB, (uint)w, (uint)h, 0, 92)); } finally { System.Threading.Interlocked.Decrement(ref writing); } }); });
        }
    }
}
