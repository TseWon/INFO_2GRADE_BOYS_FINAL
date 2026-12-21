import bpy,os,json
bpy.ops.wm.read_factory_settings(use_empty=True)
parts=[]
def box(m,x,y,z,w,h,d,solid=False,group='Shell'):
 parts.append(dict(m=m,x=x,y=y,z=z,w=w,h=h,d=d,solid=solid,group=group))
C,S,B,Y,L='AgedConcrete','OxidizedSteel','BlackSteel','WornSafetyPaint','WarmLight'
def wall(x,z,w,d):
 box(C,x,1.8,z,w,3.6,d,True)
 for y in (.18,3.34):box(B,x,y,z,w+.08,.22,d+.08)
 box(Y,x,.41,z,w+.03,.045,d+.03)
 box(S,x,1.8,z,.28,3.6,.28)
cells={(0,z) for z in range(22,39,4)}|{(x,38) for x in range(-36,1,4) if x!=-16}|{(x,z) for x in (-12,-20) for z in range(26,39,4)}|{(-16,26),(-16,30)}
for x,z in sorted(cells):
 box(C,x,-.12,z,4,.24,4,True)
 box(B,x,3.7,z,4,.2,4,True)
 for dx,dz in [(1,0),(-1,0),(0,1),(0,-1)]:
  if (x+4*dx,z+4*dz) in cells or (x,z,dz) in [(0,22,-1),(-36,38,1)]:continue
  wall(x+2*dx,z+2*dz,.2 if dx else 4,4 if dx else .2)
 box(S,x,3.48,z,1.65,.17,.44)
 box(L,x,3.385,z,1.42,.04,.24)
 for a in (-1,1):box(S,x+a*1.5,3.42,z,.12,.13,4)
# seal direct bypass at the top and separate parallel branches

wall(-16,28,4,.2)
for x in (-14,-18):
 box(S,x,2.4,30,.24,2.4,3.9,True)
 for z in (28.56,31.44):box(B,x,.6,z,.27,1.2,1.12,True)
 box(Y,x,1.22,30,.34,.12,1.78)
box(B,-16,2.46,30,4,2.46,4,True)
for x in range(-18,-13):
 for z in (29.25,30.75):box(L,x,.1,z,.62,.055,.06)
for i in range(18):box(S,-15,.1+i*.2,26,.16,.195,3.86,False,'Shutter')
for z in (24.15,27.85):box(B,-15,1.8,z,.33,3.6,.2,True)
for y in (.15,1.7,1.98):box(Y,-15,y,26,.2,.11,3.8,False,'Shutter')
for x,z,w,d in [(-.98,26,1.86,1.3),(.98,33,1.85,1.25),(-6,39,1.45,1.88),(-21,34,1.8,1.4),(-28,37,1.5,1.86)]:
 box(S,x,.79,z,w,1.58,d,True)
 for y in (.14,1.27,1.48):box(Y if y==1.27 else B,x,y,z,w+.05,.1,d+.05)
 for a in (-1,1):box(B,x+a*w*.42,.8,z,.09,1.6,d+.035)
# Cooperative gate, boost and final room
box(C,-36,-.12,52.5,10,.24,25,True)
box(B,-36,3.75,52.5,10,.3,25)
for x in (-41,-31):wall(x,52.5,.22,25)
for x in (-39.5,-32.5):wall(x,40,3,.2)
wall(-36,65,10,.22)
for z in range(42,65,4):
 for x in (-40.8,-31.2):box(S,x,1.8,z,.25,3.6,.28)
 box(L,-36,3.56,z,2,.06,.3)
for i,p in enumerate(parts):
 x,y,z,w,h,d=[p[k] for k in 'xyzwhd']
 bpy.ops.mesh.primitive_cube_add(size=1,location=(-x,-z,y))
 o=bpy.context.object;o.name='Section%04d'%i;o.dimensions=(w,d,h)
 bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
 if p['m']!=C:
  mod=o.modifiers.new('Rolled edges','BEVEL');mod.width=min(.022,min(w,h,d)*.2);mod.segments=2
 mat=bpy.data.materials.get(p['m']) or bpy.data.materials.new(p['m'])
 mat.diffuse_color={Y:(.94,.44,.02,1),S:(.27,.25,.22,1),B:(.055,.065,.07,1),C:(.38,.36,.32,1),L:(1,.86,.56,1)}[p['m']]
 o.data.materials.append(mat)
with open('AgentScripts/Switchback.json','w') as f:json.dump({'parts':parts},f)
bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath('AgentScripts/Switchback.blend'))
bpy.ops.export_scene.fbx(filepath=os.path.abspath('Assets/MultiplayerCampaign/Models/Switchback.fbx'),bake_anim=False)

