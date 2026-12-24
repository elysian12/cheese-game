#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
using System;
using System.Runtime.InteropServices;
using UnityEngine;

/// QA_HIDE=1: the window of a test copy is fully see-through, lets every click pass and never takes the keyboard, so that whoever sits at the computer is not disturbed. It still draws, so pictures can be taken.
public static class QaHide
{
    [DllImport("/usr/lib/libobjc.dylib")] static extern IntPtr objc_getClass(string n); [DllImport("/usr/lib/libobjc.dylib")] static extern IntPtr sel_registerName(string n);
    [DllImport("/usr/lib/libobjc.dylib", EntryPoint = "objc_msgSend")] static extern IntPtr Get(IntPtr o, IntPtr s); [DllImport("/usr/lib/libobjc.dylib", EntryPoint = "objc_msgSend")] static extern IntPtr At(IntPtr o, IntPtr s, ulong i); [DllImport("/usr/lib/libobjc.dylib", EntryPoint = "objc_msgSend")] static extern void Num(IntPtr o, IntPtr s, double v); [DllImport("/usr/lib/libobjc.dylib", EntryPoint = "objc_msgSend")] static extern void Flag(IntPtr o, IntPtr s, bool v);
    static IntPtr S(string n) => sel_registerName(n);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void A() => Now(); [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSplashScreen)] static void B() => Now(); [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void C() => Now();
    static void Now()
    {
        if (Environment.GetEnvironmentVariable("QA_HIDE") != "1" || Application.isBatchMode) return; var app = Get(objc_getClass("NSApplication"), S("sharedApplication")); var all = Get(app, S("windows")); ulong n = (ulong)Get(all, S("count"));
        for (ulong i = 0; i < n; i++) { var w = At(all, S("objectAtIndex:"), i); Num(w, S("setAlphaValue:"), 0); Flag(w, S("setIgnoresMouseEvents:"), true); Flag(w, S("setHasShadow:"), false); } Debug.Log($"QA hidden, {n} windows");
    }
}
#endif
