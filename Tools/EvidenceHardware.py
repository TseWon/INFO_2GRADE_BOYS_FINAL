import os
folder=os.path.dirname(os.path.abspath(__file__))
with open(folder+'/BuildLockworks.py',encoding='utf-8-sig') as f:
 exec(f.read().split('begin()\nfor i in range(-6,7):')[0])
col.name='Evidence and pursuit hardware'
for name,color in [('Amber',(.89,.49,.07)),('Glass',(.32,.57,.64))]:
 m=bpy.data.materials.new(name);m.diffuse_color=(*color,1);mats.append(m)
def box(i,x,y,z,w,h,d,r=.006):shape(i,x,y,z,w,h,d,min(r,min(w,h,d)*.39))
# Base lies on a .96 m table, top of rotating specimen platform y=1.24.
begin()
box(0,0,.115,0,.808,.23,.668,.026)
box(1,0,.223,0,.836,.035,.68)
box(0,0,.923,0,.83,.079,.68,.014)
box(2,0,.88,0,.812,.014,.66)
box(4,0,.863,0,.49,.017,.046)
for s in [-1,1]:
 for z in [-.298,.298]:
  box(1,.372*s,.55,z,.035,.72,.035)
  for y in [.262,.849]:box(2,.372*s,y,z,.049,.057,.049)
 box(7,s*.374,.555,0,.005,.633,.575,0)
 for y in [.053,.17]:disc(2,s*.361,y,-.34,.024,.014)
box(0,0,.552,.312,.748,.644,.031)
box(5,0,.56,.29,.67,.55,.011)
box(7,0,.555,-.296,.71,.63,.005,0)
box(2,0,.114,-.34,.648,.166,.019)
box(0,0,.114,-.354,.618,.146,.016)
for i in range(3):box(6,-.27+i*.012,.114,-.365,.006,.081,.004)
for r,y,m in [(.49,.246,0),(.453,.264,2),(.429,.277,0)]:shape(m,0,y,0,r,r,.017,-1,'X',math.pi/2)
finish('SpecimenCase')
begin()
box(0,0,0,.015,1.428,.691,.181,.033)
box(1,0,0,-.085,1.381,.63,.04)
for s in [-1,1]:
 for y in [-.267,.267]:disc(2,s*.635,y,-.111,.032,.015)
for i in [-1,0,1]:
 x=i*.42
 box(0,x,0,-.11,.363,.473,.058,.025)
 box(5,x,0,-.137,.302,.417,.012)
 box(4,x,.268,-.114,.094,.015,.012)
 for j in range(5):box(2,x+(j-2)*.04,-.262,-.114,.018,.009,.01)
finish('CipherFrame')
# Panels in normalized crate coordinates, on both exposed faces.
for kind in range(3):
 begin()
 for s in [-1,1]:
  z=s*.522
  box(0,0,0,z,.717,.68,.024)
  box([5,1,0][kind],0,0,z+s*.018,.679,.636,.016)
  for x in [-.308,.308]:
   for y in [-.283,.283]:disc(2,x,y,z+s*.03,.021,.01)
  if kind==0:
   for a in [-1,1]:shape(1,0,0,z+s*.037,.774,.043,.022,.004,'Z',a*.648)
   box(0,0,0,z+s*.056,.223,.132,.018)
   for i in [-1,0,1]:shape(6,i*.049,0,z+s*.071,.023,.082,.009,.002,'Z',-.36)
  elif kind==1:
   for x in [-.145,.145]:
    box(0,x,0,z+s*.03,.26,.529,.014)
    box(5,x,0,z+s*.041,.247,.513,.014)
    box(2,x,.12,z+s*.054,.142,.029,.02)
    for j in range(4):box(0,x,-.181+j*.035,z+s*.051,.166,.014,.009)
  else:
   for j in range(9):box(1,-.252+j*.063,0,z+s*.036,.033,.515,.021)
   for y in [-.194,.194]:box(6,0,y,z+s*.051,.583,.047,.022)
 finish(['CrossBrace','ToolLocker','CagedLoad'][kind])
begin()
box(0,0,0,0,.086,.103,.356)
box(1,0,0,0,.092,.08,.325)
box(4,0,0,0,.097,.046,.26)
for z in [-.106,.106]:box(0,0,0,z,.103,.086,.012)
finish('DuctMarker')
# Cabinet inlays, physical seven-segment displays and pressure keys.
def stroke(i,a,b,z,r=.004):
 x,y=a;u,v=b
 shape(i,(x+u)/2,(y+v)/2,z,math.hypot(x-u,y-v)+r,r,.003,.001,'Z',math.atan2(v-y,u-x))
for symbol in range(3):
 begin()
 if symbol==0:
  pts=[(.0035*16*math.sin(t)**3,.0034*(13*math.cos(t)-5*math.cos(2*t)-2*math.cos(3*t)-math.cos(4*t))+0.009) for t in [i*math.tau/36 for i in range(37)]]
 elif symbol==1:
  pts=[(.074*math.cos(t),.038*math.sin(t)*abs(math.sin(t))**.42) for t in [i*math.tau/36 for i in range(37)]]
  disc(6,0,0,0,.052,.003);disc(0,0,0,-.002,.023,.003)
 else:
  pts=[(x*.004,y*.004) for x,y in [(-6,-12),(-7,-6),(-13,2),(-12,4),(-7,1),(-7,11),(-5,12),(-4,4),(-3,14),(0,14),(0,4),(2,13),(4,12),(4,3),(7,9),(9,8),(7,-5),(5,-12),(-6,-12)]]
 for a,b in zip(pts,pts[1:]):stroke(6,a,b,0,.005)
 finish(['PulseStamp','IrisStamp','PalmStamp'][symbol])
begin()
box(0,0,0,0,.135,.174,.074,.014)
box(2,0,0,-.035,.116,.151,.014)
disc(0,0,0,-.046,.106,.021)
disc(1,0,0,-.058,.088,.009)
for y in [-.063,.063]:disc(0,0,y,-.045,.009,.009)
finish('ScanSocket')
begin()
disc(4,0,0,0,.073,.018);disc(0,0,0,-.009,.053,.003)
for j in range(-1,2):box(4,0,j*.01,-.012,.03-abs(j)*.009,.003,.002)
finish('ScanKey')
begin()
box(4,0,0,0,.044,.007,.003,.001)
finish('Filament')
begin()
for y in [-.051,.051]:box(1,0,y,0,.084,.006,.005)
for x in [-.041,.041]:box(1,x,0,0,.006,.108,.005)
box(0,0,0,.004,.08,.1,.006)
finish('CounterBezel')
begin()
shape(0,0,.008,0,.356,.356,.016,-1,'X',math.pi/2)
shape(6,0,.018,0,.314,.314,.006,-1,'X',math.pi/2)
shape(1,0,.031,0,.285,.29,.023,-1,'X',math.pi/2)
for i in range(12):
 t=i*math.pi/6
 shape(2,.157*math.cos(t),.029,.157*math.sin(t),.012,.012,.018,-1,'X',math.pi/2)
finish('SpecimenMount')
begin()
box(0,0,0,0,1.7,1.19,.18,.025)
box(5,0,0,-.092,1.64,1.13,.04,.014)
for side in (-1,1):
 box(1,0,.51*side,-.12,1.59,.072,.068)
 box(6,0,.51*side,-.156,1.32,.014,.006)
 for x in (-.75,.75):disc(2,x,.51*side,-.16,.043,.017)
finish('RegulatorMount')
for i,o in enumerate(col.objects):o.location=(i*2,0,0)
bpy.context.scene.collection.children.link(col)
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=folder+'/EvidenceHardware.blend')
open(root+'/Assets/Resources/Foundry/EvidenceHardware.bytes','wb').write(out)