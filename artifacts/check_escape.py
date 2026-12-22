import bpy,glob
bpy.ops.wm.open_mainfile(filepath=glob.glob("Assets/Blender/**/Underground_B2_Blockout.blend",recursive=True)[0])
for o in bpy.context.scene.objects:
 if 3<o.dimensions.z<4 and -10<o.location.x<27: print(o.name,tuple(round(c,1) for c in o.location),tuple(round(c,1) for c in o.dimensions))
