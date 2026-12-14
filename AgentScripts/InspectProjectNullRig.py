import bpy
import json
import os

path = os.path.abspath('Assets/Blender/ProjectNullMonsterRig/ProjectNullMonster_Rigged.blend')
bpy.ops.wm.open_mainfile(filepath=path)
arm = bpy.data.objects.get('ProjectNullMonster_Rig')
rows = []
for bone in arm.pose.bones:
    rows.append({
        'name': bone.name,
        'parent': bone.parent.name if bone.parent else None,
        'length': round(bone.bone.length, 5),
        'use_deform': bone.bone.use_deform,
        'constraints': [
            {
                'type': item.type,
                'name': item.name,
                'target': item.target.name if getattr(item, 'target', None) else None,
                'subtarget': getattr(item, 'subtarget', ''),
                'influence': round(item.influence, 3),
            }
            for item in bone.constraints
        ],
    })
print(json.dumps(rows, ensure_ascii=False, indent=2))
