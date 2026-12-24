using System.Collections.Generic;
using UnityEngine;

/// Somebody else's rider on this course: the same mouse and cheese without any riding of its own. It is shown a moment late, so that there is nearly always a next position to glide to.
[DefaultExecutionOrder(-90)]
public class Puppet : MonoBehaviour
{
    [System.NonSerialized] public Link link; public CheeseRider rider;
    readonly List<Deed> deeds = new(); float delay = .1f, late, dt; int last = -1; float newest = float.MinValue; Moment now; bool seen = true; Cosmetics.Item scarf, cheese;
    /// For the measurements: how far behind it is shown, in how many frames it had to guess, jumps that were no respawn, frames with a correction of more than 10 cm under way.
    public float Delay => delay; [System.NonSerialized] public int guessed, frames, jumps; [System.NonSerialized] public int wrongs; Vector3 was, pace, error;
    public const float Guess = .25f;                                                       // seconds it rolls on when nothing arrives

    void Start() { link.Done += Note; }
    void OnDestroy() { if (link) link.Done -= Note; }
    void Note(Deed d) => deeds.Add(d);

    void Update()
    {
        if (!link || !link.Object) { Destroy(gameObject); return; }
        var p = link.past; if (link.Look(Cosmetics.Slot.Scarf) != scarf) Cosmetics.Show(rider, scarf = link.Look(Cosmetics.Slot.Scarf)); if (link.Look(Cosmetics.Slot.Cheese) != cheese) Cosmetics.Show(rider, cheese = link.Look(Cosmetics.Slot.Cheese));
        if (p.Count == 0) return; dt = Mathf.Min(Time.deltaTime, .1f);
        // How late do positions arrive? Follow the slowest of them quickly, forget it slowly.
        if (p[^1].at != newest) { newest = p[^1].at; float gap = p.Count > 1 ? Mathf.Clamp(p[^1].at - p[^2].at, 0, .12f) : .06f; late = Mathf.Clamp(Net.Clock - newest + gap + .015f, 0, .6f); }
        delay += (late - delay) * (1 - Mathf.Exp(-dt * (late > delay ? 6 : .4f)));
        float t = Net.Clock - delay; int i = p.Count - 1; while (i > 0 && p[i].at > t) i--; Moment a = p[i], b = p[Mathf.Min(i + 1, p.Count - 1)]; frames++;
        while (i > 1) { p.RemoveAt(0); i--; }
        Vector3 place; float yaw, lean, speed; bool same = a.Falls == b.Falls && a.Deck == b.Deck; Vector3 At(Moment x) => (Vector3)x.place + Net.Slide(x.Deck, Net.Clock);
        if (t > a.at && b.at > a.at && same) { float u = Mathf.Clamp01((t - a.at) / (b.at - a.at)); place = Vector3.Lerp(At(a), At(b), u); yaw = Mathf.LerpAngle(a.yaw, b.yaw, u); lean = Mathf.Lerp(a.lean, b.lean, u); speed = Mathf.Lerp(a.speed, b.speed, u); }
        else if (t > a.at && b.at > a.at && a.Falls == b.Falls) { float u = Mathf.Clamp01((t - a.at) / (b.at - a.at)); place = Vector3.Lerp(At(a), At(b), u); yaw = Mathf.LerpAngle(a.yaw, b.yaw, u); lean = a.lean; speed = a.speed; }      // onto a sliding deck or off it
        else
        {
            place = At(a); yaw = a.yaw; lean = a.lean; speed = a.speed; float ahead = Mathf.Clamp(t - a.at, 0, Guess);
            if (ahead > 0 && b.at <= a.at && !a.Is(Moment.Hold) && !a.Is(Moment.Toppled)) { place += Quaternion.Euler(0, yaw, 0) * Vector3.forward * (speed * ahead); guessed++; }        // nothing newer yet: roll on for a moment
        }
        // A correction is not shown as a jump: what is wrong fades away within about a third of a second.
        bool cut = a.Falls != last; last = a.Falls; Vector3 raw = place, should = was + pace * dt; float miss = (raw - should).magnitude; bool off = miss > .06f + (speed + pace.magnitude) * dt * .6f; if (cut || frames < 3) error = pace = Vector3.zero; else if (off && miss < 8) error += should - raw; else if (dt > 0) pace = (raw - was) / dt; error *= Mathf.Exp(-dt * 8); was = raw; place += error;
        float step = (place - transform.position).magnitude; if (!cut && step > Mathf.Max(.35f, 14 * Time.deltaTime * 1.6f)) jumps++; if (!cut && error.sqrMagnitude > .01f) wrongs++;
        bool near = (rider.cam.transform.position - place - Vector3.up * .8f).sqrMagnitude < 2.2f * 2.2f; if (near == seen) { seen = !near; foreach (var r in GetComponentsInChildren<Renderer>(true)) r.forceRenderingOff = near; }          // never a mouse right in front of the lens
        now = a; rider.Follow(place, yaw, lean, speed, a, dt);
        while (deeds.Count > 0 && deeds[0].at <= t) { var d = deeds[0]; deeds.RemoveAt(0); rider.Say((RideEvent)d.what, d.amount); }
    }

    /// Seen from here right now.
    public bool Finished => now.Is(Moment.Finished);
}
