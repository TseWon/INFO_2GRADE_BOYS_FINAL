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
y=np.tanh(.81*y)*.87
with wave.open('Assets/Festival/Resources/D9/CornerClaw.wav','wb') as f:
    f.setparams((1,2,sr,0,'NONE','NONE'));f.writeframes((y*32767).astype('<i2').tobytes())
