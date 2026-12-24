using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

/// Settings, the same page from the menu and from a paused ride. Every change counts and is kept at once.
public class SettingsScreen : MonoBehaviour
{
    public UiButton[] tabs; public UiButton about; public Sprite tabOn, tabOff; public RectTransform list; public ScrollRect scroll; public UiRow slide, flip, choose, press;
    public Sprite iSteer, iSense, iDead, iSee, iHand, iBuzz, iTarget, iReset, iSound, iMusic, iEffects, iNature, iQuality, iFps, iCalm, iPlain, iKeys, iStats, iPrivacy;
    int page;

    void Start()
    {
        for (int i = 0; i < tabs.Length; i++) { int k = i; tabs[i].onClick.AddListener(() => { page = k; Fill(); }); }
        about.onClick.AddListener(() => Ui.Show(Ui.It.credits)); var me = GetComponent<UiScreen>(); me.Opening += Fill; if (me.Shown) Fill();
    }

    UiRow Row(UiRow kind, Sprite sign, string name) => Instantiate(kind, list).Name(sign, name);

    void Fill()
    {
        for (int i = list.childCount - 1; i >= 0; i--) { var c = list.GetChild(i); c.SetParent(null); Destroy(c.gameObject); }
        for (int i = 0; i < tabs.Length; i++) tabs[i].image.sprite = i == page ? tabOn : tabOff;
        if (page == 0) ControlsPage(); if (page == 1) SoundPage(); if (page == 2) DisplayPage(); if (page == 3) PrivacyPage(); scroll.verticalNormalizedPosition = 1;
    }

    void ControlsPage()
    {
        if (!TouchInput.Shown) { foreach (var (k, what) in new[] { ("A  D", "Lean and turn"), ("W  S", "Faster, slower"), ("Space", "Jump"), ("R", "Start again"), ("Esc", "Pause"), ("E", "Use a power") }) if (k != "E" || Net.ChaosOffered) Row(slide, iKeys, what).Fixed(k); }          // the braces matter: "else" belongs to the first "if"
        else
        {
            int s = (int)Controls.scheme; Row(choose, iSteer, "Steering").Choose(new[] { "Buttons", "Joystick", "Tilt" }, s, i => { Controls.scheme = (Scheme)i; if (i == 2) Controls.calibrated = false; Controls.Save(); Fill(); });
            Row(slide, iSense, "Sensitivity").Slide(Controls.sense[s], .5f, s == 0 ? 1 : 1.5f, v => { Controls.sense[s] = v; Controls.Save(); });
            if (s > 0) Row(slide, iDead, "Dead zone").Slide(Controls.dead, 0, .3f, v => { Controls.dead = v; Controls.Save(); });
            if (s == 2) Row(press, iTarget, "Hold the phone comfortably, then set the middle").Choose(new[] { "Set middle" }, -1, _ => { if (TouchInput.It) TouchInput.It.Calibrate(); else Controls.calibrated = false; });
            Row(slide, iSee, "Button visibility").Slide(Controls.opacity, .2f, 1, v => { Controls.opacity = v; Controls.Save(); });
            Row(flip, iHand, "Left-handed").Switch(Controls.left, v => { Controls.left = v; Controls.Save(); });
            Row(flip, iBuzz, "Vibration").Switch(Controls.haptics, v => { Controls.haptics = v; Controls.Save(); Haptics.Tap(); });
        }
        Row(press, iReset, "Back to the standard settings").Choose(new[] { "Reset" }, -1, _ => { Controls.Reset(); Pace.Reset(); Quality.Use(Pace.Look); Application.targetFrameRate = Application.isMobilePlatform ? Pace.Fps : -1; Fill(); });
    }

    void SoundPage()
    {
        Row(flip, iSound, "Sound").Switch(!Sound.Muted, v => Sound.Muted = !v);
        void Level(Sprite sign, string name, params string[] groups) => Row(slide, sign, name).Slide(Sound.Volume(groups[0]), 0, 1, v => { foreach (var g in groups) Sound.SetVolume(g, v); });
        Level(iSound, "Overall volume", "Master"); Level(iMusic, "Music", "Music"); Level(iEffects, "Effects", "SFX", "UI"); Level(iNature, "Wind and birds", "Ambience");
    }

    public const string Policy = "https://cheeserider.online/privacy";
    void PrivacyPage()
    {
        Row(flip, iStats, "Share play statistics").Switch(AnalyticsService.Share, v => AnalyticsService.Share = v);
        Row(flip, iReset, "Send crash reports").Switch(CrashReports.Share, v => CrashReports.Share = v);
        Row(press, iPrivacy, "Privacy policy").Choose(new[] { "Read" }, -1, _ => Application.OpenURL(Policy));
        if (ConsentService.Options) Row(press, iPrivacy, "Your choices about ads and data").Choose(new[] { "Open" }, -1, _ => ConsentService.Open(_ => Fill()));
        Note("Statistics tell us which levels are too hard, crash reports what went wrong. Never who you are. Your progress stays on this phone.");
    }
    void Note(string s) { var t = Instantiate(slide.label, list); t.text = s; t.enableAutoSizing = false; t.fontSize = 23; t.color = new Color32(0x7A, 0x4E, 0x2B, 255); t.lineSpacing = -30; t.textWrappingMode = TMPro.TextWrappingModes.Normal; t.margin = new Vector4(16, 10, 16, 0); }

    void DisplayPage()
    {
        string[] names = QualitySettings.names.Where(n => n != "Desktop" || !Application.isMobilePlatform).ToArray();
        Row(choose, iQuality, "Graphics").Choose(names.Select(n => n == "Desktop" ? "Best" : n).ToArray(), Array.IndexOf(names, QualitySettings.names[QualitySettings.GetQualityLevel()]), i => { Pace.Choose(); Controls.quality = names[i]; Controls.Save(); Quality.Use(names[i]); });
        if (Application.isMobilePlatform || TouchInput.Shown) Row(choose, iFps, "Frames per second").Choose(new[] { "30", "60" }, Pace.Fps == 30 ? 0 : 1, i => { Pace.Choose(); Controls.fps = i == 0 ? 30 : 60; Application.targetFrameRate = Controls.fps; Controls.Save(); });
        Row(flip, iCalm, "Reduced motion").Switch(Controls.calm, v => { Controls.calm = v; Controls.Save(); });
        Row(flip, iPlain, "Reduced effects").Switch(Controls.plain, v => { Controls.plain = v; Controls.Save(); });
    }
}
