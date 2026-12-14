import bpy
import math
import os
import shutil
from mathutils import Vector


BLEND_PATH = os.path.abspath("Assets/Blender/ProjectNullMonsterRig/ProjectNullMonster_Rigged.blend")
BACKUP_PATH = os.path.join(os.environ.get("TEMP", os.path.dirname(BLEND_PATH)), "ProjectNullMonster_Rigged_before_animation_20261214.blend")
EXPORT_DIR = os.path.abspath("Assets/Animations/ProjectNullMonster/FBX")
PREVIEW_DIR = os.path.abspath("Assets/Verification/ProjectNullMonsterAnimations")
FPS = 30


def deg(value):
    return math.radians(value)


def require_armature():
    arm = bpy.data.objects.get("ProjectNullMonster_Rig")
    if arm is None or arm.type != 'ARMATURE':
        raise RuntimeError("ProjectNullMonster_Rig armature was not found")
    return arm


def reset_pose(arm):
    for bone in arm.pose.bones:
        bone.rotation_mode = 'XYZ'
        bone.location = (0.0, 0.0, 0.0)
        bone.rotation_euler = (0.0, 0.0, 0.0)
        bone.scale = (1.0, 1.0, 1.0)


def key(arm, frame, values):
    for name, data in values.items():
        bone = arm.pose.bones.get(name)
        if bone is None:
            continue
        if 'loc' in data:
            bone.location = data['loc']
            bone.keyframe_insert("location", frame=frame, group=name)
        if 'rot' in data:
            bone.rotation_mode = 'XYZ'
            bone.rotation_euler = tuple(deg(v) for v in data['rot'])
            bone.keyframe_insert("rotation_euler", frame=frame, group=name)
        if 'scale' in data:
            bone.scale = data['scale']
            bone.keyframe_insert("scale", frame=frame, group=name)


def make_action(arm, name, end_frame, poses, loop=False):
    old = bpy.data.actions.get(name)
    if old is not None:
        bpy.data.actions.remove(old)
    action = bpy.data.actions.new(name)
    action.use_fake_user = True
    arm.animation_data_create()
    arm.animation_data.action = action
    reset_pose(arm)
    for frame, values in poses:
        key(arm, frame, values)
    bpy.context.scene.frame_start = 1
    bpy.context.scene.frame_end = end_frame
    bpy.context.scene.render.fps = FPS
    # Blender 5 layered actions expose curves through channel bags rather than action.fcurves.
    # Pose keyframes remain editable and the FBX exporter bakes evaluated transforms.
    action["loop"] = bool(loop)
    action["fps"] = FPS
    action["frame_end"] = end_frame
    return action


def petals(amount, twist=0.0):
    result = {}
    signs = (1, -1, 1, -1, 1, -1)
    for index in range(1, 7):
        result[f"Flower.Petal.{index:02d}"] = {
            'rot': (amount * signs[index - 1], twist * (index - 3.5), amount * 0.35 * signs[(index + 1) % 6])
        }
    return result


def build_actions(arm):
    actions = []

    idle = [
        (1, {
            "Pelvis": {'loc': (0, 0, 0), 'rot': (0, 0, -1.5)},
            "Spine.01": {'rot': (0, -1.0, 1.5)}, "Spine.02": {'rot': (0, 1.0, -1.0)},
            "Chest": {'rot': (0, -1.0, 1.0)}, "Neck": {'rot': (0, 0.5, -1.0)},
            "Head": {'rot': (0, -1.0, 1.0)}, "Jaw": {'rot': (0, 0, 2)},
            "CTRL.Flower": {'loc': (0, 0, 0)}, "CTRL.ClawHand": {'loc': (0, 0, 0)},
            **petals(0.0)
        }),
        (23, {
            "Pelvis": {'loc': (0, 0, 0.035), 'rot': (0, 1.0, 1.5)},
            "Spine.01": {'rot': (0, 1.5, -1.0)}, "Spine.02": {'rot': (0, -2.0, 2.0)},
            "Chest": {'rot': (0, 2.0, -1.5)}, "Neck": {'rot': (0, -1.0, 2.0)},
            "Head": {'rot': (0, 2.0, -2.0)}, "Jaw": {'rot': (0, 0, 6)},
            "CTRL.Flower": {'loc': (-0.025, -0.015, 0.025)}, "CTRL.ClawHand": {'loc': (0.015, 0.01, 0.02)},
            **petals(3.5, 1.0)
        }),
        (46, {
            "Pelvis": {'loc': (0, 0, 0.005), 'rot': (0, -1.0, -1.0)},
            "Spine.01": {'rot': (0, -1.0, 1.0)}, "Spine.02": {'rot': (0, 1.0, -1.0)},
            "Chest": {'rot': (0, -1.0, 1.0)}, "Neck": {'rot': (0, 1.0, -1.5)},
            "Head": {'rot': (0, -1.5, 1.5)}, "Jaw": {'rot': (0, 0, 3)},
            "CTRL.Flower": {'loc': (0.01, 0.01, -0.005)}, "CTRL.ClawHand": {'loc': (-0.01, -0.005, 0)},
            **petals(1.0, -0.5)
        }),
        (68, {
            "Pelvis": {'loc': (0, 0, 0.025), 'rot': (0, 0.8, 1.0)},
            "Spine.01": {'rot': (0, 1.0, -0.8)}, "Spine.02": {'rot': (0, -1.0, 1.5)},
            "Chest": {'rot': (0, 1.0, -1.0)}, "Neck": {'rot': (0, -0.5, 1.0)},
            "Head": {'rot': (0, 1.0, -1.0)}, "Jaw": {'rot': (0, 0, 5)},
            "CTRL.Flower": {'loc': (-0.015, 0.005, 0.02)}, "CTRL.ClawHand": {'loc': (0.01, 0.005, 0.01)},
            **petals(2.5, 0.5)
        }),
        (91, {
            "Pelvis": {'loc': (0, 0, 0), 'rot': (0, 0, -1.5)},
            "Spine.01": {'rot': (0, -1.0, 1.5)}, "Spine.02": {'rot': (0, 1.0, -1.0)},
            "Chest": {'rot': (0, -1.0, 1.0)}, "Neck": {'rot': (0, 0.5, -1.0)},
            "Head": {'rot': (0, -1.0, 1.0)}, "Jaw": {'rot': (0, 0, 2)},
            "CTRL.Flower": {'loc': (0, 0, 0)}, "CTRL.ClawHand": {'loc': (0, 0, 0)},
            **petals(0.0)
        })
    ]
    actions.append(make_action(arm, "Monster_Idle", 91, idle, True))

    walk = []
    for frame, phase in ((1, 0), (10, 1), (19, 2), (28, 3), (37, 4)):
        s = (0, 1, 0, -1, 0)[phase]
        contact = abs(s)
        values = {
            "Root": {'loc': (0, 0, 0)},
            "Pelvis": {'loc': (0, 0, 0.025 * contact), 'rot': (0, 2.5 * s, 2.0 * s)},
            "Spine.01": {'rot': (0, -3.0 * s, -2.0 * s)},
            "Spine.02": {'rot': (0, -2.0 * s, 2.0 * s)},
            "Chest": {'rot': (0, 3.0 * s, -3.0 * s)},
            "Head": {'rot': (0, -1.5 * s, 1.0 * s)},
            "Leg.Thin.Thigh": {'rot': (15 * s, 0, -3 * s)},
            "Leg.Thin.Shin": {'rot': (-20 * max(s, 0), 0, 0)},
            "Leg.Massive.Thigh": {'rot': (-12 * s, 0, 2 * s)},
            "Leg.Massive.Shin": {'rot': (-17 * max(-s, 0), 0, 0)},
            "ClawArm.Upper": {'rot': (-7 * s, 0, 2 * s)},
            "FlowerArm.Upper": {'rot': (5 * s, 0, -2 * s)},
            "CTRL.Flower": {'loc': (0.03 * s, -0.025 * s, 0.03 * contact)},
            "CTRL.ClawHand": {'loc': (-0.02 * s, 0.02 * s, 0.02 * contact)},
            **petals(2.5 * contact, 0.8 * s)
        }
        walk.append((frame, values))
    actions.append(make_action(arm, "Monster_Walk", 37, walk, True))

    run = []
    for frame, s in ((1, 0), (7, 1), (13, 0), (19, -1), (25, 0)):
        contact = abs(s)
        values = {
            "Root": {'loc': (0, 0, -0.06 * contact), 'rot': (0, 0, 0)},
            "Pelvis": {'loc': (0, 0, 0.07 * contact), 'rot': (0, 5 * s, 4 * s)},
            "Spine.01": {'rot': (0, -6 * s, -5 * s)}, "Spine.02": {'rot': (0, -5 * s, 4 * s)},
            "Chest": {'rot': (0, 7 * s, -5 * s)}, "Neck": {'rot': (0, -2 * s, 2 * s)},
            "Head": {'rot': (0, -3 * s, 2 * s)},
            "Leg.Thin.Thigh": {'rot': (28 * s, 0, -4 * s)}, "Leg.Thin.Shin": {'rot': (-36 * max(s, 0), 0, 0)},
            "Leg.Massive.Thigh": {'rot': (-24 * s, 0, 4 * s)}, "Leg.Massive.Shin": {'rot': (-30 * max(-s, 0), 0, 0)},
            "ClawArm.Upper": {'rot': (-15 * s, 0, 4 * s)}, "FlowerArm.Upper": {'rot': (12 * s, 0, -4 * s)},
            "CTRL.Flower": {'loc': (0.09 * s, -0.05 * s, 0.08 * contact)},
            "CTRL.ClawHand": {'loc': (-0.07 * s, 0.04 * s, 0.06 * contact)},
            **petals(5 * contact, 1.5 * s)
        }
        run.append((frame, values))
    actions.append(make_action(arm, "Monster_Run", 25, run, True))

    attack = [
        (1, {"Root": {'loc': (0, 0, 0)}, "Pelvis": {'rot': (0, 0, 0)}, "Chest": {'rot': (0, 0, 0)},
             "Head": {'rot': (0, 0, 0)}, "Jaw": {'rot': (0, 0, 3)}, "CTRL.Flower": {'loc': (0, 0, 0)}, **petals(1)}),
        (10, {"Root": {'loc': (0.12, 0, -0.05)}, "Pelvis": {'rot': (0, -8, 8)}, "Spine.01": {'rot': (0, 12, -8)},
              "Chest": {'rot': (0, -16, 12)}, "Head": {'rot': (0, 10, -8)}, "Jaw": {'rot': (0, 0, 12)},
              "CTRL.Flower": {'loc': (0.32, 0.12, 0.20)}, "CTRL.ClawHand": {'loc': (0.10, -0.08, 0.08)}, **petals(-8, -2)}),
        (18, {"Root": {'loc': (-0.32, 0, 0.02)}, "Pelvis": {'rot': (0, 10, -10)}, "Spine.01": {'rot': (0, -16, 12)},
              "Chest": {'rot': (0, 24, -16)}, "Neck": {'rot': (0, -12, 10)}, "Head": {'rot': (0, -18, 12)},
              "Jaw": {'rot': (0, 0, 28)}, "CTRL.Flower": {'loc': (-0.55, -0.12, -0.18)},
              "CTRL.ClawHand": {'loc': (-0.18, 0.10, -0.05)}, **petals(18, 5)}),
        (25, {"Root": {'loc': (-0.18, 0, -0.02)}, "Pelvis": {'rot': (0, 4, -4)}, "Spine.01": {'rot': (0, -8, 6)},
              "Chest": {'rot': (0, 12, -8)}, "Head": {'rot': (0, -8, 6)}, "Jaw": {'rot': (0, 0, 18)},
              "CTRL.Flower": {'loc': (-0.30, -0.04, -0.08)}, **petals(11, 2)}),
        (43, {"Root": {'loc': (0, 0, 0)}, "Pelvis": {'rot': (0, 0, 0)}, "Spine.01": {'rot': (0, 0, 0)},
              "Chest": {'rot': (0, 0, 0)}, "Head": {'rot': (0, 0, 0)}, "Jaw": {'rot': (0, 0, 3)},
              "CTRL.Flower": {'loc': (0, 0, 0)}, "CTRL.ClawHand": {'loc': (0, 0, 0)}, **petals(1)})
    ]
    actions.append(make_action(arm, "Monster_Attack", 43, attack, False))

    crawl = []
    for frame, s in ((1, 0), (8, 1), (16, 0), (23, -1), (31, 0)):
        contact = abs(s)
        values = {
            "Root": {'loc': (0, 0, -0.48), 'rot': (0, 0, 0)},
            "Pelvis": {'loc': (0, 0, -0.10 + 0.035 * contact), 'rot': (0, 7 * s, 5 * s)},
            "Spine.01": {'rot': (0, -9 * s, -7)}, "Spine.02": {'rot': (0, -7 * s, 8)},
            "Chest": {'rot': (0, 10 * s, -9)}, "Neck": {'rot': (0, -5 * s, 8)},
            "Head": {'rot': (0, -8 * s, -5)}, "Jaw": {'rot': (0, 0, 8 + 3 * contact)},
            "Leg.Thin.Thigh": {'rot': (24 * s, 0, -10)}, "Leg.Thin.Shin": {'rot': (-38 * max(s, 0), 0, 18)},
            "Leg.Massive.Thigh": {'rot': (-20 * s, 0, 10)}, "Leg.Massive.Shin": {'rot': (-34 * max(-s, 0), 0, -16)},
            "CTRL.Flower": {'loc': (0.13 * s, -0.10 * s, -0.20 + 0.06 * contact)},
            "CTRL.ClawHand": {'loc': (-0.12 * s, 0.08 * s, -0.24 + 0.05 * contact)},
            "CTRL.Foot.Thin": {'loc': (-0.07 * s, 0.04 * s, -0.12)},
            "CTRL.Foot.Massive": {'loc': (0.06 * s, -0.04 * s, -0.10)},
            **petals(6 + 3 * contact, 2 * s)
        }
        crawl.append((frame, values))
    actions.append(make_action(arm, "Monster_VentCrawl", 31, crawl, True))

    roar = [
        (1, {"Root": {'loc': (0, 0, 0)}, "Chest": {'rot': (0, 0, 0)}, "Head": {'rot': (0, 0, 0)},
             "Jaw": {'rot': (0, 0, 3)}, "CTRL.Flower": {'loc': (0, 0, 0)}, "CTRL.ClawHand": {'loc': (0, 0, 0)}, **petals(1)}),
        (14, {"Root": {'loc': (0.08, 0, 0.04)}, "Pelvis": {'rot': (0, -4, 6)}, "Spine.01": {'rot': (0, 8, -8)},
              "Spine.02": {'rot': (0, -10, 12)}, "Chest": {'rot': (0, 12, -16)}, "Neck": {'rot': (0, -8, 18)},
              "Head": {'rot': (0, 12, 24)}, "Jaw": {'rot': (0, 0, 34)}, "CTRL.Flower": {'loc': (-0.18, -0.24, 0.28)},
              "CTRL.ClawHand": {'loc': (0.12, 0.22, 0.20)}, **petals(22, 5)}),
        (35, {"Root": {'loc': (0.06, 0, 0.02)}, "Pelvis": {'rot': (0, 4, -4)}, "Spine.01": {'rot': (0, -6, 6)},
              "Spine.02": {'rot': (0, 8, -9)}, "Chest": {'rot': (0, -10, 14)}, "Neck": {'rot': (0, 7, 16)},
              "Head": {'rot': (0, -10, 22)}, "Jaw": {'rot': (0, 0, 38)}, "CTRL.Flower": {'loc': (-0.22, 0.20, 0.24)},
              "CTRL.ClawHand": {'loc': (0.16, -0.18, 0.18)}, **petals(25, -5)}),
        (61, {"Root": {'loc': (0, 0, 0)}, "Pelvis": {'rot': (0, 0, 0)}, "Spine.01": {'rot': (0, 0, 0)},
              "Spine.02": {'rot': (0, 0, 0)}, "Chest": {'rot': (0, 0, 0)}, "Neck": {'rot': (0, 0, 0)},
              "Head": {'rot': (0, 0, 0)}, "Jaw": {'rot': (0, 0, 3)}, "CTRL.Flower": {'loc': (0, 0, 0)},
              "CTRL.ClawHand": {'loc': (0, 0, 0)}, **petals(1)})
    ]
    actions.append(make_action(arm, "Monster_Roar", 61, roar, False))

    stagger = [
        (1, {"Root": {'loc': (0, 0, 0)}, "Pelvis": {'rot': (0, 0, 0)}, "Chest": {'rot': (0, 0, 0)},
             "Head": {'rot': (0, 0, 0)}, "CTRL.Flower": {'loc': (0, 0, 0)}, "CTRL.ClawHand": {'loc': (0, 0, 0)}, **petals(1)}),
        (7, {"Root": {'loc': (0.20, 0.08, 0.02)}, "Pelvis": {'rot': (0, -14, 12)}, "Spine.01": {'rot': (0, 18, -14)},
             "Spine.02": {'rot': (0, 16, -12)}, "Chest": {'rot': (0, -24, 18)}, "Neck": {'rot': (0, 16, -12)},
             "Head": {'rot': (0, 20, -16)}, "Jaw": {'rot': (0, 0, 16)}, "CTRL.Flower": {'loc': (0.22, 0.10, 0.18)},
             "CTRL.ClawHand": {'loc': (0.14, -0.08, 0.12)}, **petals(-8, 4)}),
        (18, {"Root": {'loc': (-0.08, -0.03, -0.01)}, "Pelvis": {'rot': (0, 6, -5)}, "Spine.01": {'rot': (0, -8, 6)},
              "Chest": {'rot': (0, 11, -8)}, "Head": {'rot': (0, -9, 7)}, "CTRL.Flower": {'loc': (-0.10, -0.04, -0.05)},
              "CTRL.ClawHand": {'loc': (-0.06, 0.03, -0.03)}, **petals(7, -2)}),
        (31, {"Root": {'loc': (0.025, 0.01, 0)}, "Pelvis": {'rot': (0, -2, 2)}, "Spine.01": {'rot': (0, 3, -2)},
              "Chest": {'rot': (0, -4, 3)}, "Head": {'rot': (0, 3, -2)}, "CTRL.Flower": {'loc': (0.03, 0.01, 0.02)},
              **petals(3, 1)}),
        (46, {"Root": {'loc': (0, 0, 0)}, "Pelvis": {'rot': (0, 0, 0)}, "Spine.01": {'rot': (0, 0, 0)},
              "Chest": {'rot': (0, 0, 0)}, "Head": {'rot': (0, 0, 0)}, "Jaw": {'rot': (0, 0, 3)},
              "CTRL.Flower": {'loc': (0, 0, 0)}, "CTRL.ClawHand": {'loc': (0, 0, 0)}, **petals(1)})
    ]
    actions.append(make_action(arm, "Monster_Stagger", 46, stagger, False))
    return actions


def export_actions(arm, actions):
    os.makedirs(EXPORT_DIR, exist_ok=True)
    bpy.ops.object.select_all(action='DESELECT')
    arm.select_set(True)
    bpy.context.view_layer.objects.active = arm
    for action in actions:
        arm.animation_data.action = action
        end_frame = int(action.get("frame_end", 60))
        bpy.context.scene.frame_start = 1
        bpy.context.scene.frame_end = end_frame
        path = os.path.join(EXPORT_DIR, action.name + ".fbx")
        bpy.ops.export_scene.fbx(
            filepath=path,
            use_selection=True,
            object_types={'ARMATURE'},
            add_leaf_bones=False,
            apply_unit_scale=True,
            bake_anim=True,
            bake_anim_use_all_bones=True,
            bake_anim_use_nla_strips=False,
            bake_anim_use_all_actions=False,
            bake_anim_force_startend_keying=True,
            bake_anim_step=1.0,
            bake_anim_simplify_factor=0.0,
            path_mode='AUTO'
        )


def look_at(obj, target):
    obj.rotation_euler = (Vector(target) - obj.location).to_track_quat('-Z', 'Y').to_euler()


def render_previews(arm, actions):
    os.makedirs(PREVIEW_DIR, exist_ok=True)
    scene = bpy.context.scene
    engine_ids = [i.identifier for i in bpy.types.RenderSettings.bl_rna.properties['engine'].enum_items]
    eevee = next((item for item in engine_ids if 'EEVEE' in item), None)
    scene.render.engine = eevee if eevee is not None else ('BLENDER_WORKBENCH' if 'BLENDER_WORKBENCH' in engine_ids else engine_ids[0])
    scene.render.resolution_x = 960
    scene.render.resolution_y = 720
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = 'PNG'
    scene.render.film_transparent = False
    if hasattr(scene, 'display'):
        scene.display.shading.light = 'STUDIO'
        scene.display.shading.color_type = 'SINGLE'
        scene.display.shading.single_color = (0.42, 0.13, 0.11)
        scene.display.shading.show_shadows = True
        scene.display.shading.show_cavity = True
        scene.display.shading.cavity_type = 'WORLD'
        scene.display.shading.curvature_ridge_factor = 1.5
        scene.display.shading.curvature_valley_factor = 1.2
        background_ids = [i.identifier for i in type(scene.display.shading).bl_rna.properties['background_type'].enum_items]
        scene.display.shading.background_type = 'VIEWPORT' if 'VIEWPORT' in background_ids else background_ids[0]
        scene.display.shading.background_color = (0.07, 0.08, 0.09)
    camera_data = bpy.data.cameras.new("AnimationPreviewCamera")
    camera = bpy.data.objects.new("AnimationPreviewCamera", camera_data)
    scene.collection.objects.link(camera)
    scene.camera = camera
    camera.data.lens = 58
    camera.location = (0.0, -8.2, 2.1)
    look_at(camera, (0.0, 0.0, 1.45))
    mesh = bpy.data.objects.get("output")
    original_materials = list(mesh.data.materials) if mesh is not None else []
    preview_material = bpy.data.materials.new("AnimationPreviewMaterial")
    preview_material.use_nodes = True
    principled = next(node for node in preview_material.node_tree.nodes if node.type == 'BSDF_PRINCIPLED')
    principled.inputs['Base Color'].default_value = (0.34, 0.055, 0.045, 1.0)
    principled.inputs['Roughness'].default_value = 0.72
    if mesh is not None:
        mesh.data.materials.clear()
        mesh.data.materials.append(preview_material)
    if scene.world is None:
        scene.world = bpy.data.worlds.new("AnimationPreviewWorld")
    scene.world.use_nodes = True
    background = next(node for node in scene.world.node_tree.nodes if node.type == 'BACKGROUND')
    background.inputs['Color'].default_value = (0.015, 0.02, 0.028, 1.0)
    background.inputs['Strength'].default_value = 0.22
    preview_lights = []
    for name, location, energy, color, size in (
        ("PreviewKey", (-3.4, -4.8, 5.5), 1250, (1.0, 0.48, 0.34), 4.0),
        ("PreviewFill", (3.8, -2.5, 3.0), 850, (0.30, 0.48, 1.0), 3.0),
        ("PreviewRim", (0.0, 3.0, 4.5), 1100, (0.55, 0.20, 0.16), 2.5),
    ):
        light_data = bpy.data.lights.new(name, 'AREA')
        light_data.energy = energy
        light_data.color = color
        light_data.shape = 'DISK'
        light_data.size = size
        light = bpy.data.objects.new(name, light_data)
        scene.collection.objects.link(light)
        light.location = location
        look_at(light, (0.0, 0.0, 1.4))
        preview_lights.append(light)
    preview_frames = {
        "Monster_Idle": 23, "Monster_Walk": 10, "Monster_Run": 7,
        "Monster_Attack": 18, "Monster_VentCrawl": 8,
        "Monster_Roar": 35, "Monster_Stagger": 7
    }
    for action in actions:
        arm.animation_data.action = action
        scene.frame_set(preview_frames[action.name])
        scene.render.filepath = os.path.join(PREVIEW_DIR, action.name + ".png")
        bpy.ops.render.render(write_still=True)
    if mesh is not None:
        mesh.data.materials.clear()
        for material in original_materials:
            mesh.data.materials.append(material)
    for light in preview_lights:
        light_data = light.data
        bpy.data.objects.remove(light, do_unlink=True)
        bpy.data.lights.remove(light_data)
    bpy.data.materials.remove(preview_material)
    bpy.data.objects.remove(camera, do_unlink=True)
    bpy.data.cameras.remove(camera_data)


def main():
    if not os.path.exists(BACKUP_PATH):
        shutil.copy2(BLEND_PATH, BACKUP_PATH)
    arm = require_armature()
    model_collection = bpy.data.collections.get("ProjectNullMonster_Rig_Model")
    if model_collection is not None and model_collection.name not in {c.name for c in bpy.context.scene.collection.children}:
        bpy.context.scene.collection.children.link(model_collection)
    actions = build_actions(arm)
    render_previews(arm, actions)
    export_actions(arm, actions)
    arm.animation_data.action = bpy.data.actions.get("Monster_Idle")
    bpy.context.scene.frame_start = 1
    bpy.context.scene.frame_end = 91
    bpy.context.scene.render.fps = FPS
    bpy.ops.wm.save_as_mainfile(filepath=BLEND_PATH)
    print("PROJECT_NULL_ANIMATIONS_CREATED")
    for action in actions:
        print(action.name, int(action.get('frame_end', 0)), 'loop=' + str(bool(action.get('loop', False))))
    print("BACKUP", BACKUP_PATH)
    print("EXPORT_DIR", EXPORT_DIR)
    print("PREVIEW_DIR", PREVIEW_DIR)


if __name__ == "__main__":
    main()
