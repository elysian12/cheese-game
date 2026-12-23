using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

/// Static checks and builds for QA clones. Read-only for the scene.
public static class QaAudit
{
    static readonly StringBuilder log = new();
    static string Out => Environment.GetEnvironmentVariable("QA_OUT") ?? ".";
    static string Level => Environment.GetEnvironmentVariable("QA_SCENE") ?? "Sky";
    public static string ScenePath => Level == "Sky" ? "Assets/Sky.unity" : $"Assets/Levels/{Level}.unity";
    static void Line(string s) => log.AppendLine(s);

    public static void Build()
    {
        PlayerSettings.enableFrameTimingStats = true;
        PlayerSettings.companyName = "CheeseQa"; PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, "com.cheeserider.qa");        // its own saved progress, never the player's
        var scenes = (Directory.Exists("Assets/Levels") ? Directory.GetFiles("Assets/Levels", "Level_*.unity").OrderBy(x => x) : Enumerable.Empty<string>()).Prepend("Assets/Levels/Menu.unity").Append("Assets/Sky.unity").Where(File.Exists).ToArray();
        foreach (bool dev in Environment.GetEnvironmentVariable("QA_DEV") == "0" ? new[] { false } : new[] { false, true })
        {
            var r = BuildPipeline.BuildPlayer(scenes, dev ? "Build/QaDev.app" : "Build/Qa.app", BuildTarget.StandaloneOSX, dev ? BuildOptions.Development : BuildOptions.None);
            if (r.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded) throw new Exception("build " + r.summary.result);
        }
    }

    static double Pct(List<(double v, double w)> l, double p) { l.Sort((a, b) => a.v.CompareTo(b.v)); double s = l.Sum(x => x.w) * p, c = 0; foreach (var x in l) { c += x.w; if (c >= s) return x.v; } return 0; }

    public static void Run()
    {
        EditorSceneManager.OpenScene(ScenePath); ShaderUtil.allowAsyncCompilation = false;
        var rs = UnityEngine.Object.FindObjectsByType<Renderer>();
        var mats = rs.SelectMany(r => r.sharedMaterials).ToList();
        Line($"renderers {rs.Length}, null material slots {mats.Count(m => !m)}, error-shader slots {mats.Count(m => m && (m.shader.name.Contains("Error") || !m.shader.isSupported))}, unique materials {mats.Where(m => m).Distinct().Count()}, shaders {string.Join(" / ", mats.Where(m => m).Select(m => m.shader.name).Distinct())}");
        Line($"static flags {rs.Count(r => r.gameObject.isStatic)}/{rs.Length}, LOD groups {UnityEngine.Object.FindObjectsByType<LODGroup>().Length}, shadow casting renderers {rs.Count(r => r.shadowCastingMode != ShadowCastingMode.Off)}");
        foreach (var l in UnityEngine.Object.FindObjectsByType<Light>()) Line($"light {l.name} {l.type} intensity {l.intensity} colour {l.color} shadows {l.shadows} rot {l.transform.eulerAngles}");
        long tris = 0, verts = 0;
        var byTex = new Dictionary<string, (List<(double, double)> dens, List<(double, double)> str)>();
        var near = new Dictionary<string, List<(double, double)>>(); var course = UnityEngine.Object.FindObjectsByType<Platform>().Select(o => o.transform.position).ToArray();
        int zero = 0, flipped = 0, degenerate = 0, total = 0; var flipBy = new Dictionary<string, int>();
        foreach (var f in UnityEngine.Object.FindObjectsByType<MeshFilter>())
        {
            var m = f.sharedMesh; var r = f.GetComponent<MeshRenderer>(); if (!m || !r) { Line($"MISSING mesh/renderer {f.name}"); continue; }
            verts += m.vertexCount; var v = m.vertices; var n = m.normals; var uv = m.uv; var l2w = f.transform.localToWorldMatrix;
            for (int s = 0; s < m.subMeshCount; s++)
            {
                var mat = r.sharedMaterials[Mathf.Min(s, r.sharedMaterials.Length - 1)]; var t = m.GetTriangles(s); tris += t.Length / 3;
                bool lit = mat && (mat.shader.name.Contains("Lit") || mat.shader.name == "Cheese/Scenery"); var tex = lit && mat.HasProperty("_BaseMap") ? mat.GetTexture("_BaseMap") : null;
                for (int i = 0; i < t.Length; i += 3)
                {
                    total++;
                    Vector3 a = l2w.MultiplyPoint(v[t[i]]), b = l2w.MultiplyPoint(v[t[i + 1]]) - a, c = l2w.MultiplyPoint(v[t[i + 2]]) - a, g = Vector3.Cross(b, c); double area = g.magnitude / 2;
                    if (area < 1e-9) { degenerate++; continue; }
                    if (n.Length > 0)
                    {
                        Vector3 avg = n[t[i]] + n[t[i + 1]] + n[t[i + 2]]; if (avg.sqrMagnitude < 1e-6f || float.IsNaN(avg.x)) zero++;
                        else if (lit && Vector3.Dot(l2w.MultiplyVector(avg).normalized, g.normalized) < -.05f) { flipped++; string id = m.name + "/" + mat.name; flipBy[id] = flipBy.GetValueOrDefault(id) + 1; }
                    }
                    if (!tex || uv.Length == 0) continue;
                    Vector2 p = uv[t[i + 1]] - uv[t[i]], q = uv[t[i + 2]] - uv[t[i]]; double ua = Math.Abs(p.x * q.y - p.y * q.x) / 2;
                    if (!byTex.TryGetValue(mat.name, out var e)) byTex[mat.name] = e = (new(), new());
                    e.dens.Add((Math.Sqrt(ua * tex.width * tex.height / area), area));
                    if (course.Any(o => (o - a).sqrMagnitude < 400)) { if (!near.TryGetValue(mat.name, out var l)) near[mat.name] = l = new(); l.Add(e.dens[^1]); }
                    p.x *= (float)tex.width / tex.height; q.x *= (float)tex.width / tex.height;                  // stretch in texels, so non-square textures count fairly
                    // singular values of world->uv map
                    Vector3 x = b.normalized, y = Vector3.Cross(g, b).normalized; double cx = Vector3.Dot(c, x), cy = Vector3.Dot(c, y), bl = b.magnitude;
                    double m00 = p.x / bl, m10 = p.y / bl, m01 = (q.x - m00 * cx) / cy, m11 = (q.y - m10 * cx) / cy, S = m00 * m00 + m01 * m01 + m10 * m10 + m11 * m11, D = Math.Abs(m00 * m11 - m01 * m10), R = Math.Sqrt(Math.Max(0, S * S - 4 * D * D));
                    e.str.Add((Math.Min(99, Math.Sqrt((S + R) / Math.Max(1e-12, S - R))), area));
                }
            }
        }
        Line($"scene triangles {tris}, vertices {verts}; triangles checked {total}, degenerate {degenerate}, zero/NaN normals {zero}, normals facing away from the surface {flipped}");
        foreach (var k in flipBy.OrderByDescending(k => k.Value).Take(8)) Line($"  flipped {k.Key} {k.Value}");
        foreach (var k in byTex) Line($"uv {k.Key}: texels/m p5 {Pct(k.Value.dens, .05):F0} median {Pct(k.Value.dens, .5):F0} p95 {Pct(k.Value.dens, .95):F0}; stretch median {Pct(k.Value.str, .5):F2} p95 {Pct(k.Value.str, .95):F2}; area {k.Value.dens.Sum(d => d.Item2):F0} m2; area stretched over 4x {100 * k.Value.str.Where(d => d.Item1 > 4).Sum(d => d.Item2) / k.Value.str.Sum(d => d.Item2):F1}%");
        foreach (var k in near) Line($"uv {k.Key} within 20 m of a platform: texels/m median {Pct(k.Value, .5):F0}");
        foreach (var p in UnityEngine.Object.FindObjectsByType<Platform>().OrderBy(p => p.index))
        {
            float lo = 9, hi = -9; var bd = new Bounds();
            foreach (var f in p.GetComponentsInChildren<MeshFilter>()) foreach (var q in f.sharedMesh.vertices) { var l = p.transform.InverseTransformPoint(f.transform.TransformPoint(q)); hi = Mathf.Max(hi, l.y); lo = Mathf.Min(lo, l.y); bd.Encapsulate(l); }
            Line($"platform {p.name} mesh {bd.size.x:F3}x{bd.size.z:F3} top {hi * 1000:F1} mm bottom {lo:F3}, tris {p.GetComponentsInChildren<MeshFilter>().Sum(f => f.sharedMesh.triangles.Length / 3)}, collider {p.GetComponent<BoxCollider>().size}");
        }
        foreach (var m in mats.Where(m => m).Distinct().OrderBy(m => m.name))
            Line($"material {m.name}; {m.shader.name}; {(m.HasProperty("_BaseColor") ? "#" + ColorUtility.ToHtmlStringRGB(m.GetColor("_BaseColor")) : "-")}; smooth {(m.HasProperty("_Smoothness") ? m.GetFloat("_Smoothness").ToString("F2") : "-")}; map {(m.HasProperty("_BaseMap") && m.GetTexture("_BaseMap") ? m.GetTexture("_BaseMap").name : "-")}; bump {(m.HasProperty("_BumpMap") && m.GetTexture("_BumpMap") ? "yes" : "-")}; instancing {m.enableInstancing}; keywords {string.Join(" ", m.shaderKeywords)}");
        var size = typeof(Editor).Assembly.GetType("UnityEditor.TextureUtil").GetMethod("GetStorageMemorySizeLong", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
        foreach (var path in Directory.GetFiles("Assets/Art", "T_*.png").OrderBy(x => x))
        {
            var t = AssetDatabase.LoadAssetAtPath<Texture2D>(path); var ti = (TextureImporter)AssetImporter.GetAtPath(path); var an = ti.GetPlatformTextureSettings("Android");
            Line($"texture {t.name} {t.width}x{t.height} {t.format} mips {t.mipmapCount} aniso {t.anisoLevel} {t.filterMode} sRGB {ti.sRGBTexture} storage {(size == null ? "?" : ((long)size.Invoke(null, new object[] { t }) / 1024f).ToString("F0"))} KB; Android override {an.overridden} {an.maxTextureSize} {an.format}");
        }
        var urp = (UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline;
        Line($"pipeline {urp.name}; quality {string.Join(",", QualitySettings.names)} current {QualitySettings.names[QualitySettings.GetQualityLevel()]}; vSync {QualitySettings.vSyncCount}; SRP batcher {urp.useSRPBatcher}; HDR {urp.supportsHDR}; MSAA {urp.msaaSampleCount}; shadows {urp.mainLightShadowmapResolution} distance {urp.shadowDistance} cascades {urp.shadowCascadeCount}; mac APIs {string.Join(",", PlayerSettings.GetGraphicsAPIs(BuildTarget.StandaloneOSX))}; backend {PlayerSettings.GetScriptingBackend(NamedBuildTarget.Standalone)}; aniso {QualitySettings.anisotropicFiltering}; mip limit {QualitySettings.globalTextureMipmapLimit}");
        Flicker();
        foreach (var s in new[] { "Cheese/Scenery", "Cheese/Foliage", "Cheese/Waterfall", "Cheese/Cloud", "Cheese/Cloud Sea", "Cheese/Sky", "Universal Render Pipeline/Lit" })
        {
            var sh = Shader.Find(s); var code = typeof(ShaderUtil).GetMethod("GetSRPBatcherCompatibilityCode", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public); var inst = typeof(ShaderUtil).GetMethod("HasInstancing", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            var why = typeof(ShaderUtil).GetMethod("GetSRPBatcherCompatibilityIssueReason", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            Line($"shader {s}: SRP batcher codes {string.Join(",", Enumerable.Range(0, Mathf.Max(1, ShaderUtil.GetShaderData(sh).SubshaderCount)).Select(k => { int c = (int)code.Invoke(null, new object[] { sh, k }); return c + ":" + (why == null ? "?" : why.Invoke(null, new object[] { sh, k, c })); }))}, instancing variant {(inst == null ? "?" : inst.Invoke(null, new object[] { sh }))}, has errors {ShaderUtil.ShaderHasError(sh)}");
        }
        File.WriteAllText(Out + "/audit.txt", log.ToString()); Debug.Log("QA audit done");
    }

    /// Z-fighting: change only the near plane, so only depth ties can change. Shimmer: turn the camera a quarter pixel at a time.
    static void Flicker()
    {
        var rider = UnityEngine.Object.FindAnyObjectByType<CheeseRider>(); var cam = rider.cam; var data = cam.GetUniversalAdditionalCameraData();
        var rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); cam.targetTexture = rt;
        var img = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
        Color32[] Snap() { cam.Render(); RenderTexture.active = rt; img.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0); return img.GetPixels32(); }
        static int Diff(Color32 a, Color32 b) => Math.Max(Math.Abs(a.r - b.r), Math.Max(Math.Abs(a.g - b.g), Math.Abs(a.b - b.b)));
        foreach (var p in UnityEngine.Object.FindObjectsByType<ParticleSystem>()) p.gameObject.SetActive(false);
        foreach (var r in UnityEngine.Object.FindObjectsByType<Renderer>())      // freeze everything that animates with time
        {
            if (r.sharedMaterials.Any(m => m && (m.shader.name is "Cheese/Cloud Sea" or "Cheese/Cloud"))) r.enabled = false;
            r.sharedMaterials = r.sharedMaterials.Select(m => { if (!m || !(m.HasProperty("_Wind") || m.name == "Water")) return m; var c = new Material(m); if (c.HasProperty("_Wind")) c.SetFloat("_Wind", 0); else c.shader = Shader.Find("Universal Render Pipeline/Unlit"); return c; }).ToArray();
        }
        foreach (var g in UnityEngine.Object.FindObjectsByType<LODGroup>()) g.fadeMode = LODFadeMode.None;         // no half-finished dissolves
        RenderSettings.skybox = null; cam.clearFlags = CameraClearFlags.SolidColor;
        var decks = UnityEngine.Object.FindObjectsByType<Platform>().Where(p => !p.shortcut).OrderBy(p => p.index).ToArray();
        foreach (var (name, pos, yaw) in Level != "Sky" ? Enumerable.Range(0, 6).Select(i => decks[i * (decks.Length - 1) / 5]).Select(p => (p.name, p.transform.position + Vector3.up * .5f, p.transform.eulerAngles.y)).ToArray() : new[] { ("start", new Vector3(0, .5f, -4), 0f), ("ramp", new Vector3(0, 1.1f, 28), 0), ("turn", new Vector3(0, 2.8f, 47), 50), ("beam", new Vector3(12, 2.8f, 47.8f), 90), ("steps", new Vector3(60, .2f, 47.8f), 90), ("finish", new Vector3(90.7f, 1.3f, 60), 0) })
        {
            rider.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0)); var q = Quaternion.Euler(16, yaw, 0);
            cam.transform.SetPositionAndRotation(pos + Vector3.up * .9f + Quaternion.Euler(18, yaw, 0) * Vector3.back * 5.2f, q);
            float near = cam.nearClipPlane; Snap(); var a = Snap(); var again = Snap(); cam.nearClipPlane = near * 1.5f; Snap(); var b = Snap(); cam.nearClipPlane = near;
            int noise = 0, z = 0; var mark = new Color32[a.Length]; for (int i = 0; i < a.Length; i++) { if (Diff(a[i], again[i]) > 24) noise++; if (Diff(a[i], b[i]) > 24) { z++; mark[i] = new Color32(255, 0, 0, 255); } else mark[i] = new Color32((byte)(a[i].r / 3), (byte)(a[i].g / 3), (byte)(a[i].b / 3), 255); }
            if (z > 60) { img.SetPixels32(mark); File.WriteAllBytes($"{Out}/zfight_{name}.png", img.EncodeToPNG()); }
            const float px = 60f / 1080 / 4; Color32[] prev = a; double sum = 0; int hot = 0;
            for (int k = 1; k <= 4; k++) { cam.transform.rotation = Quaternion.Euler(16, yaw + px * k, 0); var c = Snap(); for (int i = 0; i < c.Length; i++) { int d = Diff(c[i], prev[i]); sum += d; if (d > 32) hot++; } prev = c; }
            Line($"flicker {name}: repeat-render noise {noise} px, depth-tie pixels {z}, shimmer mean {sum / 4 / a.Length:F3}/255, pixels over 32 {100.0 * hot / 4 / a.Length:F3}%");
        }
    }

    /// Editor-side half of the capture mode: rendering statistics per frame, then the Stats overlay and Profiler window.
    [InitializeOnLoadMethod]
    static void Hook()
    {
        if (Environment.GetEnvironmentVariable("QA_MODE") != "capture") return;
        var props = typeof(UnityStats).GetProperties(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic).Where(x => x.CanRead && (x.PropertyType == typeof(int) || x.PropertyType == typeof(long) || x.PropertyType == typeof(float))).ToArray();
        var rows = new List<double[]>(); bool shown = false; int last = -1; string done = Out + "/capture.txt";
        EditorApplication.update += () =>
        {
            if (!EditorApplication.isPlaying || Time.frameCount == last) return;
            last = Time.frameCount;
            if (!File.Exists(done)) { if (last > 60) rows.Add(props.Select(x => Convert.ToDouble(x.GetValue(null))).ToArray()); return; }
            if (!shown)
            {
                shown = true; var names = props.Select(x => x.Name);
                File.WriteAllLines(Out + "/unitystats.txt", names.Select((n, i) => { var c = rows.Select(r => r[i]).OrderBy(x => x).ToArray(); return c.Length == 0 ? n + ": none" : $"{n}: median {c[c.Length / 2]}, min {c[0]}, max {c[^1]}"; }));
                var gv = typeof(Editor).Assembly.GetType("UnityEditor.GameView"); var w = EditorWindow.GetWindow(gv);
                foreach (var f in new[] { "m_Stats", "m_ShowStats" }) gv.GetField(f, BindingFlags.Instance | BindingFlags.NonPublic)?.SetValue(w, true);
                var pp = gv.GetProperty("showStats", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public); if (pp != null && pp.CanWrite) pp.SetValue(w, true);
                Debug.Log("QA stats fields: " + string.Join(",", gv.GetFields(BindingFlags.Instance | BindingFlags.NonPublic).Select(f => f.Name).Where(n => n.ToLower().Contains("stat"))));
                w.maximized = true;
            }
            var r2 = UnityEngine.Object.FindAnyObjectByType<CheeseRider>(); if (r2 && r2.finished) SceneManager.LoadScene(0);   // keep riding while screenshots are taken
        };
    }

    /// Diagnosis only: which setting keeps draws out of the SRP Batcher? Changes nothing on disk.
    [InitializeOnLoadMethod]
    static void Batcher()
    {
        if (Environment.GetEnvironmentVariable("QA_MODE") != "batcher") return;
        int f = 0; var o = new StringBuilder();
        string Now(string n) { string g(string p) => typeof(UnityStats).GetProperty(p, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(null)?.ToString(); return $"{n}: SRP Batcher {g("srpBatcherDrawCalls")} draws ({g("srpBatcherInstances")} instances), standard {g("standardDrawCalls")}, total {g("drawCalls")}, setpass {g("setPassCalls")}, enabled {GraphicsSettings.useScriptableRenderPipelineBatching}"; }
        void Inst(bool on) { foreach (var m in UnityEngine.Object.FindObjectsByType<Renderer>().SelectMany(r => r.sharedMaterials).Where(m => m).Distinct()) m.enableInstancing = on; }
        EditorApplication.update += () =>
        {
            if (!EditorApplication.isPlaying) return;
            var r = UnityEngine.Object.FindAnyObjectByType<CheeseRider>(); if (r) r.enabled = false;                    // hold the start view still
            f++;
            if (f == 200) { o.AppendLine(Now("as shipped, GPU instancing ticked on every material")); Inst(false); }
            if (f == 400) { o.AppendLine(Now("instancing unticked")); GraphicsSettings.useScriptableRenderPipelineBatching = false; }
            if (f == 600) { o.AppendLine(Now("instancing unticked, SRP Batcher off")); File.WriteAllText(Out + "/batcher.txt", o.ToString()); EditorApplication.Exit(0); }
        };
    }

    /// Frame Debugger dump of the start view: one line per event, with the reason each batch was broken. QA_LEVEL picks the quality level.
    [InitializeOnLoadMethod]
    static void FrameEvents()
    {
        if (Environment.GetEnvironmentVariable("QA_MODE") != "framedebug") return;
        const BindingFlags any = BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        var types = typeof(Editor).Assembly.GetTypes(); var util = types.First(t => t.Name == "FrameDebuggerUtility"); var dataType = types.First(t => t.Name == "FrameDebuggerEventData");
        string level = Environment.GetEnvironmentVariable("QA_LEVEL") ?? "Medium"; int f = 0, at = 0, wait = 0; var o = new StringBuilder();
        object Call(string n, params object[] a) => util.GetMethods(any).First(m => m.Name == n && m.GetParameters().Length == a.Length).Invoke(null, a);
        EditorApplication.update += () =>
        {
            if (!EditorApplication.isPlaying) return;
            if (f % 50 == 0 || wait == 0 && at % 20 == 0) Debug.Log($"FD update {f} event {at}");
            try
            {
                if (f++ == 5) { Quality.Set(level); SceneManager.LoadScene(0); }
                if (f == 12) UnityEngine.Object.FindAnyObjectByType<CheeseRider>().enabled = false;
                if (f == 120) EditorApplication.isPaused = true;                          // as the Frame Debugger window does
                if (f == 125) Call("SetEnabled", true, Call("GetRemotePlayerGUID"));
                if (f < 150) return;
                int count = (int)util.GetProperty("count", any).GetValue(null);
                if (count == 0 && f < 2000) { UnityEditorInternal.InternalEditorUtility.RepaintAllViews(); return; }
                if (wait == 0) { util.GetProperty("limit", any).SetValue(null, at + 1); EditorApplication.QueuePlayerLoopUpdate(); UnityEditorInternal.InternalEditorUtility.RepaintAllViews(); }
                if (++wait < 4) return;
                var d = Activator.CreateInstance(dataType); bool ok = (bool)Call("GetFrameEventData", at, d);
                if (!ok && wait < 12) return;
                object F(string n) => dataType.GetField(n, any)?.GetValue(d);
                var all = (Array)Call("GetFrameEvents"); if (at >= all.Length) return; var ev = all.GetValue(at); object type = ev.GetType().GetField("m_Type", any)?.GetValue(ev);
                o.AppendLine($"{at}|{type}|{Call("GetFrameEventInfoName", at)}|draws {F("m_DrawCallCount")}|instances {F("m_InstanceCount")}|vertices {F("m_VertexCount")}|{F("m_RealShaderName") ?? F("m_OriginalShaderName")}|{F("m_PassLightMode")}|break {((string[])Call("GetBatchBreakCauseStrings"))[(int)F("m_BatchBreakCause")]}");
                wait = 0; if (++at < count) return;
            }
            catch (Exception e) { o.AppendLine("ERROR " + e); o.AppendLine(string.Join(",", util.GetMembers(any).Select(m => m.ToString()))); o.AppendLine(string.Join(",", dataType.GetFields(any).Select(m => m.Name))); }
            File.WriteAllText($"{Out}/framedebug_{level}.txt", o.ToString()); EditorApplication.Exit(0);
        };
    }

    /// Opens Play mode in a 1920x1080 Game View for the capture mode.
    public static void Play()
    {
        EditorSceneManager.OpenScene(ScenePath);
        var gv = typeof(Editor).Assembly.GetType("UnityEditor.GameView"); var w = EditorWindow.GetWindow(gv); w.Focus();
        PlayModeWindow.SetCustomRenderingResolution(1920, 1080, "QA 1080p");
        EditorApplication.isPlaying = true;
    }
}
