using System;
using UnityEngine;
using UnityEngine.Audio;

public enum Cue { Jump, Land, HardLand, Critical, Recover, Topple, Fall, Respawn, Checkpoint, Complete, Unlock, Click, Locked, Count, Go, Bump, Open, Close, Toggle, Star, RaceCount, RaceGo, PlaceUp, PlaceDown, RivalHome, LastSeconds, Victory, Defeat, Found, PowerReady, PowerUse, TrapDrop, TrapHit, WindBlast, WindWarn, ShieldUp, ShieldBlock, Turbo, PowerEnd, PowerNo, Coin, CoinsIn, Buy, NoCoins, Badge, TaskDone, Reveal }

/// Every sound of the game and how it is played. Lives in Resources, tuned in the Inspector.
public class SoundBank : ScriptableObject
{
    public AudioMixer mixer;
    public AudioMixerGroup music, sfx, ambience, ui;
    [Tooltip("Levels name their track by its place in this list")] public AudioClip[] tracks;
    [Range(0, 1)] public float musicVolume = .5f;
    public AudioClip roll, wobble, air, birds;       // loops
    [Range(0, 1)] public float rollVolume = .5f, wobbleVolume = .35f, airVolume = .35f, birdVolume = .3f;
    public Entry[] cues;
    [Tooltip("One-shot sounds that can play at the same time")] public int voices = 12;

    [Serializable]
    public class Entry
    {
        public Cue cue;
        [Tooltip("One is picked at random, never the same twice running")] public AudioClip[] clips;
        [Tooltip("Played on top, if any")] public AudioClip layer;
        public AudioMixerGroup group;
        [Range(0, 1)] public float volume = .7f;
        [Tooltip("Share by which volume and pitch may differ each time")] public float volumeSpread = .1f, pitchSpread = .06f;
        [Tooltip("Not again within this many seconds")] public float rest = .08f;
        [Tooltip("At most this many at once")] public int most = 2;
        [Tooltip("0 is the most important, 255 the first to be dropped")] public int priority = 128;
    }
}
