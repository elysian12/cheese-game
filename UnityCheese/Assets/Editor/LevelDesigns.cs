using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Deck = LevelData.Deck;
using Isle = LevelData.Isle;
using Role = LevelData.Role;

/// The ten levels of Sky Meadows as first drawn. They become assets in Assets/Levels once; after that the assets are the truth and are tuned in the Inspector.
public static class LevelDesigns
{
    const string Dir = "Assets/Levels/";

    public static LevelCatalog Catalog() => Make(false);
    [MenuItem("Cheese/Reset level designs")] static void Reset() => Make(true);

    static LevelCatalog Make(bool overwrite)
    {
        Directory.CreateDirectory(Dir); AssetDatabase.Refresh();
        T Keep<T>(string path, Action<T> fill) where T : ScriptableObject
        {
            var a = AssetDatabase.LoadAssetAtPath<T>(path); if (a && !overwrite) return a;
            bool fresh = !a; if (fresh) a = ScriptableObject.CreateInstance<T>();
            fill(a); if (fresh) AssetDatabase.CreateAsset(a, path); EditorUtility.SetDirty(a); return a;
        }
        var levels = Table().Select(t => Keep<LevelData>($"{Dir}Level_{t.number:00}.asset", a => { string name = $"Level_{t.number:00}"; EditorUtility.CopySerialized(t, a); a.name = name; })).ToArray();
        var c = Keep<LevelCatalog>(Dir + "Catalog.asset", a => a.levels = levels);
        AssetDatabase.SaveAssets(); return c;
    }

    // ---------- shorthand: metres and degrees, see LevelData.Deck ----------
    static Deck D(string name, float length, float width, float gap = 0, float rise = 0, float turn = 0, float side = 0, float pitch = 0, bool takeoff = false, float sails = 0) =>
        new() { name = name, length = length, width = width, gap = gap, rise = rise, turn = turn, side = side, pitch = pitch, takeoff = takeoff, sails = sails };
    /// A checkpoint.
    static Deck C(string name, float length, float width, float gap = 0, float rise = 0, float turn = 0, float side = 0) { var d = D(name, length, width, gap, rise, turn, side); d.role = Role.Checkpoint; return d; }
    static Deck End(float gap, float rise = 0, float turn = 0) { var d = D("finish", 12, 9, gap, rise, turn); d.role = Role.Finish; return d; }
    static Deck Moves(Deck d, float x, float y, float z, float period, float phase = 0) { d.slide = new Vector3(x, y, z); d.period = period; d.phase = phase; return d; }
    static Deck Short(string name, string from, string to, float length, float width) { var d = D(name, length, width); d.from = from; d.to = to; return d; }
    static Deck Leap(string name, string from, string to) { var d = D(name, 0, 0); d.from = from; d.to = to; d.leap = true; return d; }

    /// An island beside the course. Without a yaw it faces the rider who comes along.
    static Isle I(string mesh, string deck, float forward, float right, float up = -2, float yaw = 999, float scale = 1) =>
        new() { mesh = "SM_Isle" + mesh, deck = deck, forward = forward, right = right, up = up, yaw = yaw < 999 ? yaw : right > 8 ? 225 : right < -8 ? 135 : 180, scale = scale };
    /// Ground right under a deck.
    static Isle Under(string kind, string deck, float yaw = 0, float scale = 1.05f, float up = -2.1f) => I("Base_" + kind, deck, 0, 0, up, yaw, scale);

    static LevelData Level(int number, string title, string challenge, float par, int music, Deck[] decks, params Isle[] isles)
    {
        var l = ScriptableObject.CreateInstance<LevelData>(); l.id = title.ToLower().Replace("the ", "").Replace(' ', '-'); l.number = number; l.title = title; l.challenge = challenge; l.par = par; l.music = music; l.decks = decks;
        l.isles = isles.Concat(Backdrop(l, isles, number)).ToArray(); return l;
    }

    /// Four big far islands around the course and three balloons over open sky, different for every level.
    static IEnumerable<Isle> Backdrop(LevelData l, Isle[] near, int seed)
    {
        var decks = LevelLayout.Place(l); var rng = new System.Random(100 + seed); float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
        var box = new Bounds(decks[0].pos, Vector3.zero); foreach (var p in decks) box.Encapsulate(p.pos);
        string home = decks[0].deck.name; var busy = decks.Select(p => p.pos).Concat(near.Select(i => LevelLayout.At(i, decks.First(p => p.deck.name == i.deck)))).ToList(); float turn = R(0, 90);
        for (int k = 0; k < 4; k++)
        {
            float a = (turn + k * 90 + R(-20, 20)) * Mathf.Deg2Rad, scale = R(2, 2.6f); var way = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
            float edge = Mathf.Min(box.extents.x / Mathf.Max(Mathf.Abs(way.x), .001f), box.extents.z / Mathf.Max(Mathf.Abs(way.z), .001f)); Vector3 at = box.center + way * (edge + R(62, 85));
            yield return I("Grove", home, at.z, at.x, R(3, 9), R(0, 360), scale);
        }
        for (int k = 0; k < 3; k++)
        {
            Vector3 at; int tries = 0; float Free() => busy.Min(p => new Vector2(p.x - at.x, p.z - at.z).magnitude);
            do at = decks[(k * 2 + 1) * decks.Length / 6].pos + new Vector3(R(-32, 32), R(8, 14), R(-32, 32)); while (Free() < 17 && tries++ < 500);
            busy.Add(at);
            yield return new Isle { mesh = "SM_Balloon", deck = home, forward = at.z, right = at.x, up = at.y, yaw = R(0, 360), scale = R(.9f, 1.3f) };
        }
    }

    // ---------- the levels ----------
    public static LevelData[] Table() => new[]
    {
        // A wide boardwalk that sways left and right. Falling off takes effort; the first gaps come last and are tiny.
        Level(1, "First Roll", "Roll, steer and keep your balance", 33, 0, new[]
        {
            C("start", 16, 8), D("walk", 12, 7), D("right1", 12, 7, turn: 20), D("right2", 12, 7, turn: 20), C("glade", 12, 9),
            D("left1", 12, 7, turn: -20), D("left2", 12, 7, turn: -20), D("up", 12, 7, pitch: 5), D("top", 12, 7), D("down", 12, 7, pitch: -5),
            C("meadow", 12, 9), D("hop1", 12, 7, 1), D("curve", 12, 7, turn: -25), D("hop2", 12, 7, 1.3f), D("back", 12, 7, turn: 25), End(1.5f)
        },
            Under("start", "start", 20), Under("rest", "glade", 60), Under("bigjump", "meadow", 140), Under("finish", "finish", 10),
            I("Welcome", "walk", 0, -18), I("Village", "right2", 0, 22), I("Orchard", "left2", 2, -19, -3), I("Grove", "top", 0, 18, -3), I("Fete", "curve", 0, 19), I("Hall", "finish", 30, 6, -1.5f, 180, 1.2f)),

        // Stepping stones: a hop, a rhythm of hops, hops up and down, then the three widest.
        Level(2, "Little Leaps", "Jump from deck to deck", 41, 2, new[]
        {
            C("start", 16, 8), D("one", 10, 6, 1.5f), D("two", 10, 6, 2), D("three", 8, 6, 2.2f), C("bank", 12, 7, 2.2f),
            D("up1", 8, 5, 2.2f, .4f), D("up2", 8, 5, 2.4f, .4f), D("up3", 8, 5, 2.4f, .4f), C("corner", 9, 9, 2.5f),
            D("stone1", 6, 4, 2.4f, turn: 90), D("stone2", 6, 4, 2.4f), D("stone3", 6, 4, 2.4f), C("pond", 12, 7, 2.6f),
            D("down1", 8, 5, 3, -.5f), D("down2", 8, 5, 3, -.5f), C("bend", 9, 9, 3, -.2f),
            D("wide1", 12, 5, 3.2f, turn: -90), D("wide2", 10, 6, 3.4f), End(3.6f)
        },
            Under("start", "start", 20), Under("rest", "bank", 200), Under("turn1", "corner", 130), Under("bigjump", "pond", 60), Under("turn2", "bend", 300), Under("finish", "finish", 10),
            I("Market", "two", 0, -21), I("Welcome", "up1", 0, 19, -3), I("GreatWheel", "corner", 24, -4, -2, 160, 1.2f), I("Orchard", "pond", 0, 21, -3), I("Village", "down1", 0, -23), I("Works", "wide1", 4, 22), I("Treehouse", "finish", 24, -6)),

        // A forest road of S-bends that tighten, then a loop round the great tree. The brave cut the loop on a narrow plank.
        Level(3, "Winding Woods", "Steer through the bends", 48, 1, new[]
        {
            C("start", 16, 8), D("s1", 12, 5, turn: 30), D("s2", 12, 5, turn: 30), D("s3", 12, 5, turn: -30), D("s4", 12, 5, turn: -30), C("clearing", 12, 7),
            D("t1", 8, 5, 2), D("t2", 8, 5, turn: -40), D("t3", 8, 5, turn: -40), D("t4", 8, 5, turn: 40), D("t5", 8, 5, turn: 40), C("fork", 9, 9, 2),
            D("loop1", 12, 5, 2, turn: 90), D("elbow1", 9, 9, 2), D("loop2", 12, 5, 3, turn: -90), D("elbow2", 9, 9, 3), D("loop3", 12, 5, 2, turn: -90), C("oak", 9, 9, 2),
            D("arc1", 12, 5, 2, turn: 90), D("arc2", 12, 5, turn: 25), D("arc3", 12, 5, turn: 25), D("arc4", 12, 5, turn: 25), End(2),
            Short("plank", "fork", "oak", 14, 2.4f)
        },
            Under("start", "start", 20), Under("rest", "clearing", 200), Under("turn1", "fork", 130), Under("turn2", "oak", 300), Under("finish", "finish", 10),
            I("Treehouse", "elbow1", 14, -5, -2, 210, 1.3f), I("Grove", "s2", 0, 18, -2.5f), I("Grove", "s3", 0, -19, -2.5f, 40), I("Orchard", "t1", 0, 19, -3), I("Grove", "t4", 0, -20, -2.5f, 250), I("Mill", "oak", 26, 4), I("Grove", "arc2", 0, -19, -2.5f, 90), I("Welcome", "arc3", 0, 20, -2.5f)),

        // Bridges over nothing: four metres, three, two point four. Always a broad deck to breathe on in between.
        Level(4, "Cloud Crossing", "Cross the narrow bridges", 56, 2, new[]
        {
            C("start", 16, 8), D("four1", 12, 4), D("four2", 12, 4, turn: 15), C("isle1", 9, 9), D("three1", 16, 3), D("rest1", 8, 6),
            D("four3", 12, 4, turn: -30), D("four4", 12, 4, turn: -30), C("isle2", 12, 7), D("two1", 16, 2.4f, 1.5f), C("fork", 11, 11, 1.5f),
            D("way1", 12, 5, 2, turn: -90), D("elbow1", 11, 11, 2), D("way2", 12, 5, 2, turn: 90), D("elbow2", 11, 11, 2), D("way3", 12, 5, 2, turn: 90), C("isle3", 11, 11, 2),
            D("lead", 8, 5, turn: -90), D("three2", 16, 3), D("rest2", 8, 6), D("two2", 16, 2.4f), C("isle4", 10, 6), D("two3", 14, 2.4f, pitch: 5), End(2),
            Short("beam", "fork", "isle3", 12, 1.6f)
        },
            Under("start", "start", 20), Under("turn1", "isle1", 130), Under("rest", "isle2", 200), Under("turn2", "fork", 300), Under("bigjump", "isle3", 60), Under("finish", "finish", 10),
            I("Orchard", "four1", 0, 18, -3), I("Grove", "three1", 0, -17, -4), I("Market", "four3", 0, 21, -2.5f), I("Fete", "two1", 0, 18), I("GreatWheel", "elbow1", 14, 6, -2, 180, 1.1f), I("Works", "three2", 4, 20), I("Hall", "finish", 28, 0, -2, 180, 1.3f)),

        // The approved course with a wider corner and a wider first bridge, and a village lane behind it.
        Level(5, "Cheese Village", "Everything so far, in one ride", 43, 0, new[]
        {
            C("start", 16, 8), D("hop1", 10, 6, 2.5f), D("hop2", 8, 5, 3.5f, .6f), D("rampup", 8, 5, pitch: 12), C("turn1", 11, 11, 3.5f), D("beam1", 16, 2.4f, 2.5f, turn: 90),
            C("rest", 8, 6, 3), D("rampdown", 12, 4, pitch: -10, takeoff: true), C("bigjump", 12, 7, 6.8f, -.5f), D("step1", 6, 4, 2.8f, .4f, side: 1.5f), D("step2", 6, 4, 2.8f, .4f, side: -2.5f),
            C("turn2", 11, 11, 3, side: 1), D("beam2", 14, 2.4f, 2, turn: -90, pitch: 6), C("square", 12, 9, 4), D("lane1", 12, 5, turn: -30), D("lane2", 12, 5, turn: 30),
            D("stall", 10, 6, 3), D("run", 12, 7, takeoff: true), End(6)
        },
            Under("start", "start", 20, 1.15f, -1.7f), Under("turn1", "turn1", 130, .95f, -1.8f), Under("rest", "rest", 160, .85f), Under("bigjump", "bigjump", 330, 1), Under("turn2", "turn2", 210, 1.15f, -1.8f), Under("rest", "square", 60), Under("finish", "finish", 10, 1.15f),
            I("Welcome", "start", 16, -17, -2, 30), I("Village", "start", 21, 19, -2.2f, 0), I("Mill", "turn1", 34, -7, -3.3f, 180, 1.15f), I("Treehouse", "turn1", 18.2f, 14, -5.3f, 160, .9f), I("GreatWheel", "beam1", 30, 18, -4.8f, 350, 1.1f), I("Works", "bigjump", -12, -19, -1.2f, 180),
            I("Orchard", "step2", -6, -18, -4, 280), I("Village", "turn2", 0, 24, -3.5f), I("Fete", "beam2", 2, 18.5f, -3.7f, 220), I("Market", "lane2", 6, -21, -2.5f), I("Hall", "finish", 33, 6, -3, 180, 1.2f)),

        // Windmill sails sweep the road and decks glide. One of a kind first, then two in a row, then both kinds.
        Level(6, "Windmill Valley", "Time the sails and the gliding decks", 53, 1, new[]
        {
            C("start", 16, 8), D("lane", 12, 7), D("gate1", 16, 8, sails: 25), C("yard", 12, 9), Moves(D("glide1", 10, 6, 2), 1.5f, 0, 0, 7), C("dock", 12, 7, 2),
            D("curve", 12, 7, turn: 30), D("gate2", 16, 8, sails: -32), C("corner", 9, 9), Moves(D("glide2", 8, 6, 2.5f, turn: -90), 1.5f, 0, 0, 6.5f), Moves(D("glide3", 8, 6, 2.5f), 2, 0, 0, 6.5f, .5f), C("mill", 12, 9, 2.5f),
            D("gate3", 16, 8, sails: 38), D("gate4", 16, 8, 2, sails: -38), C("bend", 9, 9), Moves(D("ferry", 10, 6, 3, turn: 90), 0, 0, 1, 6), D("pier", 12, 5, 3), Moves(D("glide4", 8, 6, 2.5f), 2.2f, 0, 0, 5.5f), D("gate5", 16, 8, 2.5f, sails: 42), End(2)
        },
            Under("start", "start", 20), Under("rest", "yard", 200), Under("turn1", "corner", 130), Under("bigjump", "mill", 60), Under("turn2", "bend", 300), Under("finish", "finish", 10),
            I("Mill", "gate1", 8, 25, -2, 240, 1.1f), I("Orchard", "lane", 0, -19, -3), I("Mill", "curve", -4, -24, -2, 120, 1.1f), I("Works", "corner", 27, 8, -2), I("Mill", "glide3", 0, 25, -2, 240, 1.15f), I("Village", "gate3", 8, -24, -2.5f), I("Mill", "bend", 28, -2, -2, 180, 1.3f), I("Fete", "pier", 0, 19), I("Market", "gate5", 4, -23)),

        // Up all the way: slopes, stairs, lifts and small steps round a tower of an island, then a long happy way down.
        Level(7, "Sky Steps", "Climb to the summit", 48, 0, new[]
        {
            C("start", 16, 8), D("ramp1", 8, 5, pitch: 12), D("stair1", 8, 5, 1.8f, .7f), D("stair2", 8, 5, 2, .7f), C("ledge1", 12, 7, 2, .7f), Moves(D("lift1", 8, 6, 2.2f, .8f), 0, 1, 0, 6), C("ledge2", 9, 9, 2.2f, .8f),
            D("step1", 6, 4, 2.6f, .5f, turn: 90), D("step2", 4, 4, 3, .5f), D("step3", 4, 4, 3, .5f), D("step4", 6, 4, 3, .5f), C("ledge3", 12, 7, 2.6f, .4f), D("ramp2", 12, 4, pitch: 10), C("ledge4", 9, 9, 2.5f),
            Moves(D("lift2", 8, 6, 2.2f, .6f, turn: 90), 0, .8f, 0, 5.5f), Moves(D("lift3", 8, 6, 2.2f, .3f), 0, .6f, 0, 5.5f, .5f), C("summit", 11, 11, 2.2f, .6f),
            D("slide1", 12, 4, turn: -90, pitch: -10), D("drop1", 12, 5, 4, -1), D("slide2", 12, 4, pitch: -10), C("saddle", 12, 7, 3.5f, -.8f), D("slide3", 12, 7, pitch: -8, takeoff: true), End(7, -1.5f)
        },
            Under("start", "start", 20), Under("rest", "ledge1", 200), Under("turn1", "ledge2", 130), Under("bigjump", "ledge3", 60), Under("turn2", "summit", 300, 1.2f), Under("finish", "finish", 10),
            I("Welcome", "ramp1", 0, -18, -3), I("Orchard", "stair1", 0, 20, -4), I("Treehouse", "ledge2", 22, 0, -1.5f, 180, 1.2f), I("Hall", "ledge3", 0, 26, -7, 270, 1.4f), I("Village", "ledge4", 28, 0, -3), I("GreatWheel", "slide2", 4, -20, -2.5f), I("Works", "slide3", 2, 23, -2.5f), I("Fete", "finish", 24, 0, -2)),

        // Run-ups and big air. Every leap is a little longer than the last; the cocky jump the whole corner.
        Level(8, "The Great Leap", "Sprint, then fly", 56, 1, new[]
        {
            C("start", 16, 8), D("run1", 12, 7, takeoff: true), D("land1", 12, 9, 5.5f), C("camp1", 12, 7), D("run2", 16, 8, takeoff: true), C("land2", 12, 9, 6),
            D("curl1", 12, 5, turn: 35), D("curl2", 12, 5, turn: 35), D("hop", 10, 6, 3), D("run3", 12, 7, takeoff: true), C("land3", 12, 9, 6.5f, -.4f), D("curl3", 12, 5, turn: -35), D("curl4", 12, 5, turn: -35), C("fork", 9, 9, 2),
            D("way1", 8, 5, 2, turn: 90), D("elbow1", 9, 9, 2), D("way2", 6, 4, 1.1f, turn: -90), D("elbow2", 9, 9, 1.1f), D("way3", 8, 5, 2, turn: -90), C("nest", 9, 9, 2),
            D("run4", 16, 8, turn: 90, takeoff: true), D("twin1", 12, 9, 6.5f), D("twinrun", 12, 7, takeoff: true), C("twin2", 12, 9, 7), D("ascent", 12, 7, pitch: 6), D("brink", 16, 8, takeoff: true), End(7.6f, -1),
            Leap("cornerleap", "fork", "nest")
        },
            Under("start", "start", 20), Under("rest", "camp1", 200), Under("bigjump", "land2", 60), Under("rest", "land3", 200), Under("turn1", "fork", 130), Under("turn2", "nest", 300), Under("bigjump", "twin2", 60), Under("finish", "finish", 10, 1.2f),
            I("Fete", "run1", 0, 19), I("Orchard", "run2", 0, -20, -3), I("Village", "curl1", 0, -22, -2.5f), I("Market", "hop", 0, 22), I("Mill", "curl3", 0, 24, -2, 240), I("Works", "elbow1", 28, 6), I("Welcome", "twin1", 0, -20), I("GreatWheel", "finish", 26, 0, -2, 180, 1.5f)),

        // Slow and careful: ever thinner beams high over the clouds, a checkpoint after each.
        Level(9, "Wobbly Heights", "Hold your balance on the thin beams", 62, 2, new[]
        {
            C("start", 16, 8), D("beam1", 16, 3), D("pad1", 8, 6), D("beam2", 14, 2.4f, 1.5f), C("rest1", 8, 6), D("beam3", 16, 3, pitch: 5), C("rest2", 11, 11),
            D("lead1", 8, 6, turn: 90), D("thin1", 16, 2.4f), D("pad2", 8, 6), D("zig1", 8, 3, turn: -18), D("zig2", 8, 3, turn: 18), D("zig3", 8, 3, turn: 18), D("zig4", 8, 3, turn: -18), C("rest3", 10, 6),
            D("thin2", 16, 2.4f, 1.5f), C("rest4", 11, 11, 1.5f), D("lead2", 8, 6, turn: 90), D("wire1", 16, 2), C("rest5", 12, 7), D("wire2", 16, 2.4f, 1.8f), C("rest6", 11, 11, 1.8f),
            D("tie1", 8, 5, 2.4f, turn: -90), D("tie2", 16, 3, 2.4f), D("tie3", 8, 3, 2.4f), C("rest7", 10, 6, 2), D("last1", 16, 2.4f), C("rest8", 8, 6), D("last2", 14, 2.4f), End(1.5f)
        },
            Under("start", "start", 20), Under("rest", "rest1", 200), Under("turn1", "rest2", 130), Under("bigjump", "rest3", 60), Under("turn2", "rest4", 300), Under("turn1", "rest6", 130), Under("rest", "rest7", 200), Under("finish", "finish", 10),
            I("Grove", "beam1", 0, 17, -3), I("Works", "pad1", 0, -21, -2.5f), I("Treehouse", "rest2", 23, -4, -2, 180, 1.2f), I("Orchard", "pad2", 0, 18, -3), I("Hall", "zig3", 0, -25, -3, 135, 1.2f), I("GreatWheel", "rest4", 25, 0), I("Welcome", "wire1", 6, 18, -2.5f), I("Mill", "tie2", 0, 23), I("Village", "last1", 0, -21, -2.5f), I("Market", "finish", 26, 0)),

        // The whole meadow once more, each skill at its hardest, up to the golden hall.
        Level(10, "Golden Gateway", "Show everything you have learned", 88, 0, new[]
        {
            C("start", 16, 8), D("sway1", 12, 5, turn: 35), D("sway2", 12, 5, turn: -35), D("hop2", 8, 5, 3, .5f), C("green", 12, 7, 2.8f), D("gate1", 16, 8, sails: 36), C("corner1", 9, 9, 2),
            D("lead1", 8, 6, turn: 90), D("bridge1", 16, 2.4f), C("pad1", 8, 6), Moves(D("glide", 8, 6, 2.5f), 2.2f, 0, 0, 6), Moves(D("lift", 8, 6, 2.5f, .4f), 0, 1, 0, 5.5f), D("run1", 16, 8, 2.5f, .4f, takeoff: true), C("pink", 16, 8, 6.8f, -.5f),
            D("lead2", 8, 6, turn: -90), D("climb", 12, 4, pitch: 9), D("step1", 6, 4, 2.8f, .5f), D("step2", 4, 4, 3, .5f), C("fork", 11, 11, 3, .4f),
            D("way1", 12, 5, 2, turn: 90), D("elbow1", 11, 11, 2), D("way2", 12, 5, 3, turn: -90), D("elbow2", 11, 11, 3), D("way3", 12, 5, 2, turn: -90), C("crown", 11, 11, 2),
            D("lead3", 8, 6, turn: 90), D("bow1", 8, 3), D("bow2", 8, 3, turn: 25), D("bow3", 8, 3, turn: -25), C("pad2", 10, 6), D("wire", 16, 2), C("corner2", 9, 9), D("gate2", 16, 8, 2, turn: 90, sails: -40), D("gate3", 16, 8, 2, sails: 44), C("gold", 12, 9, 2),
            D("plunge", 12, 7, pitch: -8, takeoff: true), C("last", 12, 9, 7, -.8f), D("run2", 16, 8, takeoff: true), End(7.6f, -.4f),
            Short("dare", "fork", "crown", 12, 1.6f)
        },
            Under("start", "start", 20), Under("rest", "green", 200), Under("turn1", "corner1", 130), Under("bigjump", "pink", 60), Under("turn2", "fork", 300), Under("turn1", "corner2", 130), Under("rest", "last", 200), Under("finish", "finish", 10, 1.2f),
            I("Welcome", "sway1", 0, 19), I("Village", "hop2", 0, -22, -2.5f), I("Mill", "corner1", 28, -4, -2, 180, 1.1f), I("Orchard", "glide", 0, 20, -3), I("Works", "run1", 0, -23, -2.5f), I("Treehouse", "elbow1", 24, 4, -2), I("GreatWheel", "elbow2", 24, 0, -2, 180, 1.1f), I("Market", "bow2", 0, -21), I("Fete", "gate2", 6, -19), I("Hall", "finish", 28, 0, -2, 180, 1.6f)),
    };
}
