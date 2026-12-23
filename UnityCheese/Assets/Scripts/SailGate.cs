using UnityEngine;

/// Windmill sails turning over a deck. A sail shoves the wheel aside; it never kills by itself. Close to the edges there is room to pass under them.
public class SailGate : Moving
{
    public Transform sails;
    public float speed = 35;                         // degrees a second, anticlockwise from behind
    const float Reach = 4.05f, Cloth = .98f, Half = .24f;      // half: the wheel's width
    static readonly float[] body = { -.3f, .2f, .8f };         // heights on wheel and mouse that can be hit
    float angle;

    public override void At(float time) => sails.localRotation = Quaternion.Euler(0, 0, angle = speed * time);

    /// Is a sail over this spot, given in the gate's own space, at that time?
    public bool Covers(Vector3 at, float time)
    {
        float turned = speed * time * Mathf.Deg2Rad;
        foreach (float h in body)
        {
            float x = at.x - sails.localPosition.x, y = at.y + h - sails.localPosition.y;
            for (int k = 0; k < 4; k++)
            {
                float a = turned + k * Mathf.PI / 2, s = Mathf.Sin(a), c = Mathf.Cos(a), along = -s * x + c * y, across = -c * x - s * y;
                if (along > .3f && along < Reach && across > -.06f - Half && across < Cloth + Half) return true;
            }
        }
        return false;
    }

    /// Hit by a sail right now? Then which way it pushes: 1 right, -1 left.
    public int Hit(Vector3 rider, float time)
    {
        Vector3 p = transform.InverseTransformPoint(rider);
        return Mathf.Abs(p.z) < .5f && Covers(p, time) ? (int)Mathf.Sign(speed) : 0;
    }
}
