# Run with blender --background --factory-startup --python Tools/BuildPursuitArchitecture.py
import os
folder=os.path.dirname(os.path.abspath(__file__))
with open(os.path.join(folder,'BuildLockworks.py'),encoding='utf-8-sig') as f:
 exec(f.read().split('begin()\nfor i in range(-6,7):')[0])
col.name="Pursuit Architecture"
# 0 shadow / 1 enamel / 2 zinc / 3 oxide / 4 path light
def slab(i,x,y,z,w,h,d,r=0):
 shape(i,x,y,z,w,h,d,min(r,.43*min(w,h,d)))
def save(id,w,h,d,across=False):
 # Mesh data in unit bounds, layout in metres in the source scene.
 for v in bm.verts:
  x,y,z=v.co
  v.co=(z/d,y/h,-x/w) if across else (x/w,y/h,z/d)
 finish(id)
 obj=col.objects[-1]
 obj.scale=(d,w,h) if across else (w,d,h)
 n=len(col.objects)-1
 obj.location=((n%5)*30,(n//5)*30,0)
 print(id,len(obj.data.polygons))
def wall(id,w,h,d,side=False):
 begin()
 slab(0,0,0,0,w,h,d-.044)
 n=max(1,round(w/1.95));pitch=w/n
 for f in (-1,1):
  z=f*d*.5
  for j in range(n):
   x=(j+.5)*pitch-w*.5
   slab(1,x,z*0,z-f*.015,pitch-.029,h-.04,.02,.007)
   if h<.8:continue
   # Recessed access door, lower plinth, transverse rub rail, cleanout grille.
   slab(0,x,-h*.325,z-f*.004,pitch-.052,h*.27,.012)
   slab(1,x,-h*.325,z+f*.003,pitch-.109,h*.27-.043,.011)
   slab(2,x,-h*.19,z+f*.006,pitch-.03,.027,.024)
   slab(3,x,-h*.15,z+f*.0005,pitch-.029,.059,.012)
   # Stagger the two faces. Leave portal surrounds and climb panels clear.
   if id=="WallGallery" and j == (4 if f<0 else 8):
    slab(0,x,h*.318,z,pitch*.64,h*.17,.018,.006)
    for k in range(4):
     slab(2,x,h*(.265+k*.035),z+f*.011,pitch*.57,.018,.018)
   for s in (-1,1):
    slab(0,x+s*(pitch*.5-.055),0,z+f*.004,.033,h-.09,.024)
    for y in (-.39,.17):
     slab(2,x+s*(pitch*.5-.055),y*h,z+f*.018,.051,.051,.009)
   if j%2==0:
    slab(0,x,-.335*h,z+f*.011,.43,.083,.021)
    slab(4,x,-.335*h,z+f*.023,.29,.024,.007)
    for k in (-1,1):slab(2,x+.178*k,-.335*h,z+f*.024,.019,.048,.008)
  if h>.8:
   for y in [-.47,.466]:slab(0,0,y*h,z+f*.006,w,.066,.035)
 save(id,w,h,d,side)
def deck(id,w,d,across=False,turn=False):
 begin()
 h=.24
 slab(0,0,-.019,0,w,h-.038,d)
 nx=max(1,round(w/1.25));nz=max(1,round(d/1.25))
 a=w/nx;b=d/nz
 for i in range(nx):
  x=(i+.5)*a-w*.5
  for j in range(nz):
   z=(j+.5)*b-d*.5
   slab(1,x,.1,z,a-.011,.037,b-.011)
   for sign in [-1,1]:
    # Countersunk inspection slots and recessed dark pulls.
    slab(0,x+sign*(a/2-.135),.119,z+sign*(b/2-.089),.142,.0014,.036)
    slab(2,x+sign*(a/2-.135),.11985,z+sign*(b/2-.089),.09,.0003,.009)
 if turn:
  for axis in range(2):
   def bar(i,x,z,wid,dep):
    if axis: x,z,wid,dep=z,x,dep,wid
    slab(i,x,.122,z,wid,.005,dep)
   bar(0,1.715,-.16,.206,3.68)
   bar(3,1.588,-.225,.028,3.55)
   for j in range(26):
    z=-1.94+j*.139
    slab(2,z if axis else 1.715,.126,1.715 if axis else z,.024 if axis else .169,.003,.169 if axis else .024)
   bar(4,1.845,-.48,.03,.36)
  slab(0,1.715,.122,1.715,.211,.006,.211)
 for f in ([] if turn else [-1,1]):
  x=f*(w/2-.285)
  slab(0,x,.122,0,.206,.006,d-.003)
  slab(3,x-f*.127,.122,0,.027,.005,d-.003)
  for j in range(nz):
   z=(j+.5)*b-d*.5
   for i in range(9):
    slab(2,x,.126,z+b*(i-4)/9,.169,.003,.024)
   if j%2==0:slab(4,x+f*.13,.122,z,.029,.005,.237)
 if turn:
  for s in [-1,1]:
   for f in [-1,1]:
    slab(3,s*.9,.121,f*.9,.26,.003,.04)
    slab(3,s*1.01,.121,f*.79,.04,.003,.24)
 save(id,w,h,d,across)
def roof(id,w,d,across=False):
 begin()
 h=.2
 slab(0,0,.034,0,w,.132,d)
 nx=max(1,round(w/2));nz=max(1,round(d/2))
 a=w/nx;b=d/nz
 for i in range(nx):
  x=(i+.5)*a-w*.5
  for j in range(nz):
   z=(j+.5)*b-d*.5
   slab(1,x,-.044,z,a-.036,.033,b-.046)
   for s in [-1,1]:
    slab(0,x+s*a*.391,-.068,z,.075,.032,b-.05)
   if (j+i)%3==0:
    slab(0,x,-.065,z,.68,.025,.44)
    for k in range(-3,4):slab(2,x,-.081,z+.054*k,.59,.011,.014)
 for j in range(nz+1):
  z=(j-nz*.5)*b
  if j==0:z+=.03
  if j==nz:z-=.03
  slab(0,0,-.063,z,w,.068,.059)
  slab(2,0,-.098,z,w,.004,.029)
 for f in (-1,1):
  x=f*(w*.5-.51)
  slab(0,x,-.074,0,.244,.051,d)
  slab(3,x+f*.089,-.101,0,.023,.006,d)
  for j in range(nz):
   z=(j+.5)*b-d*.5
   slab(4,x,-.102,z,.055,.006,min(.65,b*.5))
 save(id,w,h,d,across)
for key,w,h,d,side in [
 ('Side',4,3.6,.2,True),('Cross',4,3.6,.2,False),('Extension',6,3.6,.2,True),
 ('Gallery',25,3.6,.22,True),('End',10,3.6,.22,False),('Return',3,3.6,.2,False),
 ('VaultSide',7,2.1,.2,True),('VaultEnd',10,2.1,.2,False),
 ('Portal',3.9,2.4,.24,True),('Cheek',1.12,1.2,.27,True),
 ('Climb',10,2.6,.5,False),('Exit',3.8,3.6,.3,False),('Header',2.4,.5,.3,False)]:
 wall('Wall'+key,w,h,d,side)
for key,w,d,across in [('Run',4,4,False),('Cross',4,4,True),('Turn',4,4,False),('Long',4,6,False),('Vent',4,6,True),('Hall',10,25,False)]:
 deck('Deck'+key,w,d,across,key=='Turn')
for key,w,d,across in [('Run',4,4,False),('Cross',4,4,True),('Long',4,6,False),('Hall',10,9,False),('Vault',10,7,False),('Duct',4,4,True)]:
 roof('Roof'+key,w,d,across)
bpy.context.scene.collection.children.link(col)
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=folder+'/PursuitArchitecture.blend')
open(folder+'/PursuitArchitecture.bytes','wb').write(out)
print('Exported',len(col.objects),len(out))
