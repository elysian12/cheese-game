"""Extra looks for the wardrobe: scarves and cheeses are painted on the approved models, only the pictures change, never a shape. Hats are small models of their own.
blender -b --python Tools/make_cosmetics.py [-- Starry Royal ...]      writes UnityCheese/Assets/Resources/Looks, and the hats to Assets/Art. With names: only those"""
import pathlib, sys, tempfile
ONLY = sys.argv[sys.argv.index("--")+1:] if "--" in sys.argv else []
def want(n): return not ONLY or n in ONLY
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

# ---------- phase 15 ----------
def bump(P): return soft(-wheel_body(P), .004, .060), np.hypot(P[:, 0], P[:, 2]), np.arctan2(P[:, 2], P[:, 0]), noise(P, 7)*.6+noise(P, 17)*.4, 1-soft(holes(P), .004, .012)      # depth in a hole, distance from the axle, angle, brushwork, inside a hole
def pits(c, deep, cut, lip, mid, dark): c = lay(c, lip, cut); c = lay(c, mid, soft(deep, 0, .35)*cut); return lay(c, dark, soft(deep, .4, 1)*.85)
def star(x, y, r, n=5, inner=.48):                                          # < 0 inside a star with n points
    a = np.mod(np.arctan2(y, x)-math.pi/2, TAU/n); a = np.minimum(a, TAU/n-a); q = np.hypot(x, y); w = math.pi/n; o = A([r, 0.]); i = r*inner*A([math.cos(w), math.sin(w)]); e = i-o
    return ((q*np.cos(a)-o[0])*e[1]-(q*np.sin(a)-o[1])*e[0])/np.hypot(*e)*(1 if e[1] > 0 else -1)
def free(x, z, way, gap): return all(math.hypot(x-q[0], z-q[2]) > r_+gap for q, r_, *_ in HOLES if q[1]*way > .12 and r_)
def smoked(P, N, part):                                                      # dark, smoky rind with the marks of a string net, amber where it is cut
    deep, rim, a, n, cut = bump(P); y = P[:, 1]; c = np.tile(rgb("#C9803A"), (len(P), 1)); c = lay(c, "#DB9A50", soft(n, .5, .85)); c = lay(c, "#A8622A", soft(1-n, .5, .9)*.8)
    c = lay(c, "#7A3F1D", soft(rim+.10*(noise(P, 5)-.5), .27, .45)*.85); c = lay(c, "#5F2F17", soft(rim, .455, .49)*(.5+.4*noise(P, (6, 24, 6)))); c = lay(c, "#A9662F", soft(rim, .44, .475)*soft(np.abs(y), .150, .185)*.45)
    net = np.minimum(np.abs(np.mod(a*14/TAU+y*8, 1)-.5), np.abs(np.mod(a*14/TAU-y*8, 1)-.5)); c = lay(c, "#D9A262", (1-soft(net, .02, .055))*soft(rim, .475, .49)*.75)
    return np.hstack([pits(c, deep, cut, "#F1BC66", "#C67C2F", "#7E4218"), (1-.55*deep)[:, None]])
def herb(P, N, part):                                                        # fresh cheese, chives and petals pressed into it
    deep, rim, a, n, cut = bump(P); c = np.tile(rgb("#ECE3B4"), (len(P), 1)); c = lay(c, "#F5EFCB", soft(n, .5, .85)); c = lay(c, "#D8DBA6", soft(1-n, .55, .9)*.8); c = lay(c, "#A9C27A", soft(rim, .44, .495)*.75)
    r = random.Random(5); face = np.abs(N[:, 1]) > .7; u = np.where(face, P[:, 0], a*R); v = np.where(face, P[:, 2], P[:, 1])
    for zone, count, W, H in ((1, 95, .47, .47), (0, 120, math.pi*R, .2)):
        for i in range(count):
            x, y, w = r.uniform(-W, W), r.uniform(-H, H), r.uniform(0, math.pi); L, B, col = (.030, .0085, r.choice(("#4F8B3B", "#6FA84A", "#3C7434"))) if i % 6 else (.013, .012, r.choice(("#E58AA0", "#F0B63E")))
            du, dv = u-x, v-y; p, q = du*math.cos(w)+dv*math.sin(w), dv*math.cos(w)-du*math.sin(w); d = np.hypot(p/L, (q+.25*B*np.cos(p/L*2))/B); c = lay(c, col, (1-soft(d, .82, 1.12))*(face == bool(zone))*.95)
    return np.hstack([pits(c, deep, cut, "#FCF9E4", "#C9CB8E", "#7F8D4E"), (1-.55*deep)[:, None]])
def strawberry(P, N, part):                                                  # pink cream with painted berries
    deep, rim, a, n, cut = bump(P); y = P[:, 1]; c = np.tile(rgb("#F59DB0"), (len(P), 1)); c = lay(c, "#FBBBC6", soft(n, .5, .85)); c = lay(c, "#E97C96", soft(1-n, .55, .9)*.7)
    drip = .405-.028*np.sin(a*9+.6)-.018*np.sin(a*5+2); c = lay(c, "#FBE6CC", soft(rim, drip-.006, drip+.006)); c = lay(c, "#F3D9C9", soft(rim, .44, .495)*.35)
    face = np.abs(N[:, 1]) > .7; r = random.Random(3); spots = []
    for way in (1, -1):                                                      # only where no hole would bite into them
        for _ in range(4000):
            x, z = r.uniform(-.33, .33), r.uniform(-.33, .33)
            if math.hypot(x, z) < .325 and free(x, z, way, .046) and all(q[0] != way or math.hypot(x-q[1], z-q[2]) > .115 for q in spots): spots.append((way, x, z, r.uniform(-.6, .6)))
    spots += [(0, t*R, .055*(-1)**i, .35*(-1)**i) for i, t in enumerate(np.arange(12)*TAU/12-math.pi+.2)]
    for zone, x, z, w in spots:
        du = np.where(face, P[:, 0], a*R)-x; dv = np.where(face, P[:, 2], y)-z; p, q = du*math.cos(w)+dv*math.sin(w), dv*math.cos(w)-du*math.sin(w); s = 1.25 if zone else 1.12; p, q = p/s, q/s; m = face & (y*zone > 0) if zone else ~face
        body = np.hypot(p/(.034*(1-.42*soft(-q, -.012, .045))), (q+.004)/.043); c = lay(c, "#C92F3F", (1-soft(body, 1.02, 1.12))*m); c = lay(c, "#E5475A", (1-soft(body, .86, .96))*m); c = lay(c, "#F4788A", (1-soft(np.hypot(p+.012, q-.012), .004, .013))*m*.7)
        for i, (sx, sy) in enumerate(((-.014, .012), (.003, .015), (.018, .009), (-.007, -.004), (.011, -.006), (.0, -.021))): c = lay(c, "#FFE08A", (1-soft(np.hypot((p-sx)/.0028, (q-sy)/.0045), .8, 1.2))*m)
        c = lay(c, "#5C9A45", (1-soft(star(p, (q-.036)*1.5, .027, 5, .42), -.001, .0025))*m)
    return np.hstack([pits(c, deep, cut, "#FFF0E4", "#EE93A2", "#B84D66"), (1-.55*deep)[:, None]])
def checker(P, N, part):                                                     # two cheeses in rings of squares
    deep, rim, a, n, cut = bump(P); y = P[:, 1]; w = .010*(noise(P+3, 8)-.5); face = np.abs(N[:, 1]) > .72; k = np.where(rim < .335, 8, 16)
    ring = np.where(rim+w < .09, 0, np.where(rim+w < .21, 1, np.where(rim+w < .335, 2, 3))); row = np.where(y+w > .07, 1, np.where(y+w > -.07, 0, 1)); q = np.where(rim+w < .09, 1, np.sin(a*k/2+3*w))*np.where(face, (-1.)**ring, 1)
    side = np.sin(a*8+3*w)*np.where(row == 0, 1, -1); q = np.where(face, q, side); dist = np.abs(np.where(face & (rim+w >= .09), np.sin(a*k/2+3*w)*rim*2/k, np.where(face, 1, np.sin(a*8)*R/8)))
    edge = np.minimum.reduce([np.where(face, np.abs(rim+w-e), 1) for e in (.09, .21, .335)]+[np.where(face, 1, np.abs(np.abs(y+w)-.07)), dist]); dark = q > 0
    c = np.where(dark[:, None], lay(lay(np.tile(rgb("#D9662A"), (len(P), 1)), "#EB8240", soft(n, .5, .85)), "#B94E1F", soft(1-n, .55, .9)*.8), lay(lay(np.tile(rgb("#F9E3AC"), (len(P), 1)), "#FFF3CF", soft(n, .5, .85)), "#EBCB85", soft(1-n, .55, .9)*.8))
    c = lay(c, "#A8501F", (1-soft(edge, .002, .006))*.55); c = lay(c, "#FFE9B8", soft(rim, .445, .475)*soft(np.abs(y), .155, .185)*.3)
    return np.hstack([pits(c, deep, cut, "#F7C878", "#C97B34", "#83431A"), (1-.55*deep)[:, None]])
def caramel(P, N, part):                                                     # cream and caramel stirred together, poured over the edge
    deep, rim, a, n, cut = bump(P); y = P[:, 1]; turn = 3*a+17*rim+1.6*(noise(P, 4)-.5); s = np.where(np.abs(N[:, 1]) > .7, np.sin(turn), np.sin(3*a+17*R+1.6*(noise(P, 4)-.5)+9*(np.abs(y)-HALF)*np.sign(y)))
    c = np.tile(rgb("#F8DDAE"), (len(P), 1)); c = lay(c, "#FFEFCF", soft(n, .5, .85)); c = lay(c, "#E9BF7F", soft(1-n, .6, .9)*.6); c = lay(c, "#A85A1E", soft(s, -.10, .02)); c = lay(c, "#C97A2D", soft(s, .12, .5)); c = lay(c, "#E6A24B", soft(s, .62, .95)*.75); c = lay(c, "#FFE3A8", (1-soft(np.abs(s-.62), .02, .10))*soft(noise(P, 6), .4, .6)*.8)
    c = lay(c, "#FFE6B5", soft(rim, .445, .475)*soft(np.abs(y), .155, .185)*.3)
    return np.hstack([pits(c, deep, cut, "#EFB765", "#A9601F", "#6B3410"), (1-.55*deep)[:, None]])
def royal(P, N, part):                                                       # deep purple wax under a crown maker's gold
    deep, rim, a, n, cut = bump(P); y = P[:, 1]; face = np.abs(N[:, 1]) > .7; c = np.tile(rgb("#5B2A8C"), (len(P), 1)); c = lay(c, "#7A43B4", soft(n, .5, .85)); c = lay(c, "#3F1B69", soft(1-n, .55, .9)*.8); c = lay(c, "#8E56C8", (1-soft(rim, .0, .22))*.35*face)
    def gems(k, at, off=0): t = (np.mod(a*k/TAU+off, 1)-.5)*TAU/k*at; return t
    gold = np.zeros(len(P)); f = lambda d, w=.004: 1-soft(d, -w/2, w/2)
    t = gems(16, .350); arch = np.abs(np.hypot(t/.95, (rim-.350)/1.25)-.050)-.0075; g = np.maximum(f(arch)*(rim > .350), f(np.hypot(t, rim-.372)-.014)); gold = np.maximum(gold, g)                     # little arches with a pearl in each
    gold = np.maximum(gold, f(np.abs(rim-.343)-.010)); gold = np.maximum(gold, soft(rim, .419, .424))
    gold = np.maximum(gold, np.maximum(f(star(P[:, 0], P[:, 2], .125, 8, .55)), f(np.abs(rim-.150)-.006))); gold = np.where(face | (rim < .47), gold, 0)
    tread = ~face & (rim > .44); t = gems(18, R); lat = np.abs(np.abs(t)/(TAU*R/36)+np.abs(y)/.118-1)*.05-.007; gold = np.where(tread, np.maximum(f(lat), soft(np.abs(y), .124, .129)), gold)
    c = lay(c, "#E9AE32", gold); c = lay(c, "#FFE27A", gold*soft(n, .45, .8)); c = lay(c, "#B87418", gold*soft(1-n, .55, .9)*.75)
    bead = np.hypot(gems(44, .448), np.where(rim < .485, rim-.448, 9)); c = lay(c, "#A9660F", (1-soft(bead, .021, .026))*(face | (rim < .48))); c = lay(c, "#FFD861", 1-soft(bead, .015, .019)); c = lay(c, "#FFF6C9", 1-soft(np.hypot(gems(44, .448)+.005, rim-.454), .003, .008))
    ruby = np.where(tread, np.hypot(t/.024, y/.034), 9); c = lay(c, "#A9660F", 1-soft(ruby, 1.18, 1.32)); c = lay(c, "#D92C50", 1-soft(ruby, .92, 1.02)); c = lay(c, "#FF93A6", 1-soft(np.where(tread, np.hypot((t+.007)/.010, (y-.010)/.012), 9), .5, 1.1))
    c = lay(c, "#D92C50", (1-soft(rim, .036, .042))*face); c = lay(c, "#FF93A6", (1-soft(np.hypot(P[:, 0]+.012, P[:, 2]-.012), .006, .014))*face)
    return np.hstack([pits(c, deep, cut, "#FFD873", "#D3912B", "#8A5113"), np.clip((.55+.45*gold)*(1-.55*deep), 0, 1)[:, None]])

for name, paint in (("Blue", blue), ("Wax", wax), ("Smoked", smoked), ("Herb", herb), ("Strawberry", strawberry), ("Checker", checker), ("Caramel", caramel), ("Royal", royal)):
    if not want(name): continue
    texture(cheese, "T_Wheel_"+name, 1024, paint); save(load(TMP/f"T_Wheel_{name}.png"), "T_Wheel_"+name)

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
    if not want(name): continue
    t = np.clip((v-.76)/.27, 0, 1)[..., None]; c = rgb(dark)*(1-t)+rgb(base)*t; c = c+(rgb(high)-c)*(light*.9)[..., None]; o = m.copy(); o[..., :3] = m[..., :3]*(1-k[..., None])+c*k[..., None]; save(o, "T_Mouse_"+name)
print("COSMETICS painted", f"{(k > .5).mean():.1%} scarf")

# ---------- phase 15: patterns woven along the scarf. s runs around the neck and down the ends, v across, both in metres ----------
knot = A((-.146, .036, .366)); ends = {2: ([(-.150, .042, .362), (-.205, .070, .352), (-.265, .098, .300), (-.306, .112, .225), (-.362, .136, .165)], .054), 3: ([(-.150, .028, .350), (-.190, .024, .306), (-.212, .034, .240), (-.246, .030, .185)], .046)}      # as in hero.py
cloth = body.copy(); cloth.data = body.data.copy(); cloth.parent = None; cloth.modifiers.clear(); cloth.data.transform(body.matrix_world); cloth.matrix_world.identity(); bpy.context.scene.collection.objects.link(cloth); me = cloth.data; V = coords(me)
top = list(range(len(V)))
def root(i):
    while top[i] != i: top[i] = top[top[i]]; i = top[i]
    return i
for e in me.edges: top[root(e.vertices[0])] = root(e.vertices[1])
own = A([root(i) for i in range(len(V))]); kind = np.full(len(V), 4)
for r in np.unique(own):                                                     # the four pieces of the scarf are separate shells
    i = own == r; mid = V[i].mean(0); size = np.ptp(V[i], axis=0)
    if i.sum() == 280 and abs(mid[2]-.356) < .02: kind[i] = 0
    elif np.linalg.norm(mid-knot) < .02 and size.max() < .12: kind[i] = 1
    elif i.sum() == 112 and mid[0] < -.17 and .2 < mid[2] < .32: kind[i] = 2 if mid[1] > .06 else 3
print("COSMETICS scarf pieces", [(kind == j).sum() for j in range(4)]); assert all((kind == j).any() for j in range(4))
for a_ in ("part", "nrm"):
    if a_ in me.attributes: me.attributes.remove(me.attributes[a_])
me.attributes.new("part", "INT", "FACE").data.foreach_set("value", [int(kind[p.vertices[0]]) for p in me.polygons]); me.attributes.new("nrm", "FLOAT_VECTOR", "POINT").data.foreach_set("vector", A([v.normal[:] for v in me.vertices]).astype(np.float32).ravel())
def seat(P, part):
    s, v, u, dark = np.zeros(len(P)), np.zeros(len(P)), np.full(len(P), -1.), np.zeros(len(P)); x, y, z = P.T; k = part == 0; a = np.arctan2(y, x+.002); rr = np.hypot((x+.002)/.106, y/.110); b = np.arctan2((z-.356+.022*np.cos(a))/.048, (rr-1)*.108/.036)
    s[k] = (a*.90/TAU)[k]; v[k] = (b*.046)[k]; dark[k] = soft(-np.cos(3*b+2*a+.6), .45, 1)[k]*.8; k = part == 1; s[k] = (y-knot[1])[k]; v[k] = (z-knot[2])[k]
    for j, (pts, w) in ends.items():
        k = part == j; L = spline(pts, 300); T = np.gradient(L, axis=0); T /= np.linalg.norm(T, axis=1, keepdims=True); S = np.cross((-.5, .2, 1), T); S /= np.linalg.norm(S, axis=1, keepdims=True); i = np.concatenate([np.argmin(((p[:, None]-L)**2).sum(2), 1) for p in np.array_split(P[k], 60)])
        run = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(L, axis=0), axis=1))]); s[k] = run[i]; v[k] = ((P[k]-L[i])*S[i]).sum(1); u[k] = i/299; dark[k] = (1-soft(u[k], 0, .22))*.7
    return s, v, u, dark
def even(t, w): return soft(np.sin(t*TAU), -w, w)                             # soft-edged stripes, half and half
def stripe(P, N, s, v, u, part): c = np.tile(rgb("#FFF1E2"), (len(P), 1)); return lay(c, "#E9476B", even(s/.09+v/.13, .16))
def dots(P, N, s, v, u, part):
    c = np.tile(rgb("#1FA39A"), (len(P), 1)); row = np.round(v/.036); x = s/.045+.5*np.mod(row, 2); d = np.hypot((x-np.round(x))*.045, v-row*.036); return lay(c, "#FFF6E2", 1-soft(d, .0115, .0145))
def sunset(P, N, s, v, u, part):
    t = np.where(part >= 2, .05+u*1.0, np.where(part == 0, .5-v/.115, .35)); t = np.clip(t+.10*np.sin(s*22+v*9), 0, 1); c = np.tile(rgb("#FFD25A"), (len(P), 1))
    for col, at in (("#FF9A3D", .22), ("#F2604B", .45), ("#C93F78", .66), ("#6C3A93", .86)): c = lay(c, col, soft(t, at-.10, at+.10))
    return c
def plaid(P, N, s, v, u, part):
    p, q = even(s/.075, .12), even(v/.050+.25, .12); c = np.tile(rgb("#FFF4E0"), (len(P), 1)); c = lay(c, "#E2574A", .52*(p+q)); c = lay(c, "#B9222B", p*q); return lay(c, "#F6C95B", np.maximum(1-soft(np.abs(np.mod(s/.075+.75, 1)-.5), .03, .07), 1-soft(np.abs(np.mod(v/.050, 1)-.5), .04, .09))*.55)
def nordic(P, N, s, v, u, part):
    c = np.tile(rgb("#F8EEDC"), (len(P), 1)); blue_, red_ = "#2C4F86", "#C63D3A"; L = np.where(part >= 2, v, s); W = np.where(part >= 2, s, v); step = .053      # the bands run around the neck, and across the ends
    x = (np.mod(L/step, 1)-.5)*step; W = np.where(part >= 2, np.mod(W+.055, .11)-.055, W)
    c = lay(c, blue_, soft(np.abs(W), .0375, .0395)); zig = np.abs(np.abs(W)-.030-.0055*(np.abs(x)/(step/2)*2-1)); c = lay(c, red_, 1-soft(zig, .0025, .0050))
    flake = np.minimum.reduce([np.maximum(np.abs(x*math.cos(t)+W*math.sin(t))-.018, np.abs(W*math.cos(t)-x*math.sin(t))-.0027) for t in (math.pi/2, math.pi/6, -math.pi/6)]); c = lay(c, blue_, 1-soft(flake, -.0005, .0018)); c = lay(c, blue_, 1-soft(np.abs(np.abs(x)-step/2)+np.abs(W)-.006, 0, .002))
    knit = np.sin((s/.0135+np.abs(np.mod(v/.0135, 1)-.5)*1.1)*TAU); return c*(1-.075*soft(knit, 0, 1))[:, None]
def starry(P, N, s, v, u, part):
    c = np.tile(rgb("#1B2A6B"), (len(P), 1)); c = lay(c, "#4A3C9E", soft(noise(P, 13), .42, .75)); c = lay(c, "#0F1A4A", soft(noise(P+5, 11), .55, .8)*.8); r = random.Random(4); put = []
    for piece, w, lo, hi in ((0, .055, -.45, .45), (1, .03, -.03, .03), (2, .040, .06, .30), (3, .034, .06, .20)):
        k = part == piece
        for big, many in ((.0195, 90), (.0045, 160)):
            for _ in range(many):
                x, y = r.uniform(lo, hi), r.uniform(-w, w)
                if any(q == piece and math.hypot(x-a, y-b) < big*1.15+e*1.35 for q, a, b, e in put): continue
                put.append((piece, x, y, big)); t = r.uniform(-.4, .4); p, q = (s-x)*math.cos(t)+(v-y)*math.sin(t), (v-y)*math.cos(t)-(s-x)*math.sin(t)
                if big > .01: c = lay(c, "#F0A92C", (1-soft(star(p, q, big, 5, .52), -.0005, .0025))*k); c = lay(c, "#FFE88A", (1-soft(star(p, q, big*.66, 5, .52), -.0005, .0025))*k)
                else: c = lay(c, "#FFF2B8", (1-soft(np.hypot(p, q), .0022, .0045))*k)
    return lay(c, "#F2B435", np.where(part >= 2, soft(u, .90, .915), 0))
for name, weave in (("Stripe", stripe), ("Dots", dots), ("Sunset", sunset), ("Plaid", plaid), ("Nordic", nordic), ("Starry", starry)):
    if not want(name): continue
    def paint(P, N, part, weave=weave):                                      # twice the size, then halved: small patterns stay smooth. Alpha says: scarf
        k = part < 4; o = np.zeros((len(P), 4)); p, q, w = P[k], N[k], part[k]; s, v, u, dark = seat(p, w); c = weave(p, q, s, v, u, w); n = noise(p, 11)*.5+noise(p, 27)*.5
        lit = 1+.10*soft(n*.7+q[:, 2]*.35, .45, .9)-.20*soft(-q[:, 2]*.4+(1-n)*.6, .4, .85)-.42*dark; c = np.clip(c*lit[:, None], 0, 1); c = c*(1-dark[:, None]*.12)+rgb("#3A1838")*dark[:, None]*.12; o[k] = np.hstack([c, np.ones((k.sum(), 1))]); return o
    texture(cloth, "T_Big", 2048, paint); big = load(TMP/"T_Big.png"); bpy.data.images.remove(bpy.data.images["T_Big"]); half = lambda x: (x[::2, ::2]+x[1::2, ::2]+x[::2, 1::2]+x[1::2, 1::2])/4
    a = half(big[..., 3:]); c = half(big[..., :3]*big[..., 3:])/np.maximum(a, .01); a = soft(a, .35, .65); o = m.copy(); o[..., :3] = m[..., :3]*(1-a)+c*a; save(o, "T_Mouse_"+name)

# ---------- phase 15: hats, in the mouse's own space (it faces +X, seat at the origin). Builder.Hats hangs them on the Head bone ----------
def turned(rows, k, part, keep=None):
    """Rings of k points; a row is a function angle -> point. Open at both ends unless a row is a single point."""
    V, F, at = [], [], []
    for row in rows: at.append(len(V)); V += [row(0)] if row(0) is row(1) or np.allclose(row(0), row(1)) else [row(j*TAU/k) for j in range(k)]
    at.append(len(V)); one = [at[i+1]-at[i] == 1 for i in range(len(rows))]
    for i in range(len(rows)-1):
        for j in range(k):
            q = (j+1) % k; a, b = at[i], at[i+1]
            if one[i] and one[i+1]: continue
            F.append((a, b+q, b+j) if one[i] else (a+j, a+q, b) if one[i+1] else (a+j, a+q, b+q, b+j))
    return obj(V, F, part)
def lathe(prof, k, part, sx=1., sy=1.): return turned([(lambda t, r=r, z=z: (math.cos(t)*r*sx, math.sin(t)*r*sy, z)) for r, z in prof], k, part)
def place(o, at, tilt=0, roll=0):                                             # tilt: forward, roll: to the left ear
    from mathutils import Matrix
    M = Matrix.Translation(at)@Matrix.Rotation(roll, 4, "X")@Matrix.Rotation(tilt, 4, "Y"); o.data.transform(M); n = np.empty(len(o.data.vertices)*3, np.float32); a = o.data.attributes["nrm"].data; a.foreach_get("vector", n); a.foreach_set("vector", (n.reshape(-1, 3)@A(M.to_3x3()).T).astype(np.float32).ravel()); return o
def hat(parts, name, paint, size=512):
    o = merge(parts, "SM_Hat_"+name); unwrap(o, .012); finish(o); texture(o, "T_Hat_"+name, size, paint); save_to = OUT; im = load(TMP/f"T_Hat_{name}.png"); globals()["OUT"] = ART_; save(im, "T_Hat_"+name); globals()["OUT"] = save_to
    bpy.ops.object.select_all(action="DESELECT"); o.select_set(True); bpy.context.view_layer.objects.active = o; bpy.ops.export_scene.fbx(filepath=str(ART_/f"SM_Hat_{name}.fbx"), use_selection=True, object_types={"MESH"}, mesh_smooth_type="OFF", bake_anim=False); print("HAT", name, tris(o), "triangles", [round(v, 3) for v in o.dimensions])
def is_(part, *names): return np.isin(part, [PARTS.index(n) for n in names if n in PARTS])
def at_home(P, at, tilt=0, roll=0):                                          # back into the space the hat was made in
    from mathutils import Matrix
    M = A(Matrix.Rotation(roll, 3, "X")@Matrix.Rotation(tilt, 3, "Y")); return (P-A(at))@M

if want("Hat_Straw"):
    pose = ((.026, 0, .622), .06, 0)
    def brim(t): return .118+.050*abs(math.cos(t))**1.5-(.040*math.exp(-((abs(math.remainder(t, TAU))-1.95)/.42)**2))      # narrower where the ears stand
    def rim(q, dz): return lambda t: (math.cos(t)*brim(t)*q, math.sin(t)*brim(t)*q, dz-.004*q*q*math.cos(t)+.016*max(0, q-.6)*math.sin(t*3+.6))
    crown = lambda r, z: (lambda t: (math.cos(t)*r*1.05, math.sin(t)*r, z))
    top = lambda t: (0, 0, .083)
    parts_ = [turned([rim(.62, -.004), rim(.86, -.008), rim(1.0, -.006), rim(1.0, .004), rim(.84, .004), crown(.088, .006), crown(.084, .040), crown(.075, .068), crown(.045, .081), top], 24, "Straw"), turned([crown(.0885, .010), crown(.0935, .012), crown(.0915, .030), crown(.0855, .032)], 20, "Band")]
    for k, (y, z) in enumerate(((.030, .021), (.046, .036), (.050, .012))): parts_.append(place(lathe([(.0, .006), (.010, .004), (.012, 0), (.0, -.003)], 6, ("Flower", "Flower", "Leaf")[k]), (math.sqrt(.092**2-y*y)*1.05+.003, y, z), 1.45, 0) if k < 2 else place(lathe([(0, .02), (.009, .004), (0, -.012)], 5, "Leaf"), (.081, .054, .020), .3, 1.1))
    for o in parts_: place(o, *pose)
    def paint(P, N, part):
        q = at_home(P, *pose); a = np.arctan2(q[:, 1], q[:, 0]); d = np.hypot(q[:, 0], q[:, 1]); n = noise(P, 22)*.6+noise(P, 50)*.4; up = np.where(d < .090, q[:, 2]+(.09-d), .2-d)
        c = np.tile(rgb("#F0C765"), (len(P), 1)); c = lay(c, "#FBDF92", soft(n, .5, .85)); c = lay(c, "#D9A443", soft(1-n, .5, .9)*.7); ring = np.mod(up/.0105, 1); c = lay(c, "#C48A35", (1-soft(np.abs(ring-.5), .06, .16))*.60); c = lay(c, "#C48A35", (1-soft(np.abs(np.mod(a*22/TAU+np.floor(up/.0105)*.5, 1)-.5), .05, .15))*.38)
        c = lay(c, "#A8702B", soft(-N[:, 2], .2, .8)*.55); k = is_(part, "Band"); c[k] = lay(lay(np.tile(rgb("#D6453A"), (k.sum(), 1)), "#EE6B55", soft(n[k], .5, .8)), "#A82C2A", soft(1-n[k], .6, .9)*.6)
        k = is_(part, "Flower"); c[k] = lay(np.tile(rgb("#FFF6E6"), (k.sum(), 1)), "#F2B63C", soft(N[k][:, 0], .75, .92)); k = is_(part, "Leaf"); c[k] = rgb("#6FA84A"); return np.hstack([c, np.full((len(P), 1), .12)])
    hat(parts_, "Straw", paint)

if want("Hat_Party"):
    pose = ((.010, 0, .616), .08, -.10); H = .195; cone_ = [(.080-.072*i/6+.003*math.sin(i*1.1), H*i/6) for i in range(7)]
    parts_ = [lathe([(.064, .002)]+[(.083, -.004), (.084, .006)]+cone_[1:]+[(0, H)], 18, "Cone", 1.05)]
    star_ = [];
    for i in range(14):                                                      # a shaggy ball on top
        z = 1-2*(i+.5)/14; a = i*2.399963; w = A((math.cos(a)*math.sqrt(1-z*z), math.sin(a)*math.sqrt(1-z*z), z)); star_.append(w)
    pom = lambda t, p: A((math.cos(t)*math.sin(p), math.sin(t)*math.sin(p), math.cos(p)))
    rows = [(lambda t, p=p, i=i: tuple(A((0, 0, H+.012))-pom(t, p)*-1*(.0285+(.0055 if (int(round(t/TAU*12))+i) % 2 else -.002)))) for i, p in enumerate(np.linspace(math.pi*.86, math.pi*.12, 6))]; tip_ = lambda t: (0, 0, H+.040)
    parts_.append(turned(rows+[tip_], 12, "Pom")); ruff = lambda r, z, w: (lambda t: (math.cos(t)*(r+w*math.cos(t*12))*1.05, math.sin(t)*(r+w*math.cos(t*12)), z+.004*math.sin(t*12)))
    parts_.append(turned([ruff(.074, .002, 0), ruff(.096, -.006, .005), ruff(.098, .005, .005), ruff(.076, .015, 0)], 36, "Ruff"))
    for o in parts_: place(o, *pose)
    def paint(P, N, part):
        q = at_home(P, *pose); a = np.arctan2(q[:, 1], q[:, 0]); n = noise(P, 22)*.6+noise(P, 50)*.4; c = np.tile(rgb("#3FA9D8"), (len(P), 1)); s = np.mod(a*3/TAU+q[:, 2]/.062, 1); c = lay(c, "#FFD04E", soft(np.abs(s-.5), .235, .265)); c = lay(c, "#FFF3DC", 1-soft(np.abs(np.abs(s-.5)-.25), .030, .055))
        c = lay(c, "#FFFFFF", soft(n, .55, .9)*.25); c = lay(c, "#2A5F93", soft(1-n, .55, .9)*.22); k = is_(part, "Pom", "Ruff"); c[k] = lay(lay(np.tile(rgb("#EF5D78"), (k.sum(), 1)), "#FF94A6", soft(n[k]*.6+N[k][:, 2]*.4, .35, .8)), "#C93A5C", soft(1-n[k], .5, .8)*.6); return np.hstack([c, np.full((len(P), 1), .15)])
    hat(parts_, "Party", paint)

if want("Hat_Pilot"):
    def skull(P): return blend(.05, ell(P, (.005, 0, .485), (.160, .180, .142)), ell(P, (-.03, 0, .575), (.09, .10, .05)), ell(P, (-.004, 0, .600), (.100, .092, .076)), ell(both_(P), (.060, .108, .438), (.084, .080, .068)))
    def both_(P): return np.stack([P[:, 0], np.abs(P[:, 1]), P[:, 2]], 1)
    mid = A((-.010, 0, .520))
    def shell(t, p, off):                                                    # from the middle of the head outwards until `off` above the fur
        w = A((math.cos(t)*math.sin(p), math.sin(t)*math.sin(p), math.cos(p))); lo, hi = .02, .4
        for _ in range(26): r = (lo+hi)/2; lo, hi = (r, hi) if skull((mid+w*r)[None])[0] < off else (lo, r)
        return tuple(mid+w*r)
    def low(t):                                                              # the lower edge: over the brows, down to a flap behind each cheek, up again at the neck
        t = abs(math.remainder(t, TAU)); flap = math.exp(-((t-1.72)/.44)**2); return 1.02+.52*soft(A([t]), .9, 2.2)[0]+.56*flap
    K = 24; parts_ = [turned([(lambda t, q=q, o=o: shell(t, low(t)*q, o)) for q, o in ((.985, .003), (1.0, .010), (.88, .014), (.72, .014), (.52, .014), (.30, .014), (.12, .014))]+[lambda t: shell(0, 0, .014)], K, "Leather")]
    edge_ = A([shell(j*TAU/K, low(j*TAU/K), .010) for j in range(K)]); V, F = [], []
    for j in range(K):
        T = edge_[(j+1) % K]-edge_[j-1]; T /= np.linalg.norm(T); out = edge_[j]-mid; out -= T*(out@T); out /= np.linalg.norm(out); side = np.cross(T, out); r = .0125+.002*(j % 2)
        V += [edge_[j]+out*math.cos(b)*r+side*math.sin(b)*r for b in np.arange(4)*TAU/4+.4]
    F = [(j*4+i, j*4+(i+1) % 4, (j+1) % K*4+(i+1) % 4, (j+1) % K*4+i) for j in range(K) for i in range(4)]; parts_.append(obj(V, F, "Fleece"))
    band = [shell(t, .92, .018) for t in np.linspace(-math.pi, math.pi, 21)]; parts_.append(sweep(A(band), lambda t: [(-.004, 0), (0, -.013), (.005, 0), (0, .013)], "Strap"))
    for s in (1, -1):
        c = A(shell(s*.40, .80, .020)); look = c-mid; look /= np.linalg.norm(look); look = A((look[0], look[1]*.55, look[2])); g = Vector(look).to_track_quat("Z", "Y").to_matrix().to_4x4()
        for prof, nme in (([(.041, -.012), (.043, .004), (.038, .013), (.031, .012), (.030, .006)], "Brass"), ([(.031, .007), (.018, .0125), (0, .014)], "Glass")):
            o = lathe(prof, 14, nme); o.data.transform(g); n_ = A([v.normal[:] for v in o.data.vertices]); o.data.update(); o.data.attributes["nrm"].data.foreach_set("vector", A([v.normal[:] for v in o.data.vertices]).astype(np.float32).ravel()); o.data.transform(__import__("mathutils").Matrix.Translation(c)); parts_.append(o)
    def paint(P, N, part):
        n = noise(P, 18)*.6+noise(P, 45)*.4; c = np.tile(rgb("#96592F"), (len(P), 1)); c = lay(c, "#B9763F", soft(n*.7+N[:, 2]*.3, .45, .9)); c = lay(c, "#6E3D20", soft(1-n, .5, .9)*.7); y = P[:, 1]
        seam = np.abs(np.abs(y)-.034); c = lay(c, "#5A301A", (1-soft(seam, .001, .0035))*(P[:, 2] > .56)*.8); c = lay(c, "#E8C08A", (1-soft(np.abs(seam-.0065), .0008, .0022))*(np.mod(P[:, 0]/.010, 1) > .4)*(P[:, 2] > .56)*.8); g = np.full(len(P), .28)
        k = is_(part, "Fleece"); c[k] = lay(lay(np.tile(rgb("#F6E7C8"), (k.sum(), 1)), "#FFF8E6", soft(n[k], .5, .8)), "#D9BE90", soft(1-n[k], .55, .8)*.8); g[k] = .05; k = is_(part, "Strap"); c[k] = rgb("#4E2C1A")
        k = is_(part, "Brass"); c[k] = lay(lay(np.tile(rgb("#E0A034"), (k.sum(), 1)), "#FFD873", soft(n[k]*.5+N[k][:, 2]*.5, .4, .8)), "#A56A1C", soft(1-n[k], .55, .85)*.7); g[k] = .75
        k = is_(part, "Glass"); q = P[k]; c[k] = lay(np.tile(rgb("#5DB4D8"), (k.sum(), 1)), "#2F7FAE", soft(-(q[:, 2]-.64), -.015, .03)); shine = np.mod((q[:, 2]+q[:, 1]*.8)/.034, 1); c[k] = lay(c[k], "#D8F4FF", (1-soft(np.abs(shine-.5), .10, .16))*.75); g[k] = 1; return np.hstack([c, g[:, None]])
    hat(parts_, "Pilot", paint)

if want("Hat_Crown"):
    pose = ((.012, 0, .606), .08, .07); K = 30; peak = lambda t: abs(math.cos(t*2.5))**1.7
    def wall(r, z, up, off=0): return lambda t: (math.cos(t)*(r+up*peak(t)*.30+off)*1.04, math.sin(t)*(r+up*peak(t)*.30+off), z+up*peak(t))
    parts_ = [turned([wall(.071, .004, 0), wall(.075, .042, .070), wall(.081, .044, .072), wall(.079, .024, 0), wall(.084, .022, 0), wall(.086, .012, 0), wall(.084, .000, 0), wall(.071, .000, 0), wall(.071, .004, 0)], K, "Gold")]
    for i in range(5):
        t = i*TAU/5; p = A(wall(.078, .046, .076)(t)); parts_.append(place(lathe([(0, -.010), (.0095, -.004), (.0095, .004), (0, .010)], 7, "Gold"), p))
        parts_.append(place(lathe([(.0145, -.002), (.0110, .005), (0, .0080)], 6, "Ruby" if i % 2 == 0 else "Sapphire"), (0, 0, 0), math.pi/2)); o = parts_[-1]
        from mathutils import Matrix
        M = Matrix.Rotation(t, 4, "Z"); o.data.transform(M); o.data.update(); o.data.attributes["nrm"].data.foreach_set("vector", A([v.normal[:] for v in o.data.vertices]).astype(np.float32).ravel()); place(o, A((math.cos(t)*.088*1.04, math.sin(t)*.088, .044)))
    for o in parts_: place(o, *pose)
    def paint(P, N, part):
        q = at_home(P, *pose); a = np.arctan2(q[:, 1], q[:, 0]); d = np.hypot(q[:, 0]/1.04, q[:, 1]); n = noise(P, 20)*.6+noise(P, 48)*.4; c = np.tile(rgb("#F2B632"), (len(P), 1)); c = lay(c, "#FFE07A", soft(n*.55+N[:, 2]*.45, .4, .85)); c = lay(c, "#C98420", soft(1-n, .5, .85)*.75); inner = soft(-(N[:, 0]*np.cos(a)+N[:, 1]*np.sin(a)), .3, .7); c = lay(c, "#A9651A", inner*.65); g = np.full(len(P), 1.)
        bead = np.hypot((np.mod(a*30/TAU, 1)-.5)*TAU/30*.086, q[:, 2]-.0115); c = lay(c, "#B06F1B", (1-soft(bead, .0070, .0090))*(1-inner)); c = lay(c, "#FFF0AE", (1-soft(bead, .0045, .0065))*(1-inner)); gem = is_(part, "Ruby", "Sapphire"); facet = soft(N[:, 2], -.2, .8)
        k = is_(part, "Ruby"); c[k] = lay(lay(np.tile(rgb("#D42448"), (k.sum(), 1)), "#FF8FA3", facet[k]), "#8E1236", soft(-N[k][:, 2], .2, .8)*.8); k = is_(part, "Sapphire"); c[k] = lay(lay(np.tile(rgb("#2D6FD0"), (k.sum(), 1)), "#9CD0FF", facet[k]), "#173F8C", soft(-N[k][:, 2], .2, .8)*.8); return np.hstack([c, g[:, None]])
    hat(parts_, "Crown", paint)
