from pathlib import Path
from PIL import Image, ImageDraw, ImageFont
import numpy as np
rng=np.random.default_rng(122)
for name,num,title,subtitle in [('BayInbound','04','STORAGE','RECEIVING   /   PALLET AISLE'),('BayDispatch','05','DISPATCH','OUTBOUND   /   KEEP CLEAR')]:
 ink=(25,30,31);amber=(221,154,51)
 im=Image.new('RGB',(1200,240),ink);d=ImageDraw.Draw(im)
 d.rectangle((0,0,248,240),fill=amber)
 def label(x,y,text,size,color):
  d.text((x,y),text,font=ImageFont.truetype('C:/Windows/Fonts/arialbd.ttf',size),fill=color,anchor='lm')
 label(30,110,num,166,ink);label(286,83,title,115,(234,225,202));label(292,183,subtitle,38,amber)
 for x in (14,1184):
  for y in (14,226):d.ellipse((x-6,y-6,x+6,y+6),fill=(100,95,83))
 for x in (996,1063):
  d.polygon([(x,61),(x+36,61),(x+88,120),(x+36,179),(x,179),(x+51,120)],fill=amber)
 a=np.array(im).astype(float)+rng.normal(0,9,(240,1200,1))
 Image.fromarray(np.clip(a,0,255).astype('uint8')).save('Assets/Festival/Resources/D9/'+name+'.png')
p=Path('Assets/Scripts(Solo)/HollowCreekCampaign.Escape.cs')
s=p.read_text('utf8')
assert s.count('void DressStorage()')==1 and 'BayInbound' not in s
i=s.index('                Place(left ? "FilterSkid"')
j=s.index('                for (int row',i)
s=s[:i]+"""                // Inbound pallet bays face the centre aisle. Keep the cross aisle at 152 free.
                Place("CargoRack", X(left ? 5.05f : 3.15f), 141.5f, 4.65f, 3.8f, 1.65f, side * 90);
                if (left)
                {
                    Place("LiftTruck", X(2.96f), 141.45f, 1.57f, 2.65f, 3.75f, -6);
                    Place("PalletPile", X(7.4f), 142.92f, 1.8f, 1.38f, 1.56f, 5);
                    Place("DrumCradle", X(7.5f), 140.2f, 2, 1.65f, 2, -4);
                }
                else
                {
                    Place("TimberFreight", X(5.46f), 140, 2.3f, 1.72f, 1.8f, 2);
                    Place("PalletPile", X(5.48f), 142.38f, 1.94f, 1.62f, 1.7f, -8);
                    Place("CargoRack", X(8.45f), 141.5f, 4.6f, 3.74f, 1.62f, 90);
                }
"""+s[j:]
i=s.index('                Place(left ? "WireCart" : "FilterSkid"')
j=s.index('                Place("SpillKit"',i)
s=s[:i]+"""                Place("CargoRack", X(5), 154.63f, 5.4f, 3.82f, 1.82f, 180);
                Place(left ? "PalletPile" : "TimberFreight", X(8.65f), 154.58f, 1.53f, 1.6f, 1.85f, 178);
                Place("TimberFreight", X(5.45f), 156.79f, 2.56f, 1.65f, 1.78f, 180);
                Place("TimberFreight", X(5.45f), 156.79f, 2.19f, 1.38f, 1.56f, 175, 1.65f);
"""+s[j:]
i=s.index('            var bins = new[]')
s=s[:i]+"""            // Suspended picking aisle markers, load beams and painted forklift lanes.
            var ochre = new Color(.82f,.52f,.095f);
            var iron = new Color(.15f,.20f,.22f);
            var beam = new Color(.69f,.245f,.068f);
            void Marker(string key, float depth)
            {
                foreach (int sign in new[] { -1, 1 })
                    Box("Hanger", new Vector3(64+sign*1.21f,4,-depth), new Vector3(.045f,.56f,.045f), iron, false);
                Box("Bay sign", new Vector3(64,3.46f,-depth), new Vector3(3.24f,.68f,.09f), iron, false);
                var face = GameObject.CreatePrimitive(PrimitiveType.Quad);
                face.name = key;
                face.transform.SetParent(escape,false);
                face.transform.localPosition = new Vector3(64,3.46f,.05f-depth);
                face.transform.localRotation = Quaternion.Euler(0,180,0);
                face.transform.localScale = new Vector3(3.2f,.64f,1);
                face.GetComponent<Collider>().enabled = false;
                var paint = new Material(Finish(iron));
                paint.mainTexture = Resources.Load<Texture2D>("D9/" + key);
                paint.color = Color.white;
                paint.EnableKeyword("_EMISSION");
                paint.SetTexture("_EmissionMap",paint.mainTexture);
                paint.SetColor("_EmissionColor",Color.white*.42f);
                face.GetComponent<Renderer>().sharedMaterial = paint;
                face.AddComponent<PropMaterialLifetime>().owned = paint;
            }
            Marker("BayInbound",144);
            Marker("BayDispatch",156);
            Beacon(new Vector3(64,3.25f,-141),new Color(1,.76f,.45f),7);
            Beacon(new Vector3(64,3.15f,-153),new Color(.82f,.74f,.6f),6);
            foreach (int side in new[] {-1,1})
            {
                float edge = 64 + side*1.62f;
                Box("Traffic line",new Vector3(edge,.009f,-144.75f),new Vector3(.09f,.008f,11.5f),ochre,false);
                Box("Exit line",new Vector3(edge,.009f,-155.38f),new Vector3(.09f,.008f,4.22f),ochre,false);
                foreach (float depth in new[]{150.55f,153.2f})
                    Box("Loading boundary",new Vector3(64+side*4.62f,.009f,-depth),new Vector3(6,.008f,.085f),ochre,false);
                foreach (float height in new[]{.2f,1,2.2f,3.2f})
                    Box("Load beam",new Vector3(64+side*5,height,-144.48f),new Vector3(5.7f,.13f,.09f),beam,false);
                foreach (float depth in new[]{144.54f,146.8f})
                    Box("Rack post",new Vector3(64+side*2.15f,1.9f,-depth),new Vector3(.125f,3.8f,.14f),iron,false);
                foreach (float depth in new[]{144.54f,150.4f})
                    Box("Fork guard",new Vector3(64+side*2.15f,.29f,-depth),new Vector3(.32f,.58f,.28f),ochre,true);
            }

"""+s[i:]
p.write_bytes(s.encode('utf8'))
