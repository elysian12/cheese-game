using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

/// Menu "Cheese": builds one scene per level from Assets/Levels (what) and Assets/Art (made by Tools/make_art.py), and the Mac app.
/// All scenes share the same baked meshes, materials, looks and sounds, so a new level costs only its own layout.
public static class Builder
{
    const string Art = "Assets/Art/", LevelDir = "Assets/Levels/";

    [Serializable] class P { public string name, tag, mesh; public float L, W, x, y, z, yaw, pitch, gap; }
    [Serializable] class D { public string mesh; public float x, y, z, yaw, scale; }
    [Serializable] class Course { public P[] platforms; public D[] scenery; }

    static readonly Color Horizon = new(1f, .62f, .40f); // sky, fog and cloud sea all meet at this colour

    /// One deck ready to be put into the scene, whichever way it was designed.
    class Stop
    {
        public string name, mesh, key; public Vector3 pos; public Quaternion turn; public float length, width, gap, sails, period = 6, phase; public Vector3 slide;
        public int index, joins; public bool shortcut, checkpoint, finish; public D[] props;
    }

    [MenuItem("Cheese/Rebuild levels")]
    public static void BuildLevels()
    {
        NetBuilder.Build();
        PlayerSettings.colorSpace = ColorSpace.Linear;
        PlayerSettings.companyName = PlayerSettings.productName = "Cheese Rider";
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
        Hero(Mat("Cheese", "#F5B63B", .34f), .55f); Hero(Mat("CheeseHole", "#DE9F42", .2f), .55f); Hero(Mat("Scarf", "#DE4A3D", Painted)); Hero(Mat("Lid", "#857B7A", Matte));          // crumbs, the finish arch, eyelids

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

        SeaMeshes(); Looks(); AudioBuilder.Build(); PowerKit(); LookKit();

        var catalog = LevelDesigns.Catalog();
        string all = AssetDatabase.GetAssetPath(catalog); string[] levels = catalog.levels.Select(AssetDatabase.GetAssetPath).ToArray();
        foreach (string file in levels)
        {
            var level = AssetDatabase.LoadAssetAtPath<LevelData>(file);
            var wrong = LevelLayout.Check(level); if (wrong.Count > 0) throw new Exception($"{level.title}: {string.Join("; ", wrong)}");
            BuildScene(LevelDir + level.Scene + ".unity", LevelLayout.Place(level).Select(p => Ready(p)).ToArray(), Isles(level), all, file);
        }
        UiBuilder.Build(); MenuScene();
        EditorBuildSettings.scenes = levels.Select(l => Path.ChangeExtension(l, ".unity")).Prepend(MenuPath).Select(p => new EditorBuildSettingsScene(p, true)).ToArray();
        if (Environment.GetEnvironmentVariable("CHEESE_LEGACY") == "1") Legacy();    // test copies only: the approved Phase 06 course, to compare the ride with its reference
        AssetDatabase.SaveAssets();
        Debug.Log("CHEESE levels built");
    }

    /// Hangs up what tells the player where they are: arch, bunting, lanterns. Decks with the same dressing share one mesh in every level.
    static Stop Ready(Placed p)
    {
        var d = p.deck; var props = new System.Collections.Generic.List<D>(); float l = d.length / 2, w = d.width / 2 + .12f; string kind = "";
        void Lamps(float z) { foreach (int side in new[] { -1, 1 }) props.Add(new D { mesh = "SM_Lantern", x = z, y = side * w, yaw = side < 0 ? 0 : 180, scale = 1 }); }
        if (d.role != LevelData.Role.Plain)
        {
            kind = d.role == LevelData.Role.Finish ? "_finish" : "_checkpoint"; Lamps(-l + .5f); Lamps(l - .5f);
            props.Add(d.role == LevelData.Role.Finish ? new D { mesh = "SM_Finish", scale = 1 } : new D { mesh = $"SM_Bunting_{d.width * 100:0}", x = -l + 1, scale = 1 });
        }
        if (d.takeoff) { kind += "_takeoff"; if (d.role == LevelData.Role.Plain) Lamps(l - .5f); Lamps(l - 1.7f); Lamps(l - 2.9f); }
        else if (d.width < 3 && d.role == LevelData.Role.Plain) { kind = "_narrow"; Lamps(-l + .4f); }
        return new Stop { name = d.name, mesh = p.mesh, key = p.mesh + kind, pos = p.pos, turn = Quaternion.Euler(-p.pitch, p.yaw, 0), length = d.length, width = d.width, gap = p.gap, index = p.index, joins = p.joins, shortcut = p.shortcut,
            checkpoint = d.role == LevelData.Role.Checkpoint, finish = d.role == LevelData.Role.Finish, slide = d.slide, period = d.period, phase = d.phase, sails = d.sails, props = props.ToArray() };
    }

    /// Islands in world space (x forward and y right, as in level.json).
    static D[] Isles(LevelData level)
    {
        var decks = LevelLayout.Place(level);
        return level.isles.Select(i =>
        {
            var p = decks.FirstOrDefault(d => d.deck.name == i.deck) ?? throw new Exception($"{level.title}: island {i.mesh} stands at unknown deck {i.deck}");
            Vector3 at = p.pos + Quaternion.Euler(0, p.yaw, 0) * new Vector3(i.right, i.up, i.forward);
            return new D { mesh = i.mesh, x = at.z, y = at.x, z = at.y, yaw = p.yaw + i.yaw, scale = i.scale };
        }).ToArray();
    }

    const string MenuPath = "Assets/Levels/Menu.unity";
    /// Behind the main menu: one deck with the mouse on its wheel, and the prettiest islands where the menu's camera looks. Same parts, light and quality levels as a real level.
    static void MenuScene()
    {
        D I(string mesh, float right, float up, float ahead, float yaw, float scale = 1) => new() { mesh = mesh.Contains("Balloon") ? mesh : "SM_Isle" + mesh, x = ahead, y = right, z = up, yaw = yaw, scale = scale };
        var lamps = new[] { -1, 1 }.SelectMany(s => new[] { -5.5f, 5.5f }.Select(z => new D { mesh = "SM_Lantern", x = z, y = s * 4.62f, yaw = s < 0 ? 0 : 180, scale = 1 })).ToArray();
        var deck = new Stop { name = "Deck", mesh = "SM_Platform_1200x900", key = "SM_Platform_1200x900_checkpoint", pos = Vector3.zero, turn = Quaternion.identity, length = 12, width = 9, checkpoint = true, props = lamps };
        BuildScene(MenuPath, new[] { deck }, new[] { I("Mill", -13, -3, -24, 20), I("Village", 12, -4, -34, 0), I("GreatWheel", -36, -1, -48, 30), I("Grove", 1, -6, -58, 0), I("Hall", 34, 0, -70, 0, 1.6f), I("Orchard", 24, -3, -20, -30), I("Balloon", -4, 9, -46, 0), I("Balloon", 18, 14, -62, 0), I("Balloon", -24, 12, -36, 0) }, null, null);
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene(); var rider = UnityEngine.Object.FindAnyObjectByType<CheeseRider>(); rider.transform.position = new Vector3(0, .5f, -1.5f); rider.settings = rider.presets[0];
        foreach (var c in new Component[] { rider.GetComponent<TouchInput>(), rider.GetComponent<KeyboardInput>(), rider.cam.GetComponent<RideCamera>() }) UnityEngine.Object.DestroyImmediate(c);
        var stage = new GameObject("Stage").AddComponent<MenuStage>(); stage.rider = rider; stage.cam = rider.cam; EditorSceneManager.SaveScene(scene, MenuPath);
    }

    static void Legacy()
    {
        var level = JsonUtility.FromJson<Course>(File.ReadAllText(Art + "level.json")); int dressed = 0;
        var stops = level.platforms.Select((p, i) =>
        {
            Vector3 pos = new Vector3(p.y, p.z, p.x) / 100; var turn = Quaternion.Euler(-p.pitch, p.yaw, 0); var toDeck = Matrix4x4.TRS(pos, turn, Vector3.one).inverse;
            var on = level.scenery.Where(d => !Isle(d.mesh) && d.mesh != "SM_Balloon" && Mathf.Abs(d.z - p.z / 100) < .01f).Select(d => (d, at: toDeck.MultiplyPoint3x4(new Vector3(d.y, d.z, d.x))))
                .Where(o => Mathf.Abs(o.at.x) < p.W / 200 + .5f && Mathf.Abs(o.at.z) < p.L / 200 + .5f).Select(o => new D { mesh = o.d.mesh, x = o.at.z, y = o.at.x, z = o.at.y, yaw = o.d.yaw - p.yaw, scale = o.d.scale }).ToArray();
            dressed += on.Length;
            return new Stop { name = p.name, mesh = p.mesh, key = p.mesh + "_" + p.name, pos = pos, turn = turn, length = p.L / 100, width = p.W / 100, gap = p.gap / 100, index = i, checkpoint = p.tag == "Checkpoint", finish = p.tag == "Finish", props = on };
        }).ToArray();
        int loose = level.scenery.Count(d => !Isle(d.mesh) && d.mesh != "SM_Balloon"); if (dressed != loose) throw new Exception($"{dressed} of {loose} course props found a deck");
        BuildScene("Assets/Sky.unity", stops, level.scenery, null, null);
    }

    static void BuildScene(string path, Stop[] course, D[] scenery, string catalogPath, string levelPath)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var level = levelPath == null ? null : AssetDatabase.LoadAssetAtPath<LevelData>(levelPath);              // only now: opening a scene unloads assets nobody holds
        foreach (var p in course)
        {
            var go = new GameObject(p.name);
            go.transform.SetPositionAndRotation(p.pos, p.turn);
            var box = go.AddComponent<BoxCollider>();
            box.size = new Vector3(p.width, .4f, p.length); box.center = Vector3.down * .2f;
            var plat = go.AddComponent<Platform>();
            plat.index = p.index; plat.length = p.length; plat.width = p.width; plat.gap = p.gap; plat.checkpoint = p.checkpoint; plat.finish = p.finish; plat.shortcut = p.shortcut; plat.joins = p.joins;
            foreach (var d in p.props.Where(d => d.mesh == "SM_Finish")) CameraBlockers(d, go.transform);
            Baker.Lods(go.transform, p.key, lod => Baker.Parts(p.mesh, lod).Concat(p.props.SelectMany(d => Baker.Parts(d.mesh, lod,
                Matrix4x4.TRS(new Vector3(d.y, d.z, d.x), Quaternion.Euler(0, d.yaw, 0), Vector3.one * d.scale)))).ToList(), .12f);                 // decks switch far away, never where the player lands
            if (p.slide != Vector3.zero) { plat.slider = go.AddComponent<SlidingDeck>(); plat.slider.slide = p.slide; plat.slider.period = p.period; plat.slider.phase = p.phase; }
            if (p.sails != 0) plat.gate = Gate(go.transform, p.sails);
        }

        var rider = new GameObject("Rider").AddComponent<CheeseRider>();
        rider.transform.position = new Vector3(0, .6f, -course[0].length / 2 + 2);
        var cc = rider.GetComponent<CharacterController>();
        cc.radius = .48f; cc.skinWidth = .02f; cc.height = .96f; cc.stepOffset = .15f; cc.minMoveDistance = 0;
        rider.gameObject.AddComponent<KeyboardInput>(); rider.gameObject.AddComponent<TouchInput>();
        rider.presets = new[] { "Casual", "Balanced", "Challenge", "Phase05" }.Select(Preset).ToArray(); rider.settings = rider.presets[level ? 0 : 1];      // Casual for new players; the old reference course keeps Balanced
        rider.leanPivot = Child("LeanPivot", rider.transform, Vector3.down * .5f);
        rider.wheel = Child("Wheel", rider.leanPivot, Vector3.up * .5f);
        var mouse = Child("Mouse", rider.leanPivot, Vector3.up * .985f);
        Bounds w = Model("SM_Cheese", rider.wheel, rider.wheel.position);
        Near(w.size.y, 1, "cheese height"); Near(w.size.x, .42f, "cheese width");
        Bounds m = Model("SM_Mouse", mouse, mouse.position);
        Vector3 back = mouse.position - m.min, front = m.max - mouse.position;
        if (!(back.z > front.z && front.y > .5f)) throw new Exception($"mouse is not facing +Z: {m}"); // tail is the longest side
        Baker.Shade(rider.wheel); Baker.Shade(mouse, rider.wheel);

        var act = rider.gameObject.AddComponent<MouseAnimator>(); act.mouse = mouse; Lids(act);
        Fx(rider.gameObject.AddComponent<Effects>(), mouse);

        rider.cam = new GameObject("Camera") { tag = "MainCamera" }.AddComponent<Camera>();
        rider.cam.fieldOfView = 60; rider.cam.farClipPlane = 600;
        rider.cam.gameObject.AddComponent<AudioListener>();
        const string framing = "Assets/Settings/RideCamera.asset";               // made once, then yours to tune: a rebuild never overwrites it
        if (!AssetDatabase.LoadAssetAtPath<CameraSettings>(framing)) AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<CameraSettings>(), framing);
        var view = rider.cam.gameObject.AddComponent<RideCamera>(); view.rider = rider; view.settings = AssetDatabase.LoadAssetAtPath<CameraSettings>(framing); view.Cut();

        var all = new Bounds(new Vector3(45, 3, 40), Vector3.zero); float clear = 75;                         // the old course's middle
        if (level)
        {
            all = new Bounds(course[0].pos, Vector3.zero); foreach (var p in course) all.Encapsulate(p.pos);
            clear = Mathf.Max(75, new Vector2(all.extents.x, all.extents.z).magnitude + 28);
            var flow = new GameObject("Level").AddComponent<LevelFlow>(); flow.catalog = AssetDatabase.LoadAssetAtPath<LevelCatalog>(catalogPath); flow.level = level; flow.rider = rider;
        }
        Scenery(scenery, new Vector3(all.center.x, Mathf.Min(-17, all.min.y - 15), all.center.z), clear);
        Atmosphere(rider.cam);
        EditorSceneManager.SaveScene(scene, path);
    }

    /// The frame with turning sails over a deck.
    static SailGate Gate(Transform deck, float speed)
    {
        var frame = Child("Frame", deck, Vector3.zero); frame.localRotation = Quaternion.Euler(0, 180, 0);     // axle towards the rider
        Baker.Lods(frame, "SM_SailGate", lod => Baker.Parts("SM_SailGate", lod), .12f);
        var gate = deck.gameObject.AddComponent<SailGate>(); gate.speed = speed; gate.sails = Child("Sails", deck, new Vector3(0, 4.6f, -.25f));
        Baker.Lods(gate.sails, "SM_Sails", lod => Baker.Parts("SM_Sails", lod), .25f);
        var up = Baker.Parts("SM_Sails", 0).SelectMany(p => p.mesh.vertices.Select(p.at.MultiplyPoint3x4)).Where(v => v.y > 1.5f && v.y > Mathf.Abs(v.x)).ToArray();     // the hit test in SailGate must match the model
        if (up.Max(v => v.y) is < 3.6f or > 4.3f || up.Min(v => v.x) is < -1.15f or > -.8f || up.Max(v => v.x) > .3f) throw new Exception($"sails: tip {up.Max(v => v.y)}, cloth {up.Min(v => v.x)} to {up.Max(v => v.x)}");
        return gate;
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
            s.coyoteTime = s.jumpBuffer = .18f; s.landingKick = .3f; s.respawnShield = 1.5f; s.helpAfter = 3;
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
        var points = Baker.Parts(d.mesh, 0, at).SelectMany(p => p.mesh.vertices.Select(p.at.MultiplyPoint3x4)).ToArray();
        float leg = points.Max(p => p.y) * .3f, top = leg * 1.8f;
        foreach (var part in new[] { points.Where(p => p.y < leg && p.x < 0), points.Where(p => p.y < leg && p.x > 0), points.Where(p => p.y >= top) })
        {
            var b = new Bounds(part.First(), Vector3.zero); foreach (var p in part) b.Encapsulate(p);
            var box = Child("CameraBlocker", deck, Vector3.zero).gameObject.AddComponent<BoxCollider>(); box.gameObject.layer = 2; box.isTrigger = true; box.center = b.center; box.size = b.size;
            Debug.Log($"CHEESE camera blocker {b}");
        }
    }

    /// Batch entry point: level, then the Mac app.
    /// Unity -batchmode -quit -buildTarget Android -executeMethod Builder.BuildApk : the test APK, to play and to measure (Benchmark.cs). Debug-signed, an app of its own ("Cheese Rider Test") beside the one from the store, with its own Firebase entry.
    public static void BuildApk() => Test("Build/CheeseRider.apk", "CHEESE_TESTS");

    /// The same test app, but asking for advertisements with the owner's own AdMob ids. Google shows test ads on emulators and on phones listed under AdMob, Settings, Test devices: nowhere else may this app run.
    public static void BuildAdTest() => Test("Build/CheeseRider_AdTest.apk", "CHEESE_TESTS", "CHEESE_REAL_ADS");

    const string Package = "com.cheeserider.game";
    static void Test(string to, params string[] defines)
    {
        string version = PlayerSettings.bundleVersion; PlayerSettings.productName = "Cheese Rider Test"; PlayerSettings.bundleVersion = version + "-test";
        try { PlayerSettings.enableFrameTimingStats = true; Android(to, Package + ".dev", defines); }                // GPU times in the report
        finally { PlayerSettings.productName = "Cheese Rider"; PlayerSettings.bundleVersion = version; Identity(Package); AdIds(false); }
    }

    /// For Google Play: nothing in it that is only for tests, signed with the owner's upload key. Started by Tools/build_store.sh, which takes the password from the Mac's keychain; it is never written down here.
    /// CHEESE_APK=1: the same as an APK, to try exactly this program on an emulator.
    public static void BuildStore()
    {
        string key = Environment.GetEnvironmentVariable("CHEESE_KEY"), word = Environment.GetEnvironmentVariable("CHEESE_KEYPW"); bool apk = Environment.GetEnvironmentVariable("CHEESE_APK") == "1";
        if (!File.Exists(key) || string.IsNullOrEmpty(word)) throw new Exception("No upload key: run Tools/make_upload_key.sh once, then Tools/build_store.sh");
        if (Fusion.NetworkRunner.BuildType != Fusion.NetworkRunner.BuildTypes.Release) throw new Exception("The store build needs Photon's release library: use Tools/build_store.sh");
        PlayerSettings.Android.useCustomKeystore = true; PlayerSettings.Android.keystoreName = key; PlayerSettings.Android.keyaliasName = "upload"; PlayerSettings.Android.keystorePass = PlayerSettings.Android.keyaliasPass = word;
        try { PlayerSettings.enableFrameTimingStats = false; EditorUserBuildSettings.buildAppBundle = !apk; Android(apk ? "Build/CheeseRider_Store.apk" : "Build/CheeseRider.aab", Package); }
        finally { PlayerSettings.Android.useCustomKeystore = false; PlayerSettings.Android.keystoreName = PlayerSettings.Android.keyaliasName = PlayerSettings.Android.keystorePass = PlayerSettings.Android.keyaliasPass = ""; EditorUserBuildSettings.buildAppBundle = false; PlayerSettings.enableFrameTimingStats = true; AssetDatabase.SaveAssets(); }
    }

    static void Android(string to, string package, params string[] defines)
    {
        var android = UnityEditor.Build.NamedBuildTarget.Android;
        PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64; PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)36;      // what Google Play asks for since 31 August 2026
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.Vulkan, GraphicsDeviceType.OpenGLES3 });
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation; PlayerSettings.allowedAutorotateToPortrait = PlayerSettings.allowedAutorotateToPortraitUpsideDown = false; PlayerSettings.allowedAutorotateToLandscapeLeft = PlayerSettings.allowedAutorotateToLandscapeRight = true;
        PlayerSettings.runInBackground = false;                                  // Photon's installer switches it on. With it Unity 6000.6 pauses twice when the player goes to the home screen, forgets its back handler, and the next "back" leaves the game
        UnityEditor.Android.UserBuildSettings.DebugSymbols.level = Unity.Android.Types.DebugSymbolLevel.SymbolTable; UnityEditor.Android.UserBuildSettings.DebugSymbols.format = Unity.Android.Types.DebugSymbolFormat.Zip | Unity.Android.Types.DebugSymbolFormat.IncludeInBundle;      // names for crash reports: Tools/upload_symbols.sh
        BuildLevels(); Icons(); Identity(package); AdIds(defines.Contains("CHEESE_TESTS") && !defines.Contains("CHEESE_REAL_ADS")); if (!GooglePlayServices.PlayServicesResolver.ResolveSync(true)) throw new Exception("The Android libraries for ads and statistics could not be resolved");
        EditorUserBuildSettings.androidBuildSubtarget = MobileTextureSubtarget.ASTC;
        var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = EditorBuildSettings.scenes.Select(x => x.path).ToArray(), locationPathName = to, target = BuildTarget.Android, extraScriptingDefines = defines });
        if (r.summary.result != BuildResult.Succeeded) throw new Exception($"android build {r.summary.result}, {r.summary.totalErrors} errors");
        Debug.Log("CHEESE apk built: " + to);
    }

    /// Package name, and the entry in Firebase that belongs to it (Assets/google-services.json holds both).
    static void Identity(string package)
    {
        PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android, package);
        AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("Firebase.Editor.GenerateXmlFromGoogleServicesJson")).First(t => t != null).GetMethod("ForceJsonUpdate", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic).Invoke(null, new object[] { true });
        AssetDatabase.Refresh(); string all = File.ReadAllText("Assets/google-services.json"), mine = File.ReadAllText("Assets/Plugins/Android/FirebaseApp.androidlib/res/values/google-services.xml");
        var entry = System.Text.RegularExpressions.Regex.Matches(all, "\"mobilesdk_app_id\"\\s*:\\s*\"([^\"]+)\"[^}]*\"package_name\"\\s*:\\s*\"([^\"]+)\"").First(m => m.Groups[2].Value == package).Groups[1].Value;
        if (!mine.Contains(">" + entry + "<")) throw new Exception("Firebase settings of another app: wanted " + package);
    }

    static void Icons()
    {
        Texture2D T(string n) { string p = $"Assets/Icon/{n}.png"; var i = (TextureImporter)AssetImporter.GetAtPath(p); if (i.textureCompression != TextureImporterCompression.Uncompressed || i.mipmapEnabled) { i.textureCompression = TextureImporterCompression.Uncompressed; i.mipmapEnabled = false; i.alphaIsTransparency = true; i.npotScale = TextureImporterNPOTScale.None; i.SaveAndReimport(); } return AssetDatabase.LoadAssetAtPath<Texture2D>(p); }
        var android = UnityEditor.Build.NamedBuildTarget.Android;
        var kind = UnityEditor.Android.AndroidPlatformIconKind.Adaptive; var icons = PlayerSettings.GetPlatformIcons(android, kind); foreach (var i in icons) i.SetTextures(T("back"), T("front")); PlayerSettings.SetPlatformIcons(android, kind, icons);
        PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Unknown, new[] { T("whole") }, IconKind.Any);      // the Mac app
    }

    /// The app id has to stand in the manifest. test: Google's own sample ids. Otherwise the owner's, also while ads are off: the consent question belongs to it.
    static void AdIds(bool test)
    {
        const string path = "Assets/Resources/AdBuild.asset"; var ids = AssetDatabase.LoadAssetAtPath<AdBuild>(path); if (!ids) AssetDatabase.CreateAsset(ids = ScriptableObject.CreateInstance<AdBuild>(), path);
        const string at = "Assets/GoogleMobileAds/Resources/GoogleMobileAdsSettings.asset"; var type = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("GoogleMobileAds.Editor.GoogleMobileAdsSettings")).First(t => t != null);
        var s = AssetDatabase.LoadAssetAtPath<ScriptableObject>(at); if (!s) { Directory.CreateDirectory(Path.GetDirectoryName(at)); AssetDatabase.CreateAsset(s = ScriptableObject.CreateInstance(type), at); }
        var o = new SerializedObject(s); o.FindProperty("adMobAndroidAppId").stringValue = test || ids.appId == "" ? AdBuild.TestApp : ids.appId; o.ApplyModifiedPropertiesWithoutUndo(); AssetDatabase.SaveAssets();
    }

    public static void BuildApp()
    {
        BuildLevels();
        var r = BuildPipeline.BuildPlayer(EditorBuildSettings.scenes, "Build/CheeseRider.app", BuildTarget.StandaloneOSX, BuildOptions.None);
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

    static void Scenery(D[] items, Vector3 middle, float clear)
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
            if (Isle(d.mesh) && Baker.Water(t, d.mesh) && !distant) AudioBuilder.Waterfall(t);
        }

        var rng = new System.Random(11);
        float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
        for (int i = 0; i < 34; i++)
        {
            float a = R(0, 2 * Mathf.PI), far = R(clear, clear + 185);                      // ring around the course, never across it
            var c = Child("Cloud", root, new Vector3(middle.x + Mathf.Cos(a) * far, middle.y + 17 + R(-4, 40), middle.z + Mathf.Sin(a) * far));
            c.localRotation = Quaternion.Euler(0, R(0, 360), 0); c.localScale = Vector3.one * R(1.4f, 2.2f) * (far / 90);
            Model("SM_Cloud" + i % 3, c, c.position);
            foreach (var r in c.GetComponentsInChildren<MeshRenderer>()) r.shadowCastingMode = ShadowCastingMode.Off;
            Baker.Swap(c, "SM_Cloud" + i % 3);
            c.gameObject.AddComponent<Decor>().sway = new Vector3(5, .5f, 5);
            c.GetComponent<Decor>().period = 60;
        }

        var sea = Child("CloudSea", root, middle);             // the sea of clouds: full grid, and a light one that is finest near the course
        Renderer Sea(string name)
        {
            var go = Child(name, sea, Vector3.zero).gameObject;
            go.AddComponent<MeshFilter>().sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>($"Assets/Settings/{name}.asset");
            var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/CloudSea.mat"); r.shadowCastingMode = ShadowCastingMode.Off; return r;
        }
        var g = sea.gameObject.AddComponent<LODGroup>();
        g.SetLODs(new[] { new LOD(.01f, new[] { Sea("CloudSea") }), new LOD(.0001f, new[] { Sea("CloudSea_LOD1") }) }); g.RecalculateBounds();
    }

    static void SeaMeshes()
    {
        var seaMat = Asset("CloudSea", "Cheese/Cloud Sea"); seaMat.SetColor("_Horizon", Horizon.gamma);
        seaMat.SetColor("_Lit", Hex("#FFF3E4")); seaMat.SetColor("_Shade", Hex("#8E9BD2"));
        void Sea(string name, int n, float ease)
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
        }
        Sea("CloudSea", 360, 1); Sea("CloudSea_LOD1", 120, 1.5f);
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

    static VolumeProfile Look(string name) => AssetDatabase.LoadAssetAtPath<VolumeProfile>($"Assets/Settings/Look{name}.asset");

    /// Bloom and colour grading, shared by all levels.
    static void Looks()
    {
        var profile = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(profile, "Assets/Settings/Look.asset");
        T Add<T>() where T : VolumeComponent { var c = profile.Add<T>(true); AssetDatabase.AddObjectToAsset(c, profile); return c; }
        Add<Tonemapping>().mode.value = TonemappingMode.ACES;
        var bloom = Add<Bloom>(); bloom.threshold.value = 1.1f; bloom.intensity.value = .4f; bloom.scatter.value = .68f; bloom.tint.value = new Color(1, .90f, .78f);
        var grade = Add<ColorAdjustments>(); grade.postExposure.value = .30f; grade.contrast.value = 6; grade.saturation.value = 18; grade.colorFilter.value = Color.white; grade.hueShift.value = 0;
        var tint = Add<SplitToning>(); tint.shadows.value = Hex("#7C808C"); tint.highlights.value = Hex("#887F75"); tint.balance.value = 0;   // part of the colour table: free
        var vig = Add<Vignette>(); vig.intensity.value = .22f; vig.smoothness.value = .5f; vig.color.value = new Color(.15f, .06f, .10f); vig.rounded.value = false; vig.center.value = Vector2.one / 2;
        EditorUtility.SetDirty(profile);
        void Phone(string name, BloomDownscaleMode size, int steps)     // same grade, cheaper glow
        {
            string path = $"Assets/Settings/Look_{name}.asset"; AssetDatabase.DeleteAsset(path); AssetDatabase.SaveAssets();
            AssetDatabase.CopyAsset("Assets/Settings/Look.asset", path);
            var look = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path); look.TryGet(out Bloom b);
            b.downscale.overrideState = b.maxIterations.overrideState = true; b.downscale.value = size; b.maxIterations.value = steps; EditorUtility.SetDirty(b);
        }
        Phone("Low", BloomDownscaleMode.Quarter, 3); Phone("Medium", BloomDownscaleMode.Quarter, 4); Phone("High", BloomDownscaleMode.Half, 5);
        AssetDatabase.SaveAssets();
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

        var vol = new GameObject("Look").AddComponent<Volume>();
        vol.isGlobal = true; vol.sharedProfile = Look("");
        var quality = vol.gameObject.AddComponent<Quality>(); quality.wheel = Object.FindAnyObjectByType<CheeseRider>().wheel; quality.looks = new[] { Look("_Low"), Look("_Medium"), Look("_High"), Look("") };

        // blossom petals drifting past the camera
        var p = Particles("Petals", cam.transform, new Vector3(0, 3, 14), "Blossom3", .05f, .10f, 9, .5f, .02f);
        var shape = p.shape; shape.shapeType = ParticleSystemShapeType.Box; shape.scale = new Vector3(34, 14, 30);
        var em = p.emission; em.rateOverTime = 9;
        var vel = p.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
        vel.x = new ParticleSystem.MinMaxCurve(-1.4f, -.5f); vel.y = new ParticleSystem.MinMaxCurve(-.5f, -.1f); vel.z = new ParticleSystem.MinMaxCurve(-.6f, .2f);
        var main = p.main; main.prewarm = true; main.loop = true;
    }

    /// Eyelids for blinking: half a ball over each eye, turned out of sight behind the modelled lid until an eye closes. Places as in Tools/hero.py.
    static void Lids(MouseAnimator act)
    {
        const string path = "Assets/Settings/Lid.asset"; const int around = 14, rows = 6; var v = new List<Vector3> { Vector3.forward }; var tri = new List<int>();
        for (int i = 1; i <= rows; i++) for (int j = 0; j < around; j++) { float a = i * Mathf.PI / 2 / rows, turn = j * 2 * Mathf.PI / around; v.Add(new(Mathf.Sin(a) * Mathf.Cos(turn), Mathf.Sin(a) * Mathf.Sin(turn), Mathf.Cos(a))); }
        for (int j = 0; j < around; j++)
        {
            int k = (j + 1) % around; tri.AddRange(new[] { 0, 1 + j, 1 + k });
            for (int i = 0; i < rows - 1; i++) { int p = 1 + i * around, q = p + around; tri.AddRange(new[] { p + j, q + k, p + k, p + j, q + j, q + k }); }
        }
        int skinned = v.Count;                                                   // then the lashes: a dark arch lying on the lid, so that closed eyes smile
        for (int i = 0; i <= 10; i++) { float u = i / 5f - 1, thick = .085f * (1 - .6f * u * u), mid = -.12f + .36f * (1 - u * u); foreach (float y in new[] { mid - thick, mid + thick }) { float x = .66f * u; v.Add(new Vector3(x, y, Mathf.Sqrt(1 - x * x - y * y)) * 1.04f); } }
        for (int i = 0; i < 10; i++) { int p = skinned + i * 2; tri.AddRange(new[] { p, p + 3, p + 1, p, p + 2, p + 3 }); }
        var m = AssetDatabase.LoadAssetAtPath<Mesh>(path); if (!m) { m = new Mesh(); AssetDatabase.CreateAsset(m, path); }
        m.Clear(); m.SetVertices(v); m.SetNormals(v); m.SetColors(v.Select((_, i) => i < skinned ? Color.white : new Color(.13f, .08f, .07f)).ToList()); m.SetUVs(0, v.Select(_ => Vector2.zero).ToList()); m.SetTriangles(tri, 0); m.RecalculateBounds(); EditorUtility.SetDirty(m);
        var parts = act.mouse.GetComponentsInChildren<Transform>(); var skull = parts.First(p => p.name == "Head"); act.lids = new Renderer[2];
        for (int i = 0; i < 2; i++)
        {
            float side = i == 0 ? -1 : 1; var socket = new GameObject(i == 0 ? "Lid.L" : "Lid.R").transform; socket.SetPositionAndRotation(act.mouse.TransformPoint(side * .083f, .506f, .116f), act.mouse.rotation * Quaternion.Euler(-3.4f, side * 19.5f, 0));
            socket.localScale = new Vector3(.0585f, .0715f, .0505f); socket.SetParent(skull, true);
            var lid = Child("Shell", socket, Vector3.zero).gameObject; lid.AddComponent<MeshFilter>().sharedMesh = m; var r = lid.AddComponent<MeshRenderer>(); r.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Lid.mat"); r.shadowCastingMode = ShadowCastingMode.Off; r.enabled = false; act.lids[i] = r;
        }
        var skin = act.mouse.GetComponentInChildren<SkinnedMeshRenderer>(); var b = skin.localBounds; b.Expand(b.size.magnitude * .5f); skin.localBounds = b;      // arms up must not count as out of view
    }

    /// All effects of the ride. The last number is the most pieces there can ever be: 289 together, at most 241 of them see-through.
    static void Fx(Effects fx, Transform mouse)
    {
        var sprites = Asset("Fx", "Cheese/Fx"); sprites.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Art + "T_Fx.png") ?? throw new Exception("run Tools/make_fx.py"));
        AnimationCurve grow = new(new Keyframe(0, .35f), new Keyframe(.25f, 1), new Keyframe(1, 1.25f)), spread = new(new Keyframe(0, .15f, 0, 3), new Keyframe(1, 1, .3f, 0)), pop = new(new Keyframe(0, .2f), new Keyframe(.18f, 1.25f), new Keyframe(.35f, .95f), new Keyframe(.8f, 1), new Keyframe(1, 0)), away = AnimationCurve.EaseInOut(0, 1, 1, 0), stay = new(new Keyframe(0, 1), new Keyframe(.8f, 1), new Keyframe(1, 0));
        fx.head = mouse.GetComponentsInChildren<Transform>().First(p => p.name == "Head");
        fx.crumbs = Particles("Crumbs", fx.transform, new Vector3(0, -.42f, -.25f), "Cheese", .03f, .08f, .65f, 1.6f, 1); var main = fx.crumbs.main; main.maxParticles = 48;
        fx.dust = Sprites(fx.transform, "Dust", 0, 4, 48, -.05f, grow, true); fx.sparks = Sprites(fx.transform, "Sparks", 4, 2, 64, .35f, away, false); fx.drops = Sprites(fx.transform, "Drops", 12, 1, 16, 1.1f, away, false);
        fx.lines = Sprites(fx.transform, "Lines", 15, 1, 12, 0, stay, true); var r = fx.lines.GetComponent<ParticleSystemRenderer>(); r.renderMode = ParticleSystemRenderMode.Stretch; r.lengthScale = 14; r.velocityScale = 0;
        fx.alert = Sprites(fx.transform, "Alert", 13, 1, 1, 0, pop, false); main = fx.alert.main; main.simulationSpace = ParticleSystemSimulationSpace.Local;
        fx.rings = Sprites(fx.transform, "Rings", 14, 1, 4, 0, spread, true); Flat(fx.rings);
        fx.confetti = Sprites(fx.transform, "Confetti", 8, 4, 96, .32f, stay, false); Flat(fx.confetti);
        var air = fx.confetti.limitVelocityOverLifetime; air.enabled = true; air.limit = .9f; air.dampen = .07f; var spin = fx.confetti.rotationOverLifetime; spin.enabled = true; spin.separateAxes = true; var any = new ParticleSystem.MinMaxCurve(-5, 5); spin.x = any; spin.y = any; spin.z = any;
        var drag = fx.sparks.limitVelocityOverLifetime; drag.enabled = true; drag.limit = .6f; drag.dampen = .06f;
    }

    /// One kind of effect: pictures `first` and on of T_Fx, never more than `most` at a time.
    static ParticleSystem Sprites(Transform parent, string name, int first, int kinds, int most, float gravity, AnimationCurve size, bool fade, string look = "Fx")
    {
        var p = Child(name, parent, Vector3.zero).gameObject.AddComponent<ParticleSystem>(); var m = p.main; m.simulationSpace = ParticleSystemSimulationSpace.World; m.maxParticles = most; m.gravityModifier = gravity; m.startRotation3D = true;
        var em = p.emission; em.rateOverTime = 0; var shape = p.shape; shape.enabled = false; var s = p.sizeOverLifetime; s.enabled = true; s.size = new ParticleSystem.MinMaxCurve(1, size);
        var sheet = p.textureSheetAnimation; sheet.enabled = true; sheet.numTilesX = sheet.numTilesY = 4; sheet.frameOverTime = 0; sheet.startFrame = kinds == 1 ? new ParticleSystem.MinMaxCurve(first / 16f) : new ParticleSystem.MinMaxCurve(first / 16f, (first + kinds - .01f) / 16f);
        if (fade) { var c = p.colorOverLifetime; c.enabled = true; var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0) }, new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(.8f, .4f), new GradientAlphaKey(0, 1) }); c.color = g; }
        var r = p.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>($"Assets/Materials/{look}.mat"); r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; return p;
    }
    static void Flat(ParticleSystem p) { var r = p.GetComponent<ParticleSystemRenderer>(); r.renderMode = ParticleSystemRenderMode.Mesh; r.mesh = Resources.GetBuiltinResource<Mesh>("Quad.fbx"); r.alignment = ParticleSystemRenderSpace.World; }

    /// Without the levels: the sounds and the effects of Cheese Chaos only.
    [MenuItem("Cheese/Rebuild powers")]
    public static void BuildPowers() { AssetDatabase.Refresh(); AudioBuilder.Build(); PowerKit(); AssetDatabase.SaveAssets(); Debug.Log("CHEESE powers built"); }

    /// What Cheese Chaos shows, for all riders together: one prefab in Resources, so no level has to know of it and its shaders are in every build.
    /// At most 136 pieces, 10 puddles, 4 bubbles and 4 glowing rims, and only in a race with powers.
    static void PowerKit()
    {
        var root = new GameObject("PowerFeel"); var feel = root.AddComponent<PowerFeel>(); var kit = Child("Kit", root.transform, Vector3.zero); feel.kit = kit.gameObject;
        const int round = 32; var v = new List<Vector3> { Vector3.up * .075f }; var tri = new List<int>(); float[] rings = { .35f, .62f, .82f, .94f, 1 };       // the puddle: a flat dome of radius 1
        foreach (float r in rings) for (int j = 0; j < round; j++) { float a = j * 2 * Mathf.PI / round; v.Add(new Vector3(Mathf.Cos(a) * r, .075f * (1 - r * r * r * r), Mathf.Sin(a) * r)); }
        for (int j = 0; j < round; j++)
        {
            int k = (j + 1) % round; tri.AddRange(new[] { 0, 1 + k, 1 + j });
            for (int i = 0; i < rings.Length - 1; i++) { int p = 1 + i * round, q = p + round; tri.AddRange(new[] { p + j, p + k, q + k, p + j, q + k, q + j }); }
        }
        var puddle = Keep("Puddle", v, tri, null);
        v = new(); tri = new(); var shine = new List<Color>(); var edge = new (float x, float r, float b)[] { (-.217f, .36f, 0), (-.228f, .515f, 1), (-.11f, .522f, .28f), (.11f, .522f, .28f), (.228f, .515f, 1), (.217f, .36f, 0) };       // round the wheel (radius .5, .42 wide): bright on both edges
        for (int i = 0; i < edge.Length; i++) for (int j = 0; j < round; j++)
        {
            float a = j * 2 * Mathf.PI / round; v.Add(new Vector3(edge[i].x, Mathf.Cos(a) * edge[i].r, Mathf.Sin(a) * edge[i].r)); shine.Add(new Color(edge[i].b, 0, 0));
            if (i > 0) { int p = (i - 1) * round, q = p + round, k = (j + 1) % round; tri.AddRange(new[] { p + j, q + k, q + j, p + j, p + k, q + k }); }
        }
        var rim = Keep("Rim", v, tri, shine);
        var borrowed = GameObject.CreatePrimitive(PrimitiveType.Sphere); var ball = borrowed.GetComponent<MeshFilter>().sharedMesh; Object.DestroyImmediate(borrowed);
        var icon = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI/Sprites/p_slippery.png"); if (!icon) throw new System.Exception("No icon for the traps");
        feel.signs = Enumerable.Range(0, Room.Traps + 2).Select(i => { var o = Child("Sign", kit, Vector3.zero).gameObject.AddComponent<SpriteRenderer>(); o.sprite = icon; o.enabled = false; return o; }).ToArray();
        feel.puddles = Many("Puddle", puddle, Room.Traps + 2); feel.bubbles = Many("Bubble", ball, Room.Most); feel.rims = Many("Rim", rim, Room.Most);

        AnimationCurve away = AnimationCurve.EaseInOut(0, 1, 1, 0), stay = new(new Keyframe(0, 1), new Keyframe(.7f, 1), new Keyframe(1, 0));
        feel.gust = Sprites(kit, "Gust", 15, 1, 64, 0, stay, true); var streak = feel.gust.GetComponent<ParticleSystemRenderer>(); streak.renderMode = ParticleSystemRenderMode.Stretch; streak.lengthScale = 9; streak.velocityScale = 0;
        feel.leaves = Sprites(kit, "Leaves", 12, 1, 24, .25f, stay, false); Flat(feel.leaves); var spin = feel.leaves.rotationOverLifetime; spin.enabled = true; spin.separateAxes = true; var any = new ParticleSystem.MinMaxCurve(-6, 6); spin.x = any; spin.y = any; spin.z = any;
        feel.splash = Sprites(kit, "Splash", 12, 1, 48, 1.1f, away, false);
        PrefabUtility.SaveAsPrefabAsset(root, "Assets/Resources/PowerFeel.prefab"); Object.DestroyImmediate(root);

        Renderer[] Many(string name, Mesh mesh, int n)
        {
            var look = Asset(name, "Cheese/" + name); return Enumerable.Range(0, n).Select(_ =>
            {
                var go = Child(name, kit, Vector3.zero).gameObject; go.AddComponent<MeshFilter>().sharedMesh = mesh; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = look; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
                r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off; r.enabled = false; return (Renderer)r;
            }).ToArray();
        }
        static Mesh Keep(string name, List<Vector3> v, List<int> tri, List<Color> c)
        {
            string path = $"Assets/Settings/{name}.asset"; var m = AssetDatabase.LoadAssetAtPath<Mesh>(path); if (!m) { m = new Mesh(); AssetDatabase.CreateAsset(m, path); }
            m.Clear(); m.SetVertices(v); if (c != null) m.SetColors(c); m.SetTriangles(tri, 0); m.RecalculateNormals(); m.RecalculateBounds(); EditorUtility.SetDirty(m); return m;
        }
    }

    /// Without the levels: the pictures, hats and trails of the wardrobe only.
    [MenuItem("Cheese/Rebuild looks")]
    public static void BuildLooks() { AssetDatabase.Refresh(); Textures(); LookKit(); AssetDatabase.SaveAssets(); Debug.Log("CHEESE looks built"); }

    /// Hats and trails for the wardrobe (Tools/make_cosmetics.py, Tools/make_fx.py), one prefab each in Resources/Looks: loaded only when somebody wears one. The textures must be imported before.
    public static void LookKit()
    {
        const string to = "Assets/Resources/Looks/"; Directory.CreateDirectory("Assets/Baked");
        foreach (var (name, gloss) in new[] { ("Straw", .12f), ("Party", .16f), ("Pilot", .5f), ("Crown", .62f) })
        {
            Hero(Mat("Hat_" + name, "#FFFFFF", gloss, "T_Hat_" + name));
            var stage = new GameObject("Stage").transform; var mouse = Child("Mouse", stage, Vector3.zero); Model("SM_Mouse", mouse, Vector3.zero); var hat = Child("Hat_" + name, stage, Vector3.zero); Model("SM_Hat_" + name, hat, Vector3.zero); Baker.Shade(hat, mouse);
            hat.SetParent(mouse.GetComponentsInChildren<Transform>().First(p => p.name == "Head"), true); hat.SetParent(null, false);      // keeps its place relative to the bone, as modelled: right in every pose
            if (hat.GetComponentInChildren<Collider>()) throw new Exception("a hat must not have a collider"); PrefabUtility.SaveAsPrefabAsset(hat.gameObject, to + hat.name + ".prefab"); Object.DestroyImmediate(hat.gameObject); Object.DestroyImmediate(stage.gameObject);
        }

        Asset("Trail", "Cheese/Fx").SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Art + "T_Trail.png") ?? throw new Exception("run Tools/make_fx.py")); var rainbow = Asset("Rainbow", "Cheese/Fx"); rainbow.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Art + "T_Rainbow.png"));
        AnimationCurve pop = new(new Keyframe(0, .3f), new Keyframe(.2f, 1), new Keyframe(.75f, 1), new Keyframe(1, 0)), grow = new(new Keyframe(0, .4f), new Keyframe(.6f, 1), new Keyframe(.94f, 1.12f), new Keyframe(1, 0)), away = AnimationCurve.EaseInOut(0, 1, 1, 0);
        Color32 white = new(255, 255, 255, 235);
        Bits("Petals", 0, 4, 36, .12f, pop, t => { t.rate = 38; t.small = .10f; t.big = .17f; t.life = .75f; t.rise = .55f; t.tints = new[] { white, new Color32(255, 226, 234, 235) }; });
        Bits("Bubbles", 4, 4, 24, -.04f, grow, t => { t.rate = 24; t.small = .07f; t.big = .17f; t.life = .8f; t.rise = .35f; t.tints = new Color32[] { new(255, 255, 255, 215), new(214, 240, 255, 215), new(255, 226, 244, 215) }; });
        Bits("Stars", 8, 4, 40, .05f, away, t => { t.rate = 46; t.small = .08f; t.big = .17f; t.life = .7f; t.rise = .4f; t.tints = new Color32[] { new(255, 255, 255, 255), new(255, 236, 150, 255), new(200, 226, 255, 255) }; });
        var band = Kit("Rainbow", out var trail); var b = trail.ribbon = Child("Ribbon", band, Vector3.zero).gameObject.AddComponent<TrailRenderer>(); trail.life = .42f; b.sharedMaterial = rainbow; b.time = trail.life; b.minVertexDistance = .12f; b.alignment = LineAlignment.TransformZ; b.textureMode = LineTextureMode.Stretch;
        b.widthMultiplier = .32f; b.widthCurve = new(new Keyframe(0, .8f), new Keyframe(.15f, 1), new Keyframe(1, .55f)); b.numCapVertices = 0; b.shadowCastingMode = ShadowCastingMode.Off; b.receiveShadows = false; b.emitting = false;
        var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0) }, new[] { new GradientAlphaKey(.8f, 0), new GradientAlphaKey(.6f, .5f), new GradientAlphaKey(0, 1) }); b.colorGradient = g; Done(band);

        void Bits(string name, int first, int kinds, int most, float gravity, AnimationCurve size, Action<WheelTrail> set) { var o = Kit(name, out var t); t.bits = Sprites(o, "Bits", first, kinds, most, gravity, size, false, "Trail"); set(t); var spin = t.bits.rotationOverLifetime; spin.enabled = name != "Bubbles"; spin.z = new ParticleSystem.MinMaxCurve(-2.5f, 2.5f); Done(o); }
        static Transform Kit(string name, out WheelTrail t) { t = new GameObject("Trail_" + name).AddComponent<WheelTrail>(); return t.transform; }
        static void Done(Transform o) { PrefabUtility.SaveAsPrefabAsset(o.gameObject, to + o.name + ".prefab"); Object.DestroyImmediate(o.gameObject); }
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
        foreach (string path in Directory.GetFiles(Art, "T_*.png").Concat(Directory.GetFiles("Assets/Resources/Looks", "T_*.png")))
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
