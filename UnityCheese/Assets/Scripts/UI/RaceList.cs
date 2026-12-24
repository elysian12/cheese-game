using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// The riders of a race, best first: place, face, name and how far they are. Small enough to stay on the screen while riding or watching.
public class RaceList : MonoBehaviour
{
    [Serializable] public class Line { public GameObject all, track; public Image look; public RectTransform done; public TMP_Text place, name, note; [NonSerialized] public Outcome how; [NonSerialized] public float time = -1; }
    public Line[] lines; public Sprite[] looks; [Tooltip("Without the own rider")] public bool others;

    public static readonly string[] Nth = { "–", "1st", "2nd", "3rd", "4th" }; static readonly string[] number = { "–", "1", "2", "3", "4" };
    public static string Say(Outcome how, float time) => how switch { Outcome.Finished => LevelMap.Clock(time), Outcome.OutOfTime => "Time ran out", Outcome.Left => "Left", Outcome.Invalid => "Not counted", _ => "" };
    public static void Write(TMP_Text t, string s) { if (t.text != s) t.text = s; }
    public static void Show(GameObject o, bool on) { if (o.activeSelf != on) o.SetActive(on); }
    public static Sprite Look(Sprite[] looks, Cosmetics.Item scarf) => looks[Mathf.Max(0, Array.IndexOf(Cosmetics.All, scarf))];

    public void Draw()
    {
        int k = 0;
        foreach (var r in Race.Rows)
        {
            if (others && r.mine || k == lines.Length) continue; var l = lines[k++]; Show(l.all, true); Write(l.place, number[Mathf.Clamp(r.place, 0, 4)]); Write(l.name, r.mine ? "You" : r.name); var tint = r.mine ? new Color32(255, 210, 63, 255) : new Color32(255, 243, 214, 255); if ((Color32)l.name.color is var was && (was.g != tint.g || was.b != tint.b)) l.name.color = tint; var s = Look(looks, r.scarf); if (l.look.sprite != s) l.look.sprite = s;
            bool rides = r.how is Outcome.None or Outcome.Racing; Show(l.track, rides); if (l.how != r.how || l.time != r.time) { l.how = r.how; l.time = r.time; Write(l.note, Say(r.how, r.time)); }
            float far = Mathf.Clamp01(r.share); if (rides && Mathf.Abs(l.done.anchorMax.x - far) > .003f) l.done.anchorMax = new Vector2(far, 1);
        }
        for (; k < lines.Length; k++) Show(lines[k].all, false);
    }
}
