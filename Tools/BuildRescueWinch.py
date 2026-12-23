import os
folder=os.path.dirname(os.path.abspath(__file__))
with open(os.path.join(folder,'BuildLockworks.py'),encoding='utf-8-sig') as f:
 exec(f.read().split('begin()\nfor i in range(-6,7):')[0])
col.name="Rescue winch"
for m,c in zip(mats,[(.09,.11,.13),(.38,.41,.42),(.91,.26,.04),(.74,.48,.19),(.49,.28,.09),(.96,.73,.36)]):m.diffuse_color=(*c,1)
pi=math.pi
def cord(path,turns,steps):
 for k in range(3):
  last=None
  for i in range(steps+1):
   u=i/steps
   p=Vector(path(u))
   axis=(Vector(path(u+.00001))-Vector(path(u-.00001))).normalized()
   a=axis.cross(Vector((1,0,0))).normalized()
   b=axis.cross(a)
   phase=2*pi*(turns*u+k/3)
   center=p+.0105*(math.cos(phase)*a+math.sin(phase)*b)
   ring=[]
   for j in range(7):
    ang=j*2*pi/7
    ring.append(bm.verts.new(center+.0118*(math.cos(ang)*a+math.sin(ang)*b)))
   if last:
    for j in range(7):
     bm.faces.new([last[j-1],last[j],ring[j],ring[j-1]]).material_index=k+3
   last=ring
def axle(i,x,y,z,d,l):shape(i,x,y,z,d,d,l,-1,'Y',pi/2)
begin()
shape(0,0,-.223,.08,.7,.055,.46,.012)
for s in [-1,1]:
 x=s*.256
 shape(1,x,-.097,.02,.053,.245,.21,.022)
 axle(0,x,0,0,.233,.067)
 axle(2,x*1.17,0,0,.158,.049)
 axle(1,x*1.27,0,0,.088,.021)
 for z in [-.09,.24]:
  shape(1,s*.31,-.19,z,.038,.038,.019,-1,'X',pi/2)
 shape(0,s*.24,-.273,-.15,.129,.132,.033,.008)
 disc(1,s*.24,-.295,-.17,.038,.019)
shape(1,0,-.206,-.214,.43,.041,.047,.009)
for s in [-1,1]:shape(2,s*.19,-.205,-.174,.047,.059,.134,.009)
finish('Bracket')
begin()
axle(0,0,0,0,.276,.46)
for s in [-1,1]:
 axle(1,.211*s,0,0,.392,.022)
 axle(2,.194*s,0,0,.358,.016)
cord(lambda u:(-.168+.336*u,.159*math.sin(16*pi*u),-.159*math.cos(16*pi*u)),48,432)
finish('Drum')
begin()
cord(lambda u:(0,-.25*u,0),2,32)
finish('Hawser')
begin()
for y,d,h,i in [(0,.065,.072,0),(-.019,.069,.022,2),(-.057,.043,.05,1)]:
 shape(i,0,y,0,d,d,h,-1,'X',pi/2)
for j in range(24):
 a=j*pi/12
 shape(1,.044*math.cos(a),-.119+.052*math.sin(a),0,.02,.021,.02,.004,'Z',a)
finish('Eye')
for o in col.objects:
 o.location=(0,.159 if o.name in ['Hawser','Eye'] else 0,-.25 if o.name=='Eye' else 0)
bpy.context.scene.collection.children.link(col)
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=folder+'/RescueWinch.blend')
open(folder+'/RescueWinch.bytes','wb').write(out)
