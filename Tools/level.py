"""Sky level layout, shared by Blender (meshes, preview) and Unreal (placement).
Unreal axes, cm: X forward, Y right, Z up. Run directly to check every gap is jumpable."""
import math, pathlib, re

# name, length, width, gap before, rise before, sideways offset, yaw, pitch
_L = [
    ("start",     1600, 800,   0,   0,    0,  0,   0),
    ("hop1",      1000, 600, 250,   0,    0,  0,   0),
    ("hop2",       800, 500, 350,  60,    0,  0,   0),
    ("rampup",     800, 500,   0,   0,    0,  0,  12),
    ("turn1",      900, 900, 350,   0,    0,  0,   0),
    ("beam1",     1600, 200, 250,   0,    0, 90,   0),
    ("rest",       800, 600, 300,   0,    0, 90,   0),
    ("rampdown",  1200, 400,   0,   0,    0, 90, -10),
    ("bigjump",   1200, 700, 680, -50,    0, 90,   0),
    ("step1",      600, 400, 280,  40,  150, 90,   0),
    ("step2",      600, 400, 280,  40, -250, 90,   0),
    ("turn2",     1100, 1100, 300,   0,  100, 90,   0),
    ("beam2",     1400, 240, 200,   0,    0,  0,   6),
    ("finish",    1200, 900, 400,   0,    0,  0,   0),
]
THICK = 40
EXTRA = [(1600, 240), (1600, 300), (1200, 500), (1200, 160), (800, 300), (400, 400)]   # Phase 06.1: more deck sizes for the ten levels, cm
CHECKPOINTS = {"start", "turn1", "rest", "bigjump", "turn2"}

def platforms():
    """Dicts with the centre of each top surface."""
    out, p = [], None
    for name, L, W, gap, rise, side, yaw, pitch in _L:
        c, s = math.cos(math.radians(yaw)), math.sin(math.radians(yaw))
        cp, sp = math.cos(math.radians(pitch)), math.sin(math.radians(pitch))
        if p is None:
            pos = (0, 0, 0)
        else:
            turned = p["yaw"] != yaw          # turns leave through the side of a flat platform
            run = p["W"]/2 if turned else p["L"]/2*math.cos(math.radians(p["pitch"]))
            up = 0 if turned else p["L"]/2*math.sin(math.radians(p["pitch"]))
            d = run + gap + L/2*cp
            x, y, z = p["pos"]
            pos = (x + c*d - s*side, y + s*d + c*side, z + up + rise + L/2*sp)
        p = dict(name=name, L=L, W=W, pos=pos, yaw=yaw, pitch=pitch, gap=gap, rise=rise,
                 tag="Finish" if name == "finish" else "Checkpoint" if name in CHECKPOINTS else "")
        out.append(p)
    return out

# Scenery: model, x, y, z in metres on the course axes, yaw, scale. "Base" islands sit under decks.
# Start (green village): Welcome, Village, Mill. Middle (pink cheesemakers' valley): Treehouse, GreatWheel, Works, Orchard. Finish (golden fair): Fete, Market, Hall.
_SCENERY = [
    ("SM_IsleBase_start", 0, 0, -1.7, 20, 1.15), ("SM_IsleBase_turn1", 47.8, 0, .5, 130, .95), ("SM_IsleBase_rest", 47.8, 30, .4, 250, .85),
    ("SM_IsleBase_bigjump", 47.8, 59, -2.1, 60, 1.0), ("SM_IsleBase_turn2", 47.8, 90.7, -1.3, 300, 1.15), ("SM_IsleBase_finish", 79.2, 90.7, .1, 10, 1.15),
    ("SM_IsleWelcome", 16, -17, -2.0, 30, 1.0), ("SM_IsleVillage", 21, 19, -2.2, 0, 1.0), ("SM_IsleMill", 82, -7, -1.0, 180, 1.15),
    ("SM_IsleTreehouse", 66, 14, -3.0, 160, .9), ("SM_IsleGreatWheel", 30, 45, -2.5, 80, 1.1), ("SM_IsleWorks", 67, 47, -1.5, 270, 1.0),
    ("SM_IsleMill", 40, 125, -1.5, 270, 1.1), ("SM_IsleOrchard", 66, 73, -3.5, 10, 1.0), ("SM_IsleVillage", 24, 88, -3.0, 90, 1.1),
    ("SM_IsleFete", 64, 109, -2.5, 220, 1.0), ("SM_IsleHall", 112, 97, -1.0, 180, 1.2), ("SM_IsleMarket", 100, 74, -2.0, 231, 1.0),
    ("SM_IsleGrove", 120, -45, 6, 0, 2.2), ("SM_IsleGrove", -20, 70, 4, 50, 2.0), ("SM_IsleGrove", 150, 40, 9, 90, 2.6),
    ("SM_IsleGrove", 95, 160, 8, 200, 2.4), ("SM_IsleGrove", 170, 120, 5, 140, 2.4), ("SM_IsleGrove", 10, 160, 7, 20, 2.2),
    ("SM_Balloon", 58, -22, 9, 0, 1.0), ("SM_Balloon", 95, 18, 13, 60, 1.2), ("SM_Balloon", 33, 70, 10, 20, .9),
    ("SM_Balloon", 74, 122, 14, 90, 1.3), ("SM_Balloon", 118, 78, 11, 10, 1.1), ("SM_Balloon", 30, -34, 15, 10, 1.2),
]

def scenery():
    out = [dict(mesh=m, x=x, y=y, z=z, yaw=yaw, scale=k) for m, x, y, z, yaw, k in _SCENERY]
    for p in platforms():
        if not p["tag"]: continue
        c, s = math.cos(math.radians(p["yaw"])), math.sin(math.radians(p["yaw"]))
        def at(mesh, f, r, yaw=0):          # f forward, r right, metres from the deck centre
            x, y, z = (v/100 for v in p["pos"])
            out.append(dict(mesh=mesh, x=x+c*f-s*r, y=y+s*f+c*r, z=z, yaw=p["yaw"]+yaw, scale=1))
        L, W = p["L"]/200, p["W"]/200
        at("SM_Finish" if p["tag"] == "Finish" else f"SM_Bunting_{p['W']}", 0 if p["tag"] == "Finish" else -L+1, 0)
        for f in (-L+.5, L-.5):
            for side in (-1, 1): at("SM_Lantern", f, side*(W+.12), 0 if side < 0 else 180)
    return out

def mesh_name(p): return f"SM_Platform_{p['L']}x{p['W']}"

def check():
    h = (pathlib.Path(__file__).parent.parent/"Source/Cheese/CheeseTuning.h").read_text()
    k = {m[0]: float(m[1]) for m in re.findall(r"constexpr float (\w+)\s*=\s*([-\d.]+)f", h)}
    g = 980*k["GravityScale"]
    for p in platforms():
        disc = k["JumpSpeed"]**2 - 2*g*p["rise"]
        assert disc > 0, f"{p['name']}: too high"
        t = (k["JumpSpeed"] + math.sqrt(disc))/g
        cruise, sprint = k["CruiseSpeed"]*t, k["SprintSpeed"]*t
        assert p["gap"] <= 0.8*sprint, f"{p['name']}: gap {p['gap']} vs reach {sprint:.0f}"
        print(f"{p['name']:9} gap {p['gap']:4}  cruise reach {cruise:4.0f}  sprint reach {sprint:4.0f}",
              "SPRINT NEEDED" if p["gap"] > cruise else "")

if __name__ == "__main__":
    import json, sys
    if "--json" in sys.argv:   # python3 Tools/level.py --json > UnityCheese/Assets/Art/level.json
        print(json.dumps({"platforms": [dict(p, x=p["pos"][0], y=p["pos"][1], z=p["pos"][2], mesh=mesh_name(p)) for p in platforms()],
            "scenery": scenery()}, indent=1))
    else:
        check()
