import bpy
import json
import math
import os
import sys
from mathutils import Vector


ROOT = os.path.abspath(os.getcwd())
OUTPUT = os.environ.get("ANIMATION_AUDIT_OUTPUT", os.path.join(ROOT, "Assets", "Verification", "AnimationQualityAudit", "Current"))
MONSTER_BLEND = os.environ.get("PROJECT_NULL_BLEND", os.path.join(ROOT, "Assets", "Blender", "ProjectNullMonsterRig", "ProjectNullMonster_Rigged.blend"))
SOLDIER_MODEL = os.path.join(ROOT, "Assets", "Characters", "Companions", "TacticalSoldier", "TacticalSoldier_Rigged.fbx")
SOLDIER_ANIMS = {
    "Idle": os.path.join(ROOT, "Assets", "Animations", "Soldiers", "FBX", "Soldier_Idle.fbx"),
    "Walk": os.path.join(ROOT, "Assets", "Characters", "Companions", "TacticalSoldier", "TacticalSoldier_Walk.fbx"),
    "Run": os.path.join(ROOT, "Assets", "Characters", "Companions", "TacticalSoldier", "TacticalSoldier_Run.fbx"),
    "DocumentIdle": os.path.join(ROOT, "Assets", "Animations", "Soldiers", "FBX", "Soldier_DocumentIdle.fbx"),
    "DocumentInspect": os.path.join(ROOT, "Assets", "Animations", "Soldiers", "FBX", "Soldier_DocumentInspect.fbx"),
    "LookAround": os.path.join(ROOT, "Assets", "Animations", "Soldiers", "FBX", "Soldier_LookAround.fbx"),
}
ACTION_SUFFIX = os.environ.get("PROJECT_NULL_ACTION_SUFFIX", "")
ACTION_FILTER = {item.strip() for item in os.environ.get("ANIMATION_ACTION_FILTER", "").split(",") if item.strip()}
MONSTER_ACTIONS = {
    "Idle": "Monster_Idle" + ACTION_SUFFIX, "Walk": "Monster_Walk" + ACTION_SUFFIX,
    "Run": "Monster_Run" + ACTION_SUFFIX, "Attack": "Monster_Attack" + ACTION_SUFFIX,
    "VentCrawl": "Monster_VentCrawl" + ACTION_SUFFIX,
    "Roar": "Monster_Roar" + ACTION_SUFFIX, "Stagger": "Monster_Stagger" + ACTION_SUFFIX,
}
REPRESENTATIVE = {
    "Idle": 0.25, "Walk": 0.25, "Run": 0.25, "DocumentIdle": 0.30,
    "DocumentInspect": 0.33, "LookAround": 0.64,
    "Attack": 0.42, "VentCrawl": 0.27, "Roar": 0.57, "Stagger": 0.16,
}


def ensure_dir(path):
    os.makedirs(path, exist_ok=True)


def look_at(obj, target):
    obj.rotation_euler = (Vector(target) - obj.location).to_track_quat('-Z', 'Y').to_euler()


def mesh_bounds(meshes):
    depsgraph = bpy.context.evaluated_depsgraph_get()
    points = []
    for obj in meshes:
        evaluated = obj.evaluated_get(depsgraph)
        for corner in evaluated.bound_box:
            points.append(evaluated.matrix_world @ Vector(corner))
    if not points:
        return Vector((-1, -1, 0)), Vector((1, 1, 2))
    minimum = Vector((min(p.x for p in points), min(p.y for p in points), min(p.z for p in points)))
    maximum = Vector((max(p.x for p in points), max(p.y for p in points), max(p.z for p in points)))
    return minimum, maximum


def setup_studio(meshes):
    scene = bpy.context.scene
    engines = [item.identifier for item in bpy.types.RenderSettings.bl_rna.properties['engine'].enum_items]
    scene.render.engine = next((item for item in engines if 'EEVEE' in item), engines[0])
    scene.render.resolution_x = 720
    scene.render.resolution_y = 720
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = 'PNG'
    scene.render.film_transparent = False
    scene.render.fps = 30
    scene.render.image_settings.color_mode = 'RGBA'
    if scene.world is None:
        scene.world = bpy.data.worlds.new("AnimationAuditWorld")
    scene.world.use_nodes = True
    background = next(node for node in scene.world.node_tree.nodes if node.type == 'BACKGROUND')
    background.inputs['Color'].default_value = (0.018, 0.022, 0.03, 1.0)
    background.inputs['Strength'].default_value = 0.65

    for obj in list(scene.objects):
        if obj.name.startswith("AUDIT_"):
            bpy.data.objects.remove(obj, do_unlink=True)

    camera_data = bpy.data.cameras.new("AUDIT_Camera")
    camera = bpy.data.objects.new("AUDIT_Camera", camera_data)
    scene.collection.objects.link(camera)
    camera.data.lens = 58
    scene.camera = camera

    minimum, maximum = mesh_bounds(meshes)
    center = (minimum + maximum) * 0.5
    extent = max((maximum - minimum).x, (maximum - minimum).y, (maximum - minimum).z, 1.0)
    light_target = Vector((center.x, center.y, minimum.z + (maximum.z - minimum.z) * 0.52))
    for name, offset, energy, color, size in (
        ("AUDIT_Key", (-1.15, -1.35, 1.25), 1500, (1.0, 0.72, 0.55), 0.8),
        ("AUDIT_Fill", (1.1, -0.7, 0.65), 1050, (0.38, 0.55, 1.0), 0.72),
        ("AUDIT_Rim", (0.0, 1.25, 1.0), 1250, (0.75, 0.22, 0.18), 0.72),
    ):
        light_data = bpy.data.lights.new(name, 'AREA')
        light_data.energy = energy
        light_data.color = color
        light_data.shape = 'DISK'
        light_data.size = extent * size
        light = bpy.data.objects.new(name, light_data)
        scene.collection.objects.link(light)
        light.location = light_target + Vector(offset) * extent
        look_at(light, light_target)

    floor_data = bpy.data.meshes.new("AUDIT_FloorMesh")
    floor = bpy.data.objects.new("AUDIT_Floor", floor_data)
    scene.collection.objects.link(floor)
    floor_data.from_pydata([(-8, -8, 0), (8, -8, 0), (8, 8, 0), (-8, 8, 0)], [], [(0, 1, 2, 3)])
    floor_material = bpy.data.materials.new("AUDIT_FloorMaterial")
    floor_material.diffuse_color = (0.055, 0.065, 0.08, 1)
    floor.data.materials.append(floor_material)
    return camera


def position_camera(camera, meshes, view):
    minimum, maximum = mesh_bounds(meshes)
    center = (minimum + maximum) * 0.5
    size = maximum - minimum
    radius = max(size.x, size.y, size.z) * 0.62
    distance = max(radius / math.tan(math.radians(camera.data.angle_y * 180 / math.pi) * 0.5), 2.5)
    target = Vector((center.x, center.y, max(center.z, minimum.z + size.z * 0.48)))
    if view == "front":
        direction = Vector((0, -1, 0))
    elif view == "side":
        direction = Vector((-1, 0, 0))
    else:
        direction = Vector((0, 1, 0))
    camera.location = target + direction * distance
    look_at(camera, target)


def render_views(category, name, armature, meshes, action, frame):
    scene = bpy.context.scene
    armature.animation_data_create()
    armature.animation_data.action = action
    scene.frame_start = int(action.frame_range[0])
    scene.frame_end = int(action.frame_range[1])
    scene.frame_set(max(scene.frame_start, min(scene.frame_end, frame)))
    bpy.context.view_layer.update()
    camera = setup_studio(meshes)
    target_dir = os.path.join(OUTPUT, category, name)
    ensure_dir(target_dir)
    for view in ("front", "side", "rear"):
        position_camera(camera, meshes, view)
        scene.render.filepath = os.path.join(target_dir, f"{name}_{view}.png")
        bpy.ops.render.render(write_still=True)


def pose_snapshot(armature, frame):
    bpy.context.scene.frame_set(frame)
    return {
        bone.name: {
            "location": list(bone.location),
            "rotation": list(bone.rotation_quaternion if bone.rotation_mode == 'QUATERNION' else bone.rotation_euler),
        }
        for bone in armature.pose.bones
    }


def world_bone_position(armature, bone_name, frame):
    bpy.context.scene.frame_set(frame)
    bone = armature.pose.bones.get(bone_name)
    return armature.matrix_world @ bone.head if bone else None


def action_metrics(armature, action, foot_names):
    armature.animation_data_create()
    armature.animation_data.action = action
    start, end = [int(value) for value in action.frame_range]
    first = pose_snapshot(armature, start)
    last = pose_snapshot(armature, end)
    common = sorted(set(first).intersection(last))
    max_location_delta = 0.0
    max_rotation_delta = 0.0
    for name in common:
        loc_a = Vector(first[name]["location"])
        loc_b = Vector(last[name]["location"])
        max_location_delta = max(max_location_delta, (loc_a - loc_b).length)
        rot_a = Vector(first[name]["rotation"])
        rot_b = Vector(last[name]["rotation"])
        max_rotation_delta = max(max_rotation_delta, (rot_a - rot_b).length)

    foot_slide = {}
    for foot_name in foot_names:
        samples = []
        for frame in range(start, end + 1):
            value = world_bone_position(armature, foot_name, frame)
            if value is not None:
                samples.append((frame, value.copy()))
        if not samples:
            continue
        min_z = min(value.z for _, value in samples)
        threshold = min_z + max(0.025, (max(value.z for _, value in samples) - min_z) * 0.16)
        slide = 0.0
        contact_pairs = 0
        for (_, a), (_, b) in zip(samples, samples[1:]):
            if a.z <= threshold and b.z <= threshold:
                slide += Vector((a.x - b.x, a.y - b.y)).length
                contact_pairs += 1
        foot_slide[foot_name] = {
            "contact_pairs": contact_pairs,
            "horizontal_slide": round(slide, 5),
        }
    return {
        "frame_start": start,
        "frame_end": end,
        "duration_seconds": round((end - start + 1) / 30.0, 3),
        "loop_location_delta": round(max_location_delta, 6),
        "loop_rotation_delta_radians": round(max_rotation_delta, 6),
        "foot_slide": foot_slide,
    }


def import_soldier_action(path):
    existing_objects = set(bpy.data.objects)
    existing_actions = set(bpy.data.actions)
    bpy.ops.import_scene.fbx(filepath=path, automatic_bone_orientation=False, use_anim=True)
    imported_objects = [obj for obj in bpy.data.objects if obj not in existing_objects]
    imported_armatures = [obj for obj in imported_objects if obj.type == 'ARMATURE']
    imported_actions = [action for action in bpy.data.actions if action not in existing_actions]
    action = None
    for armature in imported_armatures:
        if armature.animation_data and armature.animation_data.action:
            action = armature.animation_data.action
            break
    if action is None and imported_actions:
        action = imported_actions[0]
    if action is None:
        raise RuntimeError(f"No action imported from {path}")
    if not imported_armatures:
        raise RuntimeError(f"No animation armature imported from {path}")
    animation_armature = imported_armatures[0]
    for obj in imported_objects:
        if obj != animation_armature:
            bpy.data.objects.remove(obj, do_unlink=True)
    return animation_armature, action


def audit_soldiers(report):
    for name, animation_path in SOLDIER_ANIMS.items():
        bpy.ops.wm.read_factory_settings(use_empty=True)
        bpy.ops.import_scene.fbx(filepath=SOLDIER_MODEL, automatic_bone_orientation=False, use_anim=False)
        armature = next(obj for obj in bpy.context.scene.objects if obj.type == 'ARMATURE')
        meshes = [obj for obj in bpy.context.scene.objects if obj.type == 'MESH']
        animation_armature, action = import_soldier_action(animation_path)
        armature.hide_render = True
        for mesh in meshes:
            for modifier in mesh.modifiers:
                if modifier.type == 'ARMATURE':
                    modifier.object = animation_armature
            if mesh.parent == armature:
                mesh.parent = animation_armature
                mesh.matrix_parent_inverse = animation_armature.matrix_world.inverted()
        animation_armature.animation_data_create()
        animation_armature.animation_data.action = action
        start, end = [int(value) for value in action.frame_range]
        frame = start + int((end - start) * REPRESENTATIVE[name])
        render_views("Soldiers", name, animation_armature, meshes, action, frame)
        report["Soldiers"][name] = action_metrics(animation_armature, action, ("LeftFoot", "RightFoot"))


def audit_monster(report):
    bpy.ops.wm.open_mainfile(filepath=MONSTER_BLEND)
    armature = bpy.data.objects.get("ProjectNullMonster_Rig")
    if armature is None:
        raise RuntimeError("ProjectNullMonster_Rig was not found")
    model_collection = bpy.data.collections.get("ProjectNullMonster_Rig_Model")
    if model_collection and model_collection.name not in {item.name for item in bpy.context.scene.collection.children}:
        bpy.context.scene.collection.children.link(model_collection)
    meshes = [obj for obj in bpy.context.scene.objects if obj.type == 'MESH' and not obj.name.startswith("AUDIT_")]
    for name, action_name in MONSTER_ACTIONS.items():
        if ACTION_FILTER and name not in ACTION_FILTER:
            continue
        action = bpy.data.actions.get(action_name)
        if action is None:
            raise RuntimeError(f"Missing action {action_name}")
        armature.animation_data_create()
        armature.animation_data.action = action
        start, end = [int(value) for value in action.frame_range]
        frame = start + int((end - start) * REPRESENTATIVE[name])
        render_views("ProjectNull", name, armature, meshes, action, frame)
        report["ProjectNull"][name] = action_metrics(
            armature, action, ("Leg.Thin.Foot", "Leg.Massive.Foot", "CTRL.Foot.Thin", "CTRL.Foot.Massive")
        )


def main():
    ensure_dir(OUTPUT)
    report_path = os.path.join(OUTPUT, "animation_metrics.json")
    if os.path.exists(report_path):
        with open(report_path, "r", encoding="utf-8") as handle:
            report = json.load(handle)
    else:
        report = {"Soldiers": {}, "ProjectNull": {}, "fps": 30}
    if "--monster-only" not in sys.argv:
        audit_soldiers(report)
    if "--soldiers-only" not in sys.argv:
        audit_monster(report)
    with open(report_path, "w", encoding="utf-8") as handle:
        json.dump(report, handle, indent=2, ensure_ascii=False)
    print("ANIMATION_QUALITY_AUDIT_COMPLETE")
    print(report_path)


if __name__ == "__main__":
    main()
