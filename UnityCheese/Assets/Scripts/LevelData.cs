using System;
using UnityEngine;

/// One level: what it is called, its decks in riding order and the islands around them. Metres and degrees.
/// Edit the asset, then "Cheese > Rebuild levels" turns it into a scene. Every position is relative to a deck, so islands follow when a deck moves.
[CreateAssetMenu(menuName = "Cheese Rider/Level")]
public class LevelData : ScriptableObject
{
    [Tooltip("Never change it once players have progress: saves are kept under this name")] public string id;
    public int number;
    public string title, challenge;
    [Tooltip("Seconds a practised rider needs")] public float par = 45;
    [Tooltip("Which track of the sound bank plays")] public int music;
    public Deck[] decks;
    public Isle[] isles;

    public string Scene => $"Level_{number:00}";

    public enum Role { Plain, Checkpoint, Finish }

    [Serializable]
    public class Deck
    {
        public string name;
        [Tooltip("Must be a size that exists as SM_Platform_<length>x<width> (centimetres)")] public float length, width;
        [Tooltip("Open air before this deck. 0: joined to the last one")] public float gap;
        public float rise, side;
        [Tooltip("Heading change from the last deck, right is positive. From 60 up the last deck is left through its side")] public float turn;
        [Tooltip("Uphill is positive")] public float pitch;
        public Role role;
        [Tooltip("Lanterns and flags at the front edge: something big is coming")] public bool takeoff;
        [Header("Moving")]
        [Tooltip("Metres it slides to each side (x), up and down (y), along (z)")] public Vector3 slide;
        public float period = 6, phase;
        [Tooltip("Windmill sails sweep over the middle of the deck at this many degrees a second. Needs a 16 x 8 deck")] public float sails;
        [Header("Shortcut")]
        [Tooltip("A side route: leaves from the deck with this name instead of the one before")] public string from = "";
        [Tooltip("...and arrives at the deck with this name")] public string to = "";
        [Tooltip("No planks at all: the shortcut is one leap")] public bool leap;
    }

    [Serializable]
    public class Isle
    {
        public string mesh, deck;
        public float forward, right, up, yaw, scale = 1;
    }
}
