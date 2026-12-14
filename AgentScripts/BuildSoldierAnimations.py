import bpy
import math
import os
from mathutils import Vector


SOURCE = os.path.abspath("Assets/Characters/Companions/TacticalSoldier/TacticalSoldier_Rigged.fbx")
EXPORT_DIR = os.path.abspath("Assets/Animations/Soldiers/FBX")
PREVIEW_DIR = os.path.abspath("Assets/Verification/SoldierAnimations")
FPS = 30


def d(v):
    return math.radians(v)


def reset(arm):
    for bone in arm.pose.bones:
        bone.rotation_mode = 'XYZ'
        bone.location = (0, 0, 0)
        bone.rotation_euler = (0, 0, 0)
        bone.scale = (1, 1, 1)


def key(arm, frame, values):
    for name, data in values.items():
        bone = arm.pose.bones.get(name)
        if bone is None:
            continue
        if 'loc' in data:
            bone.location = data['loc']
            bone.keyframe_insert('location', frame=frame, group=name)
        if 'rot' in data:
            bone.rotation_euler = tuple(d(v) for v in data['rot'])
            bone.keyframe_insert('rotation_euler', frame=frame, group=name)


def action(arm, name, end, poses, loop):
    item = bpy.data.actions.new(name)
    item.use_fake_user = True
    arm.animation_data_create()
    arm.animation_data.action = item
    reset(arm)
    for frame, values in poses:
        key(arm, frame, values)
    item['loop'] = loop
    item['frame_end'] = end
    return item


def idle_pose(breath=0.0, sway=0.0):
    return {
        'Hips': {'loc': (0, 0, breath * 0.012), 'rot': (0, sway * 0.8, sway * 0.6)},
        'Spine02': {'rot': (breath * 0.7, -sway * 0.5, -sway * 0.5)},
        'Spine01': {'rot': (breath * 1.0, sway * 0.6, sway * 0.4)},
        'Spine': {'rot': (breath * 0.8, -sway * 0.5, -sway * 0.3)},
        'neck': {'rot': (-breath * 0.25, sway * 0.45, 0)},
        'Head': {'rot': (-breath * 0.35, -sway * 0.6, 0)},
        'LeftArm': {'rot': (8 + breath * 0.4, 0, -62 + sway)},
        'RightArm': {'rot': (8 + breath * 0.4, 0, 62 + sway)},
        'LeftForeArm': {'rot': (0, 0, -14 - breath)},
        'RightForeArm': {'rot': (0, 0, 14 + breath)},
    }


def merge(a, b):
    result = dict(a)
    result.update(b)
    return result


def build(arm):
    idle = action(arm, 'Soldier_Idle', 91, [
        (1, idle_pose(0, 0)), (23, idle_pose(1, 0.6)), (46, idle_pose(0.15, -0.35)),
        (68, idle_pose(0.85, 0.25)), (91, idle_pose(0, 0))
    ], True)

    document_idle = action(arm, 'Soldier_DocumentIdle', 91, [
        (1, merge(idle_pose(0, 0), {
            'LeftArm': {'rot': (-12, -8, -28)}, 'LeftForeArm': {'rot': (0, -8, -82)},
            'LeftHand': {'rot': (3, -12, 16)}, 'RightArm': {'rot': (-12, 8, 28)},
            'RightForeArm': {'rot': (0, 10, 82)}, 'RightHand': {'rot': (-4, 10, -12)},
            'neck': {'rot': (8, 0, 0)}, 'Head': {'rot': (10, 0, 0)}
        })),
        (28, merge(idle_pose(0.9, 0.25), {
            'LeftArm': {'rot': (-11, -7, -27)}, 'LeftForeArm': {'rot': (0, -7, -84)},
            'LeftHand': {'rot': (2, -11, 15)}, 'RightArm': {'rot': (-11, 7, 27)},
            'RightForeArm': {'rot': (0, 9, 84)}, 'RightHand': {'rot': (-3, 9, -11)},
            'neck': {'rot': (9, -2, 0)}, 'Head': {'rot': (11, -3, 0)}
        })),
        (58, merge(idle_pose(0.3, -0.2), {
            'LeftArm': {'rot': (-13, -9, -29)}, 'LeftForeArm': {'rot': (0, -9, -80)},
            'LeftHand': {'rot': (4, -13, 17)}, 'RightArm': {'rot': (-13, 9, 29)},
            'RightForeArm': {'rot': (0, 11, 80)}, 'RightHand': {'rot': (-5, 11, -13)},
            'neck': {'rot': (8, 2, 0)}, 'Head': {'rot': (10, 3, 0)}
        })),
        (91, merge(idle_pose(0, 0), {
            'LeftArm': {'rot': (-12, -8, -28)}, 'LeftForeArm': {'rot': (0, -8, -82)},
            'LeftHand': {'rot': (3, -12, 16)}, 'RightArm': {'rot': (-12, 8, 28)},
            'RightForeArm': {'rot': (0, 10, 82)}, 'RightHand': {'rot': (-4, 10, -12)},
            'neck': {'rot': (8, 0, 0)}, 'Head': {'rot': (10, 0, 0)}
        }))
    ], True)

    inspect = action(arm, 'Soldier_DocumentInspect', 61, [
        (1, merge(idle_pose(0, 0), {
            'LeftArm': {'rot': (-12, -8, -28)}, 'LeftForeArm': {'rot': (0, -8, -82)},
            'RightArm': {'rot': (-12, 8, 28)}, 'RightForeArm': {'rot': (0, 10, 82)},
            'neck': {'rot': (8, 0, 0)}, 'Head': {'rot': (10, 0, 0)}
        })),
        (18, merge(idle_pose(0.5, 0.1), {
            'LeftArm': {'rot': (-18, -10, -22)}, 'LeftForeArm': {'rot': (0, -10, -96)},
            'LeftHand': {'rot': (8, -15, 18)}, 'RightArm': {'rot': (-18, 10, 22)},
            'RightForeArm': {'rot': (0, 12, 96)}, 'RightHand': {'rot': (-7, 13, -15)},
            'neck': {'rot': (16, -4, 0)}, 'Head': {'rot': (20, -6, 0)}
        })),
        (38, merge(idle_pose(0.75, -0.15), {
            'LeftArm': {'rot': (-16, -7, -24)}, 'LeftForeArm': {'rot': (0, -8, -90)},
            'LeftHand': {'rot': (6, -12, 15)}, 'RightArm': {'rot': (-16, 12, 24)},
            'RightForeArm': {'rot': (0, 14, 90)}, 'RightHand': {'rot': (-5, 14, -16)},
            'neck': {'rot': (14, 5, 0)}, 'Head': {'rot': (18, 8, 0)}
        })),
        (61, merge(idle_pose(0, 0), {
            'LeftArm': {'rot': (-12, -8, -28)}, 'LeftForeArm': {'rot': (0, -8, -82)},
            'RightArm': {'rot': (-12, 8, 28)}, 'RightForeArm': {'rot': (0, 10, 82)},
            'neck': {'rot': (8, 0, 0)}, 'Head': {'rot': (10, 0, 0)}
        }))
    ], False)

    look = action(arm, 'Soldier_LookAround', 91, [
        (1, idle_pose(0, 0)),
        (20, merge(idle_pose(0.7, -0.2), {'Spine': {'rot': (0, -8, 0)}, 'neck': {'rot': (0, -16, 0)}, 'Head': {'rot': (0, -22, 0)}})),
        (38, merge(idle_pose(0.3, 0.1), {'Spine': {'rot': (0, -3, 0)}, 'neck': {'rot': (0, -7, 0)}, 'Head': {'rot': (0, -10, 0)}})),
        (58, merge(idle_pose(0.8, 0.25), {'Spine': {'rot': (0, 7, 0)}, 'neck': {'rot': (0, 15, 0)}, 'Head': {'rot': (0, 24, 0)}})),
        (76, merge(idle_pose(0.2, -0.1), {'Spine': {'rot': (0, 3, 0)}, 'neck': {'rot': (0, 7, 0)}, 'Head': {'rot': (0, 10, 0)}})),
        (91, idle_pose(0, 0))
    ], False)
    return [idle, document_idle, inspect, look]


def export(arm, actions):
    os.makedirs(EXPORT_DIR, exist_ok=True)
    bpy.ops.object.select_all(action='DESELECT')
    arm.select_set(True)
    bpy.context.view_layer.objects.active = arm
    for item in actions:
        arm.animation_data.action = item
        bpy.context.scene.frame_start = 1
        bpy.context.scene.frame_end = int(item['frame_end'])
        bpy.ops.export_scene.fbx(
            filepath=os.path.join(EXPORT_DIR, item.name + '.fbx'), use_selection=True,
            object_types={'ARMATURE'}, add_leaf_bones=False, apply_unit_scale=True,
            bake_anim=True, bake_anim_use_all_bones=True, bake_anim_use_nla_strips=False,
            bake_anim_use_all_actions=False, bake_anim_force_startend_keying=True,
            bake_anim_step=1.0, bake_anim_simplify_factor=0.0, path_mode='AUTO')


def look_at(obj, target):
    obj.rotation_euler = (Vector(target) - obj.location).to_track_quat('-Z', 'Y').to_euler()


def preview(arm, actions):
    os.makedirs(PREVIEW_DIR, exist_ok=True)
    scene = bpy.context.scene
    engines = [i.identifier for i in bpy.types.RenderSettings.bl_rna.properties['engine'].enum_items]
    scene.render.engine = next((e for e in engines if 'EEVEE' in e), engines[0])
    scene.render.resolution_x = 700
    scene.render.resolution_y = 900
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = 'PNG'
    camera_data = bpy.data.cameras.new('SoldierPreviewCamera')
    camera = bpy.data.objects.new('SoldierPreviewCamera', camera_data)
    scene.collection.objects.link(camera)
    scene.camera = camera
    camera.location = (0, -4.7, 1.55)
    camera.data.lens = 62
    look_at(camera, (0, 0, 1.0))
    if scene.world is None: scene.world = bpy.data.worlds.new('SoldierPreviewWorld')
    scene.world.use_nodes = True
    bg = next(n for n in scene.world.node_tree.nodes if n.type == 'BACKGROUND')
    bg.inputs['Color'].default_value = (0.02, 0.025, 0.035, 1)
    bg.inputs['Strength'].default_value = 0.35
    lights=[]
    for name, loc, energy, color in (
        ('Key', (-2.5, -3.2, 4.0), 900, (1.0, .66, .45)),
        ('Fill', (2.5, -2.0, 2.2), 650, (.35, .55, 1.0)),
        ('Rim', (0, 2.5, 3.0), 800, (.5, .18, .12))):
        ld=bpy.data.lights.new(name,'AREA'); ld.energy=energy; ld.color=color; ld.shape='DISK'; ld.size=2.5
        lo=bpy.data.objects.new(name,ld); scene.collection.objects.link(lo); lo.location=loc; look_at(lo,(0,0,1.1)); lights.append(lo)
    frames={'Soldier_Idle':23,'Soldier_DocumentIdle':28,'Soldier_DocumentInspect':18,'Soldier_LookAround':58}
    for item in actions:
        arm.animation_data.action=item
        scene.frame_set(frames[item.name])
        scene.render.filepath=os.path.join(PREVIEW_DIR,item.name+'.png')
        bpy.ops.render.render(write_still=True)


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=SOURCE, automatic_bone_orientation=False, use_anim=False)
    arm=next(o for o in bpy.context.scene.objects if o.type=='ARMATURE')
    bpy.context.scene.render.fps=FPS
    actions=build(arm)
    preview(arm,actions)
    export(arm,actions)
    print('SOLDIER_ANIMATIONS_CREATED')
    for item in actions: print(item.name,int(item['frame_end']),'loop='+str(bool(item['loop'])))


if __name__=='__main__':
    main()
