# Paints T_Fx.png, the one picture all effects share: 4 x 4 sprites, white where the game adds the colour.
#   rows from the top: dust puffs | sparkle, star, glow, gem | paper: square, strip, disc, triangle | drop, "!", ring, streak
# /Applications/Blender.app/Contents/Resources/5.3/python/bin/python3.13 Tools/make_fx.py
import subprocess, pathlib, numpy as np
S, K = 128, 3                                                                    # sprite size, oversampling
OUT = pathlib.Path(__file__).parent.parent/"UnityCheese/Assets/Art/T_Fx.png"
n = S*K; g = (np.arange(n)+.5)/n*2-1; X, Y = np.meshgrid(g, -g); P = np.hypot(X, Y); T = np.arctan2(Y, X)
def edge(d, soft=.02): return np.clip(.5-d/soft, 0, 1)                           # d < 0 is inside
def flat(a, shade=1.): return np.stack([np.ones_like(X)*shade]*3+[a], 2)
def seg(ax, ay, bx, by): h = np.clip(((X-ax)*(bx-ax)+(Y-ay)*(by-ay))/((bx-ax)**2+(by-ay)**2), 0, 1); return np.hypot(X-ax-(bx-ax)*h, Y-ay-(by-ay)*h)
def puff(seed):                                                                  # a cartoon cloud: round lobes, shaded underneath
    r = np.random.default_rng(seed); d = P-.42
    for k in range(6): a = k*np.pi/3+r.uniform(-.3, .3); q = r.uniform(.30, .42); d = np.minimum(d, np.hypot(X-np.cos(a)*(.80-q), Y-np.sin(a)*(.80-q))-q)
    s = .84+.16*np.clip((Y+.35)/.5+.5, 0, 1); return np.stack([s, s*.985, s*.96, edge(d, .10)*.95], 2)
def star(points, inner, turn=np.pi/2):
    a = np.mod(T-turn, 2*np.pi/points); a = np.minimum(a, 2*np.pi/points-a); w = np.pi/points; o = np.array([.9, 0]); i = inner*np.array([np.cos(w), np.sin(w)]); x, y = P*np.cos(a), P*np.sin(a)
    e = i-o; return ((x-o[0])*e[1]-(y-o[1])*e[0])/np.hypot(*e)*(1 if e[1] > 0 else -1)
def outlined(d, w=.10): a = edge(d-w*0, .03); c = np.where(d > -w, .80, 1)[..., None]; return np.concatenate([np.stack([np.ones_like(X), .78+.22*(c[..., 0] > .9), .45+.55*(c[..., 0] > .9)], 2), a[..., None]], 2)
spark = np.abs(X)**.55+np.abs(Y)**.55-.93**.55
glow = np.clip(1-P/.95, 0, 1)**2
streak = np.clip(1-np.abs(Y)/.5, 0, 1)**1.2*np.clip(1-np.abs(X)/.98, 0, 1)**.7
drop = np.minimum(np.hypot(X, Y+.28)-.5, np.maximum(np.abs(X)-.5*np.clip((.9-Y)/1.05, 0, 1)**1.25, np.maximum(Y-.9, -.15-Y)))
bang = np.minimum(np.maximum(seg(0, .12, 0, .62)-(.13+.09*np.clip((Y-.1)/.5, 0, 1)), -9), np.hypot(X, Y+.45)-.17)
warn = np.concatenate([np.where((bang < 0)[..., None], np.array([1, .30, .18]), np.array([1, .97, .90])), edge(bang-.13, .04)[..., None]], 2)
ring = np.exp(-((P-.80)/.085)**2)+.25*np.clip((P-.35)/.45, 0, 1)*(P < .8)
wet = flat(edge(drop, .05)); wet[..., :3] -= (.16*np.clip(.2-X-.4*Y, 0, 1))[..., None]; wet[..., :3] = np.where((np.hypot(X+.17, Y+.2) < .11)[..., None], 1, wet[..., :3])
cells = [[puff(k) for k in range(4)],
         [flat(edge(spark, .06)), outlined(star(5, .45)), flat(glow), flat(edge(np.abs(X)*1.35+np.abs(Y)-.88, .04), 1)],
         [flat(edge(np.maximum(np.abs(X), np.abs(Y))-.78)), flat(edge(np.maximum(np.abs(X)-.34, np.abs(Y)-.92))), flat(edge(P-.72)), flat(edge(np.maximum(-Y-.62, np.abs(X)*.87+Y*.5-.42)))],
         [wet, warn, flat(np.clip(ring, 0, 1)), flat(streak)]]
img = np.concatenate([np.concatenate(r, 1) for r in cells], 0); a = img[..., 3:]; box = lambda v: v.reshape(4*S, K, 4*S, K, -1).mean((1, 3))
A = box(a); C = box(img[..., :3]*a)/np.maximum(A, 1e-4); C = np.where(A > .002, C, 1)
subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-f", "rawvideo", "-pix_fmt", "rgba", "-s", f"{4*S}x{4*S}", "-i", "-", str(OUT)], input=(np.concatenate([C, A], 2)*255+.5).clip(0, 255).astype(np.uint8).tobytes(), check=True); print("FX", OUT.name, 4*S)

# T_Trail.png, the trails of the wardrobe: 4 x 4 again. petals | bubbles | stars | (free).  T_Rainbow.png: the ribbon, colours across, the same all along
def hexa(h): return np.array([int(h[i:i+2], 16)/255 for i in (1, 3, 5)])
def painted(a, *layers):                                                        # a colour, then (colour, how much of it) on top
    c = np.broadcast_to(hexa(layers[0]), X.shape+(3,)).copy()
    for col, m in layers[1:]: c += (hexa(col)-c)*np.clip(m, 0, 1)[..., None]
    return np.concatenate([c, a[..., None]], 2)
def petal(seed):                                                                # a cherry petal with its notch, folded a little
    w, bend = ((.50, .10), (.42, -.16), (.55, .0), (.34, .22))[seed]; x = X-bend*(Y**2-.4); t = np.clip((Y+.88)/1.70, 0, 1); half = w*np.sin(np.pi*np.clip(t, 0, 1)**.80)**.72; d = np.maximum(np.abs(x)-half, np.abs(Y+.03)-.86); d = np.maximum(d, .16-np.hypot(x*.85, Y-.90))
    return painted(edge(d, .05), "#FBC3D3", ("#FFE9EF", (Y+.1)*.9), ("#E8789B", (-.25-Y)*1.6), ("#E8789B", np.exp(-(x/.045)**2)*(Y < .45)*.45), ("#D9698D", edge(-d-.06, .05)*.55))
def bubble(k):                                                                  # hardly there in the middle, a coloured rim, a window's light
    r = (.86, .80, .88, .76)[k]; q = P/r; a = .16+.62*np.clip((q-.62)/.36, 0, 1)**1.6; a = np.maximum(a, .95*np.exp(-(((X+.34)/.17)**2+((Y-.36)/.13)**2))); a = np.maximum(a, .7*np.exp(-(((X-.38)/.10)**2+((Y+.40)/.08)**2))); a = np.maximum(a, .8*edge(np.abs(q-.955)-.035, .04))
    return painted(a*edge(P-r, .03), "#BFE8FF", ("#FFC4EA", .5+.5*np.sin(T*2+k)), ("#C9FFE4", .6*np.clip(np.sin(T*2+k+2.2), 0, 1)), ("#FFFFFF", np.exp(-(((X+.34)/.20)**2+((Y-.36)/.16)**2))*1.3), ("#FFFFFF", edge(np.abs(q-.955)-.03, .04)*.6))
def shine(k):
    if k == 1: d = np.abs(X)**.55+np.abs(Y)**.55-.95**.55; return painted(np.maximum(edge(d, .06), .35*np.clip(1-P/.8, 0, 1)**2), "#FFD95A", ("#FFFFFF", 1.15-P*2.4))
    d = star(5, (.50, 0, .46, .54)[k], np.pi/2+(0, 0, .3, -.25)[k])*(1 if k != 2 else 1); return painted(edge(d, .04), "#F2A52A", ("#FFD95A", edge(d+.09, .04)), ("#FFF3B8", edge(d+.24, .10)*np.clip(.65+Y, 0, 1)))
def sheet(cells, name):
    img = np.concatenate([np.concatenate(r, 1) for r in cells], 0); s = 64; k = n//s; h, w = img.shape[0]//k, img.shape[1]//k; b = lambda v: v.reshape(h, k, w, k, -1).mean((1, 3)); a = b(img[..., 3:]); c = b(img[..., :3]*img[..., 3:])/np.maximum(a, 1e-4)
    fill = b(img[..., :3]); c = np.where(a > .01, c, fill); subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-f", "rawvideo", "-pix_fmt", "rgba", "-s", f"{w}x{h}", "-i", "-", str(OUT.parent/name)], input=(np.concatenate([c, a], 2)*255+.5).clip(0, 255).astype(np.uint8).tobytes(), check=True); print("FX", name, w, h)
sheet([[petal(k) for k in range(4)], [bubble(k) for k in range(4)], [shine(k) for k in range(4)], [np.zeros((n, n, 4))+.5*0 for _ in range(4)]], "T_Trail.png")
v = Y*3.35; c = np.zeros(X.shape+(3,)); cols = [hexa(h) for h in ("#8C5BC8", "#3E8FD8", "#5DBB57", "#FFD84D", "#FB9A3C", "#EF5350")]
for i, h in enumerate(cols): m = np.clip((v+3-i)/.10+.5, 0, 1)[..., None]; c = c*(1-m)+h*m if i else np.broadcast_to(h, c.shape).copy()
sheet([[np.concatenate([c, edge(np.abs(Y)-.93, .10)[..., None]], 2)]], "T_Rainbow.png")
