using UnityEngine;

/// Root sits at the centre of the top face, +Z along the course.
public class Platform : MonoBehaviour
{
    public int index;
    public float length, width, gap; // gap is the jump before this platform
    public bool checkpoint, finish;
}
