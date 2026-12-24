"""Draws every panel, button and icon of the interface as SVG and saves them as PNG in UnityCheese/Assets/UI/Sprites. All drawings are made for this game.
python3 Tools/make_ui.py      needs Google Chrome (only to turn SVG into pixels, run without a window) and ffmpeg. Names ending in _9_L_B_R_T are nine-sliced: UiBuilder reads the borders from sprites.json."""
import json, math, pathlib, random, subprocess, tempfile
OUT = pathlib.Path(__file__).parent.parent/"UnityCheese/Assets/UI/Sprites"; OUT.mkdir(parents=True, exist_ok=True)
INK, WOOD, WOODL, WOODD, CREAM, SHADE = "#4E2A12", "#B97A3F", "#D59B58", "#8F5729", "#FFF3D6", "#F1D9A8"
TONE = dict(gold=("#FFC531", "#FFE384", "#C97A0C"), blue=("#55B7EC", "#A6E0FF", "#2475AE"), green=("#79C250", "#B9E795", "#3E842C"), cream=("#FFF0CC", "#FFFFFF", "#D3A968"), red=("#F0664F", "#FFA795", "#A83524"), grey=("#C2B49E", "#DDD3C2", "#8B7C68"))
S = {}                                                                       # name: (w, h, svg, border)
def add(name, w, h, body, border=None): S[name] = (w, h, body, border)
def rr(x, y, w, h, r, fill, more=""): return f'<rect x="{x}" y="{y}" width="{w}" height="{h}" rx="{r}" fill="{fill}" {more}/>'
def grain(x, y, w, h, n, seed, color=WOODD, a=.45):                          # long wavy lines and a knot or two
    r = random.Random(seed); s = ""
    for i in range(n):
        yy = y+h*(i+.5+r.uniform(-.3, .3))/n; a0 = x+w*r.uniform(0, .35); a1 = x+w*r.uniform(.6, 1); d = r.uniform(-4, 4)
        s += f'<path d="M{a0:.0f} {yy:.1f} C{a0+(a1-a0)*.3:.0f} {yy+d:.1f} {a0+(a1-a0)*.7:.0f} {yy-d:.1f} {a1:.0f} {yy:.1f}" stroke="{color}" stroke-width="{r.choice([3, 4, 5])}" stroke-linecap="round" fill="none" opacity="{a}"/>'
    return s

# ---------- buttons: ink outline, a thick lip below, a light edge above ----------
for n, (c, l, d) in TONE.items():
    add("btn_"+n, 176, 176, rr(4, 8, 168, 166, 52, "#2a1406", 'opacity=".22"')+rr(4, 2, 168, 166, 52, INK)+rr(12, 10, 152, 150, 44, d)+rr(12, 10, 152, 130, 44, c)+rr(24, 18, 128, 40, 20, l, 'opacity=".75"')+rr(24, 32, 128, 30, 15, c), (64, 68, 64, 64))
    add("round_"+n, 192, 192, f'<circle cx="96" cy="101" r="90" fill="#2a1406" opacity=".22"/><circle cx="96" cy="94" r="90" fill="{INK}"/><circle cx="96" cy="94" r="81" fill="{d}"/><ellipse cx="96" cy="87" rx="81" ry="74" fill="{c}"/><path d="M34 66 A70 62 0 0 1 158 66" stroke="{l}" stroke-width="13" stroke-linecap="round" fill="none" opacity=".85"/>')

# ---------- surfaces ----------
add("panel", 288, 288, rr(6, 14, 276, 272, 60, "#1d0d04", 'opacity=".28"')+rr(6, 4, 276, 272, 60, INK)+rr(14, 12, 260, 256, 52, WOOD)+rr(20, 16, 248, 20, 10, WOODL)
    +"".join(grain(x, y, w, h, k, s) for x, y, w, h, k, s in ((60, 15, 170, 22, 2, 1), (60, 244, 170, 20, 2, 2)))+"".join(f'<path d="M{x} 70 C{x+3} 120 {x-3} 170 {x} 220" stroke="{WOODD}" stroke-width="4" fill="none" stroke-linecap="round" opacity=".45"/>' for x in (22, 30, 258, 266))
    +rr(36, 34, 216, 212, 34, WOODD)+rr(40, 40, 208, 206, 32, CREAM)+"".join(f'<circle cx="{x}" cy="{y}" r="6" fill="{WOODD}"/><circle cx="{x-1}" cy="{y-2}" r="4" fill="#F2C67F"/>' for x in (31, 257) for y in (29, 251)), (92, 92, 92, 92))
add("card", 128, 128, rr(2, 2, 124, 124, 34, "#D9B67C")+rr(6, 6, 116, 116, 30, "#FBE6BC")+rr(6, 6, 116, 112, 30, "#FFECC6"), (44, 44, 44, 44))
add("card_on", 128, 128, rr(1, 1, 126, 126, 35, "#C97A0C")+rr(9, 9, 110, 110, 27, "#FFE28C")+rr(9, 9, 110, 104, 27, "#FFEBA9"), (44, 44, 44, 44))
add("hud", 112, 112, rr(2, 2, 108, 108, 54, "#FFF3D6", 'opacity=".9"')+rr(7, 7, 98, 98, 49, "#4A2A17"), (54, 54, 54, 54))
add("bubble", 176, 176, f'<path d="M48 8 H128 A40 40 0 0 1 168 48 V104 A40 40 0 0 1 128 144 H48 A40 40 0 0 1 8 104 V48 A40 40 0 0 1 48 8Z" fill="{INK}"/>'+rr(16, 16, 144, 120, 33, CREAM), (60, 60, 60, 60))
add("tail", 64, 48, f'<path d="M6 0 H58 L32 42Z" fill="{INK}"/><path d="M16 0 H48 L32 27Z" fill="{CREAM}"/>')
def ribbon(w, h):
    return (f'<path d="M4 40 H70 V{h-6} H4 L30 {(h+34)/2:.0f}Z M{w-4} 40 H{w-70} V{h-6} H{w-4} L{w-30} {(h+34)/2:.0f}Z" fill="#B4432F" stroke="{INK}" stroke-width="8" stroke-linejoin="round"/>'
            +rr(44, 6, w-88, h-30, 26, INK)+rr(52, 14, w-104, h-46, 19, "#C94B36")+rr(52, 14, w-104, h-56, 19, "#EE6A52")+rr(66, 20, w-132, 10, 5, "#FFA795", 'opacity=".8"'))
add("ribbon", 400, 152, ribbon(400, 152), (120, 60, 120, 60))
def sign(w, h):
    s = rr(8, 20, w-16, h-24, 48, "#1d0d04", 'opacity=".28"')
    for i in range(2):
        y = 10+i*(h-32)/2; hh = (h-32)/2+6; s += rr(8+i*10, y, w-16-i*20, hh, 34, INK)+rr(17+i*10, y+9, w-34-i*20, hh-18, 26, WOODD)+rr(17+i*10, y+9, w-34-i*20, hh-26, 26, WOOD)+rr(40, y+14, w-80, 9, 4, WOODL)+grain(50, y+26, w-100, hh-50, 4, 7+i)
    return s+"".join(f'<circle cx="{x}" cy="{y}" r="11" fill="{INK}"/><circle cx="{x-2}" cy="{y-2}" r="7" fill="#F2C67F"/>' for x in (46, w-46) for y in (h*.27, h*.71))
add("sign", 1040, 400, sign(1040, 400))
add("white", 32, 32, rr(0, 0, 32, 32, 0, "#fff"), (8, 8, 8, 8))
add("pill", 64, 64, rr(0, 0, 64, 64, 32, "#fff"), (31, 31, 31, 31))
add("ring", 256, 256, '<circle cx="128" cy="128" r="112" fill="none" stroke="#fff" stroke-width="18"/>')
add("glow", 256, 256, '<defs><radialGradient id="g"><stop offset="0" stop-color="#fff"/><stop offset=".45" stop-color="#fff" stop-opacity=".55"/><stop offset="1" stop-color="#fff" stop-opacity="0"/></radialGradient></defs><circle cx="128" cy="128" r="128" fill="url(#g)"/>')
add("rays", 512, 512, "".join(f'<path d="M256 256 L{256+250*math.cos(a-.11):.0f} {256+250*math.sin(a-.11):.0f} L{256+250*math.cos(a+.11):.0f} {256+250*math.sin(a+.11):.0f}Z" fill="#fff"/>' for a in (i*math.pi/6 for i in range(12))))

# ---------- stars ----------
def star(cx, cy, R, r=.56, turn=-90): return "M"+" L".join(f"{cx+(R if i%2==0 else R*r)*math.cos(math.radians(turn+i*36)):.1f} {cy+(R if i%2==0 else R*r)*math.sin(math.radians(turn+i*36)):.1f}" for i in range(10))+"Z"
J = 'stroke-linejoin="round"'
add("star", 256, 256, f'<path d="{star(128, 140, 98)}" fill="{INK}" stroke="{INK}" stroke-width="42" {J}/><path d="{star(128, 140, 98)}" fill="#D98A12" stroke="#D98A12" stroke-width="22" {J}/><path d="{star(128, 132, 94)}" fill="#FFC92F" stroke="#FFC92F" stroke-width="20" {J}/><path d="{star(124, 126, 58)}" fill="#FFE588" stroke="#FFE588" stroke-width="14" {J}/><circle cx="90" cy="160" r="8" fill="#E9A21B"/><circle cx="166" cy="116" r="11" fill="#E9A21B"/><circle cx="142" cy="172" r="7" fill="#E9A21B"/>')
add("star_off", 256, 256, f'<path d="{star(128, 136, 98)}" fill="#8F6B45" stroke="#8F6B45" stroke-width="42" {J}/><path d="{star(128, 136, 96)}" fill="#D9BE8F" stroke="#D9BE8F" stroke-width="22" {J}/><path d="{star(128, 142, 92)}" fill="#E8D2A8" stroke="#E8D2A8" stroke-width="14" {J}/>')

# ---------- sliders, switches, bars ----------
add("track", 96, 48, rr(0, 0, 96, 48, 24, INK)+rr(6, 6, 84, 36, 18, "#C79A5E"), (30, 22, 30, 22))
add("fill", 96, 48, rr(6, 6, 84, 36, 18, "#FFC531")+rr(14, 10, 68, 9, 4, "#FFE384"), (30, 22, 30, 22))
add("knob", 112, 112, f'<circle cx="56" cy="59" r="50" fill="#2a1406" opacity=".25"/><circle cx="56" cy="55" r="51" fill="{INK}"/><circle cx="56" cy="55" r="43" fill="#D98A12"/><circle cx="56" cy="51" r="41" fill="#FFCB3D"/><circle cx="42" cy="42" r="9" fill="#E09A1C"/><circle cx="70" cy="56" r="11" fill="#E09A1C"/><circle cx="48" cy="70" r="6" fill="#E09A1C"/>')
P = 'stroke="#fff" stroke-width="15" stroke-linecap="round" stroke-linejoin="round" fill="none"'
ball = lambda x: f'<circle cx="{x}" cy="48" r="44" fill="{INK}"/><circle cx="{x}" cy="48" r="36" fill="{SHADE}"/><circle cx="{x}" cy="45" r="33" fill="{CREAM}"/>'
add("switch_on", 176, 96, rr(2, 2, 172, 92, 46, INK)+rr(10, 10, 156, 76, 38, "#3E842C")+rr(10, 16, 156, 70, 35, "#79C250")+ball(126)+f'<path d="M36 48 L48 60 L72 36" {P[:-11]} stroke-width="11" fill="none"/>'.replace('stroke-width="15" ', ""))
add("switch_off", 176, 96, rr(2, 2, 172, 92, 46, INK)+rr(10, 10, 156, 76, 38, "#8B7C68")+rr(10, 16, 156, 70, 35, "#C2B49E")+ball(50))

# ---------- balance: a bowl with a calm bottom and red rims ----------
CX, CY, RR, HALF = 320, -196, 400, 38                                        # the marker turns round (CX, CY); HALF: degrees from the middle to the end
def pt(a, r): return f"{CX+r*math.sin(math.radians(a)):.1f} {CY+r*math.cos(math.radians(a)):.1f}"
def arc(a, b, r, w, c, cap="butt"): return f'<path d="M{pt(a, r)} A{r} {r} 0 0 {0 if b > a else 1} {pt(b, r)}" stroke="{c}" stroke-width="{w}" fill="none" stroke-linecap="{cap}"/>'
def swell(a, b, r, w0, w1, c):                                               # a band that gets thicker towards the rim: the danger can be seen without colour
    n = 14; o = [pt(a+(b-a)*i/n, r+(w0+(w1-w0)*i/n)/2) for i in range(n+1)]; i_ = [pt(a+(b-a)*i/n, r-(w0+(w1-w0)*i/n)/2) for i in range(n, -1, -1)]; return f'<path d="M{" L".join(o+i_)}Z" fill="{c}"/>'
Z1, Z2 = .42, .74                                                            # share of the way where unstable and critical begin: Hud.cs uses the same numbers
b = arc(-HALF, HALF, RR, 62, "#4A2A17", "round")+arc(-HALF, HALF, RR, 50, "#FFF3D6", "round")+arc(-HALF, HALF, RR, 42, "#6B4327", "round")
b += arc(-HALF*Z1, HALF*Z1, RR, 26, "#7CCB55")+"".join(swell(s*HALF*(Z1+.03), s*HALF*(Z2-.015), RR, 26, 32, "#FFC531")+swell(s*HALF*(Z2+.015), s*HALF, RR, 32, 40, "#EE5A45") for s in (-1, 1))
b += "".join(f'<path d="M{pt(s*HALF*u, RR-11)} L{pt(s*HALF*(u+.07), RR+11)}" stroke="#FFD9CF" stroke-width="6" stroke-linecap="round"/>' for s in (-1, 1) for u in (.79, .87))+f'<path d="M{pt(0, RR-9)} L{pt(0, RR+9)}" stroke="#EFFFE3" stroke-width="7" stroke-linecap="round"/>'
add("balance", 640, 250, b)
face = lambda eyes, mouth: f'{eyes}{mouth}'
E1 = f'<circle cx="60" cy="68" r="8" fill="{INK}"/><circle cx="100" cy="68" r="8" fill="{INK}"/>'
add("mark_ok", 160, 160, f'<circle cx="80" cy="80" r="62" fill="{INK}"/><circle cx="80" cy="80" r="52" fill="#79C250"/><circle cx="80" cy="76" r="48" fill="#A5DD7E"/>{E1}<path d="M58 90 Q80 114 102 90" stroke="{INK}" stroke-width="9" fill="none" stroke-linecap="round"/>')
add("mark_warn", 160, 160, f'<rect x="28" y="28" width="104" height="104" rx="22" fill="{INK}" transform="rotate(45 80 80)"/><rect x="38" y="38" width="84" height="84" rx="14" fill="#F2A51A" transform="rotate(45 80 80)"/><rect x="40" y="36" width="80" height="80" rx="14" fill="#FFCF4A" transform="rotate(45 80 78)"/>{E1}<path d="M58 98 q11 -12 22 0 t22 0" stroke="{INK}" stroke-width="9" fill="none" stroke-linecap="round"/>')
add("mark_bad", 160, 160, f'<path d="M80 22 L144 132 H16Z" fill="{INK}" stroke="{INK}" stroke-width="28" {J}/><path d="M80 30 L136 128 H24Z" fill="#EE5A45" stroke="#EE5A45" stroke-width="10" {J}/><path d="M80 58 V94" stroke="#fff" stroke-width="17" stroke-linecap="round"/><circle cx="80" cy="118" r="10" fill="#fff"/>')

# ---------- glyphs: white, tinted in the game, all with the same round strokes ----------
P = 'stroke="#fff" stroke-width="15" stroke-linecap="round" stroke-linejoin="round" fill="none"'; F = 'fill="#fff" stroke="#fff" stroke-width="10" stroke-linejoin="round"'
G = dict(
 play=f'<path d="M46 28 L102 64 L46 100Z" {F}/>', pause=f'{rr(32, 26, 22, 76, 9, "#fff")}{rr(74, 26, 22, 76, 9, "#fff")}',
 restart=f'<path d="M97 48 A40 40 0 1 0 103 74" {P}/><path d="M101 24 V52 H73" {P}/>', home=f'<path d="M20 64 L64 26 L108 64" {P}/><path d="M34 62 V102 H54 V78 H74 V102 H94 V62 L64 36Z" {F} stroke-width="6"/>',
 map=f'<path d="M20 34 L48 22 L80 36 L108 24 V92 L80 104 L48 90 L20 102Z M48 22 V90 M80 36 V104" {P} stroke-width="12"/>', back=f'<path d="M78 26 L40 64 L78 102" {P} stroke-width="19"/>', next=f'<path d="M50 26 L88 64 L50 102" {P} stroke-width="19"/>',
 gear='<path fill="#fff" fill-rule="evenodd" d="'+"M"+" L".join(f"{64+r*math.cos(math.radians(a)):.1f} {64+r*math.sin(math.radians(a)):.1f}" for i in range(8) for a, r in ((i*45-15, 38), (i*45-10, 52), (i*45+10, 52), (i*45+15, 38)))+'Z M64 46 a18 18 0 1 0 .1 0Z" stroke="#fff" stroke-width="7" stroke-linejoin="round"/>',
 check=f'<path d="M26 68 L52 94 L102 36" {P} stroke-width="20"/>', close=f'<path d="M34 34 L94 94 M94 34 L34 94" {P} stroke-width="19"/>',
 lock=f'<path d="M42 60 V44 A22 22 0 0 1 86 44 V60" {P} stroke-width="14"/><path fill-rule="evenodd" fill="#fff" d="M38 54 H90 Q100 54 100 64 V96 Q100 106 90 106 H38 Q28 106 28 96 V64 Q28 54 38 54Z M64 68 a9 9 0 0 0 -5 16 V94 H69 V84 a9 9 0 0 0 -5 -16Z"/>',
 clock=f'<circle cx="64" cy="70" r="40" {P} stroke-width="13"/><path d="M64 48 V70 L78 80 M52 16 H76" {P} stroke-width="12"/>', fall=f'<path d="M12 40 H34 M94 40 H116" {P} stroke-width="16"/><path d="M64 20 V104 M36 78 L64 106 L92 78" {P} stroke-width="16"/>',
 trophy=f'<path d="M42 22 H86 V48 A22 24 0 0 1 42 48Z" {F}/><path d="M42 30 H22 Q22 56 44 58 M86 30 H106 Q106 56 84 58" {P} stroke-width="10"/><path d="M64 72 V92 M44 102 H84" {P} stroke-width="15"/>',
 note=f'<path d="M48 92 V32 L98 22 V82" {P} stroke-width="13"/><ellipse cx="36" cy="94" rx="18" ry="14" fill="#fff"/><ellipse cx="86" cy="84" rx="18" ry="14" fill="#fff"/>', speaker=f'<path d="M22 50 H42 L68 28 V100 L42 78 H22Z" {F}/><path d="M86 46 Q98 64 86 82 M100 32 Q122 64 100 96" {P} stroke-width="11"/>',
 hanger=f'<path d="M50 36 A14 14 0 1 1 64 50 V60 M64 60 L112 92 Q116 102 104 102 H24 Q12 102 16 92Z" {P} stroke-width="13"/>',
 screen=f'<rect x="18" y="26" width="92" height="62" rx="12" {P} stroke-width="13"/><path d="M46 106 H82" {P} stroke-width="14"/>', pad=f'<path d="M40 40 H88 A28 28 0 0 1 114 74 Q114 98 98 98 Q90 98 80 84 H48 Q38 98 30 98 Q14 98 14 74 A28 28 0 0 1 40 40Z" {F}/><path d="M42 52 V72 M32 62 H52" stroke="#4E2A12" stroke-width="8" stroke-linecap="round"/><circle cx="82" cy="68" r="6" fill="#4E2A12"/><circle cx="94" cy="56" r="6" fill="#4E2A12"/>',
 scroll=f'<path d="M36 22 H96 V92 A14 14 0 0 1 82 106 H32 A12 12 0 0 1 32 84 H70 V92 A14 14 0 0 0 84 106" {P} stroke-width="11"/><path d="M50 42 H80 M50 60 H80" {P} stroke-width="9"/>', heart=f'<path d="M64 104 L24 64 A23 23 0 0 1 64 36 A23 23 0 0 1 104 64Z" {F}/>',
 hand=f'<path d="M44 66 V34 a9 9 0 0 1 18 0 V60 V26 a9 9 0 0 1 18 0 V62 V38 a9 9 0 0 1 17 0 V78 Q97 108 68 108 Q50 108 42 94 L26 72 a9 9 0 0 1 14 -12Z" {F} stroke-width="4"/>', buzz=f'<rect x="44" y="22" width="40" height="84" rx="10" {P} stroke-width="12"/><path d="M26 48 V80 M102 48 V80 M10 56 V72 M118 56 V72" {P} stroke-width="10"/>',
 eye=f'<path d="M12 64 Q64 10 116 64 Q64 118 12 64Z" {P} stroke-width="12"/><circle cx="64" cy="64" r="17" fill="#fff"/>', spark=f'<path d="M56 16 Q62 56 100 64 Q62 72 56 112 Q50 72 12 64 Q50 56 56 16Z" fill="#fff"/><path d="M100 14 Q103 30 118 34 Q103 38 100 54 Q97 38 82 34 Q97 30 100 14Z" fill="#fff"/>',
 flag=f'<path d="M34 18 V110" {P} stroke-width="14"/><path d="M42 24 Q66 12 80 26 T110 26 V66 Q94 78 80 66 T42 66Z" fill="#fff"/>', jump=f'<path d="M64 106 V38 M30 66 L64 30 L98 66" {P} stroke-width="19"/>', go=f'<path d="M30 66 L64 34 L98 66 M30 102 L64 70 L98 102" {P} stroke-width="17"/>',
 brake=f'<path d="M46 22 H82 L106 46 V82 L82 106 H46 L22 82 V46Z" {P} stroke-width="13"/><path d="M44 64 H84" {P} stroke-width="16"/>', fps=f'<path d="M20 90 A48 48 0 1 1 108 90" {P} stroke-width="14"/><path d="M64 76 L84 44" {P} stroke-width="13"/><circle cx="64" cy="78" r="11" fill="#fff"/>', quality=f'<path d="M34 24 H94 L114 52 L64 108 L14 52Z M14 52 H114 M46 52 L64 104 L82 52 L64 26Z" {P} stroke-width="9"/>', friends=f'<circle cx="46" cy="42" r="18" fill="#fff"/><path d="M14 104 Q14 70 46 70 Q78 70 78 104Z" {F} stroke-width="8"/><circle cx="90" cy="46" r="15" fill="#fff"/><path d="M92 104 H116 Q116 74 90 74 Q86 74 83 75" {F} stroke-width="6"/>',
 copy=f'<rect x="44" y="40" width="62" height="70" rx="12" {P} stroke-width="13"/><path d="M26 84 V32 Q26 20 38 20 H82" {P} stroke-width="13"/>', share=f'<path d="M64 80 V24 M40 46 L64 22 L88 46" {P}/><path d="M36 64 H26 V108 H102 V64 H92" {P} stroke-width="13"/>',
 crown=f'<path d="M22 92 L16 40 L44 62 L64 26 L84 62 L112 40 L106 92Z" {F}/><path d="M26 108 H102" {P} stroke-width="11"/>', pencil=f'<path d="M26 102 L32 76 L84 24 L104 44 L52 96Z" {F}/>', erase=f'<path d="M44 28 H108 V100 H44 L14 64Z" {P} stroke-width="12"/><path d="M62 50 L88 78 M88 50 L62 78" {P} stroke-width="12"/>',
 target=f'<circle cx="64" cy="64" r="42" {P} stroke-width="12"/><circle cx="64" cy="64" r="12" fill="#fff"/><path d="M64 8 V28 M64 100 V120 M8 64 H28 M100 64 H120" {P} stroke-width="11"/>')
for n, s in G.items(): add("i_"+n, 128, 128, s)

# ---------- small illustrations for the choice of controls ----------
def phone(turn, inside): return f'<g transform="rotate({turn} 160 110)">'+rr(26, 40, 268, 140, 26, INK)+rr(36, 50, 248, 120, 17, "#8FD3F5")+f'<path d="M36 130 Q90 106 150 128 T284 120 V153 Q284 170 267 170 H53 Q36 170 36 153Z" fill="#8CCB66"/><path d="M138 170 L152 112 H172 L190 170Z" fill="{WOODL}" stroke="{WOODD}" stroke-width="4"/>'+inside+'</g>'
btn = lambda x, y, r, c, s: f'<circle cx="{x}" cy="{y}" r="{r}" fill="{INK}"/><circle cx="{x}" cy="{y}" r="{r-5}" fill="{c}"/><path d="{s}" stroke="{INK}" stroke-width="7" stroke-linecap="round" stroke-linejoin="round" fill="none"/>'
add("how_buttons", 320, 220, phone(0, btn(66, 138, 22, "#FFF3D6", "M71 129 L61 138 L71 147")+btn(118, 138, 22, "#FFC531", "M113 129 L123 138 L113 147")+btn(250, 132, 27, "#FFC531", "M250 144 V122 M240 131 L250 121 L260 131")))
add("how_stick", 320, 220, phone(0, f'<circle cx="92" cy="122" r="40" fill="{INK}" opacity=".55"/><circle cx="92" cy="122" r="35" fill="none" stroke="#FFF3D6" stroke-width="6"/>'+btn(110, 116, 21, "#FFC531", "M110 116 h.1")+btn(250, 132, 27, "#FFC531", "M250 144 V122 M240 131 L250 121 L260 131")))
add("how_tilt", 320, 220, phone(-12, btn(250, 132, 27, "#FFC531", "M250 144 V122 M240 131 L250 121 L260 131"))+f'<path d="M34 46 Q92 4 156 14 M34 46 L38 20 M34 46 L62 46" stroke="{INK}" stroke-width="13" fill="none" stroke-linecap="round" stroke-linejoin="round"/><path d="M34 46 Q92 4 156 14 M34 46 L38 20 M34 46 L62 46" stroke="#EE6A52" stroke-width="6" fill="none" stroke-linecap="round" stroke-linejoin="round"/>')
def key(x, y, t, w=58): return rr(x, y+7, w, 56, 13, INK)+rr(x, y, w, 56, 13, INK)+rr(x+5, y+5, w-10, 44, 9, CREAM)+f'<text x="{x+w/2}" y="{y+39}" font-family="Baloo" font-size="32" font-weight="800" text-anchor="middle" fill="{INK}">{t}</text>'
add("how_keys", 320, 220, key(131, 18, "W")+key(67, 84, "A")+key(131, 84, "S")+key(195, 84, "D")+key(60, 150, "SPACE", 200))

# ---------- the map ----------
def cloud(w, h, puffs, c1="#FFFFFF", c2="#DCEBFA"): return "".join(f'<circle cx="{x}" cy="{y+7}" r="{r}" fill="{c2}"/>' for x, y, r in puffs)+"".join(f'<circle cx="{x}" cy="{y-3}" r="{r-3}" fill="{c1}"/>' for x, y, r in puffs)
add("sky", 16, 512, '<defs><linearGradient id="g" x2="0" y2="1"><stop offset="0" stop-color="#6CC3F2"/><stop offset="1" stop-color="#D6F0FA"/></linearGradient></defs><rect width="16" height="512" fill="url(#g)"/>')
add("cloud1", 480, 220, cloud(480, 220, [(80, 150, 56), (160, 110, 80), (260, 96, 88), (350, 126, 70), (415, 158, 50), (240, 158, 54)]))
add("cloud2", 360, 160, cloud(360, 160, [(64, 108, 44), (140, 78, 66), (226, 88, 60), (300, 114, 40)]))
add("puffs", 1024, 220, cloud(0, 0, [(int(1024*i/9), 140+((i % 9)*47 % 50), 72+((i % 9)*31 % 38)) for i in range(10)])+rr(0, 170, 1024, 50, 0, "#fff"))
add("plank", 72, 96, rr(4, 4, 64, 88, 13, INK)+rr(11, 11, 50, 74, 8, WOODD)+rr(11, 11, 50, 66, 8, WOODL)+f'<path d="M24 20 V62 M40 26 V70" stroke="{WOOD}" stroke-width="5" stroke-linecap="round"/>')
add("pin", 128, 160, f'<path d="M64 150 Q18 96 18 58 A46 46 0 0 1 110 58 Q110 96 64 150Z" fill="{INK}" stroke="{INK}" stroke-width="12" {J}/><path d="M64 142 Q26 94 26 58 A38 38 0 0 1 102 58 Q102 94 64 142Z" fill="#EE6A52"/><circle cx="64" cy="58" r="30" fill="{CREAM}"/>')

# ---------- to pixels ----------
W = 2400; x = y = row = 0; place = {}
for n, (w, h, s, b) in sorted(S.items(), key=lambda k: -k[1][1]):
    if x+w > W: x, y, row = 0, y+row+8, 0
    place[n] = (x, y); x += w+8; row = max(row, h)
H = y+row
font = (OUT.parent/"Fonts/Baloo2-ExtraBold.ttf").as_uri()
html = f'<style>@font-face{{font-family:Baloo;src:url("{font}")}}*{{margin:0}}svg{{position:absolute;overflow:hidden}}</style>'+"".join(f'<svg style="left:{place[n][0]}px;top:{place[n][1]}px" width="{w}" height="{h}" viewBox="0 0 {w} {h}">{s.replace(chr(34)+"g"+chr(34), chr(34)+"g"+n+chr(34)).replace("#g)", "#g"+n+")")}</svg>' for n, (w, h, s, b) in S.items())
with tempfile.TemporaryDirectory() as t:
    t = pathlib.Path(t); (t/"s.html").write_text(html)
    subprocess.run(["/Applications/Google Chrome.app/Contents/MacOS/Google Chrome", "--headless=new", f"--user-data-dir={t}/p", "--no-first-run", "--allow-file-access-from-files", "--force-device-scale-factor=1", "--hide-scrollbars", "--default-background-color=00000000", f"--window-size={W},{H}", f"--screenshot={t}/s.png", str(t/"s.html")], check=True, stderr=subprocess.DEVNULL, timeout=60)
    names = list(S); graph = f"split={len(names)}"+"".join(f"[a{i}]" for i in range(len(names)))+";"+";".join(f"[a{i}]crop={S[n][0]}:{S[n][1]}:{place[n][0]}:{place[n][1]}[b{i}]" for i, n in enumerate(names))
    subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-i", t/"s.png", "-filter_complex", "[0]format=rgba,"+graph]+[z for i, n in enumerate(names) for z in ("-map", f"[b{i}]", "-frames:v", "1", "-update", "1", OUT/f"{n}.png")], check=True)
(OUT/"sprites.json").write_text(json.dumps({"items": [dict(name=n, border=list(b)) for n, (_, _, _, b) in S.items() if b]}, indent=0))
print(len(S), "sprites,", W, "x", H)
