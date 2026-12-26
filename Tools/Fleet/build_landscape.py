"""Blender 4.3 bpy. Run from the Unity project directory."""
from pathlib import Path
from math import sin, cos, pi
import bpy
from mathutils import Vector
import bmesh, random, struct, gzip, base64

output=Path('../BlenderModels/Landscape').resolve()
output.mkdir(parents=True,exist_ok=True)
rng=random.Random(379)
tau=2*pi
def start():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    global data
    data=bytearray(struct.pack('<fff',1,1,1))

def part(label,v,f,color):
    m=bpy.data.meshes.new(label)
    m.from_pydata(v,[],f)
    m.update()
    o=bpy.data.objects.new(label,m)
    bpy.context.scene.collection.objects.link(o)
    mat=bpy.data.materials.get(color) or bpy.data.materials.new(color)
    mat.diffuse_color=tuple((c/255)**2.2 for c in bytes.fromhex(color))+(1,)
    m.materials.append(mat)
    m.calc_loop_triangles()
    for tri in m.loop_triangles:
        data.extend(bytes.fromhex(color))
        for i in reversed(tri.vertices):
            x,y,z=m.vertices[i].co
            data.extend(struct.pack('<3h',round(x*1000),round(z*1000),round(y*1000)))

def save(key):
    (Path('Assets/Resources')/('County'+key+'.txt')).write_bytes(base64.b64encode(gzip.compress(data,mtime=0)))
    bpy.ops.wm.save_as_mainfile(filepath=str(output/(key+'.blend')))

def branch(a,b,r,t,col):
    q=(Vector(b)-Vector(a)).to_track_quat('Z','Y')
    v=[Vector(p)+q@Vector((rad*cos(i*tau/7),rad*sin(i*tau/7),0))
       for p,rad in [(a,r),(b,t)] for i in range(7)]
    part('Bark',v,[(i,(i+1)%7,7+(i+1)%7,i+7) for i in range(7)]+[tuple(range(7,14))],col)

def clump(p,scale,col,detail=1):
    bm=bmesh.new()
    bmesh.ops.create_icosphere(bm,subdivisions=detail,radius=1)
    bm.verts.index_update()
    v=[tuple(a+b*c*rng.uniform(.81,1.22) for a,b,c in zip(p,scale,u.co)) for u in bm.verts]
    part('Crown',v,[tuple(u.index for u in f.verts) for f in bm.faces],col)
    bm.free()

def trees():
    for key,bark,palette in [
        ('Oak','62422F',['365635','52783B','789943','97AC54']),
        ('Birch','CBC5AC',['556C34','7C943C','A5AD48','C5B452']),
        ('Maple','664432',['823E25','AC5026','D2752C','E89F41']),
        ('Fir','573C2C',['173F37','225442','33694C','528252']),
        ('Spruce','54382D',['1F4242','2B5554','467069','68917D'])]:
        start()
        pine=key in ('Fir','Spruce')
        r=.17 if key=='Birch' else .235
        branch((0,0,-.14),(0,0,5.7 if pine else 4.15),r,.067,bark)
        for i in range(6):
            a=tau*i/6
            branch((0,0,.46),(.6*cos(a),.6*sin(a),-.04),r*.78,.047,bark)
        if key=='Birch':
            for i in range(10):
                h=.33+i*.28
                branch((0,0,h),(0,0,h+.056),.176-h*.024,.176-h*.024,'544F44')
        if pine:
            for k in range(5):
                h=1.44+k*.85
                w=(1.64-.24*k)*(1 if key=='Fir' else .82)
                v=[]
                for j in range(12):
                    a=j*tau/12+k*.62
                    radius=w*rng.uniform(.76,1.12)
                    v.append((radius*cos(a),radius*sin(a),h+rng.uniform(-.22,.18)))
                v.append((.12,-.04,h+2.04-.13*k))
                part('Needles',v,[(i,(i+1)%12,12) for i in range(12)]+[tuple(reversed(range(12)))],palette[min(3,k)])
                for j in range(4):
                    x,y,z=v[j*3]
                    clump((x*.69,y*.69,z+.17),(.43*w,.42*w,.42),palette[max(0,k-1)])
        else:
            for i in range(11):
                a=2.4*i
                w=(1.53-i*.08)*(.58 if key=='Birch' else 1)
                x,y=w*cos(a),w*sin(a)
                z=3.1+.22*i+rng.uniform(-.15,.15)
                branch((0,0,1.62+i*.16),(x,y,z),.116,.035,bark)
                clump((x,y,z),(1.08 if key!='Birch' else .73,.98,1.04),palette[min(3,i//3)],2 if i%3==0 else 1)
                clump((x*1.28,y*1.28,z+.48),(.74,.75,.68),palette[min(3,1+i//4)])
        save(key)
    start()
    for k in range(8):
        x=rng.uniform(-.57,.57)
        y=rng.uniform(-.35,.35)
        h=rng.uniform(.6,1.6)
        n=9
        v=[]
        for z,r in [(-.18,.82),(.36,.56),(.72,.33),(1,.081)]:
            for j in range(n):
                a=tau*j/n
                w=r*rng.uniform(.7,1.19)
                v.append((x+w*cos(a)+z*.19,y+w*sin(a),h*z*rng.uniform(.85,1.09)))
        for i,col in enumerate(['3E5440','565951','817C69','B5B19C']):
            part('Crag',v,[(i*n+j,i*n+(j+1)%n,(i+1)*n+(j+1)%n,(i+1)*n+j) for j in range(n)] if i<3 else [tuple(range(27,36))],col)
    save('Crag')

if __name__=='__main__':
    trees()

