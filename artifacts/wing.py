import bpy,os,bmesh,math
from mathutils import Vector
bpy.ops.wm.read_factory_settings(use_empty=True)
root=os.path.abspath('Assets/Festival/Resources/D9/')
bpy.ops.import_scene.fbx(filepath=root+'/EscapeLab.fbx')
for o in list(bpy.context.scene.objects):
 if o.name not in ['Shell','Rails','Guide']: continue
 bm=bmesh.new();bm.from_mesh(o.data)
 for v in bm.verts:v.tag=False
 remove=[]
 for v in bm.verts:
  if v.tag:continue
  group={v};q=[v]
  while q:
   a=q.pop();a.tag=True
   for e in a.link_edges:
    b=e.other_vert(a)
    if b not in group:group.add(b);q.append(b)
  center=sum((o.matrix_world@a.co for a in group),Vector())/len(group)
  if abs(center.x+48)<1.99 and abs(center.y-54)<.25:remove.extend(group)
 print(o.name,len(remove))
 bmesh.ops.delete(bm,geom=remove,context='VERTS');bm.to_mesh(o.data);bm.free()
geo={}
def box(key,x,y,z,w,d,h,ang=0):
 vs,fs=geo.setdefault(key,([],[]));i=len(vs)
 for a,b,c in [(-1,-1,-1),(1,-1,-1),(1,1,-1),(-1,1,-1),(-1,-1,1),(1,-1,1),(1,1,1),(-1,1,1)]:
  vs.append((-x+(a*w*math.cos(ang)-b*d*math.sin(ang))/2,y+(a*w*math.sin(ang)+b*d*math.cos(ang))/2,z+c*h/2))
 for f in [(3,2,1,0),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)]:fs.append(tuple(i+n for n in f))
cells=set()
def area(x,X,y,Y):
 for a in range(x,X+1,4):
  for b in range(y,Y+1,4):cells.add((a,b))
area(48,48,56,96);area(36,48,68,68);area(36,36,68,88);area(36,48,88,88)
area(48,80,96,96);area(56,72,92,100);area(80,80,96,120);area(64,80,120,120);area(40,52,116,124)
area(64,64,124,176);area(56,72,140,156)
area(64,96,176,176);area(92,100,172,180)
area(96,96,184,196);area(16,96,196,196)
area(36,80,192,200)
area(16,16,152,196);area(16,48,152,152)
area(48,48,136,152);area(48,56,136,136);area(56,56,120,136)
# Reinforced storage alcoves with open backs and sight slots near the entrance
for sign in (-1,1):
 x=64+5*sign
 box('Shell',x,147,1.8,6,.35,3.6)
 for z in [.15,1.18,2.25,3.45]:box('Rails',x,147,z,6.15,.51,.13)
 for k in range(-2,3):box('Rails',x+k,147,1.8,.09,.45,3.5)
 side=64+2.1*sign
 box('Shell',side,148.7,.57,.31,3.6,1.14)
 box('Shell',side,148.7,3.14,.31,3.6,.92)
 for h in [1.12,2.66]:
  box('Rails',side,148.7,h,.49,3.6,.09)
 for y in [147.16,147.76,150.03,150.4]:
  box('Rails',side,y,1.88,.18,.09,1.53)
 for y in [147.47,150.21]:
  for h in [1.4,1.83,2.26]:box('Tank',side,y,h,.29,.46,.39)
 for y in [147.85,149.98]:
  for h in [1.12,2.66]:box('Rust',side,y,h,.5,.18,.1)
 box('Guide',64+2.1*sign,150.5,1.5,.34,.07,2.2)
 for z in [.2,1,2.2,3.2]:box('Rails',x,145.7,z,5.75,2.3,.13)
 for k in [-2.7,0,2.7]:box('Rails',x+k,144.6,1.7,.14,.14,3.4)
 for k in [-2,-1,1,2]:box('Tank',x+k,145.7,.64,.85,1.6,.7)
# Overhead heat exchangers and cross ties
for x in range(36,81,4):
 for z in [3.52,3.84]:box('Pipe',x,196,z,.26,12,.26)
 for y in [190.3,201.7]:box('Rails',x,y,2.1,.36,.34,4.2)
for y in range(156,193,4):
 for x in [14.32,17.68]:
  box('Rails',x,y,2,.22,.23,4)
  box('Rust',x,y,3.65,.54,3.85,.4)
for x in range(20,48,4):box('Rust',x,152,3.77,.4,4,.42)

for x,y in sorted(cells):
 box('Deck',x,y,-.08,4,4,.16);box('Lid',x,y,4.38,4,4,.16)
 if (x+y)%8==0:box('Lamp',x,y,4.24,1.7,.23,.08)
 for a,b in [(1,0),(-1,0),(0,1),(0,-1)]:
  if (x+4*a,y+4*b) in cells or (x,y,b)==(48,56,-1):continue
  def wall(k,dist,z,w,d,h):
   box(k,x+a*dist,y+b*dist,z,d if a else w,w if a else d,h)
  wall('Shell',2.08,2.15,4.01,.16,4.32)
  wall('Rails',1.94,2.15,.18,.12,4.3)
  for h in [.16,3.97]:wall('Rails',1.94,h,4,.11,.19)
  wall('Guide',1.91,.42,1.55,.05,.045)
  for h in [3.44,3.7]:wall('Pipe',1.83,h,4,.22,.19)
  wall('Rails',1.81,3.56,.13,.31,.6)
# Cylindrical pump housings, flanges and pipe connections
for x in [57,64,71,39,47,55,63,79]:
 for y in [92.8,99.2,192.8,199.2]:
  if (x in [57,64] and y>150) or (x not in [57,64,71] and y<150):continue
  for n in range(24):
   t=n*math.pi/12
   for h,r,z,key in [(4.26,1.22,2.15,'Tank'),(.16,1.32,.28,'Rails'),(.13,1.3,3.84,'Rails'),(.07,1.25,1.6,'Guide')]:
    box(key,x-r*math.cos(t),y+r*math.sin(t),z,.10,.268*r,h,t)
  box('Shell',x,y,2,1.82,1.82,4)
for key,(vs,fs) in geo.items():
 mesh=bpy.data.meshes.new(key);mesh.from_pydata(vs,[],fs);mesh.update()
 o=bpy.data.objects.new(key,mesh);bpy.context.collection.objects.link(o)
bpy.ops.export_scene.fbx(filepath=root+'/EscapePumpLab.fbx',object_types={'MESH'},axis_forward='-Z',axis_up='Y',add_leaf_bones=False,bake_anim=False)
