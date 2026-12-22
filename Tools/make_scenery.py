"""blender -b --python Tools/make_scenery.py : runs make_art.py, then models the scenery into Art/."""
import sys, pathlib; sys.path.insert(0, str(pathlib.Path(__file__).resolve().parent))
from make_art import *
from make_art import ART, S, M, P, mouse, cheese
from mathutils import noise as mn
import bmesh
for o in list(S.collection.objects):
    if o.type == "MESH": o.hide_render = True
TAU = math.tau
for n, c in {"Grass": (.35, .48, .14), "Dirt": (.30, .17, .09), "Rock": (.45, .38, .36), "Trunk": (.22, .12, .07),
             "Blade1": (.36, .52, .12), "Blade2": (.52, .64, .20), "Leaf1": (.13, .28, .06), "Leaf2": (.24, .42, .09), "Leaf3": (.46, .58, .15),
             "Blossom1": (.62, .22, .30), "Blossom2": (.85, .42, .48), "Blossom3": (.95, .68, .68), "Plaster": (.82, .72, .56), "Roof": (.50, .10, .06),
             "Cloth": (.88, .80, .66), "Glow": (1, .66, .25), "Red": (.70, .07, .05), "Cream": (.92, .80, .58), "Teal": (.06, .38, .42),
             "Yellow": (.95, .62, .08), "Rind": (.72, .55, .27), "RindHole": (.55, .33, .13), "Water": (.45, .72, .85), "Cloud": (1, 1, 1)}.items():
    M[n] = mat(n, c, .8, {"Grass": "T_Grass", "Rock": "T_Rock"}.get(n))

def mesh_obj(name, V, F, mats, idx, uvs=None, normals=None, smooth=True):
    me = bpy.data.meshes.new(name); me.from_pydata([tuple(v) for v in V], [], F)
    for m in mats: me.materials.append(M[m])
    me.polygons.foreach_set("material_index", idx)
    me.polygons.foreach_set("use_smooth", [smooth]*len(F) if isinstance(smooth, bool) else smooth)
    l = me.uv_layers.new()
    if uvs is not None: l.data.foreach_set("uv", np.asarray(uvs, np.float32).ravel())
    if normals is not None: me.normals_split_custom_set_from_vertices([tuple(n) for n in normals])
    o = bpy.data.objects.new(name, me); S.collection.objects.link(o); return o
def export_group(objs, name):
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs: o.select_set(True)
    bpy.ops.export_scene.fbx(filepath=str(ART/f"{name}.fbx"), use_selection=True, object_types={"MESH"}, mesh_smooth_type="OFF", bake_anim=False)
    GROUPS[name] = objs
GROUPS = {}
def cyl(loc, r0, r1, h, m, seg=24, rot=(0, 0, 0)):
    bpy.ops.mesh.primitive_cone_add(vertices=seg, radius1=r0, radius2=r1, depth=h, location=loc, rotation=rot)
    o = bpy.context.object; o.data.materials.append(M[m]); bpy.ops.object.shade_smooth_by_angle(angle=.7); return o
def moved(o, loc, yaw=0, k=1):
    o.data.transform(Matrix.Translation(loc) @ Matrix.Rotation(yaw, 4, "Z") @ Matrix.Scale(k, 4)); return o
def stone_uv(o, c=(0, 0, 0)):
    """T_Rock at its true size (8 m wide, 16 m tall), each face mapped from the side it looks at, so nothing stretches."""
    uvl = o.data.uv_layers.active.data
    for f in o.data.polygons:
        n = [abs(k) for k in f.normal]; a, b = ((1, 2), (0, 2), (0, 1))[n.index(max(n))]
        for l in f.loop_indices:
            d = o.data.vertices[o.data.loops[l].vertex_index].co-Vector(c); uvl[l].uv = (.5+d[a]/8, .66+d[b]/16)
    return o
def rock(loc, r, seed, detail=3):
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=detail, radius=1); o = bpy.context.object
    for v in o.data.vertices:
        n = mn.noise(v.co*1.3+Vector((seed*7.1, 0, 0)))*.5+mn.noise(v.co*3+Vector((0, seed*3.3, 0)))*.15
        v.co = Vector((v.co.x, v.co.y*.85, v.co.z*.7))*(1+n)*r+Vector(loc)
    o.data.materials.append(M["Rock"]); bpy.ops.object.shade_smooth(); return stone_uv(o, loc)

# ---------- leaves and grass: loose triangles with borrowed normals, so they shade softly ----------
class Tris:
    def __init__(s, mats): s.V, s.F, s.N, s.I, s.U, s.mats = [], [], [], [], [], mats
    def add(s, pts, n, m, uv=None):
        i = len(s.V); s.V += pts; s.N += [n]*len(pts); s.F.append(list(range(i, i+len(pts)))); s.I.append(m); s.U += uv or [(0, 0)]*len(pts)
    def obj(s, name): return mesh_obj(name, s.V, s.F, s.mats, s.I, s.U, s.N)
    def thin(s, keep, grow, flowers=0):
        """Fewer, bigger leaves and blades covering the same area. Lower keeps are subsets of higher ones, so nothing jumps between LODs."""
        o = Tris(s.mats); petal = 0; order = random.Random(5).sample(range(1000), 1000)
        for i, f in enumerate(s.F):
            p = [Vector(s.V[k]) for k in f]; blade = len(f) == 3; g = grow
            if s.I[i] > 1 and "Blade1" in s.mats:                                # flower: five petals live or die together
                petal += 1
                if not flowers or ((petal-1)//5) % flowers: continue
                g = 1
            elif order[i % 1000] >= keep*1000: continue
            c = (p[0]+p[1])/2 if blade else sum(p, Vector())/len(p)              # blades widen from the root, leaves from the middle
            o.add([c+Vector(((q-c).x*g, (q-c).y*g, (q-c).z*(1 if blade else g))) for q in p], s.N[f[0]], s.I[i], [s.U[k] for k in f])
        return o
def simplify(objs, ratio, name):
    """One joined copy of objs, collapsed to ratio of its triangles."""
    out = []
    for o in objs: c = o.copy(); c.data = o.data.copy(); S.collection.objects.link(c); c.hide_set(False); out.append(c)
    o = join(out, name); d = o.modifiers.new("d", "DECIMATE"); d.ratio = ratio; apply_mods(o); return o
def fix_normals(o):
    """Smooth normals, except where a tight fold would make one point away from its own face."""
    me = o.data; vn = [Vector(v.vector) for v in me.vertex_normals]; ln = []
    for f in me.polygons:
        for l in f.loop_indices:
            n = vn[me.loops[l].vertex_index].copy(); d = n.dot(f.normal)
            ln.append((n+f.normal*(.35-d)).normalized() if d < .35 else n)
    me.normals_split_custom_set([tuple(n) for n in ln]); return o
def tree(loc, h, leaves, solids, blossom):
    loc = Vector(loc); lean = Vector((random.uniform(-.12, .12), random.uniform(-.12, .12), 1))*h
    top = loc+lean*.62; bend = Vector((random.uniform(-.2, .2), random.uniform(-.2, .2), 0))
    solids.append(tube([loc-Vector((0, 0, .3)), loc+lean*.2+bend, loc+lean*.42, top], .085*h/1.6, .035*h/1.6, "Trunk"))
    blobs = [(top+Vector((0, 0, .16*h)), .24*h)]
    for k in range(6):
        a = k*TAU/6+random.uniform(-.4, .4); d = random.uniform(.17, .27)*h
        c = top+Vector((math.cos(a)*d, math.sin(a)*d, random.uniform(-.06, .12)*h)); blobs.append((c, random.uniform(.13, .19)*h))
        solids.append(tube([loc+lean*.45, (loc+lean*.55+c)/2, c], .03*h/1.6, .012*h/1.6, "Trunk"))
    base = 3 if blossom else 0; lo = min(c.z-r for c, r in blobs); hi = max(c.z+r for c, r in blobs)
    for c, r in blobs:
        for _ in range(int(230*(r/.6)**1.5)+90):
            n = Vector((random.gauss(0, 1), random.gauss(0, 1), random.gauss(.15, 1))).normalized()
            p = c+n*r*random.uniform(.72, 1.06); s = random.uniform(.10, .17)*(h/4)**.5
            t = n.cross(Vector((random.gauss(0, 1), random.gauss(0, 1), random.gauss(0, 1)))).normalized(); b = (n.cross(t)+n*random.uniform(-.5, .5)).normalized()
            q = (p.z-lo)/(hi-lo)+random.uniform(-.25, .25)
            leaves.add([p-t*s*1.4, p-b*s*.75, p+t*s*1.4, p+b*s*.75], (n*.8+Vector((0, 0, .35))).normalized(), base+(0 if q < .38 else 1 if q < .72 else 2), [(0, 1)]*4)

# ---------- floating island ----------
def island(name, R, depth, seed, hill, trees=(), clear=0, grass=2600, flowers=70, rocks=7, waterfall=None, extra=lambda h: []):
    random.seed(seed); off = Vector((seed*11.3, seed*5.7, 0))
    def rim(a): return R*(1+.30*mn.noise(Vector((math.cos(a), math.sin(a), 0))*1.4+off)+.07*mn.noise(Vector((math.cos(a), math.sin(a), 0))*5+off))
    def height(x, y):
        d = min(1, math.hypot(x, y)/rim(math.atan2(y, x)))
        return (hill*(.5+mn.noise(Vector((x, y, 0))*.16+off))*(1-d*d)-.55*d**6)
    seg, nt, nb = 96, 16, 13; V = [(0, 0, height(0, 0))]
    ring = lambda k: 1+(k-1)*seg
    for k in range(1, nt+1):
        for j in range(seg):
            a = j*TAU/seg; r = rim(a)*(k/nt)**.85; x, y = r*math.cos(a), r*math.sin(a); V.append((x, y, height(x, y)))
    for k in range(1, nb+1):
        t = k/nb
        for j in range(seg):
            a = j*TAU/seg; q = Vector((math.cos(a), math.sin(a), 0))
            r = rim(a)*max(.02, (1-t)**.75)*(1+.36*mn.noise(q*2.2+Vector((0, 0, t*2.5))+off)+.16*mn.noise(q*6+Vector((0, 0, t*7))+off))
            if k == 1: r = rim(a)*.97
            V.append((r*math.cos(a), r*math.sin(a), -.55-(.45 if k == 1 else .45+depth*(t-1/nb)*(1+.45*(1-t)*mn.noise(q*1.8+off)))))
    # Stone: v follows the real distance down the cliff (rim .97, foot .05), so slopes and overhangs keep their proportions.
    P = np.array(V); cliff = np.stack([P[ring(k):ring(k)+seg] for k in range(nt+1, nt+nb+1)])
    down = np.vstack([np.zeros(seg), np.cumsum(np.linalg.norm(np.diff(cliff, axis=0), axis=2), 0)]); v_ = .97-.92*down/down[-1]
    girth = np.linalg.norm(np.roll(cliff, -1, 1)-cliff, axis=2).sum(1); wraps = [max(1, round(girth[0]/8))]
    for k in range(1, nb-1):                               # fewer repeats as the island narrows, changed only when it would show
        want = max(1, (girth[k]+girth[k+1])/16); wraps.append(max(1, round(want)) if wraps[-1]/want > 1.45 else wraps[-1])
    def ground(name, step, rings):                         # every step-th spoke and only these rings, on the very same surface
        F, I, U = [], [], []; js = range(0, seg, step)
        def face(f, m, uvs=None): F.append(f); I.append(m); U.extend(uvs or [(V[i][0]/4, V[i][1]/4) for i in f])
        for j in js: face([0, ring(rings[0])+j, ring(rings[0])+(j+step) % seg], 0)
        for k, k2 in zip(rings, rings[1:]):
            a, b, c = ring(k), ring(k2), k-nt-1
            for j in js:
                jj = (j+step) % seg
                face([a+j, b+j, b+jj, a+jj], 0 if k < nt else 1 if k == nt else 2,
                     [(u/seg*wraps[c], v_[r, u % seg]) for u, r in ((j, c), (j, k2-nt-1), (j+step, k2-nt-1), (j+step, c))] if c >= 0 else None)
        last = ring(nt+nb); face([last+j for j in js], 2, [(V[last+j][0]/8, .05+V[last+j][1]/16) for j in js])
        used = sorted({i for f in F for i in f}); at = {i: n for n, i in enumerate(used)}
        return fix_normals(mesh_obj(name, [V[i] for i in used], [[at[i] for i in f] for f in F], ["Grass", "Dirt", "Rock"], I, U))
    grounds = [ground("Ground", 1, list(range(1, nt+nb+1))), ground("Ground", 2, [2, 5, 8, 11, 14, 16, 17, 19, 21, 23, 25, 27, 29]), ground("Ground", 2, [4, 9, 13, 16, 17, 19, 21, 23, 25, 27, 29])]
    leaves, blades, solids = Tris(["Leaf1", "Leaf2", "Leaf3", "Blossom1", "Blossom2", "Blossom3"]), Tris(["Blade1", "Blade2", "Cream", "Red", "Yellow"]), []
    def spot(lo, hi):
        a = random.uniform(0, TAU); r = rim(a)*math.sqrt(random.uniform(lo*lo, hi*hi)); return r*math.cos(a), r*math.sin(a)
    for x, y, h, blossom in trees: tree((x, y, height(x, y)), h, leaves, solids, blossom)
    lo = clear/R
    for _ in range(grass*2):
        x, y = spot(lo, .99)
        if mn.noise(Vector((x, y, 3))*.7+off) < random.uniform(-.5, .25): continue
        z = height(x, y); a = random.uniform(0, TAU); w = random.uniform(.035, .07); g = random.uniform(.16, .46); c, s = math.cos(a)*w, math.sin(a)*w
        tip = (x+random.uniform(-.12, .12), y+random.uniform(-.12, .12), z+g)
        blades.add([(x-c, y-s, z-.03), (x+c, y+s, z-.03), tip], (0, 0, 1), random.random() < .45, [(0, 0), (0, 0), (0, 1)])
    for _ in range(flowers):
        x, y = spot(lo, .93); z = height(x, y)+random.uniform(.18, .34); r = random.uniform(.05, .085); m = random.choice((2, 2, 3, 4)); a0 = random.uniform(0, TAU)
        for k in range(5):
            a = a0+k*TAU/5
            blades.add([(x, y, z), (x+r*math.cos(a-.5), y+r*math.sin(a-.5), z+.02), (x+r*1.3*math.cos(a), y+r*1.3*math.sin(a), z+.03), (x+r*math.cos(a+.5), y+r*math.sin(a+.5), z+.02)], (0, 0, 1), m, [(0, .7)]*4)
    stones = []
    for k in range(rocks):
        x, y = spot(max(lo, .55), .92); stones.append(((x, y, height(x, y)), random.uniform(.25, .8), seed*10+k))
    for k in range(4):                                     # loose boulders hanging in the air below
        a = random.uniform(0, TAU); stones.append(((math.cos(a)*R*1.12, math.sin(a)*R*1.12, -random.uniform(2, depth*.7)), random.uniform(.4, 1.1), seed*20+k))
    objs = [grounds[0], blades.obj("Grass")]
    if leaves.V: objs.append(leaves.obj("Leaves"))
    water = []
    if waterfall is not None:
        a = waterfall; r = rim(a); d = Vector((math.cos(a), math.sin(a), 0)); side = Vector((-d.y, d.x, 0))
        pts = [(r*.45, height(d.x*r*.45, d.y*r*.45)+.05), (r*.75, height(d.x*r*.75, d.y*r*.75)+.07), (r*.95, height(d.x*r*.95, d.y*r*.95)+.10), (r+.35, -.55), (r+.75, -1.6), (r+1.0, -4), (r+1.15, -8), (r+1.25, -13), (r+1.3, -19)]
        VV, FF, UU, dist = [], [], [], 0
        for i, (rr, z) in enumerate(pts):
            if i: dist += math.hypot(rr-pts[i-1][0], z-pts[i-1][1])
            w = 1.0+.05*max(0, i-3)
            for k in range(5): VV.append(d*rr+side*(k/2-1)*w+Vector((0, 0, z))+d*(.15*(1-(k/2-1)**2) if i > 2 else 0)); UU.append((k/4, dist))
        for i in range(len(pts)-1):
            for k in range(4): FF.append([i*5+k, i*5+k+1, (i+1)*5+k+1, (i+1)*5+k])
        water.append(mesh_obj("Water", VV, FF, ["Water"], [0]*len(FF), [UU[i] for f in FF for i in f]))
    objs += water; solids += extra(height)
    if extra is mill_tower:                                # marks where Unity mounts the turning sails
        hub = ball((2.1, 0, 5.1+height(0, 0)), .12, "Iron", seg=8); hub.name = hub.data.name = "Hub"; objs.append(hub)
    for lod, detail, ratio, leaf, blade, flowers in ((1, 2, .35, (.5, 1.32), (.8, 1.2), 1), (2, 1, .12, (.24, 1.85), (.35, 1.9), 0)):
        low = [grounds[lod], blades.thin(*blade, flowers).obj("Grass"), join(([simplify(solids, ratio, "p")] if solids else [])+[rock(*s, detail if s[0][2] > -1.5 else 2) for s in stones], "Props")]
        if leaves.V: low.append(leaves.thin(*leaf).obj("Leaves"))
        export_group(low, f"{name}_LOD{lod}")
    objs.append(join(solids+[rock(*s) for s in stones], "Props")); export_group(objs, name); return objs

# ---------- buildings ----------
def cheese_house(h):
    a = .62; R = 4.2; H = 2.9; seg = 14                    # a wedge lying flat, point towards +X
    prof = [(R*.62, 0)]+[(R*.62-R*math.cos(t), R*math.sin(t)) for t in np.linspace(-a, a, seg)]
    V = [(x, y, z) for z in (-.3, H) for x, y in prof]; n = len(prof)
    F = [list(range(n))[::-1], list(range(n, 2*n))]+[[i, (i+1) % n, n+(i+1) % n, n+i] for i in range(n)]
    w = mesh_obj("w", V, F, ["Rind"], [0]*len(F), smooth=False)
    active(w); bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.mesh.select_all(action="SELECT"); bpy.ops.mesh.normals_make_consistent(inside=False); bpy.ops.object.mode_set(mode="OBJECT")
    b = w.modifiers.new("b", "BEVEL"); b.width = .12; b.segments = 4; apply_mods(w)
    sy = lambda x: (R*.62-x)*math.tan(a)                   # half width of the wedge at x
    holes = [ball((x, s*(sy(x)+.10), z), r, "RindHole", seg=20) for x, s, z, r in ((1.3, 1, 2.2, .30), (.1, 1, .7, .38), (-1.0, 1, 2.3, .25), (1.2, -1, .8, .3), (-.3, -1, 2.3, .34), (-1.2, -1, .6, .22))]
    holes += [ball((R*.62-R*math.cos(t), R*math.sin(t), z), r, "RindHole", seg=20) for t, z, r in ((-.27, 1.95, .42), (.16, .95, .34), (.36, 2.2, .24))]   # the back
    holes += [ball((x, y, H+.08), r, "RindHole", seg=20) for x, y, r in ((.9, .1, .3), (-.4, .8, .4), (-.8, -.7, .28))]
    c = join(holes, "c"); m = w.modifiers.new("h", "BOOLEAN"); m.object = c; m.operation = "DIFFERENCE"; m.solver = "EXACT"; m.material_mode = "TRANSFER"; apply_mods(w); bpy.data.objects.remove(c)
    active(w); bpy.ops.object.shade_smooth_by_angle(angle=.6); uv(w)
    parts = [w]
    for s in (-1, 1):                                      # both long walls get a door or windows
        ang = math.atan2(-math.tan(a)*s, 1)
        def on_wall(o, x): o.data.transform(Matrix.Translation((x, s*sy(x), 0)) @ Matrix.Rotation(ang, 4, "Z")); return o
        if s > 0: parts += [on_wall(box_mesh("d", [(-.5, .5, -.1, .1, 0, 1.6), (-.6, -.5, -.14, .14, 0, 1.7), (.5, .6, -.14, .14, 0, 1.7), (-.66, .66, -.16, .16, 1.7, 1.84), (.3, .38, -.16, .16, .8, .88, "Iron")]), .55)]
        for x, z in (((-1.05, 1.3),) if s > 0 else ((-.6, 1.3), (.75, 1.5))):
            parts.append(on_wall(box_mesh("g", [(-.32, .32, -.07, .07, z-.32, z+.32, "Glow"), (-.40, -.32, -.12, .12, z-.4, z+.4), (.32, .40, -.12, .12, z-.4, z+.4), (-.44, .44, -.14, .14, z+.32, z+.42), (-.44, .44, -.16, .16, z-.44, z-.32), (-.025, .025, -.1, .1, z-.32, z+.32)]), x))
    parts += [stone_uv(cyl((-1.0, .2, H+.6), .34, .28, 1.4, "Rock")), cyl((-1.0, .2, H+1.4), .55, .05, .5, "Roof")]
    house = join(parts, "House"); return [moved(house, (0, 0, h(0, 0)+.05))]
def mill_tower(h):
    parts = [cyl((0, 0, 2.8), 1.9, 1.25, 6, "Plaster", 32), stone_uv(cyl((0, 0, .1), 2.1, 2.0, 1.0, "Rock", 32)), cyl((0, 0, 6.6), 1.65, .06, 1.9, "Roof", 32),
             cyl((0, 0, 5.72), 1.42, 1.42, .16, "Wood", 32), cyl((0, 0, 3.0), 1.66, 1.64, .14, "Wood", 32), cyl((1.55, 0, 5.1), .16, .16, 1.0, "Wood", 16, (0, math.pi/2, 0))]
    parts.append(moved(box_mesh("d", [(-.1, .12, -.5, .5, .4, 2.0), (-.1, .18, -.62, -.5, .4, 2.1), (-.1, .18, .5, .62, .4, 2.1), (-.1, .2, -.68, .68, 2.1, 2.25)]), (1.72, 0, 0)))
    for ang, z, r in ((0, 3.7, 1.60), (2.0, 2.2, 1.78), (-1.9, 4.2, 1.52), (1.1, 4.4, 1.5)):
        parts.append(moved(box_mesh("g", [(-.1, .05, -.26, .26, -.34, .34, "Glow"), (-.1, .12, -.34, -.26, -.42, .42), (-.1, .12, .26, .34, -.42, .42), (-.1, .14, -.38, .38, .34, .44), (-.1, .16, -.38, .38, -.46, -.34)]), (math.cos(ang)*r, math.sin(ang)*r, z), ang))
    return [moved(join(parts, "Mill"), (0, 0, h(0, 0)))]
T = lambda *t: [(x, y, h, bool(b)) for x, y, h, b in t]
island("SM_IsleBase", 7.2, 10, 3, .5, clear=3.2, grass=3000, flowers=90, rocks=8)
island("SM_IsleGrove", 7.5, 11, 5, 1.6, T((-2.5, 1.5, 5.2, 0), (1.8, 2.6, 4.0, 1), (2.6, -2.2, 4.8, 0), (-1.2, -3.0, 3.6, 1), (.2, .2, 6.0, 0)), grass=3000)
island("SM_IsleHouse", 9, 13, 8, 1.0, T((-5, 3.4, 4.8, 0), (-4.6, -3.6, 4.0, 1), (4.8, 4.2, 4.4, 1), (4.6, -4.6, 5.0, 0)), clear=3.6, grass=3800, flowers=140, waterfall=2.2, extra=cheese_house)
mill = island("SM_IsleMill", 10, 15, 12, 1.6, T((-5, 4.5, 5.4, 0), (-6, -2.5, 4.6, 0), (3.5, -6, 4.2, 1), (4.5, 5.6, 3.8, 1), (-1.5, 6.6, 4.8, 0)), clear=2.6, grass=4200, flowers=160, waterfall=-.9, extra=mill_tower)

sail = []
for k in range(4):
    bx = [(-.05, .05, -.06, .06, 0, 4.0)]+[(-.03, .03, .06, .95, z, z+.05) for z in np.arange(.8, 4, .45)]+[(-.03, .03, .92, .98, .8, 4.0), (.03, .045, .10, .92, .85, 3.9, "Cloth")]
    o = box_mesh("s", bx, .005); o.data.transform(Matrix.Rotation(k*TAU/4, 4, "X")); sail.append(o)
sail.append(ball((.05, 0, 0), .24, "Iron")); export_group([join(sail, "SM_Sails")], "SM_Sails")

# ---------- balloon ----------
bpy.ops.mesh.primitive_uv_sphere_add(segments=48, ring_count=28, radius=2.6, location=(0, 0, 0)); b = bpy.context.object
for v in b.data.vertices:
    z = v.co.z/2.6
    if z < 0: k = 1-.62*(-z)**1.6; v.co.x *= k; v.co.y *= k; v.co.z *= 1.28
for m in ("Red", "Cream", "Teal", "Yellow"): b.data.materials.append(M[m])
for f in b.data.polygons:
    c = f.center; g = int((math.atan2(c.y, c.x)/TAU+1)*12) % 12; f.material_index = 3 if abs(c.z+.3) < .32 else (0, 1, 2, 1)[g % 4]
bpy.ops.object.shade_smooth(); bpy.ops.object.transform_apply(location=True)
parts = [b, moved(box_mesh("k", [(-.55, .55, -.55, .55, -5.4, -5.3), (-.6, -.5, -.6, .6, -5.4, -4.6), (.5, .6, -.6, .6, -5.4, -4.6), (-.6, .6, -.6, -.5, -5.4, -4.6), (-.6, .6, .5, .6, -5.4, -4.6), (-.15, .15, -.15, .15, -4.3, -4.0, "Glow")]), (0, 0, 0))]
for sx in (-1, 1):
    for sy_ in (-1, 1): parts.append(tube([(sx*.55, sy_*.55, -4.6), (sx*.62, sy_*.62, -3.6), (sx*.72, sy_*.72, -2.9)], .025, .025, "Trunk"))
export_group([join(parts, "SM_Balloon")], "SM_Balloon")

# ---------- lantern, bunting, finish arch (stand beside a deck; origin at deck height) ----------
export_group([join([box_mesh("l", [(-.07, .07, -.07, .07, -.4, 1.9), (-.04, .04, -.05, .55, 1.72, 1.80), (-.15, .15, .30, .60, 1.12, 1.16, "Iron"), (-.15, .15, .30, .60, 1.50, 1.55, "Iron"), (-.11, .11, .34, .56, 1.16, 1.50, "Glow"), (-.015, .015, .435, .465, 1.55, 1.74, "Iron")])], "SM_Lantern")], "SM_Lantern")
def bunting(W):
    w = W/200+.2; parts = [box_mesh("p", [(-.09, .09, y-.09, y+.09, -.4, 6.3) for y in (-w, w)])]+[ball((0, y, 6.4), .18, "Yellow", seg=16) for y in (-w, w)]
    pos = lambda t: Vector((0, -w+2*w*t, 6.15-.5*(1-(2*t-1)**2)))
    parts.append(tube([pos(t) for t in np.linspace(0, 1, 9)], .018, .018, "Trunk")); n = round(2*w/.55); fl = Tris(["Red", "Cream", "Teal", "Yellow"])
    for i in range(n):
        a, b = pos((i+.12)/n), pos((i+.88)/n); fl.add([a, b, (a+b)/2+Vector((.05, 0, -.46))], (-1, 0, 0), i % 4)
    o = fl.obj("f"); export_group([join(parts, "Posts"), o], f"SM_Bunting_{W}")
for W in sorted({p["W"] for p in P if p["tag"] == "Checkpoint"}): bunting(W)
g = [box_mesh("g", [(-.22, .22, s*3.6-.22, s*3.6+.22, -.4, 4.4) for s in (-1, 1)]+[(-.2, .2, -4.3, 4.3, 4.4, 4.75), (-.13, .13, -3.4, 3.4, 3.05, 3.2)]
              +[(-.06, .06, -3.3, 3.3, 3.25, 4.35, "Scarf")]+[(-.075, .075, -3.3+i*.275, -3.3+(i+1)*.275, 3.25+.14*(i % 2), 3.39+.14*(i % 2), "Cream") for i in range(24)], .015)]
for s in (-1, 1):
    k = cheese.copy(); k.data = cheese.data.copy(); S.collection.objects.link(k); k.data.transform(Matrix.Translation((0, s*3.6, 5.45)) @ Matrix.Rotation(math.pi/2, 4, "Z") @ Matrix.Scale(1.4, 4)); k.location = (0, 0, 0); g.append(k)
c = bpy.data.curves.new("t", "FONT"); c.body = "FINISH"; c.size = .95; c.extrude = .02; c.align_x = "CENTER"; c.align_y = "CENTER"; c.space_character = 1.15
t = bpy.data.objects.new("t", c); S.collection.objects.link(t); active(t); bpy.ops.object.convert(target="MESH"); t = bpy.context.object
t.data.materials.clear(); t.data.materials.append(M["Cream"]); t.data.transform(Matrix.Translation((-.075, 0, 3.93)) @ Matrix(((0, 0, -1, 0), (-1, 0, 0, 0), (0, 1, 0, 0), (0, 0, 0, 1)))); g.append(t)
for o in g: o.hide_render = False; o.hide_set(False)
export_group([join(g, "SM_Finish")], "SM_Finish")

# ---------- clouds ----------
for i in range(3):
    random.seed(40+i); n = 9+i*2
    bs = [ball(((k-(n-1)/2)*1.5, random.uniform(-1.3, 1.3), random.uniform(0, 1.0)*(1-abs(k-(n-1)/2)/n*1.6)), (r := random.uniform(1.3, 2.3)*(1-abs(k-(n-1)/2)/n*1.1), r, r*.85), "Cloud", seg=16) for k in range(n)]
    c = join(bs, f"SM_Cloud{i}"); r = c.modifiers.new("r", "REMESH"); r.mode = "VOXEL"; r.voxel_size = .22; r.use_smooth_shade = True
    s = c.modifiers.new("s", "SMOOTH"); s.iterations = 6; apply_mods(c); export_group([c], c.name)

# ---------- lighter copies of everything else ----------
GROUPS["SM_Mouse"], GROUPS["SM_Cheese"] = [mouse], [cheese]
for o in (mouse, cheese): o.matrix_world = Matrix()        # make_art posed them for its preview pictures
for name, (r1, r2) in {"SM_Mouse": (.4, .12), "SM_Cheese": (.45, .15), "SM_Finish": (.3, .1), "SM_Balloon": (.35, .1), "SM_Sails": (.35, .12), "SM_Lantern": (.6, .25),
                       **{n: (.35, .12) for n in GROUPS if "Bunting" in n}, **{f"SM_Cloud{i}": (.2, .08) for i in range(3)}}.items():
    flags = [o for o in GROUPS[name] if o.name[0] == "f"]                      # single triangles already
    for lod, k in ((1, r1), (2, r2)):
        export_group([simplify([o for o in GROUPS[name] if o not in flags], k, "m")]+[simplify([o], 1, "f") for o in flags], f"{name}_LOD{lod}")
print("SCENERY TRIS", {n: sum(len(f.vertices)-2 for o in os for f in o.data.polygons) for n, os in GROUPS.items()})
# ---------- line-up preview ----------
x = 0
for name, y, z in (("SM_IsleGrove", 0, 0), ("SM_IsleHouse", 21, 0), ("SM_IsleMill", 44, 0), ("SM_IsleBase", -18, 0), ("SM_Balloon", 10, 11), ("SM_Finish", 62, 0), ("SM_Bunting_900", 74, 0), ("SM_Lantern", 81, 0), ("SM_Cloud1", 30, 13)):
    for o in GROUPS[name]: o.location = (0, -y, z); o.hide_render = False; o.hide_set(False)
for o in S.collection.objects:
    if o.type == "MESH" and not any(o in GROUPS[n] for n in ("SM_IsleGrove", "SM_IsleHouse", "SM_IsleMill", "SM_IsleBase", "SM_Balloon", "SM_Finish", "SM_Bunting_900", "SM_Lantern", "SM_Cloud1")): o.hide_render = True
sun.rotation_euler = (.9, 0, -.9)
shot("scenery", (-62, -31, 13), (0, -31, 0), 34, (1600, 640))
shot("house", (17, -36, 6), (0, -21, 1), 40, (900, 700))
shot("mill", (19, -36, 7), (0, -44, 2), 34, (900, 700))
bpy.ops.wm.save_as_mainfile(filepath=str(ART/"scenery.blend"))
