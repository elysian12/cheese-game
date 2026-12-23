using System;
using UnityEngine;
using UnityEngine.UI;

/// One page of the interface: pops in, fades out, and costs nothing while it is closed (its canvas is off, but kept, so opening it again is cheap).
[RequireComponent(typeof(Canvas), typeof(CanvasGroup), typeof(GraphicRaycaster))]
public class UiScreen : MonoBehaviour
{
    [Tooltip("Grows and shrinks; the backdrop only fades")] public RectTransform body;
    [Tooltip("The page underneath stays visible")] public bool overlay;
    [Tooltip("Units wide at most, less on a narrow screen. 0: leave it alone")] public float widest;
    public event Action Opening;
    public bool Shown { get; private set; }
    /// Fully there and ready for a finger.
    public bool Ready => Shown && t >= 1;
    Canvas canvas; CanvasGroup group; GraphicRaycaster rays; float t, tall;

    void Awake() { canvas = GetComponent<Canvas>(); group = GetComponent<CanvasGroup>(); rays = GetComponent<GraphicRaycaster>(); canvas.enabled = rays.enabled = enabled = false; group.alpha = 0; if (widest > 0) tall = body.sizeDelta.y; }

    public void Open() { Shown = canvas.enabled = enabled = true; if (widest > 0) { var room = ((RectTransform)body.parent).rect; body.sizeDelta = new Vector2(Mathf.Min(widest, room.width - 32), Mathf.Min(tall, room.height - 60)); } Opening?.Invoke(); }
    public void Close(bool now = false) { Shown = rays.enabled = false; if (now) { t = 0; canvas.enabled = enabled = false; group.alpha = 0; } }

    void Update()
    {
        t = Mathf.MoveTowards(t, Shown ? 1 : 0, Mathf.Min(Time.deltaTime, .05f) / (Shown ? .26f : .13f));
        group.alpha = Mathf.Clamp01(t * 2); rays.enabled = Shown && t > .6f;
        if (body) { float u = t - 1; body.localScale = Vector3.one * (Controls.calm || !Shown ? 1 : Mathf.LerpUnclamped(.86f, 1, 1 + 2.7f * u * u * u + 1.7f * u * u)); }
        if (t <= 0 && !Shown) canvas.enabled = enabled = false;
    }
}
