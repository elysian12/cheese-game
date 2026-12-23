using UnityEngine;

/// A deck that glides back and forth and carries the wheel with it.
public class SlidingDeck : Moving
{
    [Tooltip("Metres to each side, up and down, and along the course")] public Vector3 slide;
    public float period = 6, phase;
    Vector3 home; bool started;
    [System.NonSerialized] public Vector3 step;      // how far the last tick moved it

    /// Metres from its resting place, in the world.
    public Vector3 Offset(float time) => transform.rotation * slide * Mathf.Sin((time / period + phase) * 2 * Mathf.PI);

    public override void At(float time)
    {
        if (!started) { home = transform.position; started = true; }
        Vector3 next = home + Offset(time); step = next - transform.position; transform.position = next;
    }

    public Vector3 Home => started ? home : transform.position;
}
