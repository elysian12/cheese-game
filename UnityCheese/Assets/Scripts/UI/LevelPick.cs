using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// One level with an arrow to each side. The host chooses among the levels that are open in this game; everybody else only sees which one it is.
public class LevelPick : MonoBehaviour
{
    public Image isle; public TMP_Text title; public UiButton prev, next;
    public int At { get; private set; } = -1; public event Action<int> Chosen;

    void Start() { prev.onClick.AddListener(() => Step(-1)); next.onClick.AddListener(() => Step(1)); }

    void Step(int way) { var c = Ui.It.catalog; int n = c.levels.Length, i = At; for (int k = 0; k < n; k++) { i = (i + way + n) % n; if (Progress.Open(c, i)) break; } Chosen?.Invoke(i); }

    public void Show(int i, bool mayChoose)
    {
        if (prev.gameObject.activeSelf != mayChoose) { prev.gameObject.SetActive(mayChoose); next.gameObject.SetActive(mayChoose); }
        var c = Ui.It.catalog; if (i == At || i < 0 || i >= c.levels.Length) return; At = i; isle.sprite = Ui.It.map.GetComponent<LevelMap>().nodes[i].isle.sprite; title.text = $"{i + 1}. {c.levels[i].title}";
    }
}
