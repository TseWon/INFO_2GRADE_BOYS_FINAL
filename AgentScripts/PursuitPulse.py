import math,random,wave,array
from math import sin, exp,pi
rng=random.Random(711)
sr=24000
step=sr*60//160//4
size=step*16*16
buf=[0.0]*size
def note(k,d,midi,g,kind):
 f=440*2**((midi-69)/12)
 for i in range(int(d*step)):
  t=i/sr;p=2*pi*f*t
  if kind==0:v=sin(300*t+16*(1-exp(-44*t)))*exp(-11*t)
  elif kind==1:v=(rng.uniform(-1,1)+.35*sin(1100*t))*exp(-35*t)
  elif kind==2:v=(sin(p)+.3*sin(2*p)+.19*sin(3*p))*exp(-5*t)
  elif kind==3:v=(sin(p)+.55*sin(p*1.006)+.31*sin(2*p)+.22*sin(3*p+.25*sin(36*t)))*exp(-9*t)
  else:v=(sin(p)+.65*sin(1.008*p)+.21*sin(p*2.03))*sin(pi*i/(d*step))
  buf[(k*step+i)%size]+=g*v*min(1,t*260,(d*step-i)/320)
for bar in range(16):
 k=bar*16;r=[38,38,39,33,38,41,39,37][bar%8]
 for beat in [0,3,6,10,12]+([14,15] if bar%4==3 else []):note(k+beat,3,0,.49 if beat%4==0 else .31,0)
 for beat in [4,12]:note(k+beat,2,0,.28,1)
 for beat in range(1,16,2):note(k+beat,1,0,.075,1)
 for beat in [0,6,10]:note(k+beat,5,r,.28,2)
 for j,n in enumerate([0,12,7,1,0,7,13,7]):note(k+j*2,2.4,r+12+n,.135 if j%3 else .2,3)
 if bar%2==0:
  for n in (24,31,37):note(k,32,r+n,.054,4)
 if bar%4==3:
  for j in range(8):note(k+8+j,1.2,0,.02*j,1)
out=array.array('h',(int(26500*math.tanh(v+.16*buf[i-3*step])) for i,v in enumerate(buf)))
with wave.open('Assets/Resources/PursuitPulse.wav','wb') as w:
 w.setparams((1,2,sr,0,'NONE',''));w.writeframes(out.tobytes())
