using UnityEngine;

/// Root sits at the centre of the top face, +Z along the course.
public class Platform : MonoBehaviour
{
    public int index;
    public float length, width, gap; // gap is the jump before this platform
    public bool checkpoint, finish;
    [Tooltip("Not on the main route: a shortcut from one main deck to another")] public bool shortcut;
    [Tooltip("The shortcut on or from this deck arrives at the main deck with this index (0: none)")] public int joins;
    public SlidingDeck slider;
    public SailGate gate;
}
