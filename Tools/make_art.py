"""blender -b --python Tools/make_art.py : textures, FBX meshes, .blend and preview renders into Art/."""
import bpy, math, random, sys, pathlib
import numpy as np
from mathutils import Vector, Matrix
ROOT = pathlib.Path(__file__).resolve().parent.parent
ART = ROOT/"Art"; sys.path.insert(0, str(ROOT/"Tools"))
import level
random.seed(7); rng = np.random.default_rng(7)
bpy.ops.wm.read_factory_settings(use_empty=True)
S = bpy.context.scene

# ---------- textures (tileable) ----------
N = 1024
def noise(fx, fy):
    """Tileable smooth noise with fx, fy cells, range 0..1."""
    g = rng.random((fy, fx))
    def ax(f):
        t = np.arange(N)*f/N; i = t.astype(int); u = t-i
        return i % f, (i+1) % f, u*u*(3-2*u)
    x0, x1, u = ax(fx); y0, y1, v = ax(fy); v = v[:, None]
    return (g[y0][:, x0]*(1-u)+g[y0][:, x1]*u)*(1-v)+(g[y1][:, x0]*(1-u)+g[y1][:, x1]*u)*v
def save(name, rgb):
    h, w = rgb.shape[:2]; im = bpy.data.images.new(name, w, h)
    a = np.ones((h, w, 4), np.float32); a[..., :3] = np.clip(rgb, 0, 1)
    im.pixels.foreach_set(a.ravel()); im.filepath_raw = str(ART/f"{name}.png"); im.file_format = "PNG"; im.save()
    return im
def normal(h, k):
    dx = (np.roll(h, -1, 1)-np.roll(h, 1, 1))*k; dy = (np.roll(h, -1, 0)-np.roll(h, 1, 0))*k
    n = np.dstack([-dx, -dy, np.ones_like(h)]); n /= np.linalg.norm(n, axis=2, keepdims=True)
    return n*.5+.5
def mix(a, b, t): return np.array(a)*(1-t[..., None])+np.array(b)*t[..., None]
# Hand-painted look: broad soft strokes, almost no per-pixel noise. Colours below are sRGB, from the Phase 01 palette.
def rgb(h): return tuple(int(h[i:i+2], 16)/255 for i in (1, 3, 5))
def soft(t, lo=0, hi=1): t = np.clip((t-lo)/(hi-lo), 0, 1); return t*t*(3-2*t)
ROWS = 8                                                  # T_Wood is 8 plank strips, each with its own tone
row = np.arange(N)*ROWS//N; within = (np.arange(N)*ROWS/N % 1)[:, None]
strokes = noise(3, 40)*.6+noise(7, 72)*.4                 # long brush strokes along the plank
wave = within*2.6+noise(3, 16)*1.5+rng.random(ROWS)[row][:, None]
lines = soft(np.abs((wave % 1)-.5)*2, .80, 1)*soft(noise(5, 24), .35, .75)      # a few soft painted grain lines
edge = soft(np.minimum(within, 1-within), 0, .16)
tone = np.linspace(-1, 1, ROWS)[rng.permutation(ROWS)][row][:, None]
wood = mix(rgb("#A58467"), rgb("#C2A58A"), soft(strokes, .2, .8))
wood = wood*(1+.065*tone-.17*lines-.13*(1-edge)*(within < .5)+.07*(1-edge)*(within > .5))[..., None]
wood[..., 2] += .02*tone                                  # some planks a touch cooler
save("T_Wood", wood); save("T_Wood_N", normal(strokes*.35+edge*.9-lines*.35, 5))
up = np.linspace(0, 1, N)[:, None]                        # T_Rock runs once from an island's foot (0) to its rim (1)
patch = noise(6, 7)*.65+noise(13, 15)*.35
strata = .5+.5*np.sin(2*np.pi*(up*7+noise(4, 3)*1.3))
keep, rng = rng, np.random.default_rng(8)                  # own dice, so the textures painted after this one stay the same
fine = noise(48, 44)*.6+noise(110, 100)*.4; rng = keep
# 1024 x 2048: 8 m around by about 16 m down is 128 texels per metre both ways, like the grass and wood beside it
rk = np.clip(np.repeat(up*.62+patch*.30+strata*.12-.02, 2, 0)+(np.vstack([fine, fine])-.5)*.12, 0, 1)
stone = mix(rgb("#5F5660"), rgb("#827365"), soft(rk, 0, .5)); stone = stone*(1-soft(rk, .5, 1))[..., None]+np.array(rgb("#A89781"))*soft(rk, .5, 1)[..., None]
save("T_Rock", stone)
gr = noise(4, 4)*.6+noise(11, 11)*.4
save("T_Grass", mix(rgb("#86AE62"), rgb("#A9CC80"), soft(gr, .2, .8)))
ch = noise(5, 5)*.65+noise(12, 12)*.35
save("T_Cheese", mix(rgb("#F0A62C"), rgb("#F9C548"), soft(ch, .2, .8))); save("T_Cheese_N", normal(ch, 5))

# ---------- materials (names are the slot names Unreal looks up) ----------
def mat(name, col, rough=.6, tex=None):
    m = bpy.data.materials.new(name); m.use_nodes = True
    nt = m.node_tree; b = next(n for n in nt.nodes if n.type == "BSDF_PRINCIPLED")
    b.inputs["Base Color"].default_value = (*col, 1); b.inputs["Roughness"].default_value = rough
    m.diffuse_color = (*col, 1)
    if tex:
        t = nt.nodes.new("ShaderNodeTexImage"); t.image = bpy.data.images[tex]
        nt.links.new(t.outputs[0], b.inputs["Base Color"])
    return m
M = {n: mat(n, *a) for n, a in {
    "Wood": ((.5, .3, .15), .75, "T_Wood"), "Cheese": ((1, .7, .2), .45, "T_Cheese"),
    "CheeseHole": ((.80, .36, .05), .6), "Fur": ((.33, .30, .30), .9), "Belly": ((.80, .72, .64), .9),
    "Pink": ((.85, .38, .38), .6), "Black": ((.01, .01, .012), .15), "White": ((.9, .9, .9), .3),
    "Scarf": ((.65, .04, .04), .8), "Iron": ((.05, .05, .06), .5)}.items()}

# ---------- helpers ----------
def active(o):
    bpy.ops.object.select_all(action="DESELECT"); o.select_set(True); bpy.context.view_layer.objects.active = o
def apply_mods(o):
    active(o)
    for m in list(o.modifiers): bpy.ops.object.modifier_apply(modifier=m.name)
def ball(loc, r, m, rot=(0, 0, 0), seg=32):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=seg, ring_count=seg//2, location=loc, rotation=rot)
    o = bpy.context.object; o.scale = r if isinstance(r, tuple) else (r,)*3
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    o.data.materials.append(M[m]); bpy.ops.object.shade_smooth(); return o
def join(objs, name):
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs: o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    if len(objs) > 1: bpy.ops.object.join()
    o = bpy.context.object; o.name = o.data.name = name; return o
def tube(pts, r0, r1, m):
    c = bpy.data.curves.new("t", "CURVE"); c.dimensions = "3D"; c.bevel_depth = 1; c.bevel_resolution = 4; c.use_fill_caps = True
    s = c.splines.new("NURBS"); s.points.add(len(pts)-1); s.use_endpoint_u = True; s.order_u = min(4, len(pts))
    for i, p in enumerate(pts):
        s.points[i].co = (*p, 1); s.points[i].radius = r0+(r1-r0)*i/(len(pts)-1)
    o = bpy.data.objects.new("t", c); S.collection.objects.link(o); active(o)
    bpy.ops.object.convert(target="MESH"); o = bpy.context.object
    o.data.materials.clear(); o.data.materials.append(M[m]); bpy.ops.object.shade_smooth(); return o
def uv(o):
    active(o); bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.smart_project(angle_limit=1.15, island_margin=.01); bpy.ops.object.mode_set(mode="OBJECT")
def export(o):
    active(o)
    bpy.ops.export_scene.fbx(filepath=str(ART/f"{o.name}.fbx"), use_selection=True, object_types={"MESH"},
                             mesh_smooth_type="FACE", bake_anim=False)

# ---------- cheese wheel: axle along Y, origin at the centre, radius .5 m ----------
bpy.ops.mesh.primitive_cylinder_add(vertices=96, radius=.5, depth=.42, rotation=(math.pi/2, 0, 0))
cheese = bpy.context.object; bpy.ops.object.transform_apply(rotation=True); cheese.data.materials.append(M["Cheese"])
b = cheese.modifiers.new("b", "BEVEL"); b.width = .05; b.segments = 5; b.limit_method = "ANGLE"; apply_mods(cheese)
cut, placed = [], []
for side in (-1, 1):
    n = 0
    while n < 9:
        r = random.uniform(.035, .085); a = random.uniform(0, math.tau); d = random.uniform(.05, .37)
        p = Vector((math.cos(a)*d, side*.225, math.sin(a)*d))
        if all((p-q).length > r+s+.02 for q, s in placed):
            placed.append((p, r)); cut.append(ball(p, r, "CheeseHole", seg=24)); n += 1
for i in range(9):
    a = i*math.tau/9+random.uniform(-.15, .15)
    cut.append(ball((math.cos(a)*.515, random.uniform(-.09, .09), math.sin(a)*.515), random.uniform(.04, .07), "CheeseHole", seg=24))
cutter = join(cut, "cutter")
bo = cheese.modifiers.new("h", "BOOLEAN"); bo.object = cutter; bo.operation = "DIFFERENCE"; bo.solver = "EXACT"; bo.material_mode = "TRANSFER"
apply_mods(cheese); bpy.data.objects.remove(cutter)
cheese = join([cheese], "SM_Cheese"); bpy.ops.object.shade_smooth_by_angle(angle=.6); uv(cheese)

# ---------- mouse: faces +X, origin at its seat ----------
fur = [ball((-.02, 0, .17), (.15, .145, .19), "Fur"), ball((.05, 0, .42), (.145, .135, .125), "Fur"),
       ball((.17, 0, .39), (.09, .065, .06), "Fur")]
for y in (-1, 1):
    fur += [ball((.05, y*.12, .07), (.10, .06, .075), "Fur"), ball((-.02, y*.125, .55), (.03, .10, .10), "Fur")]
    fur += [tube([(.05, y*.12, .27), (.13, y*.15, .20), (.18, y*.09, .19)], .038, .026, "Fur")]
fur = join(fur, "fur")
r = fur.modifiers.new("r", "REMESH"); r.mode = "VOXEL"; r.voxel_size = .009; r.use_smooth_shade = True
s = fur.modifiers.new("s", "SMOOTH"); s.iterations = 8; s.factor = .5
d = fur.modifiers.new("d", "DECIMATE"); d.ratio = .35; apply_mods(fur)
parts = [fur, ball((.045, 0, .17), (.105, .10, .145), "Belly"), ball((.262, 0, .40), .024, "Pink"),
         tube([(-.14, 0, .06), (-.28, .02, .03), (-.38, .10, .10), (-.42, .06, .24), (-.50, -.03, .30)], .022, .007, "Pink")]
for y in (-1, 1):
    parts += [ball((.012, y*.128, .553), (.012, .075, .077), "Pink"),
              ball((.155, y*.068, .455), (.022, .025, .032), "Black"), ball((.174, y*.062, .468), .008, "White", seg=12),
              ball((.13, y*.115, .015), (.075, .035, .022), "Pink"), ball((.185, y*.085, .19), .027, "Pink")]
    parts += [tube([(.20, y*.045, .39+k*.012), (.21, y*.13, .395+k*.03), (.19, y*.20, .39+k*.05)], .0022, .001, "Black") for k in (-1, 0, 1)]
bpy.ops.mesh.primitive_torus_add(location=(.01, 0, .318), major_radius=.112, minor_radius=.032, rotation=(0, .12, 0))
t = bpy.context.object; t.data.materials.append(M["Scarf"]); bpy.ops.object.shade_smooth()
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
parts += [t, tube([(-.10, .03, .32), (-.20, .06, .33), (-.29, .04, .29), (-.37, .07, .31)], .032, .022, "Scarf")]
mouse = join(parts, "SM_Mouse")
mouse.data.transform(Matrix.Diagonal((1.15, 1.15, 1.15, 1))); uv(mouse)

# ---------- plank platforms: length X, origin at centre of the top face ----------
def slab(verts, x0, x1, y0, y1, z0, z1, faces, uvs):
    i = len(verts); o = random.random(); strip = random.randrange(ROWS)
    verts += [(x, y, z) for x in (x0, x1) for y in (y0, y1) for z in (z0, z1)]
    d = (x1-x0, y1-y0, z1-z0); ax = d.index(max(d)); lo = (x0, y0, z0)
    across = sum(d)-d[ax]
    for f in ((0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)):
        faces.append([i+k for k in f])
        for k in f:
            q = [verts[i+k][j]-lo[j] for j in range(3)]
            uvs.append((q[ax]/3+o, (strip+.03+.94*(sum(q)-q[ax])/across)/ROWS))   # grain along the longest side
def box_mesh(name, boxes, bevel=.012, segments=2):
    """boxes: (x0, x1, y0, y1, z0, z1[, material])"""
    V, F, U, mats, idx = [], [], [], [], []
    for bx in boxes:
        m = bx[6] if len(bx) > 6 else "Wood"
        if m not in mats: mats.append(m)
        slab(V, *bx[:6], F, U); idx += [mats.index(m)]*6
    me = bpy.data.meshes.new(name); me.from_pydata(V, [], F)
    for m in mats: me.materials.append(M[m])
    me.polygons.foreach_set("material_index", idx)
    l = me.uv_layers.new(); l.data.foreach_set("uv", np.array(U).ravel()); me.validate()
    o = bpy.data.objects.new(name, me); S.collection.objects.link(o)
    if bevel: bv = o.modifiers.new("b", "BEVEL"); bv.width = bevel; bv.segments = segments; apply_mods(o)
    return o
def platform(p, lod=0):                                    # LOD1: one bevel step, plain bolts. LOD2: plain planks, no bolts.
    L, W, T = p["L"]/100, p["W"]/100, level.THICK/100
    n = round(L/.4); w = L/n; bs, bolts = [], []
    for i in range(n):                                    # deck planks across the path, all flush on top
        j = random.uniform(0, .06) if W > 3 else 0
        bs.append((-L/2+i*w+.008, -L/2+(i+1)*w-.008, -W/2+j, W/2-j, -.10, 0))
        for y in (-W/2+j+.12, W/2-j-.12): bolts.append((-L/2+(i+.5)*w-.022, -L/2+(i+.5)*w+.022, y-.022, y+.022, -.02, .006, "Iron"))
    bs += [(-L/2+.1, L/2-.1, y-.09, y+.09, -T, -.10) for y in (-W/2+.25, W/2-.25)]
    bs += [(-L/2+.02, L/2-.02, y-.03, y+.03, -.30, -.025) for y in (-W/2, W/2)]              # side boards
    bs += [(x-.10, x+.10, -W/2+.1, W/2-.1, -T+.02, -.22) for x in np.linspace(-L/2+.6, L/2-.6, max(2, round(L/3)))]
    name = level.mesh_name(p)+(f"_LOD{lod}" if lod else "")
    return join([box_mesh(name, bs, (.028, .028, 0)[lod], 2-lod)]+([box_mesh("bolts", bolts, 0 if lod else .006)] if lod < 2 else []), name)   # soft rounded planks
P = level.platforms(); meshes = {}
for p in P:
    if level.mesh_name(p) in meshes: continue
    dice = random.getstate(); meshes[level.mesh_name(p)] = platform(p); after = random.getstate()
    for lod in (1, 2): random.setstate(dice); o = platform(p, lod); meshes[o.name] = o      # same dice: the same planks
    random.setstate(after)

for o in [cheese, mouse, *meshes.values()]: export(o)
print("TRIS", {o.name: sum(len(f.vertices)-2 for f in o.data.polygons) for o in (cheese, mouse)},
      "MOUSE", [round(x, 2) for x in mouse.dimensions], "CHEESE", [round(x, 2) for x in cheese.dimensions])

# ---------- preview scene ----------
for o in meshes.values(): o.hide_render = True; o.hide_set(True)
def place(o, p, dz=0):
    c = o.copy(); S.collection.objects.link(c); c.hide_render = False
    x, y, z = p["pos"]; c.location = (x/100, -y/100, z/100+dz)  # Unreal Y is mirrored
    c.rotation_euler = (0, -math.radians(p["pitch"]), -math.radians(p["yaw"])); return c
for p in P: place(meshes[level.mesh_name(p)], p)
cheese.location = (0, 0, .5); mouse.location = (0, 0, .985)
w = bpy.data.worlds.new("w"); S.world = w; w.use_nodes = True
bg = next(n for n in w.node_tree.nodes if n.type == "BACKGROUND"); bg.inputs[0].default_value = (.32, .58, .95, 1); bg.inputs[1].default_value = .9
sun = bpy.data.objects.new("sun", bpy.data.lights.new("sun", "SUN")); sun.data.energy = 3.5; sun.data.angle = .02
sun.rotation_euler = (.7, .35, .5); S.collection.objects.link(sun)
cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam")); S.collection.objects.link(cam); S.camera = cam; cam.data.clip_end = 2000
S.render.engine = "BLENDER_EEVEE" if "BLENDER_EEVEE" in {i.identifier for i in S.render.bl_rna.properties["engine"].enum_items} else "BLENDER_EEVEE_NEXT"
S.view_settings.view_transform = "Standard"
def shot(name, pos, look, lens, res):
    cam.location = pos; cam.rotation_euler = (Vector(look)-Vector(pos)).to_track_quat("-Z", "Y").to_euler()
    cam.data.lens = lens; S.render.resolution_x, S.render.resolution_y = res
    S.render.filepath = str(ART/f"preview_{name}.png"); bpy.ops.render.render(write_still=True)
shot("character", (3.2, -2.6, 1.7), (0, 0, .85), 60, (900, 900))
shot("back", (-3.6, 1.6, 2.0), (0, 0, .85), 60, (900, 900))
shot("gameplay", (-5.4, 0, 2.9), (3, 0, .9), 24, (1280, 720))
xs = [p["pos"][0]/100 for p in P]; ys = [-p["pos"][1]/100 for p in P]
cx, cy = (min(xs)+max(xs))/2, (min(ys)+max(ys))/2
shot("level", (cx-75, cy+25, 85), (cx, cy, 0), 32, (1280, 720))
bpy.ops.wm.save_as_mainfile(filepath=str(ART/"cheese.blend"))
