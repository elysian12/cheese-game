"""Extra looks for the wardrobe: three scarf colours and two cheeses, painted on the approved models. Only the pictures change, never a shape.
blender -b --python Tools/make_cosmetics.py      writes UnityCheese/Assets/Resources/Looks"""
import pathlib, sys, tempfile
HERE = pathlib.Path(__file__).resolve().parent; ART_ = HERE.parent/"UnityCheese/Assets/Art"; OUT = HERE.parent/"UnityCheese/Assets/Resources/Looks"; TMP = pathlib.Path(tempfile.mkdtemp())
src = (HERE/"hero.py").read_text().split("# ================= mouse =================")[0].replace('ART = pathlib.Path(__file__).resolve().parent.parent/"Art"', "ART = TMP")
exec(compile(src, "hero.py", "exec"))                                        # the wheel again, with its painter

def load(p):
    im = bpy.data.images.load(str(p)); im.alpha_mode = "CHANNEL_PACKED"; a = np.empty(im.size[0]*im.size[1]*4, np.float32); im.pixels.foreach_get(a); return a.reshape(im.size[1], im.size[0], 4)
def save(a, name):
    im = bpy.data.images.new(name, a.shape[1], a.shape[0], alpha=True); im.alpha_mode = "CHANNEL_PACKED"; im.pixels.foreach_set(np.clip(a, 0, 1).astype(np.float32).ravel()); im.filepath_raw = str(OUT/f"{name}.png"); im.file_format = "PNG"; im.save()

off = np.abs(load(TMP/"T_Wheel.png")-load(ART_/"T_Wheel.png")).mean(); print("COSMETICS wheel layout differs by", off)
assert off < .004, "the wheel came out unlike the approved one: its pictures would not fit"

def blue(P, N, part):                                                        # a cream cheese with blue veins, darker in the holes
    deep = soft(-wheel_body(P), .004, .060); rim = np.hypot(P[:, 0], P[:, 2]); n = noise(P, 7)*.6+noise(P, 17)*.4
    c = np.tile(rgb("#EFE3C4"), (len(P), 1)); c = lay(c, "#FBF3DC", soft(n, .5, .85)); c = lay(c, "#DDCDA6", soft(1-n, .55, .9)*.7); c = lay(c, "#D3C6A6", soft(rim, .455, .495)*.5)
    bend = P+.05*np.stack([noise(P+3, 9), noise(P+7, 9), noise(P+11, 9)], 1); vein = 1-soft(np.abs(noise(bend, 6.5)-.5), .012, .045); c = lay(c, "#5E8FA3", vein*soft(noise(P+5, 5), .38, .6)*.9)
    spot = soft(noise(P+20, 21), .74, .84); c = lay(c, "#4B7F8E", spot*.75); lip = (1-soft(np.abs(holes(P)), .0, .014))*(1-deep); c = lay(c, "#FFF9E8", lip*.4)
    c = lay(c, "#7FA3A6", soft(deep, 0, .35)*.8); c = lay(c, "#3F6A7A", soft(deep, .4, 1)*.85); return np.hstack([c, (1-.55*deep)[:, None]])
def wax(P, N, part):                                                         # dipped in red wax, golden where a hole breaks through
    deep = soft(-wheel_body(P), .004, .060); rim = np.hypot(P[:, 0], P[:, 2]); n = noise(P, 5)*.6+noise(P, 13)*.4; cut = 1-soft(holes(P), .006, .016)
    c = np.tile(rgb("#C9382F"), (len(P), 1)); c = lay(c, "#DE5444", soft(n, .5, .85)); c = lay(c, "#A82A27", soft(1-n, .55, .9)*.8)
    c = lay(c, "#EB7560", soft(rim, .44, .475)*soft(np.abs(P[:, 1]), .150, .185)*.6); c = lay(c, "#F2B04A", cut); c = lay(c, "#D08228", soft(deep, 0, .35)*cut); c = lay(c, "#A8621F", soft(deep, .4, 1)*.85); return np.hstack([c, (1-.55*deep)[:, None]])
for name, paint in (("Blue", blue), ("Wax", wax)): texture(cheese, "T_Wheel_"+name, 1024, paint); save(load(TMP/f"T_Wheel_{name}.png"), "T_Wheel_"+name)

m = load(ART_/"T_Mouse.png"); r, g, b = m[..., 0], m[..., 1], m[..., 2]          # the scarf's red is far stronger than any pink of ears, tail and paws
k = soft((r-np.maximum(g, b))/np.maximum(r, .01), .515, .565)*soft(g-b, -.04, -.005)*soft(r, .3, .45); v = r/.835; light = np.clip((g-.223)/.2, 0, 1)
# only the scarf: the parts of the picture used by faces around the neck. Nose, mouth and paws are red too
before = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=str(ART_/"SM_Mouse.fbx")); body = next(o for o in set(bpy.data.objects)-before if o.type == "MESH"); n = k.shape[0]; neck = np.zeros_like(k); uv = body.data.uv_layers.active.data; faces = 0
for p in body.data.polygons:
    c = body.matrix_world@p.center
    if not (.23 < c.z < .43 and (c.x**2+(c.y-.03)**2)**.5 < .18): continue
    q = np.array([uv[i].uv[:] for i in p.loop_indices])*n; faces += 1; (x0, y0), (x1, y1) = np.floor(q.min(0)).astype(int)-3, np.ceil(q.max(0)).astype(int)+4; neck[max(0, y0):y1, max(0, x0):x1] = 1
k = k*neck; print("COSMETICS", faces, "faces around the neck")
for name, dark, base, high in (("Sky", "#1F5E8C", "#2E8FC7", "#6FC0EA"), ("Meadow", "#2F6B33", "#4F9E45", "#8CCB6C"), ("Berry", "#5A2E78", "#8A4DB0", "#BB86DB")):
    t = np.clip((v-.76)/.27, 0, 1)[..., None]; c = rgb(dark)*(1-t)+rgb(base)*t; c = c+(rgb(high)-c)*(light*.9)[..., None]; o = m.copy(); o[..., :3] = m[..., :3]*(1-k[..., None])+c*k[..., None]; save(o, "T_Mouse_"+name)
print("COSMETICS painted", f"{(k > .5).mean():.1%} scarf")
