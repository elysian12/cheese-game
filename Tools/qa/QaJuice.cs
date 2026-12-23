using System; using System.Collections; using System.Collections.Generic; using System.Linq; using System.Reflection; using UnityEngine; using UnityEngine.SceneManagement;

/// Phase 08: animation and effects may be seen, never felt. Also the comfort settings and the particle budget.
public partial class QaProbe
{
    static readonly BindingFlags Inside = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    static void Step(object o, string f) => o.GetType().GetMethod(f, Inside).Invoke(o, null);
    static void Tell(CheeseRider r, RideEvent e, float x) => ((Action<RideEvent, float>)typeof(CheeseRider).GetField("Happened", Inside).GetValue(r))?.Invoke(e, x);

    IEnumerator Juice()
    {
        yield return Fresh(); var r = R; var act = r.GetComponent<MouseAnimator>(); var fx = r.GetComponent<Effects>(); var view = r.cam.GetComponent<RideCamera>(); var pools = r.GetComponentsInChildren<ParticleSystem>();
        Check("Nothing that moves has a collider", r.leanPivot.GetComponentsInChildren<Collider>().Length == 0, $"{r.leanPivot.GetComponentsInChildren<Transform>().Length} parts under the wheel's pivot");
        var skin = act.mouse.GetComponentInChildren<SkinnedMeshRenderer>(); Check("The rig is whole", skin.bones.Length == 31 && skin.bones.All(b => b), $"{skin.bones.Length} bones");
        int most = pools.Sum(p => p.main.maxParticles); Check("Particle budget", most == 289 && pools.Length == 8, $"{pools.Length} pools: {string.Join(", ", pools.Select(p => $"{p.name} {p.main.maxParticles}"))}, {most} together");
        var see = pools.Where(p => p.name != "Crumbs").Select(p => p.GetComponent<Renderer>().sharedMaterial).Distinct().ToArray(); Check("One picture for all sprites", see.Length == 1, see[0].name);

        // every bone moves in one ride, none ever breaks, and each eye closes
        var start = skin.bones.Select(b => b.localRotation).ToArray(); var far = new float[31]; bool sane = true, shut = false, open = false; float low = 1, high = 1; var end = Time.time + 9;
        while (Time.time < end) { r.input.jump = Time.time % 2 < .1f; yield return null; for (int i = 0; i < 31; i++) { var q = skin.bones[i].localRotation; far[i] = Mathf.Max(far[i], Quaternion.Angle(start[i], q)); sane &= !float.IsNaN(q.x + q.y + q.z + q.w); } low = Mathf.Min(low, act.mouse.localScale.y); high = Mathf.Max(high, act.mouse.localScale.y); shut |= act.lids[0].enabled; open |= !act.lids[0].enabled; if (r.falls > 0 || r.finished) break; }
        r.input = default; var still = skin.bones.Where((b, i) => far[i] < .5f).Select(b => b.name).ToArray();
        Check("Bones that take part", sane && still.All(n => n == "Root"), $"{31 - still.Length} of 31, resting: {string.Join(" ", still)}; most: {string.Join(", ", skin.bones.Select((b, i) => (b.name, far[i])).OrderByDescending(x => x.Item2).Take(4).Select(x => $"{x.name} {x.Item2:F0} deg"))}");
        Check("Blinks, and the lids are not drawn in between", shut && open, ""); var shell = act.lids[0].GetComponent<MeshFilter>().sharedMesh; var sv = shell.vertices; var st = shell.triangles; bool outside = true; for (int i = 0; i < st.Length; i += 3) outside &= Vector3.Dot(Vector3.Cross(sv[st[i + 1]] - sv[st[i]], sv[st[i + 2]] - sv[st[i]]), sv[st[i]] + sv[st[i + 1]] + sv[st[i + 2]]) > 0;
        Check("Lids face outwards, so they can be seen", outside, $"{st.Length / 3} triangles");
        Check("Squash and stretch within limits", low > .66f && low < .95f && high > 1.02f && high < 1.25f, $"height {low:F2} to {high:F2}");

        // the same landing at three frame rates and with less motion; ride and camera stopped
        r.enabled = false; view.enabled = act.enabled = fx.enabled = false; r.grounded = true; r.speed = 6; var place = r.transform.position; var step = typeof(MouseAnimator).GetMethod("LateUpdate", Inside); int rate0 = Time.captureFramerate;
        IEnumerator Drop(int fps, float[] result) { Time.captureFramerate = fps; act.enabled = true; for (int i = 0; i < fps * 2; i++) yield return null; view.Cut(); Vector3 eye = r.cam.transform.position; Tell(r, RideEvent.Land, 11); float s = 1, k = 0; for (int i = 0; i < fps; i++) { yield return null; view.Step(1f / fps); s = Mathf.Min(s, act.mouse.localScale.y); k = Mathf.Max(k, eye.y - r.cam.transform.position.y); } act.enabled = false; result[0] = s; result[1] = k * 100; }
        float[] a30 = new float[2], a60 = new float[2], a120 = new float[2], calm = new float[2];
        yield return Drop(30, a30); yield return Drop(60, a60); yield return Drop(120, a120); Controls.calm = true; yield return Drop(60, calm); Controls.calm = false; Time.captureFramerate = rate0;
        Check("The same squash at 30, 60 and 120 fps", Mathf.Abs(a30[0] - a120[0]) < .04f && Mathf.Abs(a60[0] - a120[0]) < .02f, $"height down to {a30[0]:F3}, {a60[0]:F3}, {a120[0]:F3}");
        Check("Camera nudge is small", a60[1] > 1 && a60[1] < 6 && Mathf.Abs(a30[1] - a120[1]) < 1, $"hardest landing: {a30[1]:F1}, {a60[1]:F1}, {a120[1]:F1} cm down");
        Check("Reduced motion", 1 - calm[0] < (1 - a60[0]) * .4f && calm[1] < .2f, $"height down to {calm[0]:F3}, camera {calm[1]:F2} cm");

        // everything at once, again and again: the pools hold and nothing new is made
        int things = FindObjectsByType<Transform>().Length, peak = 0, plain = 0; fx.enabled = true; int Alive() => pools.Sum(p => p.particleCount);
        for (int i = 0; i < 120; i++) { foreach (RideEvent e in Enum.GetValues(typeof(RideEvent))) if (e != RideEvent.Respawn || i % 10 == 0) typeof(Effects).GetMethod("Ridden", Inside).Invoke(fx, new object[] { e, 11f }); yield return null; peak = Mathf.Max(peak, Alive()); }
        Check("Budget holds in a storm", peak <= most && pools.All(p => p.particleCount <= p.main.maxParticles) && FindObjectsByType<Transform>().Length == things, $"at most {peak} pieces alive, {things} objects before and after");
        foreach (var p in pools) p.Clear(); typeof(Effects).GetField("sinceFinish", Inside).SetValue(fx, -1f); Controls.plain = true; Tell(r, RideEvent.Checkpoint, 0); int few = Alive(); foreach (var p in pools) p.Clear(); Controls.plain = false; Tell(r, RideEvent.Checkpoint, 0); int all = Alive();
        Check("Reduced effects", few > 0 && few < all * .4f, $"a checkpoint: {few} pieces instead of {all}");
        var both = new[] { (Action)Delegate.CreateDelegate(typeof(Action), act, step), (Action)Delegate.CreateDelegate(typeof(Action), fx, typeof(Effects).GetMethod("Update", Inside)) }; both[0](); both[1](); long before = GC.GetAllocatedBytesForCurrentThread(); var watch = System.Diagnostics.Stopwatch.StartNew(); for (int i = 0; i < 1000; i++) { both[0](); both[1](); } double ms = watch.Elapsed.TotalMilliseconds;
        Check("No garbage", GC.GetAllocatedBytesForCurrentThread() == before, $"{GC.GetAllocatedBytesForCurrentThread() - before} bytes in 1000 frames, {ms:F0} microseconds a frame for both");

        Controls.calm = Controls.plain = true; string old = string.Join(",", Controls.Keys.Select(k => PlayerPrefs.HasKey(k))); Controls.Save(); Controls.calm = Controls.plain = false; Controls.Load(); bool kept = Controls.calm && Controls.plain; Controls.Reset(); Check("Comfort settings are kept and reset", kept && !Controls.calm && !Controls.plain, "");
        var who = new List<string>(); foreach (var l in Enumerable.Range(1, 10).Select(i => $"Level_{i:00}")) { SceneManager.LoadScene(l); yield return null; yield return null; who.Add(R.settings.name); if (!R.presets.Any(p => p.name == "Ride_Balanced") || !R.presets.Any(p => p.name == "Ride_Challenge")) who.Add("missing"); }
        Check("Casual in all ten levels, the others kept inside", who.Count == 10 && who.All(w => w == "Ride_Casual"), string.Join(" ", who.Distinct()));
    }
}
