from pathlib import Path
import json,struct,zipfile
d=Path.home()/'Downloads'
def read(p):
 b=p.read_bytes()
 assert b[:4]==b'glTF' and len(b)==struct.unpack_from('<I',b,8)[0]
 return json.loads(b[20:20+struct.unpack_from('<I',b,12)[0]])
import sys,math
# Run from project root with the downloaded HD GLB as argument.
p=Path(sys.argv[1])
j=read(p)
b=p.read_bytes()
base=28+struct.unpack_from('<I',b,12)[0]
def data(i):
 a=j['accessors'][i]
 v=j['bufferViews'][a['bufferView']]
 fmt='<'+{'SCALAR':'1','VEC3':'3','VEC4':'4'}[a['type']]+{5123:'H',5121:'B',5125:'I',5126:'f'}[a['componentType']]
 start=base+v.get('byteOffset',0)+a.get('byteOffset',0)
 return [struct.unpack_from(fmt,b,start+k*v.get('byteStride',struct.calcsize(fmt))) for k in range(a['count'])]
recipe=j['nodes'][0]['extras']['polymolly']['recipe']
out=Path('Assets/Resources/LocalFleet')/(recipe+'.bytes')
out.parent.mkdir(exist_ok=True,parents=True)
buf=bytearray()
for n in j['nodes']:
 if 'mesh' not in n:continue
 assert 'rotation' not in n and 'scale' not in n and 'matrix' not in n
 for q in j['meshes'][n['mesh']]['primitives']:
  m=j['materials'][q['material']]
  rgb=[round(255*c**(1/2.2)) for c in m['pbrMetallicRoughness']['baseColorFactor'][:3]]
  a=q['attributes']
  pos=data(a['POSITION'])
  norm=data(a['NORMAL'])
  ids=data(q['indices'])
  for label in (n['name'],m['name'][3:]):
   buf+=bytes([len(label)])+label.encode()
  buf+=struct.pack('<3Bii',*rgb,len(pos),len(ids))
  for v,no in zip(pos,norm):
   buf+=struct.pack('<6f',*(x+y for x,y in zip(v,n.get('translation',(0,0,0)))),*no)
  for i, in ids:buf+=struct.pack('<i',i)
out.write_bytes(buf)
print(out,len(buf))
