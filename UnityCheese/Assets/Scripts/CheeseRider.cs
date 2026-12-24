using System;
using UnityEngine;

public enum RideEvent { Jump, Land, Critical, Recover, Topple, Fall, Respawn, Checkpoint, Finish, Bump }

/// Mouse on a cheese wheel. Rolls by itself; the player leans, brakes, sprints and jumps. Reads RideInput, never the keyboard.
[RequireComponent(typeof(CharacterController))]
public class CheeseRider : MonoBehaviour
{
    public Transform leanPivot, wheel;
    public Camera cam;
    [Tooltip("How it rides now")] public RideSettings settings;
    [Tooltip("Can be picked with -preset <name> on the command line")] public RideSettings[] presets;

    [NonSerialized] public RideInput input;
    [NonSerialized] public bool autopilot;     // a bot fills in the input
    [NonSerialized] public Balance balance;
    [NonSerialized] public Platform floor;
    [NonSerialized] public bool grounded, finished;
    [NonSerialized] public int falls;
    [NonSerialized] public float runTime, speed;
    [NonSerialized] public bool hold;          // waiting for the countdown
    [NonSerialized] public float clock;        // drives everything that moves; goes on through falls
    [NonSerialized] public float slip;         // rides together: how much faster the clock runs than the ride, to stay with the others
    [NonSerialized] public bool fair, puppet;  // fair: no help however often one falls. puppet: somebody else's rider, moved by Puppet.cs
    /// Cheese Chaos: times the speed on the ground (in the air never more than a normal sprint, so no jump gets longer), and the share of grip on something slippery. 1 everywhere else, and then every number is the same as without.
    [NonSerialized] public float turbo = 1, grip = 1;
    /// How much of what turbo adds is left before and in a bend, 0 to 1 (PowerReferee.Ease). Means nothing without turbo.
    [NonSerialized] public float ease = 1;
    /// What just happened and how strongly (a landing: metres a second downwards). Sound, animation, effects and level flow listen; the ride itself does not care.
    public event Action<RideEvent, float> Happened;

    CharacterController body;
    Platform lastFloor;
    Vector3 spawnPos;
    Quaternion spawnRot;
    float vy, wheelAngle, turnRate, sinceGrounded = 1, sinceJump = 1, toppleTime = -1, shield;
    float airTime, groundY, shortBy;
    int lastDeck;
    bool offCourse, scrambled, lost, tipping;
    Platform reached;                          // last checkpoint
    Moving[] moving = Array.Empty<Moving>();
    float shove, sinceBump = 9;
    int stuck;                                 // falls since the last new checkpoint

    /// 0 to 1: how much the wheel is helped because the player keeps falling at the same place.
    public float Help => settings.helpAfter > 0 && !fair ? Mathf.Clamp01((stuck - settings.helpAfter + 1) / 3f) : 0;
    public bool Toppled => toppleTime >= 0;
    public float WheelAngle => wheelAngle;

    void Awake()
    {
        string[] args = Dev.Args;
        int at = Array.IndexOf(args, "-preset");
        if (at < 0 || at + 1 >= args.Length) return;
        settings = Array.Find(presets, p => p.name.Equals("Ride_" + args[at + 1], StringComparison.OrdinalIgnoreCase)) ?? settings;
    }

    void Start()
    {
        body = GetComponent<CharacterController>();
        spawnPos = transform.position;
        spawnRot = transform.rotation;
        groundY = spawnPos.y;
        foreach (var p in FindObjectsByType<Platform>()) lastDeck = Mathf.Max(lastDeck, p.index);
        moving = FindObjectsByType<Moving>();
#if CHEESE_TESTS || UNITY_EDITOR || UNITY_STANDALONE
        if (Array.IndexOf(Dev.Args, "-autotest") >= 0) gameObject.AddComponent<AutoPlay>();
#endif
    }

    void Update()
    {
        if (!hold) Advance(Mathf.Min(Time.deltaTime, 1 / 30f));
        Pose();
    }

    /// One drawn frame of riding, cut into equal steps no longer than 1 / stepRate, so 30, 60 and 120 frames a second ride the same.
    public void Advance(float dt)
    {
        int steps = settings.stepRate > 0 ? Mathf.Max(1, Mathf.CeilToInt(dt * settings.stepRate - .01f)) : 1;
        for (int i = 0; i < steps; i++) Tick(dt / steps, input.jump && i == 0);
    }

    void Tick(float dt, bool jump)
    {
        var s = settings;
        clock += dt + slip * dt; sinceBump += dt;
        foreach (var m in moving) m.At(clock);
        if (moving.Length > 0) Physics.SyncTransforms();
        if (finished)
        {
            speed = Mathf.MoveTowards(speed, 0, s.coasting * (speed > s.sprintSpeed ? 4 : 1) * dt);               // out of a Turbo Roll: it still comes to rest on the deck
            if (grounded && !Physics.Raycast(transform.position + transform.forward * .9f + Vector3.up * .5f, Vector3.down, 2.5f, ~0, QueryTriggerInteraction.Ignore)) speed = 0;      // finished at an angle: stop at the edge of the deck, not beyond it
            balance.Lean *= Mathf.Exp(-6 * dt);
            Move(dt); return;
        }
        runTime += dt;

        if (toppleTime >= 0)
        {
            toppleTime += dt;
            balance.Lean = Mathf.Lerp(balance.Lean, Mathf.Sign(balance.Lean) * Mathf.PI / 2, 9 * dt);
            speed = 0;
            Move(dt);
            if (toppleTime > s.toppleTime) Respawn();
            return;
        }
        if (!lost && !grounded && transform.position.y < groundY - 2.5f) { lost = true; Happened?.Invoke(RideEvent.Fall, 0); }
        if (offCourse) { Respawn(); return; }   // landed on an island instead of the course
        if (transform.position.y < (s.fallDepth > 0 ? groundY - s.fallDepth : spawnPos.y - 12)) { Respawn(); return; }

        sinceGrounded = grounded ? 0 : sinceGrounded + dt;
        sinceJump = jump ? 0 : sinceJump + dt;
        shield -= dt;
        if (grounded)
        {
            float target = input.sprint ? s.sprintSpeed : input.brake ? s.brakeSpeed : s.cruiseSpeed;
            float rate = target > speed ? (speed < s.cruiseSpeed ? s.accel : s.sprintAccel) : input.brake ? s.braking : s.coasting;
            if (turbo > 1 && !input.brake) { target *= 1 + (turbo - 1) * ease; rate = target > speed ? Mathf.Lerp(rate, s.accel, ease) : rate; }
            speed = Mathf.MoveTowards(speed, target, rate * grip * dt);
            if (floor && floor.checkpoint)
            {
                spawnRot = Quaternion.Euler(0, floor.transform.eulerAngles.y, 0);
                spawnPos = floor.transform.position - spawnRot * Vector3.forward * (floor.length / 2 - 2) + Vector3.up * (Tuning.WheelRadius + .1f);
            }
            if (floor && floor.checkpoint && floor != reached) { if (floor.index > 0 && (!reached || floor.index > reached.index)) { stuck = 0; Happened?.Invoke(RideEvent.Checkpoint, 0); } reached = floor; }
            if (floor && floor.finish) { finished = true; Happened?.Invoke(RideEvent.Finish, runTime); if (s.stepRate == 0) balance = default; return; }
        }

        float grace = shield > 0 ? 99 : Mathf.Lerp(s.graceAtStart, s.graceAtFinish, lastFloor && lastDeck > 0 ? lastFloor.index / (float)lastDeck : 0);
        if (!balance.Step(s, input.steer, speed, !grounded, grace, dt, Help)) { toppleTime = 0; tipping = false; Happened?.Invoke(RideEvent.Topple, 0); return; }
        if (!tipping && balance.State == BalanceState.Critical) { tipping = true; Happened?.Invoke(RideEvent.Critical, 0); }
        else if (tipping && Mathf.Abs(balance.Lean) < s.stableLean * .7f) { tipping = false; Happened?.Invoke(RideEvent.Recover, 0); }
        foreach (var m in moving) if (sinceBump > .7f && m is SailGate g && g.Hit(transform.position, clock) is var way && way != 0) Bump(way);
        if (s.stepRate == 0) transform.Rotate(0, balance.Lean * s.turnPerLean * dt * Mathf.Rad2Deg, 0);
        else
        {
            float turn = balance.Lean * s.turnPerLean * Mathf.Pow(s.cruiseSpeed / Mathf.Max(speed, s.brakeSpeed), s.turnFalloff) * (grounded ? 1 : s.airTurn);
            turn = Soften(turn) * (grounded ? grip : 1);
            turnRate = s.turnLag > 0 ? Mathf.Lerp(turn, turnRate, Mathf.Exp(-dt / s.turnLag)) : turn;
            transform.Rotate(0, turnRate * dt * Mathf.Rad2Deg, 0);
        }

        // Jump is buffered, and still allowed just after leaving an edge. Both clocks run out on take-off, so there is no second jump.
        if (sinceJump < s.jumpBuffer && sinceGrounded < s.coyoteTime)
        {
            vy = s.jumpSpeed;
            grounded = false;
            sinceJump = sinceGrounded = 1;
            Happened?.Invoke(RideEvent.Jump, speed);
        }
        Move(dt);
    }

    /// Help for whoever is stuck: a turn that leads off the edge gets weaker, when there is ground on the other side ahead. It only ever takes away, so it cannot overshoot or steer by itself.
    float Soften(float turn)
    {
        if (!grounded || Help <= 0) return turn;
        Vector3 to = transform.position + transform.forward * (speed * .4f) + Vector3.up * .5f, side = transform.right * .7f;
        bool Ground(Vector3 p) => Physics.Raycast(p, Vector3.down, 2.5f, ~0, QueryTriggerInteraction.Ignore);
        bool left = Ground(to - side), right = Ground(to + side); return left != right && turn > 0 != right ? turn * (1 - Help * settings.helpSteer) : turn;
    }

    /// Knocked sideways by something on the course: slower, off line and leaning, but it can be saved.
    void Bump(int way)
    {
        sinceBump = 0; shove = way * 4; speed = Mathf.Min(speed, settings.brakeSpeed); balance.Rate += way * 2.2f;
        Happened?.Invoke(RideEvent.Bump, way);
    }

    /// A gust from the side: leans the wheel and pushes it a little. Never further than can still be steered back. share: how much of it, 0 to 1.
    public void Blow(float push, float share = 1)
    {
        if (finished || Toppled || !grounded) return; push *= share; balance.Rate = Mathf.Clamp(balance.Rate + push, -Mathf.Max(Mathf.Abs(push), Mathf.Abs(balance.Rate)), Mathf.Max(Mathf.Abs(push), Mathf.Abs(balance.Rate))); shove = Mathf.Sign(push) * 1.5f * share;
    }

    void Move(float dt)
    {
        var s = settings;
        bool was = grounded;
        float drop;
        if (grounded) drop = vy = -3;                                            // keeps the wheel on downhill ramps
        else if (s.stepRate == 0) drop = vy -= s.gravity * dt;
        else { drop = vy - s.gravity * dt / 2; vy = Mathf.Max(vy - s.gravity * dt, -s.maxFallSpeed); }   // exact, so the jump is the same at any step length
        if (!grounded && speed > s.sprintSpeed) speed = s.sprintSpeed;                 // only Turbo Roll gets above it, also just after its end
        Vector3 extra = grounded && floor && floor.slider ? floor.slider.step : Vector3.zero;   // carried along by a moving deck
        if (shove != 0) { extra += transform.right * shove * dt; shove = Mathf.Abs(shove) < .05f ? 0 : shove * Mathf.Exp(-6 * dt); }
        floor = null; shortBy = 0;
        Vector3 from = transform.position; float fell = -vy;
        grounded = (body.Move((transform.forward * speed + Vector3.up * drop) * dt + extra) & CollisionFlags.Below) != 0 && vy <= 0;
        if (!was && grounded && airTime > .06f) Happened?.Invoke(RideEvent.Land, fell);
        if (was && !grounded) vy = 0;          // rolled off an edge
        if (!was && grounded && airTime > .25f) balance.Rate += balance.Lean * s.landingKick;
        if (grounded) { groundY = transform.position.y; if (floor) lastFloor = floor; }
        bool blocked = shortBy > 0 && Vector3.Dot(transform.position - from, transform.forward) < speed * dt * .5f;
        if (blocked && (grounded || !scrambled))                                  // caught the edge just short of the top: hop over it instead of hanging there
        {
            vy = Mathf.Sqrt(2 * s.gravity * (shortBy + .05f)); scrambled = true; grounded = false;
        }
        else if (grounded) scrambled = false;
        airTime = grounded ? 0 : airTime + dt;
        wheelAngle = (wheelAngle + speed / Tuning.WheelRadius * dt) % (2 * Mathf.PI); // rolls without slipping
    }

    void OnControllerColliderHit(ControllerColliderHit hit)
    {
        var platform = hit.collider.GetComponent<Platform>();
        if (!platform) { offCourse = true; return; }
        if (hit.normal.y > .5f) floor = platform;
        if (vy > 0 || Vector3.Dot(hit.normal, transform.forward) > -.05f) return;
        float under = Tuning.WheelRadius - platform.transform.InverseTransformPoint(transform.position).y;
        if (under > 0 && under < settings.edgeHelp) shortBy = under;
    }

    void Respawn()
    {
        falls++; stuck++;
        offCourse = scrambled = lost = tipping = false; shove = 0;
        balance = default;
        toppleTime = -1;
        speed = vy = turnRate = 0;
        sinceJump = sinceGrounded = 1;
        shield = settings.respawnShield;
        grounded = false;
        body.enabled = false;                  // otherwise CharacterController undoes the teleport
        transform.SetPositionAndRotation(spawnPos, spawnRot);
        body.enabled = true;
        groundY = spawnPos.y;
        Happened?.Invoke(RideEvent.Respawn, 0);
    }

    /// Another place on the start deck, for rides together.
    public void Place(Vector3 aside)
    {
        body = GetComponent<CharacterController>(); body.enabled = false; transform.position += transform.rotation * aside; body.enabled = true; spawnPos = transform.position; spawnRot = transform.rotation;
    }

    /// Somebody else's rider: set to what its own game reports.
    public void Follow(Vector3 place, float yaw, float lean, float pace, in Moment p, float dt)
    {
        transform.SetPositionAndRotation(place, Quaternion.Euler(0, yaw, 0)); balance.Rate = dt > 0 ? Mathf.Lerp(balance.Rate, (lean - balance.Lean) / dt, .3f) : 0; balance.Lean = lean; float tilt = Mathf.Abs(lean); balance.State = tilt < settings.stableLean ? BalanceState.Stable : tilt < settings.criticalLean ? BalanceState.Unstable : BalanceState.Critical;
        speed = pace; grounded = p.Is(Moment.Grounded); finished = p.Is(Moment.Finished); hold = p.Is(Moment.Hold); toppleTime = p.Is(Moment.Toppled) ? 0 : -1; falls = p.Falls; input = new RideInput { sprint = p.Is(Moment.Sprint), brake = p.Is(Moment.Brake) };
        wheelAngle = (wheelAngle + pace / Tuning.WheelRadius * dt) % (2 * Mathf.PI); Pose();
    }
    public void Say(RideEvent what, float amount) => Happened?.Invoke(what, amount);

    /// The wheel only: MouseAnimator moves the mouse, Effects makes the crumbs.
    void Pose()
    {
        leanPivot.localRotation = Quaternion.Euler(0, 0, -balance.Lean * Mathf.Rad2Deg);
        wheel.localRotation = Quaternion.Euler(wheelAngle * Mathf.Rad2Deg, 0, 0);
    }
}
