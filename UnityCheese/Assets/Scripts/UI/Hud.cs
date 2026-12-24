using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// Everything on the screen while riding. What stands still and what moves are on different canvases, and text is written only when it changes, so little is rebuilt per frame.
public class Hud : MonoBehaviour
{
    public Canvas still, live, thumbs;
    [Header("Top")] public TMP_Text number, time, falls; public RectTransform track, runner; public Image done, flag, goal; public UiButton pause;
    [Header("Balance")] public RectTransform bowl, arm, face; public Image mark; public Sprite calm, warn, danger; public RectTransform way; public CanvasGroup wayShown;
    [Header("Fingers")] public Pad steerL, steerR, jump, go, brake; public RectTransform ring, knob, level, bubble; public Image up, down, knobFace; public CanvasGroup stick, tilt;
    [Header("Tips")] public CanvasGroup note; public TMP_Text words; public Image sign, tick; public Sprite[] signs; public RectTransform halo;
    [Header("Countdown")] public TMP_Text count; public CanvasGroup banner; public TMP_Text title, challenge;

    [Header("Race")] public RectTransform race, closing; public TMP_Text place, closes; public RaceList rivals; public PowerHud powers;

    const float Half = 38, Radius = 200, Z1 = .42f, Z2 = .74f;                    // the same numbers as the drawing in Tools/make_ui.py
    CheeseRider rider; LevelData data; RectTransform root; CanvasGroup fingers;
    Platform[] course = System.Array.Empty<Platform>(); float[] from; float total, at, shown; readonly List<Image> flags = new();
    int tenths = -1, fell = -1; float swing, counting = 9, noted, ticked; Tip tip; bool noting; BalanceState state;

    void Awake() { root = (RectTransform)transform; fingers = thumbs.GetComponent<CanvasGroup>(); flag.gameObject.SetActive(false); Off(); pause.onClick.AddListener(LevelFlow.Pause); }
    void Off() { still.enabled = live.enabled = thumbs.enabled = false; }

    public void Bind(CheeseRider r, LevelData l)
    {
        rider = r; data = l; number.text = l.number.ToString(); title.text = l.title; challenge.text = l.challenge; at = shown = 0; tenths = fell = -1; counting = 9; noting = false; noted = ticked = 0; powers.Fresh();
        course = FindObjectsByType<Platform>().Where(p => !p.shortcut).OrderBy(p => p.index).ToArray(); from = new float[course.Length]; total = 0;
        for (int i = 0; i < course.Length; i++) { total += course[i].gap; from[i] = total; total += course[i].length; }
        foreach (var f in flags) f.gameObject.SetActive(false);
        int n = 0; for (int i = 1; i < course.Length - 1; i++) if (course[i].checkpoint)
        {
            if (n == flags.Count) flags.Add(Instantiate(flag, flag.transform.parent)); var f = flags[n++]; f.gameObject.SetActive(true); f.rectTransform.anchorMin = f.rectTransform.anchorMax = new Vector2((from[i] + 2) / total, .5f); f.rectTransform.anchoredPosition = Vector2.zero;
        }
        runner.SetAsLastSibling(); LateUpdate();
    }

    public void Count(int n) { count.text = n > 0 ? n.ToString() : "Go!"; counting = 0; }

    void LateUpdate()
    {
        bool on = rider && !LevelFlow.Paused && !rider.finished && !(Race.On && Race.Settled); if (still.enabled != on) still.enabled = live.enabled = on; bool touch = on && TouchInput.Shown && TouchInput.It && (!LevelFlow.automated || TouchInput.It.Fed); if (thumbs.enabled != touch) thumbs.enabled = touch;
        if (!on) { if (powers.canvas.enabled) powers.canvas.enabled = false; return; } float dt = Mathf.Min(Time.deltaTime, .05f), scale = root.lossyScale.x;
        int now = (int)(rider.runTime * 10); if (now != tenths) { tenths = now; time.SetText("{0}:{1:00}.{2}", now / 600, now / 10 % 60, now % 10); }
        if (rider.falls != fell) { fell = rider.falls; falls.SetText("{0}", fell); }

        var p = rider.floor; if (p && !p.shortcut && p.index < from.Length) at = (from[p.index] + Mathf.Clamp(p.transform.InverseTransformPoint(rider.transform.position).z + p.length / 2, 0, p.length)) / total;
        float was = shown; shown = Mathf.Lerp(at, shown, Mathf.Exp(-dt * 6)); if (Mathf.Abs(shown - was) > .0002f) { runner.anchorMin = runner.anchorMax = new Vector2(shown, .5f); runner.localRotation = Quaternion.Euler(0, 0, -shown * track.rect.width / 17 * Mathf.Rad2Deg); done.rectTransform.anchorMax = new Vector2(shown, 1); }

        var a = TouchInput.Shown && TouchInput.It ? TouchInput.It.at : TouchLayout.For(SafeArea.Now, 0, Scheme.Buttons, false); Put((RectTransform)pause.transform, a.pause, 72 * a.u / scale);
        Bowl(a, dt, scale, touch); if (touch) Fingers(a, scale); Note(a, dt, scale, touch); Big(dt); Contest(dt); powers.Draw(rider, on, touch, a, dt, scale);
    }

    static void Put(RectTransform t, Vector2 pixel, float size = 0) { if ((Vector2)t.position != pixel) t.position = pixel; if (size > 0 && Mathf.Abs(t.sizeDelta.x - size) > .1f) t.sizeDelta = new Vector2(size, size); }

    void Bowl(TouchLayout a, float dt, float scale, bool touch)
    {
        // between the thumbs, smaller where they leave little room
        float lo = a.area.xMin, hi = a.area.xMax, mid = a.area.center.x; if (touch) { bool stick = TouchInput.It.Active == Scheme.Stick, tilts = TouchInput.It.Active == Scheme.Tilt; float l = stick ? a.stick.x : tilts ? a.brake.x : a.steerR.x, r = stick || tilts ? a.jump.x : a.brake.x; if (Controls.left && !stick && !tilts) (l, r) = (a.brake.x, a.steerL.x); if (l > r) (l, r) = (r, l); float w = (stick ? a.reach * 1.25f : a.small) + 14 * a.u, w2 = (stick || tilts ? a.big : a.small) + 14 * a.u; if (Controls.left) (w, w2) = (w2, w); lo = l + w; hi = r - w2; }
        float size = Mathf.Clamp((hi - lo) / scale / 320, .45f, 1), half = 160 * size * scale; Put(bowl, new Vector2(Mathf.Clamp(mid, lo + half, Mathf.Max(lo + half, hi - half)), a.area.yMin + 12 * scale)); if (Mathf.Abs(bowl.localScale.x - size) > .001f) bowl.localScale = Vector3.one * size;
        var s = rider.settings; float lean = rider.balance.Lean, x = Mathf.Abs(lean), u = x < s.stableLean ? x / s.stableLean * Z1 : x < s.criticalLean ? Mathf.Lerp(Z1, Z2, Mathf.InverseLerp(s.stableLean, s.criticalLean, x)) : Mathf.Lerp(Z2, 1, Mathf.InverseLerp(s.criticalLean, s.toppleLean, x));
        swing = Mathf.Lerp(Mathf.Sign(lean) * u * Half, swing, Mathf.Exp(-dt * 30)); arm.localRotation = Quaternion.Euler(0, 0, swing); face.localRotation = Quaternion.Euler(0, 0, -swing);
        var st = rider.Toppled ? BalanceState.Critical : rider.balance.State; if (st != state) { state = st; mark.sprite = st == BalanceState.Stable ? calm : st == BalanceState.Unstable ? warn : danger; }
        bool bad = st == BalanceState.Critical && !rider.Toppled; face.localScale = Vector3.one * (bad && !Controls.calm ? 1.15f + .12f * Mathf.Sin(Time.time * 22) : st == BalanceState.Unstable ? 1.1f : 1);
        float show = Mathf.MoveTowards(wayShown.alpha, st == BalanceState.Stable || rider.Toppled ? 0 : 1, dt * 8); if (show != wayShown.alpha) wayShown.alpha = show;
        if (show > 0) { float to = -Mathf.Sign(lean); way.localScale = new Vector3(to, 1, 1); way.anchoredPosition = new Vector2(to * (Controls.calm ? 26 : 26 + 7 * Mathf.Repeat(Time.time * 3, 1)), 62); }      // the way back
    }

    void Fingers(TouchLayout a, float scale)
    {
        var t = TouchInput.It; if (fingers.alpha != 1) fingers.alpha = 1; bool buttons = t.Active == Scheme.Buttons, sticks = t.Active == Scheme.Stick, tilts = t.Active == Scheme.Tilt; float k = 2 / scale, o = Mathf.Lerp(.4f, 1, Controls.opacity);
        steerL.Set(buttons, a.steerL, a.small * k, t.Left, o); steerR.Set(buttons, a.steerR, a.small * k, t.Right, o); jump.Set(true, a.jump, a.big * k, t.Jumping, o); go.Set(!sticks, a.go, a.small * k, t.mine.sprint, o); brake.Set(!sticks, a.brake, a.small * k, t.mine.brake, o);
        stick.alpha = sticks ? t.stickHeld ? 1 : o : 0; tilt.alpha = tilts ? o : 0;
        if (sticks) { Vector2 c = t.stickHeld ? t.ring : a.stick; Put(ring, c, a.reach * 2.5f / scale); Put(knob, t.stickHeld ? t.knob : c, 104 * a.u / scale); Tint(up, t.mine.sprint); Tint(down, t.mine.brake); }
        if (tilts) { float x = Mathf.Clamp(t.Roll / 20, -1, 1) * 80; if (Mathf.Abs(bubble.anchoredPosition.x - x) > .3f) bubble.anchoredPosition = new Vector2(x, 0); Put(level, new Vector2(bowl.position.x, a.area.yMin + 118 * scale)); }
    }
    static void Tint(Image i, bool on) { var c = on ? new Color(1, .79f, .2f) : new Color(1, .95f, .84f, .7f); if (i.color != c) i.color = c; }

    // ---------- a race ----------
    float poll, popped = 1; int placed, left = -2;
    void Contest(float dt)
    {
        bool on = Race.On && !rider.hold && counting > 3; var badge = place.transform.parent; if (race.gameObject.activeSelf != on) { race.gameObject.SetActive(on); poll = 0; placed = 0; left = -2; popped = 1; badge.localScale = Vector3.one; } if (!on) return;
        if ((poll -= dt) <= 0)
        {
            poll = .15f; rivals.Draw(); int p = Mathf.Clamp(Race.Place, 0, 4); RaceList.Show(badge.gameObject, p > 0); if (p != placed) { if (p > 0) { place.text = RaceList.Nth[p]; if (placed > 0) popped = 0; } placed = p; }
            int s = Race.Left < 0 ? -1 : Mathf.CeilToInt(Race.Left); if (s != left) { left = s; RaceList.Show(closing.gameObject, s >= 0); if (s >= 0) closes.SetText("Finish closes in {0}", s); }
        }
        if (popped < 1) { popped = Mathf.Min(1, popped + dt / .4f); badge.localScale = Vector3.one * (Controls.calm ? 1 : 1 + .4f * Mathf.Sin(popped * Mathf.PI)); }
    }

    // ---------- tips ----------
    public void Tip(Tip t, string text)
    {
        if (ticked > 0) return; if (noting && tip == t && words.text == text) return;
        if (!noting || tip != t) { noted = noting ? .4f : 0; Sound.Play(Cue.Open, .6f, 1.2f); } noting = true; tip = t; words.text = text; sign.sprite = signs[(int)t]; tick.enabled = false; sign.enabled = true;
    }
    public void TipOff() { if (ticked <= 0) noting = false; }
    /// Done: the sign turns into a tick for a moment.
    public void TipDone(Tip t) { if (!noting || tip != t || ticked > 0) return; ticked = .9f; tick.enabled = true; sign.enabled = false; Sound.Play(Cue.Toggle, 1, 1.3f); }

    void Note(TouchLayout a, float dt, float scale, bool touch)
    {
        if (ticked > 0 && (ticked -= dt) <= 0) noting = false;
        noted = Mathf.MoveTowards(noted, noting ? 1 : 0, dt * 5); if (note.alpha != noted) { note.alpha = noted; note.transform.localScale = Vector3.one * (Controls.calm ? 1 : .8f + .2f * Mathf.Sin(noted * Mathf.PI * .62f) / .93f); }
        bool ringed = touch && noting && ticked <= 0; if (halo.gameObject.activeSelf != ringed) halo.gameObject.SetActive(ringed); if (!ringed) return;
        bool sticks = TouchInput.It.Active == Scheme.Stick, tilts = TouchInput.It.Active == Scheme.Tilt; Vector2 at = a.jump; float r = a.big;
        if (tip is global::Tip.Steer or global::Tip.Balance or global::Tip.Narrow) { if (sticks) { at = a.stick; r = a.reach * 1.25f; } else if (tilts) { at = level.position; r = 60 * scale; } else { bool right = tip == global::Tip.Steer ? Mathf.Repeat(Time.time, 1.4f) > .7f : rider.balance.Lean < 0; at = right ? a.steerR : a.steerL; r = a.small; } }
        else if (tip is global::Tip.Sprint or global::Tip.Sails) { at = sticks ? a.stick : tip == global::Tip.Sails ? a.brake : TouchInput.It.mine.sprint ? a.jump : a.go; r = sticks ? a.reach * 1.25f : a.small; }
        Put(halo, at, r * 2 / scale * (1.22f + (Controls.calm ? 0 : .1f * Mathf.Sin(Time.time * 7))));
    }

    void Big(float dt)
    {
        if (counting > 3) { if (count.enabled) { count.enabled = false; banner.alpha = 0; } return; }
        counting += dt; bool going = count.text[0] == 'G'; if (!count.enabled) count.enabled = true; float t = counting, u = Mathf.Clamp01(t / .22f) - 1;
        count.transform.localScale = Vector3.one * (Controls.calm ? 1 : Mathf.LerpUnclamped(1.9f, 1, 1 + 2.7f * u * u * u + 1.7f * u * u)); count.alpha = Mathf.Clamp01(t * 9) * Mathf.Clamp01(((going ? .6f : .7f) - t) * 6);
        banner.alpha = going ? Mathf.Min(banner.alpha, Mathf.Clamp01((.4f - t) * 4)) : Mathf.MoveTowards(banner.alpha, rider.runTime < .1f ? 1 : 0, dt * 6); if (t > (going ? .7f : 1.2f)) counting = going ? 9 : Mathf.Min(counting, 1.2f);
    }
}

/// One round control: a picture that follows where TouchInput says the button is.
[System.Serializable]
public class Pad
{
    public CanvasGroup group; public RectTransform at; bool was;
    public void Set(bool on, Vector2 pixel, float size, bool down, float alpha)
    {
        float a = !on ? 0 : down ? 1 : alpha; if (group.alpha != a) group.alpha = a; if (!on) return;
        if ((Vector2)at.position != pixel) at.position = pixel; float k = size / 100 * (down ? .92f : 1); if (Mathf.Abs(at.localScale.x - k) > .001f) at.localScale = new Vector3(k, k, 1);
    }
}
