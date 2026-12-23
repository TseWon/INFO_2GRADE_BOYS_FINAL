import numpy as np,wave
r=np.random.default_rng(619)
s=48000
y=np.zeros(s*3)
def add(start,duration,amp,hz,decay,noise=False):
    i=int(start*s)
    t=np.arange(min(len(y)-i,int(duration*s)))/s
    if noise:
        x=r.normal(size=len(t))
        x=.6*x+.4*np.diff(x,prepend=0)
    else:
        x=np.sin(6.283185*hz*t)+.36*np.sin(6.283185*hz*1.494*t)
    y[i:i+len(t)]+=amp*x*np.exp(-t/decay)*np.minimum(1,t*3000)
for a in [0,.017,.047,.095,.153]:
    add(a,.32,.58,0,.036,True)
    add(a,.25,.65,r.uniform(92,245),.051)
for i in range(225):
    a=r.exponential(.128) if i<130 else r.uniform(.34,2.48)
    gain=r.uniform(.035,.26)*np.exp(-a*.86)
    hz=r.uniform(1300,8900)
    add(a,.42,gain,hz,r.uniform(.02,.095))
    add(a,.028,gain,0,.005,True)
    if i%4==0:add(a+.056,.29,gain*.52,hz,.032)
y=np.tanh(y*.69)*.9
with wave.open('Assets/Festival/Resources/D9/DomeFracture.wav','wb') as f:
    f.setparams((1,2,s,0,'NONE','NONE'));f.writeframes((y*32767).astype('<i2').tobytes())
