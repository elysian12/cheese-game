using System;
using UnityEngine;

/// One finger as the controls see it. Pixels, from the bottom left.
public struct Finger { public int id; public Vector2 at; public TouchPhase phase; }

/// Where everything is for one screen. Sizes follow the hand, not the pixels: about 15 mm across, whatever the screen.
public struct TouchLayout
{
    public Rect area; public float u;                      // u: about a tenth of a millimetre
    public Vector2 steerL, steerR, stick, jump, go, brake, pause;
    public float small, big, reach;                        // radii of the drawn buttons; how far the stick goes

    public static TouchLayout For(Rect safe, float dpi, Scheme scheme, bool left)
    {
        float u = safe.height / 720; if (dpi > 80) u = Mathf.Min(u, dpi / 25.4f * .11f);      // a tablet's buttons do not grow with it
        var l = new TouchLayout { area = safe, u = u, small = 68 * u, big = 86 * u, reach = 90 * u };
        Vector2 P(float x, float y) => new((x < 0) ^ left ? safe.xMax - Mathf.Abs(x) * u : safe.xMin + Mathf.Abs(x) * u, safe.yMin + y * u);     // minus: from the side of the jumping hand
        l.steerL = P(104, 112); l.steerR = P(256, 112); if (left) (l.steerL, l.steerR) = (l.steerR, l.steerL);
        l.stick = P(180, 170); l.jump = P(-122, 122); l.go = P(-122, 304); l.brake = P(-304, 104);
        if (scheme == Scheme.Tilt) { l.go = P(118, 280); l.brake = P(118, 110); }              // the steering hand is free, so it gets the pedals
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

    enum Job { Steer, Stick, Pedal, Pause }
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
    public Scheme Active => Controls.scheme == Scheme.Tilt && noTilt ? Scheme.Buttons : Controls.scheme;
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
        rider.Happened += Ridden; Place(); gameObject.AddComponent<Haptics>(); gameObject.AddComponent<Coach>();
    }
    void OnDestroy() { if (It == this) It = null; }

    void Ridden(RideEvent e, float x) { if (e is RideEvent.Jump or RideEvent.Topple or RideEvent.Respawn or RideEvent.Finish) jumpLeft = 0; }

    public void Place() => at = TouchLayout.For(Screen.safeArea, Application.isMobilePlatform ? Screen.dpi : 0, Active, Controls.left);

    /// Lets go of everything. Fingers still on the glass count again only after they have been lifted.
    public void Release() { count = 0; jumpLeft = goLeft = 0; stickHeld = false; mine = default; }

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

        float steer = 0; bool go = false, brake = false; stickHeld = false;
        for (int h = 0; h < count; h++)
        {
            ref var x = ref held[h];
            if (x.job == Job.Steer) steer += (x.at.x > (at.steerL.x + at.steerR.x) / 2 ? 1 : -1) * Mathf.Min(1, Controls.sense[0]);
            if (x.job == Job.Stick)
            {
                Vector2 v = (x.at - x.from) / at.reach; stickHeld = true; ring = x.from; knob = x.at;
                steer += Controls.Shape(v.x, Controls.sense[1]); go |= v.y > .6f; brake |= v.y < -.6f;
            }
            if (x.job == Job.Pedal) { go |= x.speed == Pedal.Go; brake |= x.speed == Pedal.Brake; if (x.speed == Pedal.Go) goLeft = Linger; }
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

    void Begin(Finger f)
    {
        var x = new Held { id = f.id, from = f.at, at = f.at };
        if (In(f.at, at.pause, 62 * at.u)) { LevelFlow.Pause(); return; }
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

    /// A finger came down inside this part of the screen (pixels from the top left, as OnGUI draws).
    public static bool Tapped(Rect r)
    {
        for (int i = 0; i < Input.touchCount; i++) { var t = Input.GetTouch(i); if (t.phase == TouchPhase.Began && r.Contains(new Vector2(t.position.x, Screen.height - t.position.y))) return true; }
        return Input.touchCount == 0 && Input.GetMouseButtonDown(0) && r.Contains(new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y));
    }

    // ---------- drawing. ponytail: OnGUI like the rest of the prototype's screen; goes when the real interface comes ----------
    static Texture2D disc, circle, chevron, arrow, twice, bars; GUIStyle word;

    static Texture2D Paint(Func<Vector2, float> distance)
    {
        const int N = 128; var t = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave }; var c = new Color32[N * N];
        for (int i = 0; i < c.Length; i++) c[i] = new Color32(255, 255, 255, (byte)(255 * Mathf.Clamp01(.5f - distance(new Vector2((i % N + .5f) / N * 2 - 1, (i / N + .5f) / N * 2 - 1)) * N / 2)));
        t.SetPixels32(c); t.Apply(false, true); return t;
    }
    static float Line(Vector2 p, float ax, float ay, float bx, float by) { Vector2 a = new(ax, ay), d = new Vector2(bx, by) - a; return (p - a - d * Mathf.Clamp01(Vector2.Dot(p - a, d) / d.sqrMagnitude)).magnitude - .11f; }

    void OnGUI()
    {
        if (Event.current.type != EventType.Repaint || LevelFlow.automated && !Fed || LevelFlow.Paused) return;
        if (!disc)
        {
            disc = Paint(p => p.magnitude - .97f); circle = Paint(p => Mathf.Abs(p.magnitude - .92f) - .05f); chevron = Paint(p => Mathf.Min(Line(p, -.2f, .5f, .3f, 0), Line(p, -.2f, -.5f, .3f, 0)));
            arrow = Paint(p => Mathf.Min(Line(p, 0, -.55f, 0, .5f), Mathf.Min(Line(p, -.42f, .1f, 0, .55f), Line(p, .42f, .1f, 0, .55f))));
            twice = Paint(p => Mathf.Min(Mathf.Min(Line(p, -.45f, -.4f, 0, 0), Line(p, .45f, -.4f, 0, 0)), Mathf.Min(Line(p, -.45f, .05f, 0, .45f), Line(p, .45f, .05f, 0, .45f)))); bars = Paint(p => Mathf.Min(Line(p, -.25f, -.4f, -.25f, .4f), Line(p, .25f, -.4f, .25f, .4f)));
        }
        Dot(at.pause, 34 * at.u, false, bars, false, null);
        if (rider.finished) return;
        if (Active == Scheme.Buttons) { bool l = false, r = false; for (int h = 0; h < count; h++) if (held[h].job == Job.Steer) { if (held[h].at.x > (at.steerL.x + at.steerR.x) / 2) r = true; else l = true; } Dot(at.steerL, at.small, l, chevron, true, null); Dot(at.steerR, at.small, r, chevron, false, null); }
        if (Active == Scheme.Stick)
        {
            Vector2 c = stickHeld ? ring : at.stick, k = stickHeld ? knob : c; Blit(circle, c, at.reach * 1.25f, 1, stickHeld ? 1 : .6f); Blit(disc, c, at.reach * 1.2f, 0, .35f);
            Blit(twice, c + Vector2.up * at.reach * .86f, 20 * at.u, 1, mine.sprint ? 1 : .45f); Blit(bars, c + Vector2.down * at.reach * .86f, 20 * at.u, 1, mine.brake ? 1 : .45f); Blit(disc, k, 46 * at.u, stickHeld ? 2 : 1, .85f);
        }
        if (Active == Scheme.Tilt)
        {
            Vector2 c = new(at.area.center.x, at.area.yMin + 92 * at.u); float w = 90 * at.u;                 // a small level: where the phone is, next to straight ahead
            Bar(c, w * 2, 5 * at.u, 0); Bar(c, 4 * at.u, 20 * at.u, 1); Blit(disc, c + Vector2.right * Mathf.Clamp(roll / 20, -1, 1) * w, 11 * at.u, 2, 1);
        }
        bool j = jumpLeft > 0; for (int h = 0; h < count; h++) j |= held[h].job == Job.Pedal && held[h].on == Pedal.Jump;
        Dot(at.jump, at.big, j, arrow, false, "JUMP");
        if (Active != Scheme.Stick) { Dot(at.go, at.small, mine.sprint, twice, false, "GO"); Dot(at.brake, at.small, mine.brake, bars, false, "BRAKE"); }
    }

    void Dot(Vector2 c, float r, bool down, Texture2D sign, bool flip, string name)
    {
        if (down) r *= 1.1f;
        Blit(disc, c, r, down ? 2 : 0, down ? 1 : .75f); Blit(circle, c, r, 1, .8f); Blit(sign, name == null ? c : c + Vector2.up * r * .14f, r * .5f, down ? 0 : 1, 1, flip);
        if (name == null) return;
        word ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, normal = { textColor = Color.white } };
        word.fontSize = Mathf.Max(8, (int)(17 * at.u)); GUI.color = Tone(down ? 0 : 1, 1); GUI.Label(new Rect(c.x - r, Screen.height - c.y + r * .42f, r * 2, r * .4f), name, word); GUI.color = Color.white;
    }
    static Color Tone(int tone, float a) { Color c = tone == 0 ? new Color(.12f, .14f, .2f) : tone == 1 ? Color.white : new Color(1, .8f, .25f); c.a = a * Controls.opacity; return c; }
    static void Blit(Texture2D t, Vector2 c, float r, int tone, float a, bool flip = false) { GUI.color = Tone(tone, a); GUI.DrawTextureWithTexCoords(new Rect(c.x - r, Screen.height - c.y - r, r * 2, r * 2), t, flip ? new Rect(1, 0, -1, 1) : new Rect(0, 0, 1, 1)); GUI.color = Color.white; }
    static void Bar(Vector2 c, float w, float h, int tone) { GUI.color = Tone(tone, .9f); GUI.DrawTexture(new Rect(c.x - w / 2, Screen.height - c.y - h / 2, w, h), Texture2D.whiteTexture); GUI.color = Color.white; }
}
