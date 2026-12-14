import bpy, pathlib
p=pathlib.Path.cwd()/'Assets/Characters/Companions/TacticalSoldier'
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=str(p/'TacticalSoldier_Rigged.fbx'))
o,=[x for x in bpy.context.scene.objects if x.type=='MESH']
print(o.dimensions,len(o.data.polygons),len(o.data.uv_layers))
for b in o.parent.data.bones:
 if b.name in ['Head','headfront']:print(b.name,o.parent.matrix_world@b.head_local)
w=o.matrix_world.copy();o.parent=None;o.matrix_world=w;o.modifiers.clear();o.vertex_groups.clear()
m=bpy.data.materials.new('Miller');m.use_nodes=True
t=m.node_tree.nodes.new('ShaderNodeTexImage');t.image=bpy.data.images.load(str(p/'TacticalSoldier_Source_base_color.png'))
m.node_tree.links.new(t.outputs[0],m.node_tree.nodes.get('Principled BSDF').inputs[0])
o.data.materials.clear();o.data.materials.append(m)
bpy.ops.object.select_all(action='DESELECT');o.select_set(True)
bpy.ops.export_scene.gltf(filepath=str(pathlib.Path.cwd()/'DirectRigLab/Miller.glb'),use_selection=True,export_animations=False,export_skins=False)
