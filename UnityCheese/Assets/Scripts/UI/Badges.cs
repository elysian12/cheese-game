using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// The twelve badges: a grid, and beside it the chosen one with what it takes. An earned one shows its picture and a tick, the others how far they are.
public class Badges : MonoBehaviour
{
    [Serializable] public class Cell { public UiButton button; public Image picture; public TMP_Text state; public GameObject tick, fresh; }
    public Cell[] cells; public Sprite[] pictures; public Sprite plain, chosen; public TMP_Text total, title, about, state; public Image big, rays; public GameObject bar, tick; public RectTransform fill;
    static readonly Color Asleep = new(.6f, .53f, .48f); UiScreen page; int at;      // not earned yet: its own picture, in the dark
    static Achievements.Badge[] All => Achievements.All;

    void Start()
    {
        page = GetComponent<UiScreen>(); page.Opening += Enter; Achievements.Earned += Refresh; for (int i = 0; i < cells.Length; i++) { int k = i; cells[i].button.onClick.AddListener(() => { at = k; cells[k].fresh.SetActive(false); Draw(); }); } if (page.Shown) Enter();
    }
    void OnDestroy() => Achievements.Earned -= Refresh;
    void Refresh(Achievements.Badge b) { if (page.Shown) Draw(); }

    public static bool New(Achievements.Badge b) => b.Got && !Save.D.seen.Contains(b.Icon);
    /// Earned and not looked at yet.
    public static int Fresh { get { int n = 0; foreach (var b in All) if (New(b)) n++; return n; } }

    void Enter()
    {
        int first = -1; for (int i = 0; i < All.Length; i++) { bool now = New(All[i]); cells[i].fresh.SetActive(now); if (now && first < 0) first = i; }
        if (first >= 0) { at = first; Save.Commit(() => { foreach (var b in All) if (New(b)) Save.D.seen.Add(b.Icon); }); } Draw();
    }

    static string Far(Achievements.Badge b, string of) => $"{Mathf.Min(b.Now, b.goal):#,0}{of}{b.goal:#,0}";

    void Draw()
    {
        int got = 0; for (int i = 0; i < All.Length; i++) { var x = All[i]; bool g = x.Got; if (g) got++; cells[i].button.image.sprite = i == at ? chosen : plain; cells[i].picture.sprite = pictures[i]; cells[i].picture.color = g ? Color.white : Asleep; cells[i].state.text = g ? "Earned" : Far(x, "/"); cells[i].tick.SetActive(g); }
        total.text = $"{got} of {All.Length}"; var b = All[at]; bool has = b.Got; big.sprite = pictures[at]; big.color = has ? Color.white : Asleep; rays.enabled = has; title.text = b.name; about.text = b.text; bar.SetActive(!has); Tasks.Bar(fill, (float)b.Now / b.goal); state.text = has ? "Earned" : Far(b, " of "); tick.SetActive(has);
    }

    void Update() { if (page.Shown && rays.enabled && !Controls.calm) rays.transform.Rotate(0, 0, -14 * Time.deltaTime); }
}
