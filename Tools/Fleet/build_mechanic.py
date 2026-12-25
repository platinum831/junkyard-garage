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
    ob.vertex_groups.new(name=bone).add(list(range(len(v))),1,'REPLACE')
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
rust='BE542B'; amber='E58A35'; trim='EAC897'; dark='232930'; pant='394750'; seam='52606A'
hide='72432B'; leather='935938'; sole='1B2025'; metal='A7B2AF'; skin='B87550'; hair='43291F'; pack='536046'; lid='74805D'
form('Cargo waist',0,0,[(.787,.16,.099),(.86,.176,.122),(.96,.152,.11)],pant)
form('Canvas jacket',0,0,[(.939,.171,.123),(1.015,.179,.129),(1.09,.158,.115),(1.26,.208,.14),(1.367,.216,.119),(1.421,.104,.09)],rust)
form('Belt',0,0,[(.912,.177,.126),(.968,.178,.126)],hide)
box('Buckle',0,-.13,.94,.077,.016,.044,metal)
box('Zipper',0,-.136,1.183,.013,.012,.397,dark)
form('Neck',0,0,[(1.38,.069,.069),(1.524,.074,.07)],skin)
form('Raised collar',0,0,[(1.366,.111,.109),(1.444,.122,.12),(1.46,.108,.1)],dark)
form('Canvas collar',0,0,[(1.38,.119,.12),(1.42,.125,.122)],rust)
# Faceted head with a clipped jaw and an undercut
form('Face',0,-.01,[(1.455,.064,.069,-.026),(1.50,.094,.099,-.013),(1.583,.115,.121),(1.68,.114,.115),(1.723,.083,.09)],skin,12)
form('Beard',0,-.008,[(1.437,.058,.07,-.04),(1.48,.094,.107,-.02),(1.525,.108,.124,-.004)],hair,12)
form('Hair',0,.03,[(1.538,.103,.094),(1.645,.119,.109),(1.68,.102,.087)],hair,12)
box('Nose',0,-.137,1.554,.032,.038,.048,'A76344',-.25)
box('Moustache',0,-.144,1.525,.084,.013,.016,hair)
box('Mouth',0,-.143,1.507,.053,.008,.006,'271D19')
form('Workshop cap',0,.001,[(1.658,.127,.145),(1.69,.129,.147),(1.766,.109,.116),(1.79,.061,.068)],dark,12)
form('Cap seam',0,.001,[(1.66,.13,.147),(1.674,.13,.147)],rust,12)
box('Visor',0,-.157,1.654,.224,.125,.015,dark,.12)
box('Cap badge',0,-.144,1.709,.075,.012,.038,amber,-.28)
box('Badge stripe',0,-.152,1.71,.047,.009,.009,dark,-.28)
for s in [-1,1]:
    box('Ear',s*.114,.002,1.56,.03,.046,.064,skin)
    box('Sideburn',s*.104,-.041,1.56,.022,.031,.094,hair)
    box('Brow',s*.054,-.129,1.626,.065,.016,.015,hair,0,-s*.11,s*.18)
    box('Eye',s*.052,-.132,1.599,.026,.012,.014,'262124',0,0,s*.18)
    box('Chest pocket',s*.083,-.135,1.209,.11,.022,.103,'9E4125',0,0,s*.15)
    box('Flap',s*.083,-.151,1.25,.112,.018,.031,rust)
    box('Stud',s*.083,-.162,1.247,.012,.006,.012,metal)
    box('Harness',s*.147,-.106,1.282,.042,.047,.239,dark,.14,s*.13)
    box('Harness buckle',s*.147,-.134,1.282,.052,.018,.041,metal)
    box('Harness web',s*.147,-.144,1.282,.036,.006,.023,dark)
    box('Shoulder strap',s*.157,.005,1.389,.057,.198,.042,dark)
    box('Tool pouch',s*.181,-.015,.905,.065,.113,.122,leather)
    box('Pouch lip',s*.186,-.015,.944,.07,.123,.038,hide)
# Removable-looking field kit with external spanner and canvas rolls
form('Field kit',0,.173,[(.995,.132,.059),(1.04,.17,.092),(1.335,.17,.092),(1.401,.133,.066)],pack)
box('Outer pocket',0,.27,1.145,.236,.058,.174,lid)
box('Outer flap',0,.306,1.205,.245,.026,.051,pack)
box('Pack lid',0,.246,1.326,.296,.059,.088,lid,.14)
box('Pack roll',0,.174,1.402,.223,.11,.04,leather)
box('Reflector',0,.28,1.326,.138,.009,.025,amber)
for s in [-1,1]:
    box('Compression strap',s*.092,.302,1.15,.022,.017,.189,dark)
    box('Clip',s*.092,.316,1.16,.036,.015,.039,metal)
    box('Bedroll strap',s*.081,.174,1.403,.025,.129,.046,hide)
    box('Side pocket',s*.176,.186,1.122,.067,.106,.157,pack)
box('Wrench',.18,.206,1.26,.029,.021,.168,metal)
for s in [-1,1]:box('Jaw',.18+s*.023,.206,1.343,.022,.023,.048,metal,0,s*.24)
form('Torch',-.171,.19,[(1.165,.027,.027),(1.27,.027,.027),(1.29,.04,.04),(1.335,.04,.04)],dark)
form('Torch ring',-.171,.19,[(1.28,.034,.034),(1.294,.04,.04)],amber)
bones=[('spine',(0,0,.89),(0,0,1.4),None)]
for side,s in [('.L',-1),('.R',1)]:
    x=.108*s;u=.261*s
    bones.extend([('thigh'+side,(x,0,.858),(x,0,.473),'spine'),('shin'+side,(x,0,.473),(x,0,.112),'thigh'+side),('foot'+side,(x,0,.112),(x,-.13,.06),'shin'+side),('upper_arm'+side,(u,0,1.326),(u,0,1.036),'spine'),('forearm'+side,(u,0,1.036),(u,0,.766),'upper_arm'+side),('hand'+side,(u,0,.766),(u,0,.687),'forearm'+side)])
    bone='thigh'+side
    form('Trouser leg',x,0,[(.434,.075,.075),(.515,.085,.098),(.645,.097,.104),(.803,.097,.112),(.863,.077,.093)],pant)
    box('Cargo pocket',x+s*.088,.002,.661,.044,.139,.161,seam)
    box('Cargo flap',x+s*.104,.002,.722,.031,.153,.048,pant)
    box('Button',x+s*.121,.002,.717,.006,.018,.016,metal)
    bone='shin'+side
    form('Shins',x,0,[(.154,.073,.071),(.231,.084,.091),(.267,.074,.074),(.364,.087,.091),(.456,.081,.085),(.51,.068,.069)],pant)
    form('Knee strap',x,0,[(.396,.087,.099),(.426,.087,.099)],sole)
    form('Knee guard',x,-.078,[(.37,.048,.021),(.406,.069,.042),(.493,.068,.039),(.523,.045,.022)],dark)
    box('Knee plate',x,-.117,.451,.08,.013,.054,seam)
    bone='foot'+side
    form('Safety boot',x,-.045,[(.021,.091,.147),(.084,.09,.145),(.12,.081,.101,.031),(.185,.079,.081,.046)],hide)
    form('Sole',x,-.045,[(.001,.091,.146),(.04,.095,.151)],sole)
    box('Toe protection',x,-.164,.068,.132,.066,.059,dark)
    for k in range(3):box('Laces',x,-.113+k*.019,.112+.017*k,.087,.015,.013,leather,-.55)
    bone='upper_arm'+side
    form('Jacket sleeve',u,0,[(.994,.065,.069),(1.08,.072,.077),(1.255,.083,.091),(1.333,.084,.092),(1.383,.05,.063)],rust)
    form('Hi vis band',u,0,[(1.148,.079,.086),(1.18,.08,.088)],trim)
    box('Service patch',u+.081*s,0,1.265,.013,.092,.077,dark)
    for k in [-1,1]:box('Patch bars',u+.089*s,0,1.265+k*.014,.008,.06,.009,amber)
    bone='forearm'+side
    form('Sleeve fold',u,0,[(.834,.059,.06),(.91,.074,.08),(.968,.078,.082),(1.031,.07,.075),(1.069,.054,.062)],rust)
    form('Cuff',u,0,[(.804,.056,.056),(.858,.066,.066)],dark)
    form('Glove',u,0,[(.681,.035,.046),(.702,.046,.066),(.76,.048,.067),(.822,.05,.053)],leather)
    box('Knuckle shield',u+s*.043,-.004,.742,.014,.088,.051,dark)
    box('Thumb',u-s*.026,-.057,.752,.047,.05,.081,hide,-.27)
    for k in range(3):box('Grip',u,-.032+k*.033,.692,.066,.024,.033,hide)
# Rig and pack the flat-shaded triangle stream for the Unity runtime.
arm=b.data.armatures.new('Yard rig')
rig=b.data.objects.new('Mechanic',arm);scene.collection.objects.link(rig)
b.context.view_layer.objects.active=rig;rig.select_set(True)
b.ops.object.mode_set(mode='EDIT')
for name,head,tail,parent in bones:
    j=arm.edit_bones.new(name);j.head=head;j.tail=tail
    if parent:j.parent=arm.edit_bones[parent]
b.ops.object.mode_set(mode='OBJECT')
buf=bytearray()
for name,head,tail,parent in bones:
    buf.extend(struct.pack('<3f',head[0],head[2],-head[1]))
for ob in parts:
    ob.parent=rig
    ob.modifiers.new('Rig','ARMATURE').object=rig
    me=ob.data;me.calc_loop_triangles()
    index=arm.bones.find(ob.vertex_groups[0].name)
    assert arm.bones[index].name==bones[index][0]
    for tri in me.loop_triangles:
        buf.extend(bytes([index])+bytes.fromhex(me.materials[0].name))
        for j in tri.vertices:
            x,y,z=me.vertices[j].co
            buf.extend(struct.pack('<3h',round(x*1000),round(z*1000),round(-y*1000)))
Path('Assets/Resources/YardMechanic.txt').write_bytes(base64.b64encode(gzip.compress(buf,mtime=0)))
print('TRIANGLES',(len(buf)-156)//22)
scene.render.engine='CYCLES';scene.cycles.samples=6;scene.cycles.use_denoising=True
scene.render.resolution_x=540;scene.render.resolution_y=780;scene.render.resolution_percentage=100
scene.world=b.data.worlds.new('Studio');scene.world.color=(.32,.35,.41)
def aim(o,at=(0,0,.91)):o.rotation_euler=(Vector(at)-o.location).to_track_quat('-Z','Y').to_euler()
for pos,w in [((3,-4,5),470),((-3,2,4),540),((-1,-3,2),130)]:
    b.ops.object.light_add(type='AREA',location=pos);light=b.context.object;light.data.energy=w;light.data.size=3;aim(light)
b.ops.mesh.primitive_plane_add(size=100);b.context.object.data.materials.append(mat('68757E'))
b.ops.object.camera_add(location=(2,-5,1.84));cam=b.context.object;scene.camera=cam
cam.data.type='ORTHO';cam.data.ortho_scale=2.06;aim(cam)
b.ops.object.select_all(action='DESELECT');rig.select_set(True);b.context.view_layer.objects.active=rig
scene.render.filepath='//MechanicFront.png'
b.ops.wm.save_as_mainfile(filepath=str(Path('Logs/YardMechanic.blend').resolve()))
for side,pos in [('Front',(2,-5,1.84)),('Rear',(-2,5,1.84))]:
    cam.location=pos;aim(cam)
    scene.render.filepath=str(Path('Logs/Mechanic'+side+'.png').resolve())
    b.ops.render.render(write_still=True)

