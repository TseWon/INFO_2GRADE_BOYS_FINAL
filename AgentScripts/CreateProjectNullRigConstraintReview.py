import bpy
import os

root = os.path.abspath(os.getcwd())
source = os.path.join(root, 'Assets', 'Blender', 'ProjectNullMonsterRig', 'ProjectNullMonster_Rigged.blend')
output = os.path.join(root, 'Assets', 'Blender', 'ProjectNullMonsterRig', 'ProjectNullMonster_AnimationReview.blend')
bpy.ops.wm.open_mainfile(filepath=source)
armature = bpy.data.objects.get('ProjectNullMonster_Rig')
if armature is None:
    raise RuntimeError('ProjectNullMonster_Rig was not found')

changed = []
for bone_name in ('FlowerArm.Wrist', 'ClawArm.Hand', 'Leg.Thin.Foot', 'Leg.Massive.Foot'):
    bone = armature.pose.bones.get(bone_name)
    if bone is None:
        continue
    for constraint in bone.constraints:
        if constraint.type == 'IK':
            constraint.chain_count = 2
            constraint.use_stretch = False
            changed.append(bone_name)

armature['animation_review_note'] = 'IK chain_count limited to 2; stretch disabled for hands and feet.'
bpy.ops.wm.save_as_mainfile(filepath=output)
print('PROJECT_NULL_REVIEW_BLEND_CREATED')
print(output)
print('CHANGED', ','.join(changed))
