using TMPro;
using UnityEngine;

/// After the own finish in a race: the own place, and the others still on their way. The camera follows Race.Watched.
public class Spectate : MonoBehaviour
{
    public TMP_Text heading, closes, who; public RectTransform closing; public UiButton prev, next, leave; public RaceList list; UiScreen page; float poll, since; int left = -2; string named;
    static readonly string[] mine = { "", "You are 1st!", "You are 2nd!", "You are 3rd!", "You are 4th!" };

    void Start()
    {
        page = GetComponent<UiScreen>(); page.Opening += () => { since = poll = 0; left = -2; named = null; Draw(); };
        prev.onClick.AddListener(() => Look(-1)); next.onClick.AddListener(() => Look(1)); leave.onClick.AddListener(() => Ui.It.rooms.AskLeave());
    }

    void Look(int way) { since = 9; Race.Watch(way); poll = 0; }

    void Update() { if (!page.Shown) return; since += Time.unscaledDeltaTime; if ((poll -= Time.unscaledDeltaTime) > 0) return; poll = .15f; Draw(); }

    void Draw()
    {
        if (since > 2.5f && !Race.Settled && !Race.Watched) Race.Watch(0);                                          // the own mouse cheers first
        int riding = 0; string h = "You made it!"; foreach (var r in Race.Rows) if (!r.mine) { if (r.how == Outcome.Racing) riding++; } else if (r.how == Outcome.Finished && r.place is > 0 and < 5) h = mine[r.place];
        RaceList.Write(heading, h); list.Draw(); RaceList.Show(prev.gameObject, riding > 1); RaceList.Show(next.gameObject, riding > 1);
        string n = Race.Watched ? Race.Watched.Name : riding > 0 ? "" : "-"; if (n != named) { named = n; who.text = n == "" ? "The others are still riding" : n == "-" ? "The results are coming..." : "Watching " + n; }
        int s = Race.Left < 0 ? -1 : Mathf.CeilToInt(Race.Left); if (s != left) { left = s; RaceList.Show(closing.gameObject, s >= 0); if (s >= 0) closes.SetText("Finish closes in {0}", s); }
    }
}
