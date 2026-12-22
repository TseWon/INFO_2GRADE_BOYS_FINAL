from pathlib import Path
import struct,json,io
from PIL import Image, ImageOps
folder=Path('Assets/Festival/DepotModels')
folder.mkdir(exist_ok=True)
for f in Path('artifacts/DepotProps').glob('*.glb'):
 if (folder/(f.stem+'_Metal.png')).exists():continue
 b=f.read_bytes()
 n=struct.unpack_from('<I',b,12)[0]
 j=json.loads(b[20:20+n])
 def read(i,size):
  v=j['bufferViews'][j['images'][j['textures'][i]['source']]['bufferView']]
  pos=28+n+v.get('byteOffset',0)
  return Image.open(io.BytesIO(b[pos:pos+v['byteLength']])).convert('RGB').resize((size,size),Image.Resampling.LANCZOS)
 m=j['materials'][0];p=m['pbrMetallicRoughness']
 read(p['baseColorTexture']['index'],2048).save(folder/(f.stem+'_Base.jpg'),quality=94,subsampling=0)
 read(m['normalTexture']['index'],1024).save(folder/(f.stem+'_Normal.jpg'),quality=97,subsampling=0)
 _,g,h=read(p['metallicRoughnessTexture']['index'],1024).split()
 Image.merge('RGBA',(h,h,h,ImageOps.invert(g))).save(folder/(f.stem+'_Metal.png'))
 print(f.stem)
