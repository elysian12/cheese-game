using UnityEngine;

/// The pause screen on a phone: controls, sound, levels. Working buttons, not the game's final look.
public class PhonePanel
{
    static readonly string[] pages = { "Controls", "Sound", "Levels" };
    int page; GUIStyle button, chosen, label, bar, thumb; Vector2 scroll; int size;

    void Styles(float s)
    {
        if (size == (int)(24 * s)) return; size = (int)(24 * s); int h = (int)(60 * s);
        button = new GUIStyle(GUI.skin.button) { fontSize = size, fixedHeight = h, wordWrap = false }; chosen = new GUIStyle(button) { fontStyle = FontStyle.Bold, normal = { textColor = new Color(1, .8f, .25f), background = GUI.skin.button.active.background } };
        label = new GUIStyle(GUI.skin.label) { fontSize = size, fixedHeight = h, alignment = TextAnchor.MiddleLeft, normal = { textColor = Color.white } };
        bar = new GUIStyle(GUI.skin.horizontalSlider) { fixedHeight = 22 * s, margin = new RectOffset(8, 8, (int)(20 * s), 8) }; thumb = new GUIStyle(GUI.skin.horizontalSliderThumb) { fixedWidth = 46 * s, fixedHeight = 46 * s, overflow = new RectOffset(0, 0, (int)(12 * s), (int)(-12 * s)) };
    }

    float Slide(string name, float v, float lo, float hi, string shown, float w)
    {
        GUILayout.BeginHorizontal(); GUILayout.Label(name, label, GUILayout.Width(w * .38f)); v = GUILayout.HorizontalSlider(v, lo, hi, bar, thumb, GUILayout.Width(w * .42f)); GUILayout.Space(w * .03f); GUILayout.Label(shown, label); GUILayout.EndHorizontal(); return v;
    }

    /// Returns false when the player wants to ride on.
    public bool Draw(LevelFlow flow)
    {
        Rect safe = Screen.safeArea; float s = safe.height / 720; Styles(s); bool stay = true;
        GUI.color = new Color(.08f, .1f, .16f, .82f); GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture); GUI.color = Color.white;
        float w = Mathf.Min(safe.width - 40 * s, 1080 * s), side = w * .24f, body = w - side - 24 * s; GUILayout.BeginArea(new Rect(safe.center.x - w / 2, Screen.height - safe.yMax + 24 * s, w, safe.height - 48 * s)); GUILayout.BeginHorizontal();
        GUILayout.BeginVertical(GUILayout.Width(side)); GUILayout.Label("Paused", label);
        if (GUILayout.Button("Ride on", chosen)) stay = false;
        if (GUILayout.Button("Restart", button)) { stay = false; LevelFlow.Restart(); }
        GUILayout.Space(24 * s); for (int i = 0; i < pages.Length; i++) if (GUILayout.Button(pages[i], page == i ? chosen : button)) { page = i; Sound.Play(Cue.Click); }
        GUILayout.EndVertical(); GUILayout.Space(24 * s);
        GUILayout.BeginVertical(GUILayout.Width(body)); scroll = GUILayout.BeginScrollView(scroll, GUIStyle.none, GUI.skin.verticalScrollbar);
        if (page == 0) ControlsPage(body - 30 * s);
        if (page == 1) { foreach (var g in Sound.Groups) { float v = Sound.Volume(g), to = Slide(g, v, 0, 1, $"{v * 100:0} %", body - 30 * s); if (to != v) Sound.SetVolume(g, to); } if (GUILayout.Button(Sound.Muted ? "Sound is off" : "Sound is on", button)) Sound.Muted = !Sound.Muted; }
        if (page == 2) LevelsPage(flow, body - 30 * s);
        GUILayout.EndScrollView(); GUILayout.EndVertical(); GUILayout.EndHorizontal(); GUILayout.EndArea();
        return stay;
    }

    void ControlsPage(float w)
    {
        GUILayout.BeginHorizontal(); for (int i = 0; i < 3; i++) if (GUILayout.Button(Controls.Names[i], (int)Controls.scheme == i ? chosen : button, GUILayout.Width(w / 3 - 4))) { Controls.scheme = (Scheme)i; if (i == 2) Controls.calibrated = false; Changed(); } GUILayout.EndHorizontal();
        int k = (int)Controls.scheme; var touch = TouchInput.It;
        if (touch.noTilt && k == 2) GUILayout.Label("No motion sensor here: using touch buttons.", label);
        float was = Controls.sense[k] + Controls.dead + Controls.opacity;
        Controls.sense[k] = Slide("Sensitivity", Controls.sense[k], .5f, k == 0 ? 1 : 1.5f, $"{Controls.sense[k] * 100:0} %", w);
        if (k > 0) Controls.dead = Slide("Dead zone", Controls.dead, 0, .3f, $"{Controls.dead * 100:0} %", w);
        Controls.opacity = Slide("Button strength", Controls.opacity, .2f, 1, $"{Controls.opacity * 100:0} %", w);
        if (was != Controls.sense[k] + Controls.dead + Controls.opacity) Controls.Save();
        if (k == 2 && !touch.noTilt && GUILayout.Button("Hold the phone comfortably, then tap here to set the middle", button)) { touch.Calibrate(); Sound.Play(Cue.Click); }
        GUILayout.BeginHorizontal();
        if (GUILayout.Button(Controls.left ? "Left-handed" : "Right-handed", button, GUILayout.Width(w / 3 - 4))) { Controls.left = !Controls.left; Changed(); }
        if (GUILayout.Button(Controls.haptics ? "Vibration on" : "Vibration off", button, GUILayout.Width(w / 3 - 4))) { Controls.haptics = !Controls.haptics; Changed(); }
        if (GUILayout.Button(Controls.fps == 30 ? "30 fps, saves battery" : "60 fps", button, GUILayout.Width(w / 3 - 4))) { Controls.fps = Controls.fps == 30 ? 60 : 30; Application.targetFrameRate = Controls.fps; Changed(); }
        GUILayout.EndHorizontal();
        GUILayout.BeginHorizontal();
        if (GUILayout.Button(Controls.calm ? "Reduced motion" : "Full motion", button, GUILayout.Width(w / 2 - 4))) { Controls.calm = !Controls.calm; Changed(); }
        if (GUILayout.Button(Controls.plain ? "Reduced effects" : "Full effects", button, GUILayout.Width(w / 2 - 4))) { Controls.plain = !Controls.plain; Changed(); }
        GUILayout.EndHorizontal();
        if (GUILayout.Button("Back to the standard settings", button)) { Controls.Reset(); Application.targetFrameRate = Controls.fps; Changed(); }
    }
    static void Changed() { Controls.Save(); Sound.Play(Cue.Click); }

    void LevelsPage(LevelFlow flow, float w)
    {
        var c = flow.catalog; for (int i = 0; i < c.levels.Length; i += 2)
        {
            GUILayout.BeginHorizontal(); for (int k = i; k < Mathf.Min(i + 2, c.levels.Length); k++)
            {
                var l = c.levels[k]; float best = Progress.Best(l); bool open = Progress.Open(c, k); GUI.color = open ? Color.white : new Color(1, 1, 1, .45f);
                if (GUILayout.Button($"{l.number}. {l.title}   {(best > 0 ? $"{best:0.0} s" : open ? "" : "locked")}", l == flow.level ? chosen : button, GUILayout.Width(w / 2 - 4))) flow.Pick(k);
            }
            GUI.color = Color.white; GUILayout.EndHorizontal();
        }
        if (GUILayout.Button(Progress.AllOpen ? "For testing: lock levels again" : "For testing: open all levels", button)) { Progress.AllOpen = !Progress.AllOpen; Sound.Play(Cue.Click); }
        if (GUILayout.Button("For testing: forget progress and tips", button)) { Progress.Reset(c); foreach (var k in Coach.Keys) PlayerPrefs.DeleteKey(k); PlayerPrefs.Save(); Sound.Play(Cue.Click); }
    }
}
