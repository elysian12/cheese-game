#if CHEESE_TESTS || UNITY_EDITOR || UNITY_STANDALONE
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// Self-check: run the app with -autotest and a bot rides the course, using only the player's controls.
/// Exits 0 on reaching the finish, 1 on timeout. Screenshots land next to the app.
public class AutoPlay : MonoBehaviour
{
    [System.NonSerialized] public bool benchmark;    // Benchmark.cs times the ride: no screenshots, no quitting
    CheeseRider rider;
    public Platform[] course;
    readonly List<Vector3> path = new(); readonly List<int> of = new();      // the way to go, and the deck each point belongs to
    int[] first; bool[] cut; float[] gaps;
    [System.NonSerialized] public bool shortcuts;    // take every shortcut there is
    [System.NonSerialized] public int at;           // deck last touched
    int shots, lastFalls;
    float clock, doneAt = -1;

    void Start() => Setup();

    public void Setup()
    {
        path.Clear(); of.Clear();
        rider = GetComponent<CheeseRider>();
        rider.autopilot = true;
        if (!Application.isMobilePlatform) Application.runInBackground = true;    // a test ride must not pause when the window loses focus
        var all = FindObjectsByType<Platform>().OrderBy(p => p.index).ToArray(); var main = all.Where(p => !p.shortcut).ToArray();
        var way = new List<Platform>(); var jumped = new List<bool>();
        for (int i = 0; i < main.Length; i++)
        {
            way.Add(main[i]); jumped.Add(way.Count > 1 && (way[^2].shortcut || way[^2].joins == i && shortcuts));
            if (!shortcuts || main[i].joins == 0) continue;
            var plank = all.FirstOrDefault(p => p.shortcut && p.joins == main[i].joins); if (plank) { way.Add(plank); jumped.Add(false); }
            i = main[i].joins - 1;
        }
        course = way.ToArray(); cut = jumped.ToArray(); first = new int[course.Length]; gaps = new float[course.Length];
        for (int i = 0; i < course.Length; i++)
        {
            Platform p = course[i]; first[i] = path.Count;
            if (!cut[i]) Add(Rest(p) - p.transform.forward * p.length / 2, i);
            if (cut[i] || Turns(i)) Add(Rest(p), i);
            Add(Rest(p) + Exit(i), i);
            if (i > 0 && !cut[i] && p.gap == 0 && Vector3.Angle(Flat(course[i - 1].transform.forward), Flat(p.transform.forward)) is > 1 and <= 45 and var bend)
            {                                                                    // decks overlap at a bend: both meet in the corner
                int k = first[i]; Vector3 end = path[k - 1]; path[k - 1] = path[k] = end - Flat(course[i - 1].transform.forward).normalized * Flat(end - path[k]).magnitude / (2 * Mathf.Cos(bend / 2 * Mathf.Deg2Rad));
            }
            gaps[i] = cut[i] ? Flat(Rest(p) - Rest(course[i - 1]) - Exit(i - 1)).magnitude - p.length / 2 : p.gap;
        }
    }

    static Vector3 Rest(Platform p) => p.slider ? p.slider.Home : p.transform.position;
    void Add(Vector3 v, int deck) { path.Add(v); of.Add(deck); }

    /// Place of a deck on the bot's route, or the nearest one before it.
    public int Where(Platform p) { int i = System.Array.IndexOf(course, p); if (i >= 0) return i; for (i = course.Length - 1; i > 0 && course[i].index > p.index; i--) { } return i; }

    bool Turns(int i) => i + 1 < course.Length && Mathf.Abs(Vector3.SignedAngle(course[i].transform.forward, Heading(i), Vector3.up)) > 45;
    Vector3 Heading(int i) => cut[i + 1] ? Square(course[i].transform, course[i + 1].transform.position - course[i].transform.position) : Quaternion.Euler(0, course[i + 1].transform.eulerAngles.y, 0) * Vector3.forward;
    static Vector3 Square(Transform t, Vector3 to) { Vector3 a = t.InverseTransformDirection(to); return Mathf.Abs(a.x) > Mathf.Abs(a.z) ? t.right * Mathf.Sign(a.x) : Flat(t.forward).normalized * Mathf.Sign(a.z); }

    public Vector3 Exit(int i) => Turns(i) ? Heading(i) * course[i].width / 2 : course[i].transform.forward * course[i].length / 2;

    /// How far a sliding deck will have moved by the time the rider gets there.
    Vector3 Shift(int point)
    {
        var p = course[of[point]]; if (!p.slider) return Vector3.zero;
        float wait = of[point] <= at ? 0 : Mathf.Clamp((Flat(p.slider.Home - transform.position).magnitude - p.length / 2) / Mathf.Max(rider.speed, 4), 0, 2);
        return Flat(p.slider.Offset(rider.clock + wait));
    }

    static string Shot(string n) => $"{Application.dataPath}/../../autotest_{n}.png"; // next to the app

    static Vector3 Flat(Vector3 v) => new(v.x, 0, v.z);

    /// The point a few metres further along the course than the closest point to the rider.
    public Vector3 Ahead(float distance)
    {
        int start = first[at];
        int seg = start; float along = 0, best = float.MaxValue;
        for (int i = start; i < Mathf.Min(start + 4, path.Count - 1); i++)
        {
            Vector3 a = Flat(path[i]) + Shift(i), d = Flat(path[i + 1]) + Shift(i + 1) - a;
            float t = Mathf.Clamp(Vector3.Dot(Flat(transform.position) - a, d.normalized), 0, d.magnitude);
            float off = (Flat(transform.position) - a - d.normalized * t).sqrMagnitude;
            if (off < best) { best = off; seg = i; along = t; }
        }
        for (along += distance; seg < path.Count - 2; seg++)
        {
            float len = Flat(path[seg + 1] - path[seg] + Shift(seg + 1) - Shift(seg)).magnitude;
            if (along <= len) break;
            along -= len;
        }
        return Flat(path[seg]) + Shift(seg) + Flat(path[seg + 1] - path[seg] + Shift(seg + 1) - Shift(seg)).normalized * along;
    }

    void Update()
    {
        clock += Time.deltaTime;
        if (!benchmark && clock > shots * 3 + 1) ScreenCapture.CaptureScreenshot(Shot($"{shots++:00}"));
        if (rider.falls != lastFalls) { lastFalls = rider.falls; Debug.Log($"AUTOTEST fell after {course[at].name} at {clock:0.0}s"); }
        if (rider.floor && Where(rider.floor) != at) { at = Where(rider.floor); Debug.Log($"AUTOTEST on {course[at].name} at {clock:0.0}s, falls {rider.falls}"); }
        if (!benchmark && rider.finished && doneAt < 0) { doneAt = clock; ScreenCapture.CaptureScreenshot(Shot("finish")); }
        if (doneAt > 0 && clock > doneAt + 1) { Debug.Log($"AUTOTEST PASS {rider.runTime:0.0}s, falls {rider.falls}, {Time.frameCount / Time.time:0} fps"); Application.Quit(0); }
        if (!benchmark && clock > 200) { Debug.Log("AUTOTEST FAIL timeout"); Application.Quit(1); }

        Drive();
    }

    /// Radians from straight ahead to the course a little further on.
    public float Error(float look = 3) => Vector3.SignedAngle(transform.forward, Ahead(look) - Flat(transform.position), Vector3.up) * Mathf.Deg2Rad;

    public float ToEdge() => Vector3.Dot(course[at].transform.position + Exit(at) - transform.position, Exit(at).normalized);

    public float Gap(int i) => gaps[i];

    /// Windmill sails ahead that would be in the way at cruising speed: slow down and look again.
    public bool Blocked(float early = 0)
    {
        var g = course[at].gate; if (!g) return false;
        Vector3 p = g.transform.InverseTransformPoint(transform.position); float away = -p.z; if (away < .4f || away > 7) return false;
        for (float t = -.12f; t < .3f; t += .06f) if (g.Covers(new Vector3(p.x, .5f, 0), rider.clock + away / rider.settings.cruiseSpeed + t - early)) return true;
        return false;
    }

    /// Metres to the right of the middle, so that several test riders do not sit on one another.
    [System.NonSerialized] public float side;

    public void Drive()
    {
        float error = Vector3.SignedAngle(transform.forward, Ahead(3) + Flat(transform.right) * side - Flat(transform.position), Vector3.up) * Mathf.Deg2Rad;
        float most = Mathf.Min(.5f, rider.settings.stableLean), lean = Mathf.Clamp(error * 1.2f, -most, most);
        rider.input.steer = Mathf.Clamp(lean * 2 + (lean - rider.balance.Lean) * 5, -1, 1);
        rider.input.brake = rider.settings.stepRate > 0 && Mathf.Abs(error) > .6f && rider.speed > 4;
        if (rider.settings.stepRate > 0) rider.input.steer = Mathf.Clamp(lean * 2 + (lean - rider.balance.Lean - rider.balance.Rate * .15f) * 5, -1, 1);   // steering now takes time to build up: look ahead
        rider.input.jump = rider.input.sprint = false;
        if (Blocked()) rider.input.brake = true;
        if (at + 1 >= course.Length || gaps[at + 1] <= 0) return;
        rider.input.sprint = gaps[at + 1] > 5;
        rider.input.jump = rider.grounded && ToEdge() < rider.speed * .06f;
    }
}
#endif
