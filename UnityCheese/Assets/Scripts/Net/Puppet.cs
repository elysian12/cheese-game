using System.Collections.Generic;
using UnityEngine;

/// Somebody else's rider on this course: the same mouse and cheese without any riding of its own. It is shown a moment late, so that there is nearly always a next position to glide to.
[DefaultExecutionOrder(-90)]
public class Puppet : MonoBehaviour
{
    [System.NonSerialized] public Link link; public CheeseRider rider;
    readonly List<Deed> deeds = new(); float delay = .1f, want = .1f, dt, ground; int last = -1; float newest = float.MinValue; Moment now; bool seen = true; int scarf = -1, cheese = -1; Renderer[] bits;
    readonly float[] lates = new float[128], order = new float[128]; int heard;              // how late the last positions came: about four seconds of them
    /// For the measurements: how far behind it is shown, in how many frames it had to guess, jumps that were no respawn, frames with a correction of more than 10 cm under way.
    public float Delay => delay; [System.NonSerialized] public int guessed, frames, jumps; [System.NonSerialized] public int wrongs; Vector3 was, pace, error;
    public const float Guess = .25f;                                                       // seconds it rolls on when nothing arrives
    const float Mend = 11;                                                                 // metres a second at most by which a wrong place is put right: faster looks like a jump

    void Start() { link.Done += Note; }
    void OnDestroy() { if (link) link.Done -= Note; }
    void Note(Deed d) => deeds.Add(d);

    void Update()
    {
        if (!link || !link.Object) { Destroy(gameObject); return; }
        if (link.Wears(Cosmetics.Slot.Scarf) != scarf) { scarf = link.Wears(Cosmetics.Slot.Scarf); Cosmetics.Show(rider, link.Look(Cosmetics.Slot.Scarf)); bits = null; } if (link.Wears(Cosmetics.Slot.Cheese) != cheese) { cheese = link.Wears(Cosmetics.Slot.Cheese); Cosmetics.Show(rider, link.Look(Cosmetics.Slot.Cheese)); bits = null; }
        var p = link.past; if (p.Count == 0) return; dt = Mathf.Min(Time.deltaTime, .1f);
        // How late do positions arrive? 95 of 100 shall be there in time. The time shown runs a little slower or faster to get there, so it never stands still or turns back.
        if (p[^1].at != newest)
        {
            newest = p[^1].at; float gap = p.Count > 1 ? Mathf.Clamp(p[^1].at - p[^2].at, 0, .12f) : .06f; lates[heard++ % lates.Length] = Mathf.Clamp(Net.Clock - newest + gap, 0, .6f);
            int n = Mathf.Min(heard, lates.Length); System.Array.Copy(lates, order, n); System.Array.Sort(order, 0, n); want = order[(int)((n - 1) * .95f)] + .005f;
        }
        delay = heard < 16 || Mathf.Abs(want - delay) > .4f ? want : Mathf.MoveTowards(delay, want, dt * (want > delay ? .25f : .06f));
        float t = Net.Clock - delay; int i = p.Count - 1; while (i > 0 && p[i].at > t) i--; Moment a = p[i], b = p[Mathf.Min(i + 1, p.Count - 1)]; frames++;
        while (i > 1) { p.RemoveAt(0); i--; }
        // A sliding deck is drawn where the own rider's clock has it, which may lag behind the common one. The own rider moves it later in this frame.
        var own = Link.rider; float decks = !own ? Net.Clock : own.hold ? own.clock : own.clock + Mathf.Min(Time.deltaTime, 1 / 30f) * (1 + own.slip);
        Vector3 place = (Vector3)a.place + Net.Slide(a.Deck, decks); float yaw = a.yaw, lean = a.lean, speed = a.speed; if (a.Is(Moment.Grounded)) ground = place.y;
        if (t > a.at && b.at > a.at && a.Falls == b.Falls) { float u = Mathf.Clamp01((t - a.at) / (b.at - a.at)); place = Vector3.Lerp(place, (Vector3)b.place + Net.Slide(b.Deck, decks), u); yaw = Mathf.LerpAngle(a.yaw, b.yaw, u); lean = Mathf.Lerp(a.lean, b.lean, u); speed = Mathf.Lerp(a.speed, b.speed, u); }
        else if (t > a.at && b.at <= a.at && !a.Is(Moment.Hold) && !a.Is(Moment.Toppled))
        {
            float ahead = Mathf.Min(t - a.at, Guess); place += Quaternion.Euler(0, yaw, 0) * Vector3.forward * (speed * ahead); guessed++;                                     // nothing newer yet: roll on for a moment, in the air along the curve
            if (!a.Is(Moment.Grounded) && i > 0 && a.at - p[i - 1].at is > .01f and < .2f and var h) { float g = rider.settings.gravity, rise = (((Vector3)a.place).y - ((Vector3)p[i - 1].place).y) / h - g * h / 2; place.y = Mathf.Max(Mathf.Min(ground, place.y), place.y + rise * ahead - g * ahead * ahead / 2); }
        }
        // A correction is not shown as a jump: what is wrong fades away within about a third of a second, longer after a long silence. More than 8 metres is too far for that.
        bool cut = a.Falls != last; last = a.Falls; Vector3 raw = place, should = was + pace * dt; bool off = (raw - should).magnitude > .06f + (speed + pace.magnitude) * dt * .6f;
        if (cut || frames < 3) error = pace = Vector3.zero; else if (off) { error += should - raw; if (error.sqrMagnitude > 64) error = Vector3.zero; } else if (dt > 0) pace = (raw - was) / dt;
        error = Vector3.MoveTowards(error, Vector3.zero, Mathf.Min(error.magnitude * (1 - Mathf.Exp(-dt * 8)), Mend * dt)); was = raw; place += error;
        float step = (place - transform.position).magnitude; if (!cut && step > Mathf.Max(.35f, 14 * Time.deltaTime * 1.6f)) jumps++; if (!cut && error.sqrMagnitude > .01f) wrongs++;
        bool near = (rider.cam.transform.position - place - Vector3.up * .8f).sqrMagnitude < 2.2f * 2.2f; if (near == seen) { seen = !near; foreach (var r in bits ??= GetComponentsInChildren<Renderer>(true)) if (r) r.forceRenderingOff = near; }          // never a mouse right in front of the lens
        now = a; rider.Follow(place, yaw, lean, speed, a, dt);
        while (deeds.Count > 0 && deeds[0].at <= t) { var d = deeds[0]; deeds.RemoveAt(0); rider.Say((RideEvent)d.what, d.amount); }
    }

    /// Seen from here right now.
    public bool Finished => now.Is(Moment.Finished);
}
