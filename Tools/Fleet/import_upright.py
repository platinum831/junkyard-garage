"""Run from the project root with Python and numpy.
Export Poly Molly air-compressor, Upright, HD, reel enabled, default scale.
Pass the downloaded GLB path as the first argument. Source assets remain local.
"""
from pathlib import Path
import sys
import json,struct,numpy as np
f=open(sys.argv[1],'rb');f.read(12);n=struct.unpack('<I',f.read(4))[0];f.read(4);g=json.loads(f.read(n));f.read(8);buf=f.read()
def arr(i):
 a=g['accessors'][i];b=g['bufferViews'][a['bufferView']]
 return np.frombuffer(buf,{5121:'u1',5123:'<u2',5125:'<u4',5126:'<f4'}[a['componentType']],a['count']*{'VEC4':4,'VEC3':3,'SCALAR':1}[a['type']],b.get('byteOffset',0)+a.get('byteOffset',0)).reshape(a['count'],-1)
data=bytearray()
for m in g['meshes']:
 for q in m['primitives']:
  a=q['attributes'];pos=arr(a['POSITION']);norm=arr(a['NORMAL'])
  col=arr(a['COLOR_0'])[:,:3]/255 if 'COLOR_0' in a else np.ones_like(pos)
  base=g['materials'][q['material']]['pbrMetallicRoughness'].get('baseColorFactor',[1]*4)
  rgb=(np.clip(col*np.array(base[:3]),0,1)**(1/2.2)*255).astype('u1')
  for i in arr(q['indices']).reshape(-1):data.extend(struct.pack('<ffffffBBB',*pos[i],*norm[i],*rgb[i]))
print(len(data)//81)
target=Path('Assets/Resources/LocalFleet/upright-compressor.bytes')
target.parent.mkdir(parents=True,exist_ok=True)
target.write_bytes(data)
