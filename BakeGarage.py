from pathlib import Path
from PIL import Image
import io,struct,json,sys
source=Path(sys.argv[1])
dest=Path('Assets/Resources/LocalFleet')
dest.mkdir(parents=True,exist_ok=True)
for key in ["tool-board","tool-chest","garage-workbench","tyre-stack-rack","tyre-changer","oil-drum","air-compressor","parts-shelf","garage-bits-extinguisher"]:
 p=next(source.glob(key+'_*.glb'))

 b=p.read_bytes()
 assert b[:4]==b'glTF' and len(b)==struct.unpack_from('<I',b,8)[0]
 j=json.loads(b[20:20+struct.unpack_from('<I',b,12)[0]])
 base=28+struct.unpack_from('<I',b,12)[0]
 def data(i):
  a=j['accessors'][i]
  v=j['bufferViews'][a['bufferView']]
  fmt='<'+{'SCALAR':'1','VEC2':'2','VEC3':'3','VEC4':'4'}[a['type']]+{5123:'H',5121:'B',5125:'I',5126:'f'}[a['componentType']]
  start=base+v.get('byteOffset',0)+a.get('byteOffset',0)
  return [struct.unpack_from(fmt,b,start+k*v.get('byteStride',struct.calcsize(fmt))) for k in range(a['count'])]
 
 view=j['bufferViews'][j['images'][0]['bufferView']]
 o=base+view.get('byteOffset',0)
 im=Image.open(io.BytesIO(b[o:o+view['byteLength']])).convert('RGB')
 buf=bytearray()
 def visit(idx,parent):
  n=j['nodes'][idx]
  assert 'matrix' not in n and 'rotation' not in n and 'scale' not in n
  pos=[a+c for a,c in zip(n.get('translation',[0]*3),parent)]
  for child in n.get('children',[]):visit(child,pos)
  if 'mesh' not in n:return
  for q in j['meshes'][n['mesh']]['primitives']:
   a=q['attributes']
   pts=data(a['POSITION']);uv=data(a['TEXCOORD_0']);ns=data(a['NORMAL'])
   for i, in data(q['indices']):
    u,v=uv[i]
    rgb=im.getpixel((min(im.width-1,int(u*im.width)),min(im.height-1,int(v*im.height))))
    buf.extend(struct.pack('<6f3B',*(a+b for a,b in zip(pts[i],pos)),*ns[i],*rgb))
 for i in j['scenes'][0]['nodes']:visit(i,[0]*3)
 (dest/(key+'.bytes')).write_bytes(buf)
 print(key,len(buf))
