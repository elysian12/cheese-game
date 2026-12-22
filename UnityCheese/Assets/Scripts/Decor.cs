using UnityEngine;

/// Windmill sails (spin), balloons and clouds (bob and drift).
public class Decor : MonoBehaviour
{
    public Vector3 spin, sway;
    public float period = 9;
    Vector3 home;
    float phase;

    void Start() { home = transform.position; phase = home.x * .37f + home.z * .21f; }

    void Update()
    {
        if (spin != Vector3.zero) transform.Rotate(spin * Time.deltaTime);
        if (sway == Vector3.zero) return;
        float t = Time.time * 2 * Mathf.PI / period + phase;
        transform.position = home + new Vector3(Mathf.Sin(t * .6f) * sway.x, Mathf.Sin(t) * sway.y, Mathf.Cos(t * .5f) * sway.z);
    }
}
