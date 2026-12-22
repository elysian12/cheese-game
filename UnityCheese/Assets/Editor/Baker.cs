using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.Collections;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

/// Turns the FBX models into few, cheap draws: everything matte in a model becomes one mesh on the Scenery material,
/// all its leaves and blades one mesh on the Foliage material, and its shadow one coarse mesh. Three LODs each.
public static class Baker
{
    const string Dir = "Assets/Baked/";
    public enum Kind { Scenery, Foliage, Deck, Water, Sky }
    /// One material slot of a model, with its place in the parent's space.
    public class Part
    {
        public readonly Mesh mesh; public readonly int sub; public readonly Material mat; public readonly Matrix4x4 at; public readonly string name;
        public Part(Mesh mesh, int sub, Material mat, Matrix4x4 at, string name) { this.mesh = mesh; this.sub = sub; this.mat = mat; this.at = at; this.name = name; }
    }

    static readonly Dictionary<string, Mesh> made = new();
    static Material M(string n) => AssetDatabase.LoadAssetAtPath<Material>($"Assets/Materials/{n}.mat");
    public static void Clear() { made.Clear(); AssetDatabase.DeleteAsset("Assets/Baked"); Directory.CreateDirectory(Dir); AssetDatabase.Refresh(); }

    static Kind KindOf(Material m) => m.name switch
    {
        "Water" => Kind.Water, "Cloud" => Kind.Sky, "Wood" => Kind.Deck,
        _ => m.shader.name == "Cheese/Foliage" ? Kind.Foliage : Kind.Scenery
    };

    /// Same placement as Builder.Model: the FBX turned a quarter, so Blender +X faces Unity +Z.
    public static List<Part> Parts(string model, int lod, Matrix4x4? place = null)
    {
        var src = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Art/{model}{(lod > 0 ? "_LOD" + lod : "")}.fbx") ?? throw new System.Exception($"missing {model} LOD{lod}");
        var turn = (place ?? Matrix4x4.identity) * Matrix4x4.Rotate(Quaternion.Euler(0, 90, 0));
        var parts = new List<Part>();
        foreach (var f in src.GetComponentsInChildren<MeshFilter>())
        {
            if (f.name.StartsWith("Hub")) continue;                              // only marks where the sails go
            var mats = f.GetComponent<MeshRenderer>().sharedMaterials;
            for (int s = 0; s < f.sharedMesh.subMeshCount; s++) parts.Add(new Part(f.sharedMesh, s, M(mats[s].name), turn * f.transform.localToWorldMatrix, f.name));
        }
        return parts;
    }

    /// How open the sky is above each vertex, 0 to 1: short rays over the hemisphere, nearer hits count more. Baked, so free at run time.
    static float[] Open(IList<Vector3> v, IList<Vector3> n, IList<int> tri, IEnumerable<Part> blockers, float range)
    {
        // Two samples, the brighter wins: at the vertex, and a little inside its faces, because both ends of a tall wall can be hidden while the wall is not.
        var sum = new Vector3[v.Count]; var uses = new int[v.Count];
        for (int i = 0; i < tri.Count; i += 3) { var mid = (v[tri[i]] + v[tri[i + 1]] + v[tri[i + 2]]) / 3; for (int k = 0; k < 3; k++) { sum[tri[i + k]] += mid; uses[tri[i + k]]++; } }
        int half = v.Count;
        v = v.Concat(v.Select((x, i) => uses[i] == 0 ? x : Vector3.Lerp(x, sum[i] / uses[i], .6f))).ToList(); n = n.Concat(n).ToList();
        const int Rays = 40, Layer = 31;
        var bv = new List<Vector3>(); var bt = new List<int>();
        foreach (var p in blockers)
        {
            var src = p.mesh.vertices; int at = bv.Count;
            foreach (var x in src) bv.Add(p.at.MultiplyPoint3x4(x));
            foreach (int i in p.mesh.GetTriangles(p.sub)) bt.Add(at + i);
        }
        var solid = new Mesh { indexFormat = IndexFormat.UInt32 }; solid.SetVertices(bv); solid.SetTriangles(bt, 0);
        var go = new GameObject("Blocker") { layer = Layer }; go.AddComponent<MeshCollider>().sharedMesh = solid; Physics.SyncTransforms();
        var open = new float[v.Count]; var how = new QueryParameters(1 << Layer, false, QueryTriggerInteraction.Ignore, true);
        const int Batch = 20000;
        for (int from = 0; from < v.Count; from += Batch)
        {
            int count = Mathf.Min(Batch, v.Count - from);
            var rays = new NativeArray<RaycastCommand>(count * Rays, Allocator.TempJob); var hits = new NativeArray<RaycastHit>(count * Rays, Allocator.TempJob);
            for (int i = 0; i < count; i++)
            {
                var turn = Quaternion.FromToRotation(Vector3.forward, n[from + i]); var o = v[from + i] + n[from + i] * (range * .015f);
                for (int r = 0; r < Rays; r++)
                {
                    float up = Mathf.Sqrt(1 - (r + .5f) / Rays), a = r * 2.39996f, flat = Mathf.Sqrt(1 - up * up);      // cosine-weighted spiral
                    rays[i * Rays + r] = new RaycastCommand(o, turn * new Vector3(Mathf.Cos(a) * flat, Mathf.Sin(a) * flat, up), how, range);
                }
            }
            RaycastCommand.ScheduleBatch(rays, hits, 512).Complete();
            for (int i = 0; i < count; i++)
            {
                float dark = 0;
                for (int r = 0; r < Rays; r++) { var h = hits[i * Rays + r]; if (h.colliderEntityId != default) dark += 1 - h.distance / range; }
                open[from + i] = 1 - dark / Rays;
            }
            rays.Dispose(); hits.Dispose();
        }
        Object.DestroyImmediate(go); Object.DestroyImmediate(solid);
        return open.Take(half).Select((o, i) => Mathf.Max(o, open[half + i])).ToArray();
    }

    static Mesh Combine(string name, IEnumerable<Part> parts, bool shadow = false, IEnumerable<Part> blockers = null)
    {
        if (made.TryGetValue(name, out var done)) return done;
        var V = new List<Vector3>(); var N = new List<Vector3>(); var U = new List<Vector2>(); var C = new List<Color32>(); var T = new List<int>();
        foreach (var p in parts)
        {
            var v = p.mesh.vertices; var n = p.mesh.normals; var uv = p.mesh.uv; var tri = p.mesh.GetTriangles(p.sub);
            var nm = p.at.inverse.transpose; bool leaf = KindOf(p.mat) == Kind.Foliage, two = !shadow && !leaf && p.mat.GetFloat("_Cull") == 0;
            Color32 c = p.mat.GetColor("_BaseColor"); bool gaps = p.name.Contains("Platform") && p.mat.name == "Wood" && !shadow;
            c.a = p.mat.name switch { "Rock" => 64, "Grass" => 128, "Wood" => 192, _ => 0 };
            if (p.mat.name == "Cheese") c = new Color32(0xF5, 0xB6, 0x3B, 0);    // the average of T_Cheese: only the small wheel on the finish arch
            for (int side = 0; side < (two ? 2 : 1); side++)                     // two-sided cloth: a flipped copy, so one material can cull
            {
                var map = new Dictionary<int, int>();
                for (int i = 0; i < tri.Length; i++)
                {
                    int o = tri[side == 0 ? i : i - i % 3 + 2 - i % 3];
                    if (!map.TryGetValue(o, out int at))
                    {
                        map[o] = at = V.Count; V.Add(p.at.MultiplyPoint3x4(v[o])); N.Add(nm.MultiplyVector(n[o]).normalized * (side == 0 ? 1 : -1)); U.Add(uv.Length > 0 ? uv[o] : default);
                        if (gaps) { float y = V[at].y; var d = N[at]; float dark = Mathf.Abs(d.z) > .3f && y > -.11f ? Mathf.InverseLerp(-.004f, -.026f, y) : 0; c.r = c.g = c.b = (byte)(255 * (1 - .62f * dark)); }   // shade between planks, painted in
                        if (leaf) c.a = (byte)(255 * Mathf.Clamp01(uv[o].y * p.mat.GetFloat("_Wind") / .12f));
                        C.Add(c);
                    }
                    T.Add(at);
                }
            }
        }
        if (T.Count == 0) return made[name] = null;
        if (blockers != null)
        {
            var open = Open(V, N, T, blockers, 1.8f);
            for (int i = 0; i < open.Length; i++) { Color c = C[i]; float o = Mathf.Lerp(1, open[i], name.EndsWith("_Leaves") ? .28f : .75f); C[i] = new Color(c.r * o, c.g * Mathf.Lerp(o, 1, .06f), c.b * Mathf.Lerp(o, 1, .16f), c.a); }   // a touch cooler, like the shadows
        }
        var m = new Mesh { name = name, indexFormat = V.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
        m.SetVertices(V); m.SetNormals(N); m.SetColors(C); if (parts.Any(p => KindOf(p.mat) != Kind.Foliage) && !shadow) m.SetUVs(0, U);
        m.SetTriangles(T, 0); m.RecalculateBounds(); MeshUtility.Optimize(m); m.UploadMeshData(true);
        AssetDatabase.CreateAsset(m, $"{Dir}{name}.asset"); return made[name] = m;
    }

    static MeshRenderer Draw(Transform parent, string name, Mesh mesh, string material, ShadowCastingMode shadows)
    {
        if (!mesh) return null;
        var go = new GameObject(name); go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = M(material); r.shadowCastingMode = shadows;
        r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off; return r;
    }

    /// Adds an LODGroup to t. LOD0 is the untouched full mesh and casts its own shadow; LOD1 and LOD2 cast a coarse one.
    /// far: how tall on screen (1 = full height) the object is when LOD2 takes over. distant: goes straight to LOD2.
    public static void Lods(Transform t, string name, System.Func<int, List<Part>> parts, float far, bool shadows = true, bool distant = false, float cull = .004f)
    {
        var levels = new List<LOD>();
        for (int lod = 0; lod < 3; lod++)
        {
            int use = distant && lod == 1 ? 2 : lod; var all = parts(use); var rs = new List<Renderer>(); string id = $"{name}_LOD{use}";
            var block = all.Where(p => !p.name.StartsWith("Grass") && KindOf(p.mat) != Kind.Water).ToList();
            var holder = new GameObject("LOD" + lod).transform; holder.SetParent(t, false);
            var cast = shadows && lod == 0 ? ShadowCastingMode.On : ShadowCastingMode.Off;
            bool deck = name.Contains("Platform") && lod == 0;                   // only the full deck keeps its own bump-mapped material
            bool Solid(Part p) => KindOf(p.mat) == Kind.Scenery || KindOf(p.mat) == Kind.Deck && !(deck && p.name.Contains("Platform"));
            rs.Add(Draw(holder, "Solid", Combine(id + "_Solid", all.Where(Solid), false, block), "Scenery", cast));
            rs.Add(Draw(holder, "Leaves", Combine(id + "_Leaves", all.Where(p => KindOf(p.mat) == Kind.Foliage), false, block), "Foliage", cast));
            if (deck) rs.Add(Deck(holder, all.Where(p => KindOf(p.mat) == Kind.Deck && p.name.Contains("Platform")).ToList(), cast));
            if (shadows && lod > 0)                                              // no grass and no undersides worth seeing: the coarsest mesh is enough
                rs.Add(Draw(holder, "Shadow", Combine(name + "_Shadow", parts(2).Where(p => !p.name.StartsWith("Grass") && KindOf(p.mat) != Kind.Water), true), "Foliage", ShadowCastingMode.ShadowsOnly));
            levels.Add(new LOD(new[] { .9f, far, cull }[lod], rs.Where(r => r).ToArray()));
        }
        var g = t.gameObject.AddComponent<LODGroup>();
        g.fadeMode = LODFadeMode.CrossFade; g.animateCrossFading = true;         // dissolve over half a second: no popping
        g.SetLODs(levels.ToArray()); g.RecalculateBounds();
    }

    /// The FBX mesh itself on the bump-mapped Wood material (first slot only).
    static Renderer Deck(Transform holder, List<Part> wood, ShadowCastingMode cast)
    {
        var p = wood.Single(); string id = p.mesh.name + "_Deck";
        if (!made.TryGetValue(id, out var m))
        {
            m = new Mesh { name = id }; m.CombineMeshes(new[] { new CombineInstance { mesh = p.mesh, subMeshIndex = p.sub, transform = p.at } }, true, true);
            MeshUtility.Optimize(m); AssetDatabase.CreateAsset(m, $"{Dir}{id}.asset"); made[id] = m;
        }
        return Draw(holder, "Deck", m, "Wood", cast);
    }

    /// Hero and clouds keep their own materials: LOD0 is what Builder.Model placed, LOD1 the lighter FBX.
    public static void Swap(Transform t, string model, bool shadows, int low = 1)
    {
        var full = t.GetComponentsInChildren<MeshRenderer>().Cast<Renderer>().ToArray();
        var turn = new GameObject("LOD1").transform; turn.SetParent(t, false); turn.localRotation = Quaternion.Euler(0, 90, 0);
        var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Art/{model}{(low > 0 ? "_LOD" + low : "")}.fbx"), turn);
        var rs = go.GetComponentsInChildren<MeshRenderer>().ToList();
        foreach (var r in rs) { r.sharedMaterials = r.sharedMaterials.Select(m => M(m.name)).ToArray(); r.shadowCastingMode = ShadowCastingMode.Off; }
        if (shadows) foreach (var (set, lod) in new[] { (full.Cast<MeshRenderer>(), 0), (rs, low) })
        {
            // The mouse is shaded by the cheese it sits on; the cheese, which turns under it, only by itself.
            var block = Parts(model, lod); if (model == "SM_Mouse") block.AddRange(Parts("SM_Cheese", 0, Matrix4x4.Translate(Vector3.down * .485f)));
            foreach (var r in set)
            {
                var f = r.GetComponent<MeshFilter>(); string id = $"{model}_LOD{lod}_{f.sharedMesh.name}"; var at = t.worldToLocalMatrix * r.transform.localToWorldMatrix; var nm = at.inverse.transpose;
                if (!made.TryGetValue(id, out var m))
                {
                    m = Object.Instantiate(f.sharedMesh);
                    var open = Open(m.vertices.Select(at.MultiplyPoint3x4).ToList(), m.normals.Select(n => nm.MultiplyVector(n).normalized).ToList(), m.triangles, block, model == "SM_Cheese" ? .22f : .3f);
                    if (model == "SM_Mouse") open = open.Select(o => Mathf.Lerp(.55f, 1, o)).ToArray();        // creases, never a dark face
                    else open = open.Select(o => o * o).ToArray();                                               // deep holes
                    m.colors32 = open.Select(o => (Color32)new Color(o, o, o, 1)).ToArray();
                    AssetDatabase.CreateAsset(m, $"{Dir}{id}.asset"); made[id] = m;
                }
                f.sharedMesh = m;
            }
        }
        var light = rs.Cast<Renderer>().ToList();
        if (shadows) light.Add(Draw(t, "Shadow", Combine(model + "_Shadow", Parts(model, 1), true), "Foliage", ShadowCastingMode.ShadowsOnly));
        var g = t.gameObject.AddComponent<LODGroup>(); g.SetLODs(new[] { new LOD(.01f, full), new LOD(.0001f, light.ToArray()) }); g.RecalculateBounds();
    }

    public static MeshRenderer Water(Transform t, string model) => Draw(t, "Water", Combine(model + "_Water", Parts(model, 0).Where(p => p.mat.name == "Water")), "Water", ShadowCastingMode.Off);
}
