from pathlib import Path
import json,struct,sys
d=Path.home()/'Downloads'
def read(p):
 b=p.read_bytes()
 assert b[:4]==b'glTF' and len(b)==struct.unpack_from('<I',b,8)[0]
 return json.loads(b[20:20+struct.unpack_from('<I',b,12)[0]])
p=Path(sys.argv[1]) if len(sys.argv)>1 else d/'jcb_backhoe_loader.glb'
j=read(p)
import numpy as np
b=p.read_bytes();offset=28+struct.unpack_from('<I',b,12)[0]
def arr(i):
 a=j['accessors'][i];v=j['bufferViews'][a['bufferView']]
 dt=np.dtype({5126:'<f4',5125:'<u4',5123:'<u2'}[a['componentType']])
 return np.ndarray((a['count'],{'VEC3':3,'VEC2':2,'SCALAR':1}[a['type']]),dt,b,offset+v.get('byteOffset',0)+a.get('byteOffset',0),strides=(v.get('byteStride',dt.itemsize*{'VEC3':3,'VEC2':2,'SCALAR':1}[a['type']]),dt.itemsize))
parts={}
def walk(i,t):
 n=j['nodes'][i]
 assert not any(k in n for k in ['translation','scale','rotation'])
 if 'matrix'in n:t=t@np.array(n['matrix']).reshape(4,4).T
 if 'mesh'in n:
  q=j['meshes'][n['mesh']]['primitives'][0];a=q['attributes']
  v=arr(a['POSITION'])@t[:3,:3].T+t[:3,3]
  parts[i]=(v,q['material'],t,q)
 for c in n.get('children',[]):walk(c,t)
walk(0,np.eye(4))
def wheel(i):return next((k for k,(l,h) in enumerate([(90,193),(317,420),(193,317),(564,713)]) if l<=i<h),-1)
for i,(v,m,t,q) in parts.items():v[:]=(v+[.000084,.033136,-.00992])*57

from PIL import Image
import io,gzip
assert len(parts)==420 and '2a61c987f8b048f592e084b4eefc1dd1' in j['asset']['extras']['source']
images={}
groups={}
for i,(v,m,t,q) in parts.items():
 w=wheel(i)
 a=q['attributes']
 mat=j['materials'][m]['pbrMetallicRoughness']
 c=np.array(mat.get('baseColorFactor',[1,1,1,1])[:3])
 rgb=np.broadcast_to(255*c**(1/2.2),v.shape)
 if 'baseColorTexture'in mat:
  idx=mat['baseColorTexture']['index']
  if idx not in images:
   view=j['bufferViews'][j['images'][j['textures'][idx]['source']]['bufferView']]
   o=offset+view.get('byteOffset',0)
   images[idx]=np.asarray(Image.open(io.BytesIO(b[o:o+view['byteLength']])).convert('RGB'))
  im=images[idx];u,y=((arr(a['TEXCOORD_0'])%1)*[im.shape[1],im.shape[0]]).astype(int).T
  rgb=im[y%im.shape[0],u%im.shape[1]].astype(float)*c**(1/2.2)
 n=arr(a['NORMAL'])@np.linalg.inv(t[:3,:3]);n/=np.maximum(1e-9,np.linalg.norm(n,axis=1)[:,None])
 f=arr(q['indices']).reshape(-1,3)
 if np.linalg.det(t[:3,:3])<0:f=f[:,::-1]
 x,y,z=v[f].mean(1).T
 tag=np.full(len(f),-1)
 if w>=0:
  tag[:]=w
  v-=np.array([(-1 if w%2==0 else 1)*(.956 if w<2 else .838),.517 if w<2 else .715,1.256 if w<2 else -1.314])
 elif i>=714:tag[:]=101 if i==758 else 100
 elif 536<=i<=563:
  if i in [538,539,540,541,546,547,548,549,550,551,555]:continue
  tag[:]=104 if i==558 else 103 if i>=552 and i<=554 else 102
 elif i in [41,42,88]:continue
 elif i==35:
  tag[:]=np.where(x<0,26,27)
 elif i in [461,506,510,512]:
  tag[(abs(x)>.62)&(z> -1.42)&(z<.1)&(y>1.1)&(y<3.06)]=np.where(x<0,22,23)[(abs(x)>.62)&(z> -1.42)&(z<.1)&(y>1.1)&(y<3.06)]
  tag[(z>.31)&(y>1.23)&(abs(x)<.61)]=16
 elif i in [68,74,78,79,82,84,518,526,528,531,533]:tag[:]=17
 elif i==504:tag[:]=16
 color=np.zeros((len(v),4),dtype='u1');color[:,:3]=np.clip(rgb,0,255);color[:,3]=111
 if i==35:color[:,3]=228
 if w>=0:
  color[(rgb[:,0]>105)&(rgb[:,1]>60),3]=3
 elif m in [28,35,37,38,43,52,54,57,58,60,13,34]:
  mask=(rgb[:,0]>110)&(rgb[:,0]>rgb[:,2]*1.45)&(rgb[:,1]>56)
  color[mask,3]=1
  if i in [461,506,510,512]:color[mask&(v[:,1]>3),3]=2
 for key in np.unique(tag):
  ids,tri=np.unique(f[tag==key].flatten(),return_inverse=True)
  groups.setdefault(int(key),[]).append((v[ids],n[ids],color[ids],tri))
out=Path('Assets/Resources/JcbLoader.bytes')
with out.open('wb') as stream,gzip.GzipFile(fileobj=stream,mode='wb',mtime=0) as file:
 file.write(struct.pack('<i',len(groups)))
 for key,chunks in sorted(groups.items()):
  count=sum(len(x[0]) for x in chunks)
  flat=[];start=0
  for pts,no,col,tri in chunks:
   flat.append(tri+start);start+=len(pts)
  faces=np.concatenate(flat)
  file.write(struct.pack('<iii',key,count,len(faces)))
  print(key,count,len(faces)//3)
  for pts,no,col,tri in chunks:
   file.write(np.hstack((np.hstack((pts,no)).astype('<f4').view('u1').reshape(-1,24),col)).tobytes())
  file.write(faces.astype('<i4').tobytes())
print(out.stat().st_size)
