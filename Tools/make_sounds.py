"""Makes every audio file of the game from the originals listed in ThirdPartyAudioLicenses.md, plus the sounds drawn from scratch here.
/Applications/Blender.app/Contents/Resources/5.3/python/bin/python3.* Tools/make_sounds.py <folder with the originals> : needs numpy and ffmpeg.
With "race", "powers" or "coins" instead of a folder: only the sounds of the races, of Cheese Chaos, or of coins, shop and badges, no originals needed."""
import sys, subprocess, pathlib, wave
import numpy as np
SRC = pathlib.Path(sys.argv[1]); OUT = pathlib.Path(__file__).resolve().parent.parent/"UnityCheese/Assets/Audio"; OUT.mkdir(exist_ok=True)
R = 44100; rng = np.random.default_rng(61)

def load(path, channels=1):
    raw = subprocess.run(["ffmpeg", "-v", "error", "-i", str(SRC/path), "-f", "f32le", "-ac", str(channels), "-ar", str(R), "-"], capture_output=True, check=True).stdout
    return np.frombuffer(raw, np.float32).reshape(-1, channels).astype(float)
def save(name, x, peak=.8, ogg=None):
    x = np.asarray(x, float); x = x if x.ndim > 1 else x[:, None]
    if peak: x = x*peak/np.abs(x).max()
    data = (np.clip(x, -1, 1)*32767).astype("<i2").tobytes(); wav = OUT/f"{name}.wav"
    with wave.open(str(wav), "wb") as w: w.setnchannels(x.shape[1]); w.setsampwidth(2); w.setframerate(R); w.writeframes(data)
    if ogg:
        import shutil
        subprocess.run(["ffmpeg", "-y", "-v", "error", "-i", str(wav), "-c:a", "libvorbis" if "libvorbis" in ENC else "vorbis", "-strict", "-2", "-q:a", str(ogg), str(OUT/f"{name}.ogg")], check=True); wav.unlink()
    print(f"{name}: {len(x)/R:.2f} s")
def even(x, lufs=-19.5):
    """Gain that brings a track to the common loudness, so changing level never changes the volume. The quietest one sets the mark: its peaks reach .8 there."""
    raw = subprocess.run(["ffmpeg", "-hide_banner", "-f", "f32le", "-ac", "2", "-ar", str(R), "-i", "-", "-af", "ebur128=framelog=quiet", "-f", "null", "-"], input=x.astype("<f4").tobytes(), capture_output=True).stderr.decode()
    return x*10**((lufs-float(raw.split(" I:")[-1].split("LUFS")[0]))/20)
ENC = subprocess.run(["ffmpeg", "-hide_banner", "-encoders"], capture_output=True, text=True).stdout

# ---------- building blocks ----------
def t(s): return np.arange(int(s*R))/R
def fade(x, a=.002, b=.02):
    n, m = int(a*R), int(b*R); x = x.copy(); x[:n] *= np.linspace(0, 1, n); x[-m:] *= np.linspace(1, 0, m); return x
def mix(*parts):
    """(start seconds, sound) pairs laid over each other."""
    n = max(int(s*R)+len(x) for s, x in parts); out = np.zeros(n)
    for s, x in parts: i = int(s*R); out[i:i+len(x)] += x
    return out
def band(x, lo, hi, soft=.35):
    """Zero-phase band filter on the circle, so a loop stays a loop."""
    f = np.fft.rfftfreq(len(x), 1/R)+1e-9; g = 1/(1+(lo/f)**(2/soft))/(1+(f/hi)**(2/soft)); return np.fft.irfft(np.fft.rfft(x)*g, len(x))
def note(n): return 440*2**((n-69)/12)
def marimba(n, s=.5, soft=1.):
    f = note(n); x = t(s); return fade(np.sin(2*np.pi*f*x)*np.exp(-x*7/soft)+.35*np.sin(2*np.pi*3.93*f*x)*np.exp(-x*22)+.12*np.sin(2*np.pi*9.2*f*x)*np.exp(-x*60)+.05*band(rng.standard_normal(len(x)), 800, 3000)*np.exp(-x*200))
def glock(n, s=1.1):
    f = note(n); x = t(s); return fade(np.sin(2*np.pi*f*x)*np.exp(-x*4)+.4*np.sin(2*np.pi*2.756*f*x)*np.exp(-x*9)+.15*np.sin(2*np.pi*5.404*f*x)*np.exp(-x*20))
def knock(f, s=.3, bright=1.):
    x = t(s); out = np.zeros(len(x))
    for k, a, d in ((1, 1, 18), (2.31, .55, 28), (3.87, .3*bright, 42), (6.1, .16*bright, 60)): out += a*np.sin(2*np.pi*f*k*x+rng.uniform(0, 6))*np.exp(-x*d*rng.uniform(.9, 1.15))
    return fade(out+.25*bright*band(rng.standard_normal(len(x)), 300, 2600)*np.exp(-x*90), .001)
def glide(f0, f1, s, vib=0): x = t(s); f = f0*(f1/f0)**(x/s)*(1+vib*np.sin(2*np.pi*6*x)); return np.sin(2*np.pi*np.cumsum(f)/R)

# ---------- races ----------
def race():
    """Own dice, so the older sounds stay the same to the last bit. "make_sounds.py race" writes only these. All in C, like Checkpoint and Star: they often sound together."""
    global rng; keep, rng = rng, np.random.default_rng(13)
    def pad(notes, s, a=.08): x = t(s); return fade(sum(np.sin(2*np.pi*note(n)*x)+.3*np.sin(2*np.pi*note(n+12)*x)*np.exp(-x*2) for n in notes)*np.exp(-x*1.6), a, .3)/len(notes)
    whoosh = band(rng.standard_normal(int(.5*R)), 600, 5000)*np.sin(np.pi*t(.5)/.5)**2
    save("RaceCount", mix((0, marimba(67, .5)), (0, .7*marimba(55, .5)), (0, .45*knock(196, .25))), .75)
    save("RaceGo", mix((0, .5*whoosh), (0, .8*knock(98, .4)), *[(0, g*marimba(n, 1, 1.4)) for n, g in ((60, .7), (72, .8), (76, .7), (79, .7))], (.09, .7*marimba(84, .9, 1.3)), (.09, .5*glock(84, 1.2)), (.17, .35*glock(91, 1)), (.25, .2*glock(96, .9))), .85)
    save("PlaceUp", mix((0, marimba(72, .35)), (.07, marimba(79, .5)), (.07, .3*glock(91, .6))), .65); save("PlaceDown", mix((0, .8*marimba(67, .4, 1.3)), (.1, .7*marimba(64, .5, 1.4))), .45)
    save("RivalHome", mix((0, .7*glock(79, .6)), (.09, .7*glock(76, .6)), (.18, .8*glock(84, .9)), (.18, .4*marimba(60, .6))), .55)
    save("LastSeconds", mix((0, knock(740, .09, .6)), (.004, .6*marimba(79, .22, .6))), .5)
    save("Found", mix((0, .5*glide(420, 760, .1)*np.exp(-t(.1)*14)), (.05, marimba(76, .35)), (.15, marimba(84, .5)), (.15, .25*glock(96, .6))), .6)
    b = .2                                                 # one eighth of the little tunes
    tune = ((0, 67), (1, 72), (2, 76), (3, 79), (5, 76), (6, 79), (8, 81), (9, 79), (10, 81), (11, 83), (12, 84)); low = ((0, 48), (3, 52), (5, 55), (6, 48), (8, 53), (10, 55), (12, 48))
    save("Victory", fade(mix(*[(k*b, marimba(n, .8, 1.5)) for k, n in tune], *[(k*b, .4*glock(n+12, .8)) for k, n in tune], *[(k*b, .8*marimba(n, .7, 1.6)) for k, n in low], *[(k*b, .18*knock(260, .1)) for k in range(12)],
        (8*b, .3*pad((65, 69, 72), .7)), (10*b, .3*pad((67, 71, 74), .6)), (12*b, .5*pad((60, 64, 67, 72), 1.7)), *[(12*b+.06*k, .3*glock(n, 1.3)) for k, n in enumerate((84, 88, 91, 96, 100))]), .002, .2), .85)
    b = .25; tune = ((0, 72), (1, 69), (2, 67), (4, 69), (5, 71), (6, 72))                          # leans on F, comes home to C: a pat on the shoulder
    save("Defeat", fade(mix(*[(k*b, .9*marimba(n, .9, 2)) for k, n in tune], *[(k*b, .8*marimba(n, .8, 2)) for k, n in ((0, 53), (2, 48), (4, 55), (6, 48))], (0, .45*pad((65, 69, 72), .7)), (2*b, .45*pad((60, 64, 67), .7)), (4*b, .45*pad((62, 67, 71), .7)), (6*b, .55*pad((60, 64, 67), 1.6)), (6*b, .3*glock(84, 1.3))), .002, .25), .6)
    rng = keep

# ---------- Cheese Chaos ----------
def powers():
    """Own dice again. Good news rises, bad news falls; notes in C like everything else that may sound together."""
    global rng; keep, rng = rng, np.random.default_rng(14)
    def air(lo, hi, s, top=.4, sharp=2.):                      # a breath of wind that swells until `top` and dies away; the pitch of the breath goes along
        x = t(s)/s; n = rng.standard_normal(len(x)); swell = np.where(x < top, x/top, (1-x)/(1-top))**sharp; return (band(n, lo, hi)*(1-swell)*.6+band(n, lo*1.8, hi*2)*swell)*swell
    def blip(f, s=.07): return glide(f, f*1.9, s)*np.sin(np.pi*t(s)/s)**1.5                       # one bubble
    def squelch(s, d): x = t(s); return band(rng.standard_normal(len(x)), 180, 1300)*np.exp(-x*d)*(.6+.4*np.sin(2*np.pi*(38-20*x/s)*x))
    def unit(x): return x/np.abs(x).max()
    save("PowerReady", mix((0, .5*blip(520, .09)), (.06, .8*marimba(79, .4)), (.13, .8*marimba(84, .5)), (.2, .55*glock(91, .8)), *[(.24+.045*k, .16*glock(n, .4)) for k, n in enumerate((96, 100, 103))]), .6)
    save("PowerUse", mix((0, .8*knock(330, .16, .7)), (0, .7*marimba(67, .25, .7)), (.02, .45*unit(air(900, 4200, .22, .6)))), .6)
    save("TrapDrop", fade(mix((0, .55*glide(520, 130, .16)*np.sin(np.pi*t(.16)/.16)), (.12, unit(squelch(.36, 11))), (.12, .8*glide(170, 62, .22)*np.exp(-t(.22)*14)), (.27, .3*blip(330)), (.35, .22*blip(450)), (.42, .16*blip(610)))), .7)
    x = t(.5); save("TrapHit", fade(mix((0, .75*unit(squelch(.3, 13))), (.03, .55*np.sin(2*np.pi*np.cumsum(620+330*np.sin(np.pi*x/.5)+70*np.sin(2*np.pi*13*x))/R)*np.sin(np.pi*x/.5)**.7), (.03, .15*np.sin(4*np.pi*np.cumsum(620+330*np.sin(np.pi*x/.5)+70*np.sin(2*np.pi*13*x))/R)*np.sin(np.pi*x/.5)), (.3, .35*marimba(63, .35)))), .7)
    save("WindBlast", fade(mix((0, unit(air(160, 900, .85, .3, 1.6))), (.03, .5*unit(air(900, 3200, .6, .35))), (.1, .4*knock(92, .3, .3)), *[(.22+.09*k, .13*blip(700-90*k, .1)) for k in range(4)]), .01, .1), .75)
    def whistle(s): x = t(s); f = 660*(1+.16*np.sin(np.pi*x/s)); n = unit(band(rng.standard_normal(len(x)), 520, 980, .15)); return (.55*np.sin(2*np.pi*np.cumsum(f)/R)+.45*n)*np.sin(np.pi*x/s)**1.3
    save("WindWarn", fade(mix((0, .75*whistle(.3)), (.3, whistle(.34))), .01, .03), .55)
    save("ShieldUp", fade(mix((0, .55*glide(240, 760, .3)*np.sin(np.pi*t(.3)/.3)), (0, .25*unit(air(700, 2600, .4, .6))), *[(.12+.05*k, .5*marimba(n, .8, 1.8)) for k, n in enumerate((60, 67, 72))], (.28, .4*glock(88, .8)), (.34, .2*glock(95, .6)))), .65)
    x = t(.45); save("ShieldBlock", mix((0, .6*knock(280, .2, .5)), (0, .8*glock(72, .9)), (0, .4*glock(79, .8)), (0, .6*np.sin(2*np.pi*np.cumsum(230+110*np.exp(-x*7)*np.cos(2*np.pi*11*x))/R)*np.exp(-x*8)), (.09, .22*glock(96, .5))), .7)
    save("Turbo", fade(mix((0, .7*unit(squelch(.14, 20))), *[(.05*k+.05, (.55+.1*k)*marimba(n, .5)) for k, n in enumerate((60, 64, 67, 72))], (.05, .7*unit(air(500, 3600, .95, .3, 1.3))), (.05, .4*glide(95, 210, .8)*np.sin(np.pi*t(.8)/.8)), (.25, .3*glock(84, .7))), .002, .1), .75)
    save("PowerEnd", fade(mix((0, .5*glide(640, 290, .14)*np.sin(np.pi*t(.14)/.14)), (.07, .7*marimba(67, .3, .8)), (.16, .6*marimba(60, .4)))), .5)
    save("PowerNo", mix((0, .8*knock(175, .14, .4)), (.11, .7*knock(148, .18, .4)), (0, .3*marimba(55, .2, .6)), (.11, .3*marimba(54, .25, .6))), .5)
    rng = keep

# ---------- coins, shop, badges ----------
def coins():
    """Own dice once more. Small and soft: a coin is heard often. All in C, so a coin, a badge and the finish can sound together."""
    global rng; keep, rng = rng, np.random.default_rng(15)
    def clink(n, s=.16, d=30): f = note(n); x = t(s); return fade(sum(a*np.sin(2*np.pi*f*k*x+rng.uniform(0, 6))*np.exp(-x*d*q) for k, a, q in ((1, 1, 1), (1.506, .4, 1.3), (2.63, .28, 1.9), (4.21, .12, 3))), .001, .02)       # a thin disc, not a string
    def air(lo, hi, s, top): x = t(s)/s; n = band(rng.standard_normal(len(x)), lo, hi); return n/np.abs(n).max()*np.where(x < top, x/top, (1-x)/(1-top))**1.8
    save("Coin", mix((0, .5*clink(91, .08, 55)), (.022, clink(96, .19, 26)), (0, .22*marimba(84, .09, .5))), .5)
    pour = [(.62*(k/22)**1.15+rng.uniform(0, .02), (.35+.65*np.sin(np.pi*(k+1)/24))*clink(int(rng.choice((84, 88, 91, 93, 96))), .13, 38)*.5) for k in range(23)]
    save("CoinsIn", fade(mix(*pour, *[(s, .32*knock(210+rng.uniform(-25, 25), .1, .5)) for s in (.1, .22, .33, .45, .57)], (0, .3*air(500, 2600, .8, .55)), (.7, .55*knock(150, .22, .3)), (.7, .5*marimba(72, .5)), (.7, .25*glock(84, .6))), .002, .08), .55)
    save("Buy", fade(mix((0, .8*knock(300, .12, .8)), (.045, .35*knock(520, .08, .7)), (.1, .8*glock(79, .9)), (.1, .35*marimba(67, .5)), (.19, glock(84, 1.1)), (.19, .5*glock(88, 1)), (.19, .5*marimba(60, .7, 1.4)), *[(.27+.05*k, (.3-.04*k)*clink(n, .14, 34)) for k, n in enumerate((96, 91, 96, 100))]), .001, .15), .65)
    save("NoCoins", fade(mix((0, .8*marimba(67, .35, 1.2)), (.13, .8*marimba(64, .5, 1.5)), (.13, .3*marimba(52, .5, 1.5)), (0, .18*knock(190, .1, .2))), .003, .1), .42)
    b = .13                                                 # ta-ta-ta-taa, and a chord that stands still
    save("Badge", fade(mix(*[(k*b, .8*marimba(n, .6, 1.4)+.45*fade(sum(np.sin(2*np.pi*note(n)*h*t(.6))/h**1.6 for h in (1, 2, 3, 4))*np.exp(-t(.6)*7), .012)) for k, n in ((0, 67), (1, 72), (2, 76))],
        *[(3.5*b, g*fade(sum(np.sin(2*np.pi*note(n)*h*t(1.35)*(1+.0004*h))/h**1.7 for h in (1, 2, 3, 4))*np.exp(-t(1.35)*2.6), .018, .3)) for n, g in ((60, .32), (67, .3), (72, .3), (76, .28), (79, .42))], (3.5*b, .9*marimba(79, .9, 1.7)), (3.5*b, .6*knock(98, .35, .4)), (3.5*b, .7*marimba(48, .9, 1.8)), *[(3.5*b+.07*k, (.34-.05*k)*glock(n, 1)) for k, n in enumerate((84, 88, 91, 96))]), .002, .2), .75)
    save("TaskDone", fade(mix((0, .9*marimba(72, .5, 1.6)), (0, .25*glock(84, .5)), (.15, marimba(79, .8, 1.9)), (.15, .35*glock(91, .9)), (.15, .4*marimba(60, .7, 1.8))), .002, .12), .6)
    up = [(.035*k, (.1+.02*k)*glock(n, .5)) for k, n in enumerate((72, 76, 79, 84, 88, 91, 96, 100, 103, 108))]
    save("Reveal", fade(mix(*up, (0, .5*air(700, 5200, .62, .8)), (0, .22*glide(262, 523, .5)*np.sin(np.pi*t(.5)/.5)), (.5, .75*glide(300, 780, .07)*np.sin(np.pi*t(.07)/.07)), (.52, .5*knock(180, .16, .3)), (.53, .7*marimba(72, .8, 1.8)), (.53, .5*glock(84, 1.1)), (.53, .4*glock(91, 1.1)), *[(.62+.06*k, .13*clink(n, .2, 20)) for k, n in enumerate((103, 100, 108))]), .004, .2), .65)
    rng = keep
OWN = dict(race=race, powers=powers, coins=coins)
if sys.argv[1] in OWN: OWN[sys.argv[1]](); sys.exit()
for make in OWN.values(): make()

# ---------- the wheel ----------
n = R*3; rumble = band(rng.standard_normal(n), 70, 420)*1.0+.22*band(rng.standard_normal(n), 500, 1500)
rumble *= 1+.25*np.sin(2*np.pi*2*np.arange(n)/n*3)
clack = np.zeros(n)
for k in range(45):                                        # one soft tock per plank gap: 15 a second at cruising speed
    x = knock(rng.uniform(150, 215), .12, .5)*rng.uniform(.35, 1); i = int((k+rng.uniform(-.12, .12))*n/45); idx = (i+np.arange(len(x))) % n; clack[idx] += x
save("Roll_Wood", rumble/np.abs(rumble).max()*.75+clack/np.abs(clack).max()*.55, .7, 4)
w = np.zeros(R*2)
for k in range(16): x = marimba((52, 53)[k % 2], .3, .7)*(1 if k % 4 else 1.25); idx = (int(k*len(w)/16)+np.arange(len(x))) % len(w); w[idx] += x
save("Wobble", w, .7, 4)
for i, f in enumerate((1, 1.06, .95)): x = t(.26); save(f"Jump_{i+1}", mix((0, glide(250*f, 620*f, .2)*np.exp(-t(.2)*9)+.3*glide(500*f, 1240*f, .2)*np.exp(-t(.2)*14)), (0, .5*band(rng.standard_normal(len(x)), 700, 3500)*np.sin(np.pi*x/.26)**2*.5), (0, knock(190*f, .12)*.5)), .7)
for i in range(4): save(f"Land_{i+1}", mix((0, knock(128+9*i, .28, .7)), (.012, knock(205+14*i, .2, .5)*.4)), .75)
for i in range(2): save(f"HardLand_{i+1}", mix((0, knock(82+8*i, .5, .8)*1.3), (.01, knock(150, .3)*.8), (.075, knock(230, .18)*.35), (.15, knock(260, .15)*.2)), .9)
save("Critical", mix((0, marimba(64, .35)), (.13, marimba(63, .5))), .7)
save("Recover", mix((0, marimba(67, .35)), (.075, marimba(71, .35)), (.15, marimba(74, .5)), (.225, .6*marimba(79, .6))), .7)
gaps = np.cumsum([0, .16, .12, .09, .065, .05, .04, .03]); save("Topple", mix(*[(s, knock(rng.uniform(150, 260), .22)*.85**k) for k, s in enumerate(gaps)], (0, .35*glide(420, 170, .45, .02)*np.exp(-t(.45)*3))), .8)
x = t(1.1); save("Fall", fade(glide(1250, 330, 1.1, .012)*(1-x/1.1)**.7+.12*glide(2500, 660, 1.1, .012)*(1-x/1.1), .03, .1), .5)
save("Respawn", mix((0, glide(300, 900, .09)*np.exp(-t(.09)*12)), (.07, .5*glock(79, .5)), (.13, .5*glock(84, .7))), .6)
save("Checkpoint", mix((0, glock(72)), (.1, glock(76)), (.2, glock(79)), (.2, .4*marimba(60, .6))), .65)
save("Unlock", mix(*[(.08*k, glock(n_, 1.3)*(.6+.08*k)) for k, n_ in enumerate((67, 72, 76, 79, 84))], *[(.42+.05*k, .16*glock(91+int(rng.integers(0, 8)), .6)) for k in range(8)]), .7)
save("Count", marimba(67, .45), .7); save("Go", mix((0, marimba(72, .7)), (0, .7*marimba(76, .7)), (0, .6*marimba(79, .7)), (0, .3*glock(84, .8))), .8)

# ---------- the interface ----------
save("Open", fade(mix((0, .5*glide(260, 620, .13)*np.exp(-t(.13)*14)), (.05, .5*marimba(79, .3, .6))), .004), .5); save("Close", fade(mix((0, .5*glide(560, 250, .12)*np.exp(-t(.12)*14)), (.04, .4*marimba(72, .28, .6))), .004), .45)
save("Toggle", mix((0, knock(620, .1, .6)), (.012, .5*marimba(84, .22, .5))), .45); save("Star", mix((0, glock(79, 1.2)), (.045, .7*glock(86, 1.1)), (0, .35*marimba(67, .5)), *[(.09+.04*k, .1*glock(98+k*2, .4)) for k in range(4)]), .65)

# ---------- cut from recordings ----------
def loop(x, start, length, over=1.5):
    """The end melts into the beginning, equal power."""
    a, n, m = int(start*R), int(length*R), int(over*R); y = x[a:a+n].copy(); k = np.linspace(0, np.pi/2, m)[:, None]
    y[:m] = y[:m]*np.sin(k)+x[a+n:a+n+m]*np.cos(k); return y
def tone(x, lo, hi): return np.stack([band(c, lo, hi) for c in x.T], 1)
save("Wind", tone(loop(load("ov/a-gentle-breeze-wind-4.mp3", 2), 20, 24, 3), 90, 2600), .6, 2)
save("Birds", tone(loop(load("ov/early-summer-czech-wood-outside-the-camp-early-mor.mp3"), 8, 40, 3), 1500, 11000), .55, 2)
save("Waterfall", tone(loop(load("ov/waterfall-small-stream-nearby-flac.mp3"), 10, 12, 2), 180, 7000), .6, 2)
def cut(path, name, peak): x = load(path)[:, 0]; e = np.where(np.abs(x) > np.abs(x).max()*.01)[0]; save(name, fade(x[max(e[0]-60, 0):e[-1]+1], .001, .01), peak)
cut("oga_ui/click1.wav", "Click", .6); cut("oga_ui/switch10.wav", "Locked", .5)
cl = load("oga_rpg/OGG/cloth1.ogg")[:, 0]; save("Bump", mix((0, knock(110, .35)*1.1), (0, cl/np.abs(cl).max()*.7)), .85)
dc = load("oga_rpg/OGG/doorClose_1.ogg")[:, 0]; save("Clatter", fade(dc), .7)
cut("oga_jingles/OGG/jingles_PIZZA/jingles_PIZZA10.ogg", "Complete", .85)

# ---------- music: find two moments that sound the same, and loop between them ----------
def music(path, name, least, q):
    x = load(path, 2); m = x.mean(1); hop = 512; w = np.hanning(4096); f = np.fft.rfftfreq(4096, 1/R); bins = np.round(12*np.log2(np.maximum(f, 30)/440)+69).astype(int)
    S = np.array([np.bincount(bins, np.abs(np.fft.rfft(m[i:i+4096]*w)), 128)[36:100] for i in range(0, len(m)-4096, hop)]); S = np.log1p(S); S -= S.mean(1, keepdims=True); S /= np.linalg.norm(S, axis=1, keepdims=True)+1e-9
    L = 5*R//hop; best = (-1, 0, 0); N = len(S)
    for lag in range(int(least*R/hop), N-L-R//hop):                        # score of matching 5 s windows, by lag
        d = (S[:N-lag]*S[lag:]).sum(1); c = np.concatenate([[0], np.cumsum(d)]); s = (c[L:]-c[:-L])/L; s = s[:max(1, min(len(s), int(40*R/hop)))]; i = int(s.argmax())
        if s[i] > best[0]+1e-9: best = (s[i], i, i+lag)
    s, a, b = best; a = (a+L//2)*hop; b = (b+L//2)*hop; k = 12000; ref = m[a:a+k*2]                   # line the waves up to the sample
    seg = m[b-3000:b+k*2+3000]; cc = np.fft.irfft(np.fft.rfft(seg, 65536)*np.conj(np.fft.rfft(ref, 65536)))[:6000]; b = b-3000+int(cc.argmax()); r = cc.max()/np.sqrt((ref**2).sum()*(m[b:b+k*2]**2).sum())
    n = int(.25*R); u = np.linspace(0, np.pi/2, n)[:, None]; y = x[a:b].copy(); y[-n:] = x[b-n:b]*np.cos(u)**2+x[a-n:a]*np.sin(u)**2           # the last quarter second becomes what leads into the start
    print(f"{path}: loop {a/R:.2f} to {b/R:.2f} s, likeness {s:.3f}, wave match {r:.3f}"); save(name, even(y), 0, q)
music("Carpe Diem.mp3", "Music_CarpeDiem", 90, 3); music("Glitter Blast.mp3", "Music_GlitterBlast", 80, 3); x = load("Umbrella Pants.mp3", 2)[:int(68*R)]; x[-R//10:] *= np.linspace(1, 0, R//10)[:, None]; save("Music_UmbrellaPants", even(x), 0, 3)   # has a real ending: played whole, then again
