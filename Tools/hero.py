"""The hero: a rigged mouse and its cheese wheel, one painted texture each. Imported by make_art.py, or alone:
blender -b --python Tools/hero.py
Soft shapes are distance fields: blended, meshed, then every vertex is pulled back onto the exact surface.
The mouse faces +X with its seat at the origin; the wheel turns about Y, radius .5 m, .42 m wide (the game's own numbers)."""
import bpy, math, random, pathlib
import numpy as np, openvdb
from mathutils import Vector
ART = pathlib.Path(__file__).resolve().parent.parent/"Art"
if __name__ == "__main__": bpy.ops.wm.read_factory_settings(use_empty=True)
TAU = math.tau; A = np.array
dice = random.Random(11); rng = np.random.default_rng(11)            # own dice: the platforms and islands never notice

# ---------- distance fields (P is n x 3) ----------
def ell(P, c, r):
    q = P-A(c); r = A(r); a = np.linalg.norm(q/r, axis=1); b = np.linalg.norm(q/r**2, axis=1); return a*(a-1)/np.maximum(b, 1e-9)
def cone(P, a, b, ra, rb):
    a, b = A(a), A(b); d = b-a; t = np.clip((P-a)@d/(d@d), 0, 1); return np.linalg.norm(P-a-t[:, None]*d, axis=1)-(ra+(rb-ra)*t)
def smin(a, b, k): h = np.maximum(k-np.abs(a-b), 0)/k; return np.minimum(a, b)-h*h*k/4
def smax(a, b, k): return -smin(-a, -b, k)
def blend(k, *ds):
    o = ds[0]
    for d in ds[1:]: o = smin(o, d, k)
    return o
LAT = rng.random((32, 32, 32))
def noise(P, f):
    """Smooth 3D noise, 0..1; f cells per metre (a number, or one per axis)."""
    q = P*A(f)+100; i = np.floor(q).astype(int); u = q-i; u = u*u*(3-2*u); o = 0
    for x in (0, 1):
        for y in (0, 1):
            for z in (0, 1): o = o+LAT[(i[:, 0]+x) % 32, (i[:, 1]+y) % 32, (i[:, 2]+z) % 32]*np.where(x, u[:, 0], 1-u[:, 0])*np.where(y, u[:, 1], 1-u[:, 1])*np.where(z, u[:, 2], 1-u[:, 2])
    return o
def grad(f, P, e=.0015):
    g = np.stack([f(P+d)-f(P-d) for d in np.eye(3)*e], 1); return g/np.maximum(np.linalg.norm(g, axis=1, keepdims=True), 1e-9)

# ---------- meshes ----------
def active(o):
    bpy.ops.object.select_all(action="DESELECT"); o.select_set(True); bpy.context.view_layer.objects.active = o
def coords(me): v = np.empty(len(me.vertices)*3, np.float32); me.vertices.foreach_get("co", v); return v.reshape(-1, 3).astype(float)
def obj(V, F, part, bone=None, N=None):
    me = bpy.data.meshes.new(part); me.from_pydata([tuple(v) for v in V], [], F); me.update()
    o = bpy.data.objects.new(part, me); bpy.context.scene.collection.objects.link(o); tag(o, part, N)
    if bone: o.vertex_groups.new(name=bone).add(range(len(V)), 1, "REPLACE")
    return o
PARTS = []
def tag(o, part, N=None):
    me = o.data; me.polygons.foreach_set("use_smooth", [True]*len(me.polygons))
    if part not in PARTS: PARTS.append(part)
    me.attributes.new("part", "INT", "FACE").data.foreach_set("value", [PARTS.index(part)]*len(me.polygons))
    if N is None: N = A([v.normal[:] for v in me.vertices])
    me.attributes.new("nrm", "FLOAT_VECTOR", "POINT").data.foreach_set("vector", np.asarray(N, np.float32).ravel())
def sculpt(f, lo, hi, h, part, bone=None, quads=0, tris=0):
    """Mesh of f = 0. quads: even quad flow, for things that bend. tris: collapsed where flat, for things that do not."""
    for shift in range(12):                                               # a grid can pinch the skin where it grazes a crease: nudge it until every edge has two faces
        start = A(lo, float)-shift*h*A((.13, .29, .41)); ax = [np.arange(a, b+h, h) for a, b in zip(start, hi)]; G = np.stack(np.meshgrid(*ax, indexing="ij"), -1)
        g = openvdb.FloatGrid(1.0); g.copyFromArray(np.concatenate([f(p) for p in np.array_split(G.reshape(-1, 3), 40)]).reshape(G.shape[:3]).astype(np.float32)); V, Q = g.convertToQuads(0)
        E = np.sort(np.concatenate([Q[:, [i, (i+1) % 4]] for i in range(4)]).astype(np.int64), 1); _, uses = np.unique(E[:, 0]*len(V)+E[:, 1], return_counts=True)
        if (uses == 2).all(): break
    else: raise Exception(f"{part}: no closed skin")
    o = obj(V*h+start, [tuple(int(i) for i in q[::-1]) for q in Q], part); active(o)
    if quads:
        m = o.modifiers.new("s", "SMOOTH"); m.iterations = 3; bpy.ops.object.modifier_apply(modifier="s")      # quad flow refuses edges of no length
        bpy.ops.object.quadriflow_remesh(mode="FACES", target_faces=quads, seed=1)
        assert len(o.data.polygons) < quads*1.6, f"{part}: quad flow failed, {len(Q)} -> {len(o.data.polygons)}"
    else:
        m = o.modifiers.new("d", "DECIMATE"); m.ratio = tris/(2*len(Q)); bpy.ops.object.modifier_apply(modifier="d")
    for n in ("part", "nrm"):
        if n in o.data.attributes: o.data.attributes.remove(o.data.attributes[n])
    P = coords(o.data)
    for _ in range(4): P -= np.clip(f(P), -.01, .01)[:, None]*grad(f, P)*.9
    o.data.vertices.foreach_set("co", P.astype(np.float32).ravel()); o.data.update(); N = grad(f, P)
    if np.mean([N[p.vertices[0]]@A(p.normal[:]) for p in o.data.polygons]) < 0: o.data.flip_normals()
    tag(o, part, N)
    if bone: o.vertex_groups.new(name=bone).add(range(len(P)), 1, "REPLACE")
    return o
def spline(pts, n):
    p = A(pts, float); p = np.vstack([2*p[0]-p[1], p, 2*p[-1]-p[-2]]); o = []
    for t in np.linspace(0, len(pts)-1, n):
        i = min(int(t), len(pts)-2); u = t-i; a, b, c, d = p[i:i+4]; o.append(.5*(2*b+(c-a)*u+(2*a-5*b+4*c-d)*u*u+(3*b-a-3*c+d)*u**3))
    return A(o)
def sweep(C, ring, part, bone=None, up=(0, 0, 1)):
    """ring(s, n) -> points across the path (side, up) at s = 0..1 along the centre line C."""
    n = len(C); T = np.gradient(C, axis=0); T /= np.linalg.norm(T, axis=1, keepdims=True); V, F = [], []; k = 0
    for i in range(n):
        side = np.cross(up, T[i]); side /= np.linalg.norm(side); u = np.cross(T[i], side); R = ring(i/(n-1)); k = len(R)
        V += [C[i]+side*a+u*b for a, b in R]
    for i in range(n-1): F += [(i*k+j, i*k+(j+1) % k, (i+1)*k+(j+1) % k, (i+1)*k+j) for j in range(k)]
    for e, row in ((0, range(k-1, -1, -1)), (n-1, range(k))): V.append(C[e]); F += [(len(V)-1, e*k+list(row)[j], e*k+list(row)[(j+1) % k]) for j in range(k)]
    return obj(V, F, part, bone)
def circle(r, k): return [(r*math.cos(j*TAU/k), r*math.sin(j*TAU/k)) for j in range(k)]
def dome(c, r, part, bone, seg=14, rings=9, keep=None, turn=0, tilt=0):
    """Ellipsoid with its pole towards +X; keep(local unit point) trims it to a shell."""
    V = [(math.cos(a), math.sin(a)*math.cos(b), math.sin(a)*math.sin(b)) for a in np.linspace(0, math.pi, rings+1)[1:-1] for b in np.arange(seg)*TAU/seg]+[(1, 0, 0), (-1, 0, 0)]
    m = rings-1; F = [(i*seg+j, (i+1)*seg+j, (i+1)*seg+(j+1) % seg, i*seg+(j+1) % seg) for i in range(m-1) for j in range(seg)]
    F += [(len(V)-2, j, (j+1) % seg) for j in range(seg)]+[(len(V)-1, (m-1)*seg+(j+1) % seg, (m-1)*seg+j) for j in range(seg)]
    if keep: F = [f for f in F if keep(np.mean([V[i] for i in f], 0))]
    use = sorted({i for f in F for i in f}); at = {v: i for i, v in enumerate(use)}; U = A([V[i] for i in use]); ca, sa, ct, st = math.cos(turn), math.sin(turn), math.cos(tilt), math.sin(tilt)
    P = U*A(r); P = np.stack([P[:, 0]*ct-P[:, 2]*st, P[:, 1], P[:, 0]*st+P[:, 2]*ct], 1); P = np.stack([P[:, 0]*ca-P[:, 1]*sa, P[:, 0]*sa+P[:, 1]*ca, P[:, 2]], 1)
    return obj(P+A(c), [tuple(at[i] for i in f) for f in F], part, bone)
def merge(objs, name):
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs: o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    if len(objs) > 1: bpy.ops.object.join()
    o = bpy.context.object; o.name = o.data.name = name; return o
def unwrap(o, margin):
    active(o); bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.smart_project(angle_limit=1.15, island_margin=margin, area_weight=.3); bpy.ops.uv.select_all(action="SELECT")
    bpy.ops.uv.average_islands_scale(); bpy.ops.uv.pack_islands(margin=margin, rotate=True); bpy.ops.object.mode_set(mode="OBJECT")
def finish(o):
    n = np.empty(len(o.data.vertices)*3, np.float32); o.data.attributes["nrm"].data.foreach_get("vector", n); n = n.reshape(-1, 3)
    o.data.normals_split_custom_set_from_vertices([tuple(x) for x in n/np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-9)])

# ---------- painting: every texel knows its place on the model, so strokes cross the seams ----------
def rgb(h): return A([int(h[i:i+2], 16)/255 for i in (1, 3, 5)])
def soft(t, a=0., b=1.): t = np.clip((t-a)/(b-a), 0, 1); return t*t*(3-2*t)
def lay(c, col, m): return c+(rgb(col)-c)*np.clip(m, 0, 1)[:, None]
def texture(o, name, size, paint):
    me = o.data; me.calc_loop_triangles(); V = coords(me); uv = np.empty(len(me.loops)*2, np.float32); me.uv_layers.active.data.foreach_get("uv", uv); uv = uv.reshape(-1, 2)*size-.5
    n = np.empty(len(V)*3, np.float32); me.attributes["nrm"].data.foreach_get("vector", n); n = n.reshape(-1, 3); fp = [d.value for d in me.attributes["part"].data]
    pos = np.zeros((size, size, 3)); nor = np.zeros((size, size, 3)); part = np.full((size, size), -1)
    for t in me.loop_triangles:
        a, b, c = uv[list(t.loops)].astype(float); lo = np.floor(np.minimum(np.minimum(a, b), c)).astype(int)-1; hi = np.ceil(np.maximum(np.maximum(a, b), c)).astype(int)+2; lo = np.maximum(lo, 0); hi = np.minimum(hi, size)
        det = (b[0]-a[0])*(c[1]-a[1])-(c[0]-a[0])*(b[1]-a[1])
        if abs(det) < 1e-9 or (hi <= lo).any(): continue
        x, y = np.meshgrid(np.arange(lo[0], hi[0]), np.arange(lo[1], hi[1]))
        w1 = ((x-a[0])*(c[1]-a[1])-(c[0]-a[0])*(y-a[1]))/det; w2 = ((b[0]-a[0])*(y-a[1])-(x-a[0])*(b[1]-a[1]))/det; w0 = 1-w1-w2
        inn = np.minimum(np.minimum(w0, w1), w2) >= -1e-6; W = np.stack([w0, w1, w2], -1)[inn]; yy, xx = y[inn], x[inn]; vs = list(t.vertices)
        pos[yy, xx] = W@V[vs]; nor[yy, xx] = W@n[vs]; part[yy, xx] = fp[t.polygon_index]
    on = part >= 0; N = nor[on]; img = np.zeros((size, size, 4)); img[on] = paint(pos[on], N/np.maximum(np.linalg.norm(N, axis=1, keepdims=True), 1e-9), part[on]); used = on.mean()
    for _ in range(10):                                                # bleed past the island edges, so small mip levels stay clean
        s, k = np.zeros_like(img), np.zeros(on.shape)
        for ax, d in ((0, 1), (0, -1), (1, 1), (1, -1)): r = np.roll(on, d, ax); s += np.roll(img, d, ax)*r[..., None]; k += r
        new = ~on & (k > 0); img[new] = s[new]/k[new][:, None]; on |= new
    img[~on] = img[part >= 0].mean(0)
    im = bpy.data.images.new(name, size, size, alpha=True); im.alpha_mode = "CHANNEL_PACKED"; im.pixels.foreach_set(np.clip(img, 0, 1).astype(np.float32).ravel())
    im.filepath_raw = str(ART/f"{name}.png"); im.file_format = "PNG"; im.save()
    area = sum(p.area for p in me.polygons); print(f"HERO {name} {size}px, {used:.0%} used, {size*math.sqrt(used/area):.0f} texels per metre")
    m = bpy.data.materials.new(name[2:]); m.use_nodes = True; nt = m.node_tree; b = next(x for x in nt.nodes if x.type == "BSDF_PRINCIPLED"); t = nt.nodes.new("ShaderNodeTexImage"); t.image = im
    nt.links.new(t.outputs[0], b.inputs["Base Color"]); b.inputs["Roughness"].default_value = .7; me.materials.clear(); me.materials.append(m); me.polygons.foreach_set("material_index", [0]*len(me.polygons))
def tris(o): return sum(len(p.vertices)-2 for p in o.data.polygons)

# ================= cheese wheel =================
R, HALF, EDGE = .5, .21, .058
def polar(a, y, r=R): return (math.cos(a)*r, y, math.sin(a)*r)
HOLES = []                                                              # centre, radii: big and small, deep and shallow, a few run together
def hole(c, r, depth, out):
    c, out = A(c, float), A(out, float)
    if all(np.linalg.norm(c-q) > r+s+.022 for q, s, *_ in HOLES): HOLES.append((c, r, c+out*(r*(1-depth)), r*A([dice.uniform(.9, 1.12) for _ in range(3)]))); return True
for y in (-1, 1):
    n = 0
    for r, d in ((.088, .95), (.074, 1.15), (.062, .8), (.055, 1.2), (.048, .7), (.044, 1), (.036, 1.1), (.033, 1.3), (.027, 1.2), (.024, 1.3), (.021, 1.2), (.020, 1.3)):
        for _ in range(400):
            a, q = dice.uniform(0, TAU), .06+.33*math.sqrt(dice.random())
            if q+r < .43 and hole((math.cos(a)*q, y*HALF, math.sin(a)*q), r, d, (0, y, 0)): break
for i, (r, d) in enumerate(((.066, .9), (.034, 1.1), (.052, 1.1), (.025, 1.3), (.060, .8), (.040, 1.2), (.030, 1.2), (.070, 1), (.026, 1.3), (.046, .9), (.036, 1.2), (.024, 1.3), (.056, 1.05), (.030, 1.2))):
    for _ in range(200):
        a = (i+dice.uniform(-.25, .25))*TAU/14; w = HALF-.045-r
        if hole(polar(a, dice.uniform(-w, w)), r, d, (math.cos(a), 0, math.sin(a))): break
for i in (0, 12, 26):                                                    # a small bubble broken into a big one
    c, r, _, _ = HOLES[i]; out = A((0, np.sign(c[1]), 0)) if abs(c[1]) > .2 else c/R; t = np.cross(out, (.3, .5, .8)); t /= np.linalg.norm(t); HOLES.append((c+t*r*1.05, 0, c+t*r*1.05+out*r*.1, A((r*.5,)*3)))
def wheel_body(P):
    q = np.stack([np.hypot(P[:, 0], P[:, 2])-(R-EDGE), np.abs(P[:, 1])-(HALF-EDGE)], 1)
    return np.linalg.norm(np.maximum(q, 0), axis=1)+np.minimum(q.max(1), 0)-EDGE+.0045*noise(P, 9)          # hand-shaped: up to 4.5 mm in, never out
def holes(P): return np.min([ell(P, c, r) for _, _, c, r in HOLES], 0)
def wheel(P): return smax(wheel_body(P), -holes(P), .016)
cheese = sculpt(wheel, (-.53, -.24, -.53), (.531, .241, .531), .0075, "Cheese", tris=7600)
cheese = merge([cheese], "SM_Cheese"); unwrap(cheese, .006); finish(cheese)
def paint_cheese(P, N, part):
    rim = np.hypot(P[:, 0], P[:, 2]); tread = soft(rim, .455, .495); deep = soft(-wheel_body(P), .004, .060); n = noise(P, 7)*.6+noise(P, 17)*.4
    c = np.tile(rgb("#EFA336"), (len(P), 1)); c = lay(c, "#F5B44A", soft(n, .5, .85)); c = lay(c, "#E4922B", soft(1-n, .55, .9)*.8)
    c = lay(c, "#DE8C2C", tread*(.45+.35*soft(noise(P, (5, 22, 5)), .35, .75)))                              # the rind: a little deeper, in long strokes around
    corner = soft(rim, .44, .475)*soft(np.abs(P[:, 1]), .150, .185); c = lay(c, "#F8C05C", corner*.55)         # worn, lighter edge
    lip = (1-soft(np.abs(holes(P)), .0, .014))*(1-deep); c = lay(c, "#F6BC58", lip*.35)
    c = lay(c, "#D08228", soft(deep, 0, .35)); c = lay(c, "#A8621F", soft(deep, .4, 1)*.85)
    return np.hstack([c, (1-.55*deep+.12*(n-.5))[:, None]])                  # alpha is gloss: holes stay dull
texture(cheese, "T_Wheel", 1024, paint_cheese)

# ================= mouse =================
PAW = {1: (.112, .222, .262), -1: (.118, -.205, .245)}; FOOT = {1: (.050, .108), -1: (.036, -.108)}
EYE, EYER = (.115, .083, .506), (.045, .053, .066)
def both(P): return np.stack([P[:, 0], np.abs(P[:, 1]), P[:, 2]], 1)
def fur(P):
    Q = both(P)
    trunk = blend(.09, ell(P, (-.012, 0, .165), (.136, .150, .138)), ell(P, (-.005, 0, .290), (.092, .100, .098)))
    head = blend(.055, ell(P, (.005, 0, .485), (.160, .180, .142)), ell(Q, (.060, .108, .438), (.084, .080, .068)), ell(P, (.148, 0, .438), (.078, .066, .050)))
    head = smin(head, ell(P, (-.03, 0, .575), (.09, .10, .05)), .05)
    legs = blend(.03, ell(Q, (.018, .104, .090), (.092, .062, .078)), cone(Q, (.02, .104, .07), (.028, .106, .045), .046, .040))
    arms = [blend(.03, cone(P, (.012, s*.085, .315), (.040, s*.165, .262), .040, .034), cone(P, (.040, s*.165, .262), A(PAW[s])*(.80, .97, 1), .034, .037)) for s in (1, -1)]
    seat = cone(P, (-.10, 0, .115), (-.150, -.006, .082), .045, .027)
    return blend(.035, smin(trunk, head, .05), legs, seat, *arms)
body = sculpt(fur, (-.21, -.30, -.01), (.25, .30, .66), .007, "Fur", quads=1700)
parts = [body]
for s, L in ((1, ".L"), (-1, ".R")):
    # ears: a cupped dish with a soft rolled rim. The left one has a nick from an old adventure.
    seg, up = 24, A((-.10, s*.62, .78)); up /= np.linalg.norm(up); nrm = A((.95, s*.26, .10)); nrm -= up*(nrm@up); nrm /= np.linalg.norm(nrm); side = np.cross(up, nrm); root = A((-.020, s*.112, .565)); V, F, N = [], [], []
    prof = [(0, .010), (.50, .009), (.82, .012), (.94, .017), (1.01, .008), (1.0, -.008), (.90, -.014), (.50, -.013), (0, -.013)]
    for q, w in prof:
        for j in range(seg if q else 1):
            a = j*TAU/seg; rad = .138*(1+.05*math.cos(a)); d = abs((a-(4*TAU/24 if s > 0 else 99)+math.pi) % TAU-math.pi)
            if s > 0 and q > .5: rad *= 1-.26*max(0, 1-d/.30)*(q-.5)/.5
            x, z = math.sin(a)*rad*.98*q, math.cos(a)*rad*q; V.append(root+up*(z+.112)+side*x+nrm*(w+.040*q*q-.012))
    at = [0]
    for q, _ in prof: at.append(at[-1]+(seg if q else 1))
    for i in range(len(prof)-1):
        for j in range(seg):
            k = (j+1) % seg; a, b = at[i], at[i+1]
            F.append((a, b+j, b+k) if i == 0 else (a+j, b, a+k) if i == len(prof)-2 else (a+j, b+j, b+k, a+k))
    F = [f[::-1] for f in F]
    ear = obj(V, F, "Ear", None); ear["side"] = L; parts.append(ear)
    c = A(PAW[s])
    def hand(P, c=c, s=s):
        d = ell(P, c, (.032, .027, .027))
        for k, (dy, dz) in enumerate(((.023, .010), (.002, .016), (-.019, .008))): d = smin(d, cone(P, c+(.014, s*dy*.7, dz*.4), c+(.041, s*dy*1.25, dz*.7-.006), .0135, .0125), .009)
        return smin(d, cone(P, c+(.004, -s*.016, .004), c+(.022, -s*.036, .010), .0130, .0120), .012)
    parts.append(sculpt(hand, c-.07, c+.071, .0035, "Paw", "Hand"+L, quads=135))
    fx, fy = FOOT[s]
    def foot(P, fx=fx, fy=fy):
        Q = P+np.stack([0*P[:, 0], 0*P[:, 0], P[:, 0]**2*.95], 1)               # the sole follows the wheel
        d = ell(Q, (fx, fy, .034), (.078, .043, .030))
        for k in (-1, 0, 1): d = smin(d, ell(Q, (fx+.070-.009*abs(k), fy+k*.031, .033), (.032, .0195, .024)), .007)
        return smax(d, .012-Q[:, 2], .012)
    parts.append(sculpt(foot, (fx-.10, fy-.065, -.02), (fx+.12, fy+.066, .085), .004, "Paw", "Foot"+L, quads=135))
    e = A(EYE)*(1, s, 1); parts.append(dome(e, EYER, "Eye"+L, "Head", 14, 9, lambda p: p[0] > -.35, s*.34, .06))
    cock = .20 if s > 0 else -.12                                               # one lid lazier than the other: up to something
    parts.append(dome(e+(.001, 0, 0), tuple(A(EYER)+.0043), "Lid", "Head", 14, 9, lambda p, k=cock: p[0] > -.45 and p[2] > .62+k, s*.34, .06))
    up_ = .014 if s > 0 else 0; b = [(.128, s*.052, .584+up_), (.113, s*.083, .595+up_*1.3), (.088, s*.116, .584+up_)]
    parts.append(sweep(spline(b, 6), lambda t: circle(.0025+.0055*math.sin(math.pi*min(1, .15+t*.8)), 6), "Brow", "Head"))
    for k in (0, 1): parts.append(sweep(spline([(.165, s*.050, .436-k*.016), (.180, s*.125, .448-k*.034), (.150, s*.205, .446-k*.058)], 4), lambda t: circle(.0024*(1-.7*t), 3), "Whisker", "Head"))
parts.append(dome((.222, 0, .458), (.020, .027, .0195), "Nose", "Head", 10, 7))
for s in (-1, 1): parts.append(dome((.201, s*.0095, .403), (.007, .0095, .015), "Tooth", "Head", 6, 5))
for a, b, c, r in (((.02, .0, .598), (.018, .010, .640), (.052, .022, .668), .020), ((.00, -.016, .598), (-.022, -.022, .636), (-.006, -.040, .664), .017), ((-.02, .012, .596), (-.052, .020, .624), (-.066, .008, .650), .015)):
    parts.append(sweep(spline((a, b, c), 5), lambda t, r=r: circle(r*(1-t)**.8+.0015, 6), "Tuft", "Head"))
TAIL = [(-.115, -.002, .100), (-.200, -.020, .066), (-.290, -.075, .072), (-.350, -.150, .150), (-.335, -.200, .255), (-.345, -.185, .345), (-.405, -.140, .372), (-.440, -.130, .335)]
parts.append(sweep(spline(TAIL, 17), lambda t: circle(.0235*(1-t)**.75+.0085, 8), "Tail", up=(0, .3, 1)))
# scarf: a chunky wrap with spiral folds, a knot at the back, two trailing ends
seg, k = 28, 10; V, F = [], []
for i in range(seg):
    a = i*TAU/seg; out = A((math.cos(a), math.sin(a), 0)); mid = A((-.002, 0, .356))+out*(.106, .110, 0)+A((0, 0, -.022*math.cos(a)))
    for j in range(k):
        b = j*TAU/k; q = 1+.17*math.cos(3*b+2*a+.6); V.append(mid+out*math.cos(b)*.036*q+A((0, 0, 1))*math.sin(b)*.048*q)
for i in range(seg): F += [(i*k+j, (i+1) % seg*k+j, (i+1) % seg*k+(j+1) % k, i*k+(j+1) % k) for j in range(k)]
parts.append(obj(V, F, "Scarf", "Scarf"))
KNOT = A((-.146, .036, .366))
parts.append(sculpt(lambda P: smax(ell(P, KNOT, (.040, .047, .043)), -cone(P, KNOT+(-.04, -.03, .02), KNOT+(-.04, .03, -.012), .009, .009), .016), KNOT-.07, KNOT+.071, .005, "Scarf", "Scarf", quads=80))
STRANDS = {"A": ([(-.150, .042, .362), (-.205, .070, .352), (-.265, .098, .300), (-.306, .112, .225), (-.362, .136, .165)], .054), "B": ([(-.150, .028, .350), (-.190, .024, .306), (-.212, .034, .240), (-.246, .030, .185)], .046)}
for n, (pts, w) in STRANDS.items():
    def ribbon(t, w=w, h=len(pts)):
        x = w*(.50+.62*soft(t, 0, .55))*(1 if t < .9 else .80 if t < .99 else .45); T = .0095*(1 if t < .99 else .6); o = []
        for j in range(10):
            b = j*TAU/10; u = math.copysign(abs(math.cos(b))**.7, math.cos(b)); o.append((u*x, math.sin(b)*T+.0115*math.sin(u*3.6+t*3.2+h)*(1-.3*t)))
        return o
    parts.append(sweep(spline(pts, 11), ribbon, "Strand"+n, up=(-.5, .2, 1)))

# ---------- skeleton: bone name -> head, tail, parent ----------
B = {"Root": ((0, 0, 0), (0, 0, .06), None), "Hips": ((-.02, 0, .12), (-.012, 0, .21), "Root"), "Chest": ((-.012, 0, .21), (0, 0, .345), "Hips"), "Head": ((0, 0, .375), (0, 0, .60), "Chest"), "Scarf": ((0, 0, .345), (-.10, 0, .355), "Chest")}
for s, L in ((1, ".L"), (-1, ".R")):
    w = tuple(A(PAW[s])*(.84, .98, 1)); fx, fy = FOOT[s]
    B |= {"UpperArm"+L: ((.010, s*.080, .318), (.040, s*.165, .262), "Chest"), "ForeArm"+L: ((.040, s*.165, .262), w, "UpperArm"+L), "Hand"+L: (w, tuple(A(PAW[s])+(.045, 0, 0)), "ForeArm"+L),
          "Thigh"+L: ((-.015, s*.080, .135), (.040, s*.104, .092), "Hips"), "Shin"+L: ((.040, s*.104, .092), (.018, s*.106, .042), "Thigh"+L), "Foot"+L: ((.018, s*.106, .042), (fx+.075, fy, .022), "Shin"+L),
          "Ear"+L: ((-.020, s*.112, .565), (-.028, s*.180, .650), "Head"), "EarTip"+L: ((-.028, s*.180, .650), (-.034, s*.258, .745), "Ear"+L)}
def chain(name, pts, n, parent):
    C = spline(pts, n+1)
    for i in range(n): B[f"{name}{i+1}"] = (tuple(C[i]), tuple(C[i+1]), f"{name}{i}" if i else parent)
    return C
CH = {"Tail": chain("Tail", TAIL, 5, "Hips"), "StrandA": chain("ScarfA", STRANDS["A"][0], 3, "Scarf"), "StrandB": chain("ScarfB", STRANDS["B"][0], 2, "Scarf")}
arm = bpy.data.armatures.new("Rig"); rig = bpy.data.objects.new("Rig", arm); bpy.context.scene.collection.objects.link(rig); active(rig); bpy.ops.object.mode_set(mode="EDIT")
for n, (h, t, p) in B.items():
    b = arm.edit_bones.new(n); b.head, b.tail = h, t; b.parent = arm.edit_bones[p] if p else None; b.align_roll(Vector((0, 1, 0)))   # local Z towards the mouse's left: one axis bends every limb
bpy.ops.object.mode_set(mode="OBJECT")
# ---------- weights: soft where flesh bends, one bone where a part is solid ----------
def along(o, name, C, n):
    """Smooth hand-over from bone to bone down a chain."""
    P = coords(o.data); fine = np.linspace(0, n, 200); L = A([np.stack([np.interp(fine, range(n+1), C[:, a]) for a in range(3)], 1)])[0]
    t = fine[np.argmin(((P[:, None]-L)**2).sum(2), 1)]; W = np.maximum(0, 1-np.abs(t[:, None]-(np.arange(n)+.5))); W[t < .5, 0] = 1; W[t > n-.5, n-1] = 1; W /= W.sum(1, keepdims=True)
    for i in range(n):
        g = o.vertex_groups.new(name=f"{name}{i+1}")
        for v in np.nonzero(W[:, i] > .01)[0]: g.add([int(v)], float(W[v, i]), "REPLACE")
for o in parts:
    n = o.name.split(".")[0]
    if n in CH: along(o, {"Tail": "Tail", "StrandA": "ScarfA", "StrandB": "ScarfB"}[n], CH[n], {"Tail": 5, "StrandA": 3, "StrandB": 2}[n])
    if n == "Ear":
        L = o["side"]; h, t = A(B["Ear"+L][0]), A(B["EarTip"+L][1]); d = t-h; u = np.clip((coords(o.data)-h)@d/(d@d), 0, 1); tip = soft(u, .25, .80); g = [o.vertex_groups.new(name=x+L) for x in ("Ear", "EarTip")]
        for i, x in enumerate(tip): g[0].add([i], float(1-x), "REPLACE"); g[1].add([i], float(x), "REPLACE")
FLESH = {"Hips", "Chest", "Head", *(n+L for n in ("UpperArm", "ForeArm", "Thigh", "Shin") for L in (".L", ".R"))}
for b in arm.bones: b.use_deform = b.name in FLESH
bpy.ops.object.select_all(action="DESELECT"); body.select_set(True); rig.select_set(True); bpy.context.view_layer.objects.active = rig; bpy.ops.object.parent_set(type="ARMATURE_AUTO")
for b in arm.bones: b.use_deform = b.name != "Root"
count = {}
for o in parts: count[o.name.split(".")[0]] = count.get(o.name.split(".")[0], 0)+tris(o)
print("HERO parts", count)
mouse = merge(parts, "SM_Mouse"); active(mouse)
bpy.ops.object.vertex_group_limit_total(group_select_mode="ALL", limit=4); bpy.ops.object.vertex_group_normalize_all(group_select_mode="ALL", lock_active=False)
bare = [v.index for v in mouse.data.vertices if abs(sum(g.weight for g in v.groups)-1) > .01]; assert not bare, f"{len(bare)} vertices without full weight"
unwrap(mouse, .004); finish(mouse)

def paint_mouse(P, N, part):
    is_ = lambda n: part == PARTS.index(n); x, y, z = P.T; ay = np.abs(y); c = np.zeros((len(P), 3)); gloss = np.full(len(P), .10)
    n = noise(P, 11)*.5+noise(P, 27)*.3+noise(P, (30, 30, 75))*.2; tuftn = noise(P, (45, 45, 18))
    # fur: warm grey, deeper along the back and crown, paler towards the front
    f = np.tile(rgb("#968D8C"), (len(P), 1)); f = lay(f, "#827A7B", soft(.45*(-N[:, 0])+.5*np.maximum(N[:, 2], 0)+.35*n, .25, .85)*.75); f = lay(f, "#AAA09C", soft(N[:, 0]*.6+n*.5, .5, .95)*.6)
    f = lay(f, "#6C6466", (1-soft(ay+.03*(tuftn-.5), .008, .034))*soft(-x+.02, 0, .05)*soft(N[:, 2]*.4-N[:, 0], .1, .7)*.55)      # soft stripe down the back
    tummy = 1-np.sqrt(((z-.185)/.150)**2+(y/.104)**2); bib = soft(tummy+.35*(tuftn-.5), .0, .16)*soft(N[:, 0], .05, .35)*(z < .37)
    face = 1-np.sqrt(((z-.415)/.052)**2+(ay/.135)**2); mask = soft(face+.30*(tuftn-.5), .0, .30)*soft(x, .075, .115)*(z > .33)
    f = lay(f, "#E9D3B2", np.maximum(bib, mask)); f = lay(f, "#E08579", np.exp(-(((ay-.128)/.028)**2+((z-.433)/.021)**2))*soft(x, .05, .10)*.75)       # cheeks
    smile = z-(.412+.9*(y-.002)**2*8+.10*np.maximum(y, 0)); m = (1-soft(np.abs(smile), .0022, .0050))*(y > -.036)*(y < .052)*soft(x, .12, .15); f = lay(f, "#6B4440", m*.9)      # a smile that climbs on one side
    f = lay(f, "#6B4440", (1-soft(ay, .0018, .0042))*(z > .414)*(z < .446)*soft(x, .17, .19)*.7)
    arm_ = soft(ay, .150, .20)*(z < .36); f = lay(f, "#857C7C", arm_*.35)
    c[is_("Fur")] = f[is_("Fur")]
    for name in ("Tuft", "Lid", "Brow"): k = is_(name); c[k] = lay(np.tile(rgb({"Tuft": "#857C7C", "Lid": "#857B7A", "Brow": "#5E504C"}[name]), (k.sum(), 1)), "#AAA09C", soft(n[k], .55, .9)*.4)
    # ears: pink bowl, grey rolled rim and back
    k = is_("Ear"); p, q = P[k], N[k]; s = np.sign(p[:, 1]); up = np.stack([0*s-.10, s*.62, 0*s+.78], 1); mid = A((-.020, 0, .565))+np.stack([0*s, s*.112, 0*s], 1)+up*.112; d = np.linalg.norm((p-mid)*(.2, 1, 1), axis=1)/.138
    front = soft(q[:, 0], .0, .25)*(1-soft(d+.10*(tuftn[k]-.5), .76, .88)); e = lay(f[k], "#7C7374", soft(d, .6, 1)*.35*(q[:, 0] < 0)); pink = lay(np.tile(rgb("#E88F8C"), (k.sum(), 1)), "#CF6E6E", (1-soft(d, .0, .75))*.85); pink = lay(pink, "#F2A9A0", soft(d, .5, .85)*.6)
    c[k] = e+(pink-e)*front[:, None]
    k = is_("Paw"); toe = soft(noise(P[k], 30), .3, .8); c[k] = lay(np.tile(rgb("#E0827E"), (k.sum(), 1)), "#EC9A90", toe*.7); c[k] = lay(c[k], "#C66A68", soft(-N[k][:, 2], .1, .8)*.6)
    k = is_("Tail"); c[k] = lay(np.tile(rgb("#DB7B78"), (k.sum(), 1)), "#EA958C", soft(N[k][:, 2]*.5+n[k], .4, 1)*.7); c[k] = lay(c[k], "#908787", 1-soft(np.linalg.norm(P[k]-A(TAIL[0]), axis=1), .03, .075)); bands = .5+.5*np.sin(np.linalg.norm(P[k]-A(TAIL[0]), axis=1)*190); c[k] = lay(c[k], "#C26663", bands*.16)
    k = is_("Nose"); c[k] = lay(np.tile(rgb("#DB5C62"), (k.sum(), 1)), "#FFC0B8", soft(N[k][:, 2], .55, .85)*.7); gloss[k] = .6
    k = is_("Tooth"); c[k] = rgb("#FFF6E4"); gloss[k] = .4; k = is_("Whisker"); c[k] = rgb("#5A4D4A")
    for L, s in ((".L", 1), (".R", -1)):                                       # eyes: white, warm iris, big pupil, painted sparkle; both glance a touch to one side
        k = is_("Eye"+L); q = (P[k]-A(EYE)*(1, s, 1))/A(EYER); u = q[:, 1]*math.cos(.34)-s*q[:, 0]*math.sin(.34)+.08*s-.04; v = q[:, 2]+.02; r = np.hypot(u, v*.86)
        w = np.tile(rgb("#FFFBF2"), (k.sum(), 1)); w = lay(w, "#CFC3BE", soft(v, .35, .8)*.8); w = lay(w, "#4A2A1E", 1-soft(r, .68, .74)); w = lay(w, "#A8683A", (1-soft(r, .54, .66))*soft(-v, -.25, .45)); w = lay(w, "#7A4527", (1-soft(r, .54, .66))*soft(v, -.45, .25)*.9); w = lay(w, "#1B1114", 1-soft(r, .40, .46))
        w = lay(w, "#FFFFFF", 1-soft(np.hypot(u-.20, v-.24), .13, .18)); w = lay(w, "#FFE9CF", 1-soft(np.hypot(u+.20, v+.30), .06, .11)); c[k] = w; gloss[k] = 1
    # scarf: deep folds, sunlit ridges, two cream stripes near each end
    k = is_("Scarf") | is_("StrandA") | is_("StrandB"); r = np.tile(rgb("#D5392E"), (len(P), 1)); r = lay(r, "#EC6149", soft(n*.7+N[:, 2]*.35, .45, .9)*.6); r = lay(r, "#A82824", soft(-N[:, 2]*.4+(1-n)*.6, .4, .85)*.6)
    a = np.arctan2(y, x+.002); rr = np.hypot((x+.002)/.106, y/.110); b = np.arctan2((z-.356+.022*np.cos(a))/.048, (rr-1)*.108/.036); fold = np.cos(3*b+2*a+.6); ring = is_("Scarf") & (np.linalg.norm(P-KNOT, axis=1) > .05)
    r[ring] = lay(r[ring], "#8F1F1F", soft(-fold[ring], .45, 1)*.75); r[ring] = lay(r[ring], "#F27A5C", soft(fold[ring], .7, 1)*.35)
    for nme in "AB":
        q = is_("Strand"+nme); L = spline(STRANDS[nme][0], 200); d = np.concatenate([np.argmin(((p[:, None]-L)**2).sum(2), 1) for p in np.array_split(P[q], 20)])/199
        r[q] = lay(r[q], "#A32522", (1-soft(d, 0, .22))*.6); r[q] = lay(r[q], "#FBE9CF", (soft(d, .74, .755)*(1-soft(d, .80, .815))+soft(d, .86, .875)*(1-soft(d, .92, .935)))*.95)
    c[k] = r[k]
    return np.hstack([c, gloss[:, None]])
texture(mouse, "T_Mouse", 1024, paint_mouse)

def export(objs, name):
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs: o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.export_scene.fbx(filepath=str(ART/f"{name}.fbx"), use_selection=True, object_types={"MESH", "ARMATURE"}, mesh_smooth_type="OFF", bake_anim=False, add_leaf_bones=False, use_armature_deform_only=False)
export([cheese], "SM_Cheese"); export([rig, mouse], "SM_Mouse")
print("HERO", {o.name: (tris(o), len(o.data.vertices)) for o in (mouse, cheese)}, "bones", len(arm.bones), "size", [round(v, 3) for v in mouse.dimensions], [round(v, 3) for v in cheese.dimensions])
