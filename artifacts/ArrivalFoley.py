import numpy as np,wave
r=np.random.default_rng(33)
sr=48000
t=np.arange(int(sr*1.12))/sr
y=np.zeros_like(t)
for k in range(4):
    u=t-k*.032
    p=np.clip(u/.84,0,1)
    env=np.sin(np.pi*p)**.65
    pulse=np.maximum(0,np.sin(2*np.pi*(18*u+24*u*u)+k))**4
    ch=r.normal(0,1,len(t))
    drag=np.diff(ch,prepend=0)*.12+.26*ch
    y+=env*(.34+pulse)*drag
    for f in [219,617,1443,2640]:
        freq=f*(1+k*.058+.22*np.sin(p*3.7)+.025*np.sin(131*t)+.012*np.sin(440*t+k))
        y+=np.sin(2*np.pi*np.cumsum(freq)/sr)*(.055+.11*pulse)*env
    for start in [.012,.13,.58,.76]:
        age=u-start
        y+=(age>0)*np.exp(-np.maximum(age,0)*45)*(.42*ch+.5*np.sin(2*np.pi*(340+k*51)*age))
def write(name,data):
    with wave.open('Assets/Festival/Resources/D9/'+name+'.wav','wb') as f:
        f.setparams((1,2,sr,0,'NONE','NONE'))
        f.writeframes((np.clip(data,-.97,.97)*32767).astype('<i2').tobytes())
def rough(n,w):
    x=np.convolve(r.normal(size=n),np.ones(w)/np.sqrt(w),mode='same')
    return x
def pulse(t,at,length):
    x=np.maximum(t-at,0)
    return np.exp(-x/length)*np.minimum(1,1100*x)
# Four claw tips, paint chips and a low, resonant sheet-metal scrape.
y*=.44
for k in range(3):
    age=t-.043*k
    f=122+k*48+17*np.sin(age*15)+4*rough(len(t),85)
    y+=np.sin(np.cumsum(f)*2*np.pi/sr)*.13*np.sin(np.pi*np.clip(age/.82,0,1))
y+=.18*rough(len(t),49)*np.sin(np.pi*np.clip(t/.88,0,1))
for i in range(55):
    at=r.uniform(.08,.94)
    y+=pulse(t,at,.013)*r.uniform(.035,.17)*(r.normal(size=len(t))+np.sin(t*r.uniform(4000,12500)))
for delay in [.042,.087,.14]:
    n=int(sr*delay)
    y[n:]+=.15*y[:-n]
write('CornerRake',np.tanh(y)*.87)
for k in range(2):
    y=np.zeros_like(t)
    for i,at in enumerate([.006,.068+.014*k,.141]):
        x=np.maximum(t-at,0)
        hz=49+6*k+23*i
        phase=2*np.pi*(hz*x+.82*(1-np.exp(-x*78)))
        y+=pulse(t,at,.165-i*.033)*(.94-.24*i)*(np.sin(phase)+.5*np.sin(phase*1.98)+.24*rough(len(t),56))
        y+=pulse(t,at,.038)*(.25*rough(len(t),7)+.14*r.normal(size=len(t)))
    for i in range(63):
        y+=pulse(t,r.uniform(.01,.35),.006)*rough(len(t),4)*r.uniform(.03,.14)
    write('SnowStamp'+str(k),np.tanh(y*1.05)*.94)
