using System;
using UnityEngine;
using UnityEngine.SceneManagement;

/// Mouse on a cheese wheel. Rolls by itself; the player leans, brakes, sprints and jumps.
[RequireComponent(typeof(CharacterController))]
public class CheeseRider : MonoBehaviour
{
    public Transform leanPivot, wheel, mouse;
    public Camera cam;
    public ParticleSystem crumbs, puff;

    [NonSerialized] public float steer;
    [NonSerialized] public bool sprint, brake, jump, autopilot;
    [NonSerialized] public Balance balance;
    [NonSerialized] public Platform floor;
    [NonSerialized] public bool grounded, finished;
    [NonSerialized] public int falls;
    [NonSerialized] public float runTime, speed;

    CharacterController body;
    Vector3 spawnPos;
    Quaternion spawnRot;
    float vy, wheelAngle, camYaw, sinceGrounded = 1, sinceJump = 1, toppleTime = -1;
    float airTime;
    bool offCourse;
    GUIStyle text;

    void Start()
    {
        body = GetComponent<CharacterController>();
        spawnPos = transform.position;
        spawnRot = transform.rotation;
        camYaw = transform.eulerAngles.y;
        if (Array.IndexOf(Environment.GetCommandLineArgs(), "-autotest") >= 0) gameObject.AddComponent<AutoPlay>();
    }

    static bool Down(KeyCode a, KeyCode b) => Input.GetKey(a) || Input.GetKey(b);

    void Update()
    {
        // ponytail: keys polled directly; move to the Input System package when rebinding or gamepads are needed
        if (Input.GetKeyDown(KeyCode.R)) { SceneManager.LoadScene(0); return; }
        if (!autopilot)
        {
            steer = (Down(KeyCode.D, KeyCode.RightArrow) ? 1 : 0) - (Down(KeyCode.A, KeyCode.LeftArrow) ? 1 : 0);
            sprint = Down(KeyCode.W, KeyCode.UpArrow);
            brake = Down(KeyCode.S, KeyCode.DownArrow);
            jump = Input.GetKeyDown(KeyCode.Space);
        }
        float dt = Mathf.Min(Time.deltaTime, 1 / 30f);
        if (finished) { speed = Mathf.MoveTowards(speed, 0, Tuning.Slowdown * dt); Move(dt); Pose(dt); return; }
        runTime += dt;

        if (toppleTime >= 0)
        {
            toppleTime += dt;
            balance.Lean = Mathf.Lerp(balance.Lean, Mathf.Sign(balance.Lean) * Mathf.PI / 2, 9 * dt);
            speed = 0;
            Move(dt); Pose(dt);
            if (toppleTime > .8f) Respawn();
            return;
        }
        if (offCourse) { puff.Emit(24); Respawn(); return; }   // landed on an island instead of the course
        if (transform.position.y < spawnPos.y - 12) { Respawn(); return; }

        sinceGrounded = grounded ? 0 : sinceGrounded + dt;
        sinceJump = jump ? 0 : sinceJump + dt;
        if (grounded)
        {
            float target = sprint ? Tuning.SprintSpeed : brake ? Tuning.BrakeSpeed : Tuning.CruiseSpeed;
            speed = Mathf.MoveTowards(speed, target, (target > speed ? Tuning.Accel : Tuning.Slowdown) * dt);
            if (floor && floor.checkpoint)
            {
                spawnRot = Quaternion.Euler(0, floor.transform.eulerAngles.y, 0);
                spawnPos = floor.transform.position - spawnRot * Vector3.forward * (floor.length / 2 - 2) + Vector3.up * (Tuning.WheelRadius + .1f);
            }
            if (floor && floor.finish) { finished = true; balance = default; return; }
        }

        if (!balance.Step(steer, speed, dt)) { toppleTime = 0; return; }
        transform.Rotate(0, balance.Lean * Tuning.TurnPerLean * dt * Mathf.Rad2Deg, 0);

        // Jump is buffered, and still allowed just after leaving an edge.
        if (sinceJump < .12f && sinceGrounded < .12f)
        {
            vy = Tuning.JumpSpeed;
            grounded = false;
            sinceJump = sinceGrounded = 1;
        }
        Move(dt);
        Pose(dt);
    }

    void Move(float dt)
    {
        bool was = grounded;
        if (grounded) vy = -3;                 // keeps the wheel on downhill ramps
        else vy -= Tuning.Gravity * dt;
        floor = null;
        grounded = (body.Move((transform.forward * speed + Vector3.up * vy) * dt) & CollisionFlags.Below) != 0 && vy <= 0;
        if (was && !grounded) vy = 0;          // rolled off an edge
        if (!was && grounded && airTime > .25f) puff.Emit(14);
        airTime = grounded ? 0 : airTime + dt;
        var trail = crumbs.emission;
        trail.rateOverTime = grounded ? speed * 1.6f : 0;
    }

    void OnControllerColliderHit(ControllerColliderHit hit)
    {
        var platform = hit.collider.GetComponent<Platform>();
        if (!platform) offCourse = true;
        else if (hit.normal.y > .5f) floor = platform;
    }

    void Respawn()
    {
        falls++;
        offCourse = false;
        balance = default;
        toppleTime = -1;
        speed = vy = 0;
        sinceJump = 1;
        grounded = false;
        body.enabled = false;                  // otherwise CharacterController undoes the teleport
        transform.SetPositionAndRotation(spawnPos, spawnRot);
        body.enabled = true;
        Pose(0);
    }

    void Pose(float dt)
    {
        wheelAngle = (wheelAngle + speed / Tuning.WheelRadius * dt) % (2 * Mathf.PI); // rolls without slipping
        leanPivot.localRotation = Quaternion.Euler(0, 0, -balance.Lean * Mathf.Rad2Deg);
        wheel.localRotation = Quaternion.Euler(wheelAngle * Mathf.Rad2Deg, 0, 0);
        float bob = Mathf.Abs(Mathf.Sin(wheelAngle * 2)) * .025f * Mathf.Min(speed / Tuning.CruiseSpeed, 1.5f);
        mouse.localPosition = Vector3.up * (Tuning.WheelRadius * 2 - .015f + bob);
        mouse.localRotation = Quaternion.Euler(0, 0, balance.Lean * .6f * Mathf.Rad2Deg); // stays upright-ish
    }

    void LateUpdate()
    {
        camYaw = Mathf.LerpAngle(camYaw, transform.eulerAngles.y, 1 - Mathf.Exp(-5 * Time.deltaTime));
        Vector3 look = transform.position + Vector3.up * .9f;
        Vector3 want = look + Quaternion.Euler(18, camYaw, 0) * Vector3.back * 5.2f;
        cam.transform.position = Vector3.Lerp(cam.transform.position, want, 1 - Mathf.Exp(-12 * Time.deltaTime));
        cam.transform.rotation = Quaternion.Euler(16, camYaw, 0);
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
        if (finished) { Line("You made it!  Press R to ride again", Screen.height * .4f, 34); return; }
        if (runTime < 8) Line("A / D lean and steer    W faster    S slower    Space jump    R restart", Screen.height * .18f, 20);

        // Balance bar: marker reaching either end means you topple.
        float half = 140 * s, by = Screen.height - 50 * s, t = Mathf.Clamp(balance.Lean / Tuning.ToppleLean, -1, 1);
        Bar(cx - half - 3 * s, by - 3 * s, half * 2 + 6 * s, 20 * s, new Color(0, 0, 0, .55f));
        Bar(cx - half, by, half * 2, 14 * s, new Color(1, 1, 1, .35f));
        Bar(cx - s, by, 2 * s, 14 * s, Color.white);
        Bar(cx + t * half - 6 * s, by - 5 * s, 12 * s, 24 * s, Color.Lerp(new Color(1, .8f, .2f), new Color(1, .15f, .1f), Mathf.Abs(t)));
    }

    static void Bar(float x, float y, float w, float h, Color c)
    {
        GUI.color = c;
        GUI.DrawTexture(new Rect(x, y, w, h), Texture2D.whiteTexture);
        GUI.color = Color.white;
    }
}
