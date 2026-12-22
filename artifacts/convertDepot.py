import bpy, pathlib,sys
root=pathlib.Path.cwd()
for src in (root/'artifacts/DepotProps').glob('*.glb'):
 dst=root/'Assets/Festival/DepotModels'/(src.stem+'.fbx')
 if dst.exists():continue
 bpy.ops.wm.read_factory_settings(use_empty=True)
 bpy.ops.import_scene.gltf(filepath=str(src))
 bpy.ops.object.select_all(action='DESELECT')
 for ob in list(bpy.context.scene.objects):
  if ob.type=='MESH':
   ob.select_set(True);bpy.context.view_layer.objects.active=ob
 bpy.ops.object.parent_clear(type='CLEAR_KEEP_TRANSFORM')
 bpy.ops.object.join()
 ob=bpy.context.object;ob.name='High'
 bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
 print("SIZE",src.stem,tuple(ob.dimensions),flush=True)
 ob.data.materials.clear()
 low=ob.copy();low.data=ob.data.copy();low.name='Low';bpy.context.collection.objects.link(low)
 mod=low.modifiers.new('reduce','DECIMATE');mod.ratio=.18
 bpy.ops.export_scene.fbx(filepath=str(dst),object_types={'MESH'},axis_forward='-Z',axis_up='Y',path_mode='STRIP',bake_anim=False,add_leaf_bones=False)

