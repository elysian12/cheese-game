using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// The three challenges of the day: how far each is, and the coins for a finished one.
public class Tasks : MonoBehaviour
{
    [Serializable] public class Card { public RectTransform all, fill; public Image back, icon; public TMP_Text text, count, reward; public GameObject waits, taken; public UiButton collect; [NonSerialized] public float pop = 1; }
    public Card[] cards; public CoinCount coins; public TMP_Text left, none; public Sprite plain, done; [Tooltip("Found by name")] public Sprite[] icons;
    UiScreen page; int minutes = -1;

    void Start()
    {
        page = GetComponent<UiScreen>(); page.Opening += Draw; Challenges.Changed += Refresh; for (int i = 0; i < cards.Length; i++) { int k = i; cards[i].collect.onClick.AddListener(() => Collect(k)); } if (page.Shown) Draw();
    }
    void OnDestroy() => Challenges.Changed -= Refresh;
    void Refresh() { if (page.Shown) Draw(); }

    public Sprite Icon(string name) => Array.Find(icons, s => s.name == name) ?? icons[0];

    void Draw()
    {
        var today = Challenges.Today; int n = Challenges.On ? today.Count : 0; none.enabled = n == 0; Clock();
        for (int i = 0; i < cards.Length; i++)
        {
            var c = cards[i]; c.all.gameObject.SetActive(i < n); if (i >= n) continue; var t = today[i]; c.back.sprite = t.Done ? done : plain; c.icon.sprite = Icon(t.icon); c.text.text = t.text; c.count.text = $"{Mathf.Min(t.now, t.goal)} of {t.goal}"; Bar(c.fill, (float)t.now / t.goal);
            c.reward.text = $"{t.reward}"; c.waits.SetActive(!t.Done); c.collect.gameObject.SetActive(t.Done && !t.claimed); c.collect.Say($"Collect {t.reward}"); c.taken.SetActive(t.Done && t.claimed);
        }
    }

    void Collect(int i)
    {
        var today = Challenges.Today; if (i >= today.Count) return; var t = today[i]; if (!t.Done || t.claimed || !Challenges.Claim(t)) { Draw(); return; }
        Sound.Play(Cue.TaskDone); Haptics.Tap(); CoinRain.Fly(cards[i].collect.transform.position, coins, t.reward); cards[i].pop = 0; Draw();
    }

    /// share: 0 to 1. The filled part is never narrower than its round ends.
    public static void Bar(RectTransform fill, float share) { fill.gameObject.SetActive(share > 0); fill.sizeDelta = new Vector2(Mathf.Max(30, Mathf.Clamp01(share) * ((RectTransform)fill.parent).rect.width), 0); }

    void Clock() { var t = Challenges.Left; minutes = (int)t.TotalMinutes; int m = Mathf.Max(1, minutes); left.text = m >= 60 ? $"New ones in {m / 60} h {m % 60} min" : $"New ones in {m} min"; }

    void Update()
    {
        if (!page.Shown) return; if ((int)Challenges.Left.TotalMinutes != minutes) Draw();                 // also when the day changes
        foreach (var c in cards) if (c.pop < 1) { c.pop = Mathf.Min(1, c.pop + Mathf.Min(Time.deltaTime, .05f) / .4f); c.all.localScale = Vector3.one * (Controls.calm ? 1 : 1 + .07f * Mathf.Sin(c.pop * Mathf.PI)); }
    }
}
