using System;
using TMPro;
using UnityEngine;

/// The names over the other riders' heads. They keep their size on the screen, step aside for one another and fade when a rider is far away or right in front of the camera.
[DefaultExecutionOrder(500)]
public class NameTags : MonoBehaviour
{
    [Serializable] public class Tag { public RectTransform at; public CanvasGroup shown; public TMP_Text name; [NonSerialized] public Link link; [NonSerialized] public string said; [NonSerialized] public bool away; [NonSerialized] public float next; }
    public Tag[] tags; Canvas canvas;

    void Awake() => canvas = GetComponent<Canvas>();

    void LateUpdate()
    {
        bool on = Net.Riding && LevelFlow.It && !LevelFlow.Paused && !Curtain.Busy; if (canvas.enabled != on) canvas.enabled = on; if (!on) return; var cam = LevelFlow.It.rider.cam; int k = 0; float unit = transform.lossyScale.x;
        foreach (var l in Link.All)
        {
            if (!l.shown || k == tags.Length) continue; var t = tags[k++]; bool away = l.Away;
            if (t.link != l || t.away != away || Time.unscaledTime >= t.next)                              // reading a name makes new strings: twice a second is enough
            {
                t.next = Time.unscaledTime + .5f; string s = away ? l.Name + " (away)" : l.Name; if (t.link != l || t.said != s) { t.said = t.name.text = s; t.at.sizeDelta = new Vector2(Mathf.Ceil(t.name.GetPreferredValues(s).x) + 30, 36); } t.link = l; t.away = away;
            }
            Vector3 p = cam.WorldToScreenPoint(l.shown.transform.position + Vector3.up * 1.95f); float far = p.z, want = far < 1.2f || far > 60 ? 0 : Mathf.Clamp01((far - 1.2f) / 1.2f) * Mathf.Clamp01((60 - far) / 15) * (away ? .6f : 1); t.shown.alpha = Mathf.MoveTowards(t.shown.alpha, want, Time.deltaTime * 6); if (far <= 0) { t.shown.alpha = 0; continue; }
            Vector2 at = p; for (int j = 0; j < k - 1; j++) { var o = tags[j]; if (o.shown.alpha > 0 && Mathf.Abs(o.at.position.x - at.x) < (o.at.sizeDelta.x + t.at.sizeDelta.x) / 2 * unit && Mathf.Abs(o.at.position.y - at.y) < 38 * unit) at.y = o.at.position.y + 38 * unit; } t.at.position = at; t.at.localScale = Vector3.one * Mathf.Lerp(1, .72f, Mathf.InverseLerp(8, 45, far));
        }
        for (; k < tags.Length; k++) tags[k].shown.alpha = 0;
    }
}
