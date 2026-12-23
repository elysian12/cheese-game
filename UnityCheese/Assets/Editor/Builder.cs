using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

/// Menu "Cheese": builds the sky scene from Assets/Art (made by Tools/make_art.py) and the Mac app.
public static class Builder
{
    const string Art = "Assets/Art/", ScenePath = "Assets/Sky.unity";

    [Serializable] class P { public string name, tag, mesh; public float L, W, x, y, z, yaw, pitch, gap; }
    [Serializable] class D { public string mesh; public float x, y, z, yaw, scale; }
    [Serializable] class Course { public P[] platforms; public D[] scenery; }

    static readonly Color Horizon = new(1f, .62f, .40f); // sky, fog and cloud sea all meet at this colour

    [MenuItem("Cheese/Rebuild level")]
    public static void BuildLevel()
    {
        PlayerSettings.colorSpace = ColorSpace.Linear;
        PlayerSettings.productName = "Cheese Rider";
        PlayerSettings.defaultScreenWidth = 1280; PlayerSettings.defaultScreenHeight = 720;
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.resizableWindow = true;
        AssetDatabase.Refresh();
        Pipeline();
        Textures();
        // ---- Phase 01 palette (sRGB). Hero: full chroma. Path: warm mid tone. Scenery: softer. ----
        // Roughness scale: Matte for anything grown, painted or carved; only cheese, metal and eyes catch the light.
        const float Matte = .08f, Painted = .14f;
        Hero(Mat("Wheel", "#FFF2E2", .34f, "T_Wheel"), .55f); Hero(Mat("Mouse", "#FFFFFF", .85f, "T_Mouse"));     // painted; the texture's alpha scales the gloss: full on the eyes, a tenth on fur
        Hero(Mat("Cheese", "#F5B63B", .34f), .55f); Hero(Mat("CheeseHole", "#DE9F42", .2f), .55f); Hero(Mat("Scarf", "#DE4A3D", Painted));          // crumbs and the finish arch

        Mat("Wood", "#FFFFFF", Painted, "T_Wood"); Mat("Iron", "#5E5A5C", .35f);

        Mat("Grass", "#FFFFFF", Matte, "T_Grass"); Mat("Rock", "#FFFFFF", Matte, "T_Rock");
        Mat("Dirt", "#9A7B5F", Matte); Mat("Trunk", "#8A6A50", Matte);
        Mat("Plaster", "#F0E1C8", Matte); Mat("Roof", "#B87468", Painted); Mat("Rind", "#E6BF78", Painted); Mat("RindHole", "#A87638", Matte);
        Mat("Glow", "#FFD58A", Painted);
        Mat("Aged", "#E6B565", Painted); Mat("Brie", "#F3E4C4", Painted); Mat("Door", "#7FA6A8", Painted); Mat("Soil", "#7A5F4C", Matte); Mat("Carrot", "#DE9358", Matte);
        foreach (var (n, c) in new[] { ("Cloth", "#EFE2CC"), ("Red", "#CB7A6E"), ("Cream", "#FBEBD2"), ("Teal", "#8FBFD6"), ("Yellow", "#EBCF8A") })
            Mat(n, c, Painted).SetFloat("_Cull", 0);
        foreach (var (n, c, wind) in new[] {
            ("Blade1", "#86AC62", .12f), ("Blade2", "#A2C47C", .12f), ("Blade3", "#BFC783", .12f),
            ("Gold1", "#C08A4E", .05f), ("Gold2", "#DDB067", .05f), ("Gold3", "#EFD08E", .05f),
            ("FlagRed", "#CB7A6E", .12f), ("FlagCream", "#FBEBD2", .12f), ("FlagTeal", "#8FBFD6", .12f), ("FlagYellow", "#EBCF8A", .12f),
            ("Leaf1", "#6A8E5C", .05f), ("Leaf2", "#86AB6C", .05f), ("Leaf3", "#A6C487", .05f),
            ("Blossom1", "#D592A5", .05f), ("Blossom2", "#E8ABBC", .05f), ("Blossom3", "#F5C8D2", .05f) })
        {
            var leaf = Asset(n, "Cheese/Foliage"); leaf.SetColor("_BaseColor", Hex(c)); leaf.SetFloat("_Wind", wind);
        }
        var scenery = Asset("Scenery", "Cheese/Scenery");
        foreach (var n in new[] { "Rock", "Grass", "Wood" }) scenery.SetTexture("_" + n, AssetDatabase.LoadAssetAtPath<Texture2D>(Art + "T_" + n + ".png"));
        var foliage = Asset("Foliage", "Cheese/Foliage"); foliage.SetColor("_BaseColor", Color.white); foliage.SetFloat("_Wind", .12f);
        Baker.Clear();
        var water = Asset("Water", "Cheese/Waterfall"); water.SetColor("_Color", Hex("#7FC4D6")); water.SetColor("_Deep", Hex("#5BA3C4")); Asset("Cloud", "Cheese/Cloud").SetColor("_Horizon", Horizon.gamma);

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var level = JsonUtility.FromJson<Course>(File.ReadAllText(Art + "level.json"));
        var course = level.platforms;
        int dressed = 0;
        for (int i = 0; i < course.Length; i++)
        {
            P p = course[i];
            var go = new GameObject(p.name);
            go.transform.SetPositionAndRotation(new Vector3(p.y, p.z, p.x) / 100, Quaternion.Euler(-p.pitch, p.yaw, 0));
            var box = go.AddComponent<BoxCollider>();
            box.size = new Vector3(p.W, 40, p.L) / 100; box.center = Vector3.down * .2f;
            var plat = go.AddComponent<Platform>();
            plat.index = i; plat.length = p.L / 100; plat.width = p.W / 100; plat.gap = p.gap / 100;
            plat.checkpoint = p.tag == "Checkpoint"; plat.finish = p.tag == "Finish";
            Bounds b = Model(p.mesh, go.transform, go.transform.position);
            if (p.pitch == 0) Near(p.yaw == 0 ? b.size.z : b.size.x, plat.length, p.mesh);
            Object.DestroyImmediate(go.transform.Find("Model").gameObject);
            var toDeck = go.transform.worldToLocalMatrix;                         // lanterns, bunting and finish arch join their deck's draw
            var on = level.scenery.Where(d => !Isle(d.mesh) && d.mesh != "SM_Balloon" && Mathf.Abs(d.z - p.z / 100) < .01f && box.bounds.SqrDistance(new Vector3(d.y, d.z, d.x)) < .25f).ToArray();
            dressed += on.Length;
            foreach (var d in on.Where(d => d.mesh == "SM_Finish")) CameraBlockers(d, go.transform);
            Baker.Lods(go.transform, p.mesh + "_" + p.name, lod => Baker.Parts(p.mesh, lod).Concat(on.SelectMany(d => Baker.Parts(d.mesh, lod,
                toDeck * Matrix4x4.TRS(new Vector3(d.y, d.z, d.x), Quaternion.Euler(0, d.yaw, 0), Vector3.one * d.scale)))).ToList(), .12f);                 // decks switch far away, never where the player lands
        }

        int loose = level.scenery.Count(d => !Isle(d.mesh) && d.mesh != "SM_Balloon");
        if (dressed != loose) throw new Exception($"{dressed} of {loose} course props found a deck");

        var rider = new GameObject("Rider").AddComponent<CheeseRider>();
        rider.transform.position = new Vector3(0, .6f, -course[0].L / 200 + 2);
        var cc = rider.GetComponent<CharacterController>();
        cc.radius = .48f; cc.skinWidth = .02f; cc.height = .96f; cc.stepOffset = .15f; cc.minMoveDistance = 0;
        rider.gameObject.AddComponent<KeyboardInput>();
        rider.presets = new[] { "Casual", "Balanced", "Challenge", "Phase05" }.Select(Preset).ToArray(); rider.settings = rider.presets[1];
        rider.leanPivot = Child("LeanPivot", rider.transform, Vector3.down * .5f);
        rider.wheel = Child("Wheel", rider.leanPivot, Vector3.up * .5f);
        rider.mouse = Child("Mouse", rider.leanPivot, Vector3.up * .985f);
        Bounds w = Model("SM_Cheese", rider.wheel, rider.wheel.position);
        Near(w.size.y, 1, "cheese height"); Near(w.size.x, .42f, "cheese width");
        Bounds m = Model("SM_Mouse", rider.mouse, rider.mouse.position);
        Vector3 back = rider.mouse.position - m.min, front = m.max - rider.mouse.position;
        if (!(back.z > front.z && front.y > .5f)) throw new Exception($"mouse is not facing +Z: {m}"); // tail is the longest side
        Baker.Shade(rider.wheel); Baker.Shade(rider.mouse, rider.wheel);

        rider.crumbs = Particles("Crumbs", rider.transform, new Vector3(0, -.42f, -.25f), "Cheese", .035f, .09f, .7f, 1.6f, 1);
        rider.puff = Particles("Puff", rider.transform, new Vector3(0, -.45f, 0), "Cream", .05f, .12f, .5f, 2.4f, .6f);

        rider.cam = new GameObject("Camera") { tag = "MainCamera" }.AddComponent<Camera>();
        rider.cam.fieldOfView = 60; rider.cam.farClipPlane = 600;
        rider.cam.gameObject.AddComponent<AudioListener>();
        const string framing = "Assets/Settings/RideCamera.asset";               // made once, then yours to tune: a rebuild never overwrites it
        if (!AssetDatabase.LoadAssetAtPath<CameraSettings>(framing)) AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<CameraSettings>(), framing);
        var view = rider.cam.gameObject.AddComponent<RideCamera>(); view.rider = rider; view.settings = AssetDatabase.LoadAssetAtPath<CameraSettings>(framing); view.Cut();

        Scenery(level.scenery);
        Atmosphere(rider.cam);

        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        AssetDatabase.SaveAssets();
        Debug.Log("CHEESE level built");
    }

    /// Made once, then yours to tune: a rebuild never overwrites a preset.
    static RideSettings Preset(string name)
    {
        string path = $"Assets/Settings/Ride_{name}.asset";
        if (AssetDatabase.LoadAssetAtPath<RideSettings>(path) is { } made) return made;
        var s = ScriptableObject.CreateInstance<RideSettings>();                  // Balanced
        if (name == "Casual")
        {
            s.steerTorque = 6.2f; s.steerRise = 30; s.turnPerLean = 3.8f; s.leanDamping = 3.6f; s.slowTopple = 0; s.righting = 11; s.criticalTip = 1; s.counterSteer = 1.8f; s.graceAtStart = .7f; s.graceAtFinish = .45f;
            s.coyoteTime = s.jumpBuffer = .18f; s.landingKick = .3f; s.respawnShield = 1.5f;
        }
        if (name == "Challenge")
        {
            s.steerTorque = 6.2f; s.leanDamping = 2.8f; s.slowTopple = 2; s.righting = 9.7f; s.criticalTip = 4; s.counterSteer = 1.35f; s.graceAtStart = .25f; s.graceAtFinish = .1f; s.sprintSteer = 1;
            s.coyoteTime = .08f; s.jumpBuffer = .1f; s.landingKick = 2; s.respawnShield = .7f;
        }
        if (name == "Phase05")                                                    // the approved Phase 05 ride, frame for frame
        {
            s.sprintAccel = 14; s.braking = s.coasting = 7; s.steerTorque = 5.5f; s.turnPerLean = 3.2f; s.leanDamping = 2.6f; s.slowTopple = 1.5f; s.righting = 11; s.toppleLean = .85f;
            s.stableLean = 9; s.criticalLean = 10; s.landingKick = s.edgeHelp = s.fallDepth = s.respawnShield = 0; s.toppleTime = .8f; s.stepRate = 0;                 // the rest is not used at step rate 0
        }
        AssetDatabase.CreateAsset(s, path);
        return s;
    }

    /// Boxes round the arch's legs and top that only the camera notices: triggers on the Ignore Raycast layer, so the ride and its physics never do.
    static void CameraBlockers(D d, Transform deck)
    {
        var at = Matrix4x4.TRS(new Vector3(d.y, d.z, d.x), Quaternion.Euler(0, d.yaw, 0), Vector3.one * d.scale);
        var points = Baker.Parts(d.mesh, 0, at).SelectMany(p => p.mesh.vertices.Select(v => deck.InverseTransformPoint(p.at.MultiplyPoint3x4(v)))).ToArray();
        float leg = points.Max(p => p.y) * .3f, top = leg * 1.8f;
        foreach (var part in new[] { points.Where(p => p.y < leg && p.x < 0), points.Where(p => p.y < leg && p.x > 0), points.Where(p => p.y >= top) })
        {
            var b = new Bounds(part.First(), Vector3.zero); foreach (var p in part) b.Encapsulate(p);
            var box = Child("CameraBlocker", deck, Vector3.zero).gameObject.AddComponent<BoxCollider>(); box.gameObject.layer = 2; box.isTrigger = true; box.center = b.center; box.size = b.size;
            Debug.Log($"CHEESE camera blocker {b}");
        }
    }

    /// Batch entry point: level, then the Mac app.
    /// Unity -batchmode -quit -buildTarget Android -executeMethod Builder.BuildApk : the benchmark APK (debug-signed, not for the store).
    public static void BuildApk()
    {
        var android = UnityEditor.Build.NamedBuildTarget.Android;
        PlayerSettings.SetApplicationIdentifier(android, "com.cheeserider.game");
        PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.Vulkan, GraphicsDeviceType.OpenGLES3 });
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
        PlayerSettings.enableFrameTimingStats = true;                            // GPU times in the report
        BuildLevel();
        EditorUserBuildSettings.androidBuildSubtarget = MobileTextureSubtarget.ASTC;
        var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { ScenePath }, locationPathName = "Build/CheeseRider-benchmark.apk", target = BuildTarget.Android, extraScriptingDefines = new[] { "CHEESE_BENCHMARK" } });
        if (r.summary.result != BuildResult.Succeeded) throw new Exception($"apk build {r.summary.result}, {r.summary.totalErrors} errors");
        Debug.Log("CHEESE apk built");
    }

    public static void BuildApp()
    {
        BuildLevel();
        var r = BuildPipeline.BuildPlayer(new[] { ScenePath }, "Build/CheeseRider.app", BuildTarget.StandaloneOSX, BuildOptions.None);
        if (r.summary.result != BuildResult.Succeeded) throw new Exception($"app build {r.summary.result}, {r.summary.totalErrors} errors");
        Debug.Log("CHEESE app built");
    }

    /// URP asset with HDR, 4x MSAA, soft cascaded shadows and ambient occlusion.
    static void Pipeline()
    {
        const string dir = "Assets/Settings/";
        Directory.CreateDirectory(dir);
        var urp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(dir + "URP.asset");
        if (!urp)
        {
            var renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
            AssetDatabase.CreateAsset(renderer, dir + "Renderer.asset");
            renderer.postProcessData = AssetDatabase.LoadAssetAtPath<PostProcessData>("Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset");
            var ao = ScriptableObject.CreateInstance<ScreenSpaceAmbientOcclusion>();
            ao.name = "SSAO";
            AssetDatabase.AddObjectToAsset(ao, renderer);
            var so = new SerializedObject(ao);
            so.FindProperty("m_Settings.Source").intValue = 0;                   // plain depth, so custom shaders take part
            so.FindProperty("m_Settings.Intensity").floatValue = 1.6f;
            so.FindProperty("m_Settings.Radius").floatValue = .35f;
            so.ApplyModifiedPropertiesWithoutUndo();
            renderer.rendererFeatures.Add(ao);
            EditorUtility.SetDirty(renderer);
            urp = UniversalRenderPipelineAsset.Create(renderer);
            AssetDatabase.CreateAsset(urp, dir + "URP.asset");
        }
        Tune(urp, 4096, 90, 4, 4, 1, 3);
        GraphicsSettings.defaultRenderPipeline = urp;

        const string lite = dir + "Renderer_Mobile.asset";                       // no ambient occlusion: it would draw the whole scene twice
        var mobile = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(lite);
        if (!mobile)
        {
            mobile = ScriptableObject.CreateInstance<UniversalRendererData>(); AssetDatabase.CreateAsset(mobile, lite);
            mobile.postProcessData = AssetDatabase.LoadAssetAtPath<PostProcessData>("Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset"); EditorUtility.SetDirty(mobile);
        }
        UniversalRenderPipelineAsset Phone(string name)
        {
            var a = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>($"{dir}URP_{name}.asset");
            if (!a) AssetDatabase.CreateAsset(a = UniversalRenderPipelineAsset.Create(mobile), $"{dir}URP_{name}.asset");
            return a;
        }
        //                        shadow map, distance, cascades, MSAA, render scale, softness (0 hard, 1 low, 2 medium, 3 high)
        var low = Phone("Low"); Tune(low, 1024, 30, 1, 2, .75f, 0);
        var mid = Phone("Medium"); Tune(mid, 2048, 45, 1, 4, .85f, 1);
        var high = Phone("High"); Tune(high, 2048, 60, 2, 4, 1, 2);
        Levels(new (string, UniversalRenderPipelineAsset, float)[] { ("Low", low, .7f), ("Medium", mid, 1), ("High", high, 1.6f), ("Desktop", urp, 1000) });
    }

    static void Tune(UniversalRenderPipelineAsset a, int map, float distance, int cascades, int msaa, float scale, int soft)
    {
        a.supportsHDR = true; a.msaaSampleCount = msaa; a.shadowDistance = distance; a.shadowCascadeCount = cascades; a.renderScale = scale;
        var u = new SerializedObject(a);
        u.FindProperty("m_MainLightShadowmapResolution").intValue = map;
        u.FindProperty("m_SoftShadowsSupported").boolValue = soft > 0; if (soft > 0 && soft < 3) u.FindProperty("m_SoftShadowQuality").intValue = soft;
        u.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(a); AssetDatabase.SaveAssets();
    }

    /// Replaces the quality list. Desktop keeps the old Ultra level, and its huge LOD bias means it always shows the full meshes.
    static void Levels((string name, UniversalRenderPipelineAsset urp, float bias)[] want)
    {
        var q = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset")[0]);
        var list = q.FindProperty("m_QualitySettings");
        while (list.arraySize > 1) list.DeleteArrayElementAtIndex(0);            // the last one was Ultra, later Desktop
        for (int i = 1; i < want.Length; i++) list.InsertArrayElementAtIndex(0);
        for (int i = 0; i < want.Length; i++)
        {
            var e = list.GetArrayElementAtIndex(i); bool phone = want[i].name != "Desktop";
            e.FindPropertyRelative("name").stringValue = want[i].name;
            e.FindPropertyRelative("customRenderPipeline").objectReferenceValue = want[i].urp;
            e.FindPropertyRelative("lodBias").floatValue = want[i].bias;
            e.FindPropertyRelative("maximumLODLevel").intValue = phone ? 1 : 0;  // phones never load the full meshes onto the screen
        }
        q.FindProperty("m_CurrentQuality").intValue = want.Length - 1;
        var per = q.FindProperty("m_PerPlatformDefaultQuality"); bool android = false;
        for (int i = 0; i < per.arraySize; i++)
        {
            var e = per.GetArrayElementAtIndex(i); string platform = e.FindPropertyRelative("first").stringValue;
            e.FindPropertyRelative("second").intValue = platform == "Android" ? 1 : want.Length - 1; android |= platform == "Android";
        }
        if (!android) throw new Exception("no Android entry in the quality defaults");
        q.ApplyModifiedPropertiesWithoutUndo(); QualitySettings.SetQualityLevel(want.Length - 1, true); AssetDatabase.SaveAssets();
    }

    static void Scenery(D[] items)
    {
        var root = Child("Scenery", null, Vector3.zero);
        foreach (D d in items.Where(d => Isle(d.mesh) || d.mesh == "SM_Balloon"))
        {
            var t = Child(d.mesh, root, new Vector3(d.y, d.z, d.x));
            t.localRotation = Quaternion.Euler(0, d.yaw, 0); t.localScale = Vector3.one * d.scale;
            bool distant = d.scale > 1.5f;
            if (d.mesh == "SM_Balloon") { var drift = t.gameObject.AddComponent<Decor>(); drift.sway = new Vector3(3, 1.1f, 3); drift.period = 14; }
            else Solid(d.mesh, t, distant);
            Baker.Lods(t, d.mesh, lod => Baker.Parts(d.mesh, lod), .45f, !distant, distant);
            if (Isle(d.mesh)) Baker.Water(t, d.mesh);
        }

        var rng = new System.Random(11);
        float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
        for (int i = 0; i < 34; i++)
        {
            float a = R(0, 2 * Mathf.PI), far = R(75, 260);                      // ring around the course, never across it
            var c = Child("Cloud", root, new Vector3(45 + Mathf.Cos(a) * far, R(-4, 40), 40 + Mathf.Sin(a) * far));
            c.localRotation = Quaternion.Euler(0, R(0, 360), 0); c.localScale = Vector3.one * R(1.4f, 2.2f) * (far / 90);
            Model("SM_Cloud" + i % 3, c, c.position);
            foreach (var r in c.GetComponentsInChildren<MeshRenderer>()) r.shadowCastingMode = ShadowCastingMode.Off;
            Baker.Swap(c, "SM_Cloud" + i % 3);
            c.gameObject.AddComponent<Decor>().sway = new Vector3(5, .5f, 5);
            c.GetComponent<Decor>().period = 60;
        }

        var sea = Child("CloudSea", root, new Vector3(45, -17, 40));             // the sea of clouds: full grid, and a light one that is finest near the course
        var seaMat = Asset("CloudSea", "Cheese/Cloud Sea"); seaMat.SetColor("_Horizon", Horizon.gamma);
        seaMat.SetColor("_Lit", Hex("#FFF3E4")); seaMat.SetColor("_Shade", Hex("#8E9BD2"));
        Renderer Sea(string name, int n, float ease)
        {
            const float size = 1100;
            float At(int i) { float u = 2f * i / n - 1; return Mathf.Sign(u) * Mathf.Pow(Mathf.Abs(u), ease) * size / 2; }
            var v = new Vector3[(n + 1) * (n + 1)]; var tri = new int[n * n * 6];
            for (int z = 0, k = 0; z <= n; z++) for (int x = 0; x <= n; x++, k++) v[k] = new Vector3(At(x), 0, At(z));
            for (int z = 0, k = 0; z < n; z++) for (int x = 0; x < n; x++)
            {
                int q = z * (n + 1) + x;
                foreach (int o in new[] { 0, n + 1, 1, 1, n + 1, n + 2 }) tri[k++] = q + o;
            }
            var mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32, vertices = v, triangles = tri, bounds = new Bounds(Vector3.zero, new Vector3(size, 40, size)) };
            AssetDatabase.CreateAsset(mesh, $"Assets/Settings/{name}.asset");
            var go = Child(name, sea, Vector3.zero).gameObject;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = seaMat; r.shadowCastingMode = ShadowCastingMode.Off; return r;
        }
        var g = sea.gameObject.AddComponent<LODGroup>();
        g.SetLODs(new[] { new LOD(.01f, new[] { Sea("CloudSea", 360, 1) }), new LOD(.0001f, new[] { Sea("CloudSea_LOD1", 120, 1.5f) }) }); g.RecalculateBounds();
    }

    static bool Isle(string mesh) => mesh.StartsWith("SM_Isle");

    /// The parts of an island that are not baked: the exact original collision mesh and the windmill's turning sails.
    static void Solid(string mesh, Transform t, bool distant)
    {
        Model(mesh, t, t.position);
        var turn = t.Find("Model"); PrefabUtility.UnpackPrefabInstance(turn.GetChild(0).gameObject, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        foreach (var r in turn.GetComponentsInChildren<MeshRenderer>())
        {
            if (r.name.StartsWith("Hub"))
            {
                var hub = Child("Sails", t, Vector3.zero); hub.position = r.bounds.center;
                Baker.Lods(hub, "SM_Sails", lod => Baker.Parts("SM_Sails", lod), .25f);
                hub.gameObject.AddComponent<Decor>().spin = new Vector3(0, 0, 22);
            }
            if (!r.name.StartsWith("Ground") || distant) { Object.DestroyImmediate(r.gameObject); continue; }
            r.gameObject.AddComponent<MeshCollider>();
            Object.DestroyImmediate(r.GetComponent<MeshFilter>()); Object.DestroyImmediate(r);
        }
    }

    /// Golden hour: low warm sun, cool shadows, haze, bloom and colour grading.
    static void Atmosphere(Camera cam)
    {
        var sun = new GameObject("Sun").AddComponent<Light>();
        sun.type = LightType.Directional; sun.intensity = 2.3f; sun.color = new Color(1, .82f, .60f);
        sun.shadows = LightShadows.Soft; sun.transform.rotation = Quaternion.Euler(32, 112, 0);
        var sky = Asset("Sky", "Cheese/Sky"); sky.SetColor("_Horizon", Horizon.gamma);
        sky.SetColor("_Blush", Hex("#F2CDBE"));
        sky.SetColor("_Mid", Hex("#9CCBE8")); sky.SetColor("_Zenith", Hex("#5E9FD6"));
        RenderSettings.skybox = sky; RenderSettings.sun = sun;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(.60f, .70f, .95f); RenderSettings.ambientEquatorColor = new Color(.68f, .66f, .74f);
        RenderSettings.ambientGroundColor = new Color(.56f, .48f, .50f);
        RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = .0032f; RenderSettings.fogColor = Hex("#C4C3DC");     // cool haze against the warm sky keeps far islands readable

        cam.farClipPlane = 900; cam.allowHDR = true;
        var data = cam.GetUniversalAdditionalCameraData();
        data.renderPostProcessing = true; data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;

        var profile = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(profile, "Assets/Settings/Look.asset");
        T Add<T>() where T : VolumeComponent { var c = profile.Add<T>(true); AssetDatabase.AddObjectToAsset(c, profile); return c; }
        Add<Tonemapping>().mode.value = TonemappingMode.ACES;
        var bloom = Add<Bloom>(); bloom.threshold.value = 1.1f; bloom.intensity.value = .4f; bloom.scatter.value = .68f; bloom.tint.value = new Color(1, .90f, .78f);
        var grade = Add<ColorAdjustments>(); grade.postExposure.value = .30f; grade.contrast.value = 6; grade.saturation.value = 18; grade.colorFilter.value = Color.white; grade.hueShift.value = 0;
        var tint = Add<SplitToning>(); tint.shadows.value = Hex("#7C808C"); tint.highlights.value = Hex("#887F75"); tint.balance.value = 0;   // part of the colour table: free
        var vig = Add<Vignette>(); vig.intensity.value = .22f; vig.smoothness.value = .5f; vig.color.value = new Color(.15f, .06f, .10f); vig.rounded.value = false; vig.center.value = Vector2.one / 2;
        EditorUtility.SetDirty(profile);
        var vol = new GameObject("Look").AddComponent<Volume>();
        vol.isGlobal = true; vol.sharedProfile = profile;
        VolumeProfile Phone(string name, BloomDownscaleMode size, int steps)     // same grade, cheaper glow
        {
            string path = $"Assets/Settings/Look_{name}.asset"; AssetDatabase.DeleteAsset(path); AssetDatabase.SaveAssets();
            AssetDatabase.CopyAsset("Assets/Settings/Look.asset", path);
            var look = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path); look.TryGet(out Bloom b);
            b.downscale.overrideState = b.maxIterations.overrideState = true; b.downscale.value = size; b.maxIterations.value = steps; EditorUtility.SetDirty(b); return look;
        }
        var quality = vol.gameObject.AddComponent<Quality>(); quality.wheel = Object.FindAnyObjectByType<CheeseRider>().wheel; quality.looks = new[] { Phone("Low", BloomDownscaleMode.Quarter, 3), Phone("Medium", BloomDownscaleMode.Quarter, 4), Phone("High", BloomDownscaleMode.Half, 5), profile };

        // blossom petals drifting past the camera
        var p = Particles("Petals", cam.transform, new Vector3(0, 3, 14), "Blossom3", .05f, .10f, 9, .5f, .02f);
        var shape = p.shape; shape.shapeType = ParticleSystemShapeType.Box; shape.scale = new Vector3(34, 14, 30);
        var em = p.emission; em.rateOverTime = 9;
        var vel = p.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
        vel.x = new ParticleSystem.MinMaxCurve(-1.4f, -.5f); vel.y = new ParticleSystem.MinMaxCurve(-.5f, -.1f); vel.z = new ParticleSystem.MinMaxCurve(-.6f, .2f);
        var main = p.main; main.prewarm = true; main.loop = true;
    }

    static ParticleSystem Particles(string name, Transform parent, Vector3 pos, string material, float small, float big, float life, float speed, float gravity)
    {
        var p = Child(name, parent, pos).gameObject.AddComponent<ParticleSystem>();
        var main = p.main;
        main.startSize = new ParticleSystem.MinMaxCurve(small, big); main.startLifetime = life; main.startSpeed = new ParticleSystem.MinMaxCurve(speed * .4f, speed);
        main.gravityModifier = gravity; main.simulationSpace = ParticleSystemSimulationSpace.World; main.maxParticles = 300;
        main.startRotation3D = true;
        var any = new ParticleSystem.MinMaxCurve(0, 2 * Mathf.PI); main.startRotationX = any; main.startRotationY = any; main.startRotationZ = any;
        var em = p.emission; em.rateOverTime = 0;
        var shape = p.shape; shape.shapeType = ParticleSystemShapeType.Hemisphere; shape.radius = .15f; shape.rotation = new Vector3(-90, 0, 0);
        var size = p.sizeOverLifetime; size.enabled = true; size.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.EaseInOut(0, 1, 1, 0));
        var r = p.GetComponent<ParticleSystemRenderer>();
        r.renderMode = ParticleSystemRenderMode.Mesh; r.mesh = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
        r.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>($"Assets/Materials/{material}.mat");
        return p;
    }

    static Transform Child(string name, Transform parent, Vector3 pos)
    {
        var t = new GameObject(name).transform;
        t.SetParent(parent, false); t.localPosition = pos; return t;
    }

    /// Places an FBX under parent facing +Z (Blender +X arrives as Unity -X) and swaps in our materials by slot name.
    static Bounds Model(string name, Transform parent, Vector3 pos)
    {
        var src = AssetDatabase.LoadAssetAtPath<GameObject>(Art + name + ".fbx") ?? throw new Exception("missing model " + name);
        var turn = Child("Model", parent, Vector3.zero);
        turn.localRotation = Quaternion.Euler(0, 90, 0);
        var go = (GameObject)PrefabUtility.InstantiatePrefab(src, turn);
        var rs = go.GetComponentsInChildren<Renderer>();
        foreach (var r in rs)
            r.sharedMaterials = r.sharedMaterials.Select(m => AssetDatabase.LoadAssetAtPath<Material>($"Assets/Materials/{m.name}.mat")
                ?? throw new Exception($"{name}: unknown material slot {m.name}")).ToArray();
        Bounds b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);
        return b;
    }

    static Material Asset(string name, string shader)
    {
        string path = $"Assets/Materials/{name}.mat";
        var sh = Shader.Find(shader) ?? throw new Exception("missing shader " + shader);
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m) { Directory.CreateDirectory("Assets/Materials"); m = new Material(sh); AssetDatabase.CreateAsset(m, path); }
        m.shader = sh; m.enableInstancing = false;                               // the SRP Batcher does this work; instancing never got used
        EditorUtility.SetDirty(m); return m;
    }

    static Color Hex(string s) => ColorUtility.TryParseHtmlString(s, out Color c) ? c : throw new Exception("bad colour " + s);

    static void Hero(Material m, float light = 1)                               // light: less for the cheese, or its gold bleaches to lemon
    {
        m.shader = Shader.Find("Cheese/Hero"); m.SetFloat("_Wrap", .26f * light * light);
        m.SetColor("_Fill", new Color(.57f, .58f, .64f) * light); m.SetColor("_Rim", new Color(1.35f, 1.2f, .97f) * light);     // sRGB; cool fill, warm rim
    }

    static Material Mat(string name, string srgb, float smooth, string tex = null)
    {
        var m = Asset(name, "Universal Render Pipeline/Lit");
        m.SetColor("_BaseColor", Hex(srgb)); m.SetFloat("_Smoothness", smooth);
        m.SetTexture("_BaseMap", tex == null ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(Art + tex + ".png"));
        var bump = tex == null ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(Art + tex + "_N.png");
        m.SetTexture("_BumpMap", bump);
        Key("_NORMALMAP", bump);
        bool matte = smooth < .2f;                                               // no shine to compute: cheaper on phones
        m.SetFloat("_SpecularHighlights", matte ? 0 : 1); m.SetFloat("_EnvironmentReflections", matte ? 0 : 1);
        Key("_SPECULARHIGHLIGHTS_OFF", matte); Key("_ENVIRONMENTREFLECTIONS_OFF", matte);
        return m;
        void Key(string k, bool on) { if (on) m.EnableKeyword(k); else m.DisableKeyword(k); }
    }

    /// Near the path, wood, stone and grass sit at about 130 texels per metre, hero twice that; ASTC on Android.
    static void Textures()
    {
        foreach (string path in Directory.GetFiles(Art, "T_*.png"))
        {
            var ti = (TextureImporter)AssetImporter.GetAtPath(path);
            int size = path.Contains("T_Rock") ? 2048 : path.Contains("T_Wheel") || path.Contains("T_Mouse") ? 1024 : 512;
            ti.textureType = path.EndsWith("_N.png") ? TextureImporterType.NormalMap : TextureImporterType.Default;
            ti.maxTextureSize = size; ti.anisoLevel = path.Contains("T_Wood") ? 4 : 1; ti.mipmapEnabled = true;
            ti.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = "Android", overridden = true, maxTextureSize = size, format = TextureImporterFormat.ASTC_6x6 });
            if (EditorUtility.IsDirty(ti)) ti.SaveAndReimport();
        }
    }

    static void Near(float a, float b, string what) { if (Mathf.Abs(a - b) > .05f) throw new Exception($"{what}: size {a}, expected {b}"); }
}
