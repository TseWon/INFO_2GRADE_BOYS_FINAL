import bpy,os,wave
import numpy as np
from math import *
bpy.ops.wm.read_factory_settings(use_empty=True)
out=os.path.abspath('Assets/Resources/Foundry/')
def mesh(name,v,f):
 m=bpy.data.meshes.new(name)
 m.from_pydata(v,[],[face[::-1] for face in f])
 m.update()
 o=bpy.data.objects.new(name,m)
 bpy.context.collection.objects.link(o)
def ring(name,profile):
 v=[];f=[]
 for i in range(64):
  a=i*pi/32
  for x,r in profile:
   if not r:r=min(.91/max(.001,abs(cos(a))),.63/max(.001,abs(sin(a))))
   v.append((x,r*cos(a),r*sin(a)))
 n=len(profile)
 for i in range(64):
  for j in range(n):
   def k(a,b):return a%64*n+b%n
   f.append((k(i,j),k(i+1,j),k(i+1,j+1),k(i,j+1)))
 mesh(name,v,f)
ring('Liner',[(-2,.62),(2,.62),(2,.645),(-2,.645)])
for i in range(-4,5):
 x=i*.45
 ring('Rib',[(x-.04,.63),(x-.02,.603),(x+.02,.603),(x+.04,.63)])
for s in [-1,1]:
 x=s*2.16
 ring('Face',[(x-.045,.6),(x+.045,.6),(x+.045,0),(x-.045,0)])
 ring('Lip',[(x-.19,.61),(x-.17,.59),(x+.17,.59),(x+.19,.61),(x+.19,.64),(x-.19,.64)])
 for i in range(16):
  a=(i+.5)*pi/8
  bpy.ops.mesh.primitive_cylinder_add(vertices=6,radius=.027,depth=.034,location=(x+s*.062,.69*cos(a),.69*sin(a)),rotation=(0,pi/2,0))
  bpy.context.object.name='Bolt'
bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath('AgentScripts/Foundry.blend'))
bpy.ops.export_scene.fbx(filepath=os.path.join(out,'Culvert.fbx'),bake_anim=False)
for i in range(3):
 with wave.open('tmp/call%d.wav'%i) as w:
  rate=w.getframerate()
  a=np.frombuffer(w.readframes(w.getnframes()),'<i2').astype(float)
 a=a[np.flatnonzero(abs(a)>60)[0]:]
 t=np.arange(int(len(a)/.647)+rate)
 def voice(r,d):return np.interp((t-rate*d)*r,np.arange(len(a)),a,left=0,right=0)
 y=voice(.68,0)+.38*voice(.647,.025)+.19*voice(.71,.09)
 y*=1+.16*np.sin(t*2*pi*34/rate)
 for d in [.14,.29,.43]:y+=.22*np.roll(y,int(rate*d))
 with wave.open(os.path.join(out,'Call%d.wav'%i),'wb') as w:
  w.setparams((1,2,rate,0,'NONE','NONE'))
  w.writeframes((30000*np.tanh(2*y/max(abs(y)))).astype('<i2').tobytes())

