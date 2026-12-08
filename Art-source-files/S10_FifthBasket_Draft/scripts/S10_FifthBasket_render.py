"""
S10_FifthBasket_render.py
=========================

Renders the review images for S10_FifthBasket.blend with EEVEE and the
"Standard" view transform (so flat base colours read as authored).

  blender --factory-startup -b <draft>/S10_FifthBasket.blend --python-exit-code 1 ^
      --python S10_FifthBasket_render.py -- <draft_dir> [<unity_project_dir>]

* Never saves the .blend.
* Fit-check and desk-context images import reference models READ-ONLY from
  the Unity project (Envelope_1.fbx, letternew.fbx, boxempty.fbx) and scale
  them to the sizes measured in PostOffice.unity. Nothing is written to the
  Unity project; the imports only live in this Blender session.

Output: <draft_dir>/previews/*.png and S10_FifthBasket_ContactSheet.png
"""

import math
import os
import sys

import bmesh
import bpy
import numpy as np
from mathutils import Matrix, Vector

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
_ARGS = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
DRAFT_DIR = os.path.abspath(_ARGS[0]) if _ARGS else os.path.dirname(SCRIPT_DIR)
UNITY = os.path.abspath(_ARGS[1]) if len(_ARGS) > 1 else \
    r"D:\p4\depot\etc\projects\2026_semester_3\Im_Possible\I'mPossible"
ART = os.path.join(UNITY, "Assets", "PostalOfficeART")
PREV = os.path.join(DRAFT_DIR, "previews")
ASSET = "S10_FifthBasket"
RES = (1600, 900)

# Oriented sizes measured in PostOffice.unity (metres)
SIZE_BOX = (0.6276, 0.4626, 0.2304)        # box2/boxempty* (formal sorting baskets)
SIZE_ENVELOPE_1 = (0.3712, 0.2552, 0.0162)  # largest envelope in the scene
SIZE_LETTER = (0.3360, 0.1867, 0.0081)      # letternew (gameplay letter)
FLOOR_TOP = 0.010                           # basket inner floor height (build script)

# Unity -> Blender: (x, y, z)_blender = (-X, -Z, Y)_unity, yaw_blender = -yaw_unity
BOXES_UNITY = [(-0.249, 2.312, 350.3), (-0.915, 2.327, 358.2), (-1.606, 2.327, 5.5), (-2.303, 2.327, 358.5)]
BOX_BOTTOM_Y = 0.796
DESK_MIN_U, DESK_MAX_U = (-3.292, 0.708, 1.958), (0.375, 0.808, 3.353)
CAM_UNITY_POS, CAM_UNITY_PITCH, CAM_UNITY_VFOV = (-1.370, 1.854, 4.106), 26.0, 60.0

PROJECT_COLORS = {             # base colours of the project's own materials
    "REF_Cardboard_Solid_paper_warm": "#95734C",
    "REF_Envelope_Solid_paper_cream": "#CEAB7F",
    "REF_DeskPad_Solid_desk_pad": "#0B4844",
    "REF_Desk_Wood": "#6B3B22",
    "REF_Floor": "#B8A589",
}


def u2b(x, y, z):
    return Vector((-x, -z, y))


def srgb_to_linear(c):
    return c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4


def flat_mat(name, hex_srgb, rough=0.9):
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    h = hex_srgb.lstrip("#")
    lin = [srgb_to_linear(int(h[i:i + 2], 16) / 255.0) for i in (0, 2, 4)]
    bsdf = m.node_tree.nodes.get("Principled BSDF")
    bsdf.inputs["Base Color"].default_value = (*lin, 1.0)
    bsdf.inputs["Roughness"].default_value = rough
    bsdf.inputs["Metallic"].default_value = 0.0
    if "Specular IOR Level" in bsdf.inputs:
        bsdf.inputs["Specular IOR Level"].default_value = 0.35
    return m


# ---------------------------------------------------------------------------
# Render settings
# ---------------------------------------------------------------------------
scene = bpy.context.scene
scene.render.engine = "BLENDER_EEVEE"
scene.render.resolution_x, scene.render.resolution_y = RES
scene.render.resolution_percentage = 100
scene.render.film_transparent = False
scene.render.image_settings.file_format = "PNG"
scene.render.image_settings.color_mode = "RGB"
scene.render.image_settings.color_depth = "8"
scene.view_settings.view_transform = "Standard"
scene.view_settings.look = "None"
scene.view_settings.exposure = 0.0
scene.view_settings.gamma = 1.0
ee = scene.eevee
ee.taa_render_samples = 64
for attr, val in (("use_shadows", True), ("shadow_ray_count", 2), ("shadow_step_count", 8),
                  ("use_raytracing", True), ("ray_tracing_method", "SCREEN"), ("use_fast_gi", True)):
    try:
        setattr(ee, attr, val)
    except Exception as exc:  # setting names drift between Blender versions
        print("EEVEE setting skipped:", attr, exc)

os.makedirs(PREV, exist_ok=True)
root = bpy.data.objects[ASSET]
ground = bpy.data.objects["PREVIEW_Ground"]
rendered = []


def set_rig(kind, ground_mat=None):
    bpy.data.collections["Preview_Lights_Neutral"].hide_render = kind != "neutral"
    bpy.data.collections["Preview_Lights_Warm"].hide_render = kind != "warm"
    scene.world = bpy.data.worlds["World_Preview_Neutral" if kind == "neutral" else "World_Preview_Warm"]
    if ground_mat is None:
        ground_mat = "PREVIEW_Ground_Neutral" if kind == "neutral" else "PREVIEW_Ground_Desk"
    ground.data.materials[0] = bpy.data.materials[ground_mat]


def render(cam, filename):
    scene.camera = bpy.data.objects[cam] if isinstance(cam, str) else cam
    path = os.path.join(PREV, filename)
    scene.render.filepath = path
    bpy.ops.render.render(write_still=True)
    rendered.append(path)
    print("S10_RENDERED", path)


# ---------------------------------------------------------------------------
# Reference model import (read-only) and normalisation to measured sizes
# ---------------------------------------------------------------------------
def import_reference(path, target_size, material):
    if not os.path.isfile(path):
        raise FileNotFoundError(path)
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=path, use_image_search=False)
    new = [o for o in bpy.data.objects if o not in before]
    bpy.context.view_layer.update()
    meshes = [o for o in new if o.type == "MESH"]
    bm = bmesh.new()
    for o in meshes:
        tmp = bmesh.new()
        tmp.from_mesh(o.data)
        tmp.transform(o.matrix_world)
        me_tmp = bpy.data.meshes.new("tmp")
        tmp.to_mesh(me_tmp)
        tmp.free()
        bm.from_mesh(me_tmp)
        bpy.data.meshes.remove(me_tmp)
    for o in new:
        bpy.data.objects.remove(o, do_unlink=True)
    xs = [v.co.x for v in bm.verts]
    ys = [v.co.y for v in bm.verts]
    zs = [v.co.z for v in bm.verts]
    size = Vector((max(xs) - min(xs), max(ys) - min(ys), max(zs) - min(zs)))
    bm.transform(Matrix.Translation((-(max(xs) + min(xs)) / 2, -(max(ys) + min(ys)) / 2, -min(zs))))
    bm.transform(Matrix.Diagonal((target_size[0] / size.x, target_size[1] / size.y,
                                  target_size[2] / size.z, 1.0)))
    me = bpy.data.meshes.new("REF_" + os.path.basename(path))
    bm.to_mesh(me)
    bm.free()
    me.materials.clear()
    me.materials.append(material)
    for poly in me.polygons:
        poly.material_index = 0
    ob = bpy.data.objects.new(me.name, me)
    scene.collection.objects.link(ob)
    return ob


def box_object(name, center, size, material):
    me = bpy.data.meshes.new(name)
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    bm.transform(Matrix.Diagonal((*size, 1.0)))
    bm.to_mesh(me)
    bm.free()
    me.materials.append(material)
    ob = bpy.data.objects.new(name, me)
    ob.location = center
    scene.collection.objects.link(ob)
    return ob


# ---------------------------------------------------------------------------
# 1) Prop previews (empty basket)
# ---------------------------------------------------------------------------
set_rig("neutral")
render("CAM_34_Front", "S10_FifthBasket_34_Neutral.png")
render("CAM_PlayerPOV", "S10_FifthBasket_PlayerPOV_Neutral.png")
render("CAM_34_Rear", "S10_FifthBasket_Rear34_Neutral.png")
set_rig("warm")
render("CAM_34_Front", "S10_FifthBasket_34_Warm.png")
render("CAM_PlayerPOV", "S10_FifthBasket_PlayerPOV_Warm.png")

# ---------------------------------------------------------------------------
# 2) Fit checks: existing envelopes lying flat on the inner floor
# ---------------------------------------------------------------------------
cream = flat_mat("REF_Envelope_Solid_paper_cream", PROJECT_COLORS["REF_Envelope_Solid_paper_cream"])
env = import_reference(os.path.join(ART, "Models", "Envelope_1.fbx"), SIZE_ENVELOPE_1, cream)
env.location = (0.0, 0.004, FLOOR_TOP + 0.0006)
env.rotation_euler = (0.0, 0.0, math.radians(3.0))
set_rig("neutral")
render("CAM_Top_Fit", "S10_FifthBasket_FitCheck_Top_Neutral.png")
bpy.data.objects.remove(env, do_unlink=True)

letter = import_reference(os.path.join(ART, "Textures", "letternew.fbx"), SIZE_LETTER, cream)
letter.location = (0.010, 0.020, FLOOR_TOP + 0.0006)
letter.rotation_euler = (0.0, 0.0, math.radians(-4.0))
set_rig("warm")
render("CAM_PlayerPOV", "S10_FifthBasket_FitCheck_POV_Warm.png")
bpy.data.objects.remove(letter, do_unlink=True)

# ---------------------------------------------------------------------------
# 2b) UV orientation check: Blender's generated colour grid (2:1) on both note
#     fronts. Labels must read upright and unmirrored from the front.
# ---------------------------------------------------------------------------
grid = bpy.data.images.new("UVCHECK_ColorGrid_2x1", 1024, 512)
grid.generated_type = "COLOR_GRID"
uv_mat = bpy.data.materials.new("UVCHECK_ColorGrid")
nt = uv_mat.node_tree
tex = nt.nodes.new("ShaderNodeTexImage")
tex.image = grid
nt.links.new(tex.outputs["Color"], nt.nodes["Principled BSDF"].inputs["Base Color"])
nt.nodes["Principled BSDF"].inputs["Roughness"].default_value = 0.9
saved = {}
for nm in ("Note_Emilia", "Note_Bodhi"):
    ob = bpy.data.objects[nm]
    saved[nm] = ob.material_slots[0].material
    ob.material_slots[0].material = uv_mat
cam_uv_d = bpy.data.cameras.new("CAM_NotesUVCheck")
cam_uv_d.lens = 85.0
cam_uv = bpy.data.objects.new("CAM_NotesUVCheck", cam_uv_d)
cam_uv.location = (-0.005, -0.56, 0.115)
cam_uv.rotation_euler = (Vector((-0.004, -0.168, 0.066)) - cam_uv.location).to_track_quat("-Z", "Y").to_euler()
scene.collection.objects.link(cam_uv)
set_rig("neutral")
render(cam_uv, "S10_FifthBasket_NotesUVCheck_Neutral.png")
for nm, m in saved.items():
    bpy.data.objects[nm].material_slots[0].material = m

# ---------------------------------------------------------------------------
# 3) Desk context: in-game Main Camera pose, the four formal baskets at their
#    PostOffice.unity transforms, the fifth basket at the right end of the row
#    (placement for comparison only).
# ---------------------------------------------------------------------------
card = flat_mat("REF_Cardboard_Solid_paper_warm", PROJECT_COLORS["REF_Cardboard_Solid_paper_warm"])
box_src = import_reference(os.path.join(ART, "Models", "boxempty.fbx"), SIZE_BOX, card)
boxes = [box_src]
for _ in BOXES_UNITY[1:]:
    b = box_src.copy()
    scene.collection.objects.link(b)
    boxes.append(b)
for b, (ux, uz, yaw) in zip(boxes, BOXES_UNITY):
    b.location = u2b(ux, BOX_BOTTOM_Y, uz)
    b.rotation_euler = (0.0, 0.0, math.radians(-yaw))

dmin, dmax = u2b(*DESK_MIN_U), u2b(*DESK_MAX_U)
lo = Vector((min(dmin.x, dmax.x), min(dmin.y, dmax.y), min(dmin.z, dmax.z)))
hi = Vector((max(dmin.x, dmax.x), max(dmin.y, dmax.y), max(dmin.z, dmax.z)))
desk_top_z = hi.z
box_object("REF_DeskTop", (lo + hi) / 2, hi - lo, flat_mat("REF_Desk_Wood", PROJECT_COLORS["REF_Desk_Wood"], 0.85))
box_object("REF_DeskPad", u2b(-1.47, desk_top_z + 0.001, 2.895), (1.41, 0.69, 0.002),
           flat_mat("REF_DeskPad_Solid_desk_pad", PROJECT_COLORS["REF_DeskPad_Solid_desk_pad"]))
ctx_letter = import_reference(os.path.join(ART, "Textures", "letternew.fbx"), SIZE_LETTER, cream)
ctx_letter.location = u2b(-1.382, desk_top_z + 0.002, 3.065)

root.location = u2b(-2.90, desk_top_z, 2.42)
root.rotation_euler = (0.0, 0.0, math.radians(-8.0))

cam_d = bpy.data.cameras.new("CAM_DeskContext_Unity")
cam_d.sensor_fit = "VERTICAL"
cam_d.sensor_height = 24.0
cam_d.lens = 12.0 / math.tan(math.radians(CAM_UNITY_VFOV / 2))
cam_d.clip_start = 0.05
cam_d.clip_end = 100.0
cam_ctx = bpy.data.objects.new("CAM_DeskContext_Unity", cam_d)
cam_ctx.location = u2b(*CAM_UNITY_POS)
cam_ctx.rotation_euler = (math.radians(90.0 - CAM_UNITY_PITCH), 0.0, 0.0)
scene.collection.objects.link(cam_ctx)

lamp_d = bpy.data.lights.new("REF_DeskLamp_Point", "POINT")
lamp_d.energy = 30.0
lamp_d.color = (1.0, 0.78, 0.50)
lamp_d.shadow_soft_size = 0.12
lamp = bpy.data.objects.new("REF_DeskLamp_Point", lamp_d)
lamp.location = u2b(-2.55, desk_top_z + 0.55, 2.85)
scene.collection.objects.link(lamp)

floor_mat = flat_mat("REF_Floor", PROJECT_COLORS["REF_Floor"], 0.9)
set_rig("warm", ground_mat="REF_Floor")
bpy.data.objects["POINT_Warm_Lamp"].hide_render = True
render(cam_ctx, "S10_FifthBasket_DeskContext_Warm.png")

# ---------------------------------------------------------------------------
# 4) Contact sheet (half-size tiles, 2 columns)
# ---------------------------------------------------------------------------
ORDER = [
    "S10_FifthBasket_34_Neutral.png", "S10_FifthBasket_34_Warm.png",
    "S10_FifthBasket_PlayerPOV_Neutral.png", "S10_FifthBasket_PlayerPOV_Warm.png",
    "S10_FifthBasket_Rear34_Neutral.png", "S10_FifthBasket_FitCheck_Top_Neutral.png",
    "S10_FifthBasket_DeskContext_Warm.png", "S10_FifthBasket_FitCheck_POV_Warm.png",
]


def load_top_down(path):
    img = bpy.data.images.load(path, check_existing=False)
    w, h = img.size
    px = np.empty(w * h * 4, dtype=np.float32)
    img.pixels.foreach_get(px)
    bpy.data.images.remove(img)
    return np.flipud(px.reshape(h, w, 4))


tw, th, gap = RES[0] // 2, RES[1] // 2, 8
cols, rows = 2, (len(ORDER) + 1) // 2
W, H = cols * tw + (cols + 1) * gap, rows * th + (rows + 1) * gap
sheet = np.ones((H, W, 4), dtype=np.float32)
sheet[..., :3] = 0.93
for k, name in enumerate(ORDER):
    a = load_top_down(os.path.join(PREV, name))
    a = a.reshape(th, 2, tw, 2, 4).mean(axis=(1, 3))
    r, c = divmod(k, cols)
    y0, x0 = gap + r * (th + gap), gap + c * (tw + gap)
    sheet[y0:y0 + th, x0:x0 + tw] = a
sheet[..., 3] = 1.0
out = bpy.data.images.new("S10_ContactSheet", W, H, alpha=False)
out.pixels.foreach_set(np.flipud(sheet).ravel())
out.filepath_raw = os.path.join(PREV, "S10_FifthBasket_ContactSheet.png")
out.file_format = "PNG"
out.save()
print("S10_RENDERED", out.filepath_raw)
print("S10_RENDER_DONE", len(rendered) + 1)
