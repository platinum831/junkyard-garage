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
    if x in openings:
        for side in [-1,1]:front('Jamb',x+side*.88,1.33,.1,2.66,iron)
        front('Lintel',x,2.71,1.88,.13,iron)
        front('Lamp',x,2.90,.61,.14,light,.215,.27)
        return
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
    front('Dock seal',x,h/2+.08,w+.42,h+.16,black,.14,.24)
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
doors={'Grandstand':[0],'Lookout':[0],'House5':[0],'House4':[0],'House3':[0],'House2':[0],'House1':[0],'VillageStore':[0],'VillageMill':[0],'WestDepot':[0],'Riverside':[0],'Speedway':[0],'Freight':[0],'Sawmill':[0],'Marina':[0],'SouthsideHomes':[-4,4],'AutoParts':[0],'HillsideHomes':[-4,4],'Apartments':[0],'Hardware':[0],'Warehouse':[5.5],'Library':[0],'Diner':[0],'Motel':[x-1.23 for x in [-8.1,-2.7,2.7,8.1]]}
openings=doors.get(name,[])
def walkable_shell():
    # Keep the old footprint. Each gap is a true opening through all trim.
    for label,z,h,extra,color in [('Wall',H/2,H,0,paint),('Plinth',.27,.54,.11,base),
            ('Wainscot',.78,.65,.0525,edge),('Belt',1.1,.093,.075,accent)]:
        for s in [-1,1]:box(label,s*(X-.11+extra),0,z,.22,D+2*extra,h,color)
        box(label,0,Y-.11+extra,z,W,.22,h,color)
        left=-X
        for right in [x-.84 for x in openings]+[X]:
            box(label,(left+right)/2,-Y+.11-extra,z,right-left,.22,h,color)
            left=right+1.68
    for x in openings:
        box('Header',x,-Y+.11,(H+2.65)/2,1.68,.22,H-2.65,paint)
    box('Floor',0,0,.018,W-.42,D-.42,.06,'A68B6D')
    box('Ceiling',0,0,3.62,W-.42,D-.42,.14,pale)
    for x in [v for v in [-8,-4,0,4,8] if abs(v)<X-.6]:
        box('Rafter',x,0,3.47,.16,D-.43,.17,wood)
        for y in [v for v in range(-20,21,4) if abs(v)<Y-.6]:
            box('Pendant',x,y,3.24,.065,.065,.34,iron)
            form('Shade',x,y,[(3,.44,.44),(3.18,.13,.13)],paint,10)
            box('Lamp',x,y,2.99,.37,.37,.06,light)
    for s in [-1,1]:
        box('Panelling',s*(X-.25),0,.63,.09,D-.44,1.25,wood)
        box('Rail',s*(X-.26),0,1.28,.12,D-.44,.09,pine)

def service_desk(x,y):
    box('Front desk',x,y,.59,2.55,.84,1.08,paint)
    box('Kickplate',x,y-.43,.18,2.46,.04,.13,iron)
    box('Worktop',x,y,1.16,2.72,.96,.1,pine)
    box('Terminal stand',x,y,1.35,.13,.12,.3,iron)
    box('Monitor',x,y,1.64,.85,.14,.53,iron)
    box('Display',x,y-.08,1.64,.76,.03,.43,blue)
    for j in range(3):box('Text',x-.04,y-.1,1.75-j*.1,.51-.08*j,.01,.028,light)
    box('Keyboard',x,y-.26,1.24,.64,.21,.05,black)
    box('Ledger',x+.86,y,1.27,.47,.56,.11,pale)
    box('Spine',x+.64,y,1.27,.06,.57,.12,accent)

def rack(x,y):
    for s in [-1,1]:
        for t in [-1,1]:box('Upright',x+s*1.87,y+t*.55,1.47,.13,.13,2.84,blue)
    for k in range(3):
        z=.22+k*.91
        box('Steel shelf',x,y,z,3.86,1.22,.12,rust)
        for j in range(3):
            a=x+(j-1)*1.19
            box('Carton',a,y,z+.42,1.1,1,.7,wood if (j+k)%2 else pine)
            box('Strap',a,y,z+.42,.14,1.02,.72,pale)
            box('Label',a+.28,y-.512,z+.49,.25,.014,.17,light)

def lounge(x,y,c):
    box('Couch',x,y,.38,2.68,.96,.68,c)
    box('Upholstery',x,y+.38,.9,2.68,.27,.94,c)
    for k in [-1,1]:
        box('Armrest',x+k*1.25,y,.81,.23,1,.35,c)
        box('Pillow',x+k*.85,y+.1,.94,.42,.26,.44,pale)
    box('Coffee table',x,y-1.65,.52,1.74,.81,.11,pine)
    for k in [-1,1]:box('Leg',x+k*.71,y-1.65,.28,.1,.61,.5,wood)
    box('Magazine',x+.35,y-1.65,.6,.4,.54,.04,blue)

def residence(x,c):
    service_desk(x,1)
    box('Rug',x,-1.4,.06,3,3,.018,c)
    for side in [-1,1]:box('Rug border',x+side*1.36,-1.4,.073,.08,3,.011,pale)
    lounge(x+1.95,Y-1.28,c)
    box('Bookcase',x-2.31,Y-.75,1.37,2,.31,2.66,wood)
    for k in range(4):
        z=.34+k*.58
        box('Shelf',x-2.31,Y-1,z,2,.42,.08,pine)
        for j in range(7):
            box('Binder',x-3.06+j*.25,Y-1,z+.25,.189,.31,.41,[c,blue,brick,iron][(j+k)%4])
    box('Kitchen',x+2.96,-Y+.98,.56,1.12,1.24,1.06,wood)
    box('Block',x+2.96,-Y+.98,1.13,1.18,1.31,.1,pale)
    form('Kettle',x+2.96,-Y+.98,[(1.2,.21,.21),(1.52,.21,.21),(1.6,.12,.12)],zinc)

def fit_out():
    if name=='Warehouse':
        service_desk(5.5,1)
        for x in [-7.5,-2.5]:
            for y in [-5,-1,3,6.4]:rack(x,y)
        for x in [3,8]:rack(x,6.4)
        for x in [4,7]:box('Safety line',x,-4,.052,.09,7,.007,gold)
    elif name=='Hardware':
        service_desk(0,1)
        for x in [-7,-3,3,7]:
            for y in [-4,4]:
                box('Pegboard',x,y,1.32,3.21,.15,2.54,wood)
                box('Bin',x,y,.29,3.4,.91,.48,edge)
                for k in range(6):
                    a=x-1.24+.5*k
                    box('Handle',a,y-.17,1.52,.09,.09,1.09,pine)
                    box('Head',a,y-.17,2.09,.41,.16,.17,iron)
                    box('Grip',a,y-.17,1.08,.1,.1,.28,rust)
                    box('Price',a,y-.1,.81,.27,.06,.14,pale)
        for x in [-6,0,6]:rack(x,6.68)
    elif name=='Apartments':
        service_desk(0,1)
        box('Carpet',0,-4,.06,3.7,10,.02,brick)
        for s in [-1,1]:
            lounge(4.93*s,-3,blue)
            lounge(4.93*s,7,wood)
            for k in range(4):
                for j in range(3):
                    x=4.9*s+k-.98
                    box('Mailbox',x,9.43,1+j*.5,.91,.48,.45,iron)
                    box('Slot',x,9.17,1.07+j*.5,.56,.04,.056,zinc)
                    box('Number',x,9.17,.92+j*.5,.29,.04,.12,pale)
        box('Directory',0,9.56,1.93,3,.17,2,blue)
        for k in range(6):box('Resident',0,9.44,2.6-k*.26,2.4,.05,.084,pale)
    elif name=='HillsideHomes':
        box('Shared wall',0,0,1.8,.21,D-.44,3.6,wall)
        for s in [-1,1]:
            residence(s*4,blue if s<0 else brick)
            lounge(s*5.6,-4,pine)
    elif name=='AutoParts':
        service_desk(0,1)
        for s in [-1,1]:
            for y in [-7,-3,4,8]:
                x=s*5.3
                box('Display plinth',x,y,.21,3.76,1.35,.32,zinc)
                for k in [-1,0,1]:
                    for j in range(3):
                        z=.39+.34*j
                        form('Tread',x+k*1.17,y,[(z,.54,.54),(z+.29,.54,.54)],black,16)
                        form('Rim',x+k*1.17,y,[(z+.29,.32,.32),(z+.31,.32,.32)],zinc,12)
                        form('Hub',x+k*1.17,y,[(z+.31,.14,.14),(z+.33,.14,.14)],iron)
        rack(0,7.8)
    elif name=='SouthsideHomes':
        box('Partition',0,0,1.8,.2,D-.44,3.6,wood)
        for s in [-1,1]:
            residence(s*4,paint if s<0 else blue)
            x=6.89*s
            box('Workbench',x,-4,.57,1.21,4.2,1.04,iron)
            box('Cutting mat',x,-4,1.13,1.26,4.3,.08,pine)
            for k in range(6):box('Tool drawer',x-s*.64,-4,.27+.14*k,.1,3.87,.11,paint)
    elif name=='Marina':
        service_desk(0,1)
        for s in [-1,1]:
            for y in [-11,-5,5,11]:
                x=s*7.4
                box('Boat rack',x,y,.35,2.1,4.4,.61,wood)
                for z,c in [(.8,rust),(1.23,blue),(1.66,gold)]:
                    form('Kayak',x,y,[(z,.42,2.2),(z+.23,.73,2.73),(z+.32,.69,2.61)],c,12)
                    form('Cockpit',x,y,[(z+.33,.39,.91),(z+.36,.39,.91)],iron)
            for j in range(5):
                x=s*3.6
                form('Coiled rope',x,-10,[(.08+j*.13,.64,.64),(.18+j*.13,.64,.64)],pale,16)
            lounge(s*3.1,11,paint)
    elif name=='Sawmill':
        service_desk(0,1)
        for s in [-1,1]:
            for x in [5,12]:
                for y in [-14,-6,3,12]:
                    for k in [-1,1]:box('Trestle',s*x,y+k*2,.46,3,.44,.85,iron)
                    for j in range(5):
                        for k in range(3):
                            box('Lumber',s*x+k*.82-.82,y,.98+j*.23,.78,5.94,.21,wood if j%2 else pine)
                    for k in [-1,1]:box('Band',s*x,y+k*1.7,1.41,2.52,.1,1.19,black)
        rack(0,16)
    elif name=='Freight':
        service_desk(0,1)
        for s in [-1,1]:
            for x in [6,14,20]:
                for y in [-12,-4,4,12]:
                    box('Pallet',s*x,y,.2,4,4,.29,pine)
                    for j in [-1,1]:
                        for k in [-1,1]:
                            a=s*x+j*.95
                            b=y+k*.95
                            box('Crate',a,b,1.23,1.84,1.84,1.76,wood)
                            for h in [-1,1]:
                                box('Strapping',a+h*.57,b,1.25,.13,1.86,1.76,zinc)
                            box('Waybill',a,b-.94,1.56,.57,.04,.36,pale)
            box('Forklift lane',s*2,-1,.055,.12,30,.009,gold)
        for x in [-1,1]:box('Noticeboard',x,15.99,1.75,1.98,.17,2,iron)
    elif name=='Speedway':
        service_desk(0,1)
        for s in [-1,1]:
            for k in range(30):
                box('Checks',s*1.9,-20.5+k*.68,.052,.66,.68,.008,iron if k%2 else pale)
            for y in [-17,-9,-1,7,15]:
                x=s*7
                box('Tool chest',x,y,.66,3.6,1.24,1.2,paint)
                for j in range(5):
                    box('Slide',x,y-.65,.26+j*.21,3.3,.09,.16,black)
                    box('Grip',x,y-.72,.3+j*.21,2.9,.06,.03,zinc)
                box('Counter',x,y,1.32,3.8,1.37,.13,zinc)
                for k in [-1,1]:
                    form('Slick',x+k*.91,y,[(1.39,.59,.59),(1.91,.59,.59)],black,12)
                    form('Wheel',x+k*.91,y,[(1.91,.42,.42),(1.95,.42,.42)],zinc,12)
        for y in [9,16]:lounge(0,y,paint)
    elif name=='Riverside':
        service_desk(0,1)
        for s in [-1,1]:
            for y in [-12,-5,5,13]:
                lounge(s*6.5,y,brick if y<0 else blue)
                x=s*8.76
                form('Pot',x,y,[(.05,.36,.36),(.71,.49,.49)],wood)
                form('Foliage',x,y,[(.68,.12,.12),(1.56,.61,.61),(2.46,.11,.11)],'528459')
        box('Runner',0,-8,.057,3.4,18,.015,paint)
        box('Hearth',0,16.86,1.64,6,1.45,3.18,brick)
        box('Mantle',0,16.1,2.14,6.45,.75,.2,wood)
        box('Fireplace',0,16.1,.97,3,.18,1.7,black)
        for j in range(8):box('Log',j*.34-1.17,15.79,.31,.27,.62,.36,wood)
    elif name=='WestDepot':
        service_desk(0,1)
        for s in [-1,1]:
            lounge(s*4.7,2,paint)
            for j in range(3):
                x=s*(8+j*2.6)
                for k in range(3):
                    z=.07+.64*k
                    form('Loader tire',x,1,[(z,1,1),(z+.59,1,1)],black,16)
                    form('Steel hub',x,1,[(z+.59,.6,.6),(z+.62,.6,.6)],gold,12)
            box('Display',s*8,4.96,1.83,9,.21,2.51,iron)
            for j in range(5):box('Rate',s*8,4.83,2.61-j*.4,7-.51*j,.07,.11,accent)
    elif name=='VillageMill':
        service_desk(0,1)
        for s in [-1,1]:
            x=s*3.64
            for z,c in [(.06,base),(.61,zinc),(.8,base)]:
                form('Millstone',x,-1,[(z,1.19,1.19),(z+.44,1.19,1.19)],c,16)
            form('Spindle',x,-1,[(1.24,.17,.17),(3.53,.17,.17)],wood)
            for k in range(4):
                a=x+k*.62-.95
                form('Sack',a,3.58,[(.05,.23,.26),(.65,.36,.43),(1,.12,.13),(1.14,.17,.19)],pale)
        box('Beam',0,-1,3.18,10.5,.4,.45,wood)
    elif name=='VillageStore':
        service_desk(0,1)
        for s in [-1,1]:
            rack(s*4.26,3.3)
            rack(s*4.26,-2.91)
            for j in range(4):
                x=s*(2.41+j*1.11)
                form('Drum',x,0,[(.06,.48,.48),(1.36,.48,.48)],blue if j%2 else rust,12)
                for z in [.26,1.14]:form('Hoop',x,0,[(z,.49,.49),(z+.08,.49,.49)],iron,12)
    elif name=='House1':
        residence(0,blue)
        form('Stove',-3,-2,[(.06,.48,.48),(1.26,.48,.48)],iron)
        form('Flue',-3,-2,[(1.26,.14,.14),(3.58,.14,.14)],black)
        box('Stove door',-3,-2.45,.73,.54,.1,.51,rust)
    elif name=='House2':
        residence(0,brick)
        box('Tool bench',-3.29,-1,.61,1.27,3.4,1.14,iron)
        for j in range(6):box('Drawer',-2.62,-1,.26+.15*j,.11,3.26,.12,paint)
    elif name=='House3':
        residence(0,paint)
        for k in range(4):
            x=-3.71
            box('Books',x,-1.35,.44+k*.45,1,3.11,.4,[paint,blue,brick,pine][k])
            box('Shelf',x,-1.35,.21+k*.45,1.14,3.24,.06,wood)
    elif name=='House4':
        residence(0,wood)
        for j in range(3):
            box('Locker',-3.37,-2+j*1.17,1.26,.97,1.11,2.43,blue)
            box('Pull',-2.84,-2+j*1.17,1.21,.09,.12,.36,gold)
    elif name=='House5':
        residence(0,blue)
        box('Bed',-3,-1,.41,1.99,3.51,.76,wood)
        box('Duvet',-3,-1.42,.81,2,2.7,.26,paint)
        box('Pillow',-3,.32,.91,1.47,.72,.33,pale)
    elif name=='Lookout':
        service_desk(0,1)
        box('Office floor',0,0,.02,4.6,4.6,.06,pine)
        box('Office roof',0,0,3.11,4.7,4.7,.21,iron)
        box('Back',0,2.22,1.53,4.6,.16,3.06,wood)
        for s in [-1,1]:
            box('Wall',2.22*s,0,1.53,.16,4.6,3.06,paint)
            box('Door side',1.57*s,-2.22,1.53,1.46,.16,3.06,paint)
            box('Ladder upright',-2.01,-1.1+s*.42,1.53,.09,.09,3.06,zinc)
            box('Sill',0,s*2.16,8.65,4.45,.16,1.05,paint)
            box('Sill',s*2.16,0,8.65,.16,4.45,1.05,paint)
            box('Glass',0,s*2.16,9.94,4.45,.08,1.53,glass)
            box('Glass',s*2.16,0,9.94,.08,4.45,1.53,glass)
        box('Header',0,-2.22,2.85,1.68,.16,.42,wood)
        box('Ceiling',0,0,10.92,4.59,4.59,.45,pale)
        for k in range(9):box('Rung',-2.01,-1.1,.27+k*.32,.08,.88,.08,zinc)
        box('Hatch',-1.49,-1.1,8.15,.98,1.06,.05,iron)
        box('Map table',0,1.44,8.68,2,.89,1.1,wood)
        box('Map',0,1.44,9.25,1.77,.71,.04,pale)
    elif name=='Grandstand':
        service_desk(0,1)
        box('Pavilion floor',0,0,.02,9,9,.06,base)
        box('Ceiling',0,0,3.38,9,9,.16,iron)
        box('Rear',0,4.36,1.7,9,.2,3.4,paint)
        for s in [-1,1]:
            box('Side',s*4.37,0,1.7,.18,9,3.4,wall)
            box('Front',s*2.76,-4.36,1.7,3.48,.2,3.4,paint)
            box('Window trim',s*2.76,-4.49,1.79,2.74,.1,1.53,iron)
            box('Ticket window',s*2.76,-4.56,1.79,2.56,.06,1.32,glass)
            box('Service ledge',s*2.76,-4.7,1.08,2.84,.62,.09,pale)
            box('Trophy case',s*3.79,0,.61,.85,5,1.12,wood)
            for k in range(5):
                x=s*3.79
                form('Cup',x,k-2,[(1.17,.24,.24),(1.29,.1,.1),(1.61,.08,.08),(1.88,.29,.29),(2.03,.32,.32)],gold if k%2 else zinc)
        box('Lintel',0,-4.36,3,2.06,.2,.8,paint)
        for k in range(18):
            for j in range(2):
                box('Grid',k*.5-4.25,4.21,2.14+j*.47,.5,.06,.47,iron if (j+k)%2 else pale)
        for x in [-2,2]:box('Light',x,0,3.24,.34,5,.09,light)

def diner():
    for x in range(-10,10):
        for y in range(-7,7):
            if (x+y)%2:box('Tile',x+.5,y+.5,.049,.996,.996,.005,'574E46')
    for s in [-1,1]:
        for y in [-4.6,-.6,3.4]:
            x=s*8.4
            for t in [-1,1]:
                box('Vinyl seat',x,y+t*1.12,.33,3,.72,.58,paint)
                box('Backrest',x,y+t*1.48,.81,3,.2,1.3,paint)
                box('Piping',x,y+t*1.48,1.47,3,.22,.06,pale)
            box('Pedestal',x,y,.48,.32,.42,.9,zinc)
            box('Table',x,y,.96,2.8,1.05,.1,pale)
            for j in [0,1]:form('Condiment',x+s*.94,y+.16*j,[(1.01,.06,.06),(1.21,.06,.06),(1.26,.03,.03)],gold if j else paint)
    box('Service bar',0,3,.61,10,1,1.15,paint)
    box('Chrome trim',0,3,1.18,10.3,1.24,.11,zinc)
    box('Counter',0,3,1.26,10.32,1.25,.08,pale)
    for x in [-4,-3,-2,2,3,4]:
        form('Stool',x,1.56,[(.05,.34,.34),(.14,.11,.11),(.72,.11,.11)],iron)
        form('Cushion',x,1.56,[(.72,.34,.34),(.85,.34,.34)],paint)
    box('Till',0,3,1.51,.83,.56,.42,iron)
    box('Display',0,2.71,1.56,.59,.03,.16,'74BA99')
    box('Cupboards',0,6.8,.59,12,1.3,1.1,wood)
    box('Prep',0,6.8,1.2,12.2,1.36,.12,zinc)
    for x in [-4,0,4]:
        box('Menu',x,7.62,2.35,3.45,.12,1.7,iron)
        for k in range(5):box('Special',x,7.54,2.87-k*.25,2.6-.21*(k%3),.04,.055,pale)

if name not in ('Grandstand','Lookout'):
    if openings:walkable_shell();fit_out()
    else:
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
    diner()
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
elif name=='Motel':
    for x in [-5.4,0,5.4]:box('Party wall',x,0,1.8,.18,15.6,3.6,wall)
    for x,c in zip([-8.1,-2.7,2.7,8.1],[paint,brick,blue,wood]):
        box('Rug',x,-2,.058,3.84,4.5,.02,c)
        for k in [-1,1]:box('Border',x,-2+k*2.05,.072,3.64,.09,.01,pale)
        box('Headboard',x+2.31,0,.87,.15,2.54,1.65,wood)
        box('Bed',x+1.1,0,.38,2.32,2.28,.62,wood)
        box('Mattress',x+1.1,0,.79,2.32,2.31,.26,pale)
        box('Quilt',x+.77,0,.84,1.69,2.35,.23,c)
        for k in [-1,1]:
            box('Pillow',x+1.91,k*.51,.98,.5,.88,.18,light)
            box('Nightstand',x+1.87,k*1.72,.45,.79,.8,.8,pine)
            form('Lamp',x+1.87,k*1.72,[(.85,.16,.16),(1.19,.06,.06)],iron)
            form('Linen',x+1.87,k*1.72,[(1.19,.27,.27),(1.51,.16,.16)],light)
        box('Cabinet',x+1.85,-5,.59,1,2.72,1.11,wood)
        box('TV',x+1.91,-5,1.8,.21,2.11,1.32,iron)
        box('Screen',x+1.79,-5,1.8,.04,1.98,1.19,blue)
        box('Wardrobe',x-1.94,4,1.29,1,2,2.55,wood)
        for k in [-1,1]:box('Handle',x-1.39,4+k*.12,1.29,.12,.055,.4,gold)
        box('Desk',x,6.98,.96,3.8,.97,.14,pine)
        for k in [-1,1]:box('Leg',x+k*1.73,6.98,.48,.16,.81,.94,iron)
        box('Frame',x,7.61,2.35,2.67,.14,1.6,wood)
        box('Print',x,7.51,2.35,2.45,.07,1.38,c)
    for x in [-8.1,-2.7,2.7,8.1]:
        entry(x-1.23);pane(x+1.07,2.05,2.03,1.55)
        front('Room number plate',x-2.27,1.72,.23,.31,accent,.16)
        front('Veranda post',x+2.54,1.74,.12,3.48,accent,1.07,.12)
    canopy(0,W,3.47,1.15)
    front('Arrow',-6,H-.93,3.24,.21,accent,.18)
    for s in [-1,1]:front('Arrowhead',-4.68,H-.93+s*.24,.84,.19,accent,.18,.1,s*.64)
elif name=='Library':
    box('Runner',0,-2.5,.06,3.7,9.4,.022,brick)
    for s in [-1,1]:
        box('Gold braid',s*1.73,-2.5,.074,.056,9.4,.012,gold)
        for y in [-4,-.5,3,6.4]:
            x=s*6.94
            box('Backing',x,y+.26,1.31,5.9,.1,2.52,wood)
            for k in [-1,0,1]:box('Upright',x+k*2.91,y,1.31,.12,.64,2.52,wood)
            for k in range(6):
                h=.21+.45*k
                box('Shelf',x,y,h,6,.68,.09,pine)
                if k==5:continue
                for j in range(20):
                    height=.26+.04*((j*7+k)%4)
                    c=[blue,paint,iron,brick,wall,wood,gold][(j*3+k+int(y))%7]
                    box('Manual',x+(j-9.5)*.28,y-.04,h+.045+height*.5,.24,.42,height,c)
        box('Study table',s*2.8,-3,.97,1.25,3,.12,wood)
        for k in [-1,1]:
            box('Support',s*2.8,-3+k*1.31,.51,1,.1,.92,pine)
            box('Notebook',s*2.8,-3+k*.84,1.07,.61,.42,.08,pale)
    box('Help desk',0,2.9,.56,5,1,1,wood)
    box('Desktop',0,2.9,1.13,5.22,1.21,.16,pine)
    for k in [-1,1]:
        box('Reference book',k*.23,2.6,1.28,.46,.55,.13,pale,ry=-k*.14)
        box('Cover',k*.23,2.6,1.225,.5,.6,.05,brick,ry=-k*.14)
        form('Lamp base',k*1.97,2.87,[(1.21,.23,.23),(1.28,.06,.06),(1.71,.04,.04)],gold)
        box('Green shade',k*1.97,2.87,1.73,.66,.34,.19,'407961')
    box('File cabinet',0,6.61,1.14,5,1,2.2,wood)
    for j in range(7):
        for k in range(6):
            box('Drawer',(j-3)*.69,6.08,.29+.35*k,.65,.1,.31,pine)
            box('Pull',(j-3)*.69,6,.29+.35*k,.18,.09,.06,gold)
    entry(0)
    for s in [-1,1]:
        for x in [4.5,7,9.5]:pane(s*x,3.74,1.78,4.89)
        for x in [1.51,2.79]:
            front('Stone column',s*x,2.6,.45,5.2,accent,.99,.46)
            for z in [.47,4.97]:front('Capital',s*x,z,.68,.47,pale,.99,.66)
        front('Open book',s*.57,4.02,1.14,1.02,pale,.24,.16,-s*.23)
        front('Binding',s*.57,3.5,1.2,.084,wood,.32,.17,-s*.23)
    canopy(0,6.89,5.29,1.53)
elif name=='Hardware':
    entry(0)
    for s in [-1,1]:
        for x in [3.31,7.94]:pane(s*x,2.12,3.84,1.76)
        for x in [1.46,6,10.26]:front('Timber',s*x,1.72,.17,3.44,pine,.97,.17)
        front('Hammer shaft',s*6.52,4.9,.13,1.44,pine,.27,.12,.78)
        front('Hammer shaft',s*6.52,4.9,.13,1.44,pine,.24,.12,-.78)
        for k in [-1,1]:front('Hammer head',s*6.52+k*.43,5.33,.66,.27,iron,.3,.16,k*.78)
        for k in range(4):front('Planks',s*5.71,.11+k*.22,6.8,.19,pine if k%2 else wood,.39,.48)
    canopy(0,21,3.49,1.14,wood)
elif name in ('Apartments','Riverside'):
    entry(0)
    for x in [-X*.71,-X*.32,X*.32,X*.71]:
        for h in [2,4.7,7.15] if name=='Apartments' else [2,5.69]:pane(x,h,1.86,1.61)
    if name=='Apartments':
        for s in [-1,1]:
            for z in [3.47,5.98]:balcony(s*4.04,6.04,z)
        form('Water tower',3,1,[(H+.31,1.03,1.03),(H+2.34,1.03,1.03),(H+2.82,.14,.14)],wood,12)
        for z in [.73,2.26]:form('Band',3,1,[(H+z,1.07,1.07),(H+z+.12,1.07,1.07)],iron,12)
    else:
        balcony(0,W-.94,4.27)
        for s in [-1,1]:
            hood(5.7*s,8.2,3.36);front('Support',s*1.5,2.09,.22,4.18,wood,1,.22)
        chimney(-6,3,2.1)
    canopy(0,3,3.2)
elif home:
    pair=W>12
    for center in ([-4,4] if pair else [0]):
        entry(center)
        for s in [-1,1]:
            x=center+s*2.46
            pane(x,2,1.48,1.55,name!='House3')
            if name in ['House3','SouthsideHomes','House1']:
                front('Planter',x,1.02,1.83,.32,wood,.37,.43)
                for j in range(6):front('Leaves',x-.71+j*.27,1.23,.28,.21,'66824C',.4,.31,j*.18)
        if pair or name in ['House2','House5']:
            pane(center,H-1.29 if not pair else 4.38,1.57,1.12)
        if name=='House3':hood(center,7.65,3.32)
        else:
            canopy(center,7.36,3.2,1.12,paint if name=='House2' else accent)
            for s in [-1,1]:
                front('Porch post',center+s*3.47,1.56,.15,3.12,wood,1.05,.16)
                railing(center+s*2.36,-Y-1.05,0,2.27)
        if name in ['HillsideHomes','House2']:chimney(center+2.9,1.5,1.44)
        if name in ['House4','SouthsideHomes']:
            for k in range(5):front('Gable stud',center+(k-2)*1.34,H+.35,.13,.7,wood,.08)
            for s in [-1,1]:front('Beam',center+s*3.55,H/2,.14,H,wood,.08)
    if name=='House1':form('Stove pipe',-2,2,[(H,.16,.16),(H+2.3,.16,.16),(H+2.4,.23,.23)],iron)
    if name in ['House4','House5']:
        y=0 if name=='House4' else -Y*.68
        z=H+2.46
        box('Roof lantern',0,y,z,1.91,1.78,1.23,paint)
        box('Gable light',0,y-.91,z,1.37,.073,.71,glass)
        box('Cap',0,y,z+.66,2.33,2.13,.21,iron)
    if name=='House5':logs(-2.6,4)
elif name in ['AutoParts','Marina']:
    entry(0)
    for s in [-1,1]:
        x=X*.59*s
        pane(x,2.29,X*.66,2.09)
        hood(x,X*.78,3.89)
        disc('Wheel' if name=='AutoParts' else 'Life ring',x,H-1.21,.89,black if name=='AutoParts' else rust)
        disc('Hub',x,H-1.21,.54,zinc if name=='AutoParts' else paint,.34)
        if name=='AutoParts':
            disc('Hubcap',x,H-1.21,.19,black,.36)
            for k in range(4):
                z=.16+.31*k
                form('Tires',x,-Y-.63,[(z-.14,.49,.49),(z+.14,.49,.49)],black,12)
        else:
            for k in range(4):
                t=k*pi/2
                front('Rescue tape',x+.7*cos(t),H-1.21+.7*sin(t),.35,.24,pale,.37,.05,t)
    canopy(0,2.7,3.22)
    if name=='Marina':
        form('Beacon',0,0,[(H+1,1,1),(H+3.6,.73,.73),(H+4.65,.73,.73)],pale)
        form('Beacon band',0,0,[(H+3.56,.78,.78),(H+4.48,.78,.78)],glass)
        form('Beacon cap',0,0,[(H+4.54,1,1),(H+5.23,.11,.11)],rust)
elif factory:
    count={'Warehouse':2,'Speedway':3,'VillageStore':1,'Freight':5,'WestDepot':3,'Sawmill':3}[name]
    span=W/count
    for i in range(count):
        x=-X+span*(i+.5)
        if x in openings:
            entry(x)
            canopy(x,2.8,3.1)
            continue
        dock(x,min(span*.73,7),min(H-2.16,5.2))
        if H>8:pane(x,H-2.78,span*.71,.91)
        if name=='Freight':
            for s in [-1,1]:
                for j in range(5):front('Safety stripe',x+s*3.91,.41+j*.53,.33,.23,gold,.18,.15,.3)
    if name=='Sawmill':
        logs(-11.3,8)
        for s in [-1,1]:
            x=s*7.1
            form('Stack',x,5,[(H,.87,.87),(H+5.51,.56,.56)],iron,12)
            for k in range(2):form('Stack band',x,5,[(H+4+k,.67,.67),(H+4.28+k,.67,.67)],accent,12)
    if name=='VillageStore':
        front('Rail',0,3.61,W*.76,.18,iron,.67,.24)
        for s in [-1,1]:front('Sliding panel',s*4.64,1.53,1.78,3.06,wood,.19,.19)
    for i in range(count+1):
        x=-X+.28+i*(W-.56)/count
        if any(abs(x-door)<1.04 for door in openings):continue
        front('Girder',x,(H-1.67)/2,.23,H-1.67,wood if name=='Sawmill' else edge,.15,.21)
    if name=='Speedway':
        for i in range(48):
            for j in range(2):front('Checks',i*.5-X+.25,H-.25+.25*j,.5,.25,iron if (i+j)%2 else pale,.28,.035)
        box('Timing booth',0,-Y+3,H+1.55,8,4.82,2.5,paint)
        box('Race control',0,-Y+.53,H+1.87,7.64,.22,1.31,glass)
        box('Control roof',0,-Y+3,H+2.9,8.7,5.48,.2,iron)
        for i in range(-3,4):box('Frame',i,-Y+.40,H+1.87,.07,.09,1.32,iron)
    if name=='WestDepot':
        for i in [-1,0,1]:
            for s in [-1,1]:front('Rafter',i*9+s*1.6,H+.55,3.4,.17,iron,.18,.14,s*.25)
elif name=='VillageMill':
    entry(0)
    for s in [-1,1]:
        pane(s*3.25,2,2,1.59)
        front('Mill beam',s*4.8,H/2,.32,H,wood,.16,.26)
    for i in range(4):
        t=i*pi/2+.51
        front('Rotor arm',2.16*cos(t),5.62+2.16*sin(t),4.39,.19,wood,.67,.22,-t)
        front('Sail',2.75*cos(t)-.46*sin(t),5.62+2.75*sin(t)+.46*cos(t),3.1,.77,accent,.66,.09,-t)
    disc('Rotor hub',0,5.62,.47,iron,.83)
elif name=='Lookout':
    for s in [-1,1]:
        for t in [-1,1]:
            box('Leg',s*2.37,t*2.37,4,.37,.37,8,wood)
            box('Foot',s*2.37,t*2.37,.36,.61,.61,.72,base)
            for z in [6.05]:
                box('Brace',0,s*2.36,z,6.14,.17,.18,pine,ry=t*.69)
                box('Brace',s*2.36,0,z,.17,6.14,.18,pine,rx=t*.69)
    fit_out()
    box('Platform',0,0,8,6,6,.25,iron)
    for s in [-1,1]:
        railing(0,s*2.9,8,5.85)
        for t in [-1,1]:box('Post',s*2.26,t*2.26,9.58,.17,.17,3,iron)
    roof(6,6,11,1.37,edge)
elif name=='Grandstand':
    fit_out()
    for k in range(9):
        y=-4+k
        for i in [-1,1]:
            box('Tier',i*9.88,y,.21+k*.216,10.24,1,.42+k*.432,base)
            x=i*9.88
            box('Seat',x,y,.59+k*.432,8.96,.55,.14,paint if k%3 else accent)
            box('Seat back',x,y+.26,.81+k*.432,8.96,.11,.5,paint if k%3 else accent)
    for x in [-14.6,-5,5,14.6]:
        box('Support',x,4.18,4,.28,.28,8,iron)
        box('Cantilever',x,.15,7.76,.21,8.96,.24,edge)
        box('Brace',x,2.5,6.34,.18,4.35,.22,iron,rx=-.67)
    box('Canopy',0,0,8.07,31,9.65,.29,edge)
    box('Fascia',0,-4.8,7.99,31,.2,.59,paint)
    for side in [-1,1]:railing(side*9.88,-4.42,0,10.24)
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

