import bpy,pathlib,numpy as np
d=pathlib.Path.cwd()/'Assets/Festival/Resources/D9'
o=max((x for x in bpy.context.scene.objects if x.type=='MESH'),key=lambda x:len(x.data.vertices))
print(o.dimensions,len(o.data.polygons))
bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o
m=o.active_material
if m and m.use_nodes:
 n=next(n for n in m.node_tree.nodes if n.type=='BSDF_PRINCIPLED')
 if n.inputs['Base Color'].links:
  im=n.inputs['Base Color'].links[0].from_node.image
  im.scale(1024,1024);v=np.empty(1024*1024*4,np.float32);im.pixels.foreach_get(v);a=v.reshape(-1,4)[:,:3];a[:]=np.clip(a*[.82,.79,.68]+.012,0,1);im.pixels.foreach_set(v);im.update();im.filepath_raw=str(d/'Patina.png');im.file_format='PNG';im.save()
if len(o.data.polygons)>18000:
 mod=o.modifiers.new('View','DECIMATE');mod.ratio=18000/len(o.data.polygons);bpy.ops.object.modifier_apply(modifier=mod.name)
o.data.materials.clear()
bpy.ops.export_scene.fbx(filepath=str(d/'Field.fbx'),use_selection=True,bake_anim=False)
