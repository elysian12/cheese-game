using System;
using System.Globalization;
using System.Linq;
using UnityEngine;

/// Keeps what hangs under it clear of cameras, round corners and gesture bars. "-safe left,right,top,bottom" (pixels) plays a phone with a cutout on a computer.
public class SafeArea : MonoBehaviour
{
    static Vector4 inset; Rect was; Vector2 size;
    public static Rect Now { get { var s = Screen.safeArea; return new Rect(s.x + inset.x, s.y + inset.w, s.width - inset.x - inset.y, s.height - inset.z - inset.w); } }
    public static void Pretend(float left, float right, float top, float bottom) => inset = new Vector4(left, right, top, bottom);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Boot()
    {
        inset = default; string[] a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, "-safe"); if (i < 0 || i + 1 >= a.Length) return;
        var n = a[i + 1].Split(',').Select(x => float.Parse(x, CultureInfo.InvariantCulture)).ToArray(); Pretend(n[0], n[1], n[2], n[3]);
    }

    void OnEnable() => Fit();
    void Update() { if (was != Now || size.x != Screen.width || size.y != Screen.height) Fit(); }
    void Fit()
    {
        was = Now; size = new Vector2(Screen.width, Screen.height); if (size.x < 1 || size.y < 1) return;
        var t = (RectTransform)transform; t.anchorMin = was.min / size; t.anchorMax = was.max / size; t.offsetMin = t.offsetMax = Vector2.zero;
    }
}
