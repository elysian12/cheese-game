using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// Good news. During a ride alone a small line under the progress bar; the real celebration waits for the victory card or the menu, one after the other. Never with others, never in the way of a finger.
public class Toast : MonoBehaviour
{
    public Canvas canvas;
    [Header("While riding")] public CanvasGroup small; public Image smallPicture; public TMP_Text smallWords;
    [Header("Celebration")] public CanvasGroup big; public RectTransform plate; public Image burst, picture, sign; public TMP_Text head, title, about;
    [SerializeField] Sprite disc, heap;
    public void Pictures(Sprite disc, Sprite heap) { this.disc = disc; this.heap = heap; }

    const float Long = 3.2f;
    readonly List<Achievements.Badge> badges = new(); readonly List<Challenges.Task> tasks = new(); readonly Queue<(Sprite s, bool icon, string words)> brief = new(); readonly HashSet<Challenges.Task> told = new();
    int gift; float briefLeft, age = -1, rest; Action read;
    /// A celebration is on the screen.
    public bool Showing => age >= 0;
    static Ui U => Ui.It;

    void Start()
    {
        foreach (var t in Challenges.Today) if (t.Done) told.Add(t); small.alpha = big.alpha = 0; canvas.enabled = false;
        Achievements.Earned += Badge; Challenges.Changed += Done; U.menu.Opening += Welcome; Welcome();
    }
    void OnDestroy() { Achievements.Earned -= Badge; Challenges.Changed -= Done; }

    void Badge(Achievements.Badge b) { badges.Add(b); brief.Enqueue((Picture(b), false, $"Badge: {b.name}")); }
    static Sprite Picture(Achievements.Badge b) => U.badges.GetComponent<Badges>().pictures[Array.IndexOf(Achievements.All, b)];
    void Done() { foreach (var t in Challenges.Today) if (t.Done && told.Add(t) && !t.claimed) { tasks.Add(t); brief.Enqueue((U.tasks.GetComponent<Tasks>().Icon(t.icon), true, "Challenge done!")); } }

    /// Coins for what was done before there were coins: said once, and the menu's balance waits for it.
    void Welcome()
    {
        int n = Wallet.Welcomed; if (n <= 0 || !Wallet.On) return; Wallet.Welcomed = 0; gift += n; U.coins.Hold(n); foreach (var b in Achievements.All) if (Badges.New(b) && !badges.Contains(b)) badges.Add(b);          // given at the start, without a word
    }

    void Update() { float dt = Mathf.Min(Time.deltaTime, .05f); Quiet(dt); Loud(dt); bool any = small.alpha > 0 || big.alpha > 0; if (canvas.enabled != any) canvas.enabled = any; }

    void Quiet(float dt)
    {
        var f = LevelFlow.It; bool riding = f && !f.shared && !Net.Riding && !f.rider.finished; if (!riding) { brief.Clear(); briefLeft = 0; }
        bool free = riding && !Ui.Top && !f.rider.hold && U.hud.note.alpha <= 0;                                     // a tip of the ride comes first
        if (free && briefLeft <= 0 && small.alpha <= 0 && brief.Count > 0) { var (s, icon, words) = brief.Dequeue(); smallPicture.sprite = s; smallPicture.color = icon ? head.color : Color.white; smallPicture.transform.parent.GetComponent<Image>().enabled = icon; smallPicture.transform.localScale = Vector3.one * (icon ? .62f : 1); smallWords.text = words; briefLeft = 2.4f; Sound.Play(Cue.Open, .5f, 1.3f); }
        if (briefLeft > 0) briefLeft -= dt; float a = Mathf.MoveTowards(small.alpha, free && briefLeft > 0 ? 1 : 0, dt * 5); if (a != small.alpha) small.alpha = a;
    }

    void Loud(float dt)
    {
        var top = Ui.Top; bool here = top && top.Ready && !Curtain.Busy && !Net.In && (top == U.menu || top == U.victory && U.victory.GetComponent<Victory>().Settled);
        if (age < 0) { if (!here) { rest = .6f; return; } if ((rest -= dt) > 0 || !Next(top)) return; age = 0; Place(top); }
        age += dt; if (!here && age < Long - .3f) age = Long - .3f; else if (age > 1 && read != null) { read(); read = null; }          // left before it could be read: it comes again
        big.alpha = Mathf.Clamp01(Mathf.Min(age / .2f, (Long - age) / .3f)); float u = Mathf.Clamp01(age / .4f) - 1; plate.localScale = Vector3.one * (size * (Controls.calm ? 1 : 1 + 2.7f * u * u * u + 1.7f * u * u)); if (!Controls.calm) burst.transform.Rotate(0, 0, -20 * dt);
        if (age >= Long) { age = -1; rest = .25f; big.alpha = 0; read = null; }
    }

    float size = 1;
    /// In the free part of the page, above the mouse: right of the menu's buttons, left of the victory card.
    void Place(UiScreen top)
    {
        var room = ((RectTransform)plate.parent).rect; float lo = top == U.menu ? 470 : 10, hi = room.width - (top == U.menu ? 10 : 392); size = Mathf.Min(1, (hi - lo) / plate.sizeDelta.x); plate.anchoredPosition = new Vector2((lo + hi) / 2, -148);
    }

    void Say(string h, string t, string a, Sprite s, bool shines, Sprite icon = null) { head.text = h; title.text = t; about.text = a; picture.sprite = icon ? disc : s; sign.enabled = icon; if (icon) sign.sprite = icon; burst.enabled = shines; }

    bool Next(UiScreen top)
    {
        if (gift > 0 && top == U.menu)
        {
            int n = gift; Say("A gift for you!", $"{n:#,0} Cheese Coins", "For your levels and stars so far", heap, true); Sound.Play(Cue.Reveal); CoinRain.Fly(picture.transform.position, U.coins, n, true); gift = 0; read = null; return true;
        }
        if (badges.Count > 0)
        {
            var b = badges[0]; int n = badges.Count; if (n > 3) Say("Well done!", $"{n} new badges", "Look at them in Achievements", Picture(badges[n - 1]), true); else Say("New badge!", b.name, b.text, Picture(b), true);
            Sound.Play(Cue.Badge); Haptics.Tap(); read = () => { if (n > 3) badges.RemoveRange(0, n); else badges.Remove(b); }; return true;
        }
        tasks.RemoveAll(t => t.claimed); if (tasks.Count == 0 || !Challenges.On) return false;
        {
            int n = tasks.Count, sum = 0; foreach (var t in tasks) sum += t.reward; Say(n > 1 ? $"{n} challenges done!" : "Challenge done!", $"{sum} coins to collect", n > 1 ? "Find them in Daily challenges" : tasks[0].text, disc, false, U.tasks.GetComponent<Tasks>().Icon(tasks[0].icon));
            Sound.Play(Cue.TaskDone); read = () => tasks.RemoveRange(0, n); return true;
        }
    }
}
