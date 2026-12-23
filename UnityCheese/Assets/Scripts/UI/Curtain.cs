using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

/// Covers the change from one scene to the next: a bank of cloud with a rolling cheese on it for a new place, a short fade for a restart.
public class Curtain : MonoBehaviour
{
    public static bool Busy { get; private set; }
    public Canvas canvas; public CanvasGroup veil, scenery; public RectTransform sheet, cheese, mouse, bar; public TMP_Text title, tip;
    static readonly string[] tips = { "Short taps steer better than long ones.", "Leaning into a turn is fine. Staying there is not.", "More speed, longer jump.", "A checkpoint remembers you. Bunting marks the spot.", "Red on the balance bowl? Steer back to the middle.", "Slow down before a narrow bridge, not on it.", "Stars are for showing off. Every finish opens the next level." };
    float turn; int said = -1;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Clear() => Busy = false;
    void Awake() => canvas.enabled = false;

    public void Load(string scene, string name) { if (!Busy) StartCoroutine(Run(scene, name)); }

    IEnumerator Run(string scene, string name)
    {
        Busy = true; canvas.enabled = true; bool full = name != null && !LevelFlow.automated, slide = full && !Controls.calm;
        scenery.gameObject.SetActive(full); sheet.gameObject.SetActive(full); veil.gameObject.SetActive(!full); veil.alpha = scenery.alpha = 0;
        if (full) { title.text = name; int i = Random.Range(0, tips.Length); tip.text = tips[said = i == said ? (i + 1) % tips.Length : i]; bar.anchorMax = new Vector2(0, 1); }
        var next = SceneManager.LoadSceneAsync(scene); next.allowSceneActivation = false;
        for (float t = 0; t < 1;) { t = Mathf.MoveTowards(t, 1, Step / (full ? .32f : 1 / 6f)); Put(t, full, slide, 1); yield return null; }
        Ui.Clear(true); float shown = 0;
        for (float most = full ? .9f : 0, bit = 0; bit < 1 || shown < most;)                            // long enough to be read as a page, not a flicker
        {
            shown += Step; bit = Mathf.MoveTowards(bit, Mathf.Min(next.progress / .9f, most > 0 ? shown / most : 1), Step * 3); bar.anchorMax = new Vector2(bit, 1); Roll(); if (!full && next.progress >= .9f) break; yield return null;
        }
        next.allowSceneActivation = true; while (!next.isDone) yield return null;
        yield return null; Busy = false;
        for (float t = 1; t > 0 && !Busy;) { t = Mathf.MoveTowards(t, 0, Step / (full ? .4f : 1 / 3f)); Put(t, full, slide, -1); yield return null; }
        if (!Busy) canvas.enabled = false;
    }

    static float Step => Mathf.Min(Time.deltaTime, .05f);

    void Put(float t, bool full, bool slide, int way)
    {
        if (!full) { veil.alpha = t; return; }
        float e = t * t * (3 - 2 * t), high = ((RectTransform)sheet.parent).rect.height + 260; sheet.anchoredPosition = new Vector2(0, slide ? (1 - e) * high * -way : 0); if (!slide) { veil.gameObject.SetActive(true); veil.alpha = Mathf.Max(e, .001f); sheet.gameObject.SetActive(e >= 1); }
        scenery.alpha = Mathf.Clamp01(t * 4 - 3); Roll();
    }

    void Roll() { turn += Step * (Controls.calm ? 60 : 190); cheese.localRotation = Quaternion.Euler(0, 0, -turn); mouse.anchoredPosition = new Vector2(0, 122 + Mathf.Abs(Mathf.Sin(turn * .035f)) * (Controls.calm ? 2 : 9)); mouse.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(turn * .035f) * (Controls.calm ? 1 : 5)); }
}
