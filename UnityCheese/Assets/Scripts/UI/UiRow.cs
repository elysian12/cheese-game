using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// One line of the settings: a sign, a name and something to change. Three prefabs share this: slider, switch, choice.
public class UiRow : MonoBehaviour
{
    public Image icon; public TMP_Text label, value; public Slider slider; public UiButton flip; public UiButton[] choices; public Sprite on, off, chosen, plain;

    public UiRow Name(Sprite sign, string text) { icon.sprite = sign; label.text = text; return this; }

    public void Slide(float v, float lo, float hi, Action<float> set)
    {
        slider.minValue = lo; slider.maxValue = hi; slider.SetValueWithoutNotify(v); value.text = $"{v * 100:0}%";
        slider.onValueChanged.AddListener(x => { value.text = $"{x * 100:0}%"; set(x); Sound.Play(Cue.Toggle, .5f, Mathf.Lerp(.85f, 1.2f, slider.normalizedValue)); });
    }

    /// Nothing to change, only to read.
    public void Fixed(string text) { slider.gameObject.SetActive(false); value.text = text; }

    public void Switch(bool v, Action<bool> set) { void Show() => flip.image.sprite = v ? on : off; Show(); flip.onClick.AddListener(() => { v = !v; Show(); set(v); }); }

    public void Choose(string[] names, int now, Action<int> set)
    {
        void Show() { for (int i = 0; i < choices.Length; i++) choices[i].image.sprite = i == now ? chosen : plain; }
        for (int i = 0; i < choices.Length; i++) { int k = i; choices[i].gameObject.SetActive(i < names.Length); if (i >= names.Length) continue; choices[i].Say(names[i]); choices[i].onClick.AddListener(() => { now = k; Show(); set(k); }); }
        Show();
    }
}
