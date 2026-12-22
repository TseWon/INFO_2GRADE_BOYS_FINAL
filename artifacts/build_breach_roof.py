import bpy,math,random,os
from mathutils import Vector
bpy.ops.wm.read_factory_settings(use_empty=True)
random.seed(831)
r=random.uniform
def box(name,x,z,h,w,d,t):
 bpy.ops.mesh.primitive_cube_add(size=1,location=(-x,z,h))
 o=bpy.context.object;o.name=name;o.dimensions=(w,d,t)
 bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
 return o
def punch(o,tool):
 bpy.context.view_layer.objects.active=o
 m=o.modifiers.new('Opening','BOOLEAN');m.operation='DIFFERENCE';m.object=tool
 bpy.ops.object.modifier_apply(modifier=m.name)
 bpy.data.objects.remove(tool,do_unlink=True)
for x,z,w,d,sx,sz,holes in [(0,-13,36,75,0,5.975,[(0,-3.6,1.18),(5,-22,2.5)]),(86.5,0,85,21,125,0,[(116,.1,1.15),(86,8.4,1.5),(81,-2,2.1),(60,3,1.7)])]:
 roof=box('Roof',x,z,4.05,w,d,.24)
 punch(roof,box('cut',sx,sz,4,6.65,6.65,2))
 if sx:
  punch(roof,box('cut',48.6,0,4,9.6,15.8,2))
  box('Void',48.6,0,7.5,10,16,.2)
  for side in [-1,1]:box('Steel',48.6,side*7.94,5.54,10,.15,3.8)
  for xx in [45.2,53.36]:box('Steel',xx,0,5.54,.15,16,3.8)
 for side in [-1,1]:
  box('Shaft',sx+side*3.39,sz,23, .14,6.9,38.6)
  box('Shaft',sx,sz+side*3.39,23,6.9,.14,38.6)
  box('Steel',sx+side*3.16,sz,23,.12,.18,38)
  for j in range(9):
   box('Steel',sx,sz+side*3.21,5.6+j*3.7,6.6,.17,.16)
   box('Steel',sx+side*3.21,sz,5.6+j*3.7,.17,6.6,.16)
  for a in range(3):box('Steel',sx+side*(2.65+a*.11),sz+.74,22,.038,.038,37)
 box('Void',sx,sz,42,7,7,.3)
 for hx,hz,size in holes:
  bpy.ops.mesh.primitive_cylinder_add(vertices=37,radius=size,depth=2,location=(-hx,hz,4))
  tool=bpy.context.object
  for v in tool.data.vertices:
   k=r(.7,1.14);v.co.x*=k;v.co.y*=k
  punch(roof,tool)
  box('Void',hx,hz,6.5,size*3,size*3,.2)
  for side in [-1,1]:
   box('Void',hx+side*size*1.45,hz,5.25,.15,size*3,2.6)
   box('Void',hx,hz+side*size*1.45,5.25,size*3,.15,2.6)
  for i in range(24):
   a=i*math.pi/12;c=math.cos(a);s=math.sin(a)
   o=box('Rubble',hx+c*size*.97,hz+s*size*.97,r(3.84,4.06),r(.23,.53),size*.33,r(.16,.47))
   o.rotation_euler=(r(-.65,.65),r(-.7,.7),-a)
  for i in range(9):
   o=box('Steel',hx+r(-.6,.6)*size,hz+size*.51,3.82,.034,size*1.45,.034)
   o.rotation_euler=(r(.2,.82),0,r(-.22,.22))
  for i in range(18):
   o=box('Rubble',hx+r(-size,size),hz+r(-size,size),.055,r(.07,.29),r(.08,.36),r(.04,.14))
   o.rotation_euler=(r(-.3,.3),r(-.3,.3),r(0,6))
for key in ['Roof','Steel','Shaft','Rubble','Void']:
 bpy.ops.object.select_all(action='DESELECT')
 group=[o for o in bpy.context.scene.objects if o.name.split('.')[0]==key]
 for o in group:o.select_set(True)
 bpy.context.view_layer.objects.active=group[0];bpy.ops.object.join()
 bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
 bpy.context.object.name=key
 # Unity imports Blender +Y as world -Z.
 mesh=bpy.context.object.data
 for vertex in mesh.vertices:vertex.co.y*=-1
 mesh.flip_normals()
 mesh.update()
 print(key,len(bpy.context.object.data.polygons))
bpy.ops.export_scene.fbx(filepath=os.path.abspath('Assets/Festival/Resources/D9/BreachRoof.fbx'),bake_anim=False)

