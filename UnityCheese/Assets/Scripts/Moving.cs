using UnityEngine;

/// Something the ride has to reckon with. Its place depends only on the rider's own clock, so it is the same at any frame rate and in every run.
public abstract class Moving : MonoBehaviour
{
    public abstract void At(float time);
}
