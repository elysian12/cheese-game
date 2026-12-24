using System;
using UnityEngine;
using UnityEngine.SceneManagement;

/// The one place that plays sound. It listens to the ride's events and to the level's scene; nothing in the ride calls it.
/// Volumes 0 to 1 and mute are kept on the device. "-mute" on the command line silences everything.
public class Sound : MonoBehaviour
{
    public static readonly string[] Groups = { "Master", "Music", "SFX", "Ambience", "UI" };
    static Sound it;

    SoundBank bank;
    AudioSource[] pool; Cue[] playing; float[] nextAt; int[] lastPick;
    AudioSource[] deck = new AudioSource[2]; int on; float duck = 1, cheer = 1, voice = 1;     // two music players that take turns; cheer: lower while a finish is celebrated, voice: lower under another app's voice
    AudioSource roll, wobble, air, birds;
    CheeseRider rider;
    float rollLevel, wobbleLevel, airLevel;
    readonly System.Random dice = new();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Boot()
    {
        var bank = Resources.Load<SoundBank>("SoundBank"); if (!bank) return;
        it = new GameObject("Sound").AddComponent<Sound>(); DontDestroyOnLoad(it.gameObject); it.Setup(bank);
        SceneManager.sceneLoaded += it.OnScene;
        if (Array.IndexOf(Environment.GetCommandLineArgs(), "-mute") >= 0) AudioListener.volume = 0;
    }

    void OnDestroy() { SceneManager.sceneLoaded -= OnScene; if (it == this) it = null; }

    void Setup(SoundBank b)
    {
        bank = b; int kinds = Enum.GetValues(typeof(Cue)).Length;
        pool = new AudioSource[b.voices]; playing = new Cue[b.voices]; nextAt = new float[kinds]; lastPick = new int[kinds];
        for (int i = 0; i < pool.Length; i++) pool[i] = Source(null, null, false, 128);
        for (int i = 0; i < 2; i++) { deck[i] = Source(null, b.music, true, 0); deck[i].volume = 0; }
        roll = Source(b.roll, b.sfx, true, 10); wobble = Source(b.wobble, b.sfx, true, 20); air = Source(b.air, b.ambience, true, 30); birds = Source(b.birds, b.ambience, true, 40);
        roll.volume = wobble.volume = air.volume = 0; birds.volume = b.birdVolume;
        roll.Play(); wobble.Play(); air.Play(); birds.Play();
        if (birds.clip) birds.time = (float)dice.NextDouble() * birds.clip.length;
#if UNITY_ANDROID && !UNITY_EDITOR
        gameObject.AddComponent<AudioFocus>();
#endif
    }

    AudioSource Source(AudioClip clip, UnityEngine.Audio.AudioMixerGroup group, bool loop, int priority)
    {
        var s = gameObject.AddComponent<AudioSource>(); s.clip = clip; s.outputAudioMixerGroup = group; s.loop = loop; s.priority = priority; s.playOnAwake = false; s.spatialBlend = 0; s.dopplerLevel = 0; return s;
    }

    void Start() { foreach (var g in Groups) Apply(g); }      // a mixer ignores values set before the first frame

    // ---------- volumes ----------
    public static float Volume(string group) => PlayerPrefs.GetFloat("volume." + group, 1);
    public static bool Muted { get => PlayerPrefs.GetInt("mute", 0) == 1; set { PlayerPrefs.SetInt("mute", value ? 1 : 0); PlayerPrefs.Save(); if (it) it.Apply("Master"); } }
    public static void SetVolume(string group, float v) { PlayerPrefs.SetFloat("volume." + group, Mathf.Clamp01(v)); if (it) it.Apply(group); }
    void Apply(string g) { float v = g == "Master" && Muted ? 0 : Volume(g); bank.mixer.SetFloat(g, v < .001f ? -80 : 20 * Mathf.Log10(v)); }

    // ---------- short sounds ----------
    public static void Play(Cue cue, float volume = 1, float pitch = 1) { if (it) it.Shot(cue, volume, pitch); }

    void Shot(Cue cue, float volume, float pitch)
    {
        if (AudioListener.pause) return;                                                             // would all come out at once on return
        if (Race.On) cue = cue switch { Cue.Count => Cue.RaceCount, Cue.Go => Cue.RaceGo, _ => cue };          // a race starts with more of a bang
        SoundBank.Entry e = null; foreach (var x in bank.cues) if (x.cue == cue) { e = x; break; }
        if (e == null || e.clips.Length == 0 || Time.unscaledTime < nextAt[(int)cue]) return;
        if (Tune(cue)) for (int i = 0; i < pool.Length; i++) if (pool[i].isPlaying && playing[i] != cue && Tune(playing[i]))      // two little melodies at once are a muddle: the more important one is heard
        {
            if (pool[i].priority < e.priority) { if (pool[i].time < .6f) return; } else pool[i].volume *= .3f;
        }
        int same = 0, free = -1, weakest = -1;
        for (int i = 0; i < pool.Length; i++)
        {
            if (!pool[i].isPlaying) { if (free < 0) free = i; continue; }
            if (playing[i] == cue) same++;
            if (weakest < 0 || pool[i].priority > pool[weakest].priority) weakest = i;
        }
        if (same >= e.most) return;
        if (free < 0) { if (pool[weakest].priority <= e.priority) return; free = weakest; }          // full: only something more important gets in
        nextAt[(int)cue] = Time.unscaledTime + e.rest;
        int pick = dice.Next(e.clips.Length); if (e.clips.Length > 1 && pick == lastPick[(int)cue]) pick = (pick + 1) % e.clips.Length;
        lastPick[(int)cue] = pick;
        var s = pool[free]; s.Stop(); playing[free] = cue; s.outputAudioMixerGroup = e.group; s.priority = e.priority;
        s.pitch = pitch * (1 + e.pitchSpread * Spread()); s.volume = Mathf.Clamp01(e.volume * volume * (1 + e.volumeSpread * Spread()));
        s.clip = e.clips[pick]; s.Play();
        if (e.layer) s.PlayOneShot(e.layer, .8f);
        if (cue is Cue.Victory or Cue.Defeat) { cheer = .2f; CancelInvoke(); Invoke(nameof(Full), s.clip.length - .4f); }          // the level's music makes room and comes back
    }

    static bool Tune(Cue c) => c is Cue.Critical or Cue.Recover or Cue.Respawn or Cue.Checkpoint or Cue.Complete or Cue.Unlock or Cue.Victory or Cue.Defeat;
    float Spread() => (float)dice.NextDouble() * 2 - 1;

    // ---------- the ride ----------
    void OnScene(Scene scene, LoadSceneMode mode)
    {
        if (rider) rider.Happened -= OnRide;
        rider = FindAnyObjectByType<CheeseRider>(); CancelInvoke(); cheer = 1;
        if (rider) rider.Happened += OnRide;
        var flow = FindAnyObjectByType<LevelFlow>(); if (flow && flow.level) Music(flow.level.music); else if (FindAnyObjectByType<MenuStage>() is { } menu && menu) Music(menu.music);
    }

    void OnRide(RideEvent what, float amount)
    {
        float narrow = rider.floor && rider.floor.width < 3 ? 1.18f : 1;                             // thin bridges ring higher
        switch (what)
        {
            case RideEvent.Jump: Shot(Cue.Jump, 1, Mathf.Lerp(1, 1.12f, Mathf.InverseLerp(6, 10, amount))); break;
            case RideEvent.Land: if (amount > 9.8f) Shot(Cue.HardLand, 1, narrow); else if (amount > 1) Shot(Cue.Land, Mathf.Lerp(.3f, 1, amount / 9), narrow); break;
            case RideEvent.Critical: Shot(Cue.Critical, 1, 1); break;
            case RideEvent.Recover: Shot(Cue.Recover, 1, 1); break;
            case RideEvent.Topple: Shot(Cue.Topple, 1, 1); break;
            case RideEvent.Fall: Shot(Cue.Fall, 1, 1); break;
            case RideEvent.Respawn: Shot(Cue.Respawn, 1, 1); break;
            case RideEvent.Checkpoint: Shot(Cue.Checkpoint, 1, 1); break;
            case RideEvent.Bump: Shot(Cue.Bump, 1, 1); break;
            case RideEvent.Finish: Shot(Cue.Complete, 1, 1); cheer = .35f; Invoke(nameof(Unduck), 4); break;
        }
    }

    void Unduck() => cheer = .7f;
    void Full() => cheer = 1;

    void Music(int track)
    {
        var clip = bank.tracks.Length > 0 ? bank.tracks[Mathf.Clamp(track, 0, bank.tracks.Length - 1)] : null;
        if (!clip || deck[on].clip == clip && deck[on].isPlaying) return;                            // same track in the next level: it just plays on
        on = 1 - on; if (deck[on].clip == clip && deck[on].isPlaying) return;                        // it was only just fading out: bring it back
        deck[on].volume = 0; deck[on].clip = clip; deck[on].Play();
    }

    void Update()
    {
        if (AudioListener.pause) return;
        float dt = Mathf.Min(Time.unscaledDeltaTime, .1f);                                           // the first frame after a load or a pause is long
        duck = Mathf.MoveTowards(duck, cheer * voice, dt * .8f);
        for (int i = 0; i < 2; i++)
        {
            float to = i == on ? bank.musicVolume : 0; deck[i].volume = Mathf.MoveTowards(deck[i].volume, to * duck, dt * bank.musicVolume / (i == on && deck[1 - on].isPlaying ? 2f : 1.5f));   // about two seconds from one track to the other
            if (i != on && deck[i].isPlaying && deck[i].volume <= 0) deck[i].Stop();
        }
        if (!rider || !rider.isActiveAndEnabled) { rollLevel = wobbleLevel = airLevel = 0; }
        else
        {
            var s = rider.settings; float speed = rider.speed / s.cruiseSpeed, tilt = Mathf.Abs(rider.balance.Lean); bool live = !rider.Toppled && !rider.finished && !rider.hold;
            rollLevel = rider.grounded && !rider.Toppled && !rider.hold ? Mathf.Clamp01(speed * .75f) : 0;
            wobbleLevel = live && rider.grounded ? Mathf.InverseLerp(s.stableLean * 1.15f, s.toppleLean, tilt) : 0;
            airLevel = Mathf.Clamp01(.35f + .3f * Mathf.InverseLerp(1, 1.7f, speed) + (rider.grounded ? 0 : .35f));
            float beam = rider.floor && rider.floor.width < 3 ? 1.16f : 1;
            if (rider.grounded) roll.pitch = Mathf.MoveTowards(roll.pitch, Mathf.Lerp(.72f, 1.3f, Mathf.InverseLerp(.3f, 1.7f, speed)) * beam, dt * 2);
            wobble.pitch = .9f + .35f * wobbleLevel;
        }
        roll.volume = Mathf.MoveTowards(roll.volume, rollLevel * bank.rollVolume, dt * 5); wobble.volume = Mathf.MoveTowards(wobble.volume, wobbleLevel * bank.wobbleVolume, dt * 3); air.volume = Mathf.MoveTowards(air.volume, airLevel * bank.airVolume, dt * 1.2f);
    }

    // ---------- leaving and coming back ----------
    bool away, taken;
    void OnApplicationPause(bool paused) { away = paused; if (paused) PlayerPrefs.Save(); Hush(); }
    /// Another app has the speaker (a call, a video).
    public void Taken(bool by) { taken = by; Hush(); }
    public void Soft(bool soft) => voice = soft ? .25f : 1;
    void Hush() => AudioListener.pause = away || taken;
}
