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
        foreach (string n in new[] { "T_Wood_N", "T_Cheese_N", "T_Rock_N", "T_Grass_N" })
        {
            var ti = (TextureImporter)AssetImporter.GetAtPath(Art + n + ".png");
            if (ti.textureType == TextureImporterType.NormalMap) continue;
            ti.textureType = TextureImporterType.NormalMap; ti.SaveAndReimport();
        }
        // Slot names from make_art.py and make_scenery.py (linear colours).
        Mat("Wood", Color.white, .22f, "T_Wood"); Mat("Cheese", Color.white, .5f, "T_Cheese");
        Mat("Rock", Color.white, .1f, "T_Rock"); Mat("Grass", Color.white, .05f, "T_Grass");
        Mat("CheeseHole", new Color(.80f, .36f, .05f), .4f); Mat("Fur", new Color(.33f, .30f, .30f), .1f);
        Mat("Belly", new Color(.80f, .72f, .64f), .1f); Mat("Pink", new Color(.85f, .38f, .38f), .4f);
        Mat("Black", new Color(.01f, .01f, .012f), .85f); Mat("White", new Color(.9f, .9f, .9f), .7f);
        Mat("Scarf", new Color(.65f, .04f, .04f), .2f); Mat("Iron", new Color(.05f, .05f, .06f), .55f);
        Mat("Dirt", new Color(.30f, .17f, .09f), .05f); Mat("Trunk", new Color(.22f, .12f, .07f), .1f);
        Mat("Plaster", new Color(.82f, .72f, .56f), .1f); Mat("Roof", new Color(.50f, .10f, .06f), .25f);
        Mat("Glow", new Color(1f, .66f, .25f), .5f, null, new Color(1f, .42f, .10f) * 2.4f);
        foreach (var (n, c) in new[] { ("Cloth", new Color(.88f, .80f, .66f)), ("Red", new Color(.70f, .07f, .05f)), ("Cream", new Color(.92f, .80f, .58f)), ("Teal", new Color(.06f, .38f, .42f)), ("Yellow", new Color(.95f, .62f, .08f)) })
            Mat(n, c, .2f).SetFloat("_Cull", 0);
        foreach (var (n, c, wind) in new[] {
            ("Blade1", new Color(.30f, .46f, .09f), .12f), ("Blade2", new Color(.50f, .60f, .15f), .12f),
            ("Leaf1", new Color(.12f, .27f, .05f), .05f), ("Leaf2", new Color(.24f, .42f, .08f), .05f), ("Leaf3", new Color(.50f, .58f, .13f), .05f),
            ("Blossom1", new Color(.62f, .20f, .28f), .05f), ("Blossom2", new Color(.86f, .40f, .46f), .05f), ("Blossom3", new Color(.96f, .66f, .64f), .05f) })
        {
            var leaf = Asset(n, "Cheese/Foliage"); leaf.SetColor("_BaseColor", c.gamma); leaf.SetFloat("_Wind", wind);
        }
        Asset("Water", "Cheese/Waterfall"); Asset("Cloud", "Cheese/Cloud").SetColor("_Horizon", Horizon.gamma);

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var level = JsonUtility.FromJson<Course>(File.ReadAllText(Art + "level.json"));
        var course = level.platforms;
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
        }

        var rider = new GameObject("Rider").AddComponent<CheeseRider>();
        rider.transform.position = new Vector3(0, .6f, -course[0].L / 200 + 2);
        var cc = rider.GetComponent<CharacterController>();
        cc.radius = .48f; cc.skinWidth = .02f; cc.height = .96f; cc.stepOffset = .15f; cc.minMoveDistance = 0;
        rider.leanPivot = Child("LeanPivot", rider.transform, Vector3.down * .5f);
        rider.wheel = Child("Wheel", rider.leanPivot, Vector3.up * .5f);
        rider.mouse = Child("Mouse", rider.leanPivot, Vector3.up * .985f);
        Bounds w = Model("SM_Cheese", rider.wheel, rider.wheel.position);
        Near(w.size.y, 1, "cheese height"); Near(w.size.x, .42f, "cheese width");
        Bounds m = Model("SM_Mouse", rider.mouse, rider.mouse.position);
        Vector3 back = rider.mouse.position - m.min, front = m.max - rider.mouse.position;
        if (!(back.z > front.z && front.y > .5f)) throw new Exception($"mouse is not facing +Z: {m}"); // tail is the longest side

        rider.crumbs = Particles("Crumbs", rider.transform, new Vector3(0, -.42f, -.25f), "Cheese", .035f, .09f, .7f, 1.6f, 1);
        rider.puff = Particles("Puff", rider.transform, new Vector3(0, -.45f, 0), "Cream", .05f, .12f, .5f, 2.4f, .6f);

        rider.cam = new GameObject("Camera") { tag = "MainCamera" }.AddComponent<Camera>();
        rider.cam.fieldOfView = 60; rider.cam.farClipPlane = 600;
        rider.cam.transform.SetPositionAndRotation(rider.transform.position + new Vector3(0, 2.5f, -5), Quaternion.Euler(16, 0, 0));
        rider.cam.gameObject.AddComponent<AudioListener>();

        Scenery(level.scenery);
        Atmosphere(rider.cam);

        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        AssetDatabase.SaveAssets();
        Debug.Log("CHEESE level built");
    }

    /// Batch entry point: level, then the Mac app.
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
        urp.supportsHDR = true; urp.msaaSampleCount = 4; urp.shadowDistance = 90; urp.shadowCascadeCount = 4;
        var u = new SerializedObject(urp);
        u.FindProperty("m_MainLightShadowmapResolution").intValue = 4096;
        u.FindProperty("m_SoftShadowsSupported").boolValue = true;
        u.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(urp); AssetDatabase.SaveAssets();
        GraphicsSettings.defaultRenderPipeline = urp;
        for (int i = 0; i < QualitySettings.names.Length; i++) { QualitySettings.SetQualityLevel(i, false); QualitySettings.renderPipeline = urp; }
    }

    static void Scenery(D[] items)
    {
        var root = Child("Scenery", null, Vector3.zero);
        foreach (D d in items)
        {
            var t = Child(d.mesh, root, new Vector3(d.y, d.z, d.x));
            t.localRotation = Quaternion.Euler(0, d.yaw, 0); t.localScale = Vector3.one * d.scale;
            Model(d.mesh, t, t.position);
            foreach (var r in t.GetComponentsInChildren<MeshRenderer>())
            {
                if (r.name.StartsWith("Ground") && d.scale < 1.5f) r.gameObject.AddComponent<MeshCollider>();
                if (r.name.StartsWith("Water") || d.scale > 1.5f) r.shadowCastingMode = ShadowCastingMode.Off;
                if (!r.name.StartsWith("Hub")) continue;
                var hub = Child("Sails", t, Vector3.zero);
                hub.position = r.bounds.center;
                Model("SM_Sails", hub, hub.position);
                hub.gameObject.AddComponent<Decor>().spin = new Vector3(0, 0, 22);
            }
            if (d.mesh == "SM_Balloon") t.gameObject.AddComponent<Decor>().sway = new Vector3(1.5f, .9f, 1.5f);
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
            c.gameObject.AddComponent<Decor>().sway = new Vector3(5, .5f, 5);
            c.GetComponent<Decor>().period = 60;
        }

        const int n = 360; const float size = 1100;                              // the sea of clouds
        var v = new Vector3[(n + 1) * (n + 1)]; var tri = new int[n * n * 6];
        for (int z = 0, k = 0; z <= n; z++) for (int x = 0; x <= n; x++, k++) v[k] = new Vector3((float)x / n - .5f, 0, (float)z / n - .5f) * size;
        for (int z = 0, k = 0; z < n; z++) for (int x = 0; x < n; x++)
        {
            int q = z * (n + 1) + x;
            foreach (int o in new[] { 0, n + 1, 1, 1, n + 1, n + 2 }) tri[k++] = q + o;
        }
        var mesh = new Mesh { name = "CloudSea", indexFormat = IndexFormat.UInt32, vertices = v, triangles = tri, bounds = new Bounds(Vector3.zero, new Vector3(size, 40, size)) };
        AssetDatabase.CreateAsset(mesh, "Assets/Settings/CloudSea.asset");
        var sea = Child("CloudSea", root, new Vector3(45, -17, 40)).gameObject;
        sea.AddComponent<MeshFilter>().sharedMesh = mesh;
        var sr = sea.AddComponent<MeshRenderer>();
        sr.sharedMaterial = Asset("CloudSea", "Cheese/Cloud Sea"); sr.sharedMaterial.SetColor("_Horizon", Horizon.gamma);
        sr.shadowCastingMode = ShadowCastingMode.Off;
    }

    /// Golden hour: low warm sun, cool shadows, haze, bloom and colour grading.
    static void Atmosphere(Camera cam)
    {
        var sun = new GameObject("Sun").AddComponent<Light>();
        sun.type = LightType.Directional; sun.intensity = 2.1f; sun.color = new Color(1, .84f, .64f);
        sun.shadows = LightShadows.Soft; sun.transform.rotation = Quaternion.Euler(32, 112, 0);
        var sky = Asset("Sky", "Cheese/Sky"); sky.SetColor("_Horizon", Horizon.gamma);
        RenderSettings.skybox = sky; RenderSettings.sun = sun;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(.70f, .78f, .95f); RenderSettings.ambientEquatorColor = new Color(.80f, .70f, .70f);
        RenderSettings.ambientGroundColor = new Color(.62f, .52f, .54f);
        RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = .0036f; RenderSettings.fogColor = Horizon.gamma;

        cam.farClipPlane = 900; cam.allowHDR = true;
        var data = cam.GetUniversalAdditionalCameraData();
        data.renderPostProcessing = true; data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;

        var profile = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(profile, "Assets/Settings/Look.asset");
        T Add<T>() where T : VolumeComponent { var c = profile.Add<T>(true); AssetDatabase.AddObjectToAsset(c, profile); return c; }
        Add<Tonemapping>().mode.value = TonemappingMode.ACES;
        var bloom = Add<Bloom>(); bloom.threshold.value = 1.05f; bloom.intensity.value = .55f; bloom.scatter.value = .68f; bloom.tint.value = new Color(1, .90f, .78f);
        var grade = Add<ColorAdjustments>(); grade.postExposure.value = .35f; grade.contrast.value = 6; grade.saturation.value = 10; grade.colorFilter.value = Color.white; grade.hueShift.value = 0;
        var vig = Add<Vignette>(); vig.intensity.value = .22f; vig.smoothness.value = .5f; vig.color.value = new Color(.15f, .06f, .10f); vig.rounded.value = false; vig.center.value = Vector2.one / 2;
        EditorUtility.SetDirty(profile);
        var vol = new GameObject("Look").AddComponent<Volume>();
        vol.isGlobal = true; vol.sharedProfile = profile;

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
        var rs = go.GetComponentsInChildren<MeshRenderer>();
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
        m.shader = sh; m.enableInstancing = true;
        EditorUtility.SetDirty(m); return m;
    }

    static Material Mat(string name, Color linear, float smooth, string tex = null, Color? glow = null)
    {
        var m = Asset(name, "Universal Render Pipeline/Lit");
        m.SetColor("_BaseColor", linear.gamma); m.SetFloat("_Smoothness", smooth);
        if (tex != null)
        {
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Art + tex + ".png"));
            m.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Art + tex + "_N.png")); m.EnableKeyword("_NORMALMAP");
        }
        if (glow != null) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", glow.Value); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None; }
        return m;
    }

    static void Near(float a, float b, string what) { if (Mathf.Abs(a - b) > .05f) throw new Exception($"{what}: size {a}, expected {b}"); }
}
