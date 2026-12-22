"""Runs inside the Unreal editor: imports Art/, makes materials, builds /Game/Maps/Sky. Safe to rerun."""
import pathlib, sys
import unreal as u
ROOT = pathlib.Path(__file__).resolve().parent.parent
sys.path.insert(0, str(ROOT/"Tools"))
import level
DEST, MAP = "/Game/Cheese", "/Game/Maps/Sky"
marker = ROOT/"Saved/level_ok"; marker.unlink(missing_ok=True)
EAL, MEL, MP = u.EditorAssetLibrary, u.MaterialEditingLibrary, u.MaterialProperty
tools = u.AssetToolsHelpers.get_asset_tools()
actors = u.get_editor_subsystem(u.EditorActorSubsystem)
levels = u.get_editor_subsystem(u.LevelEditorSubsystem)
meshes = u.get_editor_subsystem(u.StaticMeshEditorSubsystem)
u.SystemLibrary.execute_console_command(None, "Interchange.FeatureFlags.Import.FBX 0")  # classic importer honours FbxImportUI

def imp(name, ext, options=None):
    t = u.AssetImportTask()
    for k, v in dict(filename=str(ROOT/"Art"/f"{name}.{ext}"), destination_path=DEST, destination_name=name,
                     automated=True, replace_existing=True, save=True, options=options).items():
        t.set_editor_property(k, v)
    tools.import_asset_tasks([t])
    a = EAL.load_asset(f"{DEST}/{name}")
    assert a, f"import failed: {name}"
    return a

# ---- materials ----
tex = {}
for n in ("T_Wood", "T_Cheese"):
    tex[n] = imp(n, "png")
    t = tex[n+"_N"] = imp(n+"_N", "png")
    t.set_editor_property("srgb", False)
    t.set_editor_property("compression_settings", u.TextureCompressionSettings.TC_NORMALMAP)
    t.set_editor_property("flip_green_channel", True)   # baked OpenGL style, Unreal wants DirectX
    EAL.save_loaded_asset(t)

def material(name, col, rough, t=None):
    path = f"{DEST}/M_{name}"
    m = EAL.load_asset(path) if EAL.does_asset_exist(path) else tools.create_asset(f"M_{name}", DEST, u.Material, u.MaterialFactoryNew())
    MEL.delete_all_material_expressions(m)
    if t:
        c = MEL.create_material_expression(m, u.MaterialExpressionTextureSample, -400, 0)
        c.set_editor_property("texture", tex[t])
        MEL.connect_material_property(c, "RGB", MP.MP_BASE_COLOR)
        n = MEL.create_material_expression(m, u.MaterialExpressionTextureSample, -400, 300)
        n.set_editor_property("texture", tex[t+"_N"])
        n.set_editor_property("sampler_type", u.MaterialSamplerType.SAMPLERTYPE_NORMAL)
        MEL.connect_material_property(n, "RGB", MP.MP_NORMAL)
    else:
        c = MEL.create_material_expression(m, u.MaterialExpressionConstant3Vector, -400, 0)
        c.set_editor_property("constant", u.LinearColor(*col, 1))
        MEL.connect_material_property(c, "", MP.MP_BASE_COLOR)
    r = MEL.create_material_expression(m, u.MaterialExpressionConstant, -400, 600)
    r.set_editor_property("r", rough)
    MEL.connect_material_property(r, "", MP.MP_ROUGHNESS)
    MEL.recompile_material(m); EAL.save_loaded_asset(m)
    return m
MATS = {n: material(n, *a) for n, a in {      # same names and colours as make_art.py
    "Wood": (None, .75, "T_Wood"), "Cheese": (None, .45, "T_Cheese"), "CheeseHole": ((.80, .36, .05), .6),
    "Fur": ((.33, .30, .30), .9), "Belly": ((.80, .72, .64), .9), "Pink": ((.85, .38, .38), .6),
    "Black": ((.01, .01, .012), .15), "White": ((.9, .9, .9), .3), "Scarf": ((.65, .04, .04), .8)}.items()}

# ---- meshes ----
def mesh(name, box):
    o = u.FbxImportUI()
    for k, v in dict(import_mesh=True, import_as_skeletal=False, import_materials=False, import_textures=False,
                     mesh_type_to_import=u.FBXImportType.FBXIT_STATIC_MESH).items():
        o.set_editor_property(k, v)
    d = o.get_editor_property("static_mesh_import_data")
    d.set_editor_property("combine_meshes", True); d.set_editor_property("auto_generate_collision", False)
    m = imp(name, "fbx", o)
    for i, s in enumerate(m.get_editor_property("static_materials")):
        slot = str(s.get_editor_property("imported_material_slot_name"))
        assert slot in MATS, f"{name}: unknown material slot {slot}"
        m.set_material(i, MATS[slot])
    meshes.remove_collisions(m)
    if box: meshes.add_simple_collisions(m, u.ScriptCollisionShapeType.BOX)
    EAL.save_loaded_asset(m)
    return m
def near(a, b): return abs(a-b) < 3
b = mesh("SM_Cheese", False).get_bounding_box()
assert near(b.max.z, 50) and near(b.min.z, -50) and near(b.max.y, 21), f"cheese has wrong scale or axes: {b}"
b = mesh("SM_Mouse", False).get_bounding_box()
assert -b.min.x > b.max.x > b.max.y, f"mouse is not facing +X: {b}"   # the tail is the longest side
plat = {}
for p in level.platforms():
    n = level.mesh_name(p)
    if n not in plat:
        plat[n] = mesh(n, True); b = plat[n].get_bounding_box()
        assert near(b.max.x*2, p["L"]) and near(b.max.z, 0), f"{n} has wrong scale or axes: {b}"
gate = mesh("SM_Gate", False)

# ---- level ----
if EAL.does_asset_exist(MAP):
    assert levels.load_level(MAP)
    for a in actors.get_all_level_actors(): actors.destroy_actor(a)
else:
    assert levels.new_level(MAP)
def spawn(cls, loc=(0, 0, 0), pitch=0, yaw=0, name=None):
    a = actors.spawn_actor_from_class(cls, u.Vector(*loc), u.Rotator(roll=0, pitch=pitch, yaw=yaw))
    if name: a.set_actor_label(name)
    return a
def static(m, p, name, tag=""):
    a = spawn(u.StaticMeshActor, p["pos"], p["pitch"], p["yaw"], name)
    a.static_mesh_component.set_static_mesh(m)
    if tag: a.set_editor_property("tags", [tag])
P = level.platforms()
for p in P: static(plat[level.mesh_name(p)], p, p["name"], p["tag"])
static(gate, P[-1], "gate")
spawn(u.PlayerStart, (-P[0]["L"]/2+200, 0, 60), name="PlayerStart")

sun = spawn(u.DirectionalLight, (0, 0, 2000), -42, -35).get_component_by_class(u.DirectionalLightComponent)
sun.set_mobility(u.ComponentMobility.MOVABLE)
sun.set_editor_property("intensity", 6.0); sun.set_editor_property("atmosphere_sun_light", True)
spawn(u.SkyAtmosphere); spawn(u.VolumetricCloud); spawn(u.ExponentialHeightFog, (0, 0, -3000))
sky = spawn(u.SkyLight, (0, 0, 2000)).get_component_by_class(u.SkyLightComponent)
sky.set_mobility(u.ComponentMobility.MOVABLE); sky.set_editor_property("real_time_capture", True)
assert levels.save_current_level()
marker.parent.mkdir(exist_ok=True); marker.write_text("ok")
u.log("CHEESE: level built")
