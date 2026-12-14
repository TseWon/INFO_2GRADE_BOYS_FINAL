import bpy,os
from mathutils import Quaternion,Vector
b=bpy
b.ops.wm.read_factory_settings(use_empty=True)
p=os.path.abspath('meshy_output/20261214_233542_text-to-motion_3f7e27c7/')
b.ops.import_anim.bvh(filepath=p+'/motion.bvh',global_scale=.01)
src=b.context.object
b.ops.import_scene.fbx(filepath=os.path.abspath('Assets/Characters/Companions/TacticalSoldier/TacticalSoldier_Rigged.fbx'),use_anim=False)
a=next(o for o in b.context.scene.objects if o.type=='ARMATURE' and o!=src)
s=b.context.scene
s.render.fps=30
s.frame_end=120
m={'Hips':'Hips','Spine02':'Spine1','Spine01':'Spine2','Spine':'Chest','neck':'Neck1','Head':'Head'}
for side in ['Left','Right']:
 for x,y in zip(['UpLeg','Leg','Foot','Shoulder','Arm','ForeArm','Hand'],['Leg','Shin','Foot','Shoulder','Arm','ForeArm','Hand']):
  m[side+x]=side+y
def lateral(r):
 return (r.matrix_world.to_3x3()@(r.data.bones['LeftArm'].head_local-r.data.bones['RightArm'].head_local)).normalized()
align=Quaternion((0,0,1),Vector(lateral(src).xy).angle_signed(lateral(a).xy)*-1)
q=a.matrix_world.to_quaternion().inverted()@align@src.matrix_world.to_quaternion()
prev={}
samples=[]
for f in range(1,121):
 s.frame_set(f)
 rot={}
 for t in a.pose.bones:
  if t.name not in m:continue
  u=src.pose.bones[m[t.name]]
  delta=q@u.matrix.to_quaternion()@u.bone.matrix_local.to_quaternion().inverted()@q.inverted()
  parent=t.parent
  while parent and parent.name not in rot:parent=parent.parent
  local=rot[parent.name].inverted()@delta if parent else delta
  rot[t.name]=delta
  rest=t.bone.matrix_local.to_quaternion()
  v=rest.inverted()@local@rest
  if t.name in prev:v.make_compatible(prev[t.name])
  prev[t.name]=v
  t.rotation_mode='QUATERNION'
  t.rotation_quaternion=v
  t.keyframe_insert('rotation_quaternion',frame=f)
 b.context.view_layer.update()
 samples.append([a.matrix_world@a.pose.bones[n].head for n in ['LeftFoot','RightFoot','LeftHand','RightHand','Head']])
print('RANGES',[(round(max((x-y).length for x in col for y in col),3),round((col[0]-col[-1]).length,3)) for col in zip(*samples)])
src.hide_set(True)
s.frame_set(15)
b.ops.object.select_all(action='DESELECT')
a.select_set(True)
b.context.view_layer.objects.active=a
b.ops.export_scene.fbx(filepath=p+'/WalkReview.fbx',use_selection=True,add_leaf_bones=False,bake_anim_use_all_actions=False,bake_anim_use_nla_strips=False,bake_anim_simplify_factor=0)
b.ops.wm.save_as_mainfile(filepath=p+'/WalkReview.blend')
