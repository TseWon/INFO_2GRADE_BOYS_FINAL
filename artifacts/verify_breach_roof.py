import bpy
from mathutils import Vector
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath='Assets/Festival/Resources/D9/BreachRoof.fbx')
for x,z in [(125,0),(0,6),(116,0),(86,8.4),(81,-2),(60,3),(0,-3.6),(5,-22),(106,0),(46,0)]:
 hit,p,n,i,o,m=bpy.context.scene.ray_cast(bpy.context.evaluated_depsgraph_get(),Vector((-x,z,1.6)),Vector((0,0,1)))
 print(x,z,o.name if hit else 'empty',round(p.z,2))
