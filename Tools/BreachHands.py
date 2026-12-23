import os
folder=os.path.dirname(os.path.abspath(__file__))
with open(folder+'/Crew.py',encoding='utf-8-sig') as f:
 exec(f.read().split('for b in range(2):')[0])
col.name='Breach | articulated gloves'
for name,c in [('Brass',(.4,.29,.16)),('Rubber',(.07,.07,.07)),('Hide',(.06,.048,.042)),('Canvas',(.14,.14,.14)),('Stitch',(.34,.18,.10))]:
 m=bpy.data.materials.new(name);m.diffuse_color=(*c,1);mats.append(m)
# Local +Y points up the glove, fingers bend towards the negative X side.
begin()
loft(8,[(-.033,.042,.042,0),(.014,.051,.045,0),(.052,.068,.042,0),(.1,.072,.036,0),(.132,.062,.026,0)])
loft(10,[(-.023,.053,.05,0),(.012,.057,.051,0)])
for y in [-.02,.007]:loft(8,[(y,.057,.053,0),(y+.005,.058,.054,0)])
oval(8,-.031,.054,-.024,.04,.057,.027)
box(9,0,.061,.039,.078,.077,.009)
for i in range(4):
 x=(i-1.5)*.032
 oval(8,x,.109,.022,.017,.027,.016)
 for j in range(4):box(10,x,.036+j*.012,-.043,.003,.006,.003)
for x in [-.03,0,.03]:disc(2,x,-.006,-.046,.009,.006)
finish('BreachPalm')
for end in [False,True]:
 begin()
 loft(8,[(-.013,.01,.011,0),(-.006,.017,.017,0),(.008,.018,.018,0),(.029,.016,.016,0),(.041,.015,.016,0),(.048,.011,.011,0),(.051,.004,.005,0)],n=14)
 for y in [.009,.014]:loft(10,[(y,.0182,.0184,0),(y+.002,.018,.018,0)],n=14)
 if end:oval(9,0,.03,.013,.012,.014,.004)
 finish('BreachTip' if end else 'BreachKnuckle')
begin()
loft(9,[(t,r,r,0) for t,r in [(-.15,.04),(-.08,.084),(0,.105),(.18,.102),(.39,.093),(.43,.099),(.51,.088),(.56,.093),(.74,.078),(.79,.082),(.87,.072),(.96,.073),(1,.057)]])
loft(8,[(.87,.079,.079,0),(1,.067,.067,0)])
loft(10,[(.923,.076,.076,0),(.949,.075,.075,0)])
finish('BreachSleeve')
for i,o in enumerate(col.objects):o.location=(i*.36,0,0)
bpy.context.scene.collection.children.link(col)
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=folder+'/BreachHands.blend')
open(root+'/Assets/Resources/Foundry/BreachHands.bytes','wb').write(out)