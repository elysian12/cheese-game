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
