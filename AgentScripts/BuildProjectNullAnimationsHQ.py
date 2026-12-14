import bpy
import math
import os

ROOT = os.path.abspath(os.getcwd())
SOURCE = os.path.join(ROOT, 'Assets', 'Blender', 'ProjectNullMonsterRig', 'ProjectNullMonster_Rigged.blend')
BLEND_OUT = os.path.join(ROOT, 'Assets', 'Blender', 'ProjectNullMonsterRig', 'ProjectNullMonster_AnimationHQ.blend')
EXPORT_DIR = os.path.join(ROOT, 'Assets', 'Animations', 'ProjectNullMonster', 'HQFBX')
FPS = 30


def radians(values):
    return tuple(math.radians(value) for value in values)


def reset_pose(armature):
    for bone in armature.pose.bones:
        bone.rotation_mode = 'XYZ'
        bone.location = (0.0, 0.0, 0.0)
        bone.rotation_euler = (0.0, 0.0, 0.0)
        bone.scale = (1.0, 1.0, 1.0)


def key_pose(armature, frame, values):
    for name, data in values.items():
        bone = armature.pose.bones.get(name)
        if bone is None:
            continue
        if 'loc' in data:
            bone.location = data['loc']
            bone.keyframe_insert('location', frame=frame, group=name)
        if 'rot' in data:
            bone.rotation_euler = radians(data['rot'])
            bone.keyframe_insert('rotation_euler', frame=frame, group=name)


def petals(open_amount, twist=0.0):
    result = {}
    for index in range(1, 7):
        sign = 1 if index % 2 else -1
        result[f'Flower.Petal.{index:02d}'] = {'rot': (open_amount * sign, twist * (index - 3.5), open_amount * 0.18 * -sign)}
    return result


def create_action(armature, name, end_frame, poses, loop):
    previous = bpy.data.actions.get(name)
    if previous:
        bpy.data.actions.remove(previous)
    action = bpy.data.actions.new(name)
    action.use_fake_user = True
    armature.animation_data_create()
    armature.animation_data.action = action
    reset_pose(armature)
    for frame, pose in poses:
        key_pose(armature, frame, pose)
    action['loop'] = loop
    action['frame_end'] = end_frame
    action['fps'] = FPS
    return action


def neutral(breath=0.0, sway=0.0):
    return {
        'Root': {'loc': (0, 0, 0)},
        'Pelvis': {'loc': (0, 0, 0.012 * breath), 'rot': (0, 0.7 * sway, 1.0 * sway)},
        'Spine.01': {'rot': (0, -0.9 * sway, -0.7 * sway)},
        'Spine.02': {'rot': (0, 0.7 * sway, 0.6 * sway)},
        'Chest': {'rot': (0, -0.6 * sway, -0.5 * sway)},
        'Neck': {'rot': (0, 0.4 * sway, 0.3 * sway)},
        'Head': {'rot': (0, -0.5 * sway, -0.4 * sway)},
        'Jaw': {'rot': (0, 0, 3 + breath)},
        'FlowerArm.Upper': {'rot': (0, 0, 0)}, 'FlowerArm.Forearm': {'rot': (0, 0, 0)},
        'FlowerArm.Wrist': {'rot': (0, 0, 0)}, 'ClawArm.Upper': {'rot': (0, 0, 0)},
        'ClawArm.Forearm': {'rot': (0, 0, 0)}, 'ClawArm.Hand': {'rot': (0, 0, 0)},
        'Leg.Thin.Thigh': {'rot': (0, 0, 0)}, 'Leg.Thin.Shin': {'rot': (0, 0, 0)},
        'Leg.Thin.Foot': {'rot': (0, 0, 0)}, 'Leg.Massive.Thigh': {'rot': (0, 0, 0)},
        'Leg.Massive.Shin': {'rot': (0, 0, 0)}, 'Leg.Massive.Foot': {'rot': (0, 0, 0)},
        **petals(1.2 + breath * 0.6, sway * 0.2),
    }


def locomotion_pose(phase, run=False, crawl=False):
    swing = math.sin(phase * math.tau)
    lift_thin = max(0.0, math.sin(phase * math.tau))
    lift_massive = max(0.0, -math.sin(phase * math.tau))
    strength = 1.0 if not run else 1.65
    if crawl:
        strength = 1.2
    pose = neutral(0.25 + 0.75 * abs(swing), swing * 0.35)
    pose.update({
        'Pelvis': {'loc': (0, 0, (-0.22 if crawl else 0) + 0.025 * abs(swing)), 'rot': (0, 3.0 * swing, 2.2 * swing)},
        'Spine.01': {'rot': (-8 if crawl else (5 if run else 0), -3.5 * swing, -2.0 * swing)},
        'Spine.02': {'rot': (-9 if crawl else (5 if run else 0), 2.8 * swing, 2.2 * swing)},
        'Chest': {'rot': (-10 if crawl else (7 if run else 0), -3.0 * swing, -2.8 * swing)},
        'Neck': {'rot': (7 if crawl else -2, 1.3 * swing, 0.8 * swing)},
        'Head': {'rot': (5 if crawl else -3, -1.5 * swing, -0.8 * swing)},
        'Leg.Thin.Thigh': {'rot': (18 * strength * swing, 0, -2.5 * swing)},
        'Leg.Thin.Shin': {'rot': (-26 * strength * lift_thin, 0, 2 if crawl else 0)},
        'Leg.Thin.Foot': {'rot': (12 * strength * lift_thin, 0, 0)},
        'Leg.Massive.Thigh': {'rot': (-15 * strength * swing, 0, 2.0 * swing)},
        'Leg.Massive.Shin': {'rot': (-23 * strength * lift_massive, 0, -2 if crawl else 0)},
        'Leg.Massive.Foot': {'rot': (10 * strength * lift_massive, 0, 0)},
        'FlowerArm.Upper': {'rot': (-9 * strength * swing, 0, -2 * swing)},
        'FlowerArm.Forearm': {'rot': (-7 * strength * swing, 0, 2 * swing)},
        'FlowerArm.Wrist': {'rot': (4 * strength * swing, 0, 0)},
        'ClawArm.Upper': {'rot': (11 * strength * swing, 0, 2 * swing)},
        'ClawArm.Forearm': {'rot': (8 * strength * swing, 0, -2 * swing)},
        'ClawArm.Hand': {'rot': (-4 * strength * swing, 0, 0)},
        **petals(3 + 2.2 * abs(swing), 1.1 * swing),
    })
    return pose


def build_actions(armature):
    actions = []
    actions.append(create_action(armature, 'Monster_Idle_HQ', 91, [
        (1, neutral(0, -0.3)), (23, neutral(1, 0.5)), (46, neutral(0.25, -0.2)),
        (68, neutral(0.85, 0.35)), (91, neutral(0, -0.3)),
    ], True))

    walk_frames = [1, 7, 13, 19, 25, 31, 37, 43, 49]
    actions.append(create_action(armature, 'Monster_Walk_HQ', 49,
        [(frame, locomotion_pose(index / 8.0)) for index, frame in enumerate(walk_frames)], True))

    run_frames = [1, 5, 9, 13, 17, 21, 25, 29, 33]
    actions.append(create_action(armature, 'Monster_Run_HQ', 33,
        [(frame, locomotion_pose(index / 8.0, run=True)) for index, frame in enumerate(run_frames)], True))

    base = neutral()
    anticipation = neutral(0.4, -0.3)
    anticipation.update({'Pelvis': {'rot': (0, -7, 6)}, 'Chest': {'rot': (-4, 12, -10)},
        'FlowerArm.Upper': {'rot': (-18, -8, 8)}, 'FlowerArm.Forearm': {'rot': (-24, 4, 10)},
        'ClawArm.Upper': {'rot': (8, 4, -5)}, 'Jaw': {'rot': (0, 0, 10)}, **petals(-5, -2)})
    strike = neutral(0.8, 0.4)
    strike.update({'Pelvis': {'rot': (0, 8, -7)}, 'Chest': {'rot': (4, -17, 13)},
        'Neck': {'rot': (0, 8, -6)}, 'Head': {'rot': (0, 12, -8)},
        'FlowerArm.Upper': {'rot': (32, 14, -18)}, 'FlowerArm.Forearm': {'rot': (46, -8, -20)},
        'FlowerArm.Wrist': {'rot': (-18, 0, 8)}, 'Jaw': {'rot': (0, 0, 24)}, **petals(16, 4)})
    follow = neutral(0.5, 0.1)
    follow.update({'Chest': {'rot': (2, -8, 6)}, 'FlowerArm.Upper': {'rot': (14, 6, -8)},
        'FlowerArm.Forearm': {'rot': (20, -4, -10)}, 'Jaw': {'rot': (0, 0, 14)}, **petals(9, 2)})
    actions.append(create_action(armature, 'Monster_Attack_HQ', 49,
        [(1, base), (11, anticipation), (19, strike), (28, follow), (49, neutral())], False))

    crawl_frames = [1, 6, 11, 16, 21, 26, 31, 36, 41]
    actions.append(create_action(armature, 'Monster_VentCrawl_HQ', 41,
        [(frame, locomotion_pose(index / 8.0, crawl=True)) for index, frame in enumerate(crawl_frames)], True))

    roar_a = neutral(0.5, -0.2)
    roar_a.update({'Pelvis': {'rot': (-2, -3, 3)}, 'Spine.01': {'rot': (-5, 4, -4)},
        'Spine.02': {'rot': (-7, -5, 5)}, 'Chest': {'rot': (-10, 6, -7)},
        'Neck': {'rot': (-14, -5, 7)}, 'Head': {'rot': (-18, 6, 9)}, 'Jaw': {'rot': (0, 0, 30)},
        'FlowerArm.Upper': {'rot': (-12, 4, 8)}, 'ClawArm.Upper': {'rot': (-10, -4, -8)}, **petals(20, 4)})
    roar_b = dict(roar_a)
    roar_b.update({'Chest': {'rot': (-8, -5, 6)}, 'Neck': {'rot': (-12, 5, -5)},
        'Head': {'rot': (-16, -6, 7)}, 'Jaw': {'rot': (0, 0, 36)}, **petals(24, -4)})
    actions.append(create_action(armature, 'Monster_Roar_HQ', 61,
        [(1, neutral()), (15, roar_a), (35, roar_b), (48, roar_a), (61, neutral())], False))

    impact = neutral(0.3, 0.2)
    impact.update({'Pelvis': {'rot': (0, -9, 8)}, 'Spine.01': {'rot': (0, 10, -9)},
        'Spine.02': {'rot': (0, 11, -8)}, 'Chest': {'rot': (0, -14, 11)},
        'Neck': {'rot': (0, 9, -7)}, 'Head': {'rot': (0, 12, -9)},
        'FlowerArm.Upper': {'rot': (-10, 5, 8)}, 'ClawArm.Upper': {'rot': (8, -4, -7)}, **petals(-5, 2)})
    rebound = neutral(0.5, -0.1)
    rebound.update({'Pelvis': {'rot': (0, 4, -3)}, 'Spine.01': {'rot': (0, -5, 4)},
        'Chest': {'rot': (0, 6, -5)}, 'Head': {'rot': (0, -5, 4)}, **petals(5, -1)})
    actions.append(create_action(armature, 'Monster_Stagger_HQ', 46,
        [(1, neutral()), (8, impact), (19, rebound), (31, neutral(0.3, 0.1)), (46, neutral())], False))
    return actions


def export_actions(armature, actions):
    os.makedirs(EXPORT_DIR, exist_ok=True)
    bpy.ops.object.select_all(action='DESELECT')
    armature.select_set(True)
    bpy.context.view_layer.objects.active = armature
    for action in actions:
        armature.animation_data.action = action
        bpy.context.scene.frame_start = 1
        bpy.context.scene.frame_end = int(action['frame_end'])
        bpy.ops.export_scene.fbx(
            filepath=os.path.join(EXPORT_DIR, action.name + '.fbx'), use_selection=True,
            object_types={'ARMATURE'}, add_leaf_bones=False, apply_unit_scale=True,
            bake_anim=True, bake_anim_use_all_bones=True, bake_anim_use_nla_strips=False,
            bake_anim_use_all_actions=False, bake_anim_force_startend_keying=True,
            bake_anim_step=1.0, bake_anim_simplify_factor=0.0, path_mode='AUTO')


def main():
    bpy.ops.wm.open_mainfile(filepath=SOURCE)
    armature = bpy.data.objects.get('ProjectNullMonster_Rig')
    if armature is None:
        raise RuntimeError('ProjectNullMonster_Rig was not found')
    for name in ('FlowerArm.Wrist', 'ClawArm.Hand', 'Leg.Thin.Foot', 'Leg.Massive.Foot'):
        bone = armature.pose.bones.get(name)
        if bone:
            for constraint in bone.constraints:
                if constraint.type == 'IK': constraint.influence = 0.0
    actions = build_actions(armature)
    export_actions(armature, actions)
    armature.animation_data.action = bpy.data.actions.get('Monster_Idle_HQ')
    bpy.context.scene.frame_start = 1
    bpy.context.scene.frame_end = 91
    bpy.context.scene.render.fps = FPS
    armature['animation_review_note'] = 'HQ direct-bone animation set; original source preserved.'
    bpy.ops.wm.save_as_mainfile(filepath=BLEND_OUT)
    print('PROJECT_NULL_HQ_ANIMATIONS_CREATED')
    print(BLEND_OUT)
    print(EXPORT_DIR)


if __name__ == '__main__':
    main()
