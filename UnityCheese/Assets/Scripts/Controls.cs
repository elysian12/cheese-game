using System;
using UnityEngine;

public enum Scheme { Buttons, Stick, Tilt }

/// The player's choices about controls and comfort, kept on the device.
public static class Controls
{
    public static Scheme scheme;
    public static readonly float[] sense = { 1, 1, 1 };     // one per scheme, .5 to 1.5
    public static float dead, opacity, neutral;             // share of the way ignored around the middle; 0 to 1; degrees the phone is held at when going straight
    public static bool left, haptics, calibrated;           // left: everything mirrored
    public static bool calm, plain;                         // less motion: hardly any bounce, no camera nudges; fewer effects
    public static int fps;
    public static string quality = "";                      // a graphics level the player picked; empty: the one for this kind of device
    public static readonly string[] Names = { "Touch buttons", "Joystick", "Tilt" };
    public static readonly string[] Keys = { "control.scheme", "control.sense0", "control.sense1", "control.sense2", "control.dead", "control.opacity", "control.neutral", "control.left", "control.haptics", "control.calibrated", "control.fps", "control.calm", "control.plain", "control.quality" };

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void Load()
    {
        scheme = (Scheme)Mathf.Clamp(PlayerPrefs.GetInt(Keys[0], 0), 0, 2);
        for (int i = 0; i < 3; i++) sense[i] = PlayerPrefs.GetFloat(Keys[1 + i], 1);
        dead = PlayerPrefs.GetFloat(Keys[4], .12f); opacity = PlayerPrefs.GetFloat(Keys[5], .6f); neutral = PlayerPrefs.GetFloat(Keys[6], 0);
        left = PlayerPrefs.GetInt(Keys[7], 0) == 1; haptics = PlayerPrefs.GetInt(Keys[8], 1) == 1; calibrated = PlayerPrefs.GetInt(Keys[9], 0) == 1; fps = PlayerPrefs.GetInt(Keys[10], 60) == 30 ? 30 : 60;
        calm = PlayerPrefs.GetInt(Keys[11], 0) == 1; plain = PlayerPrefs.GetInt(Keys[12], 0) == 1; quality = PlayerPrefs.GetString(Keys[13], "");
    }

    public static void Save()
    {
        PlayerPrefs.SetInt(Keys[0], (int)scheme); for (int i = 0; i < 3; i++) PlayerPrefs.SetFloat(Keys[1 + i], sense[i]);
        PlayerPrefs.SetFloat(Keys[4], dead); PlayerPrefs.SetFloat(Keys[5], opacity); PlayerPrefs.SetFloat(Keys[6], neutral);
        PlayerPrefs.SetInt(Keys[7], left ? 1 : 0); PlayerPrefs.SetInt(Keys[8], haptics ? 1 : 0); PlayerPrefs.SetInt(Keys[9], calibrated ? 1 : 0); PlayerPrefs.SetInt(Keys[10], fps);
        PlayerPrefs.SetInt(Keys[11], calm ? 1 : 0); PlayerPrefs.SetInt(Keys[12], plain ? 1 : 0); PlayerPrefs.SetString(Keys[13], quality); PlayerPrefs.Save();
    }

    public static void Reset() { foreach (var k in Keys) PlayerPrefs.DeleteKey(k); PlayerPrefs.Save(); Load(); }

    /// Raw -1 to 1 into steering: nothing inside the dead zone, then evenly up to full.
    public static float Shape(float raw, float gain) => Mathf.Clamp(Mathf.Sign(raw) * Mathf.Max(0, Mathf.Abs(raw) - dead) / (1 - dead) * gain, -1, 1);
}
