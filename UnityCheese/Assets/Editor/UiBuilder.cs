using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.U2D;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// Builds the whole interface from the pictures in Assets/UI/Sprites: font assets, atlas, the small prefabs everything is made of (Assets/UI/Prefabs) and the one that holds every page (Resources/UI).
/// One unit is 1/720 of the screen's height. The narrowest screen is 960 units wide (4:3), the widest 1600 (20:9).
public static class UiBuilder
{
    const string Dir = "Assets/UI/", Pics = Dir + "Sprites/", Parts = Dir + "Prefabs/";
    static readonly Color Ink = Hex("#4E2A12"), Brown = Hex("#7A4E2B"), Cream = Hex("#FFF3D6"), Sky = Hex("#8FD3F5");
    static Color Hex(string s) { ColorUtility.TryParseHtmlString(s, out var c); return c; }
    static TMP_FontAsset big, text; static Material outlined;
    static UiButton button, round; static UiRow slide, flip, choose, press; static MapNode node; static LevelCatalog catalog; static Brand brand;
    static Sprite S(string n) => AssetDatabase.LoadAssetAtPath<Sprite>($"{Pics}{n}.png") ?? throw new Exception("no sprite " + n);

    [Serializable] class Cut { public string name; public float[] border; } [Serializable] class Cuts { public Cut[] items; }

    [MenuItem("Cheese/Rebuild interface")]
    public static void Build()
    {
        Directory.CreateDirectory(Parts); AssetDatabase.Refresh(); Sprites(); Fonts();
        catalog = AssetDatabase.LoadAssetAtPath<LevelCatalog>("Assets/Levels/Catalog.asset"); const string b = Dir + "Brand.asset";
        if (!AssetDatabase.LoadAssetAtPath<Brand>(b)) AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<Brand>(), b); brand = AssetDatabase.LoadAssetAtPath<Brand>(b); PlayerSettings.productName = brand.title;
        PlayerSettings.Android.renderOutsideSafeArea = true;
        Pieces(); Root(); AssetDatabase.SaveAssets(); Debug.Log("CHEESE interface built");
    }

    // ---------- pictures and letters ----------
    static void Sprites()
    {
        var cuts = JsonUtility.FromJson<Cuts>(File.ReadAllText(Pics + "sprites.json")).items.ToDictionary(c => c.name, c => new Vector4(c.border[0], c.border[1], c.border[2], c.border[3]));
        foreach (string f in Directory.GetFiles(Pics, "*.png"))
        {
            var a = (TextureImporter)AssetImporter.GetAtPath(f); string n = Path.GetFileNameWithoutExtension(f); var edge = cuts.TryGetValue(n, out var v) ? v : Vector4.zero;
            if (a.textureType == TextureImporterType.Sprite && a.spriteBorder == edge && a.spritePixelsPerUnit == 200) continue;
            a.textureType = TextureImporterType.Sprite; a.spriteImportMode = SpriteImportMode.Single; a.spritePixelsPerUnit = 200; a.spriteBorder = edge; a.mipmapEnabled = false; a.alphaIsTransparency = true; a.wrapMode = TextureWrapMode.Clamp; a.textureCompression = TextureImporterCompression.Uncompressed;     // the atlas is what gets compressed
            var s = new TextureImporterSettings(); a.ReadTextureSettings(s); s.spriteMeshType = SpriteMeshType.FullRect; s.spriteGenerateFallbackPhysicsShape = false; a.SetTextureSettings(s); a.SaveAndReimport();
        }
        EditorSettings.spritePackerMode = SpritePackerMode.SpriteAtlasV2; const string path = Dir + "UI.spriteatlasv2"; if (File.Exists(path)) return;
        var atlas = new SpriteAtlasAsset(); atlas.Add(new[] { AssetDatabase.LoadAssetAtPath<Object>(Pics.TrimEnd('/')) }); SpriteAtlasAsset.Save(atlas, path); AssetDatabase.ImportAsset(path);
        var i = (SpriteAtlasImporter)AssetImporter.GetAtPath(path); i.packingSettings = new SpriteAtlasPackingSettings { enableRotation = false, enableTightPacking = false, padding = 4 }; i.textureSettings = new SpriteAtlasTextureSettings { filterMode = FilterMode.Bilinear, generateMipMaps = false, sRGB = true };
        i.SetPlatformSettings(new TextureImporterPlatformSettings { name = "Android", overridden = true, maxTextureSize = 2048, format = TextureImporterFormat.ASTC_5x5, compressionQuality = 50 }); i.SetPlatformSettings(new TextureImporterPlatformSettings { name = "DefaultTexturePlatform", maxTextureSize = 2048, textureCompression = TextureImporterCompression.CompressedHQ }); i.SaveAndReimport();
    }

    static void Fonts()
    {
        big = Font("Baloo2-ExtraBold"); text = Font("Baloo2-SemiBold"); string path = Dir + "Fonts/Outlined.mat"; outlined = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!outlined)
        {
            outlined = new Material(big.material) { name = "Outlined" }; outlined.EnableKeyword("OUTLINE_ON"); outlined.EnableKeyword("UNDERLAY_ON"); outlined.SetColor("_OutlineColor", Ink); outlined.SetFloat("_OutlineWidth", .3f); outlined.SetFloat("_FaceDilate", .3f);
            outlined.SetColor("_UnderlayColor", Ink); outlined.SetFloat("_UnderlayOffsetY", -.7f); outlined.SetFloat("_UnderlayDilate", .5f); outlined.SetFloat("_UnderlaySoftness", 0); AssetDatabase.CreateAsset(outlined, path);
        }
        var s = new SerializedObject(AssetDatabase.LoadAssetAtPath<TMP_Settings>("Assets/TextMesh Pro/Resources/TMP Settings.asset")); s.FindProperty("m_defaultFontAsset").objectReferenceValue = text; s.FindProperty("m_defaultSpriteAsset").objectReferenceValue = null; s.FindProperty("m_enableEmojiSupport").boolValue = false; s.ApplyModifiedPropertiesWithoutUndo();
    }

    static TMP_FontAsset Font(string name)
    {
        string path = $"{Dir}Fonts/{name} SDF.asset"; var f = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path); if (f) return f;
        f = TMP_FontAsset.CreateFontAsset(AssetDatabase.LoadAssetAtPath<Font>($"{Dir}Fonts/{name}.ttf"), 72, 9, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, false);
        string all = new(Enumerable.Range(32, 95).Concat(Enumerable.Range(161, 95)).Select(c => (char)c).Concat("–—‘’“”•…™−").ToArray()); f.TryAddCharacters(all, out string missing); if (!string.IsNullOrEmpty(missing)) Debug.Log($"CHEESE {name} has no {missing}");
        f.atlasPopulationMode = AtlasPopulationMode.Static; AssetDatabase.CreateAsset(f, path); f.atlasTexture.name = name + " Atlas"; f.material.name = name + " Material"; f.material.shader = Shader.Find("TextMeshPro/Mobile/Distance Field");
        AssetDatabase.AddObjectToAsset(f.atlasTexture, f); AssetDatabase.AddObjectToAsset(f.material, f); EditorUtility.SetDirty(f); AssetDatabase.SaveAssets(); AssetDatabase.ImportAsset(path); return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
    }

    // ---------- shorthand. at: where on the parent (0,0 bottom left to 1,1 top right), also the point of the thing itself that goes there ----------
    static readonly Vector2 Mid = new(.5f, .5f), Up = new(.5f, 1), Low = new(.5f, 0), West = new(0, .5f), East = new(1, .5f), NW = new(0, 1), NE = new(1, 1), SW = new(0, 0), SE = new(1, 0);
    static RectTransform Box(Transform parent, string name, Vector2 at, float x, float y, float w, float h, Vector2? own = null)
    {
        var t = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>(); t.gameObject.layer = 5; t.SetParent(parent, false); t.anchorMin = t.anchorMax = at; t.pivot = own ?? at; t.anchoredPosition = new Vector2(x, y); t.sizeDelta = new Vector2(w, h); return t;
    }
    /// Fills its parent, less these margins.
    static RectTransform Fill(Transform parent, string name, float l = 0, float r = 0, float t = 0, float b = 0) { var x = Box(parent, name, Mid, 0, 0, 0, 0); Stretch(x, l, r, t, b); return x; }
    static void Stretch(RectTransform x, float l = 0, float r = 0, float t = 0, float b = 0) { x.anchorMin = Vector2.zero; x.anchorMax = Vector2.one; x.offsetMin = new Vector2(l, b); x.offsetMax = new Vector2(-r, -t); }
    static Image Pic(RectTransform t, string sprite, Color? c = null, bool hit = false) { var i = t.gameObject.AddComponent<Image>(); i.sprite = S(sprite); i.color = c ?? Color.white; i.raycastTarget = hit; i.type = i.sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple; return i; }
    static TextMeshProUGUI Words(RectTransform t, string s, float size, Color c, bool head = false, TextAlignmentOptions how = TextAlignmentOptions.Center, bool line = false, bool wrap = true)
    {
        var x = t.gameObject.AddComponent<TextMeshProUGUI>(); x.font = head || line ? big : text; if (line) x.fontSharedMaterial = outlined; x.text = s; x.fontSize = size; x.color = c; x.alignment = how; x.raycastTarget = false; x.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap; x.lineSpacing = -22; return x;
    }
    static void Shrink(TMP_Text t, float least) { t.enableAutoSizing = true; t.fontSizeMin = least; t.fontSizeMax = t.fontSize; }
    static T Keep<T>(T made, string name) where T : Component { string p = $"{Parts}{name}.prefab"; PrefabUtility.SaveAsPrefabAsset(made.gameObject, p); Object.DestroyImmediate(made.gameObject); return AssetDatabase.LoadAssetAtPath<GameObject>(p).GetComponent<T>(); }
    static T New<T>(T prefab, Transform parent, string name, Vector2 at, float x, float y, float w = 0, float h = 0) where T : Component
    {
        var o = (GameObject)PrefabUtility.InstantiatePrefab(prefab.gameObject, parent); o.name = name; var t = (RectTransform)o.transform; t.anchorMin = t.anchorMax = t.pivot = at; t.pivot = Mid; if (w > 0) t.sizeDelta = new Vector2(w, h); t.anchoredPosition = new Vector2(x + (.5f - at.x) * t.sizeDelta.x, y + (.5f - at.y) * t.sizeDelta.y); return o.GetComponent<T>();
    }
    static bool Pale(string tone) => tone is "gold" or "cream" or "grey";
    static UiButton Press(Transform parent, string name, string tone, string label, string icon, Vector2 at, float x, float y, float w, float h, float size = 30)
    {
        var b = New(button, parent, name, at, x, y, w, h); b.image.sprite = S("btn_" + tone); b.label.text = label; b.label.fontSize = b.label.fontSizeMax = size; Color c = Pale(tone) ? Ink : Cream; b.label.color = c; if (!Pale(tone)) b.label.fontSharedMaterial = outlined; b.icon.color = c; b.icon.gameObject.SetActive(icon != null);
        if (icon != null) { b.icon.sprite = S("i_" + icon); float s = Mathf.Min(h * .5f, 46); b.icon.rectTransform.sizeDelta = new Vector2(s, s); b.icon.rectTransform.anchoredPosition = new Vector2(20 + s / 2, 5); b.label.rectTransform.offsetMin = new Vector2(24 + s, 10); }
        return b;
    }
    static UiButton Disc(Transform parent, string name, string tone, string icon, Vector2 at, float x, float y, float d, Cue sound = Cue.Click)
    { var b = New(round, parent, name, at, x, y, d, d); b.image.sprite = S("round_" + tone); b.icon.sprite = S("i_" + icon); b.icon.color = Pale(tone) ? Ink : Cream; b.sound = sound; return b; }

    // ---------- the pieces ----------
    static UiButton Blank(string name, string sprite, float w, float h)
    {
        var t = Box(null, name, Mid, 0, 0, w, h); var b = t.gameObject.AddComponent<UiButton>(); b.image = Pic(t, sprite, null, true); b.targetGraphic = b.image; b.transition = Selectable.Transition.ColorTint; b.navigation = new Navigation { mode = Navigation.Mode.None };
        var c = ColorBlock.defaultColorBlock; c.pressedColor = new Color(.9f, .86f, .8f); c.highlightedColor = c.selectedColor = Color.white; c.disabledColor = new Color(1, 1, 1, 1); c.fadeDuration = .05f; b.colors = c; return b;
    }

    static void Pieces()
    {
        var b = Blank("Button", "btn_gold", 300, 84); b.icon = Pic(Box(b.transform, "Icon", West, 40, 5, 42, 42, Mid), "i_play", Ink); b.label = Words(Fill(b.transform, "Label", 18, 18, 6, 14), "Button", 30, Ink, true, wrap: false); Shrink(b.label, 16); button = Keep(b, "Button");
        var r = Blank("Round", "round_cream", 76, 76); r.icon = Pic(Fill(r.transform, "Icon", 0, 0), "i_pause", Ink); r.icon.rectTransform.anchorMin = new Vector2(.25f, .28f); r.icon.rectTransform.anchorMax = new Vector2(.75f, .78f); round = Keep(r, "Round");

        UiRow Row(string name, float labelTo) { var t = Box(null, name, Mid, 0, 0, 640, 74); Pic(t, "card"); t.gameObject.AddComponent<LayoutElement>().preferredHeight = 74; var u = t.gameObject.AddComponent<UiRow>(); u.icon = Pic(Box(t, "Icon", West, 16, 1, 40, 40), "i_gear", Brown); u.label = Words(Fill(t, "Label", 68, 0, 4, 4), "Name", 25, Ink, false, TextAlignmentOptions.Left); u.label.rectTransform.anchorMax = new Vector2(labelTo, 1); Shrink(u.label, 18); return u; }
        var a = Row("RowSlider", .4f); a.value = Words(Box(a.transform, "Value", East, -14, 0, 74, 50), "100%", 24, Brown, true, wrap: false);
        var hold = Fill(a.transform, "Slider", 0, 96); hold.anchorMin = new Vector2(.41f, 0); var sl = hold.gameObject.AddComponent<Slider>(); Pic(Fill(hold, "Touch"), "white", Color.clear, true); var tr = Fill(hold, "Track"); tr.anchorMin = new Vector2(0, .5f); tr.anchorMax = new Vector2(1, .5f); tr.offsetMin = new Vector2(0, -12); tr.offsetMax = new Vector2(0, 12); Pic(tr, "track");
        var fi = Fill(tr, "Fill", 0, 0); sl.fillRect = fi; Pic(fi, "fill"); fi.offsetMax = new Vector2(12, 0); fi.offsetMin = Vector2.zero; var ha = Fill(hold, "Handles", 20, 20); var kn = Box(ha, "Knob", Mid, 0, 0, 50, 0); kn.anchorMin = new Vector2(0, .5f); kn.anchorMax = new Vector2(0, .5f); kn.sizeDelta = new Vector2(50, 50); var kp = Pic(kn, "knob", null, true); kp.preserveAspect = true;
        sl.handleRect = kn; sl.targetGraphic = kp; sl.navigation = new Navigation { mode = Navigation.Mode.None }; sl.transition = Selectable.Transition.None; a.slider = sl; slide = Keep(a, "RowSlider");
        var f = Row("RowSwitch", .75f); f.on = S("switch_on"); f.off = S("switch_off"); var fb = Blank("Switch", "switch_on", 100, 54); fb.sound = Cue.Toggle; fb.transform.SetParent(f.transform, false); Move(fb, East, -16, 0); fb.image.raycastPadding = new Vector4(-24, -10, -16, -10); f.flip = fb; flip = Keep(f, "RowSwitch");
        UiRow Choices(string name, float labelTo, int n) { var u = Row(name, labelTo); u.chosen = S("btn_gold"); u.plain = S("btn_cream"); var g = Fill(u.transform, "Choices", 0, 10, 6, 4); g.anchorMin = new Vector2(labelTo + .01f, 0); var h = g.gameObject.AddComponent<HorizontalLayoutGroup>(); h.spacing = 6; h.childControlWidth = h.childControlHeight = h.childForceExpandWidth = h.childForceExpandHeight = true; u.choices = Enumerable.Range(0, n).Select(i => { var c = Press(g, "Choice" + (i + 1), "cream", "Choice", null, Mid, 0, 0, 100, 60, 23); c.sound = Cue.Toggle; c.image.raycastPadding = new Vector4(-3, -5, -3, -7); c.label.rectTransform.offsetMin = new Vector2(8, 13); c.label.rectTransform.offsetMax = new Vector2(-8, -5); return c; }).ToArray(); return u; }
        choose = Keep(Choices("RowChoice", .32f, 4), "RowChoice"); press = Keep(Choices("RowButton", .72f, 1), "RowButton");

        var nt = Box(null, "MapNode", Mid, 0, 0, 240, 300); node = nt.gameObject.AddComponent<MapNode>(); var ib = Blank("Isle", "isle01", 232, 232); ib.transform.SetParent(nt, false); ib.sound = Cue.Toggle; Move(ib, Mid, 0, 22); node.button = ib; node.isle = ib.image;
        node.badge = Pic(Box(nt, "Badge", Mid, 0, -52, 66, 66), "round_gold"); node.number = Words(Fill(node.badge.transform, "Number", 0, 0, 0, 8), "1", 34, Ink, true); node.padlock = Pic(Box(nt, "Lock", Mid, 0, -100, 34, 34), "i_lock", Ink);
        var row = Box(nt, "Stars", Mid, 0, -98, 132, 44); node.row = row.gameObject; node.stars = Enumerable.Range(0, 3).Select(i => Pic(Box(row, "Star" + (i + 1), Mid, (i - 1) * 40, i == 1 ? -5 : 0, 42, 42), "star_off")).ToArray();
        var tm = Box(nt, "Best", Mid, 0, -134, 96, 32); node.time = tm.gameObject; Pic(tm, "pill", new Color(Ink.r, Ink.g, Ink.b, .85f)); node.best = Words(Fill(tm, "Time", 0, 0, 2), "0:00.0", 21, Cream, true, wrap: false);
        node.open = S("round_gold"); node.done = S("round_green"); node.shut = S("round_grey"); node.star = S("star"); node.noStar = S("star_off"); node = Keep(node, "MapNode");
    }
    static void Move(Component c, Vector2 at, float x, float y) { var t = (RectTransform)c.transform; t.anchorMin = t.anchorMax = t.pivot = at; t.pivot = Mid; t.anchoredPosition = new Vector2(x + (.5f - at.x) * t.sizeDelta.x, y + (.5f - at.y) * t.sizeDelta.y); }

    // ---------- the pages ----------
    static Canvas Layer(Transform parent, string name, int order, bool touch)
    {
        var t = Fill(parent, name); var c = t.gameObject.AddComponent<Canvas>(); c.overrideSorting = true; c.sortingOrder = order; c.additionalShaderChannels = AdditionalCanvasShaderChannels.TexCoord1; if (touch) t.gameObject.AddComponent<GraphicRaycaster>(); return c;
    }
    static RectTransform Safe(Component c) { var t = Fill(c.transform, "Safe"); t.gameObject.AddComponent<SafeArea>(); return t; }
    static UiScreen Page(Transform root, string name, int order, Color? behind = null) { var c = Layer(root, name, order, true); c.gameObject.AddComponent<CanvasGroup>(); if (behind is { } b) Pic(Fill(c.transform, "Backdrop"), "white", b, true); return c.gameObject.AddComponent<UiScreen>(); }
    static readonly Color Dim = new(.16f, .08f, .03f, .58f);
    static RectTransform Ribbon(Transform parent, string s, float y, float w, out TextMeshProUGUI words, float size = 40) { var r = Box(parent, "Ribbon", Up, 0, y, w, 80, Mid); Pic(r, "ribbon"); words = Words(Fill(r, "Words", 34, 34, 2, 16), s, size, Cream, true, line: true, wrap: false); Shrink(words, 20); return r; }

    static void Root()
    {
        var go = new GameObject("UI", typeof(RectTransform)) { layer = 5 }; var ui = go.AddComponent<Ui>(); ui.brand = brand; ui.catalog = catalog; var c = go.AddComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.additionalShaderChannels = AdditionalCanvasShaderChannels.TexCoord1; c.pixelPerfect = false;
        var s = go.AddComponent<CanvasScaler>(); s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; s.referenceResolution = new Vector2(1280, 720); s.matchWidthOrHeight = 1;
        var ev = new GameObject("Events", typeof(EventSystem), typeof(StandaloneInputModule)); ev.transform.SetParent(go.transform); ev.GetComponent<EventSystem>().sendNavigationEvents = false; ev.GetComponent<EventSystem>().pixelDragThreshold = 14;
        var back = new List<UiButton>(); var r = go.transform;
        ui.hud = TheHud(r); Menu(ui, r); Map(ui, r, back); Looks(ui, r, back); Victory(ui, r); Greeting(ui, r, back); Pause(ui, r); Settings(ui, r, back); Credits(ui, r, back); Dialog(ui, r); Friends(ui, r, back); TasksPage(ui, r, back); BadgesPage(ui, r, back); Celebration(r); Loading(ui, r); ui.back = back.ToArray();
        PrefabUtility.SaveAsPrefabAsset(go, "Assets/Resources/UI.prefab"); Object.DestroyImmediate(go);
    }

    static Pad ThePad(Transform parent, string name, string tone, string icon, string label, bool mirrored = false)
    {
        var t = Box(parent, name, SW, 0, 0, 100, 100, Mid); var g = t.gameObject.AddComponent<CanvasGroup>(); g.blocksRaycasts = false; Pic(Fill(t, "Face"), "round_" + tone); var i = Pic(Box(t, "Icon", Mid, 0, label != null ? 11 : 4, label != null ? 42 : 50, label != null ? 42 : 50), "i_" + icon, Pale(tone) ? Ink : Cream); if (mirrored) i.transform.localScale = new Vector3(-1, 1, 1);
        if (label != null) Words(Box(t, "Name", Mid, 0, -19, 80, 24), label, 19, Pale(tone) ? Ink : Cream, true, wrap: false); return new Pad { group = g, at = t };
    }

    static Hud TheHud(Transform root)
    {
        var t = Fill(root, "Hud"); var h = t.gameObject.AddComponent<Hud>(); h.still = Layer(t, "Still", 0, true); h.live = Layer(t, "Live", 1, false); h.thumbs = Layer(t, "Thumbs", 2, false); h.thumbs.gameObject.AddComponent<CanvasGroup>().blocksRaycasts = false; var a = Safe(h.still); var b = Safe(h.live);
        // how far
        Pic(Box(a, "TrackBack", NW, 46, -22, 262, 40), "hud"); var bar = Box(a, "TrackBar", NW, 86, -36, 200, 12); Pic(bar, "pill", new Color(1, .95f, .84f, .35f));
        var badge = Box(a, "Badge", NW, 14, -10, 64, 64); Pic(badge, "round_gold"); h.number = Words(Fill(badge, "Number", 0, 0, 0, 8), "1", 32, Ink, true, wrap: false);
        h.track = Box(b, "Track", NW, 86, -36, 200, 12); h.done = Pic(Fill(h.track, "Done"), "pill", Hex("#FFC531")); h.done.rectTransform.anchorMax = new Vector2(0, 1); h.flag = Pic(Box(h.track, "Checkpoint", West, 0, 0, 26, 26, new Vector2(.28f, .2f)), "i_flag", Cream); h.goal = Pic(Box(h.track, "Goal", East, 4, 0, 30, 30, Mid), "star"); h.runner = Box(h.track, "Runner", West, 0, 0, 34, 34, Mid); Pic(h.runner, "cheese");
        // time and falls
        Pic(Box(a, "TimeBack", NW, 318, -22, 138, 40), "hud"); Pic(Box(a, "Clock", NW, 330, -29, 26, 26), "i_clock", Cream); h.time = Words(Box(b, "Time", NW, 358, -22, 92, 42), "0:00.0", 25, Cream, true, TextAlignmentOptions.Left, wrap: false);
        Pic(Box(a, "FallsBack", NW, 464, -22, 84, 40), "hud"); Pic(Box(a, "Fall", NW, 476, -29, 26, 26), "i_fall", Cream); h.falls = Words(Box(b, "Falls", NW, 504, -22, 36, 42), "0", 25, Cream, true, TextAlignmentOptions.Left, wrap: false);
        h.pause = Disc(a, "Pause", "cream", "pause", NE, -18, -18, 72); h.pause.sound = Cue.Toggle;
        // balance: 320 x 125, turning point 98 above the picture's top edge
        h.bowl = Box(h.live.transform, "Balance", SW, 0, 0, 320, 125, Low); Pic(h.bowl, "balance"); h.arm = Box(h.bowl, "Arm", Up, 0, 98, 0, 0, Mid); h.face = Box(h.arm, "Marker", Mid, 0, -200, 50, 50); h.mark = Pic(h.face, "mark_ok"); h.calm = S("mark_ok"); h.warn = S("mark_warn"); h.danger = S("mark_bad");
        h.way = Box(h.bowl, "WayBack", Low, 26, 62, 60, 40, Mid); h.wayShown = h.way.gameObject.AddComponent<CanvasGroup>(); h.wayShown.alpha = 0; Pic(Box(h.way, "A", Mid, -11, 0, 40, 40), "i_next", Ink); Pic(Box(h.way, "B", Mid, 11, 0, 40, 40), "i_next", Ink); Pic(Box(h.way, "A2", Mid, -11, 2, 33, 33), "i_next", Hex("#FFC531")); Pic(Box(h.way, "B2", Mid, 11, 2, 33, 33), "i_next", Hex("#FFC531"));
        // fingers
        var th = h.thumbs.transform; h.steerL = ThePad(th, "SteerLeft", "cream", "next", null, true); h.steerR = ThePad(th, "SteerRight", "cream", "next", null); h.brake = ThePad(th, "Brake", "red", "brake", "BRAKE"); h.go = ThePad(th, "Go", "green", "go", "GO"); h.jump = ThePad(th, "Jump", "gold", "jump", "JUMP");
        var st = Fill(th, "Stick"); h.stick = st.gameObject.AddComponent<CanvasGroup>(); h.ring = Box(st, "Ring", SW, 0, 0, 220, 220, Mid); Pic(h.ring, "pill", new Color(Ink.r, Ink.g, Ink.b, .45f)).type = Image.Type.Simple; Pic(Fill(h.ring, "Edge", -10, -10, -10, -10), "ring", Cream);
        Image Mark(string n, string i, float y) { var m = Fill(h.ring, n); m.anchorMin = new Vector2(.41f, y); m.anchorMax = new Vector2(.59f, y + .18f); return Pic(m, "i_" + i); } h.up = Mark("Faster", "go", .8f); h.down = Mark("Slower", "brake", .02f); h.knob = Box(st, "Knob", SW, 0, 0, 104, 104, Mid); h.knobFace = Pic(h.knob, "round_gold");
        var ti = Fill(th, "Tilt"); h.tilt = ti.gameObject.AddComponent<CanvasGroup>(); h.level = Box(ti, "Level", SW, 0, 0, 196, 26, Mid); Pic(h.level, "pill", new Color(Ink.r, Ink.g, Ink.b, .75f)); Pic(Box(h.level, "Middle", Mid, 0, 0, 4, 20), "white", Cream); h.bubble = Box(h.level, "Bubble", Mid, 0, 0, 26, 26); Pic(h.bubble, "knob");
        h.halo = Box(h.live.transform, "Halo", SW, 0, 0, 150, 150, Mid); Pic(h.halo, "ring", Hex("#FFD84A")); h.halo.gameObject.SetActive(false);
        // tips
        var no = Box(b, "Tip", Up, 0, -84, 560, 82, Up); h.note = no.gameObject.AddComponent<CanvasGroup>(); h.note.alpha = 0; no.pivot = Mid; no.anchoredPosition = new Vector2(0, -122); var fit = no.gameObject.AddComponent<ContentSizeFitter>(); fit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize; var bub = Pic(no, "bubble"); var hz = no.gameObject.AddComponent<HorizontalLayoutGroup>(); hz.padding = new RectOffset(18, 26, 6, 16); hz.spacing = 12; hz.childAlignment = TextAnchor.MiddleLeft; hz.childControlWidth = hz.childControlHeight = true; hz.childForceExpandWidth = hz.childForceExpandHeight = false;
        var si = Box(no, "Sign", West, 0, 0, 52, 52); var le = si.gameObject.AddComponent<LayoutElement>(); le.preferredWidth = le.preferredHeight = le.minWidth = 52; Pic(si, "round_blue"); h.sign = Pic(Box(si, "Icon", Mid, 0, 3, 28, 28), "i_hand", Cream); h.tick = Pic(Box(si, "Done", Mid, 0, 3, 32, 32), "i_check", Cream); h.tick.enabled = false; h.words = Words(Box(no, "Words", Mid, 0, 0, 400, 60), "", 26, Ink, false, TextAlignmentOptions.Left, wrap: false); h.signs = new[] { "i_hand", "i_target", "i_jump", "i_go", "i_brake", "i_heart" }.Select(S).ToArray();
        // a race: the own place, the others, and how long the finish stays open
        h.race = Fill(b, "Race"); var pl = Box(h.race, "Place", NW, 74, -118, 120, 70, Mid); Pic(pl, "hud"); h.place = Words(Fill(pl, "Words", 6, 6, 0, 2), "1st", 42, Hex("#FFD23F"), true, line: true, wrap: false); h.rivals = Rivals(h.race, -162, 3, true); h.closing = Closing(h.race, -84, out h.closes); h.race.gameObject.SetActive(false);
        // three, two, one
        var bn = Box(b, "Banner", Up, 0, -84, 560, 130); h.banner = bn.gameObject.AddComponent<CanvasGroup>(); h.banner.alpha = 0; Ribbon(bn, "Level", -40, 440, out var wt, 38); h.title = wt; h.challenge = Words(Box(bn, "Challenge", Up, 0, -80, 620, 40), "", 25, Cream, true, line: true);
        h.count = Words(Box(b, "Count", Mid, 0, 70, 500, 300), "3", 170, Hex("#FFD23F"), true, line: true, wrap: false); h.count.enabled = false; h.powers = Powers(t); return h;
    }

    /// Cheese Chaos: the button (100 x 100, PowerHud sizes it), the message plate and what is acting on this rider.
    static PowerHud Powers(Transform hud)
    {
        var c = Layer(hud, "Power", 3, false); c.gameObject.AddComponent<CanvasGroup>().blocksRaycasts = false; var h = c.gameObject.AddComponent<PowerHud>(); h.canvas = c; var a = Safe(c);
        h.icons = new[] { "p_warn", "p_slippery", "p_wind", "p_shield", "p_turbo" }.Select(S).ToArray(); h.ready = S("power_on"); h.resting = S("power_wait"); h.bubble = S("bubble"); h.alarm = S("alarm");
        h.button = Box(c.transform, "PowerButton", SW, 0, 0, 100, 100, Mid); var gl = Fill(h.button, "Ready", -6, -6, -6, -6); h.glow = gl.gameObject.AddComponent<CanvasGroup>(); Pic(gl, "ring", Hex("#FFD84A")); var fa = Fill(h.button, "Face"); h.face = fa.gameObject.AddComponent<CanvasGroup>(); h.back = Pic(Fill(fa, "Back"), "power_wait");
        h.ring = Pic(Fill(fa, "Charge"), "power_ring", Hex("#FFC531")); h.ring.type = Image.Type.Filled; h.ring.fillMethod = Image.FillMethod.Radial360; h.ring.fillOrigin = (int)Image.Origin360.Top; h.ring.fillAmount = 0; h.icon = Pic(Box(fa, "Icon", Mid, 0, 2, 56, 56), "p_shield"); h.wait = Words(Box(fa, "Seconds", Mid, 0, 1, 64, 50), "10", 38, Cream, true, line: true, wrap: false);
        var ai = Box(fa, "Target", NE, -2, -2, 32, 32); Pic(ai, "round_red"); Pic(Box(ai, "Icon", Mid, 0, 1, 20, 20), "i_target", Cream); h.aim = ai.gameObject; var ke = Box(fa, "Key", Low, 0, -8, 30, 30); Pic(ke, "round_cream"); Words(Fill(ke, "Letter", 0, 0, 0, 2), "E", 19, Ink, true, wrap: false); h.key = ke.gameObject;
        // where the tips of a single ride are; at least as wide as the note about the finish closing, which it covers for a moment
        h.plate = Box(a, "PowerMessage", Up, 0, -122, 340, 82, Mid); h.plateShown = h.plate.gameObject.AddComponent<CanvasGroup>(); h.plateBack = Pic(h.plate, "bubble"); h.plate.gameObject.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize; var hz = h.plate.gameObject.AddComponent<HorizontalLayoutGroup>(); hz.padding = new RectOffset(18, 26, 6, 16); hz.spacing = 12; hz.childAlignment = TextAnchor.MiddleCenter; hz.childControlWidth = hz.childControlHeight = true; hz.childForceExpandWidth = hz.childForceExpandHeight = false;
        var si = Box(h.plate, "Sign", West, 0, 0, 54, 54); var le = si.gameObject.AddComponent<LayoutElement>(); le.preferredWidth = le.preferredHeight = le.minWidth = 54; h.sign = Pic(si, "p_warn"); h.words = Words(Box(h.plate, "Words", Mid, 0, 0, 230, 60), "", 26, Ink, true, wrap: false); h.words.richText = false; h.words.gameObject.AddComponent<LayoutElement>().minWidth = 230;
        PowerHud.Chip Chip(string name, string icon, int i) { var b = Box(a, name, NW, 556 + i * 98, -22, 90, 40); Pic(b, "hud"); Pic(Box(b, "Icon", West, 8, 0, 36, 36), icon); return new PowerHud.Chip { all = b.gameObject, left = Words(Box(b, "Seconds", East, -12, 0, 30, 40), "", 27, Cream, true, wrap: false) }; }
        h.chips = new[] { Chip("ShieldLeft", "p_shield", 0), Chip("TurboLeft", "p_turbo", 1), Chip("SlipLeft", "p_slippery", 2) }; return h;
    }

    static Sprite[] Scarves => Cosmetics.All.Select(i => S("look_" + i.id)).ToArray();

    static RectTransform Closing(Transform parent, float y, out TMP_Text words) { var t = Box(parent, "Closing", Up, 0, y, 300, 46); Pic(t, "hud"); Pic(Box(t, "Clock", West, 16, 0, 26, 26), "i_clock", Cream); words = Words(Fill(t, "Words", 48, 16, 0, 2), "", 24, Cream, true, wrap: false); Shrink(words, 18); return t; }

    static RaceList Rivals(Transform parent, float y, int n, bool others)
    {
        var a = Box(parent, "Riders", NW, 14, y, 230, n * 50 - 4); var l = a.gameObject.AddComponent<RaceList>(); l.others = others; l.looks = Scarves;
        l.lines = Enumerable.Range(0, n).Select(i =>
        {
            var t = Box(a, "Rider" + (i + 1), NW, 0, -i * 50, 230, 46); Pic(t, "hud"); var pl = Words(Box(t, "Place", West, 12, 1, 20, 34), "1", 25, Hex("#FFD23F"), true, wrap: false); var lk = Pic(Box(t, "Look", West, 36, 0, 36, 36), "look_scarf_cherry"); var nm = Words(Box(t, "Name", NW, 80, -2, 136, 26), "", 20, Cream, true, TextAlignmentOptions.Left, wrap: false); nm.richText = false; Shrink(nm, 16);
            var tr = Box(t, "Track", SW, 80, 8, 132, 9); Pic(tr, "pill", new Color(1, .95f, .84f, .35f)); var dn = Fill(tr, "Done"); dn.anchorMax = new Vector2(0, 1); Pic(dn, "pill", Hex("#FFC531")); var no = Words(Box(t, "Note", SW, 80, 1, 136, 22), "", 18, Cream, false, TextAlignmentOptions.Left, wrap: false); return new RaceList.Line { all = t.gameObject, track = tr.gameObject, look = lk, done = dn, place = pl, name = nm, note = no };
        }).ToArray(); return l;
    }

    /// The coin balance: 150 x 48, hides itself while there is no economy.
    static CoinCount CoinPlate(Transform parent, Vector2 at, float x, float y)
    {
        var t = Box(parent, "Coins", at, x, y, 150, 48); var c = t.gameObject.AddComponent<CoinCount>(); var p = Fill(t, "Plate"); c.plate = p.gameObject; Pic(p, "hud"); c.coin = Box(p, "Coin", West, 27, 1, 38, 38, Mid); Pic(c.coin, "coin"); c.number = Words(Fill(p, "Number", 50, 12, 2), "0", 26, Cream, true, wrap: false); Shrink(c.number, 18); return c;
    }

    static void Menu(Ui ui, Transform root)
    {
        ui.menu = Page(root, "Menu", 10); var a = Safe(ui.menu); var b = Fill(a, "Body"); ui.menu.body = b;
        var sign = Box(b, "Logo", NW, 26, -14, 452, 174); if (brand.logo) { var i = sign.gameObject.AddComponent<Image>(); i.sprite = brand.logo; i.preserveAspect = true; i.raycastTarget = false; }
        else { Pic(sign, "sign"); var w = Words(Fill(sign, "Name", 24, 120, 8, 18), brand.title.Count(x => x == ' ') == 1 ? brand.title.Replace(' ', '\n') : brand.title, 78, Hex("#FFD23F"), true, line: true); w.lineSpacing = -46; Shrink(w, 30); var ch = Box(sign, "Cheese", East, -26, 6, 118, 118); Pic(ch, "cheese"); ch.localRotation = Quaternion.Euler(0, 0, 14); }
        Words(Box(b, "Tagline", NW, 26, -186, 452, 36), brand.tagline, 26, Cream, true, line: true);
        UiButton Half(string name, string tone, string label, string icon, float x, float y, float h) { var p = Press(b, name, tone, label, icon, NW, x, y, 196, h, 25); p.icon.rectTransform.sizeDelta = new Vector2(38, 38); p.icon.rectTransform.anchoredPosition = new Vector2(33, 5); p.label.rectTransform.offsetMin = new Vector2(57, 10); p.label.rectTransform.offsetMax = new Vector2(-10, -5); p.label.lineSpacing = -34; return p; }
        TMP_Text Sign(UiButton on) { var d = Box(on.transform, "New", NE, -4, -2, 38, 38, Mid); Pic(d, "new_dot"); var w = Words(Fill(d, "Number", 2, 2, 0, 2), "1", 22, Color.white, true, line: true, wrap: false); d.gameObject.SetActive(false); return w; }
        ui.play = Press(b, "Play", "gold", "Play", "play", NW, 52, -234, 400, 112, 46); ui.play.label.rectTransform.offsetMin = new Vector2(74, 38); ui.where = Words(Fill(ui.play.transform, "Where", 74, 20, 62, 18), "Level 1", 22, Brown, false, wrap: false); Shrink(ui.where, 16);
        ui.levels = Half("Levels", "blue", "Level map", "map", 52, -354, 90); ui.looks = Half("Wardrobe", "green", "Wardrobe", "hanger", 256, -354, 90); ui.daily = Half("Daily", "cream", "Daily\nchallenges", "task", 52, -450, 90); ui.medals = Half("Achievements", "cream", "Achievements", "badge", 256, -450, 90);
        ui.options = Half("Settings", "cream", "Settings", "gear", 52, -548, 76); ui.about = Half("Credits", "cream", "Credits", "heart", 256, -548, 76); ui.dailyNew = Sign(ui.daily); ui.medalsNew = Sign(ui.medals); ui.coins = CoinPlate(b, NE, -164, -22);
        var st = Box(b, "Stars", NE, -22, -22, 132, 48); Pic(st, "hud"); Pic(Box(st, "Star", West, 8, 1, 38, 38), "star"); ui.total = Words(Fill(st, "Total", 46, 10, 2), "0/30", 26, Cream, true, wrap: false);
    }

    static void Map(Ui ui, Transform root, List<UiButton> back)
    {
        ui.map = Page(root, "Map", 11); var m = ui.map.gameObject.AddComponent<LevelMap>(); var r = new System.Random(4); var bd = Fill(ui.map.transform, "Sky"); Pic(bd, "sky", null, true); float Step = 318, First = 210; int n = catalog.levels.Length; float wide = First * 2 + Step * (n - 1);
        m.far = Box(ui.map.transform, "Far", West, 0, 0, wide, 720); for (int i = 0; i < 12; i++) { float k = .7f + (float)r.NextDouble() * .7f; Pic(Box(m.far, "Cloud", West, i * 210 - 60, 250 - (i * 137 % 460), 200 * k, 91 * k), "cloud1", new Color(1, 1, 1, .6f)); }
        var view = Fill(ui.map.transform, "View"); m.scroll = view.gameObject.AddComponent<ScrollRect>(); view.gameObject.AddComponent<RectMask2D>(); Pic(Fill(view, "Touch"), "white", Color.clear, true); var con = Box(view, "Islands", West, 0, 0, wide, 720); con.anchorMin = new Vector2(0, 0); con.anchorMax = new Vector2(0, 1); con.sizeDelta = new Vector2(wide, 0); m.scroll.content = con; m.scroll.viewport = view; m.scroll.vertical = false; m.scroll.horizontal = true; m.scroll.decelerationRate = .06f; m.scroll.elasticity = .08f;
        float[] y = { 10, 88, -6, 96, 24, -20, 84, 6, 92, 34 }; Vector2 At(int i) => new(First + i * Step, y[i % y.Length] + 24); var path = Box(con, "Path", West, 0, 0, 0, 0); m.nodes = new MapNode[n];
        for (int i = 0; i < n; i++)
        {
            var d = New(node, con, $"Level{i + 1}", West, 0, 0); ((RectTransform)d.transform).anchoredPosition = At(i); d.isle.sprite = S($"isle{i % 10 + 1:00}"); m.nodes[i] = d; if (i == 0) { d.planks = Array.Empty<Image>(); continue; }
            Vector2 p = At(i - 1) + new Vector2(70, 32), q = At(i) + new Vector2(-70, 32), bend = new(0, -26); const int K = 5; d.planks = Enumerable.Range(0, K).Select(k => { float u = (k + .5f) / K; Vector2 o = Vector2.Lerp(p, q, u) + bend * 4 * u * (1 - u), v = (q - p) + bend * 4 * (1 - 2 * u); var t = Box(path, $"Plank{i}.{k}", West, 0, 0, 33, 45, Mid); t.anchoredPosition = o; t.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg); return Pic(t, "plank"); }).ToArray();
        }
        m.glow = Pic(Box(con, "Glow", Mid, 0, 26, 330, 330), "glow"); m.pin = Box(con, "Here", Mid, 0, 98, 76, 95, Low); Pic(m.pin, "pin"); Pic(Box(m.pin, "Mouse", Up, 0, -10, 50, 50), "mouse");
        m.near = Box(ui.map.transform, "Near", SW, 0, 0, wide * 1.2f, 100, SW); for (int i = 0; i * 500 < wide * 1.2f + 500; i++) Pic(Box(m.near, "Puffs", SW, i * 512 - 40, -4, 512, 110), "puffs");
        var a = Safe(ui.map); var b = Fill(a, "Body"); ui.map.body = b; back.Add(Disc(b, "Back", "cream", "back", NW, 18, -16, 76)); Ribbon(b, "Sky Meadows", -52, 380, out _);
        var st = Box(b, "Stars", NE, -22, -28, 132, 48); Pic(st, "hud"); Pic(Box(st, "Star", West, 8, 1, 38, 38), "star"); m.total = Words(Fill(st, "Total", 46, 10, 2), "0/30", 26, Cream, true, wrap: false);
        var info = Box(b, "Info", Low, 0, 8, 924, 158); Pic(info, "panel", null, true); m.title = Words(Box(info, "Title", NW, 36, -28, 340, 42), "Level", 33, Ink, true, TextAlignmentOptions.Left, wrap: false); Shrink(m.title, 22); m.challenge = Words(Box(info, "Challenge", NW, 36, -67, 340, 32), "", 22, Brown, false, TextAlignmentOptions.Left, wrap: false); Shrink(m.challenge, 17); m.best = Words(Box(info, "Best", NW, 36, -96, 340, 30), "", 22, Brown, true, TextAlignmentOptions.Left, wrap: false);
        m.goals = new Image[3]; m.goalText = new TMP_Text[3]; for (int i = 0; i < 3; i++) { float x = 392 + i * 106; m.goals[i] = Pic(Box(info, "Goal" + (i + 1), NW, x + 26, -30, 52, 52), "star_off"); m.goalText[i] = Words(Box(info, "For" + (i + 1), NW, x, -80, 104, 62), "", 20, Ink, false, TextAlignmentOptions.Top); m.goalText[i].lineSpacing = -34; }
        m.star = S("star"); m.noStar = S("star_off"); m.play = Press(info, "Play", "gold", "Play", "play", East, -30, 0, 178, 92, 36); var lo = Box(info, "Locked", East, -30, 0, 178, 92); m.locked = lo.gameObject; Pic(Box(lo, "Lock", Up, 0, -4, 40, 40), "i_lock", Brown); m.lockedText = Words(Box(lo, "Why", Low, 0, 2, 178, 48), "", 20, Brown); m.lockedText.lineSpacing = -34;
    }

    static void Looks(Ui ui, Transform root, List<UiButton> back)
    {
        ui.wardrobe = Page(root, "Wardrobe", 13); var w = ui.wardrobe.gameObject.AddComponent<Wardrobe>(); w.burst = Pic(Box(ui.wardrobe.transform, "Burst", Mid, 0, 0, 520, 520), "burst"); var a = Safe(ui.wardrobe);
        var b = Box(a, "Body", West, 14, -16, 560, 624); Pic(b, "panel", null, true); ui.wardrobe.body = b; Ribbon(b, "Wardrobe", -12, 340, out _, 42); back.Add(Disc(b, "Close", "red", "close", NE, 10, 18, 72));
        w.plain = S("card"); w.chosen = S("card_on"); w.ready = S("btn_gold"); w.waiting = S("btn_grey"); w.tabOn = S("tab_on"); w.tabOff = S("tab_off"); w.coin = S("coin"); w.check = S("i_check"); w.play = S("i_play"); w.hanger = S("i_hanger"); w.chips = new[] { S("chip_common"), S("chip_rare"), S("chip_epic") };
        w.tabs = new[] { ("Scarves", "scarf"), ("Cheeses", "wheel"), ("Hats", "hat"), ("Trails", "trail") }.Select((x, i) =>
        {
            var t = Blank("Tab" + x.Item1, "tab_off", 121, 70); t.sound = Cue.Toggle; t.transform.SetParent(b, false); Move(t, NW, 32 + i * 125, -54); t.icon = Pic(Box(t.transform, "Icon", Up, 0, -7, 30, 30), "i_" + x.Item2, Ink); t.label = Words(Box(t.transform, "Name", Low, 0, 6, 109, 28), x.Item1, 22, Ink, true, wrap: false); Shrink(t.label, 18); return t;
        }).ToArray();
        // the cards: Wardrobe lays them out, this is only what is on them
        w.grid = new Rect(32, -130, 496, 286); int n = Cosmetics.All.Length; w.cards = new UiButton[n]; w.locks = new Image[n]; w.ticks = new Image[n]; w.feet = new Image[n]; w.signs = new Image[n]; w.states = new TMP_Text[n];
        for (int i = 0; i < n; i++)
        {
            var it = Cosmetics.All[i]; var c = Blank(it.id, "card", 94, 140); c.sound = Cue.Toggle; c.transform.SetParent(b, false); Move(c, NW, 32, -130); w.cards[i] = c; Pic(Box(c.transform, "Picture", Up, 0, -6, 78, 78), "look_" + it.id).preserveAspect = true;
            var chip = Box(c.transform, "Kind", Up, 0, -76, 84, 28); Pic(chip, "chip_" + it.rarity.ToString().ToLowerInvariant()); Words(Fill(chip, "Words", 4, 4, 0, 2), it.Free ? "Basic" : it.rarity.ToString(), 18, Cream, true, line: true, wrap: false);
            var f = Box(c.transform, "State", Low, 0, 7, 84, 28); w.feet[i] = Pic(f, "pill"); w.signs[i] = Pic(Box(f, "Sign", West, 6, 0, 20, 20), "i_check"); w.states[i] = Words(Fill(f, "Words", 28, 6), "Owned", 19, Cream, true, wrap: false); Shrink(w.states[i], 16);
            w.locks[i] = Pic(Box(c.transform, "Locked", NE, 4, 4, 36, 36), "round_grey"); Pic(Box(w.locks[i].transform, "Lock", Mid, 0, 3, 19, 19), "i_lock", Ink); w.ticks[i] = Pic(Box(c.transform, "Worn", NE, 4, 4, 36, 36), "round_green"); Pic(Box(w.ticks[i].transform, "Tick", Mid, 0, 3, 21, 21), "i_check", Cream);
        }
        w.title = Words(Box(b, "Name", NW, 36, -422, 366, 40), "", 31, Ink, true, TextAlignmentOptions.Left, wrap: false); Shrink(w.title, 24); var kind = Box(b, "Kind", NE, -34, -425, 112, 36); w.plate = Pic(kind, "chip_common"); w.rarity = Words(Fill(kind, "Words", 6, 6, 0, 3), "", 22, Cream, true, line: true, wrap: false);
        w.words = Words(Box(b, "About", NW, 36, -462, 488, 58), "", 23, Brown, false, TextAlignmentOptions.TopLeft); w.words.lineSpacing = -30; Shrink(w.words, 20);
        w.act = Press(b, "Act", "gold", "Unlock", "hanger", Low, 0, 22, 400, 80, 30); w.watch = Press(b, "Watch", "gold", "Watch ad to unlock", "play", Low, 0, 22, 400, 80, 30);
        // the coins, beside the panel
        w.purse = CoinPlate(a, NE, -22, -22); w.gift = Press(a, "Gift", "gold", "+50 for an ad", "play", NE, -22, -82, 262, 82, 25); w.gift.label.rectTransform.offsetMin = new Vector2(66, 32); w.left = Words(Fill(w.gift.transform, "Left", 66, 16, 42, 14), "", 20, Brown, false, wrap: false);
        var no = Box(a, "Note", NE, -22, -172, 300, 78); Pic(no, "hud"); w.note = Words(Fill(no, "Words", 18, 18, 6, 8), "", 21, Cream); w.note.lineSpacing = -30; Shrink(w.note, 18); w.noteBox = no.gameObject;
    }

    static void Victory(Ui ui, Transform root)
    {
        ui.victory = Page(root, "Victory", 12); var v = ui.victory.gameObject.AddComponent<Victory>(); var a = Safe(ui.victory); var b = Box(a, "Card", East, -14, -14, 356, 606); v.card = b.gameObject.AddComponent<CanvasGroup>(); ui.victory.body = null; Pic(b, "panel", null, true); b.anchoredPosition = new Vector2(0, -14); b.SetParent(Fill(a, "Edge", 0, 14), false);
        v.rays = Box(b, "Rays", Up, 0, -118, 250, 250, Mid); Pic(v.rays, "rays", new Color(1, .82f, .35f, .4f)); Ribbon(b, "Level complete!", -14, 384, out var h, 36); v.heading = h; v.title = Words(Box(b, "Level", Up, 0, -52, 290, 34), "", 24, Brown, true, wrap: false); Shrink(v.title, 16);
        v.slots = new Image[3]; v.stars = new Image[3]; for (int i = 0; i < 3; i++) { float s = i == 1 ? 108 : 86; var o = Box(b, "Slot" + (i + 1), Up, (i - 1) * 92, i == 1 ? -132 : -144, s, s, Mid); o.localRotation = Quaternion.Euler(0, 0, (1 - i) * 10); v.slots[i] = Pic(o, "star_off"); v.stars[i] = Pic(Fill(o, "Star"), "star"); }
        TMP_Text Line(string icon, string name, float y) { var t = Box(b, name, Up, 0, y, 284, 43); Pic(t, "card"); Pic(Box(t, "Icon", West, 10, 0, 30, 30), "i_" + icon, Brown); Words(Fill(t, "Name", 50, 100), name, 23, Ink, false, TextAlignmentOptions.Left, wrap: false); return Words(Fill(t, "Value", 100, 14, 2), "", 27, Ink, true, TextAlignmentOptions.Right, wrap: false); }
        v.time = Line("clock", "Time", -194); v.falls = Line("fall", "Falls", -240); v.best = Line("trophy", "Best", -286);
        var ha = Box(b, "Haul", Up, 0, -334, 292, 54); v.haul = ha.gameObject; Pic(ha, "card_on"); Pic(Box(ha, "Coin", West, 10, 1, 34, 34), "coin"); v.brought = Words(Box(ha, "Coins", West, 48, 1, 76, 46), "+0", 27, Ink, true, TextAlignmentOptions.Left, wrap: false); Shrink(v.brought, 20); v.reasons = Words(Fill(ha, "Why", 124, 10, 3, 3), "", 18, Ink, false, TextAlignmentOptions.Right, wrap: false); v.reasons.lineSpacing = -34; Shrink(v.reasons, 16);
        v.coins = CoinPlate(a, NE, -402, -16); var rec = Box(b, "Record", Up, 104, -188, 132, 42, Mid); Pic(rec, "btn_red"); var rt = Words(Fill(rec, "Words", 4, 4, 0, 6), "New best!", 20, Cream, true, line: true, wrap: false); v.record = rec.gameObject; rec.localRotation = Quaternion.Euler(0, 0, -5);
        var g = Fill(b, "Buttons"); v.buttons = g.gameObject.AddComponent<CanvasGroup>(); v.next = Press(g, "Next", "gold", "Next level", "next", Low, 0, 122, 288, 92, 34); v.again = Press(g, "Again", "blue", "Replay", "restart", Low, -73, 34, 142, 80, 23); v.map = Press(g, "Map", "green", "Map", "map", Low, 73, 34, 142, 80, 23);
    }

    static RectTransform Bar(RectTransform t) { Pic(t, "bar"); var f = Fill(t, "Fill"); f.anchorMax = new Vector2(0, 1); f.pivot = West; f.sizeDelta = new Vector2(30, 0); f.anchoredPosition = Vector2.zero; Pic(f, "bar_fill"); return f; }

    static void TasksPage(Ui ui, Transform root, List<UiButton> back)
    {
        ui.tasks = Page(root, "Tasks", 13, Dim); ui.tasks.widest = 940; var b = Panel(ui.tasks, 940, 560); var w = ui.tasks.gameObject.AddComponent<Tasks>(); Ribbon(b, "Daily challenges", -12, 400, out _, 40); back.Add(Disc(b, "Close", "red", "close", NE, 10, 10, 72)); w.coins = CoinPlate(b, NW, 38, -26); w.plain = S("task_card"); w.done = S("task_done");
        w.icons = Directory.GetFiles(Pics, "i_*.png").OrderBy(f => f == Pics + "i_task.png" ? 0 : 1).ThenBy(f => f).Select(f => S(Path.GetFileNameWithoutExtension(f))).ToArray(); var row = Fill(b, "Cards", 30, 30, 88, 128); w.none = Words(Fill(row, "None"), "No challenges right now.\nEverything else is open.", 28, Brown);
        w.cards = Enumerable.Range(0, 3).Select(i =>
        {
            var t = Fill(row, "Card" + (i + 1), 6, 6); t.anchorMin = new Vector2(i / 3f, 0); t.anchorMax = new Vector2((i + 1) / 3f, 1); var c = new Tasks.Card { all = t, back = Pic(t, "task_card") }; var d = Box(t, "Sign", Up, 0, -16, 76, 76); Pic(d, "round_blue"); c.icon = Pic(Box(d, "Icon", Mid, 0, 3, 42, 42), "i_task", Cream);
            c.text = Words(Fill(t, "Text", 18, 18, 98, 178), "", 26, Ink, true); c.text.lineSpacing = -30; Shrink(c.text, 20); var br = Fill(t, "Bar", 24, 24); br.anchorMin = new Vector2(0, 1); br.offsetMin = new Vector2(24, -198); br.offsetMax = new Vector2(-24, -174); c.fill = Bar(br); c.count = Words(Box(t, "Count", Up, 0, -201, 200, 32), "", 23, Ink, true, wrap: false);
            var o = Box(t, "Reward", Low, 0, 30, 200, 52); c.waits = o.gameObject; Pic(Box(o, "Coin", Mid, -30, 0, 44, 44), "coin"); c.reward = Words(Box(o, "Coins", Mid, 40, 0, 90, 50), "75", 32, Ink, true, TextAlignmentOptions.Left, wrap: false);
            var k = Box(t, "Collected", Low, 0, 30, 220, 52); c.taken = k.gameObject; var g = Box(k, "Sign", West, 14, 0, 44, 44); Pic(g, "round_green"); Pic(Box(g, "Tick", Mid, 0, 3, 24, 24), "i_check", Cream); Words(Fill(k, "Words", 66, 0), "Collected", 26, Ink, true, TextAlignmentOptions.Left, wrap: false);
            c.collect = Press(t, "Collect" + (i + 1), "gold", "Collect 75", "check", Low, 0, 18, 226, 80, 27); c.collect.sound = Cue.Toggle; c.collect.icon.sprite = S("coin"); c.collect.icon.color = Color.white; return c;
        }).ToArray();
        var cl = Box(b, "Time", Low, 0, 76, 360, 42); Pic(cl, "card"); Pic(Box(cl, "Clock", West, 16, 0, 26, 26), "i_clock", Brown); w.left = Words(Fill(cl, "Words", 48, 14, 0, 2), "", 23, Ink, true, wrap: false); Shrink(w.left, 18); Words(Box(b, "Kind", Low, 0, 36, 780, 34), "Miss a day? Nothing is lost. Finished ones are always paid.", 22, Brown, false, wrap: false);
    }

    static void BadgesPage(Ui ui, Transform root, List<UiButton> back)
    {
        ui.badges = Page(root, "Badges", 13, Dim); ui.badges.widest = 1000; var b = Panel(ui.badges, 1000, 592); var w = ui.badges.gameObject.AddComponent<Badges>(); Ribbon(b, "Achievements", -12, 380, out _, 42); back.Add(Disc(b, "Close", "red", "close", NE, 10, 10, 72)); w.plain = S("card"); w.chosen = S("card_on"); w.pictures = Achievements.All.Select(x => S(x.Icon)).ToArray();
        var n = Box(b, "Total", NW, 38, -26, 150, 40); Pic(n, "hud"); Pic(Box(n, "Icon", West, 12, 1, 26, 26), "i_badge", Cream); w.total = Words(Fill(n, "Words", 44, 10, 0, 2), "0 of 12", 23, Cream, true, wrap: false); Shrink(w.total, 18);
        w.cells = Achievements.All.Select((x, i) =>
        {
            var c = Blank("Badge_" + x.id, "card", 124, 152); c.sound = Cue.Toggle; c.transform.SetParent(b, false); Move(c, NW, 36 + i % 4 * 131, -76 - i / 4 * 159); var o = new Badges.Cell { button = c, picture = Pic(Box(c.transform, "Picture", Up, 0, -8, 104, 104), "badge_off"), state = Words(Box(c.transform, "State", Low, 0, 9, 112, 28), "", 20, Ink, true, wrap: false) }; Shrink(o.state, 16);
            var k = Box(c.transform, "Tick", NE, 3, -76, 36, 36); Pic(k, "round_green"); Pic(Box(k, "Mark", Mid, 0, 2, 20, 20), "i_check", Cream); o.tick = k.gameObject; var f = Box(c.transform, "New", NE, 4, 4, 52, 32); Pic(f, "btn_red"); Words(Fill(f, "Words", 2, 2, 0, 5), "New", 17, Cream, true, line: true, wrap: false); o.fresh = f.gameObject; return o;
        }).ToArray();
        var d = Fill(b, "Chosen", 576, 30, 76, 44); var ry = Box(d, "Rays", Up, 0, 6, 250, 250); w.rays = Pic(ry, "burst", new Color(1, .82f, .35f, .55f)); ry.pivot = Mid; ry.anchoredPosition = new Vector2(0, -112); w.big = Pic(Box(d, "Picture", Up, 0, -14, 196, 196), "badge_off");
        w.title = Words(Fill(d, "Name", 0, 0, 226), "", 31, Ink, true); w.title.rectTransform.anchorMin = new Vector2(0, 1); w.title.rectTransform.offsetMin = new Vector2(0, -302); w.title.lineSpacing = -34; Shrink(w.title, 22); w.about = Words(Fill(d, "About"), "", 24, Brown); w.about.rectTransform.anchorMin = new Vector2(0, 1); w.about.rectTransform.offsetMin = new Vector2(4, -376); w.about.rectTransform.offsetMax = new Vector2(-4, -304); w.about.lineSpacing = -30; Shrink(w.about, 18);
        var br = Fill(d, "Bar"); br.anchorMin = new Vector2(0, 1); br.offsetMin = new Vector2(10, -414); br.offsetMax = new Vector2(-10, -390); w.bar = br.gameObject; w.fill = Bar(br); w.state = Words(Box(d, "State", Up, 0, -420, 200, 36), "", 25, Ink, true, wrap: false); var tk = Box(d, "Tick", Up, 0, -378, 42, 42); Pic(tk, "round_green"); Pic(Box(tk, "Mark", Mid, 0, 2, 24, 24), "i_check", Cream); w.tick = tk.gameObject;
    }

    /// Flying coins, and the news about badges and challenges: over the pages, never touchable.
    static void Celebration(Transform root)
    {
        var r = Layer(root, "CoinRain", 43, false); var rain = r.gameObject.AddComponent<CoinRain>(); rain.canvas = r; rain.coins = Enumerable.Range(0, 10).Select(i => Pic(Box(r.transform, "Coin" + (i + 1), Mid, 0, 0, 40, 40), "coin")).ToArray();
        var c = Layer(root, "Toast", 44, false); var t = c.gameObject.AddComponent<Toast>(); t.canvas = c; t.Pictures(S("round_blue"), S("coins")); var a = Safe(c);
        var s = Box(a, "Small", NW, 14, -84, 340, 46); t.small = s.gameObject.AddComponent<CanvasGroup>(); t.small.blocksRaycasts = false; Pic(s, "hud"); var d = Box(s, "Sign", West, 8, 0, 36, 36); Pic(d, "round_cream"); t.smallPicture = Pic(Fill(d, "Picture"), "i_task"); t.smallWords = Words(Fill(s, "Words", 52, 12, 0, 2), "", 21, Cream, true, TextAlignmentOptions.Left, wrap: false); Shrink(t.smallWords, 16);
        var p = Box(a, "Big", NW, 0, 0, 430, 140, Mid); t.plate = p; t.big = p.gameObject.AddComponent<CanvasGroup>(); t.big.blocksRaycasts = false; t.burst = Pic(Box(p, "Burst", West, 72, 6, 216, 216, Mid), "burst", new Color(1, .82f, .35f, .9f)); Pic(Fill(p, "Back"), "bubble"); t.picture = Pic(Box(p, "Picture", West, 72, 8, 126, 126, Mid), "badge_off"); t.sign = Pic(Box(t.picture.transform, "Icon", Mid, 0, 5, 68, 68), "i_task", Cream);
        t.head = Words(Box(p, "Head", NW, 146, -13, 268, 28), "", 21, Brown, true, TextAlignmentOptions.Left, wrap: false); t.title = Words(Box(p, "Title", NW, 146, -36, 268, 38), "", 30, Ink, true, TextAlignmentOptions.Left, wrap: false); Shrink(t.title, 20); t.about = Words(Box(p, "About", NW, 146, -72, 264, 44), "", 20, Brown, false, TextAlignmentOptions.TopLeft); t.about.lineSpacing = -34; Shrink(t.about, 16);
    }

    static RectTransform Panel(UiScreen p, float w, float h) { var a = Safe(p); var b = Box(a, "Body", Mid, 0, -8, w, h); Pic(b, "panel", null, true); p.body = b; return b; }

    static void Greeting(Ui ui, Transform root, List<UiButton> back)
    {
        ui.welcome = Page(root, "Welcome", 15, Dim); ui.welcome.widest = 940; var b = Panel(ui.welcome, 940, 610); var w = ui.welcome.gameObject.AddComponent<Welcome>(); Ribbon(b, "How do you want to steer?", -12, 560, out _, 38); back.Add(Disc(b, "Close", "red", "close", NE, 10, 10, 68)); w.plain = S("card"); w.chosen = S("card_on"); w.on = S("btn_gold"); w.off = S("btn_cream");
        var t = Fill(b, "Touch", 38, 38, 56, 36); w.touch = t.gameObject; string[] pic = { "how_buttons", "how_stick", "how_tilt" }, name = { "Buttons", "Joystick", "Tilt" }, why = { "Tap the arrows. Easiest to start with", "Drag with one thumb", "Lean the whole phone" }; w.ways = new UiButton[3]; w.cards = new Image[3]; w.ticks = new Image[3];
        for (int i = 0; i < 3; i++)
        {
            var c = Blank(name[i], "card", 100, 290); c.sound = Cue.Toggle; var x = (RectTransform)c.transform; x.SetParent(t, false); x.anchorMin = new Vector2(i / 3f, 1); x.anchorMax = new Vector2((i + 1) / 3f, 1); x.pivot = Mid; x.offsetMin = new Vector2(7, -300); x.offsetMax = new Vector2(-7, 0); w.ways[i] = c; w.cards[i] = c.image;
            Pic(Box(x, "Picture", Up, 0, -14, 224, 154), pic[i]); Words(Box(x, "Name", Up, 0, -172, 240, 44), name[i], 32, Ink, true); Words(Box(x, "Why", Up, 0, -214, 226, 66), why[i], 23, Brown).lineSpacing = -30; w.ticks[i] = Pic(Box(x, "Tick", NE, 2, 4, 52, 52), "round_green"); Pic(Box(w.ticks[i].transform, "Mark", Mid, 0, 3, 28, 28), "i_check", Cream);
        }
        Words(Box(t, "Hand", NW, 12, -314, 300, 60), "Jump with your", 26, Ink, false, TextAlignmentOptions.Left, wrap: false); w.leftHand = Press(t, "Left", "cream", "Left thumb", null, NW, 216, -312, 176, 70, 25); w.rightHand = Press(t, "Right", "gold", "Right thumb", null, NW, 400, -312, 176, 70, 25);
        var k = Fill(b, "Keys", 38, 38, 56, 130); w.keys = k.gameObject; Pic(Box(k, "Picture", West, 40, 10, 400, 275), "how_keys"); Words(Fill(k, "Words", 470, 10, 40, 20), "A and D lean and turn\nW rolls faster, S slower\nSpace jumps\nR starts again", 30, Ink, false, TextAlignmentOptions.Left).lineSpacing = 0;
        w.go = Press(b, "Go", "gold", "Let's roll!", "play", Low, 0, 34, 320, 96, 38);
    }

    static void Pause(Ui ui, Transform root)
    {
        ui.pause = Page(root, "Pause", 20, Dim); var b = Panel(ui.pause, 430, 560); Ribbon(b, "Paused", -12, 330, out var pw, 42); ui.paused = pw; ui.place = Words(Box(b, "Level", Up, 0, -54, 350, 40), "", 26, Brown, true, wrap: false); Shrink(ui.place, 18);
        ui.resume = Press(b, "Resume", "gold", "Resume", "play", Up, 0, -98, 340, 102, 38); ui.restart = Press(b, "Restart", "blue", "Restart", "restart", Up, 0, -208, 340, 90, 31); ui.tune = Press(b, "Settings", "cream", "Settings", "gear", Up, 0, -306, 340, 90, 31); ui.leave = Press(b, "Map", "green", "Level map", "map", Up, 0, -404, 340, 90, 31);
    }

    static ScrollRect Scroller(RectTransform view, out RectTransform content)
    {
        var s = view.gameObject.AddComponent<ScrollRect>(); view.gameObject.AddComponent<RectMask2D>().softness = new Vector2Int(0, 14); Pic(Fill(view, "Touch"), "white", Color.clear, true); content = Fill(view, "Content"); content.anchorMin = new Vector2(0, 1); content.pivot = Up; content.sizeDelta = Vector2.zero; content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize; s.content = content; s.viewport = view; s.horizontal = false; s.elasticity = .08f; s.scrollSensitivity = 30; return s;
    }

    static void Settings(Ui ui, Transform root, List<UiButton> back)
    {
        ui.settings = Page(root, "Settings", 30, Dim); ui.settings.widest = 1080; var b = Panel(ui.settings, 1080, 650); var s = ui.settings.gameObject.AddComponent<SettingsScreen>(); Ribbon(b, "Settings", -12, 350, out _, 42); back.Add(Disc(b, "Close", "red", "close", NE, 10, 10, 72)); s.tabOn = S("btn_gold"); s.tabOff = S("btn_cream");
        s.tabs = new[] { ("Controls", "pad"), ("Sound", "speaker"), ("Display", "screen"), ("Privacy", "lock") }.Select((x, i) => { var t = Press(b, x.Item1, "cream", x.Item1, x.Item2, NW, 38, -62 - i * 88, 196, 82, 26); t.sound = Cue.Toggle; return t; }).ToArray(); s.about = Press(b, "Credits", "cream", "Credits", "heart", SW, 38, 40, 196, 82, 26);
        s.scroll = Scroller(Fill(b, "View", 250, 42, 60, 42), out s.list); var v = s.list.gameObject.AddComponent<VerticalLayoutGroup>(); v.spacing = 8; v.padding = new RectOffset(2, 2, 6, 10); v.childControlWidth = v.childControlHeight = v.childForceExpandWidth = true; v.childForceExpandHeight = false; s.slide = slide; s.flip = flip; s.choose = choose; s.press = press;
        s.iSteer = S("i_pad"); s.iSense = S("i_fps"); s.iDead = S("i_target"); s.iSee = S("i_eye"); s.iHand = S("i_hand"); s.iBuzz = S("i_buzz"); s.iTarget = S("i_target"); s.iReset = S("i_restart"); s.iSound = S("i_speaker"); s.iMusic = S("i_note"); s.iEffects = S("i_spark"); s.iNature = S("i_heart"); s.iQuality = S("i_quality"); s.iFps = S("i_fps"); s.iCalm = S("i_eye"); s.iPlain = S("i_spark"); s.iKeys = S("i_pad"); s.iStats = S("i_trophy"); s.iPrivacy = S("i_lock");
    }

    static void Credits(Ui ui, Transform root, List<UiButton> back)
    {
        ui.credits = Page(root, "Credits", 31, Dim); ui.credits.widest = 900; var b = Panel(ui.credits, 900, 650); Ribbon(b, "Credits", -12, 330, out _, 42); back.Add(Disc(b, "Close", "red", "close", NE, 10, 10, 72)); Scroller(Fill(b, "View", 46, 46, 60, 42), out var c);
        string s = File.ReadAllText(Dir + "Credits.txt").Replace("{title}", brand.title).Replace("{ofl}", File.ReadAllText(Dir + "Fonts/OFL-Baloo2.txt")); var parts = s.Split("<size=30>Font licence"); var v = c.gameObject.AddComponent<VerticalLayoutGroup>(); v.childControlWidth = v.childControlHeight = v.childForceExpandWidth = true; v.childForceExpandHeight = false; v.padding = new RectOffset(8, 8, 8, 20);
        Words(Box(c, "Words", Mid, 0, 0, 0, 0), parts[0], 23, Ink, false, TextAlignmentOptions.Top).lineSpacing = -14; Words(Box(c, "Licence", Mid, 0, 0, 0, 0), "<size=30>Font licence" + parts[1], 20, Brown, false, TextAlignmentOptions.TopLeft).lineSpacing = -14;
    }

    static void Dialog(Ui ui, Transform root)
    {
        ui.red = S("btn_red"); ui.gold = S("btn_gold"); ui.green = S("btn_green"); ui.cream = S("btn_cream"); ui.dialog = Page(root, "Dialog", 40, Dim); ui.dialog.overlay = true; var b = Panel(ui.dialog, 540, 300); ui.question = Words(Box(b, "Question", Up, 0, -44, 440, 56), "", 38, Ink, true, wrap: false); Shrink(ui.question, 24); ui.detail = Words(Box(b, "Detail", Up, 0, -100, 440, 50), "", 26, Brown); ui.yes = Press(b, "Yes", "red", "Yes", null, Low, -112, 38, 210, 86, 30); ui.no = Press(b, "No", "gold", "No", null, Low, 112, 38, 210, 86, 30);
    }

    // ---------- playing with friends ----------
    static LevelPick Pick(Transform parent, float y, float w)
    {
        var t = Box(parent, "Level", NW, 0, y, w, 270); var p = t.gameObject.AddComponent<LevelPick>(); Pic(Box(t, "Glow", Up, 0, 6, 210, 210), "glow", new Color(1, 1, 1, .7f)); p.isle = Pic(Box(t, "Isle", Up, 0, 0, 190, 190), "isle01"); p.title = Words(Box(t, "Title", Up, 0, -190, w - 20, 40), "", 27, Ink, true, wrap: false); Shrink(p.title, 18);
        p.prev = Disc(t, "Previous", "cream", "back", NW, 2, -62, 68, Cue.Toggle); p.next = Disc(t, "Next", "cream", "next", NE, -2, -62, 68, Cue.Toggle); return p;
    }

    static void Friends(Ui ui, Transform root, List<UiButton> back)
    {
        var o = ui.rooms = ui.gameObject.AddComponent<Rooms>(); o.entry = Press(ui.menu.body, "Together", "blue", "Ride together", "friends", SE, -24, 22, 316, 88, 31); o.on = S("btn_gold"); o.off = S("btn_cream"); o.plain = S("card"); o.chosen = S("card_on"); o.ready = S("btn_gold"); o.waiting = S("btn_grey"); var scarves = Cosmetics.All.Select(i => S("look_" + i.id)).ToArray();
        UiButton Shut(Transform b) { var x = Disc(b, "Close", "red", "close", NE, 10, 10, 72); return x; }

        o.together = Page(root, "Together", 14, Dim); var a = Panel(o.together, 800, 632); Ribbon(a, "Ride together", -12, 440, out _, 42); back.Add(Shut(a)); o.blue = S("btn_blue"); o.flat = big.material;
        o.nameRow = Box(a, "NameRow", Up, 0, -76, 800, 116); o.quickRow = Box(a, "QuickRow", Up, 0, -216, 800, 144); o.roomRow = Box(a, "RoomRow", Up, 0, -378, 800, 184);
        o.quick = Press(o.quickRow, "Quick", "gold", "Quick match", "flag", Up, 0, 0, 704, 104, 40); Words(Box(o.quickRow, "Why", Up, 0, -110, 704, 34), "Race against other players. The game gives you a name.", 23, Brown, false, wrap: false);
        Words(Box(o.nameRow, "Name", NW, 48, 0, 170, 76), "Your name", 28, Ink, true, TextAlignmentOptions.Left, wrap: false); var f = Box(o.nameRow, "Field", NW, 220, 0, 400, 76); o.called = f.gameObject.AddComponent<TMP_InputField>(); o.called.targetGraphic = Pic(f, "card_on", null, true); o.called.transition = Selectable.Transition.None; o.called.navigation = new Navigation { mode = Navigation.Mode.None };
        var fv = Fill(f, "View", 22, 60, 8, 12); fv.gameObject.AddComponent<RectMask2D>(); var ft = Words(Fill(fv, "Text"), "", 32, Ink, true, TextAlignmentOptions.Left, wrap: false); ft.richText = false; o.called.textViewport = fv; o.called.textComponent = ft; o.called.characterLimit = RiderName.Longest; o.called.richText = false; o.called.caretColor = Ink; o.called.customCaretColor = true; o.called.caretWidth = 3; o.called.selectionColor = new Color(1, .79f, .2f, .6f); Pic(Box(f, "Pencil", East, -18, 2, 34, 34), "i_pencil", Brown);
        Words(Box(o.nameRow, "Hint", NW, 224, -78, 520, 34), "Your friends see it. A nickname is best.", 22, Brown, false, TextAlignmentOptions.Left, wrap: false);
        o.open = Press(o.roomRow, "Open", "gold", "Open a room", "home", NW, 48, 0, 342, 104, 33); o.enter = Press(o.roomRow, "Join", "blue", "Join a room", "friends", NE, -48, 0, 342, 104, 33);
        o.codeWhy = Words(Box(o.roomRow, "OpenWhy", NW, 48, -114, 342, 70), "", 23, Brown, false, TextAlignmentOptions.Top); o.codeWhy.lineSpacing = -30; Words(Box(o.roomRow, "JoinWhy", NE, -48, -114, 342, 70), "A friend has sent you a code", 23, Brown, false, TextAlignmentOptions.Top).lineSpacing = -30;

        o.create = Page(root, "OpenRoom", 15, Dim); var c = Panel(o.create, 800, 500); Ribbon(c, "Open a room", -12, 420, out _, 42); back.Add(Shut(c)); Words(Box(c, "First", NW, 48, -62, 330, 36), "First ride", 26, Brown, true, wrap: false); o.pick = Pick(c, -104, 330); ((RectTransform)o.pick.transform).anchoredPosition = new Vector2(48, -104);
        Words(Box(c, "Riders", NE, -48, -62, 330, 36), "How many riders?", 26, Brown, true, wrap: false); o.seats = Enumerable.Range(2, 3).Select(i => { var x = Press(c, "Seats" + i, "cream", i.ToString(), null, NE, -48 - (4 - i) * 112, -108, 106, 92, 40); x.sound = Cue.Toggle; return x; }).ToArray();
        Words(Box(c, "Why", NE, -48, -214, 330, 104), "Only friends with your code can come in. You choose the levels and start the rides.", 23, Brown, false, TextAlignmentOptions.Top).lineSpacing = -30; o.go = Press(c, "Go", "gold", "Open the room", "next", SE, -48, 38, 330, 104, 34);

        o.join = Page(root, "JoinRoom", 15, Dim); o.join.widest = 960; var j = Panel(o.join, 960, 610); Ribbon(j, "Join a room", -12, 400, out _, 42); back.Add(Shut(j)); o.boxes = new TMP_Text[6]; o.frames = new Image[6];
        for (int i = 0; i < 6; i++) { var x = Box(j, "Box" + (i + 1), Up, (i - 2.5f) * 94, -58, 86, 96); o.frames[i] = Pic(x, "card"); o.boxes[i] = Words(Fill(x, "Letter", 0, 0, 0, 6), "", 54, Ink, true, wrap: false); }
        o.hint = Words(Box(j, "Hint", Up, 0, -156, 700, 34), "", 23, Brown, false, wrap: false); o.keys = new UiButton[RoomCode.Letters.Length];
        for (int i = 0; i < o.keys.Length; i++) { int row = i / 11, n = row == 2 ? o.keys.Length - 22 : 11; var x = Press(j, "Key" + RoomCode.Letters[i], "cream", RoomCode.Letters[i].ToString(), null, Up, (i % 11 - (n - 1) / 2f) * 80, -198 - row * 84, 76, 80, 34); x.sound = Cue.Toggle; x.label.rectTransform.offsetMin = new Vector2(4, 12); x.label.rectTransform.offsetMax = new Vector2(-4, -4); o.keys[i] = x; }
        o.paste = Press(j, "Paste", "cream", "Paste", "copy", SW, 46, 36, 190, 92, 28); o.erase = Press(j, "Erase", "cream", "Erase", "erase", SW, 246, 36, 190, 92, 28); o.enterCode = Press(j, "Enter", "gold", "Join", "next", SE, -46, 36, 340, 92, 36);

        o.lobby = Page(root, "Lobby", 16, Dim); o.lobby.widest = 1080; var l = Panel(o.lobby, 1080, 650); var y = o.lobby.gameObject.AddComponent<Lobby>(); Ribbon(l, "Your room", -12, 350, out _, 42); y.leave = Shut(l); y.scarves = scarves; y.gold = S("btn_gold"); y.green = S("btn_green"); y.grey = S("btn_grey"); y.blue = S("btn_blue"); y.goldButton = S("btn_gold"); y.greyButton = S("btn_grey"); y.creamButton = S("btn_cream");
        var k = Box(l, "Code", NW, 38, -62, 316, 124); Pic(k, "card_on"); Words(Box(k, "Name", Up, 0, -10, 280, 32), "Room code", 23, Brown, false, wrap: false); y.code = Words(Box(k, "Letters", Up, 0, -36, 300, 74), "", 56, Ink, true, wrap: false); y.code.characterSpacing = 14; Shrink(y.code, 40);
        y.copy = Press(l, "Copy", "cream", "Copy", "copy", NW, 38, -194, 154, 78, 24); y.share = Press(l, "Share", "cream", "Share", "share", NW, 200, -194, 154, 78, 24); y.pick = Pick(l, -290, 316); ((RectTransform)y.pick.transform).anchoredPosition = new Vector2(38, -290); y.host = Words(Box(l, "Who", NW, 38, -524, 316, 34), "", 22, Brown, false, wrap: false); Shrink(y.host, 17);
        y.rows = Enumerable.Range(0, Room.Most).Select(i =>
        {
            var x = Fill(l, "Seat" + (i + 1), 372, 38); x.anchorMin = new Vector2(0, 1); x.offsetMin = new Vector2(372, -146 - i * 90); x.offsetMax = new Vector2(-38, -62 - i * 90); Pic(x, "card"); var u = Fill(x, "Rider"); var e = Fill(x, "Empty"); Words(Fill(e, "Words", 0, 0, 0, 6), "Free seat", 25, Brown).alpha = .75f;
            var look = Pic(Box(u, "Look", West, 12, 2, 70, 70), "look_scarf_cherry"); var nm = Words(Fill(u, "Name", 100, 176, 8, 36), "", 30, Ink, true, TextAlignmentOptions.Left, wrap: false); nm.richText = false; Shrink(nm, 18); var crown = Pic(Box(u, "Host", SW, 100, 12, 26, 26), "i_crown", Hex("#E39A12")); var pg = Words(Box(u, "Ping", SW, 134, 8, 130, 32), "", 21, Brown, false, TextAlignmentOptions.Left, wrap: false);
            var st = Box(u, "State", East, -14, 1, 152, 56); var sp = Pic(st, "btn_grey"); var sw = Words(Fill(st, "Words", 8, 8, 2, 9), "", 23, Ink, true, wrap: false); Shrink(sw, 16); return new Lobby.SeatRow { filled = u.gameObject, empty = e.gameObject, look = look, name = nm, crown = crown, ping = pg, state = sp, words = sw };
        }).ToArray();
        var mo = Fill(l, "Mode"); mo.anchorMin = new Vector2(0, 1); mo.offsetMin = new Vector2(372, -500); mo.offsetMax = new Vector2(-38, -424); var ch = Fill(mo, "Choice"); y.modes = ch.gameObject;
        SideBySide(ch); y.ride = ModeCard(ch, "RideTogether", "Ride together", "mode_ride", 76); y.race = ModeCard(ch, "Race", "Classic Race", "mode_classic", 76); y.chaos = ModeCard(ch, "Chaos", "Cheese Chaos", "mode_chaos", 76); y.rideSign = S("mode_ride"); y.raceSign = S("mode_classic"); y.chaosSign = S("mode_chaos");
        var mc = Fill(mo, "Card"); Pic(mc, "card"); y.modeCard = mc.gameObject; y.modeSign = Pic(Box(mc, "Icon", West, 14, 1, 58, 58), "mode_ride"); y.modeWords = Words(Fill(mc, "Words", 84, 16, 0, 4), "", 26, Ink, false, TextAlignmentOptions.Left, wrap: false); Shrink(y.modeWords, 18);
        y.main = Press(l, "Main", "gold", "Start", "play", SE, -38, 36, 290, 100, 38); y.hint = Words(Fill(l, "Hint", 378, 344, 0, 36), "", 24, Brown, false, TextAlignmentOptions.Left); y.hint.rectTransform.anchorMax = new Vector2(1, 0); y.hint.rectTransform.offsetMax = new Vector2(-344, 136); y.hint.lineSpacing = -30; Shrink(y.hint, 18);

        o.over = Page(root, "RideOver", 12); var v = o.over.gameObject.AddComponent<RideOver>(); var b = Box(Safe(o.over), "Card", East, -14, -14, 380, 560); Pic(b, "panel", null, true); o.over.body = b; v.scarves = scarves; Ribbon(b, "You made it!", -14, 384, out var h, 38); v.heading = h; v.title = Words(Box(b, "Level", Up, 0, -52, 310, 34), "", 24, Brown, true, wrap: false); Shrink(v.title, 16);
        v.rows = Enumerable.Range(0, Room.Most).Select(i => { var t = Box(b, "Rider" + (i + 1), Up, 0, -96 - i * 80, 316, 72); Pic(t, "card"); var look = Pic(Box(t, "Look", West, 8, 1, 58, 58), "look_scarf_cherry"); var nm = Words(Fill(t, "Name", 74, 116, 0, 5), "", 25, Ink, true, TextAlignmentOptions.Left, wrap: false); nm.richText = false; Shrink(nm, 16); var tm = Words(Fill(t, "Time", 196, 14, 0, 5), "", 24, Brown, true, TextAlignmentOptions.Right, wrap: false); Shrink(tm, 16); return new RideOver.Row { all = t.gameObject, look = look, name = nm, time = tm }; }).ToArray();
        v.back = Press(b, "Back", "gold", "Back to the room", "friends", Low, 0, 32, 316, 92, 28);

        Contest(o, root, scarves);

        o.wait = Page(root, "Waiting", 41, Dim); o.wait.overlay = true; var q = Panel(o.wait, 520, 360); o.cheese = Box(q, "Cheese", Up, 0, -44, 124, 124, Mid); o.cheese.anchoredPosition = new Vector2(0, -106); Pic(o.cheese, "cheese"); o.waitWords = Words(Box(q, "Words", Up, 0, -182, 440, 62), "", 27, Ink, true); o.waitWords.lineSpacing = -30; Shrink(o.waitWords, 20); o.cancel = Press(q, "Cancel", "cream", "Cancel", "close", Low, 0, 34, 230, 84, 28);

        var nl = Layer(root, "Message", 45, false); var nb = Box(Safe(nl), "Bubble", Up, 0, -176, 560, 66); o.note = nb.gameObject.AddComponent<CanvasGroup>(); o.note.alpha = 0; o.note.blocksRaycasts = false; Pic(nb, "bubble"); var fit = nb.gameObject.AddComponent<ContentSizeFitter>(); fit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize; var hz = nb.gameObject.AddComponent<HorizontalLayoutGroup>(); hz.padding = new RectOffset(28, 28, 4, 14); hz.childAlignment = TextAnchor.MiddleCenter; hz.childControlWidth = hz.childControlHeight = true; hz.childForceExpandWidth = false; o.noteWords = Words(Box(nb, "Words", Mid, 0, 0, 400, 44), "", 25, Ink, false, wrap: false); o.noteWords.richText = false;
        var tl = Layer(root, "Names", -1, false); var nt = tl.gameObject.AddComponent<NameTags>(); nt.tags = Enumerable.Range(0, Room.Most - 1).Select(i => { var t = Box(tl.transform, "Name" + (i + 1), SW, 0, 0, 120, 36, Low); var g = t.gameObject.AddComponent<CanvasGroup>(); g.alpha = 0; Pic(t, "hud"); var w = Words(Fill(t, "Words", 4, 4, 0, 2), "", 22, Cream, true, wrap: false); w.richText = false; return new NameTags.Tag { at = t, shown = g, name = w }; }).ToArray();
    }

    static void SideBySide(RectTransform t) { var h = t.gameObject.AddComponent<HorizontalLayoutGroup>(); h.spacing = 8; h.childControlWidth = h.childControlHeight = h.childForceExpandWidth = h.childForceExpandHeight = true; }
    /// One of several ways to ride: a button with a coloured picture. Two short lines when there is little room.
    static UiButton ModeCard(Transform row, string name, string label, string sprite, float high)
    {
        var b = Press(row, name, "cream", label, null, Mid, 0, 0, 200, high, 26); b.sound = Cue.Toggle; b.label.textWrappingMode = TextWrappingModes.Normal; b.label.lineSpacing = -30; b.label.rectTransform.offsetMin = new Vector2(sprite != null ? high - 4 : 12, 10); b.label.rectTransform.offsetMax = new Vector2(-10, -4); if (sprite == null) return b;
        b.icon.gameObject.SetActive(true); b.icon.sprite = S(sprite); b.icon.color = Color.white; b.icon.rectTransform.sizeDelta = new Vector2(high - 20, high - 20); b.icon.rectTransform.anchoredPosition = new Vector2(high / 2, 4); return b;
    }

    static void Contest(Rooms o, Transform root, Sprite[] scarves)
    {
        // looking for others
        o.search = Page(root, "Search", 16, Dim); var a = Panel(o.search, 800, 650); var s = o.search.gameObject.AddComponent<Search>(); Ribbon(a, "Quick match", -12, 400, out _, 42); s.looks = scarves; s.plain = S("card"); s.chosen = S("card_on"); s.cheese = Box(a, "Cheese", Up, 0, -94, 84, 84, Mid); Pic(s.cheese, "cheese");
        s.heading = Words(Box(a, "Heading", Up, 0, -138, 700, 46), "", 34, Ink, true, wrap: false); Shrink(s.heading, 22); s.detail = Words(Box(a, "Detail", Up, 0, -180, 700, 34), "", 24, Brown, false, wrap: false); Shrink(s.detail, 18);
        s.seats = Enumerable.Range(0, Room.Most).Select(i =>
        {
            var t = Box(a, "Seat" + (i + 1), Up, (i - 1.5f) * 180, -220, 172, 164); var card = Pic(t, "card"); var f = Fill(t, "Rider"); var e = Fill(t, "Empty"); Pic(Box(e, "Icon", Up, 0, -30, 56, 56), "i_friends", new Color(Brown.r, Brown.g, Brown.b, .3f)); Words(Box(e, "Words", Up, 0, -104, 156, 32), "Free seat", 23, Brown, false, wrap: false).alpha = .75f;
            var look = Pic(Box(f, "Look", Up, 0, -10, 86, 86), "look_scarf_cherry"); var nm = Words(Box(f, "Name", Up, 0, -98, 156, 32), "", 24, Ink, true, wrap: false); nm.richText = false; Shrink(nm, 16); var no = Words(Box(f, "Note", Up, 0, -126, 156, 28), "", 21, Brown, false, wrap: false); return new Search.Seat { at = t, filled = f.gameObject, empty = e.gameObject, card = card, look = look, name = nm, note = no };
        }).ToArray();
        var ck = Box(a, "Time", Up, -177, -394, 136, 46); Pic(ck, "card"); Pic(Box(ck, "Icon", West, 14, 0, 28, 28), "i_clock", Brown); s.clock = Words(Fill(ck, "Words", 48, 12, 0, 2), "0:00", 25, Ink, true, TextAlignmentOptions.Left, wrap: false);
        var li = Box(a, "Line", Up, 73, -394, 344, 46); Pic(li, "card"); s.bars = Enumerable.Range(0, 3).Select(i => Pic(Box(li, "Bar" + (i + 1), SW, 20 + i * 14, 12, 10, 10 + i * 7), "pill", Brown)).ToArray(); s.line = Words(Fill(li, "Words", 74, 12, 0, 2), "", 24, Ink, false, TextAlignmentOptions.Left, wrap: false); Shrink(s.line, 18);
        s.wishRow = Box(a, "Wish", Up, 0, -450, 712, 72); SideBySide(s.wishRow); s.on = S("btn_gold"); s.off = S("btn_cream"); s.wishes = new[] { ModeCard(s.wishRow, "WishEither", "Either one", null, 72), ModeCard(s.wishRow, "WishClassic", "Classic Race", "mode_classic", 72), ModeCard(s.wishRow, "WishChaos", "Cheese Chaos", "mode_chaos", 72) };
        s.cancel = Press(a, "Cancel", "cream", "Cancel", "close", Low, 0, 30, 250, 88, 30); s.keep = Press(a, "Keep", "gold", "Keep looking", "restart", Low, 84, 30, 330, 88, 31); s.stop = Press(a, "Stop", "cream", "Stop", "close", Low, -171, 30, 164, 88, 28);

        // watching the others
        o.watch = Page(root, "Watch", 12); var b = Safe(o.watch); var w = o.watch.gameObject.AddComponent<Spectate>(); w.list = Rivals(b, -16, Room.Most, false); Ribbon(b, "You made it!", -52, 380, out var h, 40); w.heading = h; w.closing = Closing(b, -98, out w.closes); w.leave = Press(b, "Leave", "red", "Leave", null, NE, -18, -18, 130, 76, 25);
        var bar = Box(b, "Watched", Low, 0, 22, 372, 72); Pic(bar, "hud"); Pic(Box(bar, "Eye", West, 20, 1, 36, 36), "i_eye", Cream); w.who = Words(Fill(bar, "Words", 66, 22, 0, 4), "", 27, Cream, true, wrap: false); w.who.richText = false; Shrink(w.who, 17); w.prev = Disc(b, "Previous", "cream", "back", Low, -238, 16, 84, Cue.Toggle); w.next = Disc(b, "Next", "cream", "next", Low, 238, 16, 84, Cue.Toggle);

        // who stands where
        o.podium = Page(root, "Podium", 12); var c = Box(Safe(o.podium), "Card", East, -14, -14, 420, 650); Pic(c, "panel", null, true); o.podium.body = c; var v = o.podium.gameObject.AddComponent<Podium>(); v.card = c; v.looks = scarves; v.gold = S("btn_gold"); v.cream = S("btn_cream"); v.grey = S("btn_grey"); v.toRoom = S("i_friends"); v.toMatch = S("i_flag"); v.once = S("i_restart"); v.not = S("i_close");
        Ribbon(c, "Nice ride!", -14, 400, out var ph, 40); v.heading = ph; v.title = Words(Box(c, "Level", Up, 0, -50, 340, 32), "", 24, Brown, true, wrap: false); Shrink(v.title, 16); v.columns = Box(c, "Steps", Up, 0, -84, 372, 254);
        GameObject You(Transform on, Vector2 at, float x, float y) { var t = Box(on, "You", at, x, y, 60, 32, Mid); Pic(t, "btn_blue"); Words(Fill(t, "Words", 2, 2, 0, 5), "You", 18, Cream, true, line: true, wrap: false); return t.gameObject; }
        Podium.Step Step(int i, float x, float high, float face)
        {
            var t = Box(v.columns, "Step" + (i + 1), Low, x, 0, 120, 254); var bl = Box(t, "Block", Low, 0, 0, 120, high); Pic(bl, i == 0 ? "card_on" : "card"); var pl = Words(Fill(bl, "Place", 0, 0, 0, 4), RaceList.Nth[i + 1], i == 0 ? 40 : i == 1 ? 33 : 28, Ink, true, wrap: false);
            var tm = Words(Box(t, "Time", Low, 0, high - 4, 120, 34), "", 21, Brown, true, wrap: false); Shrink(tm, 16); var nm = Words(Box(t, "Name", Low, 0, high + 20, 120, 35), "", 22, Ink, true, wrap: false); nm.richText = false; Shrink(nm, 16); var lk = Pic(Box(t, "Look", Low, 0, high + 52, face, face), "look_scarf_cherry");
            Image cr = null; if (i == 0) cr = Pic(Box(t, "Crown", Low, 0, high + 52 + face - 8, 38, 38), "i_crown", Hex("#E39A12")); return new Podium.Step { all = t.gameObject, look = lk, crown = cr, name = nm, time = tm, place = pl, you = You(lk.transform, SE, -4, 10) };
        }
        var fo = Box(c, "Fourth", Up, 0, -346, 356, 58); Pic(fo, "card"); var fl = Pic(Box(fo, "Look", West, 62, 1, 46, 46), "look_scarf_cherry"); var fn = Words(Fill(fo, "Name", 118, 128, 0, 4), "", 22, Ink, true, TextAlignmentOptions.Left, wrap: false); fn.richText = false; Shrink(fn, 16); var ft = Words(Fill(fo, "Time", 236, 12, 0, 4), "", 20, Brown, true, TextAlignmentOptions.Right, wrap: false); Shrink(ft, 16);
        v.steps = new[] { Step(0, 0, 84, 88), Step(1, -124, 60, 76), Step(2, 124, 42, 76), new Podium.Step { all = fo.gameObject, look = fl, name = fn, time = ft, place = Words(Box(fo, "Place", West, 10, 2, 50, 40), "4th", 25, Ink, true, wrap: false), you = You(fl.transform, Low, 0, 6) } };
        v.votes = Words(Box(c, "Votes", Low, 0, 211, 356, 32), "", 22, Brown, true, wrap: false); Shrink(v.votes, 16); v.again = Press(c, "Again", "gold", "Race again", "restart", Low, 0, 122, 356, 88, 34); v.back = Press(c, "Back", "cream", "To the room", "friends", Low, -71, 34, 214, 80, 23); v.leave = Press(c, "Leave", "red", "Leave", null, Low, 111, 34, 134, 80, 24);
    }

    static void Loading(Ui ui, Transform root)
    {
        var c = Layer(root, "Curtain", 50, true); var k = ui.curtain = c.gameObject.AddComponent<Curtain>(); k.canvas = c; var ve = Fill(c.transform, "Veil"); Pic(ve, "white", Hex("#FFEDD6"), true); k.veil = ve.gameObject.AddComponent<CanvasGroup>();
        k.sheet = Fill(c.transform, "Clouds"); Pic(k.sheet, "white", Sky, true); foreach (int way in new[] { 1, -1 }) for (int i = 0; i < 4; i++) { var p = Box(k.sheet, "Puffs", way > 0 ? NW : SW, i * 512 - 60, way > 0 ? -2 : 2, 512, 110, new Vector2(0, way > 0 ? 0 : 1)); Pic(p, "puffs"); if (way < 0) { p.pivot = new Vector2(0, 0); p.localScale = new Vector3(1, -1, 1); } }
        for (int i = 0; i < 4; i++) Pic(Box(k.sheet, "Floor", SW, i * 512 - 200, -10, 512, 110), "puffs"); var g = Fill(k.sheet, "Scenery"); k.scenery = g.gameObject.AddComponent<CanvasGroup>(); var gl = Box(g, "Glow", Mid, 0, 60, 620, 620); Pic(gl, "glow", new Color(1, 1, 1, .5f)); var mid = Box(g, "Wheel", Mid, 0, 40, 0, 0); k.mouse = Box(mid, "Mouse", Mid, 0, 122, 156, 156); Pic(k.mouse, "mouse"); k.cheese = Box(mid, "Cheese", Mid, 0, 0, 190, 190); Pic(k.cheese, "cheese");
        k.title = Words(Box(g, "Title", Mid, 0, -108, 900, 70), "", 50, Cream, true, line: true, wrap: false); var ba = Box(g, "Bar", Mid, 0, -166, 380, 28); Pic(ba, "track"); var full = Fill(ba, "Room", 5, 5, 5, 5); k.bar = Fill(full, "Done"); Pic(k.bar, "pill", Hex("#FFC531")); k.tip = Words(Box(g, "Tip", Low, 0, 122, 900, 44), "", 27, Ink, false, wrap: false);
    }
}
