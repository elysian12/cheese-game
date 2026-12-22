"""The Sky Meadows kit: small, reusable mouse-village pieces. Imported by make_scenery.py.
Every piece is a function of D (0 full, 1 phone, 2 far) and builds that level cleanly instead of crushing the full one.
Pieces stand on z = 0 and face +X. Colours are palette slots, so they all share the one Scenery material (cloth and leaves: Foliage)."""
from make_art import *
from make_art import ART, S, M, P, mouse, cheese
from mathutils import noise as mn
TAU = math.tau
for n, c in {"Grass": (.35, .48, .14), "Dirt": (.30, .17, .09), "Rock": (.45, .38, .36), "Trunk": (.22, .12, .07),
             "Blade1": (.36, .52, .12), "Blade2": (.52, .64, .20), "Leaf1": (.13, .28, .06), "Leaf2": (.24, .42, .09), "Leaf3": (.46, .58, .15),
             "Blossom1": (.62, .22, .30), "Blossom2": (.85, .42, .48), "Blossom3": (.95, .68, .68), "Plaster": (.82, .72, .56), "Roof": (.50, .10, .06),
             "Cloth": (.88, .80, .66), "Glow": (1, .66, .25), "Red": (.70, .07, .05), "Cream": (.92, .80, .58), "Teal": (.06, .38, .42),
             "Yellow": (.95, .62, .08), "Rind": (.72, .55, .27), "RindHole": (.55, .33, .13), "Water": (.45, .72, .85), "Cloud": (1, 1, 1),
             "Blade3": (.62, .66, .28), "Gold1": (.55, .30, .08), "Gold2": (.78, .50, .14), "Gold3": (.92, .72, .32), "Aged": (.88, .60, .22), "Brie": (.90, .82, .62), "Carrot": (.80, .32, .08), "Door": (.22, .42, .40), "Soil": (.20, .12, .07),
             "FlagRed": (.70, .20, .14), "FlagCream": (.92, .80, .58), "FlagTeal": (.25, .52, .66), "FlagYellow": (.92, .66, .22)}.items():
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


# ---------- helpers for the pieces ----------
def bx(boxes, D, bevel=.018): return box_mesh("b", boxes, bevel if D == 0 else 0, 1)
def pick(D, *v): return v[min(D, len(v)-1)]
def turned(o, m): o.data.transform(m); return o
def staves(o, n=2):
    """Wood grain along the height of a round thing, n plank sheets around it."""
    uvl = o.data.uv_layers.active.data
    for f in o.data.polygons:
        a0 = math.atan2(f.center.y, f.center.x)
        for l in f.loop_indices:
            v = o.data.vertices[o.data.loops[l].vertex_index].co
            if abs(f.normal.z) > .9: uvl[l].uv = (v.x/3, v.y/3); continue
            d = (math.atan2(v.y, v.x)-a0+math.pi) % TAU-math.pi; uvl[l].uv = (v.z/3, (a0+d)/TAU*n)
    return o
def carve(body, holes, D):
    """Cheese holes: real dents at every level, only rounder up close."""
    c = join([ball(p, r, "RindHole", seg=pick(D, 14, 10, 6)) for *p, r in holes], "c")
    m = body.modifiers.new("h", "BOOLEAN"); m.object = c; m.operation = "DIFFERENCE"; m.solver = "EXACT"; m.material_mode = "TRANSFER"
    apply_mods(body); bpy.data.objects.remove(c); active(body); bpy.ops.object.shade_smooth_by_angle(angle=.6); return body
def solid(prof, z0, z1, mat, bevel, D):
    """A flat outline (x, y) pulled up from z0 to z1."""
    n = len(prof); V = [(x, y, z) for z in (z0, z1) for x, y in prof]
    F = [list(range(n))[::-1], list(range(n, 2*n))]+[[i, (i+1) % n, n+(i+1) % n, n+i] for i in range(n)]
    o = mesh_obj("s", V, F, [mat], [0]*len(F), smooth=False); active(o)
    bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.mesh.select_all(action="SELECT"); bpy.ops.mesh.normals_make_consistent(inside=False); bpy.ops.object.mode_set(mode="OBJECT")
    if bevel and D < 2: b = o.modifiers.new("b", "BEVEL"); b.width = bevel; b.segments = pick(D, 3, 1); b.limit_method = "ANGLE"; apply_mods(o)
    active(o); bpy.ops.object.shade_smooth_by_angle(angle=.6); return o
def disc(r, h, mat, D, loc=(0, 0, 0), bevel=.05, seg=(28, 18, 12)):
    """A cheese wheel lying flat, its foot at loc."""
    k = pick(D, *seg); o = solid([(r*math.cos(i*TAU/k), r*math.sin(i*TAU/k)) for i in range(k)], 0, h, mat, bevel, D); return moved(o, loc)
def flag(x, y, z, w, h, mat, yaw=0, droop=.0, swallow=.25):
    """Cloth on the Foliage material: the hem at the pole is still, the free end waves."""
    n = 4; V, F, U = [], [], []
    for i in range(n+1):
        t = i/n; V += [(t*w, math.sin(t*4)*.05*w, h/2-t*droop), (t*w, math.sin(t*4)*.05*w, -h/2-t*droop)]
    for i in range(n): F.append([i*2, i*2+1, i*2+3, i*2+2]); U += [(0, i/n), (0, i/n), (0, (i+1)/n), (0, (i+1)/n)]
    if swallow: V[-2] = (w*(1-swallow*.2), V[-2][1], h*.5-droop); V.append((w*(1-swallow), 0, -droop)); F[-1] = [n*2-2, n*2-1, n*2+1, n*2+2, n*2]; U = U[:-4]+[(0, .75), (0, .75), (0, 1), (0, .9), (0, 1)]
    return moved(mesh_obj("fl", V, F, [mat], [0]*len(F), U, [(0, -.5, .8)]*len(V)), (x, y, z), yaw)
def pennants(a, b, n, sag=.35, size=.3, D=0):
    """A string of small flags from a to b."""
    a, b = Vector(a), Vector(b); pos = lambda t: a.lerp(b, t)-Vector((0, 0, sag*(1-(2*t-1)**2))); V, F, U, I = [], [], [], []
    for i in range(n):
        p, q = pos((i+.14)/n), pos((i+.86)/n); k = len(V); V += [p, q, (p+q)/2-Vector((0, 0, size*1.35))]; F.append([k, k+1, k+2]); U += [(0, 0), (0, 0), (0, .8)]; I.append(i % 4)
    out = [mesh_obj("fl", V, F, ["FlagRed", "FlagCream", "FlagTeal", "FlagYellow"], I, U, [(0, 0, 1)]*len(V))]
    if D < 2: out.append(rope([pos(t) for t in np.linspace(0, 1, 7)], .014))
    return out
def rope(pts, r):
    """Three-sided string: round ones cost ten times as much and look the same."""
    V, F = [], []
    for p in pts: V += [Vector(p)+Vector((0, 0, r)), Vector(p)+Vector((r, r, -r)), Vector(p)+Vector((-r, -r, -r))]
    for i in range(len(pts)-1):
        for k in range(3): F.append([i*3+k, i*3+(k+1) % 3, i*3+3+(k+1) % 3, i*3+3+k])
    return mesh_obj("rope", V, F, ["Trunk"], [0]*len(F))
def window(D, w=.32):
    """Faces +X, middle at the origin."""
    b = [(-.05, .03, -w, w, -w, w, "Glow")]
    b += [(-.05, .08, -w-.07, -w, -w-.07, w+.07), (-.05, .08, w, w+.07, -w-.07, w+.07), (-.05, .10, -w-.10, w+.10, w, w+.08), (-.05, .13, -w-.10, w+.10, -w-.10, -w)]
    if D < 2: b += [(-.03, .06, -.02, .02, -w, w), (-.03, .06, -w, w, -.02, .02)]
    return bx(b, D, .01)
def door(D, w=.5, h=1.5):
    b = [(-.06, .05, -w, w, 0, h, "Door"), (-.06, .10, -w-.1, -w, 0, h), (-.06, .10, w, w+.1, 0, h), (-.06, .14, -w-.16, w+.16, h, h+.13), (-.06, .30, -w-.14, w+.14, -.12, .04)]
    if D < 2: b += [(.03, .09, w-.18, w-.10, h*.48, h*.55, "Iron")]+[(.04, .065, -w+.03, w-.03, z, z+.07, "Wood") for z in (h*.18, h*.78)]
    return bx(b, D, .01)
def round_wall(o, r, ang, z): return moved(o, (math.cos(ang)*r, math.sin(ang)*r, z), ang)

# ---------- cottages ----------
def wedge_house(D):
    """The big one: a wedge lying flat, point towards +X; doors on its long walls."""
    a = .62; R = 4.2; H = 2.9; arc = np.linspace(-a, a, pick(D, 14, 9, 6)); sy = lambda x: (R*.62-x)*math.tan(a)
    w = solid([(R*.62, 0)]+[(R*.62-R*math.cos(t), R*math.sin(t)) for t in arc], -.8, H, "Rind", .12, D)
    holes = [(x, s*(sy(x)+.10), z, r) for x, s, z, r in ((1.3, 1, 2.2, .30), (-.02, 1, .62, .30), (-.45, 1, 2.35, .22), (1.2, -1, .8, .3), (.1, -1, 2.35, .30), (-.3, -1, .55, .22))]
    holes += [(R*.62-R*math.cos(t), R*math.sin(t), z, r) for t, z, r in ((-.27, 1.95, .42), (.16, .95, .34), (.36, 2.2, .24))]
    parts = [carve(w, holes+[(.9, .1, H+.08, .3), (-.4, .8, H+.08, .4), (-.8, -.7, H+.08, .28)], D)]
    for s in (-1, 1):
        ang = math.atan2(s*1, math.tan(a)); on = lambda o, x, z: moved(o, (x, s*sy(x), z), ang)
        if s > 0: parts += [on(door(D), .92, 0), on(window(D), -.22, 1.42)]
        else: parts += [on(window(D), -.25, 1.35), on(window(D, .26), .85, 1.6)]
    parts += [stone_uv(cyl((-.35, -.5, H+.6), .34, .28, 1.4, "Rock", pick(D, 14, 9, 6))), cyl((-.35, -.5, H+1.45), .55, .05, .5, "Roof", pick(D, 16, 10, 7))]
    return [moved(join(parts, "w"), (0, 0, 0), -math.atan2(1, math.tan(a)))]
def wheel_house(D):
    """A whole cheese with a red cone hat."""
    r, h = 1.65, 1.9; w = disc(r, h+.8, "Brie", D, (0, 0, -.8), .10)
    hole = lambda a, z, q: (math.cos(a)*(r+.06), math.sin(a)*(r+.06), z, q)
    parts = [carve(w, [hole(.62, 1.35, .24), hole(1.75, .6, .30), hole(2.6, 1.4, .22), hole(3.6, .7, .27), hole(4.6, 1.3, .25), hole(5.5, .55, .22)], D)]
    n = pick(D, 22, 14, 9); parts += [cyl((0, 0, h+.55), r+.38, .10, 1.25, "Roof", n), cyl((0, 0, h-.02), r+.30, r+.38, .12, "Rind", n), cyl((0, 0, h+1.25), .09, .02, .35, "Yellow", 6)]
    parts += [round_wall(door(D, .42, 1.3), r-.03, 0, 0)]+[round_wall(window(D, .24), r-.03, a, 1.05) for a in (1.15, -1.15, 2.9)]
    if D < 2: parts += [stone_uv(cyl((-.75, .55, h+.85), .18, .15, 1.0, "Rock", 8)), cyl((-.75, .55, h+1.42), .27, .04, .24, "Roof", 8)]
    return parts
def slice_house(D):
    """A slice stood on its rind: an A-frame."""
    W, H, L = 1.45, 2.9, 1.5; prof = [(-W, -.7), (W, -.7), (W*.96, .22), (.10, H), (-.10, H), (-W*.96, .22)]
    b = turned(solid(prof, -L, L, "Rind", .07, D), Matrix(((0, 0, 1, 0), (1, 0, 0, 0), (0, 1, 0, 0), (0, 0, 0, 1))))
    parts = [carve(b, [(L+.05, .45, 2.0, .17), (L+.05, -.78, .85, .15), (.5, 1.02, 1.05, .26), (-.6, .62, 1.9, .22), (.1, -.72, 1.7, .25), (-.7, -1.08, .85, .22), (-L-.05, .2, 1.2, .3)], D)]
    k = math.atan2(H-.22, W*.96-.10); eave = math.hypot(H-.22, W*.96-.10)
    for s in (-1, 1):                                      # two roof boards leaning on the slopes, open near the front so the holes show
        o = bx([(-L-.12, L+.22, -.04, .05, -.10, eave+.05, "Roof")] if D == 2 else [(-L-.12+i*.31, -L+.17+i*.31, -.03, .05, eave*.52-.03*(i % 2), eave+.06, "Roof") for i in range(11)], D, .012)
        o.data.transform(Matrix.Translation((0, s*W*.97, .20)) @ Matrix.Rotation(s*(math.pi/2-k), 4, "X")); parts.append(o)
    return parts+[moved(door(D, .34, 1.15), (L-.02, 0, 0)), moved(window(D, .16), (L-.02, 0, 1.72))]
def tower(D):
    """The Cheese Hall: the landmark behind the finish."""
    n = pick(D, 26, 18, 11); parts, z = [stone_uv(cyl((0, 0, -.35), 3.15, 3.02, 1.1, "Rock", n))], -.3
    for i, (r, h) in enumerate(((2.9, 2.9), (2.25, 2.3), (1.6, 2.0))):
        w = disc(r, h, "Rind" if i % 2 == 0 else "Aged", D, (0, 0, z), .12, (28, 20, 12)); at = lambda a, dz, q: (math.cos(a)*(r+.05), math.sin(a)*(r+.05), z+h*dz, q)
        parts.append(carve(w, [at(.75+i, .7, .32), at(1.7+i, .35, .36), at(2.7+i, .68, .28), at(3.7+i, .4, .34), at(4.6+i, .72, .26), at(5.5+i, .34, .3)], D))
        z += h; parts.append(staves(cyl((0, 0, z+.05), r+.22, r+.22, .16, "Wood", n)))
        if D < 2:                                          # balcony posts
            q = [(math.cos(a)*(r+.12), math.sin(a)*(r+.12)) for a in np.arange(14 if D == 0 else 10)*TAU/(14 if D == 0 else 10)]
            if i < 2: parts.append(bx([(x-.035, x+.035, y-.035, y+.035, z+.1, z+.5) for x, y in q], 1)); parts.append(rope([(x, y, z+.5) for x, y in q+q[:1]], .035))
    parts += [cyl((0, 0, z+1.15), 2.05, .10, 2.2, "Roof", n), ball((0, 0, z+2.3), .2, "Yellow", seg=pick(D, 12, 8, 6)), moved(door(D, .7, 1.9), (2.87, 0, 0))]
    parts += [round_wall(window(D, .34), r-.03, a, zz) for r, zz, aa in ((2.9, 1.5, (.95, -.95)), (2.25, 3.9, (0, .9, -.9, 2.4)), (1.6, 5.9, (0, 1.3, -1.3))) for a in aa]
    return parts+[bx([(-.05, .05, -.05, .05, z+2.3, z+3.9)], D), flag(.05, 0, z+3.45, 1.7, .75, "FlagRed", math.pi*.62)]

# ---------- props ----------
def cheese_wheel(D, r=.42, h=.26, loc=(0, 0, 0)): return disc(r, h, "Cheese", D, loc, .035, (18, 12, 8))
def cheese_wedge(D, k=1, loc=(0, 0, 0), yaw=0):
    o = solid([(.45, 0)]+[(.45-.9*math.cos(t), .9*math.sin(t)) for t in np.linspace(-.42, .42, pick(D, 7, 5, 3))], 0, .42, "Cheese", .02, D)
    if D < 2: o = carve(o, [(.0, .22, .3, .09), (-.25, -.33, .18, .10), (-.15, .02, .44, .11)], D+1)
    return moved(o, loc, yaw, k)
def crate(D):
    s, h = .42, .62
    b = [(-s+.03, s-.03, -s+.03, s-.03, .03, h-.14)]+[(x-.05, x+.05, y-.05, y+.05, 0, h) for x in (-s, s) for y in (-s, s)]
    if D < 2: b += [(-s, s, y-.035, y+.035, z, z+.13) for y in (-s, s) for z in (.05, h-.17)]+[(x-.035, x+.035, -s, s, z, z+.13) for x in (-s, s) for z in (.05, h-.17)]
    return [bx(b, D), cheese_wedge(D, .62, (-.08, .12, h-.16), .5), cheese_wedge(D, .55, (.10, -.18, h-.15), 2.6)]
def barrel(D):
    n = pick(D, 14, 10, 7); parts = [staves(cyl((0, 0, .21), .27, .34, .42, "Wood", n)), staves(cyl((0, 0, .63), .34, .27, .42, "Wood", n))]
    return parts+([cyl((0, 0, z), r, r, .06, "Iron", n) for z, r in ((.16, .325), (.68, .345))] if D < 2 else [])
def stack(D):
    """Cheeses waiting on a pallet."""
    return [bx([(-.55, .55, y-.09, y+.09, .08, .14) for y in (-.42, -.14, .14, .42)]+[(x-.05, x+.05, -.5, .5, 0, .08) for x in (-.45, .45)], D) if D < 2 else bx([(-.55, .55, -.5, .5, 0, .14)], D),
            cheese_wheel(D, .50, .28, (0, 0, .14)), cheese_wheel(D, .47, .26, (.05, .03, .42)), cheese_wheel(D, .40, .24, (-.04, -.03, .68))]
def rack(D):
    """Cheeses ripening on shelves, under a little roof."""
    b = [(x-.05, x+.05, y-.05, y+.05, 0, 1.9) for x in (-.35, .35) for y in (-1.2, 1.2)]+[(-.38, .38, -1.25, 1.25, z, z+.06) for z in (.25, .8, 1.35)]+[(-.62, .62, -1.42, 1.42, 1.9, 1.98, "Roof")]
    wheels = [cheese_wheel(max(D, 1), .30, .20, (0, y, z+.06)) for z in (.25, .8, 1.35) for y in ((-.8, 0, .8) if D < 2 else (-.55, .55))]
    return [bx(b, D)]+wheels
def fence(D, n=2):
    """n sections of 1.2 m along Y, a little crooked on purpose."""
    b = []; L = n*1.2
    for i in range(n+1): y = -L/2+i*1.2; b.append((-.05, .05, y-.055, y+.055, -.25, .74+.07*((i*7) % 3-1)))
    for i in range(n):
        y = -L/2+i*1.2; b += [(-.075, -.035, y-.04, y+1.24, z, z+.10) for z in (.24, .50)]
    return [bx(b, D)]
def arrow(y0, y1, z, h, back=.05):
    """A pointed board along Y."""
    s = 1 if y1 > y0 else -1; return turned(solid([(y0, 0), (y1-s*.16, 0), (y1, h/2), (y1-s*.16, h), (y0, h)], 0, .06, "Wood", 0, 2), Matrix.Translation((back, 0, z)) @ Matrix(((0, 0, 1, 0), (1, 0, 0, 0), (0, 1, 0, 0), (0, 0, 0, 1))))
def signpost(D):
    return [bx([(-.06, .06, -.06, .06, -.3, 2.0)], D), arrow(-.25, .85, 1.45, .28), arrow(.2, -.8, 1.08, .26), cheese_wedge(D, .5, (0, 0, 2.0), .4)]
def text(body, size, mat, D, loc, depth=.02):
    """Reads from +X."""
    c = bpy.data.curves.new("t", "FONT"); c.body = body; c.size = size; c.extrude = depth; c.align_x = "CENTER"; c.align_y = "CENTER"; c.space_character = 1.12; c.resolution_u = pick(D, 3, 1)
    t = bpy.data.objects.new("t", c); S.collection.objects.link(t); active(t); bpy.ops.object.convert(target="MESH"); t = bpy.context.object
    t.data.materials.clear(); t.data.materials.append(M[mat]); return turned(t, Matrix.Translation(loc) @ Matrix(((0, 0, 1, 0), (1, 0, 0, 0), (0, 1, 0, 0), (0, 0, 0, 1))))
def welcome(D):
    """The village sign."""
    b = [(-.09, .09, y-.09, y+.09, -.4, 2.75) for y in (-1.7, 1.7)]+[(-.05, .05, -1.95, 1.95, 1.35+i*.36, 1.69+i*.36, "Cream") for i in range(3)]+[(-.30, .30, -2.15, 2.15, 2.62, 2.72, "Roof")]
    parts = [bx(b, D), cheese_wedge(D, 1.1, (0, 0, 2.72), 1.2)]
    return parts+([text("SKY", .62, "RindHole", D, (.06, 0, 2.17), .03), text("MEADOWS", .62, "RindHole", D, (.06, 0, 1.66), .03)] if D < 2 else [bx([(.04, .07, -.6, .6, 2.03, 2.31, "RindHole"), (.04, .07, -1.5, 1.5, 1.54, 1.82, "RindHole")], D)])
def lamp(D):
    b = [(-.05, .05, -.05, .05, -.3, 1.75), (-.03, .40, -.03, .03, 1.62, 1.69), (.24, .48, -.12, .12, 1.12, 1.16, "Iron"), (.24, .48, -.12, .12, 1.44, 1.49, "Iron"), (.27, .45, -.09, .09, 1.16, 1.44, "Glow")]
    return [bx(b+([(.35, .37, -.01, .01, 1.49, 1.63, "Iron")] if D < 2 else []), D)]
def garden(D):
    """A raised bed with carrots, cabbages and pumpkins."""
    w, l = .75, 1.35; b = [(-w, w, -l, l, -.15, .10, "Soil"), (-w-.08, -w, -l-.08, l+.08, -.2, .2), (w, w+.08, -l-.08, l+.08, -.2, .2), (-w, w, -l-.08, -l, -.2, .2), (-w, w, l, l+.08, -.2, .2)]
    parts = [bx(b, D)]; V, F, N, U, I = [], [], [], [], []
    for row, x in enumerate((-.48, 0, .48)):
        for i in range(pick(D, 5, 5, 3)):
            y = -l+.3+i*(2*l-.6)/(pick(D, 5, 5, 3)-1)
            if row == 1: parts.append(ball((x, y, .20), (.17, .17, .13), "Leaf3", seg=pick(D, 10, 8, 6))); parts[-1].data.uv_layers.active.data.foreach_set("uv", [0]*2*len(parts[-1].data.loops))   # cabbages do not wave
            elif row == 2 and i % 2 == 0: parts.append(ball((x, y, .19), (.16, .16, .12), "Carrot", seg=pick(D, 10, 8, 6)))
            else:                                          # carrot tops: three broad leaves
                if D < 2: parts.append(cyl((x, y, .11), .05, .035, .07, "Carrot", 6))
                for k in range(3):
                    a = k*TAU/3+i; c, s = math.cos(a), math.sin(a); j = len(V)
                    V += [(x-s*.02, y+c*.02, .12), (x+s*.02, y-c*.02, .12), (x+c*.13+s*.05, y+s*.13-c*.05, .34), (x+c*.13-s*.05, y+s*.13+c*.05, .34)]; F.append([j, j+1, j+2, j+3]); U += [(0, 0), (0, 0), (0, .8), (0, .8)]; I.append(0)
    return parts+[mesh_obj("tops", V, F, ["Leaf2"], I, U, [(0, 0, 1)]*len(V))]
def cart(D):
    """A hand cart with a cheese on it."""
    b = [(-.75, .55, -.42, .42, .42, .50), (-.75, .55, -.46, -.40, .50, .74), (-.75, .55, .40, .46, .50, .74), (-.80, -.74, -.46, .46, .50, .74), (.5, 1.35, -.36, -.30, .46, .52), (.5, 1.35, .30, .36, .46, .52), (1.29, 1.35, -.36, .36, .46, .52), (.48, .56, -.04, .04, 0, .44)]
    n = pick(D, 16, 11, 8); wh = [staves(cyl((-.2, s*.54, .36), .36, .36, .08, "Wood", n, (math.pi/2, 0, 0))) for s in (-1, 1)]+([cyl((-.2, s*.59, .36), .10, .10, .06, "Iron", 8, (math.pi/2, 0, 0)) for s in (-1, 1)] if D < 2 else [])
    return [bx(b, D), cheese_wheel(D, .38, .28, (-.25, 0, .50))]+wh
def well(D):
    n = pick(D, 16, 11, 8); o = [stone_uv(cyl((0, 0, .2), .72, .66, .85, "Rock", n)), cyl((0, 0, .63), .52, .52, .03, "Teal", n)]
    return o+[bx([(-.05, .05, y-.05, y+.05, .3, 1.75) for y in (-.6, .6)]+([(-.04, .04, -.6, .6, 1.42, 1.50)] if D < 2 else []), D), cyl((0, 0, 1.98), .95, .05, .62, "Roof", 4 if D else 4, (0, 0, math.pi/4))]
def flagpole(D, mat="FlagRed"): return [bx([(-.045, .045, -.045, .045, -.3, 3.3)], D), ball((0, 0, 3.36), .09, "Yellow", seg=pick(D, 8, 6)), flag(.05, 0, 2.95, 1.05, .52, mat, 2.2)]
def stall(D):
    """Market stall, counter towards +X."""
    b = [(x-.05, x+.05, y-.05, y+.05, -.2, z) for x, z in ((-.6, 2.15), (.6, 1.8)) for y in (-1.15, 1.15)]+[(.32, .72, -1.15, 1.15, .72, .80), (.60, .66, -1.1, 1.1, .1, .72, "Cream")]
    aw = [(-.75, .95, -1.35+i*.45, -.90+i*.45, 0, .05, ("Red", "Cream")[i % 2]) for i in range(6)]; a = turned(bx(aw, 2), Matrix.Translation((0, 0, 2.0)) @ Matrix.Rotation(.29, 4, "Y"))
    return [bx(b, D), a, cheese_wheel(D, .22, .16, (.5, -.7, .80)), cheese_wheel(D, .20, .15, (.5, -.22, .80)), cheese_wedge(D, .42, (.5, .35, .80), 1.3), cheese_wedge(D, .42, (.5, .8, .80), 1.9)]
def great_wheel(D):
    """Landmark: an ancient cheese, half sunk, with a hole big enough to walk through."""
    o = turned(disc(3.0, 1.5, "Aged", D, (0, 0, -.75), .16, (36, 24, 14)), Matrix.Translation((0, 0, 1.7)) @ Matrix.Rotation(.10, 4, "X") @ Matrix.Rotation(math.pi/2, 4, "Y"))
    c = cyl((0, -.35, .75), 1.15, 1.15, 4, "RindHole", pick(D, 26, 18, 12), (0, math.pi/2, 0)); m = o.modifiers.new("h", "BOOLEAN"); m.object = c; m.operation = "DIFFERENCE"; m.solver = "EXACT"; m.material_mode = "TRANSFER"; apply_mods(o); bpy.data.objects.remove(c)
    side = [(s*.80, y, z, r) for s in (-1, 1) for y, z, r in ((1.6, 1.9, .42), (.5, 3.4, .36), (-1.5, 3.1, .48), (1.9, 3.0, .26), (-2.2, 1.6, .30), (-.5, 4.1, .24))]
    return [carve(o, side+[(.1, 1.9, 4.05, .34), (-.2, -2.4, 3.5, .38)], D)]
def treehouse(D):
    """Built round a trunk at the origin: deck, slice hut, ladder, lamp."""
    n = pick(D, 14, 10, 8); parts = [staves(cyl((0, 0, 2.35), 1.75, 1.75, .14, "Wood", n), 3)]
    for a in np.arange(4)*TAU/4+.4: parts.append(rope([(math.cos(a)*.15, math.sin(a)*.15, 1.3), (math.cos(a)*1.4, math.sin(a)*1.4, 2.3)], .07))
    hut = join(slice_house(max(D, 1)), "hut"); parts.append(moved(hut, (.55, 0, 2.42), 0, .62))
    parts.append(bx([(1.72, 1.80, y-.04, y+.04, -.3, 2.6) for y in (-.95, -.45)]+[(1.72, 1.80, -.95, -.45, z, z+.06) for z in np.arange(.15, 2.4, .32 if D < 2 else .64)], D))
    if D < 2: q = [(math.cos(a)*1.66, math.sin(a)*1.66) for a in np.linspace(.35, TAU-.75, 12)]; parts += [bx([(x-.03, x+.03, y-.03, y+.03, 2.4, 2.85) for x, y in q], 1), rope([(x, y, 2.85) for x, y in q], .03)]
    return parts
def stones(D, n=5, step=.72):
    """A stepping-stone path along +X from the origin."""
    out = []
    for i in range(n):
        k = 7 if D < 2 else 5; r = .24+.05*((i*5) % 3-1); prof = [(i*step+r*math.cos(j*TAU/k+i)*(1+.12*math.sin(j*2+i)), .12*math.sin(i*2.1)+r*.85*math.sin(j*TAU/k+i)) for j in range(k)]
        out.append(stone_uv(solid(prof, -.12, .05, "Rock", .02 if D == 0 else 0, D)))
    return out
def garland(D, w=5.0):
    """Two poles and a string of flags."""
    return [bx([(-.06, .06, y-.06, y+.06, -.4, 2.9) for y in (-w/2, w/2)], D)]+[ball((0, y, 2.98), .11, "Yellow", seg=pick(D, 8, 6)) for y in (-w/2, w/2)]+pennants((0, -w/2, 2.8), (0, w/2, 2.8), pick(D, 9, 9, 5), .45, .3, D)
def mill_tower(D):
    """Plaster windmill. Unity mounts the turning sails on its axle."""
    n = pick(D, 32, 20, 11); parts = [cyl((0, 0, 2.8), 1.9, 1.25, 6, "Plaster", n), stone_uv(cyl((0, 0, -.05), 2.12, 2.0, 1.3, "Rock", n)), cyl((0, 0, 6.6), 1.65, .06, 1.9, "Roof", n),
             staves(cyl((0, 0, 5.72), 1.42, 1.42, .16, "Wood", n)), staves(cyl((0, 0, 3.0), 1.68, 1.66, .14, "Wood", n)), cyl((1.55, 0, 5.1), .16, .16, 1.0, "Wood", pick(D, 12, 8, 6), (0, math.pi/2, 0))]
    parts += [moved(door(D, .5, 1.6), (1.80, 0, .55)), bx([(1.7, 2.6, -.6, .6, .25, .42), (1.7, 3.0, -.6, .6, -.2, .22)], D)]
    return parts+[round_wall(window(D, .28), r, a, z) for a, z, r in ((0, 3.75, 1.52), (2.0, 2.2, 1.70), (-1.9, 4.2, 1.44), (1.1, 4.4, 1.42))]
def gateway(D):
    """The finish: a cheese rind arch on pillars of stacked wheels. Built towards +X, turned to meet the rider. Opening 6.8 m wide, 5.6 m high."""
    k = pick(D, 26, 16, 9); up = Matrix(((0, 0, 1, 0), (1, 0, 0, 0), (0, 1, 0, 0), (0, 0, 0, 1))); z0 = 2.2; ri, ro = 3.45, 4.75
    ring = [(ro*math.cos(t), z0+ro*math.sin(t)) for t in np.linspace(0, math.pi, k)]+[(ri*math.cos(t), z0+ri*math.sin(t)) for t in np.linspace(math.pi, 0, k)]
    at = lambda a, x, r, q: (x, math.cos(a)*r, z0+math.sin(a)*r, q)
    arch = carve(turned(solid(ring, -.5, .5, "Cheese", .09, D), up), [at(a, x, r, q) for x in (-.55, .55) for a, r, q in ((.32, 4.2, .30), (.72, 3.95, .20), (1.02, 4.3, .34), (1.42, 3.9, .22), (1.80, 4.25, .28), (2.22, 4.0, .36), (2.62, 4.3, .20), (2.9, 4.0, .26))]+[at(a, .05, ro+.08, .34) for a in (.5, 1.25, 2.0, 2.7)], D)
    parts = [arch]
    for s in (-1, 1):
        z = 0
        for i, (r, h) in enumerate(((.72, .62), (.66, .56), (.70, .54), (.64, .50))): parts.append(disc(r, h, ("Rind", "Cheese")[i % 2], D, (0, s*4.1, z), .06, (24, 14, 9))); z += h
        parts += [moved(door(D, .20, .52), (.70, s*4.1, .02)), moved(window(D, .13), (.68, s*4.1, 1.42)), bx([(-.035, .035, s*3.45-.035, s*3.45+.035, z0+3.2, z0+4.9)], D), flag(0, s*3.45, z0+4.6, 1.25, .55, ("FlagTeal", "FlagRed")[s > 0], math.pi*.5)]
    parts += [cheese_wedge(D, 1.7, (.25, 0, z0+ro-.06), .3)]
    b = [(-.05, .05, -2.45, 2.45, 3.62, 4.72, "Scarf"), (-.08, .08, -2.6, 2.6, 4.70, 4.84)]+[(-.06, .06, y-.03, y+.03, 4.8, 5.45, "Iron") for y in (-1.7, 1.7)]
    if D < 2: b += [(-.065, .065, -2.45+i*.35, -2.45+(i+1)*.35, 3.62+.11*(i % 2), 3.73+.11*(i % 2), "Cream") for i in range(14)]
    return [turned(join(parts+[bx(b, D), text("FINISH", .92, "Cream", min(D, 1), (.065, 0, 4.28))], "g"), Matrix.Rotation(math.pi, 4, "Z"))]
KIT = {f.__name__: f for f in (wedge_house, wheel_house, slice_house, tower, crate, barrel, stack, rack, fence, signpost, welcome, lamp, garden, cart, well, flagpole, stall, great_wheel, treehouse, stones, garland, mill_tower, gateway)}
def piece(name, D, *args):
    """One joined kit piece; its dice are its own, so every level of detail uses the same ones."""
    keep = random.getstate(); random.seed(sum(map(ord, name))); o = join(KIT[name](D, *args), name); random.setstate(keep); return o
