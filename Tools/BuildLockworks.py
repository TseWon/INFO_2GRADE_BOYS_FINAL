import bpy,bmesh,math,struct,os
from mathutils import Matrix,Vector
root=os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
if not bpy.app.background: raise RuntimeError('Run with blender --background --factory-startup --python Tools/BuildLockworks.py')
bpy.ops.wm.read_factory_settings(use_empty=True)
col=bpy.data.collections.new("Lockworks")
palette=[(.065,.092,.108),(.23,.31,.33),(.47,.51,.48),(.58,.095,.042),(.08,.86,.72),(.14,.21,.25)]
mats=[]
for i,c in enumerate(palette):
 m=bpy.data.materials.new('Foundry_'+str(i));m.diffuse_color=(*c,1);mats.append(m)
out=bytearray()
def begin():
 global bm
 bm=bmesh.new()
def shape(i,x,y,z,w,h,d,r=0,axis='Z',angle=0):
 tmp=bmesh.new()
 if r<0:bmesh.ops.create_cone(tmp,cap_ends=True,cap_tris=False,segments=16,radius1=w/2,radius2=h/2,depth=d)
 else:
  bmesh.ops.create_cube(tmp,size=1)
  bmesh.ops.scale(tmp,vec=(w,h,d),verts=list(tmp.verts))
  if r:bmesh.ops.bevel(tmp,geom=list(tmp.edges),offset=r,segments=2,affect='EDGES')
 rot=Matrix.Rotation(angle,3,axis)
 vs={v:bm.verts.new(rot@v.co+Vector((x,y,z))) for v in tmp.verts}
 for f in tmp.faces:bm.faces.new([vs[v] for v in f.verts]).material_index=i
 tmp.free()
def disc(i,x,y,z,diam,depth):shape(i,x,y,z,diam,diam,depth,-1)
def finish(name):
 global out
 bmesh.ops.triangulate(bm,faces=list(bm.faces))
 bm.normal_update()
 out+=bytes([len(name)])+name.encode()+struct.pack('<i',len(bm.faces))
 for f in bm.faces:
  out+=struct.pack('<B9f',f.material_index,*(a for v in f.verts for a in v.co))
 for v in bm.verts:v.co=(v.co.x,-v.co.z,v.co.y)
 me=bpy.data.meshes.new(name);bm.to_mesh(me);bm.free()
 for m in mats:me.materials.append(m)
 o=bpy.data.objects.new(name,me);col.objects.link(o);o.location.x=len(col.objects)*3
begin()
for i in range(-6,7):
 shape(1,i*.18,0,0,.069,.069,3.06,-1,'X',math.pi/2)
 for y in [-1.34,1.34]:shape(2,i*.18,y,0,.09,.09,.11,-1,'X',math.pi/2)
for y in [-1.46,-.39,1.46]:
 shape(0,0,y,0,2.39,.14,.155,.015)
 for i in range(-6,7):disc(2,i*.18,y,-.08,.037,.018)
for x in [-1.15,1.15]:shape(1,x,0,0,.08,3.1,.19,.01)
finish('Grille')
begin()
shape(0,0,0,0,1.96,3.46,.025)
for sign in [-1,1]:
 for x in [-.92,.92]:shape(1,x,0,sign*.035,.085,3.46,.07,.01)
 for y in [-1.47,1.47]:shape(2,0,y,sign*.034,1.85,.052,.048)
 for y in [-1.18,0,1.18]:
  shape(1,0,y,sign*.02,1.7,.47 if y else 1.8,.028,.012)
  for x in [-.8,.8]:disc(2,x,y,sign*.04,.055,.03)
 for j in range(6):shape(0,-.51+j*.204,1.18,sign*.04,.14,.13,.025,.009)
 shape(4,0,-1.48,sign*.059,.46,.025,.01)
finish('Bulkhead')
for kind in ['Interlock','Relay','Beacon','Hoist','Release']:
 begin()
 shape(0,0,0,0,.56,.65,.17,.04)
 shape(1,0,0,-.085,.51,.59,.058,.027)
 for x in [-.205,.205]:
  for y in [-.245,.245]:disc(2,x,y,-.12,.036,.026)
 disc(0,0,-.025,-.13,.37,.05);disc(2,0,-.025,-.16,.31,.035)
 for i in range(['Interlock','Relay','Beacon','Hoist','Release'].index(kind)+1):shape(4,-.12+i*.059,.215,-.125,.034,.043,.016)
 if kind=='Relay':
  for x in [-.17,.17]:shape(3,x,0,-.17,.035,.32,.13,.012)
 if kind=='Beacon':
  # Keep the actuator clear. Recess the acoustic slots into each side bezel.
  for sign in [-1,1]:
   for y in [-.105,-.065,-.025,.015,.055]:
    shape(0,sign*.219,y,-.12,.045,.013,.015,.004)
   shape(2,sign*.208,.155,-.126,.06,.017,.023,.005)
 if kind=='Hoist':
  for x in [-.18,.18]:shape(2,x,0,-.19,.035,.4,.16,.01)
  shape(3,0,-.18,-.26,.39,.05,.05,.015)
 if kind=='Release':shape(3,0,.32,-.145,.59,.065,.2,.015)
 finish(kind)
begin();disc(3,0,0,0,.265,.084);disc(4,0,0,-.044,.204,.016);finish('Plunger')
begin()
shape(5,0,.29,0,.425,.63,.28,.089)
shape(0,0,.06,0,.438,.09,.295,.035)
shape(1,0,.42,.12,.34,.25,.065,.026)
for x in [-.1,.1]:shape(0,x,.34,-.137,.051,.49,.035,.013)
shape(2,0,.42,-.153,.29,.035,.012)
shape(5,0,.625,0,.16,.16,.16,-1,'X',math.pi/2)
finish('Jacket')
for name,w in [('Sleeve',.145),('Trouser',.183)]:
 begin();shape(5,0,.5,0,w,w*.86,1.12,-1,'X',math.pi/2)
 shape(0,0,.88,0,w*.94,w*.94,.16,-1,'X',math.pi/2)
 shape(1,0,.15,0,w*1.02,w*1.02,.048,-1,'X',math.pi/2);finish(name)
begin();shape(0,0,0,.057,.165,.15,.305,.04);shape(1,0,-.061,.06,.17,.038,.31,.012);finish('Boot')
begin();shape(0,0,0,.025,.126,.105,.17,.032);finish('Glove')

bpy.context.scene.collection.children.link(col)
for i,obj in enumerate(sorted(col.objects,key=lambda o:o.name)):
 obj.location=((i%5-2)*3,0,(i//5-1)*4)
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=root+'/Tools/Lockworks.blend')
with open(root+'/Assets/Resources/Foundry/Lockworks.bytes','rb') as f:
 if f.read()!=out:
  with open(root+'/Assets/Resources/Foundry/Lockworks.bytes','wb') as target:target.write(out)
print('Exported',len(col.objects),len(out))
