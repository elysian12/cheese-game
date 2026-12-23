using System;
using UnityEngine;

public enum RideEvent { Jump, Land, Critical, Recover, Topple, Fall, Respawn, Checkpoint, Finish, Bump }

/// Mouse on a cheese wheel. Rolls by itself; the player leans, brakes, sprints and jumps. Reads RideInput, never the keyboard.
[RequireComponent(typeof(CharacterController))]
public class CheeseRider : MonoBehaviour
{
    public Transform leanPivot, wheel, mouse;
    public Camera cam;
    public ParticleSystem crumbs, puff;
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
    [NonSerialized] public bool keys = true;   // show which keys to press
    [NonSerialized] public string finishText = "You made it!  Press R to ride again";
    /// What just happened and how strongly (a landing: metres a second downwards). Sound and level flow listen; the ride itself does not care.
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
    GUIStyle text;

    public bool Toppled => toppleTime >= 0;

    void Awake()
    {
        string[] args = Environment.GetCommandLineArgs();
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
        if (Array.IndexOf(Environment.GetCommandLineArgs(), "-autotest") >= 0) gameObject.AddComponent<AutoPlay>();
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
        clock += dt; sinceBump += dt;
        foreach (var m in moving) m.At(clock);
        if (moving.Length > 0) Physics.SyncTransforms();
        if (finished)
        {
            speed = Mathf.MoveTowards(speed, 0, s.coasting * dt);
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
        if (offCourse) { puff.Emit(24); Respawn(); return; }   // landed on an island instead of the course
        if (transform.position.y < (s.fallDepth > 0 ? groundY - s.fallDepth : spawnPos.y - 12)) { Respawn(); return; }

        sinceGrounded = grounded ? 0 : sinceGrounded + dt;
        sinceJump = jump ? 0 : sinceJump + dt;
        shield -= dt;
        if (grounded)
        {
            float target = input.sprint ? s.sprintSpeed : input.brake ? s.brakeSpeed : s.cruiseSpeed;
            float rate = target > speed ? (speed < s.cruiseSpeed ? s.accel : s.sprintAccel) : input.brake ? s.braking : s.coasting;
            speed = Mathf.MoveTowards(speed, target, rate * dt);
            if (floor && floor.checkpoint)
            {
                spawnRot = Quaternion.Euler(0, floor.transform.eulerAngles.y, 0);
                spawnPos = floor.transform.position - spawnRot * Vector3.forward * (floor.length / 2 - 2) + Vector3.up * (Tuning.WheelRadius + .1f);
            }
            if (floor && floor.checkpoint && floor != reached) { if (floor.index > 0 && (!reached || floor.index > reached.index)) Happened?.Invoke(RideEvent.Checkpoint, 0); reached = floor; }
            if (floor && floor.finish) { finished = true; Happened?.Invoke(RideEvent.Finish, runTime); if (s.stepRate == 0) balance = default; return; }
        }

        float grace = shield > 0 ? 99 : Mathf.Lerp(s.graceAtStart, s.graceAtFinish, lastFloor && lastDeck > 0 ? lastFloor.index / (float)lastDeck : 0);
        if (!balance.Step(s, input.steer, speed, !grounded, grace, dt)) { toppleTime = 0; tipping = false; Happened?.Invoke(RideEvent.Topple, 0); return; }
        if (!tipping && balance.State == BalanceState.Critical) { tipping = true; Happened?.Invoke(RideEvent.Critical, 0); }
        else if (tipping && Mathf.Abs(balance.Lean) < s.stableLean * .7f) { tipping = false; Happened?.Invoke(RideEvent.Recover, 0); }
        foreach (var m in moving) if (sinceBump > .7f && m is SailGate g && g.Hit(transform.position, clock) is var way && way != 0) Bump(way);
        if (s.stepRate == 0) transform.Rotate(0, balance.Lean * s.turnPerLean * dt * Mathf.Rad2Deg, 0);
        else
        {
            float turn = balance.Lean * s.turnPerLean * Mathf.Pow(s.cruiseSpeed / Mathf.Max(speed, s.brakeSpeed), s.turnFalloff) * (grounded ? 1 : s.airTurn);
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

    /// Knocked sideways by something on the course: slower, off line and leaning, but it can be saved.
    void Bump(int way)
    {
        sinceBump = 0; shove = way * 4; speed = Mathf.Min(speed, settings.brakeSpeed); balance.Rate += way * 2.2f;
        puff.Emit(14); Happened?.Invoke(RideEvent.Bump, way);
    }

    void Move(float dt)
    {
        var s = settings;
        bool was = grounded;
        float drop;
        if (grounded) drop = vy = -3;                                            // keeps the wheel on downhill ramps
        else if (s.stepRate == 0) drop = vy -= s.gravity * dt;
        else { drop = vy - s.gravity * dt / 2; vy = Mathf.Max(vy - s.gravity * dt, -s.maxFallSpeed); }   // exact, so the jump is the same at any step length
        Vector3 extra = grounded && floor && floor.slider ? floor.slider.step : Vector3.zero;   // carried along by a moving deck
        if (shove != 0) { extra += transform.right * shove * dt; shove = Mathf.Abs(shove) < .05f ? 0 : shove * Mathf.Exp(-6 * dt); }
        floor = null; shortBy = 0;
        Vector3 from = transform.position; float fell = -vy;
        grounded = (body.Move((transform.forward * speed + Vector3.up * drop) * dt + extra) & CollisionFlags.Below) != 0 && vy <= 0;
        if (!was && grounded && airTime > .06f) Happened?.Invoke(RideEvent.Land, fell);
        if (was && !grounded) vy = 0;          // rolled off an edge
        if (!was && grounded && airTime > .25f) { puff.Emit(14); balance.Rate += balance.Lean * s.landingKick; }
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
        falls++;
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

    void Pose()
    {
        leanPivot.localRotation = Quaternion.Euler(0, 0, -balance.Lean * Mathf.Rad2Deg);
        wheel.localRotation = Quaternion.Euler(wheelAngle * Mathf.Rad2Deg, 0, 0);
        float bob = Mathf.Abs(Mathf.Sin(wheelAngle * 2)) * .025f * Mathf.Min(speed / settings.cruiseSpeed, 1.5f);
        float fear = Toppled || finished ? 0 : Mathf.InverseLerp(settings.stableLean, settings.criticalLean, Mathf.Abs(balance.Lean)); // the mouse rocks harder as balance goes
        mouse.localPosition = Vector3.up * (Tuning.WheelRadius * 2 - .015f + bob);
        mouse.localRotation = Quaternion.Euler(0, 0, (balance.Lean * .6f + Mathf.Sin(runTime * 24) * .13f * fear) * Mathf.Rad2Deg); // stays upright-ish
        var trail = crumbs.emission;
        trail.rateOverTime = grounded ? speed * 1.6f : 0;
    }

    void OnGUI()
    {
        float s = Screen.height / 720f, cx = Screen.width / 2f;
        text ??= new GUIStyle(GUI.skin.box) { alignment = TextAnchor.MiddleCenter, normal = { textColor = Color.white } };
        void Line(string msg, float y, int size)
        {
            text.fontSize = (int)(size * s);
            Vector2 d = text.CalcSize(new GUIContent(msg)) + new Vector2(24, 12) * s;
            Bar(cx - d.x / 2, y, d.x, d.y, new Color(0, 0, 0, .5f));
            GUI.Label(new Rect(cx - d.x / 2, y, d.x, d.y), msg, text);
        }
        Line($"{runTime:0.0} s    Falls: {falls}", 16 * s, 20);
        if (finished) { Line(finishText, Screen.height * .4f, 34); return; }
        if (runTime < 8 && keys) Line("A / D lean and steer    W faster    S slower    Space jump    R restart", Screen.height * .18f, 20);

        // Balance bar: marker reaching either end means you topple.
        float half = 140 * s, by = Screen.height - 50 * s, t = Mathf.Clamp(balance.Lean / settings.toppleLean, -1, 1);
        Bar(cx - half - 3 * s, by - 3 * s, half * 2 + 6 * s, 20 * s, new Color(0, 0, 0, .55f));
        Bar(cx - half, by, half * 2, 14 * s, new Color(1, 1, 1, .35f));
        Bar(cx - s, by, 2 * s, 14 * s, Color.white);
        Bar(cx + t * half - 6 * s, by - 5 * s, 12 * s, 24 * s, settings.stepRate == 0 ? Color.Lerp(new Color(1, .8f, .2f), new Color(1, .15f, .1f), Mathf.Abs(t))
            : balance.State == BalanceState.Stable ? new Color(1, .8f, .2f) : balance.State == BalanceState.Unstable ? new Color(1, .5f, .1f) : new Color(1, .1f, .1f));
    }

    static void Bar(float x, float y, float w, float h, Color c)
    {
        GUI.color = c;
        GUI.DrawTexture(new Rect(x, y, w, h), Texture2D.whiteTexture);
        GUI.color = Color.white;
    }
}
