# Reuse Lockworks' BMesh modelling and triangle export functions.
import os
folder=os.path.dirname(os.path.abspath(__file__))
with open(os.path.join(folder,'BuildLockworks.py'),encoding='utf-8-sig') as f:
 exec(f.read().split('begin()\nfor i in range(-6,7):')[0])
col.name="Facility fixtures"
def box(i,p,s,r=.012):shape(i,*p,*s,min(r,min(s)*.44))
def beam(i,p,s):box(i,p,s,.006)
def shaft(i,p,d,l,axis):
 shape(i,*p,d,d,l,-1,'Y' if axis=='X' else 'X',0 if axis=='Z' else math.pi/2)
def done(name,swap=False):
 if swap:
  for v in bm.verts:v.co=(v.co.z,v.co.y,-v.co.x)
 finish(name)
S=(-1,1)
for swap in [False,True]:
 begin()
 box(0,(0,0,0),(1,1,.91),.006)
 for s in S:
  for y in [-.462,.455]:beam(1,(0,y,s*.471),(1,.033,.052))
  for x in [-.475,-.235,0,.235,.475]:
   beam(1,(x,0,s*.464),(.005,.9,.018))
   for y in [-.388,.388]:beam(2,(x,y,s*.48),(.01,.036,.026))
  beam(1,(0,-.334,s*.465),(1,.014,.036))
 done("WallSide" if swap else "WallFront",swap)
for name in ['Deck','Soffit','Worktop','Tile']:
 begin()
 box(0,(0,0,0),(1,.96,1),.006 if name!="Worktop" else .03)
 side=-1 if name=='Soffit' else 1
 for a in S:
  beam(1,(a*.477,0,0),(.026,.994,.98))
  beam(1,(0,0,a*.477),(.955,.994,.026))
  for b in S:shaft(2,(a*.437,side*.478,b*.42),.026,.041,'Y')
 if name in ['Deck','Soffit']:
  for j in range(-3,4):
   beam(1,(0,.481*side,j*.118),(.93,.016,.0016))
   beam(1,(j*.118,.481*side,0),(.0016,.016,.93))
 if name=='Worktop':
  for a in S:beam(2,(0,0,a*.497),(.84,.18,.017))
 done(name)
begin()
box(0,(0,0,0),(.91,.98,.97),.025)
for s in S:
 for z in S:box(1,(.42*s,0,z*.466),(.15,1,.067))
 for y in S:box(2,(0,.474*y,0),(.98,.045,.97))
for j in range(6):box(1,(.456,.389-j*.018,0),(.023,.007,.68))
done('Locker')
begin()
box(0,(0,0,0),(.96,.975,.98),.032)
box(1,(.51,.1,0),(.18,.195,.42))
box(2,(.65,.1,0),(.18,.115,.346))
for s in S:
 box(1,(1.46,-.13,s*.18),(1.94,.07,.037))
 for t in S:shaft(2,(.52,.404*s,t*.431),.033,.35,'X')
box(2,(2.42,-.13,0),(.96,.053,.397))
done("Drawer")
for name in ['Strut','Brace','LegPost','Frame','Track','Plate','DuctBlade','Strip','Fixture','Badge','SwitchBase','Pad','Shoe']:
 begin()
 box(0,(0,0,0),(1,1,1),.14 if name in ['Pad','Shoe'] else .043)
 for s in S:
  if name in ['Brace','Frame','LegPost','Strut','SwitchBase']:
   box(1,(0,s*.413,0),(1.045,.056,1.045))
   if name!='Strut':disc(2,0,s*.412,-.531,.11,.036)
  elif name in ['Strip','Track','Fixture','DuctBlade']:
   box(1,(s*.456,0,0),(.065,1.06,1.04))
   if name=='Fixture':box(2,(0,0,s*.487),(.91,1.04,.052))
  elif name not in ['Pad','Shoe']:
   disc(2,s*.433,0,-.51,.049,.033)
 done(name)
for name in ['SecurityDoor','Keypad','Display','Console']:
 begin()
 box(0,(0,0,0),(.992,.993,.89),.023)
 for s in S:
  for t in S:disc(2,s*.417,t*.427,-.466,.04,.058)
  box(1,(s*.47,0,0),(.045,.97,.98))
 if name=='SecurityDoor':
  for s in S:
   for y in [-.377,.369]:box(1,(0,y,s*.453),(.91,.045,.081))
   for x in S:
    box(1,(x*.233,0,s*.452),(.446,.672,.057))
    for j in range(4):box(2,(x*.236,.197-j*.034,s*.487),(.282,.011,.019))
   box(1,(0,0,s*.46),(.014,1,.06))
 elif name=='Keypad':
  box(1,(0,0,-.449),(.83,.729,.067))
  for j in range(3):box(2,(-.19+j*.19,-.415,-.47),(.11,.031,.04))
 elif name=='Display':box(1,(0,0,-.46),(.776,.78,.044))
 else:
  for s in S:box(1,(0,s*.43,0),(.91,.043,.98))
 done(name)
for name,axis,length in [('ServicePipe','Z',1),('Collar','Z',1),('Cable','Y',2),('Rung','X',1),('Charge','Y',2),('Spindle','Y',2),('Earpad','X',1)]:
 begin()
 shaft(0,(0,0,0),.87,length,axis)
 for s in S:
  p=[0,0,0];p['XYZ'.index(axis)]=s*.418*length
  shaft(1,p,1,.065*length,axis)
 if name=='Rung':
  for j in range(-4,5):shaft(1,(j*.077,0,0),.92,.026,'X')
 if name=='Collar':
  for j in range(8):disc(2,math.cos(j*.785)*.395,math.sin(j*.785)*.395,-.5,.085,.09)
 done(name)
for name in ['Porcelain','Hair','Bun','Button','Glint','Arm','Leg','Smile','Smock','Head']:
 begin()
 bmesh.ops.create_uvsphere(bm,u_segments=16,v_segments=12,radius=.5)
 for v in bm.verts:
  x,y,z=v.co
  if name in ['Porcelain','Head']:v.co.x*=1+.29*y
  if name in ['Arm','Leg']:v.co.x*=.82+.28*y
  if name=='Smock':v.co.x*=1-.74*y
  if name in ['Hair','Bun']:v.co.z*=1+.075*math.sin(38*x)
 if name=='Smock':
  for y in [-.18,0,.18]:disc(2,0,y,.467,.077,.055)
 done(name)
begin()
box(0,(0,0,0),(.99,.99,1),.054)
done('Plaster')
begin()
box(0,(0,0,0),(1,1,1),.085)
done('Marker')
bpy.context.scene.collection.children.link(col)
for i,o in enumerate(col.objects):o.location=(2*(i%8),0,2.5*(i//8))
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=folder+'/FacilityFixtures.blend')
open(folder+'/FacilityFixtures.bytes','wb').write(out)
print('Exported',len(col.objects),len(out))
