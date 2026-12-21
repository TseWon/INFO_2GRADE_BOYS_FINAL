import bpy,os,math
b=bpy.ops
b.wm.read_factory_settings(use_empty=True)
def export(name):
 b.object.select_all(action='SELECT')
 bpy.context.view_layer.objects.active=bpy.context.selected_objects[0]
 b.object.convert(target='MESH')
 b.object.join()
 b.object.transform_apply(location=True,rotation=True,scale=True)
 o=bpy.context.object
 if name=='RuptureSaw':
  o.data.materials.clear()
  b.object.origin_set(type='ORIGIN_GEOMETRY',center='BOUNDS')
  o.location=(0,0,0)
  axis=list(o.dimensions).index(max(o.dimensions))
  if axis==1:o.rotation_euler.z=math.pi/2
  if axis==2:o.rotation_euler.y=math.pi/2
  o.scale=(1.65/max(o.dimensions),)*3
  b.object.transform_apply(location=True,rotation=True,scale=True)
 print(name,o.dimensions)
 b.export_scene.fbx(filepath=os.path.abspath('tmp/'+name+'.fbx'),bake_anim=False,object_types={'MESH'})
def beam(x,z,w,d,h):
 b.mesh.primitive_cube_add(size=1,location=(x,0,z))
 o=bpy.context.object
 o.scale=(w,d,h)
 b.object.transform_apply(location=False,rotation=False,scale=True)
 m=o.modifiers.new('Edge','BEVEL');m.width=.018;m.segments=2
beam(0,1.75,7,.14,3.5)
for x in range(-3,4):
 beam(x,1.75,.105,.25,3.5)
 for z in (.28,3.22):beam(x,z,.21,.29,.22)
for z in (.1,1.1,3.4):beam(0,z,7,.23,.14)
for i in range(12):beam(-2.75+i*.5,2.8,.32,.18,.055)
export('LockdownPartition')
b.wm.read_factory_settings(use_empty=True)
b.import_scene.fbx(filepath=os.path.abspath('Assets/MultiplayerCampaign/Models/Meshy/Slasher_Chainsaw.fbx'))
export('RuptureSaw')
