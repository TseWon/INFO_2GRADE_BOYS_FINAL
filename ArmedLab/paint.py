import bpy
o=next(x for x in bpy.context.scene.objects if x.type=='MESH')
print(o.dimensions,len(o.data.vertices),len(o.data.uv_layers),[(i.name,i.size[:],bool(i.packed_file)) for i in bpy.data.images][:10])
print([(n.type,getattr(n,'image',None)) for n in o.active_material.node_tree.nodes])
import numpy as np,pathlib
p=pathlib.Path.cwd()
d=p/'Assets/CarryQA'
m=o.active_material
node=m.node_tree.nodes.get('Principled BSDF') or next(n for n in m.node_tree.nodes if n.type=='BSDF_PRINCIPLED')
im=node.inputs['Base Color'].links[0].from_node.image
print(im.name)
im.scale(2048,2048)
a=np.empty(2048*2048*4,np.float32);im.pixels.foreach_get(a);rgb=a.reshape(-1,4)[:,:3];print(rgb.mean(0))
rgb[:]=np.clip((rgb*.58+rgb.mean(1,keepdims=True)*.42)*[.86,.89,.92]+.009,0,1)
im.pixels.foreach_set(a);im.update();im.filepath_raw=str(d/'Graphite.png');im.file_format='PNG';im.save();im.pack()
bpy.ops.wm.save_as_mainfile(filepath=str(p/'ArmedLab/Gun1_remake_Painted.blend'),copy=True)
bpy.ops.object.select_all(action='DESELECT');o.select_set(True)
bpy.ops.export_scene.fbx(filepath=str(d/'Visual.fbx'),use_selection=True,bake_anim=False,path_mode='STRIP')
v=np.empty(len(o.data.vertices)*3,np.float32);o.data.vertices.foreach_get('co',v);v=v.reshape(-1,3)@np.array(o.matrix_world.to_3x3()).T
x,z=v[:,0],v[:,2];print(x.min(),x.max(),z.min(),z.max())
r=np.zeros((250,1000),np.uint8);r[((z.max()-z)*960).astype(int),((x-x.min())*960).astype(int)]=255
(p/'ArmedLab/view.raw').write_bytes(r.tobytes())
