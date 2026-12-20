import bpy as b, numpy as np, struct,zlib,os,json
from pathlib import Path
root=Path(__file__).resolve().parents[1]
dest=root/'Assets/StillHouse'
dest.mkdir(exist_ok=True)
b.ops.wm.read_factory_settings(use_empty=True)
parts=[]
def shape(c,x,y,z,w,h,d,box=False):
 if box:b.ops.mesh.primitive_cube_add(size=1)
 else:b.ops.mesh.primitive_uv_sphere_add(segments=14,ring_count=10,radius=.5)
 o=b.context.object
 o.location=x,-z,y
 o.scale=w,d,h
 o.name=c
 mat=b.data.materials.get(c) or b.data.materials.new(c)
 mat.diffuse_color=tuple(int(c[i:i+2],16)/255 for i in (0,2,4))+(1,)
 o.data.materials.append(mat)
def finish(name):
 b.context.view_layer.update()
 groups={}
 for o in b.context.scene.objects:
  if o.hide_render:continue
  c=o.data.materials[0].name
  v,t=groups.setdefault(c,([],[]))
  k=len(v)//3
  for a in o.data.vertices:
   x,z,y=o.matrix_world@a.co
   v.extend([round(x,5),round(y,5),round(-z,5)])
  for tri in o.data.loop_triangles:t.extend(k+i for i in reversed(tri.vertices))
  o.hide_render=True
  o.hide_set(True)
  o.name=name+'_'+c
 for c,(v,t) in groups.items():parts.append(dict(group=name,color=c,v=v,t=t))
S=shape
D='211E20';J='93432C';P='33363D';K='BC8062';H='392720';B='B79D72'
S(K,0,0,0,.31,.396,.31)
S(K,0,-.081,.034,.248,.227,.235)
S(H,0,.094,-.025,.35,.265,.339)
S(H,0,.013,-.084,.321,.33,.197)
S(K,0,-.021,.151,.047,.078,.059)
S(H,0,-.1,.147,.078,.009,.01)
for a in [-1,1]:
 S(K,a*.153,-.014,0,.05,.095,.056)
 S(D,a*.061,.009,.145,.039,.018,.015)
 S(H,a*.063,.036,.141,.073,.014,.023)
 for i in range(4):S(H,a*(.03+i*.033),.115-i*.011,.122-i*.012,.096,.117,.082)
finish('Face')
S(K,0,1.594,0,.165,.26,.164)
S(J,0,1.218,0,.548,.81,.371)
S(J,0,1.412,-.015,.64,.317,.37)
S(P,0,.923,0,.48,.274,.33)
S(D,0,1.003,0,.498,.083,.35)
S(H,0,1.514,-.09,.49,.197,.318)
S(J,0,1.531,-.089,.475,.181,.34)
S(D,0,1.304,.18,.016,.47,.016,True)
S(B,.123,1.394,.157,.109,.062,.018,True)
for i in range(4):S(D,.09+i*.021,1.394,.169,.009,.038,.006,True)
for a in [-1,1]:
 S(B,a*.053,1.452,.17,.012,.156,.012,True)
 S(J,a*.294,1.279,.017,.192,.52,.216)
finish('Coat')
for seated in [True,False]:
 for a in [-1,1]:
  x=a*.15
  z=.587 if seated else 0
  S(P,x,.864 if seated else .709,z/2,.223,.222 if seated else .613,.821 if seated else .265)
  S(P,x,.42 if seated else .297,z,.192,.837 if seated else .562,.213)
  S(D,x,.139,z,.204,.24,.227)
  S(D,x,.085,z+.069,.219,.166,.366)
  S(H,x,.029,z+.061,.21,.058,.352,True)
  for i in range(3):S(B,x,.17+i*.026,z+.107-i*.009,.115,.01,.025,True)
  S(J,a*.328,1.073 if seated else .942,.264 if seated else .039,.156,.158 if seated else .424,.53 if seated else .17)
  S(D,a*.328,1.073 if seated else .789,.458 if seated else .052,.16,.166 if seated else .081,.071 if seated else .17)
  S(K,a*.328,1.068 if seated else .688,.552 if seated else .058,.131,.125 if seated else .174,.196 if seated else .13)
  S(K,a*.27,1.09 if seated else .712,.534 if seated else .108,.066,.076,.095)
 finish('Bound' if seated else 'Free')
for i in range(4):S(H,0,-i*.021,0,1,.02,[.11,.14,.12,.08][i],True)
finish('Trim')
(root/'Tools/StillHouse.json').write_text(json.dumps(dict(parts=parts)))
for o in b.context.scene.objects:
 o.hide_set(False)
 o.hide_render=False
 if o.name.startswith('Free'):o.location.x+=1.2
 if o.name.startswith('Face'):o.location.z+=1.8
 if o.name.startswith('Trim'):o.location.y+=2
b.context.preferences.filepaths.save_version=0
b.ops.wm.save_as_mainfile(filepath=str(root/'Tools/StillHouse.blend'))
N=1024
rng=np.random.default_rng(48)
y,x=np.indices((N,N))/N
def noise(h,w):
 a=rng.normal(size=(h,w))
 i,j=(y*h).astype(int),(x*w).astype(int)
 u,v=x*w-j,y*h-i
 return sum(a[(i+l)%h,(j+k)%w]*(u if k else 1-u)*(v if l else 1-v) for k in range(2) for l in range(2))
def png(name,color,l):
 data=np.clip(l[:,:,None]*color,0,255).astype('uint8')
 def chunk(k,s):return struct.pack('>I',len(s))+k+s+struct.pack('>I',zlib.crc32(k+s))
 (dest/(name+'.png')).write_bytes(b'\x89PNG\r\n\x1a\n'+chunk(b'IHDR',struct.pack('>2I5B',N,N,8,2,0,0,0))+chunk(b'IDAT',zlib.compress(b''.join(b'\0'+r.tobytes() for r in data)))+chunk(b'IEND',b''))
dust=sum(noise(k,k) for k in (4,8,16,32,64,128,256,512))*.065+rng.normal(0,.055,x.shape)
for name,n,c in [('Oak',16,[141,100,72]),('Soffit',8,[103,89,76])]:
 r=y*n
 q=(x*2+rng.random(n)[r.astype(int)])%1
 grain=noise(256,7)
 l=1+dust+.11*grain+.07*np.sin(y*1650+grain*5)+rng.normal(0,.116,n)[r.astype(int)]
 l*=np.where((r%1<.036)|(q<.004),.18,np.where(r%1<.07,1.28,1))
 l*=np.where(((q-.018)**2*100+((r%1)-.25)**2<.002),.22,1)
 png(name,c,l)
u=x*8;v=y*6
motif=np.cos(u*6.283)*np.cos(v*6.283)
l=1+dust+.081*noise(6,98)-.22*(abs(motif-.36)<.12)-.16*(motif>.72)
l*=np.where((dust+.24*noise(4,29)+abs(y-.5)*2)>1.04,.58,1)
wall=np.where((y>.704)[:,:,None],[89,61,47],[171,154,119])
l*=np.where(y>.704,.86+.09*noise(5,180)-.54*(x*18%1<.054),1)
l*=np.where((y>.685)&(y<.71),.39,1)
stain=noise(6,8)+.35*noise(3,180)+dust
png('Paper',np.where((stain>1.48)[:,:,None],[94,36,25],wall),l)

