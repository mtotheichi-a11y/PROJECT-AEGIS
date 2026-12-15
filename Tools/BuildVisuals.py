"""Generate original, flat-shaded Unity meshes. Standard library only, Y up, forward +Z."""
from math import sin, cos, pi
from random import Random
from pathlib import Path
import struct
models={}
steel='657885'; dark='1b2530'; black='10161d'; glass='234055'; light='b7c8ce'
cyan='45e7ff'; amber='ffad43'; red='ff4936'; white='ecf5f6'
def start(name):
    global faces
    faces=models[name]=[]
def face(col,*points):
    for i in range(1,len(points)-1):
        faces.append((col,points[0],points[i],points[i+1]))
def loft(col,rows):
    # Horizontal cross-sections, counterclockwise in XZ viewed from below.
    face(col,*rows[0])
    for a,b in zip(rows,rows[1:]):
        for i in range(len(a)):
            face(col,a[i-1],b[i-1],b[i],a[i])
    face(col,*reversed(rows[-1]))
def panel(x,y,z,w,d,b=.08):
    u,v=w/2,d/2
    b=min(b,u*.8,v*.8)
    return [(x+dx,y,z+dz) for dx,dz in [(-u+b,-v),(u-b,-v),(u,-v+b),(u,v-b),(u-b,v),(-u+b,v),(-u,v-b),(-u,-v+b)]]
def box(c,x,y,z,w,h,d):
    loft(c,[[(x+dx*w/2,y+dy*h/2,z+dz*d/2) for dx,dz in [(-1,-1),(1,-1),(1,1),(-1,1)]] for dy in [-1,1]])
def ring(x,y,z,r,d,n=16):
    return [(x+r*cos(i*2*pi/n),y,z+d*sin(i*2*pi/n)) for i in range(n)]
def car(k,l,paint):
    start('car'+str(k))
    f=l/2
    edge=['4b849f','a0a87e','ffae49','e74725'][k]
    box(black,0,.39,0,1.66,.25,l-.2)
    loft(paint,[panel(0,.35,0,1.66,l-.24,.19),panel(0,.55,0,1.93,l,.18),
                panel(0,.77,0,1.91,l-.02,.16),panel(0,.91,-.055,1.74,l-.22,.19)])
    y=[1.49,1.64,1.25,1.79][k]
    z=[-.13,.93,-.21,1.42][k]
    d=[2.5,1.76,2.55,1.56][k]
    top=[1.98,1.36,1.27,1.22][k]
    loft(glass,[panel(0,.88,z,1.76,d,.09),panel(0,y,z-.07,1.49,top,.16)])
    loft(paint,[panel(0,y-.02,z-.07,1.56,top+.085),panel(0,y+.085,z-.07,1.42,top-.06)])
    for side in (-1,1):
        for j in [-1,1]+([0] if k in (0,2) else []):
            loft(paint,[panel(.85*side,.88,z+j*(d/2-.10),.095,.115,.02),
                        panel(.73*side,y,z-.07+j*(top/2-.115),.093,.115,.02)])
        box(steel,side*.95,.41,0,.12,.08,1.52)
        box(edge,side*.956,.725,0,.014,.047,l-.45)
        box(dark,side*.955,.8,z,.055,.04,.22)
        box(dark,side*.96,.975,z+.42,.29,.085,.08)
        box(paint,side*1.07,1.026,z+.42,.18,.13,.15)
        box(light,side*1.07,1.03,z+.338,.14,.088,.02)
        for end in (-1,1):
            box(dark,side*.614,.651,f*end,.37,.183,.04)
            box(white if end==1 else red,side*.614,.67,(f+.023)*end,.31,.063,.029)
            box(amber,side*.744,.607,(f+.023)*end,.06,.035,.025)
        for axle in ([-1.49,-.48,1.47] if k==1 else [-1.61,1.59] if k==3 else [-1.16,1.15]):
            for i in range(9):
                a=(i+.5)*pi/9
                points=[]
                for x in [.9,1.045]:
                    for r,t in [(.42,i),(.48,i),(.48,i+1),(.42,i+1)]:
                        points.append((side*x,.403+r*sin(t*pi/9),axle+r*cos(t*pi/9)))
                face(dark,*(points[4:] if side<0 else points[4:][::-1]))
                for j in range(4):
                    m=(j+1)%4
                    q=[points[j],points[m],points[m+4],points[j+4]]
                    face(dark,*(q if side<0 else q[::-1]))
    for end in (-1,1):
        box(dark,0,.429,f*end,1.76,.152,.113)
        box(steel,0,.40,(f+.058)*end,.92,.07,.025)
    box(black,0,.67,f,.83,.26,.04)
    for i in range(-4,5):box(steel,.083*i,.67,f+.03,.031,.2,.025)
    box(edge,0,.683,-f,.74,.032,.048)
    if k==1:
        box(dark,0,1,-1,1.78,.26,2.21)
        for i in range(3):
            box(paint,0,1.19,-1.82+i*.7,1.72,.44,.67)
            for x in (-.58,.58):box(steel,x,1.42,-1.82+i*.7,.07,.04,.67)
    if k==2:
        for i in (-1,1):box(black,i*.55,.995,-1.75,.05,.22,.11)
        box(dark,0,1.12,-1.75,2,.07,.33)
    if k==3:
        loft(paint,[panel(0,.82,-.84,1.96,3.21),panel(0,2.12,-.84,1.96,3.21),panel(0,2.23,-.84,1.78,3.1)])
        for s in (-1,1):
            box(edge,s*.988,1.24,-.84,.025,.24,3.1)
            box(glass,s*.458,1.75,-2.455,.73,.46,.04)
            box(edge,s*.46,1.24,-2.458,.89,.24,.035)
            box(cyan,s*.64,2.24,-2.23,.38,.12,.24)
        box(dark,0,1.45,-2.473,.038,1.4,.03)
for i,(l,c) in enumerate([(3.74,'32658a'),(4.5,'66744e'),(4.03,'eb531c'),(4.88,'e2e8e8')]):car(i,l,c)
start('wheel')
# Axis X, both sides modelled. Rotation (x,y,z) -> (y,-x,z) preserves winding.
for c,profile in [(black,[(-.16,.33),(-.11,.397),(.11,.397),(.16,.33)]),(steel,[(-.167,.25),(.167,.25)]),(dark,[(-.18,.19),(.18,.19)]),(light,[(-.195,.078),(.195,.078)])]:
    loft(c,[ring(0,x,0,r,r,24) for x,r in profile])
for s in (-1,1):
    for j in range(8):
        a=j*pi/4
        box(light,.146*cos(a),s*.184,.146*sin(a),.045,.022,.045)
for j in range(24):
    a=j*pi/12
    box('222932',.39*cos(a),0,.39*sin(a),.039,.212,.039)
faces[:]=[(c,*[(y,-x,z) for x,y,z in pts]) for c,*pts in faces]
for k in range(3):
    start('pine'+str(k))
    rnd=Random(70+k)
    loft('44352d',[ring(0,-.15,0,.17,.17,7),ring(0,3.8,0,.08,.08,7)])
    for h in range(5):
        y=.65+h*.77; w=1.48-.231*h
        def tier(rise,width):
            pts=ring(0,y+rise,0,w*width,w*width,18)
            return [(x*(.79 if i%2 else 1),py+rnd.uniform(-.135,.135),z*(.79 if i%2 else 1)) for i,(x,py,z) in enumerate(pts)]
        skirt=tier(0,1)
        mid=tier(.38,.80)
        peak=tier(1.43,.04)
        for i in range(18):
            face('16342f' if h%2 else '205047',skirt[i-1],mid[i-1],mid[i],skirt[i])
            face('c5dbe2' if rnd.random()>.17 else '325450',mid[i-1],peak[i-1],peak[i],mid[i])
        face('192e29',*skirt)
        face('dbeaf3',*reversed(peak))
for k in range(4):
    start('ridge'+str(k))
    rnd=Random(k+311)
    n=21
    radii=[rnd.uniform(.66,1.14) for j in range(n)]
    drift=rnd.uniform(-.33,.33)
    for i in range(7):
        a=i/6
        row=[]
        for j,r in enumerate(radii):
            angle=2*pi*j/n
            radius=r*(1.02-a)
            row.append((radius*cos(angle)+a*drift,a*1.17-.17+rnd.uniform(-.07,.07)*(1-a),radius*sin(angle)+.11*a))
        if i:
            for j in range(n):
                cap=i>=6 or (i>=3 and rnd.random()<.30*(i-2))
                c=rnd.choice(['edf4f6','dbe3eb','bfcfdc']) if cap else rnd.choice(['4a5664','6d7886','808996'])
                face(c,last[j-1],row[j-1],row[j])
                face(c if i==6 or rnd.random()<.62 else '586879',last[j-1],row[j],last[j])
        last=row
    face(white,*reversed(last))
start('entry')
# Recessed portal opens towards +Z.
for s in [-1,1]:
    box(steel,s*1.12,1.26,.07,.27,2.52,.17)
    box(dark,s*1.12,1.25,.182,.194,2.32,.066)
    box(cyan,s*1.12,2.06,.22,.036,.61,.03)
    for i in range(4):box(amber,s*1.12,.28+i*.16,.22,.145,.05,.024)
    box(steel,s*1.26,2.66,.56,.052,.11,1.18)
    box(black,s*1.45,.42,1.06,.17,.84,.17)
    for i in range(2):box(amber,s*1.45,.54+i*.19,1.06,.18,.09,.18)
loft(dark,[panel(0,2.66,.59,3.12,1.32),panel(0,2.8,.59,3.28,1.44)])
box(cyan,0,2.74,1.308,2.81,.028,.024)
for x in [-.76,0,.76]:box(white,x,2.648,.68,.44,.03,.13)
start('solar')
for s in [-1,1]:
    box(steel,s*.73,.125,0,.06,.25,1.18)
box(dark,0,.26,0,2.31,.1,1.31)
for i in range(8):
    for j in range(4):box('254567' if (i+j)%3 else '30567a',-.99+.283*i,.32,-.48+.32*j,.265,.025,.298)
start('vent')
loft(steel,[panel(0,0,0,1.23,.94),panel(0,.64,0,1.23,.94)])
for i in range(7):box(dark,0,.09+i*.075,-.48,.93,.038,.045)
for s in [-1,1]:
    loft(dark,[ring(s*.3,.635,0,.265,.265),ring(s*.3,.66,0,.265,.265)])
    for i in range(-2,3):box(light,s*.30+i*.079,.666,0,.017,.022,.49-abs(i)*.055)
start('bay')
for s in [-1,1]:
    box(steel,s*.56,0,0,.055,1.12,.14)
    box(steel,0,s*.532,0,1.17,.064,.17)
box(dark,0,0,.04,.05,1,.08)
for j in range(3):box(steel,0,.58+j*.063,.116+j*.04,1.27,.035,.126)
for i,w in enumerate([.15,.18,.20,.215,.26,.22]):
    start('crest'+str(i))
    glow=[cyan,amber,red,'9bf748','ff803f','ba92ff'][i]
    for s in [-1,1]:
        for j in range([2,1,3,4,2,3][i]):
            x=s*(w*.84+j*.026)
            y=.025-j*.037
            dx=s*[.03,.095,.028,.14,.018,.21][i]
            dy=[.17,.083,.086,.165,.21,.03][i]*(1-j*.11)
            z=[-.047,-.21,.015,-.09,.036,-.16][i]
            loft(['39506c','394552','803b2f','385460','75634c','5a4882'][i],[
              panel(x,y-.05,0,.105,.15,.035),panel(x+dx*.38,y+dy*.43,z*.53,.088,.122,.025),
              panel(x+dx,y+dy,z,.018,.032,.006)])
            box(glow,x+dx,y+dy,z,.021,.022,.038)
        if i in (0,2,4):box(glow,s*w*.77,.012,w*.48,.023,.069,.023)
start('cargo')
for x in [-.86,0,.86]:
    loft('52665d',[panel(x,0,0,.8,1.01),panel(x,.48,0,.8,1.01),panel(x,.54,0,.72,.95)])
    for j in [-1,1]:box(dark,x+.25*j,.276,0,.06,.559,1.03)
    box(amber,x,.29,-.514,.22,.085,.025)
def export(path):
    with open(path,'wb') as f:
        f.write(struct.pack('<4sI',b'VIS1',len(models)))
        for key,tris in models.items():
            f.write(struct.pack('<B',len(key))+key.encode()+struct.pack('<I',len(tris)))
            for c,*vs in tris:
                f.write(bytes.fromhex(c)+bytes([205 if c in [cyan,red,amber,'9bf748','ff803f','ba92ff'] else 0]))
                f.write(struct.pack('<9f',*(n for p in vs for n in p)))
if __name__=='__main__':
    export(Path(__file__).resolve().parents[1]/'Assets/Resources/Nordpass/Visuals.bytes')
    print(len(models),'models,',sum(map(len,models.values())),'triangles')
