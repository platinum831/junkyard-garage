"""Run with Blender 4.3 bpy from the project root."""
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
bone='spine'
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
# One Blender unit is one metre. Bay door clearance is 6.2 x 4.34.
rust='B84E29'; gold='F2A640'; iron='263139'; edge='465864'; pale='E2D3AD'
blue='305261'; wall='9DA7A2'; base='686F6D'; glass='395568'; light='FFE1A0'
def export(key):
    # Swap the vertical and depth axes, then reverse winding for Unity.
    data=bytearray()
    for ob in parts:
        me=ob.data;me.calc_loop_triangles()
        for tri in me.loop_triangles:
            data.extend(bytes.fromhex(me.materials[0].name))
            for i in reversed(tri.vertices):
                x,y,z=me.vertices[i].co
                data.extend(struct.pack('<3h',round(1000*x),round(1000*z),round(1000*y)))
    print(key,len(data)//21)
    Path('Assets/Resources/'+key+'.txt').write_bytes(base64.b64encode(gzip.compress(data,mtime=0)))
    parts.clear()

box('Ceiling',0,0,6,17,20,.1,edge)
box('Rear wall',0,10,3,17,.1,6,wall)
box('Header',0,-10,5.18,6.2,.14,1.68,wall)
for s in [-1,1]:
    box('Side',s*8.5,0,3,.1,20,6,wall)
    box('Front wing',s*5.8,-10,3,5.4,.13,6,wall)
    box('Side skirt',s*8.5,0,.93,.25,20,1.86,blue)
    box('Side stripe',s*8.5,0,1.9,.28,20,.105,gold)
    box('Wing skirt',s*5.8,-10,.93,5.4,.22,1.86,blue)
    box('Wing trim',s*5.8,-10,1.9,5.4,.24,.105,gold)
    box('Sill',s*5.8,-10,.16,5.4,.36,.32,base)
    box('Foundation',s*8.5,0,.16,.36,20,.32,base)
    # Standing seam roof with wide eaves and exposed ridge.
    slope=math.atan(.21)
    box('Roof',s*4.48,0,7.04,9.2,21,.18,edge,ry=s*slope)
    for i in range(-10,11):
        box('Roof rib',s*4.48,i,7.145,9.2,.075,.052,iron,ry=s*slope)
    box('Rain gutter',s*8.98,0,6.07,.21,21,.24,iron)
    box("Eave closure",s*8.5,0,6.08,.16,20,.22,iron)
    for y in [-10,10]:
        mesh('Gable',[(0,y,7.98),(s*8.5,y,6.17),(0,y,6)],[(0,1,2),(2,1,0)],blue)
        box('Bargeboard',s*4.48,y*1.049,7.04,9.21,.14,.25,rust,ry=s*slope)
        box('Corner column',s*8.41,y,3,.39,.46,6.12,iron)
        box('Foot',s*8.41,y,.54,.48,.52,1.08,edge)
        for z in [.48,.78]:box('Guard paint',s*8.41,y,z,.49,.54,.12,gold)
        box('Downpipe',s*8.8,y*.93,3.04,.14,.14,6.08,edge)
        for z in [.4,2.4,4.6]:box('Clip',s*8.72,y*.93,z,.37,.19,.08,iron)
    for i in range(-16,17):
        box('Rib',s*8.571,i*.595,3.98,.052,.055,4,base)
    for i in range(9):
        box('Front rib',s*(3.5+i*.56),-10.079,3.99,.045,.045,4,base)
    for i in range(-3,4):
        y=i*2.52
        box('Window casing',s*8.63,y,4.17,.12,2.31,1.54,iron)
        box('Tinted glass',s*8.7,y,4.17,.04,2.15,1.37,glass)
        for dz in [-.37,.36]:
            box('Reflection',s*8.725,y,4.17+dz,.019,2.11,.59,'547482' if dz>0 else '42606B')
        box('Mullion',s*8.75,y,4.17,.07,.06,1.42,iron)
        box('Transom',s*8.75,y,4.17,.07,2.21,.07,iron)
        box('Sill',s*8.72,y,3.38,.27,2.43,.09,edge)
    x=s*6.13
    box('Window frame',x,-10.14,3.15,3.3,.14,1.8,iron)
    for col in range(-1,2):
        for row in [-1,1]:
            box('Workshop glass',x+col*1.05,-10.22,3.15+row*.41,.98,.04,.75,glass if row<0 else '65838A')
    box('Front sill',x,-10.25,2.22,3.5,.42,.11,edge)
    box('Window hood',x,-10.42,4.22,3.72,1,.13,rust,.17)
    box('Hood edge',x,-10.91,4.12,3.73,.1,.16,iron)
    for k in [-1,1]:
        box('Hood stay',x+k*1.46,-10.43,3.94,.083,.78,.085,edge,-.44)
    box('Door surround',s*3.19,-10.14,2.22,.18,.31,4.44,rust)
    box('Door track',s*3.34,-10.14,2.22,.1,.19,4.44,iron)
    for i in range(4):
        box('Hazard',s*3.19,-10.303,.3+i*.41,.18,.024,.18,gold)
    for k in range(3):
        box('Gable vent',0,s*10.06,6.42+k*.26,3.1-k*.64,.16,.14,iron)
    box('Tie beam',0,s*10.08,6.015,17,.26,.28,iron)
    box('Ridge brace',s*2.91,-10.09,6.73,.145,.18,1.41,edge)
    box('Lamp bracket',s*3.2,-10.41,5.93,.074,.79,.075,iron)
    box('Sign lamp',s*3.2,-10.79,5.86,.59,.33,.15,edge)
    box('Lens',s*3.2,-10.79,5.77,.48,.27,.044,light)
box('Ridge',0,0,8.06,.34,21.22,.16,iron)
box('Rear skirt',0,10.09,.93,16.8,.13,1.86,blue)
box('Rear trim',0,10.09,1.9,16.8,.14,.1,gold)
box('Sign border',0,-10.15,5.22,11.27,.2,1.15,rust)
box('Face',0,-10.25,5.22,11,.1,.96,iron)
export('FoundryBay')
# Bench tops line up with the first-person tool rack at 1.16 metres.
for s in (-1,1):
    x=7.75*s
    box('Counter rail',x,0,1.055,1.23,7.9,.09,iron)
    for j in range(4):
        box('Oak plank',x+s*(j-1.5)*.31,0,1.126,.305,7.9,.059,['976139','A87044','98653F','B57E50'][j])
    box('Steel nosing',s*7.125,0,1.095,.042,7.92,.117,edge)
    box('Skirting',s*8.32,0,1.235,.065,7.92,.154,edge)
    for y in [-3.84,-1.87,0,1.87,3.84]:
        for a in [-1,1]:
            box('Angle leg',x+a*.49,y,.54,.097,.11,1.06,iron)
            box('Leveling foot',x+a*.49,y,.047,.15,.16,.09,base)
        box('Stretcher',x,y,.18,1.05,.1,.1,edge)
    box('Shelf',x,0,.19,1.05,7.74,.068,edge)
    for j in [-3,-1,1,3]:
        y=j*.955
        if (s,j) in [(-1,-1),(1,-3)]:
            for k in range(-1,2):
                box('Parts bin',x,y+k*.5,.374,.92,.447,.3,blue)
                box('Rim',x,y+k*.5,.526,.94,.46,.032,edge)
                box('Label',s*7.282,y+k*.5,.4,.025,.23,.071,pale)
            continue
        box('Drawer case',x,y,.613,1.04,1.73,.788,iron)
        for k in range(4):
            z=.329+.19*k
            box('Drawer',s*7.204,y,z,.062,1.63,.17,rust if j==1 else blue)
            box('Recess',s*7.169,y,z+.029,.023,1.31,.068,iron)
            box('Pull',s*7.147,y,z+.051,.039,1.29,.025,'B7BDB3')
            box('Tag',s*7.166,y-.55,z-.045,.02,.18,.047,pale)
    for y in [-3.8,3.8]:
        box('Corner guard',s*7.095,y,1.094,.028,.26,.122,gold)
# Replace the old freestanding test fixtures with clear counters and built-in drawers.
export('FoundryBenches')
# Studio preview substitutes for the game's animated shutter and dynamic lettering.
box('Door',0,-9.78,2.17,6.19,.1,4.34,edge)
for j in range(14):box('Slat',0,-9.85,.15+j*.31,6.19,.055,.26,edge if j!=3 else gold)
b.ops.object.text_add(location=(0,-10.32,5.22),rotation=(pi/2,0,0))
o=b.context.object;o.data.body='JUNKYARD GARAGE   /   01';o.data.size=.72;o.data.align_x='CENTER';o.data.align_y='CENTER';o.data.materials.append(mat(gold))
b.ops.mesh.primitive_plane_add(size=300,location=(0,0,-.02));b.context.object.data.materials.append(mat('666C6E'))
scene.render.engine='CYCLES';scene.cycles.samples=5;scene.cycles.use_denoising=True
scene.render.resolution_x=960;scene.render.resolution_y=620;scene.render.resolution_percentage=100
scene.world=b.data.worlds.new('Studio');scene.world.color=(.55,.64,.73)
b.ops.object.light_add(type='SUN',location=(15,-18,26));sun=b.context.object;sun.data.energy=2.6;sun.data.angle=.18
sun.rotation_euler=(-sun.location).to_track_quat('-Z','Y').to_euler()
b.ops.object.camera_add(location=(17,-36,13));cam=b.context.object;scene.camera=cam
cam.rotation_euler=(Vector((0,-2,3))-cam.location).to_track_quat('-Z','Y').to_euler()
cam.data.lens=48
dest=Path('../BlenderModels/FoundryBay').resolve();dest.mkdir(exist_ok=True)
scene.render.filepath=str(dest/'Garage.png')
b.ops.wm.save_as_mainfile(filepath=str(dest/'Garage.blend'))
b.ops.render.render(write_still=True)

