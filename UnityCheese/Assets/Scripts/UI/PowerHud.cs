using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// The powers of a Cheese Chaos race on the screen: the button, the warning, what is acting on this rider and one short message at a time. On a canvas of its own; Hud calls Draw every frame. The sounds of what happens are in PowerFeel.
public class PowerHud : MonoBehaviour
{
    public enum Kind { None, Tip, Note, Warning }
    [Serializable] public class Chip { public GameObject all; public TMP_Text left; [NonSerialized] public int was; }

    public Canvas canvas; [Tooltip("The warning sign, then one for each power")] public Sprite[] icons; public Sprite ready, resting, bubble, alarm;
    [Header("Button")] public RectTransform button; public CanvasGroup face, glow; public Image back, ring, icon; public TMP_Text wait; public GameObject aim, key;
    [Header("Message")] public RectTransform plate; public CanvasGroup plateShown; public Image plateBack, sign; public TMP_Text words;
    [Header("Shield, turbo, slippery")] public Chip[] chips;

    static readonly Color Ink = new Color32(0x4E, 0x2A, 0x12, 255), Cream = new Color32(0xFF, 0xF3, 0xD6, 255), Gold = new Color32(0xFF, 0xC5, 0x31, 255), Pale = new Color32(0xFF, 0xE3, 0x84, 255);
    static readonly string[] tips = { "", "Slippery Cheese: drop a trap behind you", "Wind Blast: push a rider just ahead of you", "Cheese Shield: stops traps and wind", "Turbo Roll: a short burst of speed" };
    static PowerHud it;
    /// What the message plate says now.
    public Kind Now { get; private set; }

    Power held, tipFor; int seconds = -1, told; float popped = 1, shaken, noteLeft, tipLeft, look, sent; bool asking; string note = ""; Sprite noteIcon; bool noAnswer;      // noAnswer: pressed and nothing told yet

    void Awake() { it = this; canvas.enabled = false; Chaos.Acted += Happened; Fresh(); }
    void OnDestroy() { Chaos.Acted -= Happened; if (it == this) it = null; }

    /// Before a ride.
    public void Fresh()
    {
        held = tipFor = Power.None; seconds = -1; told = 0; popped = 1; asking = false; sent = 0; shaken = noteLeft = tipLeft = look = 0; Now = Kind.None; plateShown.alpha = glow.alpha = 0; Dress(); foreach (var c in chips) { c.was = 0; c.all.SetActive(false); }
    }

    /// The power button, by finger or key.
    public static void Press() { if (!Chaos.On || LevelFlow.Paused || Chaos.Use() || Chaos.Asking || !it || !it.canvas.enabled || it.shaken > 0) return; it.shaken = .35f; Sound.Play(Cue.PowerNo, .6f); }

    void Dress() { bool has = held != Power.None; icon.color = Color.white; ring.transform.localRotation = Quaternion.identity; back.sprite = has ? ready : resting; ring.color = has ? Pale : Gold; icon.enabled = has; wait.enabled = !has; if (has) { icon.sprite = icons[(int)held]; ring.fillAmount = 1; } aim.SetActive(false); }

    public void Draw(CheeseRider rider, bool on, bool touch, TouchLayout a, float dt, float scale)
    {
        on &= Chaos.On && !rider.hold; if (canvas.enabled != on) canvas.enabled = on; if (!on) return;
        int me = Chaos.Mine; float gust = me < 0 ? -1 : Chaos.GustIn(me); bool shielded = me >= 0 && Chaos.ShieldLeft(me) > 0;
        Button(touch, a, dt, scale, gust >= 0 && !shielded && held == Power.Shield); Message(gust, shielded, dt);
        Left(chips[0], me < 0 ? 0 : Chaos.ShieldLeft(me)); Left(chips[1], me < 0 ? 0 : Chaos.TurboLeft(me)); Left(chips[2], me < 0 ? 0 : Chaos.SlipLeft(me));
    }

    static void Left(Chip c, float s) { int n = Mathf.CeilToInt(s); if (n == c.was) return; c.was = n; RaceList.Show(c.all, n > 0); if (n > 0) c.left.SetText("{0}", n); }

    void Button(bool touch, TouchLayout a, float dt, float scale, bool urgent)
    {
        var h = Chaos.Held; if (h > Power.Turbo) h = Power.None;
        if (h != held) { held = h; Dress(); if (h != Power.None) { popped = 0; Teach(h); } }
        if (held == Power.None)
        {
            float full = Chaos.Charge; if (Mathf.Abs(ring.fillAmount - full) > .004f) ring.fillAmount = full;
            int s = Mathf.CeilToInt(Chaos.Wait); if (s != seconds) { seconds = s; if (s > 0) wait.SetText("{0}", s); else wait.text = ""; }
        }
        else if (held == Power.Wind && (look -= dt) <= 0) { look = .1f; RaceList.Show(aim, Chaos.Target >= 0); }
        RaceList.Show(key, !TouchInput.Shown);
        bool ask = Chaos.Asking;
        if (ask != asking)
        {
            asking = ask; if (ask) { sent = 0; Sound.Play(Cue.PowerUse); Haptics.Nudge(false); }                                     // in the frame of the press, whatever the referee will say
            else { Dress(); if (Chaos.Held != Power.None && noAnswer) { shaken = .35f; note = "No answer. Try again"; noteIcon = icons[(int)held]; noteLeft = 1.8f; Sound.Play(Cue.PowerNo, .6f); } }
            noAnswer = ask;
        }
        if (asking) { sent += dt; icon.color = new Color(1, 1, 1, .55f); ring.fillAmount = Controls.calm ? Mathf.Clamp01(sent / 2) : .3f; if (!Controls.calm) ring.transform.localRotation = Quaternion.Euler(0, 0, -400 * sent); }

        bool down = touch && TouchInput.It.Powering || Chaos.Asking; float o = !touch || down ? 1 : Mathf.Lerp(.4f, 1, Controls.opacity); if (held == Power.None) o *= .8f; else o = Mathf.Max(o, .85f); if (face.alpha != o) face.alpha = o;
        float size = (touch ? a.powerR * 2 : 92 * scale) * 224 / 212 / scale / 100 * (down ? .92f : 1);      // the picture is a little larger than the round thing in it
        Vector2 at = touch ? a.power : new Vector2(a.area.xMax - 66 * scale, a.area.yMin + 66 * scale); float shine = 0, grow = 1.1f;
        if (popped < 1) { popped = Mathf.Min(1, popped + dt / .55f); shine = 1 - popped; if (!Controls.calm) { size *= 1 + .35f * Mathf.Sin(popped * Mathf.PI) * (1 - popped * .4f); grow = 1 + .6f * popped; } }
        else if (asking && sent < .25f) { shine = 1 - sent / .25f; if (!Controls.calm) size *= 1 - .12f * shine; }
        else if (urgent || Now == Kind.Tip) shine = Controls.calm ? .8f : .65f + .35f * Mathf.Sin(Time.time * (urgent ? 22 : 7));
        if (glow.alpha != shine) { glow.alpha = shine; glow.transform.localScale = new Vector3(grow, grow, 1); }
        if (shaken > 0) { shaken = Mathf.Max(0, shaken - dt); if (!Controls.calm) at.x += Mathf.Sin(shaken * 55) * 9 * scale * shaken / .35f; }
        if ((Vector2)button.position != at) button.position = at; if (Mathf.Abs(button.localScale.x - size) > .001f) button.localScale = new Vector3(size, size, 1);
    }

    // ---------- one message at a time: a warning, then news, then a tip ----------
    void Message(float gust, bool shielded, float dt)
    {
        noteLeft -= dt; var kind = gust >= 0 ? Kind.Warning : noteLeft > 0 ? Kind.Note : tipLeft > 0 && tipFor == held && Race.Left < 0 ? Kind.Tip : Kind.None;
        if (kind == Kind.Tip) tipLeft -= dt;
        if (kind != Kind.None)
        {
            string s = kind switch { Kind.Warning => shielded ? "Wind! You are safe" : held == Power.Shield ? "Wind! Shield now!" : "Wind! Hold steady", Kind.Note => note, _ => tips[(int)tipFor] };
            if (kind != Now || words.text != s)
            {
                bool bad = kind == Kind.Warning; words.text = s; words.fontSize = bad ? 36 : 26; words.color = bad ? Cream : Ink; plateBack.sprite = bad ? alarm : bubble; sign.sprite = bad ? icons[0] : kind == Kind.Note ? noteIcon : icons[(int)tipFor]; if (bad) plateShown.alpha = 1;
                if (kind == Kind.Tip) Learn();
            }
        }
        Now = kind; float show = Mathf.MoveTowards(plateShown.alpha, kind == Kind.None ? 0 : 1, dt * 7); if (show != plateShown.alpha) plateShown.alpha = show;
        float big = kind == Kind.Warning && !Controls.calm ? 1 + .05f * Mathf.Sin(Time.time * 20) : 1; if (plate.localScale.x != big) plate.localScale = new Vector3(big, big, 1);
    }

    // a tip counts once it has been on the screen
    static string KeyOf(Power p) => p switch { Power.Slippery => "tip.Slippery", Power.Wind => "tip.Wind", Power.Shield => "tip.Shield", _ => "tip.Turbo" };
    void Teach(Power p) { if (LevelFlow.automated && !(TouchInput.It && TouchInput.It.Fed) || (told & 1 << (int)p) != 0 || PlayerPrefs.GetInt(KeyOf(p), 0) > 0) return; tipFor = p; tipLeft = 5; }
    void Learn() { told |= 1 << (int)tipFor; if (!LevelFlow.automated) PlayerPrefs.SetInt(KeyOf(tipFor), 1); }

    void Happened(Act x)
    {
        int me = Chaos.Mine; bool mine = x.from == me, at = x.to == me; if (me < 0 || !canvas.enabled || !mine && !at) return; bool wind = x.power == Power.Wind;
        if (mine && x.deal is (Deal.Used or Deal.NoTarget or Deal.NoRoom or Deal.Refused)) noAnswer = false;
        if (mine && (x.deal == Deal.NoRoom || x.deal == Deal.Refused && Chaos.Waiting)) shaken = .35f;                          // a refusal of something long given up is not shown
        string s = x.deal switch
        {
            Deal.NoTarget when mine => "Nobody in reach yet", Deal.NoRoom when mine => "No room for a trap here",
            Deal.Hit when at => wind ? $"Gust from {Name(x.from)}!" : "Slippery! Steer gently", Deal.Hit => wind ? $"You hit {Name(x.to)}" : $"{Name(x.to)} hit your trap",
            Deal.Blocked when at => "Blocked!", Deal.Blocked => $"{Name(x.to)} blocked it", Deal.Spared when mine => $"Missed {Name(x.to)}", _ => null
        };
        if (s == null) return; note = s; noteIcon = icons[x.deal == Deal.Blocked ? (int)Power.Shield : x.power <= Power.Turbo ? (int)x.power : 0]; noteLeft = 1.8f;
    }
    static string Name(int line) => Room.It && line >= 0 && line < Room.Most ? Link.Known(Room.It.Table[line].name.Value) : "Rider";
}
