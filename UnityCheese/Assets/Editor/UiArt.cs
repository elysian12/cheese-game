using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// Portraits of the game's own models for the interface: islands for the map, the mouse, the wheel. Run once, the pictures are kept in Assets/UI/Sprites.
/// Unity -batchmode -quit -executeMethod UiArt.Render   (needs a graphics device: no -nographics)
public static class UiArt
{
    const string Out = "Assets/UI/Sprites/";
    static readonly string[] isles = { "Welcome", "Orchard", "Grove", "Treehouse", "Village", "Mill", "Works", "Market", "GreatWheel", "Hall" };      // one per level

    /// Only the pictures for the wardrobe: -executeMethod UiArt.RenderLooks
    public static void RenderLooks() { looks = true; Render(); }
    static bool looks;

    [MenuItem("Cheese/Render interface portraits")]
    public static void Render()
    {
        Directory.CreateDirectory(Out); ShaderUtil.allowAsyncCompilation = false;
        EditorSceneManager.OpenScene("Assets/Levels/Level_01.unity");              // light, sky colours and the finished mouse
        QualitySettings.SetQualityLevel(QualitySettings.names.Length - 1, true); Shader.DisableKeyword("CHEESE_LITE"); RenderSettings.fog = false;
        var rider = Object.FindAnyObjectByType<CheeseRider>(); rider.transform.SetPositionAndRotation(new Vector3(0, 500, 0), Quaternion.identity); Shader.SetGlobalVector("_CheeseBall", new Vector4(0, -999, 0, .16f));
        foreach (var root in rider.gameObject.scene.GetRootGameObjects()) if (root != rider.gameObject && !root.GetComponent<Light>()) root.SetActive(false);
        foreach (var p in rider.GetComponentsInChildren<ParticleSystem>()) p.gameObject.SetActive(false);
        var cam = new GameObject("Portrait").AddComponent<Camera>(); cam.clearFlags = CameraClearFlags.SolidColor; cam.orthographic = true; cam.nearClipPlane = .1f; cam.farClipPlane = 300; cam.GetUniversalAdditionalCameraData().antialiasing = AntialiasingMode.None;

        var sun = Object.FindAnyObjectByType<Light>(); sun.transform.rotation = Quaternion.Euler(38, 150, 0);      // from over the left shoulder, whatever faces us
        void Take(string name, GameObject what, Vector3 from, int w, int h, float margin = 1.04f, Bounds? only = null, bool round = false)
        {
            var rs = what.GetComponentsInChildren<Renderer>().Where(r => r.enabled && r is not ParticleSystemRenderer).ToArray(); var b = only ?? rs[0].bounds; if (only == null) foreach (var r in rs) b.Encapsulate(r.bounds);
            cam.transform.position = b.center + from.normalized * 90; cam.transform.LookAt(b.center); var at = cam.worldToCameraMatrix; float x = 0, y = 0;
            for (int i = 0; i < 8; i++) { var c = at.MultiplyPoint3x4(b.center + Vector3.Scale(b.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1))); x = Mathf.Max(x, Mathf.Abs(c.x)); y = Mathf.Max(y, Mathf.Abs(c.y)); }
            cam.aspect = (float)w / h; cam.orthographicSize = Mathf.Max(y, x * h / w) * margin;
            var rt = new RenderTexture(w * 2, h * 2, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 8 }; cam.targetTexture = rt;
            Color[] On(Color back) { cam.backgroundColor = back; cam.Render(); cam.Render(); RenderTexture.active = rt; var t = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); t.Apply(); return t.GetPixels(); }
            var black = On(Color.black); var white = On(Color.white); var full = new Color[w * h];                    // the difference between the two is how much one can see through
            for (int i = 0; i < full.Length; i++)
            {
                Color sum = default; float a = 0; for (int k = 0; k < 4; k++) { int j = (i / w * 2 + k / 2) * w * 2 + i % w * 2 + k % 2; float o = Mathf.Clamp01(1 - (white[j].g - black[j].g)); a += o; sum += black[j]; }
                full[i] = a < .01f ? new Color(1, 1, 1, 0) : new Color(sum.r / a, sum.g / a, sum.b / a, a / 4);
            }
            if (round) for (int i = 0; i < full.Length; i++) { var c = Color.Lerp(new Color32(0x8F, 0xD3, 0xF5, 255), full[i], full[i].a); c.a = Mathf.Clamp01(w / 2f - new Vector2(i % w + .5f - w / 2f, i / w + .5f - h / 2f).magnitude); full[i] = c; }
            var pic = new Texture2D(w, h, TextureFormat.RGBA32, false); pic.SetPixels(full); File.WriteAllBytes($"{Out}{name}.png", pic.EncodeToPNG()); cam.targetTexture = null;
        }

        rider.gameObject.SetActive(true); if (looks) { Looks(); return; }
        void Looks()
        {
            var m = rider.GetComponent<MouseAnimator>().mouse; var day = sun.transform.rotation; var neck = m.TransformPoint(0, .33f, .08f);
            foreach (var it in Cosmetics.All)
            {
                if (it.slot == Cosmetics.Slot.Trail || it.id == "hat_none") continue;                      // painted by Tools/make_looks.py
                if (it.slot == Cosmetics.Slot.Hat) { m.gameObject.SetActive(true); rider.wheel.gameObject.SetActive(false); Cosmetics.Dress(rider); Cosmetics.Show(rider, it); sun.transform.rotation = day; Take("look_" + it.id, rider.gameObject, new Vector3(.35f, .22f, 1), 192, 192, 1, new Bounds(m.TransformPoint(0, .60f, .02f), new Vector3(.62f, .62f, .1f)), true); continue; }
                bool scarf = it.slot == Cosmetics.Slot.Scarf; m.gameObject.SetActive(scarf); rider.wheel.gameObject.SetActive(!scarf); Cosmetics.Show(rider, it); sun.transform.rotation = scarf ? day : Quaternion.LookRotation(new Vector3(-1, -.45f, .35f));
                if (scarf) Take("look_" + it.id, rider.gameObject, new Vector3(.35f, .1f, 1), 192, 192, 1, new Bounds(neck, new Vector3(.5f, .5f, .1f)), true); else Take("look_" + it.id, rider.gameObject, new Vector3(1, 0, .02f), 192, 192);
            }
            AssetDatabase.Refresh(); Debug.Log("CHEESE looks rendered");
        }
        var parts = rider.GetComponentsInChildren<Transform>(); var mouse = rider.GetComponent<MouseAnimator>().mouse;
        Take("ride", rider.gameObject, new Vector3(.55f, .16f, 1), 512, 640);
        var usual = sun.transform.rotation; sun.transform.rotation = Quaternion.LookRotation(new Vector3(-1, -.45f, .35f)); mouse.gameObject.SetActive(false); Take("cheese", rider.gameObject, new Vector3(1, 0, .02f), 384, 384); sun.transform.rotation = usual; mouse.gameObject.SetActive(true);
        rider.wheel.gameObject.SetActive(false); var head = mouse.TransformPoint(0, .56f, .05f); Take("mouse", rider.gameObject, new Vector3(0, .05f, 1), 320, 320, 1, new Bounds(head, new Vector3(.72f, .66f, .1f))); rider.gameObject.SetActive(false);

        for (int i = 0; i < isles.Length; i++)
        {
            var go = new GameObject("Isle"); var src = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Art/SM_Isle{isles[i]}.fbx"); var m = (GameObject)Object.Instantiate(src, go.transform); m.transform.localRotation = Quaternion.Euler(0, 90, 0) * m.transform.localRotation;
            foreach (var r in m.GetComponentsInChildren<Renderer>()) r.sharedMaterials = r.sharedMaterials.Select(x => AssetDatabase.LoadAssetAtPath<Material>($"Assets/Materials/{x.name}.mat")).ToArray();
            foreach (var r in m.GetComponentsInChildren<MeshRenderer>().Where(r => r.name.StartsWith("Hub")).ToArray()) { var s = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/SM_Sails.fbx"), go.transform); s.transform.position = r.bounds.center; s.transform.rotation = Quaternion.Euler(0, 90, 0) * s.transform.rotation; foreach (var q in s.GetComponentsInChildren<Renderer>()) q.sharedMaterials = q.sharedMaterials.Select(x => AssetDatabase.LoadAssetAtPath<Material>($"Assets/Materials/{x.name}.mat")).ToArray(); r.enabled = false; }
            Take($"isle{i + 1:00}", go, new Vector3(.25f, .42f, 1), 512, 512, 1); Object.DestroyImmediate(go);
        }
        AssetDatabase.Refresh(); Debug.Log("CHEESE portraits rendered");
    }
}
