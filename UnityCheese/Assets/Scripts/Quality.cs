using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// Applies what a Unity quality level cannot hold by itself: post-processing strength, edge smoothing and the light sky shaders.
/// "-quality Low|Medium|High|Desktop" on the command line overrides the platform's default level.
[RequireComponent(typeof(Volume)), DefaultExecutionOrder(-100)]
public class Quality : MonoBehaviour
{
    public Transform wheel;                                // the cheese, for its contact shade on the wood
    public VolumeProfile[] looks;                          // one per quality level, same order

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Boot()
    {
        string[] args = Environment.GetCommandLineArgs();
        int at = Array.IndexOf(args, "-quality");
        usual = QualitySettings.names[QualitySettings.GetQualityLevel()];
        if (at >= 0 && at + 1 < args.Length) Set(args[at + 1]); else if (Controls.quality != "") Set(Controls.quality);
        if (Application.isMobilePlatform) Application.targetFrameRate = Controls.fps;
    }

    static string usual;
    /// The player's choice, at once. Empty: back to what suits the device.
    public static void Use(string name) { Set(name == "" ? usual : name); var q = FindAnyObjectByType<Quality>(); if (q) q.Awake(); }

    public static void Set(string name)
    {
        int level = Array.IndexOf(QualitySettings.names, name);
        if (level >= 0) QualitySettings.SetQualityLevel(level, true);
        else Debug.LogError($"no quality level called {name}");
    }

    public void LateUpdate() { Vector3 p = wheel.position; Shader.SetGlobalVector("_CheeseBall", new Vector4(p.x, p.y - .24f, p.z, .16f)); }

    public void Awake()
    {
        int level = QualitySettings.GetQualityLevel();
        bool desktop = QualitySettings.names[level] == "Desktop";
        GetComponent<Volume>().sharedProfile = looks[level];
        if (desktop) Shader.DisableKeyword("CHEESE_LITE"); else Shader.EnableKeyword("CHEESE_LITE");
        Camera.main.GetUniversalAdditionalCameraData().antialiasing = desktop ? AntialiasingMode.SubpixelMorphologicalAntiAliasing : AntialiasingMode.None;  // phones use MSAA, which their GPUs do cheaply
    }
}
