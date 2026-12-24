"""Small pictures of the looks for the wardrobe, 192 px like those from UiArt.RenderLooks, but without Unity. Run make_cosmetics.py first.
blender -b --python Tools/make_looks.py [-- OUT_FOLDER id ...]      writes UnityCheese/Assets/UI/Sprites/look_*.png; never the seven from phase 11"""
import bpy, math, pathlib, sys, tempfile
import numpy as np
from mathutils import Vector
A_ = pathlib.Path(__file__).resolve().parent.parent/"UnityCheese/Assets"; ART, LOOKS, OUT = A_/"Art", A_/"Resources/Looks", A_/"UI/Sprites"; TMP = pathlib.Path(tempfile.mkdtemp())
args = sys.argv[sys.argv.index("--")+1:] if "--" in sys.argv else []
BIG = "big" in args
if args: OUT = pathlib.Path(args[0])
bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene; sc.render.engine = "BLENDER_EEVEE"
sc.view_settings.view_transform = "Standard"; sc.render.film_transparent = True; sc.render.image_settings.file_format = "PNG"; sc.render.image_settings.color_mode = "RGBA"; sc.world = bpy.data.worlds.new("w"); sc.world.use_nodes = True; bg = sc.world.node_tree.nodes["Background"]; bg.inputs[0].default_value = (.78, .80, 1, 1); bg.inputs[1].default_value = .45
def picture(p): im = bpy.data.images.load(str(p)); im.alpha_mode = "CHANNEL_PACKED"; return im
def material(name, tex, fill, sun_, rough=.6):                               # near enough to Cheese/Hero: light, plus a soft fill from the camera's side
    m = bpy.data.materials.new(name); m.use_nodes = True; nt = m.node_tree; b = nt.nodes["Principled BSDF"]; t = nt.nodes.new("ShaderNodeTexImage"); t.image = picture(tex)
    dim = nt.nodes.new("ShaderNodeVectorMath"); dim.operation = "SCALE"; dim.inputs["Scale"].default_value = sun_; nt.links.new(t.outputs[0], dim.inputs[0]); nt.links.new(dim.outputs[0], b.inputs["Base Color"])
    nt.links.new(t.outputs[0], b.inputs["Emission Color"]); b.inputs["Emission Strength"].default_value = fill; b.inputs["Roughness"].default_value = rough; b.inputs["Specular IOR Level"].default_value = .25; return m, t
def model(name, mat):
    before = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=str(ART/f"{name}.fbx")); new = [o for o in bpy.data.objects if o not in before]
    for o in new:
        if o.type == "MESH": o.data.materials.clear(); o.data.materials.append(mat)
    return new
fur, coat = material("Mouse", ART/"T_Mouse.png", .55, 1.15); rind, peel = material("Wheel", ART/"T_Wheel.png", .42, .85, .5); mouse = model("SM_Mouse", fur); wheel = model("SM_Cheese", rind)
sun = bpy.data.objects.new("Sun", bpy.data.lights.new("Sun", "SUN")); sun.data.energy = 3.1; sun.data.angle = .15; sun.data.color = (1, .92, .78); sc.collection.objects.link(sun)
cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam")); cam.data.type = "ORTHO"; sc.collection.objects.link(cam); sc.camera = cam
def show(objs, on):
    for o in objs: o.hide_render = not on
def aim(o, way): o.rotation_euler = Vector(way).to_track_quat("-Z", "Y").to_euler()
def shoot(at, side, size, light, px=384):                                    # from `side` of the point `at`; x forward, y left, z up
    aim(cam, -Vector(side)); cam.location = Vector(at)+Vector(side).normalized()*10; cam.data.ortho_scale = size; aim(sun, light); sc.render.resolution_x = sc.render.resolution_y = px; sc.render.filepath = str(TMP/"p.png"); bpy.ops.render.render(write_still=True)
    im = bpy.data.images.load(str(TMP/"p.png")); a = np.empty(px*px*4, np.float32); im.pixels.foreach_get(a); bpy.data.images.remove(im); return a.reshape(px, px, 4)[::-1]
def rgb(h): return np.array([int(h[i:i+2], 16)/255 for i in (1, 3, 5)])
def small(a): p = a[..., :3]*a[..., 3:]; f = lambda x: (x[::2, ::2]+x[1::2, ::2]+x[::2, 1::2]+x[1::2, 1::2])/4; al = f(a[..., 3:]); return np.concatenate([f(p)/np.maximum(al, 1e-4), al], 2)
def over(top, base): a = top[..., 3:]; b = base[..., 3:]; o = a+b*(1-a); return np.concatenate([(top[..., :3]*a+base[..., :3]*b*(1-a))/np.maximum(o, 1e-4), o], 2)
def flat(col, alpha): return np.concatenate([np.broadcast_to(rgb(col), alpha.shape+(3,)), alpha[..., None]], 2)
n = 384; X, Y = np.meshgrid(np.arange(n)+.5-n/2, n/2-np.arange(n)-.5); disc = np.clip(n/2-np.hypot(X, Y), 0, 1)
def round_(a, col="#8FD3F5"): a = a.copy(); a[..., :3] = a[..., :3]*(1.10, 1.02, .93)+.03*a[..., 3:]; o = over(a, flat(col, np.ones((n, n)))); o[..., 3] = disc; return o
def write(a, id_):
    if BIG: im = bpy.data.images.new("b", n, n, alpha=True); im.pixels.foreach_set(np.clip(a[::-1], 0, 1).astype(np.float32).ravel()); im.filepath_raw = str(OUT/f"look_{id_}.png"); im.file_format = "PNG"; im.save(); return
    a = small(a); im = bpy.data.images.new("o", a.shape[1], a.shape[0], alpha=True); im.alpha_mode = "STRAIGHT"; im.pixels.foreach_set(np.clip(a[::-1], 0, 1).astype(np.float32).ravel()); im.filepath_raw = str(OUT/f"look_{id_}.png"); im.file_format = "PNG"; im.save(); bpy.data.images.remove(im); print("LOOK", id_)
def want(i): return i in args[1:] if args[1:] else True
FROM_LEFT = (-.68, .39, -.62)
show(wheel, False)
for i in ("Stripe", "Dots", "Sunset", "Plaid", "Nordic", "Starry")+(("Sky",) if args else ()):
    if want("scarf_"+i.lower()): coat.image = picture(LOOKS/f"T_Mouse_{i}.png"); write(round_(shoot((.08, 0, .33), (1, -.35, .1), .562, FROM_LEFT)), "scarf_"+i.lower())
coat.image = picture(ART/"T_Mouse.png"); show(mouse, False); show(wheel, True)
for i in ("Smoked", "Herb", "Strawberry", "Checker", "Caramel", "Royal")+(("Wax",) if args else ()):
    if want("cheese_"+i.lower()): peel.image = picture(LOOKS/f"T_Wheel_{i}.png"); write(shoot((0, 0, 0), (.02, -1, 0), 1.04, (.35, 1, -.45)), "cheese_"+i.lower())

show(wheel, False); show(mouse, True)
for i in ("Straw", "Party", "Pilot", "Crown"):
    if not want("hat_"+i.lower()): continue
    m, _ = material(i, ART/f"T_Hat_{i}.png", .55, 1.05, .35 if i == "Crown" else .6); it = model("SM_Hat_"+i, m); write(round_(shoot((.02, 0, .60), (1, -.35, .22), .70, FROM_LEFT)), "hat_"+i.lower())
    if args:
        for j, side in enumerate(((0, -1, .15), (-1, -.3, .35), (-1, 0, .9), (.6, .8, .5))): write(round_(shoot((.0, 0, .58), side, .62, (-.4, .5, -.7) if side[0] >= 0 else (.6, .3, -.7))), f"zz_{i}{j}")
    show(it, False)

# ---------- trails, painted from the game's own sprites; and the two for "nothing" ----------
def sprite(sheet_, i):                                                       # one of 4 x 4, as a function of place
    w = sheet_.shape[0]//4; cell = sheet_[i//4*w:i//4*w+w, i % 4*w:i % 4*w+w]; return cell
def raw(p): im = picture(p); a = np.empty(im.size[0]*im.size[1]*4, np.float32); im.pixels.foreach_get(a); return a.reshape(im.size[1], im.size[0], 4)[::-1]
def put(base, cell, x, y, size, turn, alpha=1.):
    c, s = math.cos(turn), math.sin(turn); u, v = X-x, Y-y; p, q = (u*c+v*s)/size+.5, .5-(v*c-u*s)/size; w = cell.shape[0]; fx, fy = p*w-.5, q*w-.5; i, j = np.floor(fx).astype(int), np.floor(fy).astype(int); a, b = (fx-i)[..., None], (fy-j)[..., None]
    pad = lambda jj, ii: cell[np.clip(jj, 0, w-1), np.clip(ii, 0, w-1)]*((ii >= 0) & (ii < w) & (jj >= 0) & (jj < w))[..., None]
    o = pad(j, i)*(1-a)*(1-b)+pad(j, i+1)*a*(1-b)+pad(j+1, i)*(1-a)*b+pad(j+1, i+1)*a*b; o = o.copy(); o[..., :3] = o[..., :3]/np.maximum(np.where(o[..., 3:] > 0, (o[..., :3].max(-1, keepdims=True) > 0)*1., 1), 1e-4); o[..., 3] *= alpha; return over(o, base)
T_ = raw(ART/"T_Trail.png"); band = raw(ART/"T_Rainbow.png")
show(mouse, False); show(wheel, True); peel.image = picture(ART/"T_Wheel.png"); ball = shoot((-.52, 0, .32), (.30, -1, .16), 2.0, (.35, 1, -.45))        # the wheel low on the right, room behind it
for id_, first in (("petals", 0), ("bubbles", 4), ("stars", 8), ("rainbow", -1)):
    if not want("trail_"+id_): continue
    r = np.random.default_rng(5); o = np.zeros((n, n, 4)); o[..., :3] = 1
    if first < 0:                                                            # a ribbon that swings up behind it
        t = np.clip((80-X)/250, 0, 1); mid = -78+118*t**1.5+10*np.sin(t*5); slope = np.gradient(mid, axis=1); v = (Y-mid)/np.sqrt(1+slope**2); wide = 47-8*t; k = np.clip(((.5-v/wide/2)*band.shape[0]).astype(int), 0, band.shape[0]-1); o = band[k, band.shape[1]//2].copy(); o[..., 3] = np.clip(wide*.93-np.abs(v)+.5, 0, 1)*np.clip((X+190)/110, 0, 1)*np.clip((80-X)+.5, 0, 1)
        o[..., :3] *= (.93+.07*np.sin(X/16))[..., None]
    else:
        spots = []
        for _ in range(3000):                                                # big ones near the wheel, small ones far away, none on top of another
            t = r.uniform(0, 1); x, y = 55-215*t, -30+75*t+r.uniform(-1, 1)*(55+60*t); size = (112 if first == 4 else 104)*(1-.35*t)*r.uniform(.8, 1.1)
            if math.hypot(x, y) < 172-size*.3 and all(math.hypot(x-a, y-b) > (size+s_)*.43 for a, b, s_ in spots): spots.append((x, y, size))
        for i, (x, y, size) in enumerate(spots): o = put(o, sprite(T_, first+i % 4), x, y, size, r.uniform(0, 2*math.pi if first == 0 else .5))
    write(round_(over(ball, o)), "trail_"+id_)
def seg(ax, ay, bx, by): h = np.clip(((X-ax)*(bx-ax)+(Y-ay)*(by-ay))/((bx-ax)**2+(by-ay)**2), 0, 1); return np.hypot(X-ax-(bx-ax)*h, Y-ay-(by-ay)*h)
def crossed(shape, id_):                                                     # carved out of the cards' own warm brown
    if not want(id_): return
    f = lambda d: np.clip(.5-d, 0, 1); rim = np.minimum(np.abs(np.hypot(X, Y)-150)-15, seg(-104, 104, 104, -104)-15); o = flat("#FBEBCB", f(np.hypot(X, Y)-150)); o = over(flat("#C9A26B", f(shape)*f(17-seg(-104, 104, 104, -104)+12)), o); o = over(flat("#8A5A33", f(rim-5)), o); o = over(flat("#D98D5F", f(rim)), o); o = over(flat("#F0B083", f(rim+9)*np.clip((Y+X*.3)/220+.45, 0, 1)), o); write(o, id_)
dome_ = np.maximum(np.hypot(X/1.0, (Y+22)/1.12)-62, -22-Y); crossed(np.minimum(dome_, np.maximum(np.hypot(X/106, (Y+30)/22)-1, -9)*22), "hat_none")
crossed(np.minimum.reduce([np.hypot(X-52, Y+18)-42, seg(-96, 22, -18, 22)-9, seg(-108, -18, -14, -18)-9, seg(-86, -56, -8, -56)-9]), "trail_none")

if "check" in args:                                                          # to look at: the ends of the scarves, the rolling side of the cheeses
    show(mouse, True); show(wheel, False)
    for i in ("Stripe", "Dots", "Sunset", "Plaid", "Nordic", "Starry"): coat.image = picture(LOOKS/f"T_Mouse_{i}.png"); write(round_(shoot((-.12, .04, .32), (-1, .7, .4), .6, (.6, -.3, -.7))), "zb_"+i.lower())
    show(mouse, False); show(wheel, True)
    for i in ("Smoked", "Herb", "Strawberry", "Checker", "Caramel", "Royal"): peel.image = picture(LOOKS/f"T_Wheel_{i}.png"); write(shoot((0, 0, 0), (-1, -.7, .45), 1.2, (.7, .5, -.6)), "zb_"+i.lower())
