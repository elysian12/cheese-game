using UnityEngine;

/// What the wheel leaves behind when a trail is worn: petals, bubbles, stars or a ribbon. Made by Cosmetics.Show from Resources/Looks/Trail_*.prefab (Builder.LookKit), one pool of fixed size each.
/// It only looks at the ride. All of it stays low and behind the wheel, so it never covers the way ahead; it moves along a little, or it would fly into the lens.
[DefaultExecutionOrder(25)]                                                       // after the ride and the puppets
public class WheelTrail : MonoBehaviour
{
    public ParticleSystem bits; public TrailRenderer ribbon;                      // one of the two
    public float rate = 30, small = .1f, big = .16f, life = .7f, rise = .3f; public Color32[] tints;
    const float Along = .62f;                                                     // share of the wheel's speed the pieces keep
    CheeseRider rider; float due, turn; Vector3 was; bool shown;

    void Start() { rider = GetComponentInParent<CheeseRider>(); rider.Happened += Told; was = rider.transform.position; if (ribbon) ribbon.emitting = false; }
    void OnDestroy() { if (rider) rider.Happened -= Told; }
    void Told(RideEvent what, float _) { if (what == RideEvent.Respawn) Clear(); }
    void Clear() { if (bits) bits.Clear(); if (ribbon) ribbon.Clear(); due = 0; }

    void LateUpdate()
    {
        var r = rider; Vector3 at = r.transform.position, ahead = r.transform.forward; float dt = Mathf.Min(Time.deltaTime, .1f);
        bool show = r.hold && !r.puppet && Ui.It && Ui.It.wardrobe.Shown;             // tried on in the wardrobe: the mouse stands there, so the trail plays around it
        if (show != shown || (at - was).sqrMagnitude > 4) Clear(); shown = show; was = at;
        bool on = show || r.speed > .5f && !r.hold && !r.finished && !r.Toppled;
        if (ribbon) { Wind(at, ahead, show, on, dt); return; }
        if (!on) { due = 0; return; }
        due += dt * rate * (show ? .5f : .3f + .7f * Mathf.InverseLerp(.5f, r.settings.sprintSpeed, r.speed)) * (Controls.plain ? .33f : 1) * (Controls.calm ? .6f : 1);
        for (; due >= 1; due--)
        {
            Vector3 from = show ? Quaternion.Euler(0, Effects.R(80, 280), 0) * ahead * Effects.R(.5f, .8f) + Vector3.up * Effects.R(-.42f, .25f) : -ahead * .4f + r.transform.right * Effects.R(-.19f, .19f) + Vector3.up * Effects.R(-.42f, -.12f);
            Vector3 way = ahead * (show ? -.25f : r.speed * Along) + r.transform.right * Effects.R(-.35f, .35f) + Vector3.up * (rise * Effects.R(.5f, 1.4f));
            Effects.Put(bits, at + from, way, Effects.R(small, big), life * Effects.R(.7f, 1.1f) * (show ? 1.5f : 1), tints[Random.Range(0, tints.Length)]);
        }
    }

    /// The ribbon lies flat on the deck behind the wheel; in the wardrobe it circles the cheese, upright.
    void Wind(Vector3 at, Vector3 ahead, bool show, bool on, float dt)
    {
        ribbon.time = (show ? .9f : life) * (Controls.plain ? .33f : 1);
        if (show) { turn += dt * (Controls.calm ? 70 : 170); Vector3 way = Quaternion.Euler(0, turn, 0) * ahead; ribbon.transform.SetPositionAndRotation(at + way * .72f + Vector3.up * (-.12f + .16f * Mathf.Sin(turn * 2 * Mathf.Deg2Rad)), Quaternion.LookRotation(way)); }
        else ribbon.transform.SetPositionAndRotation(at - ahead * .12f - Vector3.up * (Tuning.WheelRadius - .04f), Quaternion.LookRotation(rider.floor ? rider.floor.transform.up : Vector3.up, ahead));
        if (ribbon.emitting != on) ribbon.emitting = on;
    }
}
