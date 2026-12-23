using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// A button that gives under the finger, clicks and springs back. Every button of the interface is one of these.
public class UiButton : Button
{
    public Image icon; public TMP_Text label; public Cue sound = Cue.Click;
    float x = 1, v; bool down;

    public void Say(string text, Sprite sign = null) { if (label && label.text != text) label.text = text; if (sign && icon) icon.sprite = sign; }

    protected override void DoStateTransition(SelectionState state, bool instant)
    {
        base.DoStateTransition(state, instant); if (!Application.isPlaying) return;
        bool now = state == SelectionState.Pressed; if (now && !down) Haptics.Tap(); down = now; moving = true;
    }

    public override void OnPointerClick(PointerEventData e) { if (e.button == PointerEventData.InputButton.Left && IsActive() && IsInteractable()) Sound.Play(sound); base.OnPointerClick(e); }

    bool moving;
    void Update()
    {
        if (!moving || !Application.isPlaying) return; float dt = Mathf.Min(Time.deltaTime, 1 / 30f), to = down ? .92f : 1;
        for (int i = 0; i < 4; i++) { v += ((to - x) * 900 - v * (Controls.calm ? 60 : 22)) * dt / 4; x += v * dt / 4; }
        if (!down && Mathf.Abs(x - 1) < .001f && Mathf.Abs(v) < .01f) { x = 1; v = 0; moving = false; }
        transform.localScale = new Vector3(2 - x > 1 ? 1 + (1 - x) * .35f : x, x, 1);                      // pressed flat, a little wider
    }
}
