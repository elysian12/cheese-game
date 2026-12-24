using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;

/// Import settings, mixer and sound bank for the files Tools/make_sounds.py writes to Assets/Audio.
/// Mixer and bank are made once, then yours to tune; delete an asset to get the original back.
public static class AudioBuilder
{
    const string Dir = "Assets/Audio/", MixerPath = Dir + "Cheese.mixer", BankPath = "Assets/Resources/SoundBank.asset";
    static readonly string[] loops = { "Wind", "Birds", "Waterfall", "Roll_Wood", "Wobble" };

    [MenuItem("Cheese/Rebuild audio")]
    public static void Build()
    {
        AssetDatabase.Refresh();
        foreach (string path in Directory.GetFiles(Dir).Where(f => f.EndsWith(".wav") || f.EndsWith(".ogg"))) Import(path);
        var m = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/AudioManager.asset")[0]);
        m.FindProperty("m_RealVoiceCount").intValue = 24; m.FindProperty("m_VirtualVoiceCount").intValue = 64;
        m.FindProperty("m_DSPBufferSize").intValue = m.FindProperty("m_RequestedDSPBufferSize").intValue = 512;      // half the default wait between a jump and its sound
        m.ApplyModifiedPropertiesWithoutUndo();
        var mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath); if (!mixer) mixer = Mixer();
        foreach (string g in Sound.Groups) if (!mixer.GetFloat(g, out _)) throw new Exception($"the mixer does not expose {g}");
        if (!AssetDatabase.LoadAssetAtPath<SoundBank>(BankPath)) Bank(mixer);
        var bank = AssetDatabase.LoadAssetAtPath<SoundBank>(BankPath);                      // sounds that came later join a bank somebody may have tuned
        foreach (var (cue, volume, rest) in new[] { (Cue.Open, .4f, .08f), (Cue.Close, .4f, .08f), (Cue.Toggle, .45f, .07f), (Cue.Star, .6f, .1f) }) if (!bank.cues.Any(c => c.cue == cue))
        { bank.cues = bank.cues.Append(new SoundBank.Entry { cue = cue, volume = volume, priority = 20, clips = new[] { Clip(cue.ToString()) }, group = bank.ui, pitchSpread = 0, volumeSpread = .03f, rest = rest, most = 3 }).ToArray(); EditorUtility.SetDirty(bank); }
        foreach (var (cue, volume, rest, priority, ui) in new[] { (Cue.RaceCount, .5f, .08f, 20, true), (Cue.RaceGo, .65f, .08f, 20, true), (Cue.Found, .45f, .3f, 20, true), (Cue.PlaceUp, .45f, .5f, 40, false), (Cue.PlaceDown, .42f, .5f, 40, false), (Cue.RivalHome, .45f, .5f, 35, false), (Cue.LastSeconds, .6f, .3f, 30, false), (Cue.Victory, .6f, 1f, 10, false), (Cue.Defeat, .6f, 1f, 10, false) }) if (!bank.cues.Any(c => c.cue == cue))
        { bank.cues = bank.cues.Append(new SoundBank.Entry { cue = cue, volume = volume, priority = priority, clips = new[] { Clip(cue.ToString()) }, group = ui ? bank.ui : bank.sfx, pitchSpread = 0, volumeSpread = 0, rest = rest, most = 1 }).ToArray(); EditorUtility.SetDirty(bank); }
        foreach (var (cue, volume, priority) in new[] { (Cue.PowerReady, .5f, 35), (Cue.PowerUse, .4f, 60), (Cue.TrapDrop, .5f, 50), (Cue.TrapHit, .5f, 35), (Cue.WindBlast, .6f, 35), (Cue.WindWarn, .55f, 25), (Cue.ShieldUp, .5f, 40), (Cue.ShieldBlock, .55f, 35), (Cue.Turbo, .55f, 40), (Cue.PowerEnd, .45f, 60), (Cue.PowerNo, .5f, 40) }) if (!bank.cues.Any(c => c.cue == cue))
        { bank.cues = bank.cues.Append(new SoundBank.Entry { cue = cue, volume = volume, priority = priority, clips = new[] { Clip(cue.ToString()) }, group = bank.sfx, pitchSpread = .01f, volumeSpread = .03f, rest = .06f, most = 2 }).ToArray(); EditorUtility.SetDirty(bank); }      // two of a kind: the own one and somebody else's
        foreach (var (cue, volume, rest, most, priority) in new[] { (Cue.Coin, .32f, .035f, 4, 60), (Cue.CoinsIn, .5f, .3f, 1, 40), (Cue.Buy, .6f, .2f, 1, 20), (Cue.NoCoins, .5f, .2f, 1, 30), (Cue.Badge, .6f, .5f, 1, 10), (Cue.TaskDone, .55f, .2f, 2, 20), (Cue.Reveal, .55f, .3f, 1, 20) }) if (!bank.cues.Any(c => c.cue == cue))
        { bank.cues = bank.cues.Append(new SoundBank.Entry { cue = cue, volume = volume, priority = priority, clips = new[] { Clip(cue.ToString()) }, group = bank.ui, pitchSpread = 0, volumeSpread = cue == Cue.Coin ? .08f : 0, rest = rest, most = most }).ToArray(); EditorUtility.SetDirty(bank); }      // no pitch of their own: a row of coins climbs because the page asks for it
        AssetDatabase.SaveAssets();
        Debug.Log("CHEESE audio built");
    }

    static void Import(string path)
    {
        var a = (AudioImporter)AssetImporter.GetAtPath(path); string name = Path.GetFileNameWithoutExtension(path);
        bool music = name.StartsWith("Music_"), loop = loops.Contains(name);
        AudioImporterSampleSettings S(float quality) => new()
        {
            loadType = music ? AudioClipLoadType.Streaming : loop ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad,
            compressionFormat = music || loop ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.ADPCM,
            quality = quality, sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate, preloadAudioData = !music
        };
        a.forceToMono = !music && name != "Wind"; a.loadInBackground = music;
        var so = new SerializedObject(a); so.FindProperty("m_Normalize").boolValue = false; so.ApplyModifiedPropertiesWithoutUndo();   // levels are set in make_sounds.py
        a.defaultSampleSettings = S(.6f); a.SetOverrideSampleSettings("Android", S(music ? .4f : .35f));
        if (EditorUtility.IsDirty(a)) a.SaveAndReimport();
    }

    /// Unity has no public way to create a mixer, so this goes through the editor's own class.
    static AudioMixer Mixer()
    {
        const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        var ed = typeof(Editor).Assembly; Type T(string n) => ed.GetType("UnityEditor.Audio." + n, true);
        Type control = T("AudioMixerController"), group = T("AudioMixerGroupController"), path = T("AudioGroupParameterPath");
        object Call(Type t, object on, string f, params object[] args) => (t.GetMethods(Any).FirstOrDefault(x => x.Name == f && x.GetParameters().Length == args.Length) ?? throw new Exception($"{t.Name}.{f} is gone in this Unity version")).Invoke(on, args);
        object mixer = Call(control, null, "CreateMixerControllerAtPath", MixerPath), master = control.GetProperty("masterGroup", Any).GetValue(mixer);
        foreach (string name in Sound.Groups)
        {
            object g = master;
            if (name != "Master") { g = Call(control, mixer, "CreateNewGroup", name, false); Call(control, mixer, "AddChildToParent", g, master); }
            Call(control, mixer, "AddExposedParameter", Activator.CreateInstance(path, g, Call(group, g, "GetGUIDForVolume")));
        }
        var list = control.GetProperty("exposedParameters", Any); var all = (Array)list.GetValue(mixer);
        for (int i = 0; i < all.Length; i++)
        {
            object p = all.GetValue(i); var guid = p.GetType().GetField("guid").GetValue(p);
            string name = Sound.Groups.First(n => Equals(Call(group, Group((AudioMixer)mixer, n), "GetGUIDForVolume"), guid)); p.GetType().GetField("name").SetValue(p, name); all.SetValue(p, i);
        }
        list.SetValue(mixer, all); EditorUtility.SetDirty((AudioMixer)mixer); AssetDatabase.SaveAssets(); AssetDatabase.ImportAsset(MixerPath, ImportAssetOptions.ForceUpdate);
        return AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath);
    }

    static AudioMixerGroup Group(AudioMixer m, string name) => m.FindMatchingGroups("").First(g => g.name == name);
    static AudioClip Clip(string name) => new[] { ".ogg", ".wav" }.Select(x => AssetDatabase.LoadAssetAtPath<AudioClip>(Dir + name + x)).FirstOrDefault(c => c) ?? throw new Exception("missing sound " + name);

    static void Bank(AudioMixer mixer)
    {
        var b = ScriptableObject.CreateInstance<SoundBank>();
        b.mixer = mixer; b.music = Group(mixer, "Music"); b.sfx = Group(mixer, "SFX"); b.ambience = Group(mixer, "Ambience"); b.ui = Group(mixer, "UI");
        b.tracks = new[] { "Music_CarpeDiem", "Music_GlitterBlast", "Music_UmbrellaPants" }.Select(Clip).ToArray();
        b.roll = Clip("Roll_Wood"); b.wobble = Clip("Wobble"); b.air = Clip("Wind"); b.birds = Clip("Birds");
        b.musicVolume = .5f; b.rollVolume = .32f; b.wobbleVolume = .35f; b.airVolume = .4f; b.birdVolume = .5f;
        SoundBank.Entry E(Cue cue, float volume, int priority, string clips, bool ui = false, float spread = .06f, float rest = .08f, int most = 2, string layer = null) => new()
        { cue = cue, volume = volume, priority = priority, clips = clips.Split(' ').Select(Clip).ToArray(), group = ui ? b.ui : b.sfx, pitchSpread = spread, volumeSpread = spread * 1.6f, rest = rest, most = most, layer = layer == null ? null : Clip(layer) };
        b.cues = new[]                                                            // tuned notes (0 to .02 spread) stay in tune with each other
        {
            E(Cue.Jump, .42f, 90, "Jump_1 Jump_2 Jump_3"), E(Cue.Land, .6f, 100, "Land_1 Land_2 Land_3 Land_4"), E(Cue.HardLand, .8f, 60, "HardLand_1 HardLand_2", layer: "Clatter"),
            E(Cue.Critical, .42f, 80, "Critical", spread: .02f, rest: 1.2f, most: 1), E(Cue.Recover, .42f, 80, "Recover", spread: .02f, rest: 1, most: 1),
            E(Cue.Topple, .7f, 50, "Topple", most: 1), E(Cue.Fall, .36f, 50, "Fall", spread: .04f, most: 1), E(Cue.Bump, .75f, 50, "Bump", rest: .3f, most: 1),
            E(Cue.Respawn, .5f, 60, "Respawn", spread: .02f, most: 1), E(Cue.Checkpoint, .55f, 30, "Checkpoint", spread: 0, most: 1), E(Cue.Complete, .6f, 10, "Complete", spread: 0, most: 1), E(Cue.Unlock, .6f, 20, "Unlock", spread: 0, most: 1),
            E(Cue.Click, .5f, 20, "Click", true, .03f, .04f), E(Cue.Locked, .6f, 20, "Locked", true, .03f), E(Cue.Count, .5f, 20, "Count", true, 0), E(Cue.Go, .6f, 20, "Go", true, 0)
        };
        Directory.CreateDirectory("Assets/Resources"); AssetDatabase.CreateAsset(b, BankPath);
    }

    /// Call after the island's water is in place: the sound sits at the water, near enough to hear only when riding past.
    public static void Waterfall(Transform island)
    {
        var water = island.GetComponentsInChildren<Renderer>().FirstOrDefault(r => r.sharedMaterial && r.sharedMaterial.name == "Water");
        var t = new GameObject("WaterfallSound").transform; t.SetParent(island, false); if (water) t.position = water.bounds.center;
        var s = t.gameObject.AddComponent<AudioSource>(); s.clip = Clip("Waterfall"); s.outputAudioMixerGroup = Group(AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath), "Ambience");
        s.loop = s.playOnAwake = true; s.spatialBlend = 1; s.dopplerLevel = 0; s.spread = 60; s.priority = 200; s.volume = .55f; s.maxDistance = 60;
        s.rolloffMode = AudioRolloffMode.Custom; s.SetCustomCurve(AudioSourceCurveType.CustomRolloff, new AnimationCurve(new Keyframe(0, 1), new Keyframe(.12f, 1), new Keyframe(.45f, .3f), new Keyframe(1, 0)));
        s.pitch = .92f + .16f * Mathf.Repeat(t.position.x * .37f + t.position.z * .61f, 1);                          // two falls in earshot never run in step
    }
}
