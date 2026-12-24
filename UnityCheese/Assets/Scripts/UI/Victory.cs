using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// The card beside the celebrating mouse. The stars land one by one; the buttons work well before two seconds are over, whatever still moves.
public class Victory : MonoBehaviour
{
    public TMP_Text heading, title, time, falls, best; public Image[] stars, slots; public GameObject record; public UiButton next, again, map; public CanvasGroup buttons; public RectTransform rays; public CanvasGroup card;
    [Header("What the ride brought")] public CoinCount coins; public GameObject haul; public TMP_Text brought, reasons;
    /// All that belongs to the ride itself has been shown.
    public bool Settled { get; private set; }
    UiScreen page;

    void Start() { page = GetComponent<UiScreen>(); next.onClick.AddListener(LevelFlow.Next); again.onClick.AddListener(LevelFlow.Restart); map.onClick.AddListener(LevelFlow.ToMap); }

    public void Celebrate(LevelFlow.Result r, bool opens) { StopAllCoroutines(); Settled = false; coins.Release(); coins.Hold(r.haul.total); haul.SetActive(false); StartCoroutine(Run(r, opens)); }

    IEnumerator Run(LevelFlow.Result r, bool opens)
    {
        heading.text = r.last ? "You did it all!" : r.stars == 3 ? r.falls == 0 ? "Perfect ride!" : "Three stars!" : "Level complete!"; title.text = $"{r.level.number}. {r.level.title}"; time.text = LevelMap.Clock(r.time); falls.text = r.falls.ToString(); best.text = LevelMap.Clock(r.best); record.SetActive(false);
        next.gameObject.SetActive(!r.last); foreach (var s in stars) s.transform.localScale = Vector3.zero; card.alpha = 0; buttons.alpha = 0; buttons.interactable = false;
        var body = (RectTransform)card.transform; float t = 0; IEnumerator Until(float at) { while (t < at) { t += Time.deltaTime; Turn(); yield return null; } }
        yield return Until(.7f);                                                                       // the arch and the first hop belong to the mouse alone
        for (float a = 0; a < 1;) { a = Mathf.MoveTowards(a, 1, Mathf.Min(Time.deltaTime, .05f) / .35f); t += Time.deltaTime; float u = 1 - a; card.alpha = a * 2; body.anchoredPosition = new Vector2(Controls.calm ? 0 : u * u * u * 420, body.anchoredPosition.y); Turn(); yield return null; }
        StartCoroutine(Buttons());
        for (int i = 0; i < r.stars; i++)
        {
            yield return Until(1.15f + i * .38f); Sound.Play(Cue.Star, 1, Mathf.Pow(2, i * 4 / 12f)); StartCoroutine(Pop(stars[i].transform));
        }
        yield return Until(1.3f + r.stars * .38f); if (r.record) { record.SetActive(true); StartCoroutine(Pop(record.transform)); Sound.Play(Cue.Toggle, 1, 1.2f); }
        yield return Until(1.5f + r.stars * .38f); var h = r.haul;
        if (Wallet.On && (h.total > 0 || h.capped))
        {
            var why = new System.Collections.Generic.List<string>(); if (h.first > 0) why.Add($"First finish +{h.first}"); if (h.repeat > 0) why.Add($"Another ride +{h.repeat}"); if (h.stars > 0) why.Add($"{(h.newStars > 1 ? $"{h.newStars} new stars" : "New star")} +{h.stars}"); if (h.capped && h.repeat == 0) why.Add(h.stars > 0 ? "Repeats: done today" : "That's all for repeats today.\nNew stars still bring coins!");
            brought.text = h.total > 0 ? $"+{h.total}" : ""; reasons.rectTransform.offsetMin = new Vector2(h.total > 0 ? 124 : 50, 3); reasons.text = string.Join("\n", why); haul.SetActive(true); StartCoroutine(Pop(haul.transform)); if (page.Shown) CoinRain.Fly(haul.transform.position, coins, h.total, true);
        }
        yield return Until(2.8f); if (opens) Sound.Play(Cue.Unlock); Settled = true;
        while (true) { Turn(); yield return null; }
    }

    IEnumerator Buttons() { yield return new WaitForSeconds(.25f); for (float a = 0; a < 1;) { a = Mathf.MoveTowards(a, 1, Time.deltaTime * 5); buttons.alpha = a; yield return null; } buttons.interactable = true; }
    void Turn() => rays.Rotate(0, 0, Controls.calm ? 0 : -14 * Time.deltaTime);
    static IEnumerator Pop(Transform s) { for (float a = 0; a < 1;) { a = Mathf.MoveTowards(a, 1, Mathf.Min(Time.deltaTime, .05f) / .34f); float u = a - 1; s.localScale = Vector3.one * (Controls.calm ? a : 1 + 4.2f * u * u * u + 3.2f * u * u); yield return null; } }
}
