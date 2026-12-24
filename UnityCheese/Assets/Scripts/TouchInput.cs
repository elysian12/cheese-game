using System;
using UnityEngine;

/// One finger as the controls see it. Pixels, from the bottom left.
public struct Finger { public int id; public Vector2 at; public TouchPhase phase; }

/// Where everything is for one screen. Sizes follow the hand, not the pixels: about 15 mm across, whatever the screen.
public struct TouchLayout
{
    public Rect area; public float u;                      // u: about a tenth of a millimetre
    public Vector2 steerL, steerR, stick, jump, go, brake, pause, power;
    public float small, big, reach, powerR;                // radii of the drawn buttons; how far the stick goes; radius of the power button

    public static TouchLayout For(Rect safe, float dpi, Scheme scheme, bool left)
    {
        float u = safe.height / 720; if (dpi > 80) u = Mathf.Min(u, dpi / 25.4f * .11f);      // a tablet's buttons do not grow with it
        var l = new TouchLayout { area = safe, u = u, small = 68 * u, big = 86 * u, reach = 90 * u };
        Vector2 P(float x, float y) => new((x < 0) ^ left ? safe.xMax - Mathf.Abs(x) * u : safe.xMin + Mathf.Abs(x) * u, safe.yMin + y * u);     // minus: from the side of the jumping hand
        l.steerL = P(104, 112); l.steerR = P(256, 112); if (left) (l.steerL, l.steerR) = (l.steerR, l.steerL);
        l.stick = P(180, 170); l.jump = P(-122, 122); l.go = P(-122, 304); l.brake = P(-304, 104);
        if (scheme == Scheme.Tilt) { l.go = P(118, 280); l.brake = P(118, 110); }              // the steering hand is free, so it gets the pedals
        l.power = scheme == Scheme.Buttons ? P(-290, 270) : P(-270, 250); l.powerR = Mathf.Clamp(dpi > 80 ? dpi / 25.4f * 4.6f : 0, l.small, 80 * u);      // above and inside of JUMP, off the way of a thumb rolling between the others
        l.pause = new Vector2(safe.xMax - 54 * u, safe.yMax - 54 * u);
        return l;
    }
}

/// Fingers and tilt to RideInput, joined with whatever the keyboard says. The physics never sees a finger.
/// On a phone, or on a computer with "-touch buttons|stick|tilt" (the mouse is then one finger).
[DefaultExecutionOrder(-99)]
public class TouchInput : MonoBehaviour
{
    public static bool Shown { get; private set; }
    public static TouchInput It { get; private set; }

    enum Job { Steer, Stick, Pedal, Power }
    enum Pedal { None, Jump, Go, Brake }
    struct Held { public int id; public Job job; public Vector2 from, at; public Pedal on, speed; }

    const float Again = .08f, Linger = .22f;               // seconds a tap keeps asking for a jump on top of the ride's own buffer; seconds a sprint outlives its button, enough to move the thumb to JUMP
    readonly Held[] held = new Held[10]; int count;
    readonly Finger[] now = new Finger[10];
    float jumpLeft, goLeft, roll, silent; bool rolled;
    CheeseRider rider;
    [NonSerialized] public TouchLayout at;
    [NonSerialized] public RideInput mine;                 // what the fingers want
    [NonSerialized] public Vector2 knob, ring; [NonSerialized] public bool stickHeld;
    [NonSerialized] public bool noTilt;                    // asked for tilt, but there is no working sensor
    [NonSerialized] public bool Fed;                       // tests move the fingers themselves, and want to see them
    [NonSerialized] public bool powers;                    // tests: the power button works without a race
    [NonSerialized] public int pressed;                    // how often the power button was pressed
    public bool Powering { get; private set; }             // a finger is on it
    public Scheme Active => Controls.scheme == Scheme.Tilt && noTilt ? Scheme.Buttons : Controls.scheme;
    public bool Left { get; private set; } public bool Right { get; private set; } public bool Jumping { get; private set; }      // which buttons are down, for the picture
    public float Roll => roll;                             // degrees, + is right

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Boot()
    {
        string[] a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, "-touch");
        Shown = Application.isMobilePlatform || i >= 0;
        if (i >= 0 && i + 1 < a.Length && Enum.TryParse(a[i + 1], true, out Scheme s)) Controls.scheme = s;
        Input.multiTouchEnabled = true;
        if (Application.isMobilePlatform) { Screen.sleepTimeout = SleepTimeout.NeverSleep; }      // tilting touches nothing: the screen would go dark
    }

    void Awake()
    {
        It = this; rider = GetComponent<CheeseRider>();
        if (!Shown) { enabled = false; return; }
        noTilt = Application.isMobilePlatform && !SystemInfo.supportsAccelerometer;
        rider.Happened += Ridden; Place(); gameObject.AddComponent<Haptics>();
    }
    void OnDestroy() { if (It == this) It = null; }

    void Ridden(RideEvent e, float x) { if (e is RideEvent.Jump or RideEvent.Topple or RideEvent.Respawn or RideEvent.Finish) jumpLeft = 0; }

    public void Place() => at = TouchLayout.For(SafeArea.Now, Application.isMobilePlatform ? Screen.dpi : 0, Active, Controls.left);

    /// Lets go of everything. Fingers still on the glass count again only after they have been lifted.
    public void Release() { count = 0; jumpLeft = goLeft = 0; stickHeld = Left = Right = Jumping = Powering = false; mine = default; }

    void OnApplicationPause(bool paused) => Release();
    void OnApplicationFocus(bool focus) { if (!focus) Release(); }

    /// The way the phone is held now becomes straight ahead.
    public void Calibrate() { if (!Tilted(Input.acceleration, out float r)) return; Controls.neutral = Mathf.Clamp(r, -40, 40); Controls.calibrated = true; Controls.Save(); rolled = false; }

    static bool Tilted(Vector3 g, out float degrees) { float m = g.magnitude; degrees = m > .1f ? Mathf.Asin(Mathf.Clamp(g.x / m, -1, 1)) * Mathf.Rad2Deg : 0; return m > .1f; }     // the same at any angle between flat and upright

    void Update()
    {
        Place(); if (Fed) return; int n = 0;
        for (int i = 0; i < Input.touchCount && n < now.Length; i++) { var t = Input.GetTouch(i); now[n++] = new Finger { id = t.fingerId, at = t.position, phase = t.phase }; }
        if (n == 0 && !Application.isMobilePlatform && (Input.GetMouseButton(0) || Input.GetMouseButtonUp(0))) now[n++] = new Finger { id = 99, at = Input.mousePosition, phase = Input.GetMouseButtonDown(0) ? TouchPhase.Began : Input.GetMouseButtonUp(0) ? TouchPhase.Ended : TouchPhase.Moved };
        Vector3 g = Input.acceleration;
        if (Application.isMobilePlatform && Controls.scheme == Scheme.Tilt) { silent = g.sqrMagnitude > .01f ? 0 : silent + Time.unscaledDeltaTime; noTilt = !SystemInfo.supportsAccelerometer || silent > 1.5f; }
        if (Controls.scheme == Scheme.Tilt && !Controls.calibrated && !noTilt) Calibrate();
        Step(now, n, g, Mathf.Min(Time.unscaledDeltaTime, .1f));
        if (LevelFlow.Paused) { Release(); return; }
        if (rider.hold) jumpLeft = 0;
        if (rider.autopilot) return;
        rider.input.steer = Mathf.Clamp(rider.input.steer + mine.steer, -1, 1);
        rider.input.brake |= mine.brake; rider.input.jump |= mine.jump; rider.input.sprint |= mine.sprint && !rider.input.brake;
    }

    /// Everything that happened to the fingers since the last frame, turned into what the player wants. Tests call it directly.
    public void Step(Finger[] f, int n, Vector3 gravity, float dt)
    {
        jumpLeft -= dt; goLeft -= dt;
        for (int h = count - 1; h >= 0; h--)                                    // a finger that vanished without a word is up as well
        {
            int k = -1; for (int i = 0; i < n; i++) if (f[i].id == held[h].id && f[i].phase != TouchPhase.Began) k = i;
            if (k >= 0 && f[k].phase == TouchPhase.Canceled) { jumpLeft = goLeft = 0; }                // the system took the touch: not a tap
            if (k < 0 || f[k].phase is TouchPhase.Ended or TouchPhase.Canceled) held[h] = held[--count]; else Move(ref held[h], f[k].at);
        }
        for (int i = 0; i < n; i++) if (f[i].phase == TouchPhase.Began && count < held.Length) Begin(f[i]);

        float steer = 0; bool go = false, brake = false; stickHeld = Left = Right = Powering = false; Jumping = jumpLeft > 0;
        for (int h = 0; h < count; h++)
        {
            ref var x = ref held[h];
            if (x.job == Job.Steer) { bool right = x.at.x > (at.steerL.x + at.steerR.x) / 2; Right |= right; Left |= !right; steer += (right ? 1 : -1) * Mathf.Min(1, Controls.sense[0]); }
            if (x.job == Job.Stick)
            {
                Vector2 v = (x.at - x.from) / at.reach; stickHeld = true; ring = x.from; knob = x.at;
                steer += Controls.Shape(v.x, Controls.sense[1]); go |= v.y > .6f; brake |= v.y < -.6f;
            }
            Powering |= x.job == Job.Power;
            if (x.job == Job.Pedal) { Jumping |= x.on == Pedal.Jump; go |= x.speed == Pedal.Go; brake |= x.speed == Pedal.Brake; if (x.speed == Pedal.Go) goLeft = Linger; }
        }
        if (Active == Scheme.Tilt && Tilted(gravity, out float r))
        {
            r -= Controls.neutral; roll = rolled ? Mathf.Lerp(r, roll, Mathf.Exp(-dt / .045f)) : r; rolled = true;     // takes the shake out, the same at every frame rate
            steer += Controls.Shape(roll / 20, Controls.sense[2]);
        }
        mine = new RideInput { steer = Mathf.Clamp(steer, -1, 1), brake = brake, sprint = !brake && (go || goLeft > 0), jump = jumpLeft > 0 };
    }

    static bool In(Vector2 p, Vector2 c, float r) => (p - c).sqrMagnitude < r * r;

    Pedal Under(Vector2 p, float slack)
    {
        float j = (p - at.jump).magnitude - at.big, g = (p - at.go).magnitude - at.small, b = (p - at.brake).magnitude - at.small, best = Mathf.Min(j, Mathf.Min(g, b));
        return best > slack * at.u ? Pedal.None : best == j ? Pedal.Jump : best == g ? Pedal.Go : Pedal.Brake;
    }

    /// On the power button, and nearer to it than to any other.
    bool OnPower(Vector2 p)
    {
        if (!(Chaos.On || powers) || LevelFlow.Paused || rider && rider.finished) return false; float d = (p - at.power).magnitude - at.powerR, other = (p - at.jump).magnitude - at.big;
        if (Active != Scheme.Stick) other = Mathf.Min(other, Mathf.Min((p - at.go).magnitude, (p - at.brake).magnitude) - at.small); return d < other && d <= 40 * at.u;
    }

    void Begin(Finger f)
    {
        var x = new Held { id = f.id, from = f.at, at = f.at };
        if (In(f.at, at.pause, 62 * at.u)) { LevelFlow.Pause(); return; }
        if (OnPower(f.at)) { x.job = Job.Power; held[count++] = x; pressed++; PowerHud.Press(); return; }        // only where a finger comes down; until it is lifted it does nothing else
        bool stick = Active == Scheme.Stick, steers = Active != Scheme.Tilt; float mid = at.area.center.x; bool mySide = (f.at.x < mid) ^ Controls.left;
        x.on = stick ? In(f.at, at.jump, at.big + 40 * at.u) ? Pedal.Jump : Pedal.None : Under(f.at, 40);        // 4 mm of forgiveness around every button
        if (x.on != Pedal.None && !(steers && mySide)) { x.job = Job.Pedal; x.speed = x.on == Pedal.Jump ? Pedal.None : x.on; if (x.on == Pedal.Jump) jumpLeft = Again; }
        else if (steers && mySide && f.at.y < at.area.yMin + Mathf.Max(430 * at.u, at.area.height * .5f) && Free(stick ? Job.Stick : Job.Steer))
        {
            x.job = stick ? Job.Stick : Job.Steer;
            if (!stick && Mathf.Min((f.at - at.steerL).magnitude, (f.at - at.steerR).magnitude) > at.small + 90 * at.u) return;      // a palm or a stray thumb
        }
        else return;
        held[count++] = x;
    }

    bool Free(Job job) { if (job != Job.Stick) return true; for (int h = 0; h < count; h++) if (held[h].job == job) return false; return true; }

    void Move(ref Held x, Vector2 p)
    {
        x.at = p;
        if (x.job == Job.Stick) { Vector2 v = p - x.from; float m = v.magnitude; if (m > at.reach) x.from = p - v * (at.reach / m); }      // the ring follows, so turning back works at once
        if (x.job != Job.Pedal || Active == Scheme.Stick) return;
        var on = Under(p, 6); if (on == x.on || on == Pedal.None) return;
        x.on = on; if (on == Pedal.Jump) jumpLeft = Again; else x.speed = on;                 // the thumb rolls from GO onto JUMP and keeps the sprint
    }
}
