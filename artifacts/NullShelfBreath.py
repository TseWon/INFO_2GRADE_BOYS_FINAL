import numpy as np,wave
r=32000
rng=np.random.default_rng(718)
pi=np.pi
track=np.zeros(int(r*11.65))
def add(at,a):
    i=round(at*r);track[i:i+len(a)]+=a
def noise(t,peaks):
    f=np.fft.rfftfreq(len(t),1/r)
    shape=sum(g*np.exp(-.5*((f-c)/w)**2) for c,w,g in peaks)
    a=np.fft.irfft(np.fft.rfft(rng.normal(size=len(t)))*shape,n=len(t))
    return a/a.std()
def drift(t,s):
    return np.interp(t,np.arange(0,t[-1]+s,s),rng.normal(size=len(np.arange(0,t[-1]+s,s))))
def breath(at,d,level,inhale,voice,base):
    t=np.arange(int(r*d))/r;x=t/d
    e=np.sin(pi*x)**(.77 if inhale else .56)*(1+.18*drift(t,.09)+.08*drift(t,.023))
    e*=.46+x if inhale else 1.35-x
    air=noise(t,[(430,150,.42),(1010,240,.55),(2050,650,.16),(3900,970,.053)] if inhale else [(260,100,.62),(610,180,.45),(1260,390,.22),(3020,800,.052)])
    f=base*(1+.048*drift(t,.028)+.054*drift(t,.14)+.04*np.sin(t*29)+(.23*x if inhale else -.24*x))
    ph=2*pi*np.cumsum(f)/r
    fold=np.sin(ph)+.61*np.sin(2*ph+.46)+.39*np.sin(3*ph+1.6)+.21*np.sin(4*ph+.6)
    fold*=1+.39*np.sin(.5*ph)+.25*drift(t,.038)
    rasp=noise(t,[(240,100,.7),(470,146,.45),(860,170,.26)])
    grit=(.32+.68*((1+np.sin(ph))*.5)**4)
    growl=.67*fold+.78*rasp*grit
    add(at,level*e*( .39*air*(1+.2*np.sin(ph))+voice*growl*(.72+.28*np.sin(pi*x))))
def wet(at,amp):
    for offset,length,bottom,peak,v in [(0,.095,330,840,.41),(.055,.175,95,130,1),(.192,.135,137,183,.76),(.293,.065,540,920,.12)]:
        t=np.arange(int(length*r))/r;x=t/length
        freq=bottom+(peak-bottom)*np.exp(-((x-.32)/.23)**2)+drift(t,.006)*9
        ph=2*pi*np.cumsum(freq)/r
        tone=np.sin(ph)+.34*np.sin(2.04*ph)+.17*np.sin(3*ph)
        add(at+offset,amp*v*np.sin(pi*x)**1.4*(.29*tone+noise(t,[(190,72,1),(590,168,.51),(1430,420,.23)])*.59))
    for i in range(17):
        t=np.arange(800)/r;f=rng.uniform(1150,3700)
        add(at+rng.choice([.003,.192,.283])+rng.normal(0,.014),amp*rng.uniform(.11,.41)*np.exp(-t*rng.uniform(150,490))*np.sin(2*pi*f*t*(1+6*t)))
for v in [
(.06,.53,.52,1,.17,85),(.76,1.04,.55,0,.66,79),(1.99,.36,.45,1,.24,75),
(2.43,.51,.43,1,.12,82),(3.03,1.41,.71,0,.95,76),
(4.56,.37,.43,1,.33,87),(5.56,.28,.47,1,.35,78),(5.94,1.53,.71,0,1.07,71),
(7.64,.68,.57,1,.22,83),(8.53,.86,.51,0,.64,75),(9.57,.34,.38,1,.26,83),(10.05,1.23,.41,0,.54,82)]:
    breath(*v)
wet(5.00,.48)
wet(8.31,.08)
t=np.arange(len(track))/r
ph=np.cumsum(2*pi*58*(1+.12*drift(t,.1)+.09*drift(t,.012))/r)
track+=(np.sin(ph)+.52*np.sin(2*ph+.4)+.26*np.sin(4*ph+1.7))*(.028+.036*np.exp(-((t-5.6)/2)**2))*np.sin(pi*t/11.65)**.5
track+=.045*noise(t,[(135,60,1),(380,120,.27)])*np.sin(pi*t/11.65)
track=np.tanh(track*.86)*.79
with wave.open('artifacts/NullShelfBreath.wav','wb') as w:
    w.setparams((1,2,r,0,'NONE','NONE'));w.writeframes((track*32767).astype('<i2').tobytes())
print(track.max(),np.std(track))
