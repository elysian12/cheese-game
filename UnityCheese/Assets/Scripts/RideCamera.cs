using System;
using UnityEngine;

/// Third-person camera. It follows the wheel's position and heading only, never its roll or the mouse's lean, so the horizon stays level.
/// "-camera previous" on the command line, or the tick box, brings back the Phase 04 camera for comparison.
[RequireComponent(typeof(Camera))]
public class RideCamera : MonoBehaviour
{
    public enum Mode { Rolling, Fast, Turning, Airborne, Falling, Respawning, Finished }

    public CheeseRider rider;
    public CameraSettings settings;
    public bool previousCamera;
    [NonSerialized] public Mode mode;

    /// Critically damped, solved exactly, so the frame rate does not change the motion.
    struct Spring
    {
        public float x, v;
        public Spring(float at) { x = at; v = 0; }
        public float Step(float target, float time, float dt)
        {
            float w = 2 / Mathf.Max(time, .001f), e = Mathf.Exp(-w * dt), d = x - target, k = (v + w * d) * dt;
            v = (v - w * k) * e;
            return x = target + (d + k) * e;
        }
    }

    const float Middle = .38f;                                                   // the character's middle, above the wheel's centre
    Camera cam;
    Vector3 focus, drive;                                                        // smoothed position and velocity, on the ground plane
    Spring height, yaw, pitch, glance, turnRate, speed, distance, rise, fov, clear;                    // fov: degrees added by speed
    float heading, groundY, airTime, orbit, orbited, side, sinceCut;
    Vector3 kick, kickSpeed;                                                     // a nudge on top of everything: right, up, forward
    int falls, deck;
    Platform[] course = Array.Empty<Platform>();
    CheeseRider own; Renderer[] shown; bool hidden;                                                    // races: the player's own rider while the camera is with somebody else
    readonly RaycastHit[] hits = new RaycastHit[8];

    void Start()
    {
        own = rider;
        course = Array.FindAll(FindObjectsByType<Platform>(), p => !p.shortcut); Array.Sort(course, (a, b) => a.index.CompareTo(b.index));
        string[] args = Environment.GetCommandLineArgs();
        int at = Array.IndexOf(args, "-camera");
        if (at >= 0 && at + 1 < args.Length) previousCamera = args[at + 1] == "previous";
        if (previousCamera)
        {
            cam = GetComponent<Camera>(); yaw = new Spring(rider.transform.eulerAngles.y);
            transform.SetPositionAndRotation(rider.transform.position + new Vector3(0, 2.5f, -5), Quaternion.Euler(16, 0, 0));
        }
        else { Cut(); rider.Happened += Nudge; }
    }

    /// A few centimetres, felt more than seen. None with less motion.
    void Nudge(RideEvent what, float x)
    {
        if (!Controls.calm) kickSpeed += what switch
        {
            RideEvent.Land when x > 4 => Vector3.down * Mathf.Lerp(.5f, 1.5f, Mathf.InverseLerp(4, 12, x)), RideEvent.Bump => new Vector3(x * 1.6f, -.5f, 0),
            RideEvent.Topple => new Vector3(Mathf.Sign(rider.balance.Lean) * .9f, -.9f, 0), RideEvent.Checkpoint => Vector3.forward * 1.1f, RideEvent.Finish => Vector3.forward * 1.6f, _ => Vector3.zero
        };
    }

    void LateUpdate()
    {
        if (Race.On || rider != own) Choose();
        if (previousCamera) Previous(); else Step(Mathf.Min(Time.deltaTime, 1 / 30f));   // same longest step as the ride
    }

    /// Whose race is it to look at: the winner's once it is over, the one being watched, or the own. A cut each time: a flight across the island would take long and make some people dizzy.
    void Choose()
    {
        var to = !Race.On || Race.Settled && !RaceFeel.Over ? rider : RaceFeel.Star ? RaceFeel.Star : Race.Watched && Race.Watched.shown ? Race.Watched.shown : own; if (!to) to = own;      // between two of them, and on the way back to the room, it stays where it is
        if (to != rider) { rider.Happened -= Nudge; rider = to; if (!previousCamera) { rider.Happened += Nudge; deck = 0; Cut(); if (rider.finished) Front(); } }
        bool near = rider != own && (transform.position - own.transform.position - Vector3.up * .8f).sqrMagnitude < 2.2f * 2.2f; if (near == hidden) return;
        hidden = near; shown ??= own.GetComponentsInChildren<Renderer>(true); foreach (var r in shown) r.forceRenderingOff = near;       // like Puppet: never a mouse right in front of the lens
    }

    /// Already most of the way round to the face.
    void Front()
    {
        side = course.Length > 0 && course[^1].transform.InverseTransformPoint(rider.transform.position).x < 0 ? -1 : 1; orbit = settings.finishOrbit - 45; orbited = orbit * side;
        yaw = new Spring(heading + orbited); distance = new Spring(settings.finishDistance); rise = new Spring(settings.finishHeight); pitch = new Spring(RestPitch()); mode = Mode.Finished; Place();
    }

    /// The deck under the rider. Somebody else's rider touches nothing, so it is looked up by place.
    Platform Floor()
    {
        if (!rider.puppet) return rider.floor; if (!rider.grounded) return null;
        foreach (var d in course) { Vector3 at = d.transform.InverseTransformPoint(rider.transform.position); if (Mathf.Abs(at.x) < d.width / 2 + .3f && Mathf.Abs(at.z) < d.length / 2 + .3f && at.y > -.5f && at.y < 1.5f) return d; }
        return null;
    }

    /// Straight to the resting view behind the rider.
    public void Cut(float pullBack = 0)
    {
        var s = settings; Vector3 p = rider.transform.position;
        cam = GetComponent<Camera>();
        focus = p; drive = Vector3.zero; heading = rider.transform.eulerAngles.y; groundY = p.y; airTime = orbit = orbited = sinceCut = 0; kick = kickSpeed = Vector3.zero; falls = rider.falls;
        height = new Spring(p.y); yaw = new Spring(heading); distance = new Spring(s.distance + pullBack); rise = new Spring(s.height); fov = default;
        glance = turnRate = speed = default; clear = new Spring(1);
        pitch = new Spring(RestPitch());
        Place();
    }

    public void Step(float dt)
    {
        if (dt <= 0) return;
        var s = settings; Vector3 p = rider.transform.position;
        if (rider.falls != falls) { Cut(s.respawnPullBack); mode = Mode.Respawning; return; }     // a cut is easier on the stomach than a fast flight back
        sinceCut += dt;
        const float Swing = 4 * 2 * Mathf.PI; int bits = Mathf.CeilToInt(dt * 240 - .01f);
        for (int i = 0; i < bits; i++) { kickSpeed -= (kick * Swing + kickSpeed * .8f) * (Swing * dt / bits); kick += kickSpeed * (dt / bits); }

        // what is the rider doing?
        bool air = !rider.grounded && !rider.finished && sinceCut > .2f;
        if (!air) { if (airTime > .25f && !Controls.calm) height.v -= s.landingDip * 5.4f / s.heightTime; airTime = 0; groundY = p.y; }   // 5.4 = 2e: the spring dips by exactly landingDip
        else airTime += dt;
        bool falling = air && p.y < groundY - s.fallDepth;
        float now = rider.transform.eulerAngles.y;
        turnRate.Step(Mathf.DeltaAngle(heading, now) / dt, s.turnSmoothing, dt); heading = now;
        speed.Step(rider.speed, .3f, dt);
        float fast = Mathf.InverseLerp(rider.settings.cruiseSpeed, rider.settings.sprintSpeed, speed.x), turn = Mathf.Clamp01(Mathf.Abs(turnRate.x) / 90);
        mode = rider.finished ? Mode.Finished : falling ? Mode.Falling : air && airTime > .1f ? Mode.Airborne : sinceCut < 1 && falls > 0 ? Mode.Respawning : turn > .4f ? Mode.Turning : fast > .3f ? Mode.Fast : Mode.Rolling;

        // position: carried along at the ride's own speed, so steady riding has no lag and only changes are softened
        float follow = 1 - Mathf.Exp(-dt / s.followTime);
        drive += ((falling ? Vector3.zero : rider.transform.forward * rider.speed) - drive) * follow;
        focus += drive * dt;
        if (!falling)
        {
            Vector3 right = Quaternion.Euler(0, yaw.x, 0) * Vector3.right, off = p - focus; off.y = 0;
            focus += (off - right * Mathf.Clamp(Vector3.Dot(off, right), -s.sideDeadZone, s.sideDeadZone)) * follow;
        }
        float y = falling ? groundY - s.fallDepth : air && p.y > groundY ? Mathf.Lerp(groundY, p.y, s.jumpFollow) : p.y;
        height.Step(Past(height.x, y, s.heightDeadZone), s.heightTime, dt);

        // heading: aims where the wheel will be pointing, ignores wobble
        if (rider.finished)                                                       // round to the mouse's face, over the roomier side of the deck
        {
            if (orbit == 0) side = course.Length > 0 && course[^1].transform.InverseTransformPoint(p).x < 0 ? -1 : 1;
            orbit = Mathf.Min(orbit + s.finishOrbitSpeed * dt, s.finishOrbit);
        }
        float lead = falling ? 0 : Mathf.Clamp(turnRate.x * s.turnLead, -s.maxTurnLead, s.maxTurnLead);
        float aim = yaw.x + Mathf.DeltaAngle(yaw.x, heading) + lead;
        if (rider.finished) aim = yaw.x + orbit * side - orbited;
        float was = yaw.x;
        yaw.Step(falling ? yaw.x : Past(yaw.x, aim, rider.finished ? 0 : s.yawDeadZone), s.yawTime, dt);
        orbited = rider.finished ? orbited + yaw.x - was : 0;

        distance.Step(rider.finished ? s.finishDistance : s.distance + fast * s.fastDistance + turn * s.turnDistance + (air ? s.jumpDistance : 0), rider.finished ? 1.2f : s.zoomTime, dt);
        rise.Step(rider.finished ? s.finishHeight : s.height, 1.2f, dt);
        fov.Step(Controls.calm ? 0 : fast * s.fastFov + (Chaos.On && Chaos.TurboLeft(Chaos.Line(rider)) > 0 ? 3 : 0), s.zoomTime, dt);

        if (falling)                                                             // stay up there and watch the mouse go
        {
            Vector3 to = p - transform.position; float flat = new Vector2(to.x, to.z).magnitude;
            pitch.Step(Mathf.Min(Mathf.Atan2(-to.y, flat) * Mathf.Rad2Deg - 6, s.fallMaxPitch), s.fallTime, dt);
            glance.Step(flat > 1 ? Mathf.Clamp(Mathf.DeltaAngle(yaw.x, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg), -35, 35) : glance.x, s.fallTime, dt);
        }
        else
        {
            var floor = Floor(); float slope = floor ? Mathf.Asin(Vector3.Dot(floor.transform.forward, Vector3.up)) * Mathf.Rad2Deg * Vector3.Dot(floor.transform.forward, rider.transform.forward) : 0;
            pitch.Step(RestPitch() - slope * s.slopeTilt + (air ? s.jumpTilt : 0), s.pitchTime, dt);
            glance.Step(Mathf.Clamp(NextDeck(floor) * s.glance, -s.maxGlance, s.maxGlance) + (RaceFeel.Star == rider ? 13 : 0), s.glanceTime, dt);
        }

        // obstructions: in quickly, out gently
        Vector3 head = Pivot(), want = Eye(1) - head; float length = want.magnitude;
        float free = 1;
        for (int i = Physics.SphereCastNonAlloc(head, s.bodyRadius, want / length, hits, length, s.obstacles, QueryTriggerInteraction.Collide) - 1; i >= 0; i--)
            if (hits[i].transform != rider.transform && (!own || hits[i].transform != own.transform)) free = Mathf.Min(free, hits[i].distance / length);
        clear.Step(free, free < clear.x ? s.pullInTime : s.recoverTime, dt);
        if (clear.x > free + .03f || clear.x < free && clear.v < 0) clear = new Spring(Mathf.Min(clear.x, free + .03f));   // never inside a wall, never past the target
        Place();
    }

    /// Degrees from straight ahead to a point just inside the next deck, fading out as the rider reaches it.
    float NextDeck(Platform floor)
    {
        if (floor) deck = floor.index;
        if (rider.finished || deck + 1 >= course.Length) return 0;
        Transform next = course[deck + 1].transform; Vector3 to = next.position - next.forward * (course[deck + 1].length / 2 - 2) - focus; to.y = 0;
        return Mathf.DeltaAngle(yaw.x, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg) * Mathf.InverseLerp(2.5f, 6, to.magnitude);
    }

    Vector3 Pivot() => new(focus.x, height.x + .8f, focus.z);
    Vector3 Eye(float part) => Vector3.LerpUnclamped(Pivot(), new Vector3(focus.x, height.x + rise.x, focus.z) - Quaternion.Euler(0, yaw.x, 0) * Vector3.forward * distance.x, part);

    /// The tilt that puts the character's middle at riderScreenY, whatever the lens and distance.
    float RestPitch() => (Mathf.Atan2(rise.x - Middle, distance.x) - Mathf.Atan((1 - 2 * (rider.finished ? settings.finishScreenY : settings.riderScreenY)) * Mathf.Tan(Lens() * Mathf.Deg2Rad / 2))) * Mathf.Rad2Deg;

    /// Vertical field of view: the resting one, kept inside the sideways limits of this screen's shape, plus what speed adds.
    float Lens() => Mathf.Clamp(settings.fov, Camera.HorizontalToVerticalFieldOfView(settings.minHorizontalFov, cam.aspect), Camera.HorizontalToVerticalFieldOfView(settings.maxHorizontalFov, cam.aspect)) + fov.x;

    void Place()
    {
        cam.fieldOfView = Lens();
        Quaternion look = Quaternion.Euler(pitch.x, yaw.x + glance.x, 0); transform.SetPositionAndRotation(Eye(clear.x) + look * kick, look);
    }

    /// The target, less a dead zone around where we already are.
    static float Past(float at, float target, float dead) => at + Mathf.Sign(target - at) * Mathf.Max(0, Mathf.Abs(target - at) - dead);

    /// Phase 04, unchanged.
    void Previous()
    {
        cam.fieldOfView = 60;
        yaw.x = Mathf.LerpAngle(yaw.x, rider.transform.eulerAngles.y, 1 - Mathf.Exp(-5 * Time.deltaTime));
        Vector3 look = rider.transform.position + Vector3.up * .9f;
        Vector3 want = look + Quaternion.Euler(18, yaw.x, 0) * Vector3.back * 5.2f;
        transform.position = Vector3.Lerp(transform.position, want, 1 - Mathf.Exp(-12 * Time.deltaTime));
        transform.rotation = Quaternion.Euler(16, yaw.x, 0);
    }
}
