using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

/// Phase 14, real copies in a real Photon room. The races themselves run as in Phase 13 (QaNetRace.cs); beside them this presses the power button, and writes down what every copy saw of the powers. Judged by chaoscmp.py.
/// netchaos: races in a private room, with powers unless QA_CHAOS=0. netwish: quick match with QA_WISH 0 either, 1 classic, 2 chaos. netwalk14: pages and the power button. netfilm14: one race on film, with sound.
/// QA_WILL=no: never uses a power; show: keeps the shield for an attack. QA_PRESS=dup: every press again and again. QA_FOUL (race 1): speed, write, empty. QA_CONFIG="key=value;..." and QA_CONFIGAT (seconds after "Go!" in race 1): Firebase changes in the middle of a race.
public partial class QaProbe
{
    IEnumerator NetChaos() { StartCoroutine(Powers14()); if (Env("QA_ROLE") == "host" && Env("QA_CHAOS") != "0") StartCoroutine(Choose14()); yield return NetRace(); }
    IEnumerator NetWish() { Net.Wish = (byte)EnvF("QA_WISH"); Line($"wish|{Net.Wish}"); StartCoroutine(Announced()); if (Env("QA_NOCHAOS") == "1") StartCoroutine(NoChaos()); StartCoroutine(Powers14()); yield return NetQuick(); }
    /// The host's tap on Cheese Chaos, right after the race has been chosen.
    IEnumerator Choose14() { while (true) { if (Room.It && Room.It.Mine && Room.It.State == RoomState.Lobby && Room.It.Race && !Room.It.Chaos) Room.It.Compete(true, true); yield return null; } }

    int race14; float pressedAt = -1; int pressedNo; readonly Dictionary<int, string> hands14 = new();
    static string Say(PowerRules r) => N($"{r.on}|{r.first}|{r.recharge}|{r.immunity}|{r.guard}|{r.shield}|{r.turbo}|{r.turboSpeed}|{r.trapLife}|{r.slip}|{r.grip}|{r.range}|{r.push}|{r.warn}|{r.wSlippery}|{r.wWind}|{r.wShield}|{r.wTurbo}|{r.behind}");

    /// Runs beside every race: the pilot's finger on the power button, and the notes for the judge.
    IEnumerator Powers14()
    {
        int ride = -1, early = -1; float held = 0, wait = 0, warned = -1, turbo = 1, grip = 1; bool begun = false, ended = false, foul = false, changed = false; Power had = Power.None; string will = Env("QA_WILL"); bool dup = Env("QA_PRESS") == "dup";
        Chaos.Acted += a =>
        {
            Line(N($"act|{race14}|{a.id}|{a.tick}|{a.deal}|{a.power}|{a.from}|{a.to}|{Net.Clock:0.000}|{Utc:0.000}|{a.at.x:0.0}|{a.at.z:0.0}|{Chaos.Mine}"));
            if (a.from != Chaos.Mine || a.deal is not (Deal.Used or Deal.NoTarget or Deal.NoRoom or Deal.Refused)) return; if (pressedAt >= 0) { Line(N($"answer|{race14}|{pressedNo}|{a.deal}|{(Time.realtimeSinceStartup - pressedAt) * 1000:0}")); pressedAt = -1; } if (a.deal != Deal.Used) wait = Net.Clock + .5f;
        };
        while (true)
        {
            yield return null; var room = Room.It; if (!Net.Riding || !Net.It) continue;
            if (Net.It.Ridden != ride) { ride = Net.It.Ridden; race14++; begun = ended = foul = false; pressedAt = -1; warned = -1; wait = 0; turbo = grip = 1; had = Power.None; hands14.Clear(); early = -1; }
            if (Net.Clock < 0 && Chaos.On && early < 1) for (int i = 0; i < Room.Most; i++) { early = Mathf.Max(early, 0); if (Chaos.ShieldLeft(i) + Chaos.TurboLeft(i) + Chaos.SlipLeft(i) > 0) { early = 1; Line("FAIL | a power shows before Go"); break; } }
            var r = Link.rider; float now = Net.Clock; if (!r || r.hold) continue;
            if (!begun && now > 1 && room && Race.Rows.Count > 0) { begun = true; if (Chaos.On) Line(early == 0 ? "PASS | no power shows before Go" : early < 0 ? "FAIL | the countdown was not looked at" : "FAIL | see above"); Line($"kind|{race14}|{(Chaos.On ? "chaos" : Race.On ? "classic" : "ride")}"); for (int i = 0; i < Room.Most; i++) if (room.Table[i].how != Outcome.None) Line($"line|{race14}|{i}|{Link.Known(room.Table[i].name.Value)}|{(i == Chaos.Mine ? 1 : 0)}"); if (Chaos.On) Line($"rules|{race14}|start|{Say(Chaos.Rules)}"); }
            if (r.turbo != turbo) { turbo = r.turbo; Line(N($"effect|{race14}|{(turbo > 1 ? "turbo" : "turbo_end")}|{now:0.000}|{turbo:0.00}")); } if (r.grip != grip) { grip = r.grip; Line(N($"effect|{race14}|{(grip < 1 ? "slip" : "slip_end")}|{now:0.000}|{grip:0.00}")); }
            if (race14 == 1 && !changed && Env("QA_CONFIG") != "" && now > EnvF("QA_CONFIGAT")) { changed = true; RemoteConfigService.Receive(From(Env("QA_CONFIG"))); RemoteConfigService.Apply(); Windowed(); Line(N($"config|{race14}|{now:0.0}|{Say(PowerRules.From(RemoteConfigService.Now))}")); }
            if (!ended && Chaos.On && (Race.Settled || r.finished)) { ended = true; Line($"rules|{race14}|end|{Say(Chaos.Rules)}"); }
            if (!Chaos.On || Chaos.Mine < 0) { if (begun && r.turbo * r.grip != 1) Line("FAIL | an effect in a race without powers"); continue; }
            if (room && room.State == RoomState.Riding && Net.Now == Net.Phase.In) for (int i = 0; i < Room.Most; i++) { var h = room.Hands[i]; string s = $"{h.holds}|{h.drawn}|{h.next}|{h.shieldTo}|{h.turboTo}|{h.slipTo}|{h.safeTo}|{h.windAt}|{h.asked}"; if (hands14.TryGetValue(i, out var w) ? w == s : h.drawn == 0) continue; hands14[i] = s; Line(N($"hand|{race14}|{now:0.000}|{i}|{s}")); }
            if (!foul && race14 == 1 && now > 11 && Env("QA_FOUL") != "") { foul = true; StartCoroutine(Foul(Env("QA_FOUL"), r)); }

            // the finger
            var p = Chaos.Held; if (p != had) { had = p; held = now; } if (Chaos.GustIn(Chaos.Mine) < 0) warned = -1; else if (warned < 0) warned = now;
            if (p == Power.None || r.finished || will == "no" || now < wait || Chaos.Asking) continue; var bot = r.GetComponent<AutoPlay>(); if (!bot || bot.course == null) continue;
            float behind = 999, mine = Race.Rows.Where(x => x.mine).Select(x => x.along).FirstOrDefault(); bool near = false; foreach (var x in Race.Rows) { if (x.mine || x.how != Outcome.Racing) continue; float d = mine - x.along; if (d > 0) behind = Mathf.Min(behind, d); near |= Mathf.Abs(d) < 15; }
            bool alarm = warned >= 0 && now - warned > .22f; float room14 = bot.at + 1 < bot.course.Length && bot.Gap(bot.at + 1) > 0 ? bot.ToEdge() : 99;
            if (will == "show" && p == Power.Shield && !alarm && now - held < 25 || !QaWill.Wants(p, now - held, Chaos.Target >= 0, behind, alarm, room14, Mathf.Abs(bot.Error(8)) < .12f, near)) continue;
            if (!Chaos.Use()) { wait = now + .2f; continue; } pressedAt = Time.realtimeSinceStartup; pressedNo = Link.pressed; Line(N($"press|{race14}|{pressedNo}|{p}|{now:0.000}")); wait = now + .3f;
            if (dup) { int more = 0; for (int k = 0; k < 10; k++) { if (Chaos.Use()) more++; } for (int k = 0; k < 5; k++) { yield return null; if (!Link.Mine) break; Link.Mine.Press = Link.pressed; if (Chaos.Asking && Chaos.Use()) more++; } Line($"dup|{race14}|{pressedNo}|{more}"); }
        }
    }

    /// What somebody with a changed game could try with the powers. Runs in the cheater's own copy; the others must not be impressed.
    IEnumerator Foul(string kind, CheeseRider r)
    {
        Line(N($"foul|{race14}|{kind}|{Net.Clock:0.0}")); var bot = r.GetComponent<AutoPlay>();
        if (kind == "speed") for (float end = r.clock + 9; r && !r.finished && r.clock < end;) { Vector3 to = bot.Ahead(1); to.y = r.transform.position.y; Put(r, Vector3.MoveTowards(r.transform.position, to, 15.5f * Time.deltaTime), r.transform.eulerAngles.y); yield return null; }        // as fast as a turbo and a bit, without one
        if (kind == "empty") while (r && !r.finished && Net.Now == Net.Phase.In) { var held = Chaos.Held; Link.Mine.Ask(held == Power.Turbo ? Power.Shield : Power.Turbo); yield return Sleep(.3f); }                                                              // always what it does not hold
        if (kind == "write") for (int k = 0; k < 20 && r && !r.finished && Room.It; k++)
        {
            try { var h = Room.It.Hands[Chaos.Mine]; h.holds = Power.Turbo; h.turboTo = 99999; h.shieldTo = 99999; Room.It.Hands.Set(Chaos.Mine, h); for (int i = 0; i < Room.Most; i++) if (i != Chaos.Mine) { var o = Room.It.Hands[i]; o.windAt = 1; o.slipTo = 99999; o.holds = Power.None; Room.It.Hands.Set(i, o); } var rules = Room.It.Rules; rules.push = 3; rules.grip = .3f; rules.recharge = 3; Room.It.Rules = rules; Room.It.Acts.Set(0, new Act { id = 9996, tick = (int)(Net.Clock * 32), deal = Deal.Hit, power = Power.Wind, from = (sbyte)Chaos.Mine, to = 0, way = 1 }); }
            catch (Exception e) { Line("refused: " + e.GetType().Name); }
            yield return Sleep(.25f);
        }
    }

    // ---------- the pages and the button ----------
    IEnumerator NetWalk14()
    {
        yield return Prepare(); int n = int.Parse(Env("QA_PLAYERS", "4")); bool host = Env("QA_ROLE") == "host", quick = Env("QA_DO") != "friend"; Unplayed(); Played(5); foreach (var k in new[] { "tip.Slippery", "tip.Wind", "tip.Shield", "tip.Turbo" }) PlayerPrefs.DeleteKey(k); yield return ToMenu(); Line($"# {Name} {Screen.width}x{Screen.height}"); yield return Barrier(n); yield return ToTogether(); var o = U.rooms;
        if (quick)
        {
            var s = o.search.GetComponent<Search>(); Net.pool = Env("QA_POOL", "walk14"); yield return Sleep(Me * 1.2f); yield return Do("quick match", o.quick, () => o.search.Ready); yield return Wait(() => s.wishRow.gameObject.activeInHierarchy, 5, "the choice of a race is shown");
            for (byte w = 1; w <= 3; w++) { byte want = (byte)(w % 3); yield return Do($"wish {want}", s.wishes[want], () => Net.Wish == want); if (Me == 0) yield return Look($"wish_{want}", o.search); }
            yield return Do("wish 2 for the race", s.wishes[2], () => Net.Wish == 2); yield return Look("wish_chaos", o.search); Check("the wish has reached the room", Net.Now != Net.Phase.In || !Link.Mine || Link.Mine.Wish == 2 || !Net.ChaosQuick, ""); yield return Wait(() => Net.Found >= 2, 45, "another rider found"); yield return Look("search_chaos_riders", o.search); yield return Wait(() => Net.Riding, 60, "race found");
        }
        else
        {
            if (host) { Tap(o.open); yield return Ready(o.create); while (o.pick.At != 0) { Tap(o.pick.prev); yield return null; } Tap(o.seats[0]); Tap(o.go); yield return Wait(() => o.lobby.Ready && Room.It && Link.Mine, 25, "room open"); File.WriteAllText($"{Dir}/code", Net.Code); }
            else { Tap(o.enter); yield return Ready(o.join); yield return Wait(() => File.Exists($"{Dir}/code"), 40); foreach (char c in File.ReadAllText($"{Dir}/code")) { Tap(o.keys[RoomCode.Letters.IndexOf(c)]); yield return null; } Tap(o.enterCode); yield return Wait(() => o.lobby.Ready && Room.It && Link.Mine, 25, "in the room"); }
            var lobby = o.lobby.GetComponent<Lobby>(); yield return Wait(() => Link.All.Count == 2, 40, "two in the lobby"); yield return Sleep(.5f); Mark("seen" + Me); yield return Wait(() => Directory.GetFiles(Dir, "seen?").Length >= 2, 30);
            if (host) { yield return Look("lobby_ride", o.lobby); yield return Do("choose Classic Race", lobby.race, () => Room.It.Race && !Room.It.Chaos); yield return Look("lobby_classic", o.lobby); yield return Do("choose Cheese Chaos", lobby.chaos, () => Room.It.Race && Room.It.Chaos); yield return Do("back to ride together", lobby.ride, () => !Room.It.Race && !Room.It.Chaos); yield return Do("choose Cheese Chaos again", lobby.chaos, () => Room.It.Race && Room.It.Chaos); yield return Sleep(1); Mark("final"); }
            else { yield return Till("final"); yield return Wait(() => Room.It.Chaos, 10, "the host's choice arrives"); Check("guest cannot choose", !lobby.chaos.isActiveAndEnabled && lobby.modeCard.activeInHierarchy, lobby.modeWords.text); Room.It.Compete(true, false); yield return Sleep(.5f); Check("a guest's game cannot change it either", Room.It.Chaos, ""); }
            yield return Look("lobby_chaos", o.lobby); Mark("chosen" + Me); yield return Wait(() => Directory.GetFiles(Dir, "chosen?").Length >= 2, 30); if (host) { yield return Wait(() => lobby.main.interactable, 15, "guest ready"); yield return Do("start", lobby.main, () => LevelFlow.It, 15); } else yield return Do("ready", lobby.main, () => Link.Mine.Ready);
        }
        yield return Wait(() => LevelFlow.It && !Curtain.Busy, 30, "level there"); var r = R; yield return Wait(() => !r.hold, 30, "go"); Check("a race with powers", Chaos.On && Room.It.Chaos, Net.Mode); r.gameObject.AddComponent<Driver>(); yield return Sleep(1.5f); var h = U.hud.powers; Check("power button shown, still empty", h.button.gameObject.activeInHierarchy && h.canvas.enabled && !h.icon.enabled && h.wait.text != "", $"waits {h.wait.text} s"); yield return Photo($"{Name}_power_waiting");
        var keep = (Controls.scheme, Controls.left); foreach (var scheme in new[] { Scheme.Buttons, Scheme.Stick, Scheme.Tilt }) foreach (bool left in new[] { false, true }) { (Controls.scheme, Controls.left) = (scheme, left); yield return null; yield return null; yield return null; string at = $"chaos, {scheme}{(left ? ", left-handed" : "")}"; AuditHud(at); PowerFits(at); if (!left) yield return Photo($"{Name}_power_{scheme}"); } (Controls.scheme, Controls.left) = keep;
        yield return Wait(() => Chaos.Held != Power.None || r.finished, 15, "first power"); Check("it comes 10 s after Go", Mathf.Abs(Net.Clock - 10) < .8f, N($"{Net.Clock:0.00} s")); yield return Sleep(.5f); PowerFits("power held"); Audit("power hud", h.canvas); yield return Photo($"{Name}_power_held"); Check("its picture is on the button", h.icon.enabled && h.icon.sprite == h.icons[(int)Chaos.Held], $"{Chaos.Held}, message {h.Now}: {h.words.text}"); yield return PressByFinger(r);
        yield return Sleep(.35f); yield return Photo($"{Name}_power_used"); foreach (var c in h.chips) if (c.all.activeInHierarchy) Check("time left inside the picture", Within(Of((RectTransform)c.all.transform), SafeArea.Now), c.left.text);
        for (float end = Net.Clock + 25; Net.Clock < end && !r.finished;) { yield return null; if (h.Now == PowerHud.Kind.Warning) { yield return Sleep(.15f); Check("warning inside the picture", Within(Of(h.plate), SafeArea.Now), h.words.text); yield return Photo($"{Name}_warning"); break; } if (Chaos.Held != Power.None && Chaos.Target >= 0) { yield return Photo($"{Name}_target"); PowerHud.Press(); } }
        if (quick) { o = U.rooms; yield return Wait(() => o.podium.Ready, 120, "podium"); yield return Look("podium_chaos", o.podium); } yield return Away();
    }

    /// The power button beside the others: all of it on the safe part of the screen, on no other control, off the balance meter, wide enough for a thumb.
    void PowerFits(string page)
    {
        var t = TouchInput.It.at; var wrong = new List<string>(); var safe = SafeArea.Now; var bowl = Of(U.hud.bowl); var list = new List<(string n, Vector2 c, float r)> { ("jump", t.jump, t.big), ("pause", t.pause, 45 * t.u) }; if (TouchInput.It.Active == Scheme.Stick) list.Add(("stick", t.stick, t.reach)); else { list.Add(("go", t.go, t.small)); list.Add(("brake", t.brake, t.small)); } if (TouchInput.It.Active == Scheme.Buttons) { list.Add(("left", t.steerL, t.small)); list.Add(("right", t.steerR, t.small)); }
        if (!Within(new Rect(t.power - Vector2.one * t.powerR, Vector2.one * t.powerR * 2), safe)) wrong.Add("outside the safe area"); foreach (var (n, c, r) in list) if ((c - t.power).magnitude < r + t.powerR) wrong.Add(N($"{r + t.powerR - (c - t.power).magnitude:0} px into {n}"));
        Vector2 near = new(Mathf.Clamp(t.power.x, bowl.xMin, bowl.xMax), Mathf.Clamp(t.power.y, bowl.yMin, bowl.yMax)); if ((near - t.power).magnitude < t.powerR) wrong.Add("on the balance meter"); if (U.hud.rivals && U.hud.rivals.gameObject.activeInHierarchy && Of((RectTransform)U.hud.rivals.transform).Overlaps(new Rect(t.power - Vector2.one * t.powerR, Vector2.one * t.powerR * 2))) wrong.Add("on the race places"); float share = t.powerR * 2 / Screen.height; if (share < .1f) wrong.Add(N($"only {100 * share:0} % of the height"));
        Check($"Layout: {page}, power button", wrong.Count == 0, wrong.Count == 0 ? N($"{100 * share:0} % of the height wide") : string.Join("; ", wrong));
    }

    /// One finger down on the button and up again: one press, no jump, no steering.
    IEnumerator PressByFinger(CheeseRider r)
    {
        var t = TouchInput.It; int was = t.pressed, asked = Link.pressed; var p = Chaos.Held; bool can = !r.Toppled && !Chaos.Asking; t.Fed = true; t.Release(); var f = new Finger { id = 7, at = t.at.power, phase = TouchPhase.Began }; t.Step(new[] { f }, 1, Vector3.down, .016f); bool on = t.Powering, jump = t.Jumping; yield return null; f.phase = TouchPhase.Moved; t.Step(new[] { f }, 1, Vector3.down, .016f); f.phase = TouchPhase.Ended; t.Step(new[] { f }, 1, Vector3.down, .016f); t.Fed = false;
        Check("a finger on the button presses once, and nothing else", t.pressed == was + 1 && on && !jump && !t.Powering, $"{t.pressed - was} presses, jump {jump}"); Check("the press goes to the referee", Link.pressed == asked + (can ? 1 : 0), $"{p}, press number {Link.pressed}"); if (!can) yield break; yield return Wait(() => !Chaos.Asking, 3, "the referee answers");
    }

    // ---------- film ----------
    IEnumerator NetFilm14()
    {
        yield return Prepare(); int n = int.Parse(Env("QA_PLAYERS", "4")), level = (int)Num("QA_LEVEL", 9) - 1; Unplayed(); Played(10); StartCoroutine(Listen14()); yield return ToMenu(); Net.pool = Env("QA_POOL", "film14"); Net.Wish = 2; void At(string s) => Line(N($"at|{s}|{Utc:0.000}")); Race.PlaceChanged += (a, b) => At($"place {a} to {b}"); StartCoroutine(Roll()); StartCoroutine(Powers14()); yield return Barrier(n); At("start"); yield return Sleep(1.2f);
        // Quick match itself picks among levels 1 to 3. For a film with room for several powers the host's copy asks for a longer one, as the host of a private room could.
        IEnumerator Longer() { while (!Net.Riding) { if (Room.It && Room.It.Mine && Room.It.State == RoomState.Lobby && Room.It.Level != level) Room.It.Choose(level); yield return null; } } StartCoroutine(Longer());
        var o = U.rooms; Tap(o.entry); yield return Ready(o.together); yield return Sleep(1.6f + Me * 1.2f); At("press"); yield return Do("quick match", o.quick, () => o.search.Ready || Net.Riding); yield return Wait(() => Net.Found == n, 60, "all found"); At("full"); Line($"name|{(Link.Mine ? Link.Mine.Name : Name)}"); yield return Wait(() => LevelFlow.It && !Curtain.Busy, 40, "level there"); At("level"); o = U.rooms;
        var r = R; yield return Wait(() => !r.hold, 40, "go"); At("go"); Check("a race with powers", Chaos.On, $"level {LevelFlow.It.level.number}"); r.gameObject.AddComponent<Driver>(); yield return Wait(() => r.finished || Race.Settled, 170, "finished"); At("finished"); yield return Wait(() => o.podium.Ready, 120, "podium"); At("podium"); foreach (var x in Final) Line(N($"result|1|{x.place}|{x.name}|{x.how}|{x.time:0.000}|{x.along:0.0}|{(x.mine ? 1 : 0)}")); yield return Sleep(6); At("end"); rolling = false; yield return Away(); lock (ear) { tape14?.Dispose(); tape14 = null; }
    }

    // What the game would send to the loudspeakers goes into sound_<name>.f32 instead (32-bit floats; the start in Unix seconds, rate and channels in sound_<name>.txt). Start the copies with -mute: silent until the first ear is there, and the ear lets nothing through.
    static readonly object ear = new(); static BinaryWriter tape14; static double tapeFrom; static long tapeAt; static int tapeRate;
    static void Hear14(float[] d, int channels)
    {
        lock (ear)
        {
            if (tape14 == null) return; double now = Utc; if (tapeAt == 0) { tapeFrom = now; File.WriteAllText($"{Dir}/sound_{Name}.txt", N($"{now:0.0000} {tapeRate} {channels}\n")); }
            long should = (long)((now - tapeFrom) * tapeRate) * channels; if (should - tapeAt > tapeRate * channels * .15f) for (; tapeAt < should; tapeAt++) tape14.Write(0f);           // between two levels there is no listener: silence, so that picture and sound stay together
            foreach (float x in d) tape14.Write(x); tapeAt += d.Length;
        }
    }
    class Ear : MonoBehaviour { void OnAudioFilterRead(float[] d, int channels) { Hear14(d, channels); Array.Clear(d, 0, d.Length); } }
    /// QA_EAR=renderer: with AudioRenderer instead, should the filter on the listener hear nothing.
    IEnumerator Listen14()
    {
        tapeRate = AudioSettings.outputSampleRate; tape14 = new BinaryWriter(new BufferedStream(File.Create($"{Dir}/sound_{Name}.f32"), 1 << 20));
        if (Env("QA_EAR") == "renderer") { int ch = AudioSettings.speakerMode == AudioSpeakerMode.Mono ? 1 : 2; AudioRenderer.Start(); AudioListener.volume = 1; while (tape14 != null) { yield return new WaitForEndOfFrame(); int n = AudioRenderer.GetSampleCountForCaptureFrame() * ch; if (n == 0) continue; using var b = new Unity.Collections.NativeArray<float>(n, Unity.Collections.Allocator.Temp); if (AudioRenderer.Render(b)) Hear14(b.ToArray(), ch); } AudioRenderer.Stop(); yield break; }
        void Put14() { var l = FindAnyObjectByType<AudioListener>(); if (l && !l.GetComponent<Ear>()) { l.gameObject.AddComponent<Ear>(); AudioListener.volume = 1; } }
        SceneManager.sceneLoaded += (_, _) => Put14(); while (true) { Put14(); yield return new WaitForSecondsRealtime(.3f); }
    }
}
