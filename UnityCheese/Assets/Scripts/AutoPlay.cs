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
    readonly List<Vector3> path = new();
    [System.NonSerialized] public int at;           // deck last touched
    int shots, lastFalls;
    float clock, doneAt = -1;

    void Start() => Setup();

    public void Setup()
    {
        path.Clear();
        rider = GetComponent<CheeseRider>();
        rider.autopilot = true;
        Application.runInBackground = true;    // a test ride must not pause when the window loses focus
        course = FindObjectsByType<Platform>().OrderBy(p => p.index).ToArray();
        for (int i = 0; i < course.Length; i++)
        {
            Platform p = course[i];
            path.Add(p.transform.position - p.transform.forward * p.length / 2);
            if (Turns(i)) path.Add(p.transform.position);
            path.Add(p.transform.position + Exit(i));
        }
    }

    bool Turns(int i) => i + 1 < course.Length && Mathf.Abs(Mathf.DeltaAngle(course[i].transform.eulerAngles.y, course[i + 1].transform.eulerAngles.y)) > 45;

    public Vector3 Exit(int i) => Turns(i)
        ? Quaternion.Euler(0, course[i + 1].transform.eulerAngles.y, 0) * Vector3.forward * course[i].width / 2
        : course[i].transform.forward * course[i].length / 2;

    static string Shot(string n) => $"{Application.dataPath}/../../autotest_{n}.png"; // next to the app

    static Vector3 Flat(Vector3 v) => new(v.x, 0, v.z);

    /// The point a few metres further along the course than the closest point to the rider.
    public Vector3 Ahead(float distance)
    {
        int first = at == 0 ? 0 : path.IndexOf(course[at].transform.position - course[at].transform.forward * course[at].length / 2);
        int seg = first; float along = 0, best = float.MaxValue;
        for (int i = first; i < Mathf.Min(first + 4, path.Count - 1); i++)
        {
            Vector3 a = Flat(path[i]), d = Flat(path[i + 1]) - a;
            float t = Mathf.Clamp(Vector3.Dot(Flat(transform.position) - a, d.normalized), 0, d.magnitude);
            float off = (Flat(transform.position) - a - d.normalized * t).sqrMagnitude;
            if (off < best) { best = off; seg = i; along = t; }
        }
        for (along += distance; seg < path.Count - 2; seg++)
        {
            float len = Flat(path[seg + 1] - path[seg]).magnitude;
            if (along <= len) break;
            along -= len;
        }
        return Flat(path[seg]) + Flat(path[seg + 1] - path[seg]).normalized * along;
    }

    void Update()
    {
        clock += Time.deltaTime;
        if (!benchmark && clock > shots * 3 + 1) ScreenCapture.CaptureScreenshot(Shot($"{shots++:00}"));
        if (rider.falls != lastFalls) { lastFalls = rider.falls; Debug.Log($"AUTOTEST fell after {course[at].name} at {clock:0.0}s"); }
        if (rider.floor && rider.floor.index != at) { at = rider.floor.index; Debug.Log($"AUTOTEST on {course[at].name} at {clock:0.0}s, falls {rider.falls}"); }
        if (!benchmark && rider.finished && doneAt < 0) { doneAt = clock; ScreenCapture.CaptureScreenshot(Shot("finish")); }
        if (doneAt > 0 && clock > doneAt + 1) { Debug.Log($"AUTOTEST PASS {rider.runTime:0.0}s, falls {rider.falls}, {Time.frameCount / Time.time:0} fps"); Application.Quit(0); }
        if (!benchmark && clock > 100) { Debug.Log("AUTOTEST FAIL timeout"); Application.Quit(1); }

        Drive();
    }

    /// Radians from straight ahead to the course a little further on.
    public float Error(float look = 3) => Vector3.SignedAngle(transform.forward, Ahead(look) - Flat(transform.position), Vector3.up) * Mathf.Deg2Rad;

    public float ToEdge() => Vector3.Dot(course[at].transform.position + Exit(at) - transform.position, Exit(at).normalized);

    public void Drive()
    {
        float error = Vector3.SignedAngle(transform.forward, Ahead(3) - Flat(transform.position), Vector3.up) * Mathf.Deg2Rad;
        float most = Mathf.Min(.5f, rider.settings.stableLean), lean = Mathf.Clamp(error * 1.2f, -most, most);
        rider.input.steer = Mathf.Clamp(lean * 2 + (lean - rider.balance.Lean) * 5, -1, 1);
        rider.input.brake = rider.settings.stepRate > 0 && Mathf.Abs(error) > .6f && rider.speed > 4;
        if (rider.settings.stepRate > 0) rider.input.steer = Mathf.Clamp(lean * 2 + (lean - rider.balance.Lean - rider.balance.Rate * .15f) * 5, -1, 1);   // steering now takes time to build up: look ahead
        rider.input.jump = rider.input.sprint = false;
        if (at + 1 >= course.Length || course[at + 1].gap <= 0) return;
        rider.input.sprint = course[at + 1].gap > 5;
        rider.input.jump = rider.grounded && ToEdge() < rider.speed * .06f;
    }
}
