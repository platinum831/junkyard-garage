"""Run with Blender bpy. Coordinates match the county road centre lines."""
import sys
from pathlib import Path
sys.dont_write_bytecode=True
sys.path.insert(0,str(Path(__file__).resolve().parent))
import build_landscape as kit
from math import pi, cos, sin
asphalt='42454A'
edge='DAD9C3'
gold='E6B452'
def quad(x,y,w,d,h,c):
    kit.part('Surface',[(x+a*w,y+b*d,h) for a,b in [(-.5,-.5),(.5,-.5),(.5,.5),(-.5,.5)]],[(0,1,2,3)],c)

def bands():
    yield 0,12,.012,'857F70'
    yield 0,11.38,.016,'625E56'
    yield 0,10.92,.019,asphalt
    for s in [-1,1]:
        yield s*5,.135,.026,edge
        yield s*5.65,.085,.022,'ACA188'
        yield s*.125,.098,.026,gold
        for d in [1.48,3.28]:
            yield s*d,.51,.021,'3B3E42'

kit.start()
for x,w,h,c in bands():quad(x,0,w,8,h,c)
for s in [-1,1]:
    for k in range(6):
        quad(s*5.81,k*1.28-3.21,.13,.33,.017,'9E9482' if k%2 else '746E64')
    quad(s*.125,0,.14,.21,.029,'FFE7A4')
kit.save('Blacktop')

for key in ['Junction','Turnoff']:
    kit.start()
    quad(0,0,12,12,.019,asphalt)
    for i in range(4):
        if i==3 and key=='Turnoff':
            for x,w,h,c in bands():
                if x< -4:quad(x,0,w,12,h,c)
            continue
        for j in range(10):
            t=j*.91-4.095
            if i%2:quad(4.85 if i==1 else -4.85,t,1.22,.39,.025,edge)
            else:quad(t,4.85 if i==0 else -4.85,.39,1.22,.025,edge)
    kit.save(key)

kit.start()
# Tangents at (10,16) and (-16,-10), radius 26, local origin in a 32 m tile.
for x,w,h,c in bands():
    v=[]
    for j in range(33):
        a=j*pi/64
        for r in [26+x-w/2,26+x+w/2]:
            v.append((r*cos(a)-16,16-r*sin(a),h))
    kit.part('Bank',v,[(j,j+2,j+3,j+1) for j in range(0,64,2)],c)
kit.save('Sweep')

