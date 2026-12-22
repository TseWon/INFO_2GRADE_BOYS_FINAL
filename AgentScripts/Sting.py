import wave,array,math,random
r=random.Random(138)
a=array.array('h')
for i in range(33600):
 t=i/24000
 p=2*math.pi*(71*t+13*(1-math.exp(-9*t))+6*t*t)
 v=.32*math.sin(p)+.23*math.sin(3*p)+.16*math.sin(7.03*p)+.14*math.sin(15*p)+(.21+.53*math.exp(-t*20))*r.uniform(-1,1)
 a.append(int(28500*math.tanh(v*1.35)*min(1,t*240,(1.4-t)*3)*math.exp(-t*1.3)))
with wave.open('Assets/Resources/FinalSting.wav','wb') as w:
 w.setparams((1,2,24000,0,'NONE',''));w.writeframes(a.tobytes())
