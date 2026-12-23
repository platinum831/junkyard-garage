import json,struct,io
from pathlib import Path
def read(name):
 b=Path('OnlineFleet/'+name+'.glb').read_bytes()
 n=struct.unpack_from('<I',b,12)[0]
 return json.loads(b[20:20+n]),b[28+n:]
import numpy as np,collections
from PIL import Image
def decode(name):
 g,b=read(name)
 def view(i):
  q=g['bufferViews'][i];st=q.get('byteOffset',0)
  return b[st:st+q['byteLength']]
 tex=np.array(Image.open(io.BytesIO(view(g['images'][0]['bufferView']))).convert('RGB'))
 def acc(i):
  a=g['accessors'][i];n={'SCALAR':1,'VEC3':3,'VEC2':2}[a['type']]
  return np.frombuffer(view(a['bufferView']),dtype={5126:'<f4',5125:'<u4',5123:'<u2',5121:'u1'}[a['componentType']],offset=a.get('byteOffset',0),count=n*a['count']).reshape(-1,n)
 parts={};nodes={}
 def node(j,t):
  o=g['nodes'][j];key=o['name']
  t=t+np.array(o.get('translation',[0.,0.,0.]))
  assert not ('matrix' in o or 'rotation' in o or 'scale' in o),key
  nodes[key]=t
  if 'mesh' in o and not key.startswith(('col_','socket_')):
   for m in g['meshes'][o['mesh']]['primitives']:
    if m['mode']!=4:continue
    idx=acc(m['indices']).reshape(-1,3)
    pt=acc(m['attributes']['POSITION'])[idx]+t
    uv=acc(m['attributes']['TEXCOORD_0'])[idx[:,0]]
    pix=np.clip((uv*tex.shape[1::-1]).astype(int),0,np.array(tex.shape[1::-1])-1)
    color=tex[pix[:,1],pix[:,0]].astype('int64')@[65536,256,1]
    if key in parts:
     pt=np.concatenate([parts[key][0],pt]);color=np.concatenate([parts[key][1],color])
    parts[key]=pt,color
  for k in o.get('children',[]):node(k,t)
 node(0,np.zeros(3))
 return g['nodes'][0]['extras']['polymolly']['params'],parts,nodes

import re,sys
def prepare(idx,name,heavy,site=False):
 opts,parts,nodes=decode(('variant-'+str(idx)) if idx in variants else name)
 bike=53<=idx<=60
 L,W,A,R=(1.05,.31,.725,.31) if bike else (3.3,1.175,2,.48) if heavy else (2.05,.89,1.225,.35)
 wheels=[v for k,(v,c) in parts.items() if k.startswith('wheel') and 'spare' not in k]
 lo=np.array([v.min((0,1)) for v in wheels]); hi=np.array([v.max((0,1)) for v in wheels])
 hubs=(lo+hi)*.5;radius=np.median((hi-lo)[:,1])*.5
 front=max(hubs[:,2]);rear=min(hubs[:,2])
 assert front-rear>.4,(name,hubs)
 allpts=np.vstack([a.reshape(-1,3) for n,(a,c) in parts.items() if n not in ['load','legs','awning']])
 xscale=(1 if bike else W/np.max(hi[:,0]))
 yscale=R/max(.1,radius)
 yscale=np.clip(yscale,xscale*.76,xscale*1.18)
 def fit(p):
  p=p.copy()
  p[...,0]*=-xscale
  p[...,1]=p[...,1]*yscale+(R-np.median(hubs[:,1])*yscale)
  p[...,2]=np.interp(p[...,2],[allpts[:,2].min(),rear,front,allpts[:,2].max()],[-L,-A,A,L])
  return p
 def color(k,fallback):
  v=opts.get(k,fallback)
  if not isinstance(v,str) or not v.startswith('#'):v=fallback
  return np.array(list(bytes.fromhex(v[1:])),dtype=float)
 paint=color('paint',opts.get('trim','#c8372d'))
 if name=='taxi-cab':paint=np.array([230,184,37])
 glass=color('glass','#56717a')
 def identify(v,c,k):
  rgb=np.column_stack((c>>16,c>>8&255,c&255))
  def similar(t,tol):
   return np.linalg.norm(rgb-t,axis=1)<tol
  painted=similar(paint,35)
  windows=similar(glass,20)|similar([102,124,139],9)|similar([114,132,146],6)|similar([87,112,122],7)
  if k in ['cabin','canopy','glass','cab','screen','windscreen','windows'] or 'door' in k:
   windows|=(rgb[:,2]>rgb[:,0]+9)&(rgb[:,2]<207)&(rgb[:,0]>=75)&(rgb[:,2]<rgb[:,0]+54)&~painted
  if k=='glass' or (k=='cabin' and len(c)<=36): windows[:]=True
  if k in ['door_l','door_r'] and name=='touring-car':windows[:]=True
  if name=='station-wagon' and k in ('body','tailgate'):windows|=similar([103,121,132],10)
  return painted,windows
 data=[]
 for k,(v,c) in parts.items():
  if not bike and k in ['seat','dash','driver']:continue
  if k.startswith('wheel') or k in ['seats','interior','steering','load','driver','rider','front_stand','stand','awning','legs','spare_tyre']:continue
  if idx==14 and k in ['bed','rams']:continue
  if site and k in ['bed','tailgate','ram']:continue
  if idx in [48,50,51,66,67,69] and k in ['bed','tailgate','cargo','logs','load','box','tree','crane','boom','tow','winch','hook','ramp','deck','sides','rack','stakes','flatbed','benches','tilt','stowage','tank','scissor','platform','reel','hose','turntable','lift','outriggers','body']:continue
  v=fit(v[:,[0,2,1]])
  m,w=identify(v,c,k)
  if np.any(w) and not bike and k not in ['canopy','screen','glass','cabin','cab','body','windscreen','windows','roof','door_l','door_r','tailgate'] and 'door' not in k:w[:]=False
  data.append((k,v,c,m,w))
 panes=[v[w].reshape(-1,3) for k,v,c,m,w in data if w.any() and k in ['cab','cabin','body','glass','windscreen','screen','door_l','door_r','door_fl','door_fr','door_left','door_right']]
 if panes and not bike:
  pts=np.vstack(panes);pts=pts[pts[:,1]>R*1.6]
  if len(pts):
   zmin,belt,zmax,top=np.percentile(pts[:,2],2),np.percentile(pts[:,1],7),np.percentile(pts[:,2],98),np.percentile(pts[:,1],97)
  else:panes=[]
 if not panes or bike: zmin,belt,zmax,top=-.81,1.45 if heavy else .96,1.56 if heavy else .76,2.4 if heavy else 1.48
 belt=np.clip(belt,R*2.12,R*3.65);top=np.clip(top,belt+.36,belt+1.38)
 F=min(L-.42,max(.21,zmax)); B=max(-L+.1,min(zmin,F-1.05))
 if heavy:B=max(B,F-2.15)
 if F-B>2.72:B=F-2.72
 if name=='city-hatchback':F=1.07;B=-1.62;belt=.91;top=1.48
 if name=='dune-buggy':B=-.89;F=.66
 if name=='classic-racer':B=-.85;F=.42
 if name=='utility-jeep':B=-1.23;F=.49
 floor=R*.68
 # Partition by authored object first, then by physical surface for fused cab panels.
 groups={};bodyCount=0
 for k,v,c,painted,windows in data:
  x,y,z=v.mean(1).T
  normal=np.cross(v[:,1]-v[:,0],v[:,2]-v[:,0]);norm=np.linalg.norm(normal,axis=1)
  ax=np.argmax(abs(normal),axis=1)
  side=(x>0).astype(int)
  part=np.full(len(v),-1);zone=np.full(len(v),-1)
  raw=c.copy()
  if bike:
   if k in ['seat','saddle','seat_lid','seats','seatpad','driver_seat','bench']:part[:]=24
   if k in ['body','frame','fairing']:
    if 'seat' not in parts and 'seat_lid' not in parts:part[(z<-.04)&(z>-.75)&(y>.59)&~painted]=24
    if 'engine' not in parts:part[(abs(z+.16)<.35)&(y<.52)&(y>.18)]=17
   if k in ['engine','motor','motor_block','block']:part[:]=17
   if k in ['pipe','exhaust','muffler','exhausts']:raw[:]=-5
   if k in ['tank','fairing','panels','mudguards','fenders','body','tail']:painted|=(c>>16>90)&(c>>16>(c&255)*1.3)
   raw[painted]=-1;raw[windows]=-3
  else:
   zone[painted]=np.where(z[painted]>0,5,3)+side[painted]
   # Keep the service openings clear when a model includes opaque window liners.
   if k in ['cabin','cab','body','glass','windscreen','windows','screen','tailgate','canopy'] or 'door' in k:
    windows &= y>belt-.21
   else:windows[:]=False
   pane=windows&(abs(normal[:,2])>abs(normal[:,0]))
   part[pane]=np.where(z[pane]>(F+B)*.5,26,27)
   raw[windows]=-3;zone[windows]=-1
   if k in ['tailgate','boot'] and idx not in [5,39]:part[windows]=27
   if k in ['hood','bonnet','engine_cover']:part[:]=16
   elif k.startswith('door') or k.startswith('side_door'):part[:]=22+side
   elif k in ['body','cab','cabin','canopy','glass','chassis','windscreen','screen','panels','trim','frame','roof']:
    door=(ax==0)&(abs(x)>W*.46)&(z>B-.10)&(z<F+.09)&(y>floor)&(y<top-.06)
    part[door]=22+side[door]
    hood=(ax==1)&(abs(x)<W*.78)&(z>F-.07)&(y>belt*.56)&(y<belt+.36)&(normal[:,1]>0)&~windows
    part[hood]=16
    roof=(ax==1)&(y>top-.09)&(normal[:,1]>0)&~windows
    zone[roof]=9
   if k in ['bumpers','bumper','bumper_front','bumper_rear']:
    zone[(~windows)]=np.where(z[~windows]>0,7,8)
   else:
    ends=(abs(z)>L*.91)&(y<.74*belt)&(y>floor*.72)&painted
    zone[ends]=np.where(z[ends]>0,7,8)
   for slot,mask in [(16,2),(22,0),(23,1)]:
    zone[(part==slot)&(painted|((slot==16)&(ax==1)))&~windows]=mask
   raw[zone>=0]=-1;raw[zone==9]=-2
   if k in ['body','cab','cabin','chassis','front','glass','frame','panels'] and not ('bonnet' in parts or 'hood' in parts):
    part[(z>F-.08)&(abs(x)<W*.78)&(y>floor+.12)&(y<belt+.16)&(ax!=0)&~windows]=16
   if k in ['cab','body','cabin','canopy','doors','sliding_door','door_left','door_right','door_l','door_r']:
    sidepanel=(abs(x)>W*.52)&(ax==0)&(z>B-.11)&(z<F+.15)&(y>floor)&(y<top-.05)
    part[sidepanel]=22+side[sidepanel]
   for slot,mask in [(16,2),(22,0),(23,1)]:
    fill=(part==slot)&~windows&(painted|((y>floor+.16)&(y<belt)&(ax==0))|((slot==16)&(ax==1)))
    zone[fill]=mask;raw[fill]=-1
   if idx in [61] and k in ['cabin','canopy','glass','roof','louvres']:
    keep=(z>F-.56)&(ax!=1)
    norm[~keep]=0
   if idx in [61]:norm[windows&(ax==0)]=0
   if k in ['cab','cabin','body','door_l','door_r','door_left','door_right','glass','door_fl','door_fr','chassis']:
    # Some toy models place a dark solid liner immediately behind the glazing.
    high=(y>belt+.035)&(y<top-.06)&(z>B-.1)&(z<F+.08)
    large=(np.ptp(v[:,:,1],axis=1)>.155)&(norm>.085)
    behind=high&large&(ax!=1)&~windows&(raw>=0)&((raw<0x505050)|(raw==0xc9d4d8))
    if name in ['tuner-hatch','muscle-car','rally-car','dump-truck','semi-tractor','snow-plough-truck','recovery-truck','service-truck','fire-engine','tanker-truck','ice-cream-truck','track-sweeper']:
     norm[behind]=0
     if k in ['cab','body','cabin']:
      norm[high&large&(ax!=1)&~windows&(norm>.32)&(part<0)]=0
   if k=='tailgate' and idx in (0,4,6,12,28):part[windows]=27
  for j in np.where(norm>1e-8)[0]:
   key=(int(part[j]),int(zone[j]),int(raw[j]))
   groups.setdefault(key,[]).append(v[j])
   bodyCount+=1
 assert bodyCount>90
 extra=0.
 if heavy and len(hubs)>=3:
  mid=[z for z in hubs[:,2] if rear+.42<z<(rear+front)*.5]
  if mid:extra=max(R*2.12,(min(mid)-rear)*2*A/(front-rear))
 bins=[struct.pack('<7fI',B,F,belt,top,floor,W,extra,len(groups))]
 for (slot,mask,col),tris in groups.items():
  bins.extend([struct.pack('<bbiI',slot,mask,col,len(tris)),np.array(tris,dtype='<f4').tobytes()])
 return b''.join(bins),set(q[0] for q in groups),set(q[1] for q in groups)
def run():
 import argparse
 parser=argparse.ArgumentParser(description='Bake downloaded Poly Molly GLBs into the local Unity game')
 parser.add_argument('--download',action='store_true',help='Fetch missing free GLBs using the official Poly Molly MCP service')
 parser.add_argument('--only',type=int)
 args=parser.parse_args()
 root=Path('Assets/Resources')
 catalog=json.loads((root/'YardCatalog.json').read_text(encoding='utf-8-sig'))['cars']
 (root/'LocalFleet').mkdir(exist_ok=True)
 Path('OnlineFleet').mkdir(exist_ok=True)
 for path in sorted(Path('Tools/Fleet').glob('*.json')):
  source=json.loads(path.read_text());i=source['model'];name=source['asset']
  if args.only!=None and args.only!=i:continue
  params=source.get('params',{})
  if params:variants.add(i)
  f=Path('OnlineFleet')/(('variant-'+str(i) if params else name)+'.glb')
  if not f.exists() and args.download:
   import urllib.request as web,time
   msg=dict(jsonrpc='2.0',id=1,method='tools/call',params={'name':'build_asset','arguments':{'id':name,'params':params}})
   req=web.Request('https://polymolly.dev/mcp',data=json.dumps(msg).encode(),headers={'Content-Type':'application/json'})
   res=json.load(web.urlopen(req,timeout=60))['result']
   if res.get('isError'):raise ValueError(res['content'][0]['text'])
   result=json.loads(res['content'][0]['text'])
   if not result['url'].startswith('https://polymolly.dev/'):raise ValueError('Check download origin')
   body=web.urlopen(result['url'],timeout=60).read()
   if len(body)!=result['bytes'] or body[:4]!=b'glTF':raise ValueError('Incomplete asset')
   f.write_bytes(body);time.sleep(1)
  heavy=bool(catalog[i]['c'] or re.search('Truck|Semi|Carrier|Hauler|Sweeper|Logger|Flatbed|Camper|Delivery Van',catalog[i]['n']))
  bins,slots,masks=prepare(i,name,heavy)
  (root/'LocalFleet'/('Online%d.bytes'%i)).write_bytes(bins)
  if i==31:(root/'LocalFleet'/'OnlineSite.bytes').write_bytes(prepare(i,name,heavy,True)[0])
  print(i,name,len(bins))
variants=set()
if __name__=='__main__':run()
