using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// The interface. pages: a picture of every page at this window's size. ui: navigation, saving, safe areas and layout. journey: a filmed first start.
public partial class QaProbe
{
    static readonly HashSet<string> Only = new((Environment.GetEnvironmentVariable("QA_PAGES") ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries));
    static Ui U => Ui.It;
    static IEnumerator Sleep(float s) { yield return new WaitForSecondsRealtime(s); }
    IEnumerator Photo(string name) { if (Only.Count > 0 && !Only.Contains(name)) yield break; yield return new WaitForEndOfFrame(); ScreenCapture.CaptureScreenshot($"{Out}/{name}.png"); yield return null; yield return null; }
    IEnumerator Wait(Func<bool> ok, float most = 10) { for (float end = Time.realtimeSinceStartup + most; !ok() && Time.realtimeSinceStartup < end;) yield return null; }
    /// Presses a button the way a finger does: through the raycaster, at its middle. False when something else is in the way.
    static bool Tap(Component b)
    {
        var t = (RectTransform)b.transform; Vector2 p = t.TransformPoint(t.rect.center); var e = new PointerEventData(EventSystem.current) { position = p, button = PointerEventData.InputButton.Left }; var hits = new List<RaycastResult>(); EventSystem.current.RaycastAll(e, hits);
        if (hits.Count == 0) return false; var to = ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject); if (to != b.gameObject) return false;
        e.pointerCurrentRaycast = e.pointerPressRaycast = hits[0]; ExecuteEvents.Execute(to, e, ExecuteEvents.pointerDownHandler); ExecuteEvents.Execute(to, e, ExecuteEvents.pointerUpHandler); ExecuteEvents.Execute(to, e, ExecuteEvents.pointerClickHandler); return true;
    }
    IEnumerator Ready(UiScreen s) => Wait(() => s.Ready && !Curtain.Busy, 12);
    static void Unplayed() { foreach (var l in U.catalog.levels) { PlayerPrefs.DeleteKey("best." + l.id); PlayerPrefs.DeleteKey("stars." + l.id); } foreach (var k in new[] { "last", "dev.allopen", "welcomed" }.Concat(Coach.Keys).Concat(Controls.Keys).Concat(MoneyKeys)) PlayerPrefs.DeleteKey(k); Save.Forget(); Controls.Load(); }
    static void Played(int levels) { for (int i = 0; i < levels; i++) { var l = U.catalog.levels[i]; Progress.Finish(l, l.par * (i % 3 == 1 ? 1.2f : .9f), i % 4 == 2 ? 5 : 0); } Progress.Last = U.catalog.levels[Mathf.Max(0, levels - 1)].Scene; }
    IEnumerator ToMenu() { SceneManager.LoadScene("Menu"); yield return null; yield return null; yield return Ready(U.menu); }

    static Toast Good => U.GetComponentInChildren<Toast>(true);
    static bool Quiet() => !Good.canvas.enabled;
    /// How far today's challenges are, as if ridden.
    static void Far(params int[] far) => Save.Commit(() => { var t = Challenges.Today; for (int i = 0; i < far.Length; i++) t[i].now = Save.D.done[i] = Mathf.Min(far[i], t[i].goal); });

    IEnumerator Pages()
    {
        var keepScheme = Controls.scheme; Unplayed(); Controls.scheme = keepScheme; yield return ToMenu(); yield return Sleep(1); yield return Photo("menu_new");
        Tap(U.play); yield return Ready(U.welcome); yield return Sleep(.2f); yield return Photo("welcome"); Ui.Back();
        Played(5); Wallet.Settle(); yield return ToMenu(); yield return Sleep(1); yield return Photo("menu_gift"); yield return Wait(() => !Good.Showing && Quiet(), 12); yield return Photo("menu");
        Far(99, 1, 99); Ui.Show(U.tasks); yield return Ready(U.tasks); yield return Sleep(.3f); yield return Photo("tasks"); Tap(U.tasks.GetComponent<Tasks>().cards[0].collect); yield return Sleep(.5f); yield return Photo("tasks_collect"); yield return Sleep(1.5f); yield return Photo("tasks_collected"); Ui.Back(); yield return Ready(U.menu); Ui.Show(U.badges); yield return Ready(U.badges); yield return Sleep(.3f); yield return Photo("badges"); Tap(U.badges.GetComponent<Badges>().cells[^1].button); yield return Sleep(.3f); yield return Photo("badges_open"); Ui.Back(); yield return Ready(U.menu);
        Ui.Show(U.map); yield return Ready(U.map); yield return Sleep(.5f); yield return Photo("map"); Tap(U.map.GetComponent<LevelMap>().nodes[4].button); yield return Sleep(.5f); yield return Photo("map_done"); U.map.GetComponent<LevelMap>().nodes[8].button.onClick.Invoke(); yield return Sleep(1); yield return Photo("map_locked"); Ui.Back();
        yield return Ready(U.menu); Ui.Show(U.settings); yield return Ready(U.settings); yield return Photo("settings_controls"); var s = U.settings.GetComponent<SettingsScreen>(); Tap(s.tabs[1]); yield return Sleep(.2f); yield return Photo("settings_sound"); Tap(s.tabs[2]); yield return Sleep(.2f); yield return Photo("settings_display"); Ui.Back();
        yield return Ready(U.menu); Ui.Show(U.wardrobe); yield return Ready(U.wardrobe); yield return Sleep(.6f); yield return Photo("wardrobe"); Tap(U.wardrobe.GetComponent<Wardrobe>().cards[2]); yield return Sleep(.3f); yield return Photo("wardrobe_locked"); var wd = U.wardrobe.GetComponent<Wardrobe>();
        foreach (var (slot, card, name) in new[] { (Cosmetics.Slot.Cheese, "cheese_royal", "wardrobe_cheese"), (Cosmetics.Slot.Hat, "hat_crown", "wardrobe_hat"), (Cosmetics.Slot.Hat, "hat_straw", "wardrobe_straw"), (Cosmetics.Slot.Hat, "hat_party", "wardrobe_party"), (Cosmetics.Slot.Hat, "hat_pilot", "wardrobe_pilot"), (Cosmetics.Slot.Trail, "trail_petals", "wardrobe_petals"), (Cosmetics.Slot.Trail, "trail_bubbles", "wardrobe_bubbles"), (Cosmetics.Slot.Trail, "trail_stars", "wardrobe_stars"), (Cosmetics.Slot.Trail, "trail_rainbow", "wardrobe_rainbow") }) { wd.Turn(slot); yield return Sleep(.9f); Tap(wd.cards[Array.FindIndex(Cosmetics.All, x => x.id == card)]); yield return Sleep(1.3f); yield return Photo(name); }
        wd.Turn(Cosmetics.Slot.Hat); yield return Sleep(.8f); Tap(wd.cards[Array.FindIndex(Cosmetics.All, x => x.id == "hat_straw")]); yield return Sleep(.3f); Tap(wd.act); yield return Ready(U.dialog); yield return Sleep(.2f); yield return Photo("buy_ask"); Tap(U.yes); yield return Sleep(.55f); yield return Photo("buy_reveal"); yield return Sleep(1.5f); yield return Photo("buy_done"); Ui.Back(); yield return Ready(U.menu); Ui.Show(U.credits); yield return Ready(U.credits); yield return Photo("credits"); Ui.Back(); yield return Ready(U.menu); Ui.Escape(); yield return Ready(U.dialog); yield return Photo("dialog"); Ui.Back();
        LevelFlow.Play(5); yield return Sleep(.85f); yield return Photo("loading"); yield return Wait(() => LevelFlow.It && !Curtain.Busy); yield return Sleep(.75f); yield return Photo("countdown");
        yield return Wait(() => !R.hold); var r = R; var bot = r.gameObject.AddComponent<AutoPlay>(); bot.benchmark = true; yield return Sleep(1.2f); yield return Photo("tutorial"); yield return Wait(() => r.runTime > 12, 20); yield return Photo("hud");
        bot.enabled = false; r.autopilot = true; r.input = new RideInput { steer = 1 }; yield return Wait(() => r.balance.State == BalanceState.Critical, 3); yield return Sleep(.05f); yield return Photo("hud_critical"); LevelFlow.Pause(); yield return Ready(U.pause); yield return Photo("pause"); Ui.Escape(); Destroy(bot);
        yield return Wait(() => !R.hold); r.runTime = 47; r.falls = 1; var d = FindObjectsByType<Platform>().First(p => p.finish); r.input = default; Put(r, d.transform.position + Vector3.up * .55f, d.transform.eulerAngles.y); yield return Wait(() => r.finished, 4); yield return Sleep(3.4f); yield return Photo("victory"); yield return Wait(() => Good.Showing, 5); yield return Sleep(1); yield return Photo("victory_badge");
        Unplayed();
    }

    // ---------- checks. QA_PART: layout (every page at this window's size, no walk) | walk (needs the machine's saved values to itself; QA_STEP=2 is the second start) ----------
    static readonly string Part = Environment.GetEnvironmentVariable("QA_PART") ?? "layout";
    static Rect Of(RectTransform t, Vector4 more = default) { var c = new Vector3[4]; t.GetWorldCorners(c); float k = t.lossyScale.x; return Rect.MinMaxRect(c[0].x + more.x * k, c[0].y + more.y * k, c[2].x - more.z * k, c[2].y - more.w * k); }
    static bool Within(Rect a, Rect b, float slack = 1.5f) => a.xMin >= b.xMin - slack && a.yMin >= b.yMin - slack && a.xMax <= b.xMax + slack && a.yMax <= b.yMax + slack;
    static bool Seen(Component c) => c.GetComponentsInParent<CanvasGroup>().All(g => g.alpha > .05f) && c.GetComponentInParent<Canvas>().enabled;
    static bool Clipped(Component c, out RectTransform view) { var s = c.GetComponentInParent<UnityEngine.UI.ScrollRect>(); view = s ? s.viewport : null; return s; }

    /// Everything a page can get wrong at one size: something outside the safe area, a button under something else or too small for a finger, two buttons on each other, text cut off or too small.
    void Audit(string page, Component root)
    {
        float unit = U.GetComponent<Canvas>().scaleFactor; Rect safe = SafeArea.Now; var wrong = new List<string>(); float least = 999, letter = 999; string which = "", tiny = "";
        var buttons = root.GetComponentsInChildren<Selectable>().Where(b => b.isActiveAndEnabled && b.interactable && Seen(b)).ToArray(); var live = new List<(string n, Rect r)>();
        foreach (var b in buttons)
        {
            var r = Of((RectTransform)b.transform, b is UiButton { image: { } i } ? i.raycastPadding : default); if (Clipped(b, out var view) && !Within(r, Of(view))) continue; if (!b.name.StartsWith("Isle") && !Within(Of((RectTransform)b.transform), safe)) wrong.Add($"{b.name} outside the safe area");
            float h = Mathf.Min(r.width, r.height) / unit; if (b is Slider) h = r.height / unit; if (h < least) (least, which) = (h, b.name);
            if (b is UiButton) { var e = new PointerEventData(EventSystem.current) { position = r.center }; var hits = new List<RaycastResult>(); EventSystem.current.RaycastAll(e, hits); if (hits.Count == 0 || ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject) != b.gameObject) wrong.Add($"{b.name} covered by {(hits.Count > 0 ? hits[0].gameObject.name : "nothing, not hit")}"); }
            live.Add((b.name, Of((RectTransform)b.transform)));
        }
        for (int i = 0; i < live.Count; i++) for (int k = i + 1; k < live.Count; k++) { var (a, b) = (live[i].r, live[k].r); if (Mathf.Min(a.xMax, b.xMax) - Mathf.Max(a.xMin, b.xMin) > 2 * unit && Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.yMin, b.yMin) > 2 * unit && !live[i].n.StartsWith("Isle")) wrong.Add($"{live[i].n} on {live[k].n}"); }
        foreach (var t in root.GetComponentsInChildren<TMPro.TMP_Text>().Where(t => t.isActiveAndEnabled && t.text != "" && Seen(t)))
        {
            t.ForceMeshUpdate(); bool inList = Clipped(t, out var view); if (inList && !Within(Of(t.rectTransform), Of(view))) continue; float size = t.fontSize * t.rectTransform.lossyScale.x / unit; if (size < letter) (letter, tiny) = (size, t.text);
            var words = t.textBounds; var room = t.rectTransform.rect; if (words.size.x > room.width + 3 || words.size.y > room.height + 8) wrong.Add($"\"{t.text.Replace('\n', ' ')}\" needs {words.size.x:0}x{words.size.y:0}, has {room.width:0}x{room.height:0}");
            if (!inList && !Within(new Rect((Vector2)t.transform.TransformPoint(words.min), words.size * t.rectTransform.lossyScale.x), safe, 2)) wrong.Add($"\"{t.text}\" outside the safe area");
        }
        if (least < 64) wrong.Add($"{which} only {least:0} units high"); if (letter < 15.9f) wrong.Add($"\"{tiny}\" only {letter:0.0} units");
        Check($"Layout: {page}", wrong.Count == 0, $"{buttons.Length} controls, smallest {(least < 999 ? $"{least:0} ({which})" : "none")}, smallest text {(letter < 999 ? $"{letter:0.0} (\"{(tiny.Length > 20 ? tiny[..20] : tiny)}\")" : "none")}{(wrong.Count > 0 ? "; " + string.Join("; ", wrong.Distinct().Take(6)) : "")}");
    }

    void AuditHud(string page)
    {
        var h = U.hud; Audit(page, h.still); var safe = SafeArea.Now; var bowl = Of(h.bowl); var wrong = new List<string>(); if (!Within(bowl, safe)) wrong.Add("balance outside"); if (!Within(Of(h.note.GetComponent<RectTransform>()), safe)) wrong.Add("tip outside");
        var t = TouchInput.It.at; var list = new List<(string n, Vector2 c, float r)> { ("jump", t.jump, t.big) }; if (TouchInput.It.Active == Scheme.Stick) list.Add(("stick", t.stick, t.reach * 1.25f)); else { list.Add(("go", t.go, t.small)); list.Add(("brake", t.brake, t.small)); } if (TouchInput.It.Active == Scheme.Buttons) { list.Add(("left", t.steerL, t.small)); list.Add(("right", t.steerR, t.small)); }
        foreach (var (n, c, r) in list) { if (!Within(new Rect(c - Vector2.one * r, Vector2.one * r * 2), safe)) wrong.Add(n + " outside"); Vector2 near = new(Mathf.Clamp(c.x, bowl.xMin, bowl.xMax), Mathf.Clamp(c.y, bowl.yMin, bowl.yMax)); if ((near - c).magnitude < r) wrong.Add(n + " on the balance meter"); }
        var tip = Of(h.note.GetComponent<RectTransform>()); Vector2 mouse = R.cam.WorldToScreenPoint(R.transform.position + Vector3.up * .9f); if (tip.yMin < mouse.y) wrong.Add("tip on the mouse"); Check($"Layout: {page}, controls", wrong.Count == 0, wrong.Count == 0 ? $"{list.Count} touch controls, meter {bowl.width / U.GetComponent<Canvas>().scaleFactor:0} units wide" : string.Join("; ", wrong));
    }

    IEnumerator Interface() { if (Part == "walk") yield return Second ? Later() : Walk(); else yield return Layouts(); }

    IEnumerator Layouts()
    {
        Unplayed(); yield return ToMenu(); string at = $"{Screen.width}x{Screen.height}"; Line($"# {at}, {(float)Screen.width / Screen.height:F2}:1"); var s = U.settings.GetComponent<SettingsScreen>(); var insets = new (string n, Vector4 v)[] { ("no cutout", default), ("camera left", new Vector4(.055f, 0, 0, .03f)), ("camera right, corners", new Vector4(.03f, .06f, 0, .03f)), ("top bar", new Vector4(0, 0, .035f, .05f)) };
        Far(99, 1, 99); Challenges.Claim(Challenges.Today[0]);                                                // one collected, one on the way, one to collect
        foreach (var (n, v) in insets)
        {
            SafeArea.Pretend(v.x * Screen.width, v.y * Screen.width, v.z * Screen.height, v.w * Screen.height); bool all = v == default || n == "camera right, corners"; yield return Ready(U.menu); yield return Sleep(.2f); Audit($"menu, {n}", U.menu);
            foreach (var p in all ? new[] { U.map, U.wardrobe, U.tasks, U.badges, U.settings, U.credits, U.welcome } : new[] { U.map, U.wardrobe, U.tasks, U.badges, U.settings })
            {
                Ui.Show(p); yield return Ready(p); yield return Sleep(.2f); if (p != U.settings) { Audit($"{p.name.ToLower()}, {n}", p); Ui.Back(); yield return Ready(U.menu); continue; }
                foreach (var scheme in all ? new[] { Scheme.Buttons, Scheme.Stick, Scheme.Tilt } : new[] { Scheme.Tilt }) { Controls.scheme = scheme; s.tabs[0].onClick.Invoke(); yield return null; yield return null; Audit($"settings, {scheme}, {n}", p); }
                foreach (int k in new[] { 1, 2, 3 }) { s.tabs[k].onClick.Invoke(); yield return null; yield return null; Audit($"settings, {s.tabs[k].label.text.ToLower()}, {n}", p); } s.tabs[0].onClick.Invoke(); Ui.Back(); yield return Ready(U.menu);
            }
        }
        SafeArea.Pretend(0, 0, 0, 0); var cfg = RemoteConfigService.Now; bool wasOpen = Net.open; IEnumerator Menu(string n) { Ui.Show(U.badges); yield return Ready(U.badges); Ui.Back(); yield return Ready(U.menu); yield return Sleep(.3f); Audit($"menu, {n}", U.menu); }
        Net.open = true; cfg.online = cfg.rooms = cfg.quick = cfg.racing = true; yield return Menu("friends and quick match"); cfg.daily = false; yield return Menu("no challenges"); cfg.economy = false; yield return Menu("no coins"); Check("Menu without coins: no balance, no challenges, badges stay", !U.coins.plate.activeSelf && !U.daily.gameObject.activeSelf && U.medals.isActiveAndEnabled, ""); cfg.economy = cfg.daily = true; cfg.online = cfg.quick = cfg.racing = false; Net.open = false; yield return Menu("alone"); Net.open = wasOpen;
        Ui.Escape(); yield return Ready(U.dialog); Audit("question", U.dialog); Ui.Back();
        LevelFlow.Play(0); yield return Wait(() => LevelFlow.It && !Curtain.Busy); yield return Sleep(.6f); Audit("countdown", U.hud.live); yield return Wait(() => !R.hold); R.autopilot = true; R.input = new RideInput { brake = true }; yield return Wait(() => U.hud.note.alpha > .9f, 3);
        foreach (var (n, v) in insets) { SafeArea.Pretend(v.x * Screen.width, v.y * Screen.width, v.z * Screen.height, v.w * Screen.height); foreach (var scheme in new[] { Scheme.Buttons, Scheme.Stick, Scheme.Tilt }) foreach (bool left in new[] { false, true }) { Controls.scheme = scheme; Controls.left = left; yield return null; yield return null; yield return null; AuditHud($"ride, {scheme}{(left ? ", left-handed" : "")}, {n}"); } }
        Controls.left = false; Controls.scheme = Scheme.Buttons; LevelFlow.Pause(); yield return Ready(U.pause); Audit("pause", U.pause); Ui.Escape(); yield return Wait(() => !R.hold); var r = R; r.runTime = 754; r.falls = 128; var d = FindObjectsByType<Platform>().First(p => p.finish); Put(r, d.transform.position + Vector3.up * .55f, d.transform.eulerAngles.y);
        yield return Wait(() => r.finished, 4); yield return Sleep(3.2f); Audit("victory", U.victory); var card = Of((RectTransform)U.victory.GetComponent<Victory>().card.transform); float worst = 9999; for (int i = 0; i < 40; i++) { Vector2 m = r.cam.WorldToScreenPoint(r.transform.position + Vector3.up * .8f); worst = Mathf.Min(worst, card.xMin - m.x); yield return Sleep(.05f); }
        yield return Wait(() => Good.Showing, 6); yield return Sleep(.8f); Check("Toast: shown beside the victory card", Good.Showing && Within(Of(Good.plate), SafeArea.Now) && !Of(Good.plate).Overlaps(card), Good.title.text); Audit("toast on the victory card", Good);
        Check("Victory: the mouse stays beside the card", worst > .04f * Screen.height, $"{worst / Screen.height * 100:0} % of the screen's height between them"); Unplayed();
    }

    IEnumerator Go(string name, Component button, Func<bool> then, float most = 6) { yield return null; bool hit = Tap(button); float t = Time.realtimeSinceStartup; yield return Wait(then, most); bool ok = hit && then(); Check("Walk: " + name, ok, hit ? $"{Time.realtimeSinceStartup - t:F2} s" : "the button was not hit"); }

    IEnumerator Walk()
    {
        // ---- first start ----
        Keep(U.catalog.levels.SelectMany(l => new[] { "best." + l.id, "stars." + l.id }).Append("welcomed").Concat(Coach.Keys).Concat(Controls.Keys), true); Unplayed(); yield return ToMenu(); var c = U.catalog; var set = U.settings.GetComponent<SettingsScreen>(); UiRow Row(string label) => set.list.GetComponentsInChildren<UiRow>().FirstOrDefault(x => x.label.text == label) ?? throw new Exception($"no row {label}, only: " + string.Join(", ", set.list.GetComponentsInChildren<UiRow>().Select(x => x.label.text))); UiButton close = U.settings.GetComponentsInChildren<UiButton>().First(b => b.name == "Close"), shut = U.credits.GetComponentsInChildren<UiButton>().First(b => b.name == "Close"), back = U.map.GetComponentsInChildren<UiButton>().First(b => b.name == "Back");
        Check("First start: the menu says Play, level 1, no stars", U.play.label.text == "Play" && U.where.text.StartsWith("Level 1") && U.total.text == "0/30", $"{U.play.label.text}, {U.where.text}, {U.total.text}");
        yield return Go("menu to settings", U.options, () => U.settings.Ready); foreach (int i in new[] { 1, 2, 3, 0 }) yield return Go($"settings, {set.tabs[i].label.text}", set.tabs[i], () => set.tabs[i].image.sprite == set.tabOn && set.list.childCount > 1);
        yield return Go("settings to credits", set.about, () => U.credits.Ready); yield return Go("credits back to settings", shut, () => U.settings.Ready); yield return Go("settings back to menu", close, () => U.menu.Ready); yield return Go("menu to credits", U.about, () => U.credits.Ready); string cr = string.Join("\n", U.credits.GetComponentsInChildren<TMPro.TMP_Text>(true).Select(t => t.text));
        var must = new[] { "Carpe Diem", "Glitter Blast", "Umbrella Pants", "Kevin MacLeod", "incompetech.com", "creativecommons.org/licenses/by/4.0", "mario1298", "J.Zazvurek", "kyles", "Kenney", "Baloo 2", "SIL OPEN FONT LICENSE", "Unity" }; Check("Credits: every name and licence is there", must.All(cr.Contains), string.Join(", ", must.Where(m => !cr.Contains(m)))); Ui.Escape(); yield return Ready(U.menu); Check("Back key: credits to menu", Ui.Top == U.menu, "");
        yield return Go("menu to daily challenges", U.daily, () => U.tasks.Ready); var tk = U.tasks.GetComponent<Tasks>(); Check("Daily challenges: three, none finished", tk.cards.All(x => x.all.gameObject.activeSelf && x.waits.activeSelf && !x.collect.gameObject.activeSelf && x.text.text != ""), string.Join(", ", tk.cards.Select(x => $"{x.text.text} {x.count.text}"))); Ui.Escape(); yield return Ready(U.menu); Check("Back key: challenges to menu", Ui.Top == U.menu, "");
        int had = Wallet.Coins; Far(99); yield return Go("menu to challenges again", U.daily, () => U.tasks.Ready); var first = tk.cards[0].collect; first.onClick.Invoke(); first.onClick.Invoke(); yield return Sleep(2.2f); Check("Daily challenges: two quick taps on Collect pay once, and the number has arrived", Wallet.Coins == had + RemoteConfigService.Now.coinsDaily && tk.cards[0].taken.activeSelf && !first.gameObject.activeSelf && tk.coins.number.GetParsedText() == $"{Wallet.Coins}", $"{had} to {Wallet.Coins}, shown {tk.coins.number.GetParsedText()}"); Ui.Escape(); yield return Ready(U.menu);
        yield return Go("menu to achievements", U.medals, () => U.badges.Ready); var bg = U.badges.GetComponent<Badges>(); Check("Achievements: none yet", bg.total.text == "0 of 12" && bg.cells.All(x => !x.tick.activeSelf && x.picture.color != Color.white), bg.total.text); yield return Go("choose a badge", bg.cells[3].button, () => bg.title.text == Achievements.All[3].name); yield return Go("achievements back to menu", U.badges.GetComponentsInChildren<UiButton>().First(b => b.name == "Close"), () => U.menu.Ready);
        yield return Go("menu to map", U.levels, () => U.map.Ready); var map = U.map.GetComponent<LevelMap>(); Check("Map: only level 1 is open", !map.nodes[0].padlock.isActiveAndEnabled && map.nodes.Skip(1).All(n => n.padlock.isActiveAndEnabled), ""); yield return Go("map, a locked island", map.nodes[1].button, () => map.locked.activeInHierarchy && !map.play.gameObject.activeSelf); LevelFlow.Play(4); yield return Sleep(.3f); Check("A locked level cannot be started", !Curtain.Busy && Now == "Menu", Now);
        yield return Go("map back to menu", back, () => U.menu.Ready); Ui.Escape(); yield return Ready(U.dialog); yield return Go("leave the game? Stay", U.no, () => !U.dialog.Shown && Ui.Top == U.menu); yield return Ready(U.menu);
        yield return Go("first Play asks how to steer", U.play, () => U.welcome.Ready); var w = U.welcome.GetComponent<Welcome>(); yield return Go("choose Joystick", w.ways[1], () => Controls.scheme == Scheme.Stick && w.ticks[1].gameObject.activeSelf && !w.ticks[0].gameObject.activeSelf); yield return Go("left thumb", w.leftHand, () => Controls.left); yield return Go("back to Buttons", w.ways[0], () => Controls.scheme == Scheme.Buttons); yield return Go("right thumb", w.rightHand, () => !Controls.left);
        bool twice = Tap(w.go) && Tap(w.go); int loads = 0; void Loaded(Scene a, LoadSceneMode b) => loads++; SceneManager.sceneLoaded += Loaded; yield return Wait(() => Now == "Level_01" && !Curtain.Busy); yield return Sleep(.5f); Check("Two quick taps on Let's roll load level 1 once", twice && loads == 1 && Now == "Level_01", $"{loads} loads"); SceneManager.sceneLoaded -= Loaded;
        // ---- pause ----
        Check("Countdown holds the wheel", R.hold && R.runTime < .05f, ""); yield return Wait(() => !R.hold); R.autopilot = true; R.input = new RideInput { brake = true }; yield return Go("pause", U.hud.pause, () => U.pause.Ready); float clock = R.runTime; Vector3 stood = R.transform.position; yield return Sleep(.5f); Check("Pause: clock and wheel stand still", R.runTime == clock && R.transform.position == stood, $"{clock:F2} s");
        yield return Go("pause to settings", U.tune, () => U.settings.Ready); yield return Go("settings back to pause", close, () => U.pause.Ready); yield return Go("resume", U.resume, () => Ui.Top == null && !LevelFlow.Paused); bool again = R.hold; yield return Wait(() => !R.hold); Check("Resume counts down, then goes on where it was", again && R.runTime >= clock && R.runTime < clock + .3f, $"{clock:F2} to {R.runTime:F2} s");
        Ui.Escape(); yield return Ready(U.pause); Check("Back key: pauses", LevelFlow.Paused, ""); Ui.Escape(); yield return Sleep(.2f); Check("Back key: goes on", !LevelFlow.Paused && Ui.Top == null, ""); yield return Wait(() => !R.hold); LevelFlow.Pause(); yield return Ready(U.pause); var old = R; yield return Go("restart", U.restart, () => R && R != old && !Curtain.Busy); Check("Restart: no countdown, new clock", !R.hold && R.runTime < 1.5f && R.falls == 0, $"{R.runTime:F2} s");
        // ---- victory ----
        var v = U.victory.GetComponent<Victory>(); IEnumerator Win(float time, int falls) { var r = R; yield return Wait(() => !r.hold); r.autopilot = true; r.runTime = time; r.falls = falls; var d = FindObjectsByType<Platform>().First(p => p.finish); Put(r, d.transform.position + Vector3.up * .55f, d.transform.eulerAngles.y); yield return Wait(() => r.finished, 4); }
        yield return Win(c.levels[0].par + 5, 1); float t0 = Time.realtimeSinceStartup; yield return Wait(() => v.buttons.interactable && U.victory.Ready, 4); float took = Time.realtimeSinceStartup - t0; Check("Victory: buttons work within two seconds", took < 2, $"after {took:F2} s"); yield return Sleep(2.2f); Check("Victory: coins of a first finish with two stars", v.haul.activeSelf && LevelFlow.result.haul.total == RemoteConfigService.Now.coinsFirst + 2 * RemoteConfigService.Now.coinsStar && v.brought.text == $"+{LevelFlow.result.haul.total}", $"{v.brought.text}: {v.reasons.text.Replace('\n', ',')}"); Check("Victory: two stars, new best", v.stars.Count(s => s.transform.localScale.x > .9f) == 2 && v.record.activeSelf && v.falls.text == "1", $"{v.heading.text} {v.time.text}");
        old = R; yield return Go("replay", v.again, () => R && R != old && !Curtain.Busy && Now == "Level_01"); yield return Win(c.levels[0].par - 5, 0); yield return Wait(() => v.buttons.interactable && U.victory.Ready, 4); yield return Go("next level", v.next, () => Now == "Level_02" && !Curtain.Busy, 8); Check("Stars: the best ride counts", Progress.Stars(c.levels[0]) == 3, $"{Progress.Stars(c.levels[0])}");
        yield return Win(c.levels[1].par + 9, 9); yield return Wait(() => v.buttons.interactable && U.victory.Ready, 4); yield return Go("victory to map", v.map, () => Now == "Menu" && U.map.Ready, 8); yield return Sleep(.4f); Check("Map after two levels: 4 stars, level 3 open, level 4 locked", map.total.text == "4/30" && !map.nodes[2].padlock.isActiveAndEnabled && map.nodes[3].padlock.isActiveAndEnabled && map.nodes[0].best.text == LevelMap.Clock(Progress.Best(c.levels[0])), map.total.text);
        yield return Go("map, a finished island", map.nodes[1].button, () => map.title.text.StartsWith("2.") && map.play.gameObject.activeSelf); yield return Sleep(.6f); yield return Go("map, play", map.play, () => Now == "Level_02" && !Curtain.Busy, 8); yield return Wait(() => !R.hold); LevelFlow.Pause(); yield return Ready(U.pause); yield return Go("pause to map", U.leave, () => Now == "Menu" && U.map.Ready, 8); Ui.Escape(); yield return Ready(U.menu); Check("Menu now says Continue, level 3", U.play.label.text == "Continue" && U.where.text.StartsWith("Level 3"), U.where.text);
        yield return Go("Continue", U.play, () => Now == "Level_03" && !Curtain.Busy, 8);
        // ---- saves from before there were stars ----
        foreach (var l in c.levels) { PlayerPrefs.DeleteKey("stars." + l.id); PlayerPrefs.DeleteKey("best." + l.id); } for (int i = 0; i < 6; i++) PlayerPrefs.SetFloat("best." + c.levels[i].id, c.levels[i].par * (i % 2 == 0 ? .9f : 1.3f)); PlayerPrefs.DeleteKey("welcomed"); PlayerPrefs.SetString("last", "Level_06"); PlayerPrefs.Save(); yield return ToMenu();
        Check("Old save: seven levels open, times kept, stars from the times", Enumerable.Range(0, 10).All(i => Progress.Open(c, i) == i < 7) && U.total.text == "9/30" && Progress.Stars(c.levels[0]) == 2 && Progress.Stars(c.levels[1]) == 1, U.total.text); Check("Old save: no beginner's question", !Welcome.Needed(c) && U.where.text.StartsWith("Level 7"), U.where.text);
        bool better = Progress.Finish(c.levels[0], c.levels[0].par * 2, 0); Check("Old save: a slow clean ride keeps the time and the stars", !better && Mathf.Abs(Progress.Best(c.levels[0]) - c.levels[0].par * .9f) < .01f && Progress.Stars(c.levels[0]) == 2, "");
        // ---- nothing for developers ----
        yield return Go("settings again", U.options, () => U.settings.Ready); var seen = new List<string>(); foreach (var tab in set.tabs) { tab.onClick.Invoke(); yield return null; seen.AddRange(U.GetComponentsInChildren<TMPro.TMP_Text>(true).Select(x => x.text)); } var no = new[] { "preset", "balanced", "casual", "difficulty", "developer", "debug", "benchmark", "all levels", "camera" }; Check("Nothing for developers on any page", !seen.Any(x => no.Any(n => x.ToLower().Contains(n) && x.Length < 80)), string.Join(", ", seen.Where(x => x.Length < 80 && no.Any(x.ToLower().Contains)).Distinct()));
        // ---- change everything, for the second start ----
        set.tabs[0].onClick.Invoke(); yield return null; yield return Go("set Tilt", Row("Steering").choices[2], () => Controls.scheme == Scheme.Tilt); yield return null; Row("Sensitivity").slider.value = 1.3f; Row("Dead zone").slider.value = .2f; Row("Button visibility").slider.value = .8f; yield return Go("set left-handed", Row("Left-handed").flip, () => Controls.left); yield return Go("set vibration off", Row("Vibration").flip, () => !Controls.haptics);
        set.tabs[1].onClick.Invoke(); yield return null; Row("Music").slider.value = .3f; Row("Effects").slider.value = .6f; yield return Go("set sound off", Row("Sound").flip, () => Sound.Muted); set.tabs[2].onClick.Invoke(); yield return null; yield return Go("set graphics Low", Row("Graphics").choices[0], () => QualitySettings.names[QualitySettings.GetQualityLevel()] == "Low"); yield return Go("set 30 frames", Row("Frames per second").choices[0], () => Controls.fps == 30); yield return Go("set reduced motion", Row("Reduced motion").flip, () => Controls.calm); yield return Go("set reduced effects", Row("Reduced effects").flip, () => Controls.plain);
        yield return Go("reduced motion: pages still close", close, () => U.menu.Ready); Application.targetFrameRate = -1;
    }

    IEnumerator Later()
    {
        var c = U.catalog; yield return Ready(U.menu); Check("Second start: control settings kept", Mathf.Abs(Controls.sense[2] - 1.3f) < .01f && Mathf.Abs(Controls.dead - .2f) < .01f && Mathf.Abs(Controls.opacity - .8f) < .01f && Controls.left && !Controls.haptics && PlayerPrefs.GetInt("control.scheme") == 2, $"{(Scheme)PlayerPrefs.GetInt("control.scheme")}, {Controls.sense[2]:F2}, {Controls.dead:F2}, {Controls.opacity:F2}, left {Controls.left}, vibration {Controls.haptics}");
        Check("Second start: sound settings kept", Sound.Muted && Mathf.Abs(Sound.Volume("Music") - .3f) < .01f && Mathf.Abs(Sound.Volume("SFX") - .6f) < .01f && Mathf.Abs(Sound.Volume("UI") - .6f) < .01f, ""); Check("Second start: display settings kept", QualitySettings.names[QualitySettings.GetQualityLevel()] == "Low" && Controls.fps == 30 && Controls.calm && Controls.plain, QualitySettings.names[QualitySettings.GetQualityLevel()]);
        Check("Second start: progress kept", U.total.text == "9/30" && Progress.Open(c, 6) && !Progress.Open(c, 7) && U.play.label.text == "Continue" && U.where.text.StartsWith("Level 7"), $"{U.total.text}, {U.where.text}");
        Tap(U.options); yield return Ready(U.settings); var set = U.settings.GetComponent<SettingsScreen>(); yield return null; Controls.scheme = Scheme.Tilt; set.tabs[0].onClick.Invoke(); yield return null; var reset = set.list.GetComponentsInChildren<UiRow>().First(x => x.label.text.StartsWith("Back to")); reset.choices[0].onClick.Invoke(); yield return null; Check("Reset: standard settings, progress untouched", Controls.scheme == Scheme.Buttons && !Controls.left && Controls.haptics && Controls.fps == 60 && !Controls.calm && Controls.quality == "" && Progress.Open(c, 6), $"{Controls.scheme}"); Check("Test values put back", PutBack(), $"{System.IO.File.ReadAllLines(Kept).Length} values");
    }

    // ---------- the film: a first start, level 1 ridden by a simulated player with two thumbs, the next level ----------
    static Texture2D dot; Vector2 finger; float fingerShown;
    void OnGUI() { if (fingerShown <= 0) return; if (!dot) { dot = new Texture2D(64, 64); for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++) { float d = new Vector2(x - 31.5f, y - 31.5f).magnitude; dot.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(31 - d) * (d > 26 ? .95f : .45f))); } dot.Apply(); } GUI.depth = -99; GUI.color = new Color(1, 1, 1, Mathf.Clamp01(fingerShown * 4)); float s = Screen.height * .085f; GUI.DrawTexture(new Rect(finger.x - s / 2, Screen.height - finger.y - s / 2, s, s), dot); }

    IEnumerator Journey()
    {
        System.IO.Directory.CreateDirectory(Out + "/frames"); Unplayed(); QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1; Time.captureFramerate = 60; yield return ToMenu(); int f = 0; bool on = true; using var tape = new Tape(); MusicAt(0);
        IEnumerator Roll() { while (on) { yield return new WaitForEndOfFrame(); tape.Frame(true); fingerShown -= 1 / 60f; var pic = ScreenCapture.CaptureScreenshotAsTexture(); System.IO.File.WriteAllBytes($"{Out}/frames/{f++:00000}.jpg", pic.EncodeToJPG(93)); Destroy(pic); } }
        IEnumerator For(float s) { yield return new WaitForSeconds(s); } IEnumerator Press(Component b, float then) { var t = (RectTransform)b.transform; finger = t.TransformPoint(t.rect.center); fingerShown = .5f; yield return For(.16f); Line($"{f / 60f:F2} {b.name}: {Tap(b)}"); yield return For(then); }
        void Ride(int seed) { var r = R; r.autopilot = true; var t = r.GetComponent<TouchInput>(); t.Fed = true; Phone(r); t.Place(); var bot = r.gameObject.AddComponent<AutoPlay>(); bot.enabled = false; bot.Setup(); var hand = new Hand(t, 5, .04f); var th = r.gameObject.AddComponent<Thumbs>(); th.player = new Player(r, bot, seed, .16f, .02f, .05f) { hand = hand }; th.rider = r; th.glass = hand.glass; }
        StartCoroutine(Roll()); yield return For(5); yield return Press(U.play, .1f); yield return Ready(U.welcome); yield return For(1.6f); var w = U.welcome.GetComponent<Welcome>(); yield return Press(w.ways[1], .9f); yield return Press(w.ways[0], .9f); yield return Press(w.go, .1f);
        yield return Wait(() => Now == "Level_01" && !Curtain.Busy, 30); yield return Wait(() => !R.hold, 30); Ride((int)Num("QA_SEED", 1)); var r1 = R; yield return Wait(() => r1.finished, 240); Line($"{f / 60f:F2} finished, clock {r1.runTime:F1}, falls {r1.falls}"); yield return For(5.2f); yield return Press(U.victory.GetComponent<Victory>().next, .1f);
        yield return Wait(() => Now == "Level_02" && !Curtain.Busy, 30); yield return Wait(() => !R.hold, 30); Ride(3); yield return For(Num("QA_TAIL", 8)); on = false; yield return null; tape.Save($"{Out}/sound.wav"); Line($"{f / 60f:F2} end"); Unplayed();
    }
}
