import os
folder=os.path.dirname(os.path.abspath(__file__))
with open(os.path.join(folder,'BuildLockworks.py'),encoding='utf-8-sig') as f:
 exec(f.read().split('begin()\nfor i in range(-6,7):')[0])
col.name='Relay service cabinet'
def box(i,x,y,z,w,h,d,r=.007):shape(i,x,y,z,w,h,d,min(r,min(w,h,d)*.4))
begin()
# Coordinates relative to the midpoint of the operator panel, positive Z towards the room.
box(0,0,.323,.137,2.30,.61,.422,.021)
box(1,0,.057,.14,2.36,.112,.46,.016)
box(0,0,.656,.16,2.37,.119,.481,.017)
box(2,0,.689,.401,2.27,.009,.01)
box(1,0,1.29,.151,2.287,1.196,.172,.03)
for side in [-1,1]:
 x=side*.55
 box(0,x,1.277,.243,1.039,1.062,.026,.012)
 box(1,x,1.277,.261,.998,1.022,.025,.012)
 for y in [.84,1.714]:
  for sign in [-1,1]:disc(2,x+.43*sign,y,.277,.022,.014)
 for i in range(7):
  y=1.08+i*.063
  box(0,x,y,.277,.666,.031,.012)
  shape(1,x,y+.013,.287,.678,.015,.03,.004,'X',.27)
 for y in [1,1.53]:box(2,side*1.067,y,.244,.032,.124,.038)
 box(1,x,.343,.349,1.055,.367,.023,.008)
 box(0,x,.344,.361,.349,.096,.014)
 box(2,x,.349,.374,.233,.019,.019)
 for z in [-.053,.30]:box(0,side*1.034,.03,z,.205,.06,.119)
for j in range(4):disc(2,(-1.5+j)*.061,1.624,.277,.019,.014)
finish('ConsoleBack')
begin()
# Right hand, shaft centred at x=z=0. Mirror for opposite side.
box(0,.041,0,-.012,.046,.107,.082,.019)
box(1,.044,.002,-.052,.067,.095,.058,.018)
box(0,.041,0,-.088,.092,.098,.04,.013)
box(2,.041,0,-.074,.094,.1,.009,.003)
for j in range(4):
 y=.04-j*.025
 box(1,.022,y,.032,.061,.024,.027,.011)
 box(0,-.013,y,.03,.031,.023,.024,.009)
 box(1,-.032,y,.012,.023,.023,.045,.01)
shape(1,-.008,.024,-.036,.077,.029,.027,.011,'Z',-.35)
finish('Grip')
for i,o in enumerate(col.objects):o.location=(i*1.6,0,0)
bpy.context.scene.collection.children.link(col)
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=folder+'/ClimbAndConsole.blend')
open(folder+'/ClimbAndConsole.bytes','wb').write(out)
