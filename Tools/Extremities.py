import os
folder=os.path.dirname(os.path.abspath(__file__))
with open(folder+'/Crew.py',encoding='utf-8-sig') as f:
 exec(f.read().split('for b in range(2):')[0])
col.name='Crew footwear and hands'
def finger(points,r):
 # Swept tapered rings with rounded fingertips.
 p=[Vector(v) for v in points]
 axis=(p[-1]-p[-2]).normalized()
 p.extend([p[-1]+axis*r*.55,p[-1]+axis*r*.84])
 prev=None
 for j,c in enumerate(p):
  d=(p[min(len(p)-1,j+1)]-p[max(0,j-1)]).normalized()
  if j==0:up=d.orthogonal().normalized()
  up=(up-d*d.dot(up)).normalized()
  across=d.cross(up)
  rad=r*(.28 if j==len(p)-1 else .65 if j==len(p)-2 else 1-.21*j/(len(p)-3))
  ring=[bm.verts.new(c+rad*(up*math.cos(i*math.tau/12)+across*math.sin(i*math.tau/12))) for i in range(12)]
  if prev:
   for i in range(12):bm.faces.new([prev[i-1],prev[i],ring[i],ring[i-1]])
  else:bm.faces.new(ring[::-1])
  prev=ring
 bm.faces.new(ring)
for press in [False,True]:
 begin()
 loft(0,[(-.108,.012,.033,0),(-.093,.018,.045,0),(-.066,.022,.046,0),(-.035,.025,.04,0),(-.008,.027,.033,0),(.038,.032,.035,0)])
 for i,L in enumerate([.082,.089,.082,.068]):
  z=.032-i*.021
  curl=.085 if press and i==0 else 1.06 if press else .235
  if press and i>0:
   finger([(0,-.083,z),(-.004,-.115,z),(-.023,-.128,z),(-.041,-.113,z),(-.039,-.092,z)],.011-i*.00042)
   continue
  finger([(0,-.088,z),(.002,-.091-L*.38,z*1.04),(-.029*curl,-.091-L*(.73-.17*curl),z*1.08),(-.054*curl,-.091-L*(1-.41*curl),z*1.12)],.0113-i*.00055)
 finger([(-.007,-.024,.017),(-.017,-.046,.038),(-.026,-.071,.052),(-.031,-.097,.05)],.016)
 finish('CrewTap' if press else 'CrewPalm')
begin()
oval(0,.046,0,-.016,.024,.058,.052)
oval(0,.046,0,-.07,.032,.039,.058)
for i in range(4):
 y=.034-i*.022
 finger([(.046,y,-.004),(.035,y,.028),(.009,y,.041),(-.018,y,.036),(-.034,y,.013),(-.034,y,-.008)],.012)
finger([(.043,.016,-.056),(.019,.026,-.04),(-.009,.032,-.035),(-.033,.03,-.016)],.016)
finish('CrewHold')
begin()
loft(0,[(-.09,.074,.145,.058),(-.062,.081,.15,.059),(-.035,.079,.148,.058),(.004,.078,.126,.04),(.046,.075,.091,.006),(.078,.076,.085,0)])
loft(2,[(-.068,.082,.151,.059),(-.054,.082,.151,.059)])
for j in range(5):box(2,0,.01+j*.021,.16-j*.018 if j<4 else .084,.093,.012,.018)
finish("CrewShoe")
begin()
loft(0,[(-.055,.055,.06,0),(-.025,.074,.078,0),(.022,.077,.082,0),(.082,.078,.085,0),(.119,.081,.088,0),(.13,.07,.075,0)])
loft(2,[(.091,.08,.088,0),(.099,.082,.09,0),(.113,.082,.09,0),(.118,.081,.089,0)])
for i in range(3):box(2,0,.052+i*.022,.085,.093,.008,.012)
finish('CrewCollar')
for i,o in enumerate(col.objects):o.location=(i*.46,0,0)
bpy.context.scene.collection.children.link(col)
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=folder+'/Extremities.blend')
open(folder+'/Extremities.bytes','wb').write(out)