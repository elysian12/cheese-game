using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using Deck = LevelData.Deck;
using Role = LevelData.Role;

/// Where one deck of a level ends up. pos: centre of the top surface.
public class Placed { public Deck deck; public string mesh; public Vector3 pos; public float yaw, pitch, gap; public int index, joins; public bool shortcut; }

/// Turns the list of decks of a level into places, and finds what a rider would trip over. No scene needed.
public static class LevelLayout
{
    const float Cruise = 6, Sprint = 10, Jump = 9, Gravity = 19.6f, Margin = .85f, Bend = 45, Head = 4.5f;

    static Vector3 Dir(float yaw) => Quaternion.Euler(0, yaw, 0) * Vector3.forward;
    static Vector3 Flat(Vector3 v) => new(v.x, 0, v.z);
    static float Tan(float a) => Mathf.Tan(a * Mathf.Deg2Rad);
    static string MeshOf(Deck d) => $"SM_Platform_{Mathf.RoundToInt(d.length * 100)}x{Mathf.RoundToInt(d.width * 100)}";
    static bool Side(Deck d) => Mathf.Abs(d.turn) >= 60;

    /// Main decks in riding order, then the planks of the shortcuts.
    public static Placed[] Place(LevelData level)
    {
        var main = new List<Placed>(); var extra = new List<Placed>(); Placed last = null;
        foreach (var d in level.decks.Where(d => d.from == ""))
        {
            var p = new Placed { deck = d, mesh = MeshOf(d), pitch = d.pitch, gap = d.gap, index = main.Count };
            if (last != null)
            {
                p.yaw = last.yaw + d.turn;
                Vector3 to = Dir(p.yaw), right = Quaternion.Euler(0, 90, 0) * to, up = Vector3.up * (d.rise + d.length / 2 * Mathf.Sin(d.pitch * Mathf.Deg2Rad));
                float half = d.length / 2 * Mathf.Cos(d.pitch * Mathf.Deg2Rad), lp = last.pitch * Mathf.Deg2Rad;
                if (Side(d)) p.pos = last.pos + to * (last.deck.width / 2 + d.gap + half);
                else
                {
                    Vector3 end = last.pos + Dir(last.yaw) * (last.deck.length / 2 * Mathf.Cos(lp)) + Vector3.up * (last.deck.length / 2 * Mathf.Sin(lp));
                    if (d.turn != 0 && d.gap == 0)                                // a bend: both decks run on past the corner until their outer edges meet; the later one lies a finger lower
                    {
                        float over = Mathf.Max(last.deck.width, d.width) / 2 * Tan(Mathf.Abs(d.turn) / 2);
                        p.pos = end - Dir(last.yaw) * over + to * (half - over) + Vector3.down * .03f;
                    }
                    else p.pos = end + to * (d.gap + half);
                }
                p.pos += right * d.side + up;
            }
            main.Add(last = p);
        }
        foreach (var d in level.decks.Where(d => d.from != ""))
        {
            Placed a = main.Find(p => p.deck.name == d.from), b = main.Find(p => p.deck.name == d.to); if (a == null || b == null) continue;     // Check names it
            a.joins = b.index; if (d.leap) continue;
            Vector3 way = Flat(b.pos - a.pos); float open = way.magnitude - Half(a, way) - Half(b, way) - d.length;
            extra.Add(new Placed { deck = d, mesh = MeshOf(d), shortcut = true, index = b.index - 1, joins = b.index, gap = open / 2, yaw = Quaternion.LookRotation(way).eulerAngles.y,
                pos = a.pos + way.normalized * (Half(a, way) + open / 2 + d.length / 2) + Vector3.up * (b.pos.y - a.pos.y) / 2 });
        }
        return main.Concat(extra).ToArray();
    }

    static bool Along(Placed p, Vector3 way) => Mathf.Abs(Vector3.Dot(Dir(p.yaw), way.normalized)) > .7f;
    static float Half(Placed p, Vector3 way) => (Along(p, way) ? p.deck.length : p.deck.width) / 2;

    /// World place of an island; the builder uses the same rule.
    public static Vector3 At(LevelData.Isle i, Placed on) => on.pos + Quaternion.Euler(0, on.yaw, 0) * new Vector3(i.right, i.up, i.forward);

    static float Reach(float speed, float rise) { float d = Jump * Jump - 2 * Gravity * rise; return d <= 0 ? 0 : speed * (Jump + Mathf.Sqrt(d)) / Gravity; }

    class Box                                                                   // a flat rectangle with a height at each end
    {
        public Vector3 at, along; public float half, wide, low, high;
        public bool Has(Vector3 p, float m) { Vector3 d = Flat(p - at); return Mathf.Abs(Vector3.Dot(d, along)) < half + m && Mathf.Abs(Vector3.Dot(d, Quaternion.Euler(0, 90, 0) * along)) < wide + m; }
        public float Top(Vector3 p) => Mathf.Lerp(low, high, Mathf.InverseLerp(-half, half, Vector3.Dot(p - at, along)));
        public bool Hits(Box o)
        {
            Vector3 r = Quaternion.Euler(0, 90, 0) * along, s = Quaternion.Euler(0, 90, 0) * o.along, d = Flat(o.at - at);
            foreach (var x in new[] { along, r, o.along, s })
                if (Mathf.Abs(Vector3.Dot(d, x)) >= half * Mathf.Abs(Vector3.Dot(along, x)) + wide * Mathf.Abs(Vector3.Dot(r, x)) + o.half * Mathf.Abs(Vector3.Dot(o.along, x)) + o.wide * Mathf.Abs(Vector3.Dot(s, x))) return false;
            return true;
        }
    }

    static Box Of(Placed p, float more = 0)
    {
        float r = p.pitch * Mathf.Deg2Rad, up = p.deck.length / 2 * Mathf.Sin(r);
        return new Box { at = p.pos, along = Dir(p.yaw), half = p.deck.length / 2 * Mathf.Cos(r) + Mathf.Abs(p.deck.slide.z) + more, wide = p.deck.width / 2 + Mathf.Abs(p.deck.slide.x) + more, low = p.pos.y - up, high = p.pos.y + up };
    }

    static readonly Dictionary<string, Vector3[]> shapes = new();
    static Vector3[] Shape(string mesh)                                          // corners and face centres of the light version
    {
        if (shapes.TryGetValue(mesh, out var done)) return done;
        var all = new List<Vector3>();
        foreach (var p in Baker.Parts(mesh, 2))
        {
            var v = p.mesh.vertices; var t = p.mesh.GetTriangles(p.sub);
            for (int i = 0; i < t.Length; i += 3) { Vector3 a = v[t[i]], b = v[t[i + 1]], c = v[t[i + 2]]; foreach (var x in new[] { a, b, c, (a + b + c) / 3 }) all.Add(p.at.MultiplyPoint3x4(x)); }
        }
        return shapes[mesh] = all.Distinct().ToArray();
    }

    /// Everything wrong with a level; empty is good.
    public static List<string> Check(LevelData level)
    {
        var bad = new List<string>(); var all = Place(level); var main = all.Where(p => !p.shortcut).ToArray();
        foreach (var g in level.decks.GroupBy(d => d.name).Where(g => g.Count() > 1)) bad.Add($"{g.Key}: name used twice");
        if (main[0].deck.role != Role.Checkpoint) bad.Add("the first deck is no checkpoint");
        if (main[^1].deck.role != Role.Finish || main.Count(p => p.deck.role == Role.Finish) != 1) bad.Add("the last deck, and only that, must be the finish");
        foreach (var p in all)
        {
            var d = p.deck;
            if (!File.Exists($"Assets/Art/{p.mesh}.fbx")) bad.Add($"{d.name}: no model {p.mesh}");
            if (d.role == Role.Checkpoint && !File.Exists($"Assets/Art/SM_Bunting_{Mathf.RoundToInt(d.width * 100)}.fbx")) bad.Add($"{d.name}: no bunting for width {d.width}");
            if (d.role != Role.Plain && (d.pitch != 0 || d.slide != Vector3.zero || d.sails != 0)) bad.Add($"{d.name}: a checkpoint or finish must lie still and flat");
            if (d.sails != 0 && (d.length != 16 || d.width != 8)) bad.Add($"{d.name}: a sail gate needs 16 x 8");
            if (d.takeoff && !p.shortcut && p.index + 1 < main.Length && Side(main[p.index + 1].deck)) bad.Add($"{d.name}: take-off lanterns at the front, but the way leaves through the side");
        }
        for (int i = 1; i < main.Length; i++)
        {
            Placed a = main[i - 1], b = main[i]; var d = b.deck; float turn = Mathf.Abs(d.turn);
            if (turn > Bend && turn < 60) bad.Add($"{d.name}: turn {d.turn} is neither a bend nor a corner");
            if (turn > 0 && a.pitch != 0) bad.Add($"{d.name}: a turn at the end of a slope");
            if (turn > 0 && d.pitch != 0 && !Side(d)) bad.Add($"{d.name}: a bend into a slope");
            if (Side(d) && d.width > a.deck.length) bad.Add($"{d.name}: wider than the side it leaves from");
            if (d.gap == 0) { if (d.rise != 0) bad.Add($"{d.name}: a step without a gap"); continue; }
            Hop(d.name, a.deck, d, d.gap, d.rise, Margin);
        }
        foreach (var d in level.decks.Where(d => d.from != ""))
        {
            Placed a = Array.Find(main, p => p.deck.name == d.from), b = Array.Find(main, p => p.deck.name == d.to);
            if (a == null || b == null || b.index <= a.index + 1) { bad.Add($"{d.name}: shortcut from {d.from} to {d.to} makes no sense"); continue; }
            Vector3 way = Flat(b.pos - a.pos); float rise = b.pos.y - a.pos.y;
            foreach (var p in new[] { a, b }) { float c = Mathf.Abs(Vector3.Dot(Dir(p.yaw), way.normalized)); if (c > .02f && c < .9998f) bad.Add($"{d.name}: {p.deck.name} does not face the shortcut squarely"); }
            if (d.leap) { Hop(d.name, a.deck, b.deck, way.magnitude - Half(a, way) - Half(b, way), rise, .9f); continue; }
            float open = all.First(p => p.deck == d).gap;
            if (open < .5f) bad.Add($"{d.name}: plank does not fit, {open * 2:0.0} m of air");
            if (Mathf.Abs(rise) > .3f) bad.Add($"{d.name}: ends differ by {rise:0.0} m in height");
            Hop(d.name, a.deck, d, open, rise / 2, .9f); Hop(d.name + " end", d, b.deck, open, rise / 2, .9f);
        }

        void Hop(string name, Deck from, Deck to, float gap, float rise, float share)
        {
            float far = gap + Mathf.Abs(from.slide.z) + Mathf.Abs(to.slide.z), high = rise + Mathf.Abs(from.slide.y) + Mathf.Abs(to.slide.y);      // at the worst moment
            bool sprint = gap > 5; float speed = sprint ? Sprint : Cruise, reach = Reach(speed, high);
            if (far > reach * share) bad.Add($"{name}: {far:0.0} m of air, up {high:0.0}: reach is {reach:0.0}");
            if (sprint && from.length < 8) bad.Add($"{name}: no room for a run-up");
            float left = to.length - (Reach(speed, rise) - gap); if (left < 1.5f) bad.Add($"{name}: a jump from the edge lands {left:0.0} m before the far end");
            if (sprint && !from.takeoff && !to.leap && share == Margin) bad.Add($"{from.name}: a sprint jump without take-off lanterns");
        }

        var boxes = all.Select(p => Of(p, .4f)).ToArray();
        for (int i = 0; i < all.Length; i++) for (int k = i + 1; k < all.Length; k++)
        {
            bool joined = !all[i].shortcut && !all[k].shortcut && k == i + 1 && all[k].gap == 0, near = Mathf.Min(boxes[i].low, boxes[i].high) < Mathf.Max(boxes[k].low, boxes[k].high) + 6 && Mathf.Min(boxes[k].low, boxes[k].high) < Mathf.Max(boxes[i].low, boxes[i].high) + 6;
            if (joined || !near) continue;
            bool next = k == i + 1 || all[k].shortcut || all[i].shortcut;        // neighbours over a gap may be close, not touching
            if (next ? Of(all[i]).Hits(Of(all[k])) : boxes[i].Hits(boxes[k])) bad.Add($"{all[i].deck.name} and {all[k].deck.name} overlap");
        }

        var ways = all.Select(p => (p.deck.name, box: Of(p, .3f))).ToList();
        for (int i = 1; i < main.Length; i++)
        {
            if (main[i].gap <= 0) continue; Placed a = main[i - 1], b = main[i]; Vector3 to = Dir(b.yaw); Box e = Of(b);
            float back = b.deck.length / 2 * Mathf.Cos(b.pitch * Mathf.Deg2Rad), low = Mathf.Min(e.low, Of(a).high);
            ways.Add(($"the jump to {b.deck.name}", new Box { at = b.pos - to * (back + b.gap / 2), along = to, half = b.gap / 2, wide = Mathf.Min(a.deck.width, b.deck.width) / 2, low = low, high = low }));
        }
        var middle = new List<(string name, Vector3 at, float r)>();
        foreach (var isle in level.isles)
        {
            var on = Array.Find(main, p => p.deck.name == isle.deck); if (on == null) { bad.Add($"{isle.mesh}: no deck {isle.deck}"); continue; }
            if (!File.Exists($"Assets/Art/{isle.mesh}_LOD2.fbx")) { bad.Add($"no model {isle.mesh}"); continue; }
            Vector3 at = At(isle, on); var turn = Quaternion.Euler(0, on.yaw + isle.yaw, 0); var hit = new Dictionary<string, float>();
            var shape = Shape(isle.mesh); float r = 0;
            foreach (var v in shape)
            {
                Vector3 p = at + turn * v * isle.scale; if (v.y > -1) r = Mathf.Max(r, Flat(v).magnitude * isle.scale);
                foreach (var (name, box) in ways) if (box.Has(p, 0) && p.y - box.Top(p) is var over && over > -.12f && over < Head) hit[name] = Mathf.Max(over, hit.GetValueOrDefault(name));
            }
            foreach (var h in hit) bad.Add($"{isle.mesh} at {isle.deck}: {h.Value:0.0} m above {h.Key}");
            foreach (var m in middle) if (Flat(m.at - at).magnitude < .8f * (m.r + r) && Mathf.Abs(m.at.y - at.y) < 8) bad.Add($"{isle.mesh} at {isle.deck} runs into {m.name}");
            middle.Add(($"{isle.mesh} at {isle.deck}", at, r));
        }
        return bad;
    }
}
