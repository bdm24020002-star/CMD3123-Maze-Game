"""
render_topdown_sprites.py - turn ANY Blender character into top-down 2D sprite frames
for the CMD3123 maze game (same format as Puddle, so Unity picks them up automatically).

HOW TO RUN
  Blender UI : open your character .blend > Scripting tab > Open this file > set OUTPUT below > Run Script
  Headless   : blender -b Enemy.blend --python render_topdown_sprites.py -- <output_folder>

OUTPUT (transparent PNG, 256 x 256)
  Idle_Down_00..03, Idle_Up_00..03, Idle_Side_00..03,
  Walk_Down_00..07, Walk_Up_00..07, Walk_Side_00..07
  Down = facing the camera, Up = back view, Side = facing RIGHT (Unity flips it for left).
  For the enemy, render into:  <Unity project>/Assets/_Project/Resources/Sprites/Enemy

WHAT IT NEEDS FROM YOUR MODEL
  - The character faces -Y in Blender (Front view, Numpad 1, shows its face).
    If it faces another way, set FACING_OFFSET_DEG below (e.g. 180 if it faces +Y).
  - Feet roughly on the ground (Z = 0 is not required; the lowest point is used).
  - Animation (pick one):
      a) Armature with actions whose names contain "idle" and "walk": those are sampled.
      b) No rig: a procedural bob/sway is applied. Objects whose names contain
         leg/foot + L/R (e.g. "Leg_L", "foot.R") also step alternately.
The .blend file is never modified or saved by this script.
"""
import bpy
import sys
import os
from math import radians, sin, cos, pi
from mathutils import Vector, Matrix

# ------------------------------------------------------------------ settings
OUTPUT = sys.argv[sys.argv.index("--") + 1] if "--" in sys.argv else "//sprites"
RES = 256                    # frame size in pixels (keep 256 to match Puddle)
ELEVATION_DEG = 35.0         # camera tilt: 35 = 3/4 top-down (same as Puddle)
FACING_OFFSET_DEG = 0.0      # rotate if your model does not face -Y
PADDING = 1.18               # framing margin around the character
IDLE_FRAMES, WALK_FRAMES = 4, 8
CHARACTER_COLLECTION = ""    # "" = every visible mesh; or the name of the collection holding the character
BOB, SWAY_DEG, STEP = 0.035, 6.0, 0.07   # procedural motion strength (relative to a 2 m character)
SHADOW = True                # bake a soft blob shadow under the feet

scene = bpy.context.scene
out_dir = bpy.path.abspath(OUTPUT)
os.makedirs(out_dir, exist_ok=True)

# ------------------------------------------------------------------ find the character
if CHARACTER_COLLECTION and CHARACTER_COLLECTION in bpy.data.collections:
    pool = list(bpy.data.collections[CHARACTER_COLLECTION].all_objects)
else:
    pool = list(scene.objects)
meshes = [o for o in pool if o.type == 'MESH' and o.visible_get() and not o.hide_render]
if not meshes:
    raise SystemExit("[sprites] No visible mesh objects found - check CHARACTER_COLLECTION.")

# hide everything that is not part of the character (floors, backdrops, other props)
keep = set(meshes)
for o in scene.objects:
    if o.type == 'MESH' and o not in keep:
        o.hide_render = True

bpy.context.view_layer.update()
pts = [o.matrix_world @ Vector(c) for o in meshes for c in o.bound_box]
lo = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
hi = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
size = hi - lo
center = (lo + hi) * 0.5
scale_ref = max(size.z, 0.01) / 2.0          # motion values are tuned for a 2 m tall character
print(f"[sprites] {len(meshes)} meshes, size {size.x:.2f} x {size.y:.2f} x {size.z:.2f}")

# ------------------------------------------------------------------ animation source
armature = next((o for o in pool if o.type == 'ARMATURE'), None)
actions = {}
if armature is not None:
    for act in bpy.data.actions:
        n = act.name.lower()
        if "idle" in n and "Idle" not in actions:
            actions["Idle"] = act
        if ("walk" in n or "run" in n) and "Walk" not in actions:
            actions["Walk"] = act
use_actions = armature is not None and "Walk" in actions
print("[sprites] animation:", "armature actions " + str({k: v.name for k, v in actions.items()})
      if use_actions else "procedural bob/sway")

# Pivot empty at the feet: the whole character is parented to it for procedural motion / facing.
pivot = bpy.data.objects.new("Sprite_Pivot", None)
scene.collection.objects.link(pivot)
pivot.location = (center.x, center.y, lo.z)
bpy.context.view_layer.update()
roots = [o for o in pool if o.parent is None and o.type in {'MESH', 'ARMATURE', 'EMPTY'} and o is not pivot
         and (o in keep or o.type != 'MESH')]
for o in roots:
    mw = o.matrix_world.copy()
    o.parent = pivot
    o.matrix_world = mw
pivot.rotation_euler.z = radians(FACING_OFFSET_DEG)

def side_of(name):
    n = name.lower().replace(".", "_").replace("-", "_")
    if n.endswith("_l") or n.endswith("left") or "_l_" in n:
        return 1
    if n.endswith("_r") or n.endswith("right") or "_r_" in n:
        return -1
    return 0

limbs = [(o, side_of(o.name)) for o in meshes if any(k in o.name.lower() for k in ("leg", "foot", "feet"))]
limbs = [(o, s) for o, s in limbs if s != 0]
rest = {o.name: (o.location.copy(), o.rotation_euler.copy()) for o in [pivot] + [l[0] for l in limbs]}

def reset():
    for o in [pivot] + [l[0] for l in limbs]:
        o.location, o.rotation_euler = rest[o.name][0].copy(), rest[o.name][1].copy()

def procedural(anim, f, n):
    p = 2 * pi * f / n
    if anim == "Idle":
        pivot.location.z += BOB * 0.4 * scale_ref * sin(p)
        pivot.scale = (1.0 + 0.012 * sin(p), 1.0 + 0.012 * sin(p), 1.0 - 0.02 * sin(p))
    else:
        pivot.scale = (1, 1, 1)
        pivot.location.z += BOB * scale_ref * (0.5 - 0.5 * cos(2 * p))
        pivot.rotation_euler.y += radians(SWAY_DEG) * sin(p)
        for o, s in limbs:
            q = p + (0.0 if s > 0 else pi)
            o.location.z += STEP * scale_ref * max(0.0, sin(q))
            o.location.y += -STEP * 1.3 * scale_ref * cos(q)

def sample_action(anim, f, n):
    act = actions.get(anim) or actions["Walk"]
    if armature.animation_data is None:
        armature.animation_data_create()
    armature.animation_data.action = act
    a, b = act.frame_range
    scene.frame_set(int(round(a + (b - a) * f / n)))
    if anim == "Idle" and "Idle" not in actions:      # no idle action: hold walk frame 0 + gentle bob
        scene.frame_set(int(a))
        pivot.location.z += BOB * 0.4 * scale_ref * sin(2 * pi * f / n)

# ------------------------------------------------------------------ shadow, lights, camera, render settings
if SHADOW:
    bpy.ops.mesh.primitive_circle_add(vertices=24, radius=max(size.x, size.y) * 0.42, fill_type='NGON',
                                      location=(center.x, center.y, lo.z + 0.004))
    sh = bpy.context.active_object
    sh.name = "Sprite_Shadow"
    sh.scale = (1.0, 0.75, 1.0)
    mat = bpy.data.materials.new("Sprite_Shadow")
    mat.use_nodes = True
    b = mat.node_tree.nodes.get("Principled BSDF")
    b.inputs["Base Color"].default_value = (0.05, 0.06, 0.04, 1.0)
    b.inputs["Alpha"].default_value = 0.28
    if hasattr(mat, "surface_render_method"):
        mat.surface_render_method = 'BLENDED'
    elif hasattr(mat, "blend_method"):
        mat.blend_method = 'BLEND'
    sh.data.materials.append(mat)
    sh.visible_shadow = False

if not any(o.type == 'LIGHT' and not o.hide_render for o in scene.objects):
    for name, rot, energy in (("Sprite_Key", (radians(45), 0, radians(-35)), 3.5),
                              ("Sprite_Fill", (radians(60), 0, radians(140)), 1.2)):
        ld = bpy.data.lights.new(name, 'SUN')
        ld.energy = energy
        ld.angle = radians(25)
        lo_ = bpy.data.objects.new(name, ld)
        lo_.rotation_euler = rot
        scene.collection.objects.link(lo_)
    if scene.world is None:
        scene.world = bpy.data.worlds.new("World")
    bg = scene.world.node_tree.nodes.get("Background") if scene.world.node_tree else None
    if bg:
        bg.inputs["Color"].default_value = (0.9, 0.88, 0.84, 1.0)
        bg.inputs["Strength"].default_value = 0.6

for eng in ('BLENDER_EEVEE_NEXT', 'BLENDER_EEVEE'):
    try:
        scene.render.engine = eng
        break
    except TypeError:
        continue
if hasattr(scene.eevee, "taa_render_samples"):
    scene.eevee.taa_render_samples = 32
scene.render.film_transparent = True
scene.render.resolution_x = scene.render.resolution_y = RES
scene.render.resolution_percentage = 100
scene.render.image_settings.file_format = 'PNG'
scene.render.image_settings.color_mode = 'RGBA'
scene.render.use_freestyle = False
try:
    scene.view_settings.view_transform = 'Standard'
except TypeError:
    pass
for m in list(scene.timeline_markers):
    scene.timeline_markers.remove(m)

el = radians(ELEVATION_DEG)
depth = max(size.x, size.y)
ortho = (size.z * cos(el) + depth * sin(el)) * PADDING
ortho = max(ortho, max(size.x, size.y) * PADDING)
target = Vector((center.x, center.y, lo.z + size.z * 0.5))
cam_data = bpy.data.cameras.new("Sprite_Cam")
cam_data.type = 'ORTHO'
cam_data.ortho_scale = ortho
cam_data.clip_end = 1000
cam = bpy.data.objects.new("Sprite_Cam", cam_data)
scene.collection.objects.link(cam)
scene.camera = cam

VIEWS = {"Down": Vector((0, -1, 0)), "Up": Vector((0, 1, 0)), "Side": Vector((-1, 0, 0))}
count = 0
for view, d in VIEWS.items():
    dist = max(size.length * 4.0, 10.0)
    cam.location = target + (d * cos(el) + Vector((0, 0, sin(el)))) * dist
    cam.rotation_euler = (target - cam.location).to_track_quat('-Z', 'Y').to_euler()
    for anim, n in (("Idle", IDLE_FRAMES), ("Walk", WALK_FRAMES)):
        for f in range(n):
            reset()
            if use_actions:
                sample_action(anim, f, n)
            else:
                procedural(anim, f, n)
            bpy.context.view_layer.update()
            scene.render.filepath = os.path.join(out_dir, f"{anim}_{view}_{f:02d}.png")
            bpy.ops.render.render(write_still=True)
            count += 1
print(f"[sprites] rendered {count} frames -> {out_dir}")
