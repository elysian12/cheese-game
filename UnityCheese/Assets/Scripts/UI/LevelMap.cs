using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// The ten levels as islands along one path of planks. Tap an island to read about it, tap PLAY to go.
public class LevelMap : MonoBehaviour
{
    public MapNode[] nodes; public ScrollRect scroll; public RectTransform far, near, pin; public Image glow; public TMP_Text total;
    [Header("The chosen level")] public TMP_Text title, challenge, best; public Image[] goals; public TMP_Text[] goalText; public Sprite star, noStar; public UiButton play; public GameObject locked; public TMP_Text lockedText;
    int chosen, next; float to = -1; UiScreen page;

    void Start()
    {
        page = GetComponent<UiScreen>(); page.Opening += Fill; if (page.Shown) Fill();
        for (int i = 0; i < nodes.Length; i++) { int k = i; nodes[i].button.onClick.AddListener(() => { if (k == chosen && Progress.Open(Ui.It.catalog, k)) { LevelFlow.Play(k); return; } if (!Progress.Open(Ui.It.catalog, k)) nodes[k].Shake(); Choose(k); }); }
        play.onClick.AddListener(() => LevelFlow.Play(chosen)); scroll.onValueChanged.AddListener(_ => Drift());
    }

    void Fill()
    {
        var c = Ui.It.catalog; next = -1; for (int i = 0; i < nodes.Length; i++) { bool open = Progress.Open(c, i), done = Progress.Done(c.levels[i]); if (open && !done && next < 0) next = i; nodes[i].Set(c.levels[i], open, done, i == 0 || Progress.Open(c, i)); }
        int last = c.IndexOf(Progress.Last), show = next >= 0 ? next : Mathf.Max(0, last); pin.gameObject.SetActive(true); pin.SetParent(nodes[show].transform, false); glow.transform.SetParent(nodes[show].transform, false); glow.transform.SetAsFirstSibling(); glow.enabled = next >= 0;
        total.text = $"{Progress.Total(c)}/{c.levels.Length * 3}"; Choose(show, true);
    }

    void Choose(int i, bool now = false)
    {
        var c = Ui.It.catalog; var l = c.levels[i]; chosen = i; bool open = Progress.Open(c, i); float b = Progress.Best(l); int stars = Progress.Stars(l);
        title.text = $"{l.number}. {l.title}"; challenge.text = l.challenge; best.text = b > 0 ? $"Best {Clock(b)}" : open ? "Not finished yet" : "";
        goalText[0].text = "Finish"; goalText[1].text = $"{Progress.FewFalls} falls at most"; goalText[2].text = $"Within {Clock(l.par)}"; for (int k = 0; k < 3; k++) goals[k].sprite = k < stars ? star : noStar;
        play.gameObject.SetActive(open); locked.SetActive(!open); if (!open) lockedText.text = $"Finish level {i} first"; for (int k = 0; k < nodes.Length; k++) nodes[k].Chosen(k == i);
        var content = scroll.content; float view = scroll.viewport.rect.width, wide = content.rect.width - view; to = wide <= 0 ? 0 : Mathf.Clamp01((((RectTransform)nodes[i].transform).anchoredPosition.x - view / 2) / wide); if (now) { scroll.horizontalNormalizedPosition = to; to = -1; Drift(); } scroll.velocity = Vector2.zero;
    }

    public static string Clock(float s) => $"{(int)(s * 10) / 600}:{(int)(s * 10) / 10 % 60:00}.{(int)(s * 10) % 10}";

    void Drift() { float x = scroll.content.anchoredPosition.x; far.anchoredPosition = new Vector2(x * .25f, far.anchoredPosition.y); near.anchoredPosition = new Vector2(x * 1.15f, near.anchoredPosition.y); }

    void Update()
    {
        if (!page.Shown) return; float t = Time.time;
        if (to >= 0) { if (Input.GetMouseButtonDown(0)) to = -1; else { float x = scroll.horizontalNormalizedPosition; x = Mathf.Lerp(to, x, Mathf.Exp(-Time.deltaTime * 9)); scroll.horizontalNormalizedPosition = x; if (Mathf.Abs(x - to) < .0005f) to = -1; } }
        float bob = Controls.calm ? 0 : 1; pin.anchoredPosition = new Vector2(0, 98 + bob * 9 * Mathf.Abs(Mathf.Sin(t * 2.6f))); if (glow.enabled) { glow.transform.localScale = Vector3.one * (1 + bob * .07f * Mathf.Sin(t * 3)); glow.color = new Color(1, .93f, .55f, .75f + bob * .2f * Mathf.Sin(t * 3)); }
    }
}
