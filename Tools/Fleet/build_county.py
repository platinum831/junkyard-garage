"""Run with Blender 4.3 bpy from the project root."""
import sys
import bpy as b, math, struct, gzip, base64
from mathutils import Vector, Euler
from pathlib import Path
from math import sin,cos,pi
b.ops.wm.read_factory_settings(use_empty=True)
scene=b.context.scene
materials={}
def mat(h):
    if h not in materials:
        m=b.data.materials.new(h)
        m.diffuse_color=tuple((v/255)**2.2 for v in bytes.fromhex(h))+(1,)
        materials[h]=m
    return materials[h]
parts=[]

def mesh(name,v,f,color):
    me=b.data.meshes.new(name)
    me.from_pydata(v,[],f);me.update()
    me.materials.append(mat(color))
    ob=b.data.objects.new(name,me)
    scene.collection.objects.link(ob)

    parts.append(ob)
    return ob
def form(name,x,y,levels,c,n=8):
    v=[];f=[tuple(reversed(range(n)))]
    for row in levels:
        z,w,d,*shift=row
        for j in range(n):
            a=2*pi*(j+.5)/n
            v.append((x+w*cos(a)/cos(pi/n),y+d*sin(a)/cos(pi/n)+(shift[0] if shift else 0),z))
        k=len(v)-n
        if k:
            for j in range(n):
                a=k+j;q=k+(j+1)%n
                f.append((a-n,q-n,q,a))
    f.append(tuple(range(k,k+n)))
    return mesh(name,v,f,c)
def box(name,x,y,z,w,d,h,c,rx=0,ry=0,rz=0):
    R=Euler((rx,ry,rz)).to_matrix()
    v=[R@Vector((i*w/2,j*d/2,k*h/2))+Vector((x,y,z)) for k in (-1,1) for i,j in [(-1,-1),(1,-1),(1,1),(-1,1)]]
    return mesh(name,v,[(3,2,1,0),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)],c)
# One Blender unit is one metre. The facade faces local -Y.
rust='B84E29'; gold='F2A640'; iron='263139'; edge='465864'; pale='E2D3AD'
blue='305261'; wall='9DA7A2'; base='686F6D'; glass='395568'; light='FFE1A0'
def export(key):
    # Swap the vertical and depth axes, then reverse winding for Unity.
    data=bytearray(struct.pack('<fff',W,H,D))
    for ob in parts:
        me=ob.data;me.calc_loop_triangles()
        for tri in me.loop_triangles:
            data.extend(bytes.fromhex(me.materials[0].name))
            for i in reversed(tri.vertices):
                x,y,z=me.vertices[i].co
                data.extend(struct.pack('<3h',round(1000*x),round(1000*z),round(1000*y)))
    print(key,len(data)//21)
    (dest/(key+'.txt')).write_bytes(base64.b64encode(gzip.compress(data,mtime=0)))
    parts.clear()


# name, facade width, depth, eaves, siding, secondary color, sign
catalog=[["Diner",22,16,5.9,"BF4734","F4D9A3","DINER"],
["Motel",22,16,5.6,"337C79","F7C780","MOTEL"],
["Library",22,15,7.9,"765640","DEC8A1","LIBRARY"],
["Warehouse",22,16,6.6,"36556B","DC8E39","WAREHOUSE"],
["Hardware",22,16,5.9,"A0512A","EBA843","HARDWARE"],
["Apartments",16,20,9.6,"80524A","CEC1A8","APARTMENTS"],
["HillsideHomes",16,20,6.5,"4E7268","D9C69A","HILLSIDE HOMES"],
["AutoParts",16,20,7,"315579","EE8235","AUTO PARTS"],
["SouthsideHomes",16,20,6.5,"995233","EDD6A2","SOUTHSIDE HOMES"],
["Marina",24,30,8,"266777","F3DEAF","MARINA"],
["Sawmill",34,39,10,"93472C","CA9055","MILL"],
["Freight",46,33,10,"435468","D78432","FREIGHT"],
["Speedway",24,44,7,"9C3125","EAE1CA","RACE SHOP"],
["Riverside",21,36,9,"466B66","E4BC77","RIVER INN"],
["WestDepot",31,11,7.2,"415060","D77931","WEST WORKS"],
["VillageMill",11,10,7.4,"8F583A","E8CA90",""],
["VillageStore",14,10,5,"495A68","CE8838",""],
["House1",9.4,8,4.4,"6F8167","E4C693",""],
["House2",8.6,9.3,5.2,"945039","FFE3B2",""],
["House3",9.2,7.8,4.1,"526D84","CF995C",""],
["House4",8.8,9,5.4,"A07544","F4D9A4",""],
["House5",9.5,8,4.6,"65736A","C35132",""],
["Lookout",6,6,11,"52654C","D98939",""],
["Grandstand",30,9,8,"AA4434","F2CA87",""]]
dest=Path('../BlenderModels/County').resolve()
dest.mkdir(exist_ok=True,parents=True)
name,W,D,H,paint,accent,sign=next(a for a in catalog if a[0]==sys.argv[1])
X=W/2;Y=D/2
wood='86512F';pine='BC8454';black='1C252A';brick='864937'; zinc='7A888D'
home=name.startswith('House') or name.endswith('Homes')
factory=name in ('Warehouse','Sawmill','Freight','Speedway','VillageStore','WestDepot')
def front(label,x,z,w,h,c,offset=.08,depth=.1,angle=0):
    box(label,x,-Y-offset,z,w,depth,h,c,ry=angle)
def disc(label,x,z,r,c,offset=.32,n=12):
    v=[(x+r*cos(i*2*pi/n),-Y-offset,z+r*sin(i*2*pi/n)) for i in range(n)]
    mesh(label,v,[tuple(range(n))],c)
def pane(x,z,w,h,shutters=False):
    front('Casing',x,z,w+.22,h+.22,iron,.105)
    front('Glass',x,z,w,h,glass,.17,.045)
    front('Sky',x,z+.27*h,w,.4*h,'688D9A',.198,.012)
    front('Crossbar',x,z+.06*h,w,.067,iron,.22,.054)
    front('Mullion',x,z,.063,h,iron,.22,.054)
    front('Sill',x,z-h/2-.13,w+.35,.12,accent,.18,.34)
    if shutters:
        for s in [-1,1]:
            a=x+s*(w/2+.27)
            front('Shutter',a,z,.31,h,paint,.19)
            for k in [-1,1]:front('Strap',a,z+k*h*.31,.33,.069,iron,.25,.03)
def entry(x):
    front('Frame',x,1.38,1.78,2.76,iron,.115,.15)
    front('Entry',x,1.3,1.49,2.58,paint,.206,.06)
    front('Door glass',x,1.78,1.17,1.23,glass,.25,.04)
    front('Kick plate',x,.23,1.44,.37,zinc,.253,.03)
    front('Door pull',x+.52,1,.062,.44,accent,.297,.081)
    front('Lamp',x,2.90,.61,.14,light,.215,.27)
def canopy(x,w,z,reach=.86,c=None):
    front('Canopy',x,z,w,.125,c or accent,reach*.5,reach)
    front('Lip',x,z-.084,w,.17,iron,reach,.08)
    for s in [-1,1]:box('Stay',x+s*(w*.5-.16),-Y-reach*.45,z-.28,.083,reach,.078,edge,rx=-.52)
def chimney(x,y,rise=1.25):
    z=H+rise
    box('Brick stack',x,y,z,.7,.8,2*rise,brick)
    box('Chimney crown',x,y,z+rise,.89,.96,.17,iron)
def railing(x,y,z,w):
    box('Rail',x,y,z+1,w,.085,.073,iron)
    for i in range(int(w*2)+1):box('Baluster',x-w*.5+i*w/int(w*2),y,z+.5,.051,.053,1,edge)
def balcony(x,w,h):
    front('Balcony',x,h,w,.17,edge,.56,1.12)
    railing(x,-Y-1.08,h,w)
    for s in [-1,1]:front('Post',x+s*(w*.5-.05),h/2,.11,h,wood,1,.11)
def hood(x,w,z):
    canopy(x,w,z,1,paint)
    for i in range(9):
        col=accent if i%2 else paint
        box('Canvas',x-w*.5+w*(i+.5)/9,-Y-.55,z+.16,w/9,1.18,.062,col,rx=.25)
        front('Valance',x-w*.5+w*(i+.5)/9,z-.1,w/9,.23,col,1.13,.063)
def dock(x,w,h):
    front('Dock seal',x,h/2,w+.42,h+.32,black,.14,.24)
    for k in range(12):front('Roll door',x,(k+.5)*h/12,w,h/12-.023,zinc if k!=8 else glass,.273,.065)
    canopy(x,w+.54,h+.36,.77,accent)
    for s in [-1,1]:
        a=x+s*(w/2-.09)
        front('Bumper',a,.54,.22,1.08,iron,.37,.22)
        for k in range(3):front('Reflector',a,.22+.32*k,.225,.125,gold,.49,.034)
def logs(x,qty):
    for row in range(3):
        for k in range(qty-row):
            pos=x+(k-(qty-row-1)/2)*.43
            disc('Bark',pos,.22+.38*row,.218,wood,.5)
            disc('End grain',pos,.22+.38*row,.17,pine,.51)
def roof(w,d,z,rise,c):
    a=math.atan2(rise,w/2);l=math.hypot(w/2,rise)
    for s in [-1,1]:
        box('Metal roof',s*w/4,0,z+rise/2,l+.56,d+.86,.17,c,ry=s*a)
        for k in range(int(d)+1):box('Seam',s*w/4,k-d/2,z+rise/2+.1,l+.5,.057,.045,iron,ry=s*a)
        for t in [-1,1]:
            box('Gable trim',s*w/4,t*(d/2+.433),z+rise/2,l+.57,.105,.24,accent,ry=s*a)
        box('Gutter',s*(w/2+.39),0,z-.07,.15,d+.88,.18,iron)
    for s in [-1,1]:
        v=[(-w/2,s*d/2,z-.015),(w/2,s*d/2,z-.015),(0,s*d/2,z+rise)]
        mesh('Gable',v,[(0,1,2) if s<0 else (2,1,0)],paint)
    box('Ridge',0,0,z+rise+.069,.34,d+1,.16,iron)
if name not in ('Grandstand','Lookout'):
    box('Shell',0,0,H/2,W,D,H,wall if factory else paint)
    box('Plinth',0,0,.27,W+.22,D+.22,.54,base)
    box('Wainscot',0,0,.78,W+.105,D+.105,.65,paint if factory else edge)
    box('Belt course',0,0,1.1,W+.15,D+.15,.093,accent)
    box('Cornice',0,0,H-.11,W+.22,D+.22,.23,iron)
    for s in [-1,1]:
        for t in [-1,1]:
            box('Column',s*(X-.057),t*(Y-.057),H/2,.274,.27,H,iron)
            box('Base plate',s*(X-.057),t*(Y-.057),.39,.32,.33,.78,edge)
        for k in range(int(D/3)):
            y=(k+.5)*D/int(D/3)-Y
            box('Side frame',s*(X+.073),y,H*.59,.13,2.14,1.68,iron)
            box('Glazing',s*(X+.15),y,H*.59,.04,1.94,1.45,glass)
            box('Mullion',s*(X+.18),y,H*.59,.05,.07,1.49,edge)
            box('Drip edge',s*(X+.15),y,H*.59-.85,.29,2.28,.095,accent)
            box('Pier',s*(X+.049),y-1.4,H*.53,.1,.115,H*.86,base if factory else edge)
        box('Rear downpipe',s*(X-.45),Y+.11,H/2,.12,.16,H,zinc)
    for j in range(int(W/2)):
        box('Rear rib',-X+1+j*2,Y+.047,H*.52,.072,.09,H*.95,edge)
    for j in range(3):box('Louver',0,Y+.1,H-.59-j*.22,W*.36,.18,.11,iron)
    if name in ('Apartments','AutoParts','Diner','Motel','Speedway'):
        box('Parapet',0,0,H+.12,W+.21,D+.21,.29,accent)
        box('Roof cap',0,0,H+.298,W+.32,D+.32,.1,edge)
        for s in [-1,1]:
            box('HVAC',X*.45*s,1,H+.76,2.11,1.34,.88,zinc)
            for j in range(4):box('Intake',X*.45*s,.29,H+.52+j*.15,1.79,.09,.062,edge)
    else:roof(W,D,H,2.14 if home else min(3,W*.105),edge)
    if sign:
        front('Sign trim',0,H-1,min(W-1,len(sign)*.51+1.74),1.21,accent,.125,.155)

if name=='Diner':
    entry(0)
    for s in [-1,1]:
        for j in range(3):pane(s*(2.7+j*3.07),2.18,2.73,1.88)
        hood(s*5.8,9.38,3.45)
        for j in range(25):
            for k in range(2):
                front('Checker',s*(1.19+j*.38),.61+.266*k,.38,.266,pale if (j+k)%2 else iron,.087,.034)
    canopy(0,2.15,3.35)
    form('Coffee cup',0,-Y+.92,[(H+.28,.58,.58),(H+1.68,.85,.85)],pale,16)
    form('Espresso',0,-Y+.92,[(H+1.68,.76,.76),(H+1.71,.76,.76)],wood,16)
    box('Handle',1,-Y+.92,H+1,.19,.21,.75,pale)
    for z in [.72,1.31]:box('Handle',.83,-Y+.92,H+z,.45,.21,.18,pale)
    for x in [-.33,0,.33]:box('Steam',x,-Y+.92,H+2.23,.085,.07,.67,pale,ry=.27)
export(name)
if sign:
    b.ops.object.text_add(location=(0,-Y-.312,H-1),rotation=(pi/2,0,0))
    o=b.context.object;o.data.body=sign;o.data.size=.61;o.data.align_x='CENTER';o.data.align_y='CENTER';o.data.materials.append(mat(light))
    box('Sign board',0,-Y-.24,H-1,min(W-1,len(sign)*.51+1.52),.12,.98,iron)
b.ops.mesh.primitive_plane_add(size=400,location=(0,0,-.02));b.context.object.data.materials.append(mat('576773'))
scene.render.engine='CYCLES';scene.cycles.samples=3;scene.cycles.use_denoising=True
scene.render.resolution_x=720;scene.render.resolution_y=440;scene.render.resolution_percentage=100
scene.world=b.data.worlds.new('Studio');scene.world.color=(.53,.63,.74)
b.ops.object.light_add(type='SUN',location=(15,-18,26));sun=b.context.object;sun.data.energy=2.9;sun.data.angle=.16
sun.rotation_euler=(-sun.location).to_track_quat('-Z','Y').to_euler()
b.ops.object.camera_add(location=(22,-56,18+H*.53));cam=b.context.object;scene.camera=cam
cam.rotation_euler=(Vector((0,0,H*.53))-cam.location).to_track_quat('-Z','Y').to_euler()
cam.data.type='ORTHO';cam.data.ortho_scale=max(W+.39*D+2.6,(H+4+.29*D)*1.71)
scene.render.filepath=str(dest/(name+'.png'))
b.ops.wm.save_as_mainfile(filepath=str(dest/(name+'.blend')))
b.ops.render.render(write_still=True)

