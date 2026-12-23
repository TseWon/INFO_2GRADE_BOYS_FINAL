import os
folder=os.path.dirname(os.path.abspath(__file__))
with open(os.path.join(folder,'BuildLockworks.py'),encoding='utf-8-sig') as f:
 exec(f.read().split('begin()\nfor i in range(-6,7):')[0])
col.name='Twin vault'
for side in (-1,1):
 begin()
 def b(i,x,y,z,w,h,d,r=.006):shape(i,side*x,y,z,w,h,d,r)
 b(0,0,0,0,1.181,3.056,.138,.017)
 for face in (-1,1):
  f=face
  for s in (-1,1):
   b(1,.528*s,0,.076*f,.087,3.01,.034)
   for y in [-1.36,-.85,-.43,.43,.85,1.36]:disc(2,side*.528*s,y,.097*f,.036,.012)
  for y in (-1.41,1.41):b(2,0,y,.078*f,.99,.039,.02)
  for y in (-.866,.866):
   b(1,0,y,.072*f,.923,.93,.028,.012)
   b(0,0,y,.09*f,.77,.706,.019)
   b(1,0,y,.101*f,.732,.67,.017)
   for j in range(3):b(2,.009,y-.12+.12*j,.111*f,.45,.021,.012)
  b(1,0,0,.079*f,.963,.736,.027)
  b(0,0,0,.096*f,.932,.56,.02)
  for y in [-.31,.31]:b(3,0,y,.095*f,.92,.029,.011)
 for y in (-1.08,0,1.08):
  shape(2,.54*side,y,-.129,.092,.092,.289,-1,'X',math.pi/2)
  for a in [-1,1]:shape(0,.54*side,y+.093*a,-.129,.109,.109,.046,-1,'X',math.pi/2)
 finish("West" if side<0 else "East")
begin()
def cylinder(i,x,y,z,r,d,n=64):
 tmp=bmesh.new()
 bmesh.ops.create_cone(tmp,cap_ends=True,cap_tris=False,segments=n,radius1=r,radius2=r,depth=d)
 vs={v:bm.verts.new(v.co+Vector((x,y,z))) for v in tmp.verts}
 for f in tmp.faces:bm.faces.new([vs[v] for v in f.verts]).material_index=i
 tmp.free()
cylinder(0,0,0,0,.386,.115)
cylinder(2,0,0,-.064,.363,.036)
cylinder(1,0,0,-.092,.338,.026)
cylinder(0,0,0,-.118,.287,.041)
for j in range(12):
 a=math.pi*j/6
 disc(2,.314*math.cos(a),.314*math.sin(a),-.112,.026,.025)
finish("Escutcheon")
begin()
cylinder(0,0,0,0,.256,.028)
finish("Signal")
begin()
shape(0,0,-.055,0,.23,.149,.026,.012)
finish("LockBody")
begin()
for x in (-.076,.076):shape(0,x,.046 if x>0 else .012,0,.032,.074 if x>0 else .142,.024,.006)
for j in range(16):
 a=math.pi*(j+.5)/16
 shape(0,.076*math.cos(a),.081+.076*math.sin(a),0,.033,.022,.024,.003,'Z',a)
finish("Shackle")
for o in col.objects:
 o.location=( -.597 if o.name=="West" else .597 if o.name=="East" else 0,
  {'Escutcheon':.18,'Signal':.33,'LockBody':.36,'Shackle':.36}.get(o.name,0)*-1,0)
bpy.context.scene.collection.children.link(col)
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=folder+'/TwinVault.blend')
open(folder+'/TwinVault.bytes','wb').write(out)
