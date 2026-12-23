using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// One island on the map: open, finished or locked, and the planks that lead to it.
public class MapNode : MonoBehaviour
{
    public UiButton button; public Image isle, badge, padlock; public TMP_Text number, best; public GameObject time; public Image[] stars, planks; public GameObject row; public Sprite open, done, shut, star, noStar;
    float shake; RectTransform me; Vector2 home; bool chosen; float size = 1;

    void Awake() { me = (RectTransform)isle.transform; home = me.anchoredPosition; }

    public void Set(LevelData l, bool isOpen, bool isDone, bool way)
    {
        number.text = l.number.ToString(); number.color = isOpen ? new Color(.306f, .165f, .07f) : new Color(.42f, .35f, .27f); padlock.enabled = !isOpen; badge.sprite = isDone ? done : isOpen ? open : shut; isle.color = isOpen ? Color.white : new Color(.62f, .7f, .8f, .8f);
        row.SetActive(isDone); time.SetActive(isDone); if (isDone) { best.text = LevelMap.Clock(Progress.Best(l)); int n = Progress.Stars(l); for (int i = 0; i < 3; i++) stars[i].sprite = i < n ? star : noStar; }
        foreach (var p in planks) p.color = way ? Color.white : new Color(.8f, .85f, .92f, .5f);
    }
    public void Chosen(bool on) { chosen = on; enabled = true; }
    public void Shake() { shake = .4f; enabled = true; Sound.Play(Cue.Locked); }

    void Update()
    {
        float dt = Mathf.Min(Time.deltaTime, .05f), to = chosen ? 1.12f : 1; size = Mathf.Lerp(to, size, Mathf.Exp(-dt * 14)); shake = Mathf.Max(0, shake - dt);
        me.localScale = Vector3.one * size; me.anchoredPosition = home + new Vector2(Mathf.Sin(shake * 45) * shake * 28, 0); if (shake <= 0 && Mathf.Abs(size - to) < .001f) enabled = false;
    }
}
