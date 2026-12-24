"""Планировка станции. Все размеры в метрах, координаты Unity."""
import random, math
random.seed(7)
H=3.4; DOOR_H=2.3
OBJ={}   # name -> dict(parts, pivot, parent, group, lod)
COL=[]   # (name, center, size, parent)
MARK=[]  # (name, pos)  -> пустышки: спавн, свет
ROOMS={ # x0,x1,z0,z1
 'Airlock':(-3,3,0,4),'Lobby':(-9,9,4,12),'Medical':(-21,-9,0,12),'Research':(9,21,0,12),
 'Corridor':(-21,21,12,15),'Generator':(-21,-7,15,30),'Operator':(-7,9,15,30),'Storage':(9,21,15,30)}

def obj(name, group='Props', pivot=None, parent=None, lod=False):
    if name not in OBJ: OBJ[name]=dict(parts=[],pivot=pivot,parent=parent,group=group,lod=lod)
    return name
def bx(o,c,s,m,det=False,fit=False):
    obj(o); OBJ[o]['parts'].append(('box',tuple(c),tuple(s),m,det,fit))
def cy(o,c,r,h,m,axis='y',det=False,seg=14):
    obj(o); OBJ[o]['parts'].append(('cyl',tuple(c),(r,h,axis,seg),m,det,False))
def col(name,c,s,parent=None): COL.append((name,tuple(c),tuple(s),parent))
def solid(o,c,s,m): bx(o,c,s,m); col(o,c,s)

# ---------- стены с проёмами ----------
def wall(name, axis, fixed, a0, a1, t=0.2, m='PaintPanel', openings=()):
    """axis='x': стена вдоль X при z=fixed. openings=(центр, ширина, низ, верх, тип)."""
    def piece(i,u0,u1,y0,y1):
        if u1-u0<1e-3 or y1-y0<1e-3: return
        c=[0,(y0+y1)/2,0]; s=[0,y1-y0,0]; k=0 if axis=='x' else 2
        c[k]=(u0+u1)/2; s[k]=u1-u0; c[2-k]=fixed; s[2-k]=t
        n=f'{name}_{i:02d}'; obj(n,'Architecture'); solid(n,c,s,m)
    cur=a0-t/2; i=0
    for (u,w,lo,hi,kind) in sorted(openings):
        piece(i,cur,u-w/2,0,H); i+=1
        piece(i,u-w/2,u+w/2,0,lo); i+=1
        piece(i,u-w/2,u+w/2,hi,H); i+=1
        cur=u+w/2
        def P(du,y,dn=0):
            return (u+du,y,fixed+dn) if axis=='x' else (fixed+dn,y,u+du)
        def S(su,sy,sn): return (su,sy,sn) if axis=='x' else (sn,sy,su)
        fr=f'{name}_Frame{i}'; obj(fr,'Architecture')
        for side in (-1,1): bx(fr,P(side*(w/2+.05),(lo+hi)/2),S(.1,hi-lo,t+.06),'MetalDark')
        bx(fr,P(0,hi+.05),S(w+.2,.1,t+.06),'MetalDark')
        if kind=='window':
            bx(fr,P(0,lo-.03),S(w+.2,.06,t+.14),'MetalDark')
            bx(fr,P(0,(lo+hi)/2),S(.06,hi-lo,.08),'MetalDark')
            g=f'{name}_Glass{i}'; obj(g,'Glass')
            bx(g,P(0,(lo+hi)/2),S(w,hi-lo,.03),'GlassFrost',fit=True)
            col(g,P(0,(lo+hi)/2),S(w,hi-lo,.08))
    piece(i,cur,a1+t/2,0,H)

def door(name, axis, fixed, u, w, sign=None, glass=False):
    """Створка с pivot на петле (левый край по оси стены)."""
    def P(du,y,dn=0): return (u+du,y,fixed+dn) if axis=='x' else (fixed+dn,y,u+du)
    def S(su,sy,sn): return (su,sy,sn) if axis=='x' else (sn,sy,su)
    n=f'Door_{name}'; obj(n,'Doors',pivot=P(-w/2+.02,0))
    lw=w-.04; lh=DOOR_H-.03
    if glass:
        for du in (-lw/2+.09,lw/2-.09): bx(n,P(du,lh/2+.01),S(.18,lh,.09),'PaintBlue')
        for y,h in ((.2,.38),(1.05,.18),(lh-.1,.2)): bx(n,P(0,y),S(lw-.36,h,.09),'PaintBlue')
        bx(n,P(0,1.63),S(lw-.36,.98,.04),'GlassFrost',fit=True)
        bx(n,P(0,.67),S(lw-.36,.58,.05),'MetalDark')
    else:
        bx(n,P(0,lh/2+.01),S(lw,lh,.08),'PaintBlue')
        for y in (.35,1.9): bx(n,P(0,y),S(lw-.2,.06,.11),'MetalRust',det=True)
    for dn in (-.09,.09):
        bx(n,P(lw/2-.18,1.05,dn),S(.14,.04,.05),'MetalDark')       # ручка
        bx(n,P(lw/2-.07,1.28,dn),S(.08,.18,.06),'PlasticDark')     # замок
        bx(n,P(lw/2-.07,1.32,dn*1.4),S(.03,.03,.01),'LampRed')
    col(n,P(0,lh/2+.01),S(lw,lh,.09),parent=n)
    if sign:
        for k,dn in enumerate((-.14,.14)):
            s=f'Sign_{name}_{k}'; obj(s,'Signs')
            bx(s,P(0,DOOR_H+.35,dn),S(1.2,.3,.02),'Sign_'+sign,fit=True)

def D(u,w=1.3): return (u,w,0,DOOR_H,'door')
def W(u,w=2.4,lo=1.0,hi=2.4): return (u,w,lo,hi,'window')

# внешний контур
T=.3; E='PaintBlue'
wall('Ext_S_Med','x',0,-21,-9,T,E,[W(-18),W(-12)])
wall('Ext_S_Res','x',0,9,21,T,E,[W(12),W(18)])
wall('Ext_S_Airlock','x',0,-3,3,T,'MetalRust',[D(0,1.7)])
wall('Ext_S_Lobby_W','x',4,-9,-3,T,E,[W(-6,3.2)])
wall('Ext_S_Lobby_E','x',4,3,9,T,E,[W(6,3.2)])
wall('Ext_N','x',30,-21,21,T,E,[W(-3,3),W(4,3),W(15)])
wall('Ext_W','z',-21,0,30,T,E,[W(7.2),W(10.2,1.6),W(13.5,1.6)])
wall('Ext_E','z',21,0,30,T,E,[W(8),W(13.5,1.6),W(22)])
# внутренние
wall('Air_W','z',-3,0,4); wall('Air_E','z',3,0,4)
wall('Air_N','x',4,-3,3,openings=[D(0,1.7)])
wall('Lob_W','z',-9,0,12); wall('Lob_E','z',9,0,12)
wall('Cor_S','x',12,-21,21,openings=[D(-15),(0,4.0,0,2.7,'arch'),D(15)])
wall('Cor_N','x',15,-21,21,openings=[D(-14,1.6),D(-4),W(2.5,5,1.0,2.4),D(15,1.6)])
wall('Gen_Op','z',-7,15,30); wall('Op_Sto','z',9,15,30)

door('Airlock_Outer','x',0,0,1.7,'AIRLOCK',True)
door('Airlock_Inner','x',4,0,1.7,'LOBBY',True)
door('Medical','x',12,-15,1.3,'MEDICAL')
door('Research','x',12,15,1.3,'RESEARCH')
door('Generator','x',15,-14,1.6,'GENERATOR')
door('Operator','x',15,-4,1.3,'CONTROL')
door('Storage','x',15,15,1.6,'STORAGE')

# ---------- пол, потолок, крыша ----------
for n,(x0,x1,z0,z1) in ROOMS.items():
    c=((x0+x1)/2,0,(z0+z1)/2); w,d=x1-x0,z1-z0
    fm='Concrete' if n in('Generator','Storage','Airlock') else 'FloorVinyl'
    obj(f'Floor_{n}','Architecture'); solid(f'Floor_{n}',(c[0],-.1,c[2]),(w,.2,d),fm)
    obj(f'Ceiling_{n}','Architecture'); solid(f'Ceiling_{n}',(c[0],H+.1,c[2]),(w,.2,d),'PaintPanel')
    obj(f'Roof_{n}','Roof'); bx(f'Roof_{n}',(c[0],H+.36,c[2]),(w+.5,.3,d+.5),'MetalDark')
    bx(f'Roof_{n}',(c[0],H+.56,c[2]),(w+.2,.1,d+.2),'Snow')
    # фундамент под полом (чтобы не было просвета под зданием)
    bx(f'Floor_{n}',(c[0],-.55,c[2]),(w,.7,d),'Concrete')
for x,z in [(-12,22),(5,23),(14,8),(-15,5)]:
    o=obj(f'RoofUnit_{x}_{z}','Roof',lod=True)
    bx(o,(x,H+1.1,z),(2.2,1,1.6),'MetalDark'); cy(o,(x,H+1.75,z),.5,.3,'MetalRust')

# ---------- свет ----------
def lamp(room,i,x,z,kind='Cool',along='x'):
    o=obj(f'Lamp_{room}_{i}','Lamps')
    s=(1.3,.07,.22) if along=='x' else (.22,.07,1.3)
    bx(o,(x,H-.035,z),s,'MetalDark'); bx(o,(x,H-.09,z),(s[0]*.9,.04,s[2]*.7),'Lamp'+kind)
    MARK.append((f'LIGHT_{kind}_{room}_{i}',(x,H-.3,z)))
for i,x in enumerate(range(-18,19,6)): lamp('Corridor',i,x,13.5,'Cool' if i%3 else 'Red')
for r,pts in {'Airlock':[(0,2,'Red')],'Lobby':[(-5,8,'Cool'),(5,8,'Cool'),(0,10,'Amber')],
  'Medical':[(-15,4,'Cool'),(-15,9,'Cool')],'Research':[(15,4,'Cool'),(15,9,'Red')],
  'Generator':[(-18,19,'Red'),(-11,26,'Amber')],'Operator':[(-2,21,'Cool'),(4,26,'Cool')],
  'Storage':[(12,21,'Amber'),(18,26,'Cool')]}.items():
    for i,(x,z,k) in enumerate(pts): lamp(r,i,x,z,k)

# ---------- коммуникации ----------
for z,r,m,y in [(12.35,.09,'MetalRust',3.15),(12.6,.05,'PaintBlue',3.2),(14.65,.07,'MetalDark',3.1)]:
    cy(obj(f'Pipe_Corridor_{int(z*100)}','Utilities'),(0,y,z),r,41.6,m,'x',seg=10)
for x in range(-20,21,4): bx(obj('CableTray_Brackets','Utilities'),(x,3.3,14.4),(.08,.2,.5),'MetalDark')
bx(obj('CableTray_Corridor','Utilities'),(0,3.18,14.4),(41.6,.06,.4),'MetalDark')

# ---------- мебель ----------
def table(n,x,z,w=1.6,d=.8,m='PlasticDark'):
    o=obj(n,lod=True); bx(o,(x,.74,z),(w,.05,d),m)
    for dx in(-1,1):
        for dz in(-1,1): bx(o,(x+dx*(w/2-.06),.36,z+dz*(d/2-.06)),(.05,.71,.05),'MetalDark')
    col(o,(x,.385,z),(w,.77,d))
def chair(n,x,z,face=1):
    o=obj(n,pivot=(x,0,z),lod=True)
    bx(o,(x,.46,z),(.48,.08,.48),'FabricRed'); bx(o,(x,.78,z-face*.23),(.46,.55,.07),'FabricRed')
    cy(o,(x,.24,z),.035,.38,'MetalDark'); bx(o,(x,.05,z),(.55,.05,.07),'MetalDark',det=True)
    bx(o,(x,.05,z),(.07,.05,.55),'MetalDark',det=True); col(o,(x,.5,z),(.5,1,.5),parent=o)
def monitor(n,x,z,face,y=.77,kind='Screen'):
    o=obj(n,lod=True)
    bx(o,(x,y+.02,z),(.22,.03,.18),'PlasticDark'); bx(o,(x,y+.14,z),(.05,.22,.05),'PlasticDark')
    bx(o,(x,y+.38,z),(.62,.4,.05),'PlasticDark'); bx(o,(x,y+.38,z+face*.03),(.56,.34,.006),kind,fit=True)
def locker(n,x,z,face,m='PaintBlue'):
    o=obj(n,pivot=(x,0,z),lod=True); bx(o,(x,1,z),(.6,2,.5),m)
    bx(o,(x,1,z+face*.26),(.54,1.9,.02),'MetalDark')
    for i in range(4): bx(o,(x,1.6+i*.05,z+face*.275),(.3,.015,.01),'PlasticDark',det=True)
    bx(o,(x+.18,1.05,z+face*.29),(.03,.16,.03),'MetalRust',det=True); col(o,(x,1,z),(.6,2,.5))
def papers(n,x,z,y,cnt,sx,sz):
    o=obj(n)
    for i in range(cnt):
        bx(o,(x+random.uniform(-sx,sx),y+.0012*(i+1),z+random.uniform(-sz,sz)),(.21,.002,.297),'Paper',fit=True)

# вестибюль
o=obj('ReceptionDesk',lod=True)
solid(o,(-5.5,.55,8.6),(3.2,1.1,.6),'PaintBlue'); bx(o,(-5.5,1.13,8.6),(3.4,.06,.8),'MetalDark')
solid(obj('ReceptionDesk_Side',lod=True),(-6.85,.55,9.4),(.5,1.1,1),'PaintBlue')
monitor('Monitor_Reception',-5.2,8.65,1,1.16); chair('Chair_Reception',-5.3,9.6,-1)
table('Table_Lobby',5.5,8,1.2,1.2)
for i,(x,z,f) in enumerate([(4.4,8,1),(6.7,7.8,1),(5.5,6.7,1),(5.5,9.3,-1)]): chair(f'Chair_Lobby_{i}',x,z,f)
for i in range(5): locker(f'Locker_Lobby_{i}',4.2+i*.65,11.6,-1)
o=obj('WallPanel_Map'); bx(o,(-8.86,1.7,7),(.05,1.2,1.8),'Screen',fit=True); bx(o,(-8.88,1.7,7),(.04,1.3,1.9),'MetalDark')
papers('Documents_LobbyFloor',1.5,8,0,16,2,2); papers('Documents_LobbyTable',5.5,8,.765,5,.4,.4)

# операторская
for i,x in enumerate([-.5,2.5,5.5]):
    table(f'Desk_Control_{i}',x,18); chair(f'Chair_Control_{i}',x,19,-1)
    monitor(f'Monitor_Control_{i}_A',x-.34,17.8,1); monitor(f'Monitor_Control_{i}_B',x+.34,17.8,1)
    papers(f'Documents_Desk_{i}',x,18.15,.765,3,.5,.1)
table('Desk_Radio',-5.6,27,.9,2.2)
o=obj('Interact_Radio',pivot=(-5.6,.77,27),lod=True)
bx(o,(-5.7,.93,27),(.4,.32,.7),'MetalDark'); cy(o,(-5.48,.93,26.8),.055,.06,'PlasticDark','x')
cy(o,(-5.48,.93,27),.035,.05,'PlasticDark','x'); bx(o,(-5.49,1,27.2),(.02,.08,.2),'LampAmber')
cy(o,(-5.8,1.35,27.3),.008,.55,'MetalDark'); col(o,(-5.6,.95,27),(.5,.4,.75),parent=o)
for i in range(5):
    x=1+i*.8; o=obj(f'ServerRack_{i}',lod=True); solid(o,(x,1.1,28.8),(.7,2.2,1),'MetalDark')
    for j in range(9):
        y=.3+j*.21; bx(o,(x,y,28.29),(.6,.17,.02),'PlasticDark',det=True)
        bx(o,(x-.22,y,28.275),(.03,.02,.01),'LampCool' if (i+j)%4 else 'LampRed',det=True)
bx(obj('Cables_Operator'),(1,.015,23),(.06,.03,9),'Rubber'); bx('Cables_Operator',(2.6,.015,27.5),(3.2,.03,.06),'Rubber')

# генераторная
o=obj('Generator_Diesel',lod=True)
solid(o,(-14,.15,23),(4.6,.3,2),'MetalDark'); solid(o,(-14.6,1,23),(2.6,1.4,1.3),'PaintOchre')
solid(o,(-12.5,.95,23),(1.1,1.3,1.5),'MetalRust'); cy(o,(-15.9,1,23),.62,.9,'MetalDark','x',seg=20)
for i in range(6): cy(o,(-15.5+i*.4,1.82,23),.13,.25,'MetalRust')
for i in range(9): bx(o,(-11.93,.45+i*.12,23),(.03,.05,1.35),'PlasticDark',det=True)
cy(o,(-14.6,2.55,23),.16,1.5,'MetalRust'); cy(o,(-17.7,3.0,23),.16,6.3,'MetalRust','x')
o=obj('Electric_Panel',lod=True); solid(o,(-20.6,1.3,20),(.4,2,2.4),'PaintBlue')
for i in range(3):
    for j in range(5):
        n=f'Interact_Fuse_{i}_{j}'; p=(-20.37,1.75-i*.3,19.4+j*.3)
        obj(n,pivot=p); cy(n,p,.045,.08,'PaperPlain','x'); cy(n,(p[0]+.045,p[1],p[2]),.047,.015,'MetalRust','x')
for i in range(3):
    n=f'Interact_Lever_{i}'; p=(-20.38,.8,19.6+i*.5); obj(n,pivot=p)
    bx(n,(p[0]+.06,p[1]+.1,p[2]),(.05,.26,.05),'MetalDark'); bx(n,(p[0]+.06,p[1]+.25,p[2]),(.08,.07,.14),'FabricRed')
    col(n,(p[0]+.06,p[1]+.12,p[2]),(.12,.35,.16),parent=n)
o=obj('Vent_Generator','Utilities'); bx(o,(-9,3.05,22.5),(.7,.5,14),'MetalDark')
for k,(y,z) in enumerate([(2.6,29.6),(2.2,29.65),(.4,29.7)]): cy(obj(f'Pipe_Generator_{k}','Utilities'),(-14,y,z),.09,13.5,'MetalRust','x')
for i,x in enumerate([-19.5,-18.6,-17.7]):
    o=obj(f'FuelDrum_{i}',lod=True); cy(o,(x,.45,28.8),.33,.9,'FabricRed'); col(o,(x,.45,28.8),(.66,.9,.66))

# медицинская
o=obj('Medical_Couch',lod=True); solid(o,(-15,.72,5),(.8,.16,2),'Rubber'); bx(o,(-15,.84,5.8),(.6,.1,.35),'PaperPlain')
for dx in(-.3,.3):
    for dz in(-.85,.85): cy(o,(-15+dx,.32,5+dz),.03,.64,'MetalDark')
for i in range(4):
    z=2+i*1.1; o=obj(f'Cabinet_Medical_{i}',pivot=(-20.55,0,z),lod=True)
    solid(o,(-20.55,1,z),(.5,2,.95),'PaperPlain'); bx(o,(-20.29,1.35,z),(.02,1,.8),'GlassFrost',fit=True)
for i in range(3):
    o=obj(f'Cooler_{i}',pivot=(-10,0,3+i*1.3),lod=True); solid(o,(-10,.45,3+i*1.3),(.8,.9,1),'PaintPanel')
    bx(o,(-10.41,.75,3+i*1.3),(.02,.08,.3),'LampCool')
table('Table_Lab_Medical',-19,10,2.4,.8,'MetalDark')
for i in range(9):
    o=obj('TestTubes'); cy(o,(-19.8+i*.09,.86,10),.014,.18,'GlassFrost',det=True)
    cy(o,(-19.8+i*.09,.81,10),.011,.07,'LampCool' if i%3==0 else 'FabricRed',det=True)
bx(obj('Stretcher_Overturned'),(-12,.3,8.5),(.12,.6,1.9),'FabricRed'); col('Stretcher_Overturned',(-12,.3,8.5),(.12,.6,1.9))
papers('Documents_Medical',-14,8,0,12,2,2)
# исследовательская
for i,z in enumerate([3,7]):
    table(f'Table_Research_{i}',15,z,3,1,'MetalDark'); monitor(f'Monitor_Research_{i}',14.2,z,1)
    for k in range(4):
        o=obj(f'Instrument_{i}_{k}',lod=True); bx(o,(15+k*.42,.92,z),(.3,.3,.3),'PaintPanel'); cy(o,(15+k*.42,1.14,z),.07,.14,'MetalDark')
    chair(f'Chair_Research_{i}',13.5,z+1.1,-1)
for i in range(3):
    o=obj(f'SampleFreezer_{i}',lod=True); solid(o,(20.4,1,2+i*1.5),(.8,2,1.2),'PaintPanel'); bx(o,(19.99,1.5,2+i*1.5),(.02,.15,.4),'LampCool')

# склад
def shelf(n,x,z,L=6):
    o=obj(n,lod=True); col(o,(x,1.2,z),(.8,2.4,L))
    for dz in (-L/2+.04,0,L/2-.04):
        for dx in(-.36,.36): bx(o,(x+dx,1.2,z+dz),(.06,2.4,.06),'MetalRust')
    for y in (.15,.85,1.55,2.25):
        bx(o,(x,y,z),(.8,.05,L),'MetalDark')
        if y<2:
            zz=z-L/2+.4
            while zz<z+L/2-.4:
                h=random.uniform(.2,.5); c=obj(f'{n}_Crates',lod=True)
                bx(c,(x,y+.026+h/2,zz),(.62,h,random.uniform(.35,.55)),random.choice(['Wood','PaintOchre','PaintBlue','PlasticDark']))
                zz+=.7
for i,x in enumerate([11,13.6,18.4]): shelf(f'Shelf_{i}',x,23)
for i in range(4):
    o=obj(f'Coat_{i}'); z=16+i*.6
    bx(o,(20.75,1.45,z),(.18,.85,.45),'FabricRed'); bx(o,(20.75,1.99,z),(.16,.24,.24),'FabricRed')
for i in range(3):
    n=f'Interact_Flashlight_{i}'; p=(17+i*.35,.82,29.3); obj(n,pivot=p)
    cy(n,p,.035,.24,'PlasticDark','x'); cy(n,(p[0]+.13,p[1],p[2]),.05,.05,'MetalDark','x')
for i in range(4):
    n=f'Interact_Battery_{i}'; p=(18.4+i*.18,.84,29.3); obj(n,pivot=p); bx(n,p,(.1,.12,.07),'PaintOchre')
table('Workbench',17.6,29.3,2.6,.8,'Wood')

# ---------- внешняя территория ----------
GY=-.9
o=obj('Ground_Snow','Exterior'); NX,NZ=32,32
def gh(x,z):
    if -23<x<23 and -10<z<32: return GY
    return GY+.25*math.sin(x*.31)*math.cos(z*.27)+.2
OBJ[o]['parts'].append(('grid',(-36,36,-22,46,NX,NZ),gh,'Snow',False,False))
col('Ground_Snow',(0,GY-.25,12),(72,.5,68))
for n,c,s in [('S',(0,1,-22),(72,4,.5)),('N',(0,1,46),(72,4,.5)),('W',(-36,1,12),(.5,4,68)),('E',(36,1,12),(.5,4,68))]:
    col(f'Boundary_{n}',c,s)
# крыльцо и лестница: верх 0, низ GY
o=obj('Porch','Exterior'); solid(o,(0,-.08,-1.15),(4,.16,2),'MetalDark')
for dx in (-1.8,1.8): bx(o,(dx,-.53,-1.9),(.14,.74,.14),'MetalRust')
for i in range(1,5):
    top=-i*.18; z=-2.15-(i-.5)*.3
    bx(o,(0,top-.04,z),(4,.08,.3),'MetalDark'); bx(o,(0,(top+GY)/2,z),(3.8,top-GY,.05),'MetalRust')
for i in range(1,5):
    top=-i*.18; col(f'Stair_{i}',(0,(top+GY)/2,-2.15-(i-.5)*.3),(4,top-GY,.3))
o=obj('Railings','Exterior')
for x in (-2,2):
    for k in range(5):
        z=-.3-k*.75; y=0 if z>-2.15 else -(-2.15-z)*.6
        bx(o,(x,y+.5,z),(.06,1,.06),'MetalRust')
    bx(o,(x,1,-1.2),(.07,.07,1.9),'MetalRust')
    col(f'Railing_{"W" if x<0 else "E"}',(x,.3,-1.75),(.08,1.6,3.1))
def mast(n,x,z,h):
    o=obj(n,'Exterior',lod=True)
    for dx in(-.4,.4):
        for dz in(-.4,.4): cy(o,(x+dx,GY+h/2,z+dz),.05,h,'MetalRust',seg=6)
    for i in range(1,int(h)):
        bx(o,(x,GY+i,z-.4),(.85,.05,.05),'MetalDark',det=True); bx(o,(x,GY+i,z+.4),(.85,.05,.05),'MetalDark',det=True)
        bx(o,(x-.4,GY+i,z),(.05,.05,.85),'MetalDark',det=True); bx(o,(x+.4,GY+i,z),(.05,.05,.85),'MetalDark',det=True)
    bx(o,(x,GY+h+.15,z),(.25,.3,.25),'LampRed'); col(o,(x,GY+1.2,z),(.9,2.4,.9))
    MARK.append((f'LIGHT_Red_{n}',(x,GY+h+.4,z)))
mast('Mast_West',-26,6,11); mast('Mast_East',26,24,14)
o=obj('SatelliteDish','Exterior',lod=True); cy(o,(15,GY+1,-7),.18,2,'MetalDark'); col(o,(15,GY+1,-7),(.6,2,.6))
for i,(r,d) in enumerate([(.5,0),(1,.12),(1.5,.28)]): cy(o,(15,GY+2.4,-7-d),r,.14,'PaintPanel','z',seg=24)
cy(o,(15,GY+2.4,-8),.04,1.3,'MetalDark','z')
for i,x in enumerate([-8,-6.8,7.2]):
    z=3.55; o=obj(f'Cabinet_Outdoor_{i}','Exterior',lod=True)
    solid(o,(x,GY+.75,z),(.9,1.5,.45),'PaintOchre'); bx(o,(x,GY+1.2,z-.24),(.15,.1,.02),'LampRed')
    bx(o,(x,GY+1.9,z),(.06,.8,.06),'Rubber')
for x in (-20,-9.3,9.3,20):
    o=obj(f'Beacon_{int(x*10)}','Exterior'); bx(o,(x,3.0,-.24),(.2,.3,.18),'LampRed'); MARK.append((f'LIGHT_Red_Beacon{int(x*10)}',(x,3,-.6)))
for i in range(90):
    while True:
        x,z=random.uniform(-33,33),random.uniform(-20,44)
        if not(-23<x<23 and -5<z<32) and not(abs(x)<5 and z<0): break
    kind=random.random(); n=f'{"Drift" if kind<.6 else "IceRock"}_{i}'; o=obj(n,'Exterior',lod=True)
    r=random.uniform(.5,1.8) if kind<.6 else random.uniform(.25,.8)
    OBJ[o]['parts'].append(('rock',(x,gh(x,z),z),(r,r*(.3 if kind<.6 else .7),i),'Snow' if kind<.6 else 'Ice',False,False))
    if kind>=.6: col(n,(x,gh(x,z)+r*.25,z),(r*1.3,r*.7,r*1.3))
MARK+= [('SPAWN_Player',(0,GY,-10)),('SPAWN_Listener',(-14,0,27))]

# ---------- насыщение деталями (вне проходов) ----------
for x in (-17,-10,-2,4,12,18):                      # потолочные балки
    for z,d in ((6,12),(22.5,15)):
        if abs(x)<9 and z<12: d,z=8,8
        bx(obj('CeilingBeams','Architecture'),(x+1.4,H-.08,z),(.18,.16,d),'MetalDark')
for i,(x,z) in enumerate([(-8.8,11.3),(8.8,4.7),(-20.8,16),(8.8,29),(20.8,11.3)]):
    o=obj(f'Extinguisher_{i}',lod=True); cy(o,(x,1.05,z),.09,.5,'FabricRed'); cy(o,(x,1.34,z),.035,.09,'MetalDark')
for i,x in enumerate([-19,-11,-9,6,11,19]):          # щитки и кабели в коридоре
    z=14.82 if i%2 else 12.18
    o=obj(f'Junction_{i}','Utilities'); bx(o,(x,1.6,z),(.45,.55,.14),'PaintOchre'); bx(o,(x,2.5,z),(.05,1.3,.05),'Rubber'); bx(o,(x+.14,1.8,z+(-.08 if i%2 else .08)),(.04,.04,.02),'LampRed')
for i in range(14):                                  # намёрзший снег у шлюза и окон
    x,z=random.choice([(-2.6,.5),(2.6,.5),(-2.6,3.4),(-6,4.5),(6,4.5),(-7,4.5)])
    OBJ[obj(f'Frost_Indoor_{i}')]['parts'].append(('rock',(x+random.uniform(-.2,.2),0,z+random.uniform(-.15,.15)),(random.uniform(.15,.35),random.uniform(.03,.1),200+i),'Snow',False,False))
o=obj('Whiteboard_Operator'); bx(o,(-6.86,1.6,21),(.05,1.1,2.2),'MetalDark'); bx(o,(-6.82,1.6,21),(.03,1,2.1),'PaperPlain')
for k in range(12): bx(o,(-6.8,1.25+(k%4)*.22,20.2+(k//4)*.65),(.01,.15,.2),'Paper',fit=True)
o=obj('ToolBoard_Storage'); bx(o,(9.14,1.6,19),(.06,1.1,2.4),'Wood')
for k in range(8): bx(o,(9.2,1.6+random.uniform(-.15,.15),18+k*.28),(.04,random.uniform(.3,.7),.06),'MetalDark'); bx(o,(9.21,1.3,18+k*.28),(.05,.18,.08),'FabricRed')
for i,(x,z,s) in enumerate([(-20,27,.8),(-19.9,26,.6),(-8,29.2,.7),(9.8,29.2,.8),(20.2,28.6,.9),(19.4,17,.6),(-20.3,1,.7),(10,1,.6),(-8.3,11.3,.5)]):
    o=obj(f'Crate_{i}',lod=True); solid(o,(x,s/2,z),(s,s,s),'Wood' if i%2 else 'PaintOchre')
    for y in (.08,s-.08): bx(o,(x,y,z),(s+.03,.07,s+.03),'MetalDark',det=True)
