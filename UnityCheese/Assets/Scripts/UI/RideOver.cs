using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// After a shared ride: who has arrived and who is still on the way, in the order of the seats. No places, no prizes.
public class RideOver : MonoBehaviour
{
    [Serializable] public class Row { public GameObject all; public Image look; public TMP_Text name, time; }
    public Row[] rows; public TMP_Text heading, title; public UiButton back; public Sprite[] scarves; UiScreen page; float next;

    void Start() { page = GetComponent<UiScreen>(); page.Opening += () => { next = 0; title.text = LevelFlow.It ? $"{LevelFlow.It.level.number}. {LevelFlow.It.level.title}" : ""; }; back.onClick.AddListener(() => Net.It.ToLobby()); }

    void Update()
    {
        if (!page.Shown || Time.unscaledTime < next) return; next = Time.unscaledTime + .2f; bool all = true; var room = Room.It; if (!room) return; int row = 0;
        for (int seat = 0; seat < rows.Length; seat++)
        {
            var l = Link.Of(room.At(seat)); if (!l || l.Loaded != Net.It.Ridden && l.Finish <= 0) continue; int i = row++; if (!rows[i].all.activeSelf) rows[i].all.SetActive(true); if (l.Finish <= 0) all = false;
            string name = l.Name, time = l.Finish > 0 ? LevelMap.Clock(l.Finish) : l.Away ? "Away" : "Riding..."; if (rows[i].name.text != name) rows[i].name.text = name; if (rows[i].time.text != time) rows[i].time.text = time; rows[i].look.sprite = scarves[Array.IndexOf(Cosmetics.All, l.Look(Cosmetics.Slot.Scarf))];
        }
        for (; row < rows.Length; row++) if (rows[row].all.activeSelf) rows[row].all.SetActive(false);
        string h = all ? "All home!" : "You made it!"; if (heading.text != h) heading.text = h;
    }
}
