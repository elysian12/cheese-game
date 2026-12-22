"""blender -b --python Tools/make_scenery.py : runs make_art.py, then models the scenery into Art/."""
import sys, pathlib; sys.path.insert(0, str(pathlib.Path(__file__).resolve().parent))
from kit import *
from kit import KIT, GROUPS, ART, S, M, P, mouse, cheese, mn, TAU
import level
for o in list(S.collection.objects):
    if o.type == "MESH": o.hide_render = True
# ---------- leaves and grass: loose triangles with borrowed normals, so they shade softly ----------
class Tris:
    def __init__(s, mats): s.V, s.F, s.N, s.I, s.U, s.mats = [], [], [], [], [], mats
    def add(s, pts, n, m, uv=None):
        i = len(s.V); s.V += pts; s.N += [n]*len(pts); s.F.append(list(range(i, i+len(pts)))); s.I.append(m); s.U += uv or [(0, 0)]*len(pts)
    def obj(s, name): return mesh_obj(name, s.V, s.F, s.mats, s.I, s.U, s.N)
    def thin(s, keep, grow, flowers=0):
        """Fewer, bigger leaves and blades covering the same area. Lower keeps are subsets of higher ones, so nothing jumps between LODs."""
        o = Tris(s.mats); petal = 0; order = random.Random(5).sample(range(1000), 1000); grass = "Blade1" in s.mats
        for i, f in enumerate(s.F):
            p = [Vector(s.V[k]) for k in f]
            if grass and s.I[i] > 2:                                             # flower: five petals live or die together
                petal += 1
                if not flowers or ((petal-1)//5) % flowers: continue
            elif order[i % 1000] >= keep*1000: continue
            elif grass:                                                          # blades widen, they do not grow taller
                for j, k in ((0, 1), (2, 3)): c = (p[j]+p[k])/2; p[j], p[k] = [Vector((c.x+(q.x-c.x)*grow, c.y+(q.y-c.y)*grow, q.z)) for q in (p[j], p[k])]
            else: c = sum(p, Vector())/len(p); p = [c+(q-c)*grow for q in p]
            o.add(p, s.N[f[0]], s.I[i], [s.U[k] for k in f])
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
def tree(loc, h, leaves, solids, kind):
    """kind: 0 green, 1 pink blossom, 2 golden."""
    loc = Vector(loc); lean = Vector((random.uniform(-.12, .12), random.uniform(-.12, .12), 1))*h
    top = loc+lean*.62; bend = Vector((random.uniform(-.2, .2), random.uniform(-.2, .2), 0))
    solids.append(tube([loc-Vector((0, 0, .3)), loc+lean*.2+bend, loc+lean*.42, top], .085*h/1.6, .035*h/1.6, "Trunk"))
    blobs = [(top+Vector((0, 0, .16*h)), .24*h)]
    for k in range(6):
        a = k*TAU/6+random.uniform(-.4, .4); d = random.uniform(.17, .27)*h
        c = top+Vector((math.cos(a)*d, math.sin(a)*d, random.uniform(-.06, .12)*h)); blobs.append((c, random.uniform(.13, .19)*h))
        solids.append(tube([loc+lean*.45, (loc+lean*.55+c)/2, c], .03*h/1.6, .012*h/1.6, "Trunk"))
    base = 3*kind; lo = min(c.z-r for c, r in blobs); hi = max(c.z+r for c, r in blobs)
    for c, r in blobs:
        for _ in range(int(230*(r/.6)**1.5)+90):
            n = Vector((random.gauss(0, 1), random.gauss(0, 1), random.gauss(.15, 1))).normalized()
            p = c+n*r*random.uniform(.72, 1.06); s = random.uniform(.10, .17)*(h/4)**.5
            t = n.cross(Vector((random.gauss(0, 1), random.gauss(0, 1), random.gauss(0, 1)))).normalized(); b = (n.cross(t)+n*random.uniform(-.5, .5)).normalized()
            q = (p.z-lo)/(hi-lo)+random.uniform(-.25, .25)
            leaves.add([p-t*s*1.4, p-b*s*.75, p+t*s*1.4, p+b*s*.75], (n*.8+Vector((0, 0, .35))).normalized(), base+(0 if q < .38 else 1 if q < .72 else 2), [(0, 1)]*4)

def bush(loc, r, leaves, kind):
    """The low layer between grass and trees: two or three soft mounds of leaves."""
    for k in range(random.choice((2, 3))):
        c = Vector(loc)+Vector((random.uniform(-r, r), random.uniform(-r, r), 0)); q = r*random.uniform(.6, 1)
        for _ in range(34):
            n = Vector((random.gauss(0, 1), random.gauss(0, 1), abs(random.gauss(.2, .9)))).normalized(); p = c+Vector((n.x*q, n.y*q, n.z*q*.85)); w = random.uniform(.10, .16)
            t = n.cross(Vector((random.gauss(0, 1), random.gauss(0, 1), random.gauss(0, 1)))).normalized(); b = (n.cross(t)+n*random.uniform(-.4, .4)).normalized()
            leaves.add([p-t*w*1.4, p-b*w*.8, p+t*w*1.4, p+b*w*.8], (n*.7+Vector((0, 0, .5))).normalized(), 3*kind+(0 if n.z < .35 else 1 if n.z < .75 else 2), [(0, .3)]*4)

# ---------- floating island ----------
LAND = {"Base": (7.2, 10, 3, .5), "Grove": (7.5, 11, 5, 1.6), "House": (9, 13, 8, 1.0), "Mill": (10, 15, 12, 1.6)}   # the four ground shapes the game collides with: do not touch
SPRING = {"House": 2.2, "Mill": -.9}                       # where their streams run
FACE = {}                                                  # which way each island looks
def island(name, land, eye=None, trees=(), props=(), kind=0, tufts=300, patches=6, rocks=6, bushes=6, deck=None, bloom=("FlagCream", "FlagYellow")):
    """One dressed island. trees: (d, s, height, kind). props: (kit piece, d, s, turn, scale, *args).
    d is metres from the middle towards the rider, s metres to the rider's right, turn 0 faces the rider; eye is where the rider looks from (level metres); without one the island looks along its own yaw.
    deck: (yaw, half length, half width) of the platform above; there d runs along the deck, and nothing is placed under it."""
    R, depth, seed, hill = LAND[land]; waterfall = SPRING.get(land)
    _, X, Y, _, YAW, K = next((i for i in level._SCENERY if i[0] == name), (name, 0, 0, 0, 0, 1))
    toward = math.radians((deck[0] if deck else math.degrees(math.atan2(eye[1]-Y, eye[0]-X)) if eye else YAW)-YAW); face = -toward   # Blender's y runs against the level's
    FACE[name] = face; fd, fs = Vector((math.cos(face), math.sin(face))), Vector((-math.sin(face), math.cos(face)))
    if deck: fs = -fs
    at = lambda d, s_: tuple(fd*d+fs*s_)
    hidden = lambda x, y, m: deck and abs(Vector((x, y)).dot(fd))*K < deck[1]+m and abs(Vector((x, y)).dot(fs))*K < deck[2]+m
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
    leaves, blades, trunks = Tris(["Leaf1", "Leaf2", "Leaf3", "Blossom1", "Blossom2", "Blossom3", "Gold1", "Gold2", "Gold3"]), Tris(["Blade1", "Blade2", "Blade3", "FlagCream", "FlagRed", "FlagYellow", "FlagTeal"]), []
    random.seed(sum(map(ord, name)))                       # from here on every island is its own
    keep, feet = [], []                                    # keep: (x, y, r) no grass here; feet: (x, y, r) grass and bushes gather around here
    for d, s_, h, k in trees: x, y = at(d, s_); tree((x, y, height(x, y)), h, leaves, trunks, k); feet.append((x, y, .35+h*.05))
    placed = []
    for n, d, s_, *more in props:
        turn, k, *args = [*more, *(0, 1)[len(more):]]
        x, y = at(d, s_); far = math.hypot(x, y)/rim(math.atan2(y, x)); assert far < .97, f"{name}: {n} at {d}, {s_} hangs over the edge ({far:.2f})"
        assert not hidden(x, y, .5), f"{name}: {n} at {d}, {s_} is under the deck"
        placed.append((n, (x, y, height(x, y)), face+math.radians(turn), k, args)); r = FOOT.get(n, .6)*k; keep.append((x, y, r))
        if n == "stones": keep += [(x+math.cos(placed[-1][2])*i*.72*k, y+math.sin(placed[-1][2])*i*.72*k, .42*k) for i in range(args[0] if args else 5)]
        elif n == "fence":
            c = face+math.radians(turn)+math.pi/2; w = (args[0] if args else 2)*1.2*k; keep += [(x+math.cos(c)*t*w, y+math.sin(c)*t*w, .22) for t in np.linspace(-.5, .5, 7)]; feet += [(x+math.cos(c)*t*w, y+math.sin(c)*t*w, .15) for t in (-.5, 0, .5)]
        else: feet.append((x, y, r))
    def dressing(D):
        out = []
        for n, loc, yaw, k, args in placed:
            o = piece(n, D, *args)
            if n in ("stones", "fence"):                   # these follow the ground, vertex by vertex
                moved(o, (0, 0, 0), yaw, k)
                for v in o.data.vertices: v.co += Vector((loc[0], loc[1], height(loc[0]+v.co.x, loc[1]+v.co.y)))
                out.append(o)
            else: out.append(moved(o, loc, yaw, k))
        return out
    if waterfall is not None:                              # the stream bed stays open
        w = Vector((math.cos(waterfall), math.sin(waterfall))); keep += [(w.x*r, w.y*r, 1.15) for r in np.arange(R*.45, R*1.2, .6)]
    def spot(lo, hi):
        a = random.uniform(0, TAU); r = rim(a)*math.sqrt(random.uniform(lo*lo, hi*hi)); return r*math.cos(a), r*math.sin(a)
    free = lambda x, y, m=0: not hidden(x, y, -.9+m) and all((x-a)**2+(y-b)**2 > (r+m)**2 for a, b, r in keep) and math.hypot(x, y) < rim(math.atan2(y, x))*.985
    stones = []
    for k in range(rocks):
        for _ in range(30):
            x, y = spot(.5, .92); r = random.uniform(.25, .8)
            if free(x, y, r): stones.append(((x, y, height(x, y)), r, seed*10+k)); keep.append((x, y, r*.8)); feet.append((x, y, r)); break
    # Grass grows in clumps: thick meadows where the field is high, bare turf where it is low, and a fringe around everything that stands.
    field = lambda x, y: mn.noise(Vector((x, y, 3))*.33+off)*1.6+.12
    def clump(x, y, tall):
        hue = mn.noise(Vector((x, y, 9))*.45+off)
        for k in range(random.randint(7, 10)):
            a = k*2.4+random.uniform(-.4, .4); q = random.uniform(.03, .24); c, s_ = math.cos(a), math.sin(a); px, py = x+c*q, y+s_*q
            if not free(px, py): continue
            z = height(px, py)-.03; g = tall*random.uniform(.7, 1.1); lean = g*random.uniform(.08, .45); w = random.uniform(.022, .036)*(.7+tall)
            sx, sy = -s_*w, c*w; tx, ty = px+c*lean, py+s_*lean      # broad at the root, a short slanted end instead of a needle
            blades.add([(px-sx, py-sy, z), (px+sx, py+sy, z), (tx+sx*.45, ty+sy*.45, z+g*.88), (tx-sx*.3, ty-sy*.3, z+g)], (c*.18, s_*.18, .967), 2 if hue > .30+random.uniform(-.1, .1) else random.random() < .4+hue, [(0, 0), (0, 0), (0, .9), (0, 1)])
    for _ in range(tufts*4):
        x, y = spot(0, .98); f = field(x, y)
        if tufts > 0 and f > random.uniform(-.05, .55) and free(x, y, .08): clump(x, y, min(.52, .20+.34*max(0, f)*random.uniform(.6, 1.2)))
    for x, y, r in feet:
        for k in range(int(3+r*5)):
            a = random.uniform(0, TAU); q = r*random.uniform(1.0, 1.3)+.06
            if random.random() < .7: clump(x+math.cos(a)*q, y+math.sin(a)*q, random.uniform(.18, .36))
    for k in range(patches):                               # one colour per patch, like sown beds
        for _ in range(30):
            cx, cy = spot(.3, .86)
            if free(cx, cy, .3) and not hidden(cx, cy, .2): break
        else: continue
        m = blades.mats.index(bloom[k % len(bloom)]); r0 = random.uniform(.45, .9)
        for _ in range(random.randint(6, 11)):
            a = random.uniform(0, TAU); q = r0*math.sqrt(random.random()); x, y = cx+math.cos(a)*q, cy+math.sin(a)*q
            if not free(x, y): continue
            z = height(x, y)+random.uniform(.16, .34); r = random.uniform(.055, .095); a0 = random.uniform(0, TAU)
            for j in range(5):
                a = a0+j*TAU/5
                blades.add([(x, y, z), (x+r*math.cos(a-.5), y+r*math.sin(a-.5), z+.02), (x+r*1.3*math.cos(a), y+r*1.3*math.sin(a), z+.03), (x+r*math.cos(a+.5), y+r*math.sin(a+.5), z+.02)], (0, 0, 1), m, [(0, .6)]*4)
    spots = [f for f in feet if f[2] > .5]
    for k in range(bushes if spots else 0):
        for _ in range(20):
            x, y, r = random.choice(spots); a = random.uniform(0, TAU); q = r+random.uniform(.25, .6); x += math.cos(a)*q; y += math.sin(a)*q
            if free(x, y, .15) and not hidden(x, y, .4): bush((x, y, height(x, y)), random.uniform(.26, .5), leaves, kind if random.random() < .5 else 0); break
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
        c = d*r*.45; k0 = len(VV); VV.append(c+Vector((0, 0, height(c.x, c.y)+.06))); UU.append((.5, .3))      # the spring it wells up from
        for k in range(14):
            a = k*TAU/14; q = c+Vector((math.cos(a), math.sin(a), 0))*1.05; VV.append(Vector((q.x, q.y, height(q.x, q.y)+.05))); UU.append((.5+.3*math.cos(a), .3+.8*math.sin(a))); FF.append([k0, k0+1+k, k0+1+(k+1) % 14])
        water.append(mesh_obj("Water", VV, FF, ["Water"], [0]*len(FF), [UU[i] for f in FF for i in f]))
        for k in range(7):                                 # pebbles around the spring, open where the stream leaves
            a = waterfall+(k+1.4)*TAU/8.8; q = c+Vector((math.cos(a), math.sin(a), 0))*1.12; stones.append(((q.x, q.y, height(q.x, q.y)), random.uniform(.17, .30), 90+k, 2))
    objs += water
    if any(n == "mill_tower" for n, *_ in placed):                                # marks where Unity mounts the turning sails
        n, loc, yaw, k, _ = next(q for q in placed if q[0] == "mill_tower"); hub = ball(tuple(Vector(loc)+Vector((2.1*math.cos(yaw), 2.1*math.sin(yaw), 5.1))*k), .12, "Iron", seg=8); hub.name = hub.data.name = "Hub"; objs.append(hub)
    for lod, detail, ratio, leaf, blade, flowers in ((1, 2, .35, (.5, 1.32), (.75, 1.25), 1), (2, 1, .12, (.20, 2.0), (.25, 2.4), 0)):
        low = [grounds[lod], blades.thin(*blade, flowers).obj("Grass"), join(([simplify(trunks, ratio, "p")] if trunks else [])+dressing(lod)+[rock(*q[:3], min(detail, *q[3:]) if q[3:] else detail if q[0][2] > -1.5 else 2) for q in stones], "Props")]
        if leaves.V: low.append(leaves.thin(*leaf).obj("Leaves"))
        export_group(low, f"{name}_LOD{lod}")
    objs.append(join(trunks+dressing(0)+[rock(*q) for q in stones], "Props")); export_group(objs, name); return objs

FOOT = {"wedge_house": 2.2, "wheel_house": 2.0, "slice_house": 1.9, "tower": 3.3, "mill_tower": 2.4, "great_wheel": 2.2, "treehouse": .7, "garden": 1.3, "rack": .9, "stall": 1.1, "cart": .8, "well": .9,
        "welcome": .5, "stack": .6, "crate": .5, "barrel": .35, "fence": .15, "signpost": .15, "lamp": .12, "flagpole": .12, "garland": .15, "stones": .4}
# ---------- START: the green village. Cottages, gardens, white and yellow flowers ----------
island("SM_IsleWelcome", "Grove", (2, 0), [(-2.6, -3.1, 5.4, 0), (-3.7, .9, 6.0, 0), (-1.0, 4.7, 4.2, 1)],
       [("slice_house", -.4, 1.5, -12), ("welcome", 3.5, -1.5, 0, 1.15), ("stones", 1.5, 1.2, -8, 1, 4), ("garden", .3, -3.0, 90, .9), ("fence", 3.6, 2.9, 14), ("lamp", 3.3, .75, 60), ("barrel", 1.0, 3.6), ("crate", -.2, -1.2, 30, .8)])
island("SM_IsleVillage", "House", (6, 0), [(-4.4, 5.0, 4.9, 0), (-1.4, 6.6, 4.0, 1), (.5, -6.7, 4.4, 0), (-6.6, -.8, 5.6, 0)],
       [("wedge_house", -.6, -3.2, 8), ("wheel_house", .3, 3.0, -14), ("slice_house", -4.3, .7, 12, .95), ("garden", 3.7, -3.2, 80), ("fence", 5.4, -2.6, 0, 1, 3), ("fence", 4.7, 3.3, -8, 1, 2), ("well", 2.7, 1.9, 0, .85),
        ("barrel", 1.6, -1.2), ("crate", 1.9, -5.6, 20), ("lamp", 2.5, 4.9, 0), ("flagpole", -2.6, -1.0, 0, 1, "FlagTeal"), ("stack", -1.6, -5.6, 20, .9)], patches=9, tufts=380)
island("SM_IsleMill", "Mill", None, [(-5, -4.5, 5.4, 0), (-6, 2.5, 4.6, 0), (3.4, 6.2, 4.2, 1), (4.4, -6.2, 3.8, 1), (-1.5, -6.6, 4.8, 0)],
       [("mill_tower", 0, 0), ("cart", 4.0, .5, 50), ("stack", 1.6, -2.9, 0), ("crate", 2.6, -2.5, 30), ("barrel", .9, -3.4), ("fence", 5.6, -2.4, 0, 1, 3), ("signpost", 5.4, 1.2, 0), ("garden", -1.2, 4.6, 10), ("lamp", 3.0, -1.0, 0)], patches=8, tufts=400, rocks=7)
# ---------- MIDDLE: the cheesemakers' valley. Pink blossom, ripening racks, a cheese too big to move ----------
pink = dict(kind=1, bloom=("FlagRed", "FlagCream"))
island("SM_IsleTreehouse", "Grove", (47.8, 4), [(0, .3, 8.8, 0), (-3.4, -3.0, 4.8, 1), (-3.2, 3.4, 4.6, 1)],
       [("treehouse", 0, .3), ("lamp", 2.7, -1.4, 0), ("crate", 1.3, 2.4, 25), ("barrel", .7, 3.1), ("signpost", 3.7, 1.6, 0), ("stones", 2.2, -.5, 0, 1, 4), ("fence", 3.2, -3.4, -25)], **pink)
island("SM_IsleGreatWheel", "Grove", (47.8, 26), [(-3.6, -2.9, 5.2, 1), (-3.4, 2.9, 5.0, 1), (-.4, 5.0, 3.8, 1), (.2, -5.0, 3.8, 1)],
       [("great_wheel", -.4, 0), ("stones", 1.0, .3, 0, 1, 6), ("lamp", 2.3, -1.6, 0), ("lamp", 2.3, 2.0, 0), ("fence", 3.6, 3.2, 20), ("stack", 1.0, -3.3, 0, .9)], **pink)
island("SM_IsleWorks", "House", (47.8, 36), [(-4.4, 4.2, 5.0, 1), (-5.8, -2.2, 5.4, 1), (.6, -6.5, 4.4, 1), (-1.8, 6.9, 4.2, 1)],
       [("wheel_house", -1.6, -2.6, 10, 1.1), ("rack", 1.4, .9, 0), ("rack", -1.2, 1.8, -10), ("cart", 3.9, -1.0, 60), ("stack", 3.1, -3.3), ("stack", 1.6, -5.0, 20, .85), ("barrel", 1.2, -1.0), ("barrel", 1.7, -.6, 40), ("crate", 3.4, -2.2, 15), ("fence", 5.6, -2.4, 0, 1, 3), ("lamp", 4.6, .9, 0), ("signpost", 5.9, 1.4)], tufts=360, **pink)
island("SM_IsleOrchard", "Grove", (47.8, 60), [(1.2, -3.3, 4.4, 1), (-3.2, .8, 5.4, 1), (-.4, 3.5, 4.6, 1), (-3.0, -3.0, 5.0, 1), (0, .1, 5.2, 0)],
       [("cart", 2.7, .4, 40), ("crate", 1.7, 1.9, 20), ("crate", 2.4, 2.5, 60, .9), ("barrel", 1.4, -1.3), ("fence", 4.0, -2.0, -14, 1, 2), ("fence", 3.6, 3.7, 24), ("lamp", 3.7, -.4, 0)], **pink)
# ---------- FINISH: the golden fair. Flags, stalls and the Cheese Hall behind the gate ----------
gold = dict(kind=2, bloom=("FlagYellow", "FlagRed"))
island("SM_IsleFete", "Grove", (52, 90.7), [(-3.3, .8, 5.6, 2), (-1.2, 4.0, 4.4, 2), (-1.6, -3.9, 4.8, 2)],
       [("stall", 1.0, -1.6, 10), ("stall", .6, 1.6, -12), ("garland", 3.1, 0, 0), ("flagpole", 3.4, 3.8), ("flagpole", 2.9, -4.2, 0, 1, "FlagYellow"), ("stack", 2.2, .1, 0, .8), ("barrel", 1.8, -3.4)], **gold)
island("SM_IsleMarket", "House", (74, 90.7), [(-4.2, 4.4, 5.0, 2), (-4.4, -5.0, 5.4, 2), (-6.2, -.4, 5.8, 2)],
       [("slice_house", -2.4, -2.0, 6), ("stall", 1.4, -3.8, 12), ("stall", 1.0, -.6, 0), ("garland", 4.0, -2.4, 0), ("flagpole", 4.6, .9), ("flagpole", -1.0, 4.0, 0, 1, "FlagTeal"), ("rack", -1.9, 2.0, -20), ("crate", 2.9, -5.2, 10), ("barrel", 2.4, .6)], tufts=340, **gold)
island("SM_IsleHall", "Mill", (66, 90.7), [(-5.8, 3.9, 5.4, 2), (-5.8, -3.5, 5.0, 2), (-.6, 6.7, 4.6, 2), (.6, -6.8, 4.4, 2)],
       [("tower", -.4, 0), ("stones", 3.4, 0, 0, 1.1, 5), ("garland", 5.2, 3.3, 0), ("garland", 4.4, -3.9, 14, .8), ("lamp", 4.5, -1.1, 0), ("lamp", 4.5, 1.2, 180), ("flagpole", 2.4, 4.8), ("stack", 3.0, 2.6), ("cart", 3.0, -1.9, 70, .9)], tufts=380, patches=8, rocks=7, **gold)
# ---------- under the decks: low things on the visible ring, never above the path ----------
def base(tag, props, **k):
    p = next(q for q in P if q["name"] == tag); island(f"SM_IsleBase_{tag}", "Base", deck=(p["yaw"], p["L"]/200, p["W"]/200), props=props, tufts=170, patches=4, rocks=6, bushes=4, **k)
base("start", [("garden", -1.8, 5.2, 90, .8), ("fence", 1.4, 5.5, 90, .9, 2), ("fence", .4, -5.3, 90, .9, 3), ("barrel", -2.6, -5.0), ("signpost", 3.1, 4.9, 180, .8)])
base("turn1", [("crate", -1.2, -5.8, 0, .9), ("barrel", -2.2, -5.9), ("fence", -5.6, .6, 0, .8, 2)])
base("rest", [("stack", 1.0, 5.2, 0, .9), ("barrel", -.2, 5.2), ("crate", -1.0, -5.2, 0, .9)], **pink)
base("bigjump", [("stack", 1.6, 5.0, 0, .9), ("crate", 0, 5.1), ("cart", -1.2, -5.0, 90, .8), ("barrel", 1.0, -4.9)], **pink)
base("turn2", [("crate", .6, 5.6, 0, .9), ("barrel", -.4, 5.6), ("fence", .4, -5.7, 90, .8, 2)], **gold)
base("finish", [("stack", -1.8, 5.0), ("crate", -.6, 5.1), ("stack", .4, -5.0, 0, .9), ("barrel", -.8, -5.0)], **gold)
# ---------- far away: plain groves, only ever seen at the lowest detail ----------
island("SM_IsleGrove", "Grove", None, [(-2.5, -1.5, 5.2, 0), (1.8, -2.6, 4.0, 1), (2.6, 2.2, 4.8, 0), (-1.2, 3.0, 3.6, 1), (.2, -.2, 6.0, 0)])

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

# ---------- lantern, bunting, finish gate (stand beside a deck; origin at deck height) ----------
export_group([join([box_mesh("l", [(-.07, .07, -.07, .07, -.4, 1.9), (-.04, .04, -.05, .55, 1.72, 1.80), (-.15, .15, .30, .60, 1.12, 1.16, "Iron"), (-.15, .15, .30, .60, 1.50, 1.55, "Iron"), (-.11, .11, .34, .56, 1.16, 1.50, "Glow"), (-.015, .015, .435, .465, 1.55, 1.74, "Iron")])], "SM_Lantern")], "SM_Lantern")
def bunting(W):
    w = W/200+.2; parts = [box_mesh("p", [(-.09, .09, y-.09, y+.09, -.4, 6.3) for y in (-w, w)])]+[ball((0, y, 6.4), .18, "Yellow", seg=16) for y in (-w, w)]
    pos = lambda t: Vector((0, -w+2*w*t, 6.15-.5*(1-(2*t-1)**2)))
    parts.append(tube([pos(t) for t in np.linspace(0, 1, 9)], .018, .018, "Trunk")); n = round(2*w/.55); fl = Tris(["FlagRed", "FlagCream", "FlagTeal", "FlagYellow"])
    for i in range(n):
        a, b = pos((i+.12)/n), pos((i+.88)/n); fl.add([a, b, (a+b)/2+Vector((.05, 0, -.46))], (-.5, 0, .85), i % 4, [(0, 0), (0, 0), (0, .8)])
    o = fl.obj("f"); export_group([join(parts, "Posts"), o], f"SM_Bunting_{W}")
for W in sorted({p["W"] for p in P if p["tag"] == "Checkpoint"}): bunting(W)
for D in (0, 1, 2): export_group([piece("gateway", D)], "SM_Finish"+f"_LOD{D}"*(D > 0))

# ---------- clouds ----------
for i in range(3):
    random.seed(40+i); n = 9+i*2
    bs = [ball(((k-(n-1)/2)*1.5, random.uniform(-1.3, 1.3), random.uniform(0, 1.0)*(1-abs(k-(n-1)/2)/n*1.6)), (r := random.uniform(1.3, 2.3)*(1-abs(k-(n-1)/2)/n*1.1), r, r*.85), "Cloud", seg=16) for k in range(n)]
    c = join(bs, f"SM_Cloud{i}"); r = c.modifiers.new("r", "REMESH"); r.mode = "VOXEL"; r.voxel_size = .22; r.use_smooth_shade = True
    s = c.modifiers.new("s", "SMOOTH"); s.iterations = 6; apply_mods(c); export_group([c], c.name)

# ---------- lighter copies of everything else ----------
GROUPS["SM_Mouse"], GROUPS["SM_Cheese"] = [mouse], [cheese]
for o in (mouse, cheese): o.matrix_world = Matrix()        # make_art posed them for its preview pictures
for name, (r1, r2) in {"SM_Mouse": (.4, .12), "SM_Cheese": (.45, .15), "SM_Balloon": (.35, .1), "SM_Sails": (.35, .12), "SM_Lantern": (.6, .25),
                       **{n: (.35, .12) for n in GROUPS if "Bunting" in n}, **{f"SM_Cloud{i}": (.2, .08) for i in range(3)}}.items():
    flags = [o for o in GROUPS[name] if o.name[0] == "f"]                      # single triangles already
    for lod, k in ((1, r1), (2, r2)):
        export_group([simplify([o for o in GROUPS[name] if o not in flags], k, "m")]+[simplify([o], 1, "f") for o in flags], f"{name}_LOD{lod}")
print("SCENERY TRIS", {n: sum(len(f.vertices)-2 for o in os for f in o.data.polygons) for n, os in GROUPS.items()})
# ---------- line-up preview ----------
SHOW = ["SM_IsleWelcome", "SM_IsleVillage", "SM_IsleMill", "SM_IsleTreehouse", "SM_IsleGreatWheel", "SM_IsleWorks", "SM_IsleOrchard", "SM_IsleFete", "SM_IsleMarket", "SM_IsleHall", "SM_Finish"]
for o in S.collection.objects:
    if o.type == "MESH": o.hide_render = True
for i, name in enumerate(SHOW):
    for o in GROUPS[name]: o.location = (0, i*22, 0); o.hide_render = False; o.hide_set(False)
sun.rotation_euler = (.9, 0, -.9)
for i, name in enumerate(SHOW):
    a = {"SM_Finish": math.pi}.get(name) if name == "SM_Finish" else FACE[name]; c = Vector((0, i*22, 1.5))
    shot(name[3:], c+Vector((math.cos(a)*20, math.sin(a)*20, 5.5)), c, 34, (900, 600))
bpy.ops.wm.save_as_mainfile(filepath=str(ART/"scenery.blend"))
