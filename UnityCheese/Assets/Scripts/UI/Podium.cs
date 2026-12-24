using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// The end of a race: who stands where, and whether there will be another one. No stars, no prizes, nothing is kept.
public class Podium : MonoBehaviour
{
    [Serializable] public class Step { public GameObject all, you; public Image look, crown; public TMP_Text name, time, place; [NonSerialized] public Outcome how; [NonSerialized] public float took = -1; }
    [Tooltip("1st, 2nd, 3rd on the steps, the fourth on a line below")] public Step[] steps; public RectTransform card, columns; public TMP_Text heading, title, votes; public UiButton again, back, leave; public Sprite[] looks; public Sprite gold, cream, grey, toRoom, toMatch, once, not;
    UiScreen page; float poll; (int, int, int) said; bool voting;

    void Start()
    {
        page = GetComponent<UiScreen>(); page.Opening += () => { poll = 0; said = (-9, 0, 0); voting = false; votes.text = ""; title.text = LevelFlow.It ? $"{LevelFlow.It.level.number}. {LevelFlow.It.level.title}" : ""; back.Say(Net.Public ? "New match" : "To the room", Net.Public ? toMatch : toRoom); Draw(); };
        again.onClick.AddListener(() => { Race.Vote(!Race.Voted); poll = .05f; }); back.onClick.AddListener(() => { if (Net.Public) Net.It.Quick(); else Net.It.ToLobby(); }); leave.onClick.AddListener(() => Ui.It.rooms.AskLeave(true));
    }

    void Update() { if (!page.Shown || (poll -= Time.unscaledDeltaTime) > 0) return; poll = .15f; Draw(); }

    void Draw()
    {
        int n = Mathf.Min(Race.Rows.Count, steps.Length); bool won = false;
        for (int i = 0; i < steps.Length; i++)
        {
            var s = steps[i]; RaceList.Show(s.all, i < n); if (i >= n) continue; var r = Race.Rows[i]; bool home = r.how == Outcome.Finished; if (r.mine && r.place == 1 && home) won = true;
            RaceList.Write(s.name, r.name); RaceList.Write(s.place, RaceList.Nth[home ? Mathf.Clamp(r.place, 0, 4) : 0]); RaceList.Show(s.you, r.mine); if (s.crown) s.crown.enabled = home; var p = RaceList.Look(looks, r.scarf); if (s.look.sprite != p) s.look.sprite = p;
            if (s.how != r.how || s.took != r.time) { s.how = r.how; s.took = r.time; RaceList.Write(s.time, RaceList.Say(r.how, r.time)); }
        }
        RaceList.Write(heading, won ? "You won!" : "Nice ride!"); var c = new Vector2(n == 2 ? 62 : 0, columns.anchoredPosition.y); if (columns.anchoredPosition != c) columns.anchoredPosition = c; var size = new Vector2(card.sizeDelta.x, n > 3 ? 650 : 592); if (card.sizeDelta != size) card.sizeDelta = size;

        bool open = Race.VoteLeft >= 0; voting |= open; bool can = open && Race.Voters > 1; var now = can ? (Race.Votes, Race.Voters, Mathf.CeilToInt(Race.VoteLeft)) : (-1, open ? 1 : voting ? 2 : 0, 0);
        if (now != said) { said = now; if (can) votes.SetText("{0} of {1} want another race · {2} s", now.Item1, now.Item2, now.Item3); else votes.text = open ? "The others have left" : voting ? "The vote is over" : ""; }
        bool asked = can && Race.Voted; again.Say(asked ? "Cancel" : "Race again", asked ? not : once); again.interactable = can; var b = !can ? grey : Race.Voted ? cream : gold; if (again.image.sprite != b) again.image.sprite = b;
    }
}
