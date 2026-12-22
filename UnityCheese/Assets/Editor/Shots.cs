using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

/// Fixed-camera captures for before/after comparisons. Never saves the scene.
/// Unity -batchmode -quit -executeMethod Shots.Take -shots <folder> : one subfolder per quality level
public static class Shots
{
    static readonly (string name, Vector3 rider, float yaw)[] Ride =   // the game camera at these spots
    {
        ("1_start", new Vector3(0, .5f, -4), 0), ("2_ramp", new Vector3(0, 1.1f, 28), 0), ("3_turn", new Vector3(0, 2.8f, 47), 50),
        ("4_beam", new Vector3(12, 2.8f, 47.8f), 90), ("5_steps", new Vector3(60, .2f, 47.8f), 90), ("6_finish", new Vector3(90.7f, 1.3f, 60), 0),
    };
    static readonly (string name, Vector3 eye, Vector3 look)[] Close =
    {
        ("7_character", new Vector3(-2.1f, 1.5f, -1.4f), new Vector3(0, .85f, -4)), ("8_wood", new Vector3(-3.2f, 1.6f, 9), new Vector3(-.5f, 0, 12.5f)),
        ("9_island", new Vector3(8, 4.5f, 12), new Vector3(19, -.5f, 21)),
        ("10_village", new Vector3(10.5f, 2.6f, 11.5f), new Vector3(19, -.6f, 21)), ("11_vegetation", new Vector3(66, -1.2f, 61), new Vector3(71.5f, -3.1f, 65.5f)), ("12_overview", new Vector3(-26, 27, -24), new Vector3(48, -4, 46)),
    };

    static readonly (string name, Vector3 eye, Vector3 look)[] Portrait =      // the hero at the start, through a longer lens
    {
        ("h1_front", new Vector3(0, 1.75f, -.6f), new Vector3(0, .92f, -4)), ("h2_rear", new Vector3(0, 1.75f, -7.4f), new Vector3(0, .92f, -4)), ("h3_side", new Vector3(-3.4f, 1.55f, -4), new Vector3(0, .92f, -4)),
        ("h4_quarter", new Vector3(-2.2f, 1.75f, -1.4f), new Vector3(0, .92f, -4)), ("h5_rearquarter", new Vector3(-2, 1.85f, -6.7f), new Vector3(0, .92f, -4)), ("h6_wheel", new Vector3(-1.5f, .95f, -2.9f), new Vector3(0, .52f, -4)),
        ("h7_face", new Vector3(-.75f, 1.5f, -2.35f), new Vector3(0, 1.38f, -4)),
    };

    public static void Take()
    {
        string[] args = Environment.GetCommandLineArgs();
        string root = args[Array.IndexOf(args, "-shots") + 1], dir = root;
        ShaderUtil.allowAsyncCompilation = false;
        EditorSceneManager.OpenScene("Assets/Sky.unity");
        var rider = UnityEngine.Object.FindAnyObjectByType<CheeseRider>();
        var cam = rider.cam;
        var quality = UnityEngine.Object.FindAnyObjectByType<Quality>();
        foreach (var g in UnityEngine.Object.FindObjectsByType<LODGroup>()) g.fadeMode = LODFadeMode.None;   // a still cannot wait for a dissolve
        var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
        cam.targetTexture = rt;
        void Snap(string name)
        {
            quality.LateUpdate(); cam.Render(); cam.Render();
            RenderTexture.active = rt;
            var t = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            t.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); t.Apply();
            File.WriteAllBytes($"{dir}/{name}.png", t.EncodeToPNG());
        }
        int only = Array.IndexOf(args, "-only"), tone = Array.IndexOf(args, "-tonemap");      // optional: one quality level, another tonemapper
        foreach (string level in only < 0 ? QualitySettings.names : new[] { args[only + 1] })
        {
        Quality.Set(level); quality.Awake();
        if (tone > 0 && quality.GetComponent<UnityEngine.Rendering.Volume>().sharedProfile.TryGet(out Tonemapping map)) map.mode.value = Enum.Parse<TonemappingMode>(args[tone + 1]);
        Directory.CreateDirectory(dir = $"{root}/{level}");
        foreach (var (name, pos, yaw) in Ride)
        {
            rider.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
            cam.transform.SetPositionAndRotation(pos + Vector3.up * .9f + Quaternion.Euler(18, yaw, 0) * Vector3.back * 5.2f, Quaternion.Euler(16, yaw, 0));
            Snap(name);
        }
        rider.transform.SetPositionAndRotation(Ride[0].rider, Quaternion.identity);
        foreach (var (name, eye, look) in Close) { cam.transform.position = eye; cam.transform.LookAt(look); Snap(name); }
        float fov = cam.fieldOfView; cam.fieldOfView = 36;
        foreach (var (name, eye, look) in Portrait) { cam.transform.position = eye; cam.transform.LookAt(look); Snap(name); }
        cam.fieldOfView = fov;
        }
        Debug.Log("SHOTS done");
    }
}
