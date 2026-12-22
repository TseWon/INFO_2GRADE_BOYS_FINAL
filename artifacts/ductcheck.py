import bpy, os
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=os.path.abspath('Assets/Festival/Resources/D9/EscapeDuct.fbx'))
for o in bpy.context.scene.objects:
 if o.type!='MESH':continue
 vs=[o.matrix_world@v.co for v in o.data.vertices]
 print(o.name,[(round(min(v[i] for v in vs),2),round(max(v[i] for v in vs),2)) for i in range(3)])

 if o.name.startswith('Deck'):
  for i in range(0,len(vs),8):
   b=vs[i:i+8]
   print(' '.join(str(round(sum(v[k] for v in b)/len(b),1)) for k in range(3)))

