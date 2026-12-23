import os
folder=os.path.dirname(os.path.abspath(__file__))
with open(folder+'/BuildLockworks.py',encoding='utf-8-sig') as f:
 exec(f.read().split('begin()\nfor i in range(-6,7):')[0])
col.name='Shift crew'
# material indices: charcoal, canvas, trouser, reflective tape, skin, hair
for m,c in zip(mats,[(.024,.026,.03),(.52,.115,.04),(.065,.095,.13),(.8,.69,.45),(.59,.31,.19),(.045,.022,.016)]):m.diffuse_color=(*c,1)
def loft(i,rows,x=0,n=24):
 last=None
 for y,w,d,z in rows:
  ring=[bm.verts.new((x+w*math.sin(a*math.tau/n),y,z+d*math.cos(a*math.tau/n))) for a in range(n)]
  if last:
   for j in range(n):bm.faces.new([last[j-1],last[j],ring[j],ring[j-1]]).material_index=i
  else:bm.faces.new(ring[::-1]).material_index=i
  last=ring
 bm.faces.new(last).material_index=i
def oval(i,x,y,z,w,h,d):
 loft(i,[(y+h*math.sin(t*.39),w*math.cos(t*.39),d*math.cos(t*.39),z) for t in range(-4,5)],x,16)
def box(i,x,y,z,w,h,d):
 shape(i,x,y,z,w,h,d,min(w,h,d)*.3)
for b in range(2):
 begin()
 # Continuous facial surface with cheek, orbital and nasal relief.
 rows=[(-.143,.033,.041,.064),(-.128,.068,.078,.033),(-.094,.086+.006*(1-b),.101,.013),(-.048,.108,.118,0),(-.01,.119,.119,0),(.024,.12,.117,-.004),(.07,.119,.124,-.005),(.115,.105,.105,-.012),(.15,.045,.06,-.018)]
 loft(4,[tuple(a+(c-a)*j/8 for a,c in zip(r,s)) for r,s in zip(rows,rows[1:]) for j in range(8)]+[rows[-1]],n=92)
 for vert in bm.verts:
  x,y,z=vert.co
  if z<.048:continue
  def hill(cx,cy,w,h):
   return math.exp(-((abs(x)-cx)/w)**2-((y-cy)/h)**2)
  vert.co.z+=(.019*hill(0,-.041,.015,.013)+.013*hill(0,-.018,.011,.037)+.007*hill(.014,-.046,.009,.008)+.005*hill(.052,-.031,.034,.019)-.004*hill(.046,.003,.029,.015)+.003*hill(0,-.084,.034,.009))*min(1,(z-.048)/.042)
 for s in [-1,1]:
  oval(4,s*.117,-.024,-.008,.018,.035,.021)
  oval(5,s*.111,.04,-.009,.016,.056,.066)
 oval(5,0,.038,-.071,.127,.129,.079)
 loft(5,[(.075,.123,.13,-.008),(.09,.13,.137,-.007),(.14,.111,.112,-.015),(.166,.075,.079,-.019),(.175,.025,.03,-.015)])
 for k in range(-6,7):
  x=k*.017
  oval(5,x,.108+.023*math.sin(k*.52+b*2),.091-.0018*k*k,.024,.046,.033)
 if b:oval(5,0,.063,-.149,.066,.072,.064)
 finish('CrewFace'+str(b))
begin()
loft(4,[(.53,.076,.08,0),(.75,.061,.065,0)])
loft(2,[(-.109,.153,.106,0),(-.045,.204,.142,0),(.11,.19,.132,0)])
loft(1,[(.061,.195,.135,0),(.105,.208,.149,0),(.136,.191,.133,0),(.16,.201,.142,0),(.23,.18,.13,0),(.38,.21,.151,0),(.47,.236,.144,0),(.54,.247,.121,0),(.58,.195,.106,0),(.61,.105,.093,0)])
loft(0,[(.033,.201,.147,0),(.09,.201,.147,0)])
box(3,0,.06,.148,.067,.042,.012)
loft(1,[(.553,.136,.117,0),(.64,.115,.108,-.006)])
loft(0,[(.634,.117,.11,-.006),(.651,.112,.105,-.006)])
for y,z,h in [(.19,.141,.2),(.377,.151,.184),(.54,.133,.146)]:box(0,0,y,z,.013,h,.013)
for s in [-1,1]:
 x=s*.108
 box(1,x,.382,.134,.123,.116,.034)
 box(0,x,.418,.153,.125,.012,.009)
 box(3,x,.393,.155,.071,.018,.006)
 for f in [-1,1]:
  pts=[(.31,.149,.103),(.38,.154,.11),(.47,.162,.108),(.54,.168,.09),(.581,.17,.056),(.593,.17,0)]
  for (y,x,z),(Y,X,Z) in zip(pts,pts[1:]):
   shape(0,s*(x+X)/2,(y+Y)/2,f*(z+Z)/2,.031,math.hypot(Y-y,Z-z)+.009,.016,.004,'X',f*math.atan2(Z-z,Y-y))
for y in [.432,.47]:box(3,0,y,-.146,.272,.015,.014)
box(2,0,.338,-.141,.239,.114,.026)
finish('CrewCoat')
for name,r,R,m in [('Thigh',.105,.084,2),('Calf',.085,.064,2),('Arm',.084,.067,1),('Cuff',.07,.046,1)]:
 begin()
 if name=='Thigh':
  for s in [1]:
   box(2,.098*s,.46,0,.031,.31,.125)
   box(0,.114*s,.36,0,.01,.04,.12)
 if name=='Arm':
  for y in [.35,.45]:loft(3,[(y,.08,.08,0),(y+.048,.079,.079,0)])
 if name in ['Cuff','Calf']:loft(0,[(.865,R*1.1,R*1.21,0),(1.02,R*1.06,R*1.16,0)])
 finish('Crew'+name)
begin()
loft(0,[(-.09,.074,.145,.058),(-.062,.081,.15,.059),(-.035,.079,.148,.058),(.004,.078,.126,.04),(.046,.075,.091,.006),(.078,.076,.085,0)])
loft(2,[(-.068,.082,.151,.059),(-.054,.082,.151,.059)])
for j in range(5):box(2,0,.01+j*.021,.16-j*.018 if j<4 else .084,.093,.012,.018)
finish('CrewBoot')
begin()
oval(0,0,-.045,0,.041,.072,.054)
for j in range(4):oval(0,-.01,-.103+.006*abs(j-2),.034-.023*j,.021,.036,.012)
oval(0,0,-.051,.052,.02,.041,.017)
loft(2,[(-.021,.049,.055,0),(.023,.048,.054,0)])
finish('CrewHand')
for i,o in enumerate(col.objects):o.location=(i*.65,0,0)
bpy.context.scene.collection.children.link(col)
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=folder+'/Crew.blend')
open(folder+'/Crew.bytes','wb').write(out)
# Bake original face paint and tileable workwear in sRGB.
import numpy as np,zlib
def png(name,p):
 def chunk(k,data):
  return struct.pack('>I',len(data))+k+data+struct.pack('>I',zlib.crc32(k+data))
 data=np.clip(p,0,255).astype('uint8')
 n=len(data)
 with open(root+'/Assets/Resources/Foundry/Crew'+name+'.png','wb') as f:
  f.write(b'\x89PNG\r\n\x1a\n'+chunk(b'IHDR',struct.pack('>IIBBBBB',n,n,8,2,0,0,0))+chunk(b'IDAT',zlib.compress(b''.join(b'\0'+r.tobytes() for r in data[::-1])))+chunk(b'IEND',b''))
rng=np.random.default_rng(147)
v,u=np.mgrid[0:512,0:512]/512
sin=lambda a:np.sin(2*np.pi*a)
cloud=sum(sin(i*u+j*v+rng.random())*rng.uniform(1,4) for i,j in [(2,3),(3,-2),(7,11),(13,-9),(32,17),(6,5),(4,-1)])
weave=sin(u*128)*sin(v*128)*14+sin((u+v)*72)*8+rng.normal(0,5,u.shape)
cloth=209+cloud+weave+9*sin(5*u+sin(v)*.4)+6*sin(7*v+sin(u)*.6)
for d in [u,v]:
 cloth-=37*np.exp(-((d-.5)/.009)**2)
 for x in [.485,.515]:cloth+=31*(abs(sin((u+v-d)*28))>.45)*np.exp(-((d-x)/.004)**2)
png('Twill',np.stack([cloth,cloth,cloth],2))
x=(u-.5)*.32;y=(v-.5)*.32;X=abs(x)
def spot(a,b,w,h):
 return np.exp(-((X-a)/w)**2-((y-b)/h)**2)
def paint(mask,c):
 global p
 a=np.clip(mask,0,1)[:,:,None]
 p=p*(1-a)+np.array(c)*a
for b in [0,1]:
 p=np.zeros((512,512,3))+([185,126,94] if b else [218,159,124])
 paint(.32*(X/.125)**2+[.3,.16][b]*spot(0,-.11,.097,.04),[72,50,46])
 paint(.38*spot(0,-.045,.019,.012),[192,70,62])
 paint(.44*spot(.048,.006,.036,.024)+.38*spot(.016,-.028,.009,.025),[89,41,37])
 paint(.38*spot(0,-.017,.008,.032)+.28*spot(.052,-.021,.026,.006),[255,219,171])
 paint(.72*spot(.012,-.052,.005,.003),[53,26,22])
 p+=rng.normal(0,2.3,u.shape)[:,:,None]
 for j in range(80):
  paint(.26*spot(rng.uniform(.009,.085),rng.normal(-.031,.008),rng.uniform(.0004,.0013),.00095),[104,53,32])
 # Focused brow and restrained, slightly asymmetric mouth.
 q=(X-.047)/.025
 h=np.maximum(0,1-q*q)
 brow=.0195+(.002 if b else .004)*q+.004*np.maximum(0,1-((X-.056)/.031)**2)+(.005 if b else .001)*(x>0)
 edge=np.clip(1-((X-.047)/.035)**8,0,1)
 paint(.33*edge*np.exp(-((y-brow+.004)/.009)**2),[69,36,26])
 paint(edge*np.exp(-((y-brow)/((.004 if b else .0049)-.0017*np.clip(q,-1,1)))**4),[48,30,24])
 lip=-.081-.002*(X/.036)**2+.0009*np.cos(x*163)+(.002 if b else .0007)*x/.036
 width=np.clip(1-(X/.036)**6,0,1)
 paint(.56*width*np.exp(-((y-lip)/.006)**2),[141,65,56])
 paint(width*np.exp(-((y-lip)/.00145)**2)+.51*spot(.033,-.082,.004,.0027),[68,34,28])
 paint(.27*spot(0,-.085,.02,.0017),[255,186,155])
 paint(.2*spot(0,-.095,.021,.004),[88,49,35])
 base=p.copy()
 for suffix,open_amount in [('Portrait',1),('Lid',.48),('Blink',0)]:
  p=base.copy()
  bottom=.0008+.002*q-.0056*h
  top=bottom+(.014 if b else .0125)*h*open_amount
  paint(.6*(abs(q)<1)*np.exp(-((y-top-.004)/.00145)**2),[99,56,42])
  paint(.38*(abs(q)<1)*np.exp(-((y-bottom+.001)/.0016)**2),[93,48,39])
  mask=np.clip(np.minimum(top-y,y-bottom)*1600,0,1)
  paint(mask,[216,204,185])
  r=np.hypot(X-.046,y-.001)
  paint(mask*(r<.0096),[37,23,20])
  paint(mask*(r<.008),[108,69,39] if b else [67,93,85])
  paint(mask*(r<.0051),[17,14,14])
  paint(mask*np.exp(-((y-top)/.0036)**2)*.64,[40,26,24])
  paint(mask*np.exp(-((x-np.sign(x)*.046+.0028)/.0017)**2-((y-.003)/.0016)**2),[255,245,229])
  paint((abs(q)<1.03)*np.exp(-((y-top)/.00165)**2),[38,23,18])
  png(suffix+str(b),p)