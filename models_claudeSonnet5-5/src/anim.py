"""7 клипов. Поворот каждой кости задан матрицей D в осях покоя; чистый numpy, используется и превью, и Blender."""
import numpy as np
from scipy.optimize import least_squares
from skeleton import BONES, ORDER
FPS=30; PI=np.pi
def Rx(a): c,s=np.cos(a),np.sin(a); return np.array([[1,0,0],[0,c,-s],[0,s,c]])
def Ry(a): c,s=np.cos(a),np.sin(a); return np.array([[c,0,s],[0,1,0],[-s,0,c]])
def Rz(a): c,s=np.cos(a),np.sin(a); return np.array([[c,-s,0],[s,c,0],[0,0,1]])
rad=np.radians
H0=lambda n:BONES[n][1]
def fk(D,off):
    R={};P={}
    for n in ORDER:
        p=BONES[n][0]
        if p is None: R[n]=D.get(n,np.eye(3)); P[n]=H0(n)+off
        else: R[n]=R[p]@D.get(n,np.eye(3)); P[n]=P[p]+R[p]@(H0(n)-H0(p))
    return R,P
def frame(d,pole):
    d=d/np.linalg.norm(d); s=pole-d*(pole@d); s/=np.linalg.norm(s); return np.stack([d,s,np.cross(d,s)],1)
def ik(D,off,upper,lower,end,target,pole,rest_pole,end_R):
    R,P=fk(D,off); root=P[upper]; par=BONES[upper][0]
    a=np.linalg.norm(H0(lower)-H0(upper)); b=np.linalg.norm(H0(end)-H0(lower))
    v=target-root; d=np.clip(np.linalg.norm(v),abs(a-b)+1e-3,(a+b)*.999); u=v/np.linalg.norm(v)
    x=(a*a-b*b+d*d)/(2*d); h=np.sqrt(max(a*a-x*x,0)); pp=pole-u*(pole@u); pp/=np.linalg.norm(pp)
    mid=root+u*x+pp*h; tip=root+u*d
    Ru=frame(mid-root,pp)@frame(H0(lower)-H0(upper),rest_pole).T
    Rl=frame(tip-mid,pp)@frame(H0(end)-H0(lower),rest_pole).T
    D[upper]=R[par].T@Ru; D[lower]=Ru.T@Rl; D[end]=Rl.T@end_R
SIDES=(('Left',1),('Right',-1))
def curl(D,amt,spread=0,phase=0):
    for S,s in SIDES:
        for i,f in enumerate(('Thumb','Index','Middle','Ring','Little')):
            for k,seg in enumerate(('Proximal','Intermediate','Distal')):
                a=amt*(.6+.25*k)*(1+.35*np.sin(phase+i*1.3+(s<0)))
                D[S+f+seg]=Ry(s*rad(a))          # T-pose: +Ry*s сгибает вниз
def spine(D,bend,neck,head,twist=0,tilt=0):
    D['Spine']=Rx(rad(bend*.3))@Rz(rad(twist*.5)); D['Chest']=Rx(rad(bend*.4))@Rz(rad(twist*.5))
    D['UpperChest']=Rx(rad(bend*.3)); D['Neck']=Rx(rad(neck*.6))@Ry(rad(tilt*.3))
    D['Neck2']=Rx(rad(neck*.4))@Ry(rad(tilt*.3)); D['Head']=Rx(rad(head))@Ry(rad(tilt))
def arms(D,L=(8,81,18),R=(3,78,26)):
    """(мах вперёд, опускание, сгиб локтя) в градусах"""
    for (S,s),(sw,low,el) in zip(SIDES,(L,R)):
        D[S+'UpperArm']=Rx(rad(-sw))@Ry(s*rad(low))
        D[S+'LowerArm']=Ry(s*rad(low)).T@Rx(rad(-el))@Ry(s*rad(low))
def ankle_z(S,z,pitch):
    M=Rx(rad(pitch)); a=H0(S+'Foot')
    low=min((M@(p-a))[2] for p in (BONES[S+'Toes'][2],BONES[S+'Toes'][1]))
    return max(z,.03-low)
def legs(D,off,fl=(0,0),fr=(0,0),width=0,pitch=(0,0)):
    """fl/fr = (смещение вперёд, подъём) стопы"""
    for (S,s),(fw,up),pt in zip(SIDES,(fl,fr),pitch):
        t=H0(S+'Foot')+np.array([s*width,-fw,up])
        t[2]=ankle_z(S,t[2],pt)
        ik(D,off,S+'UpperLeg',S+'LowerLeg',S+'Foot',t,np.array([s*.12,-1,0]),np.array([0,-1.,0]),Rx(rad(pt)))
def base(t,breath=1.0):
    D={}; off=np.array([.008*np.sin(2*PI*t),0,-.015+.004*breath*np.sin(4*PI*t)])
    return D,off
def idle(t):
    D,off=base(t); tw=np.exp(-((t-.62)/.018)**2)           # одиночное резкое подёргивание головы
    spine(D,6+.8*np.sin(4*PI*t),14,-12+1.5*np.sin(2*PI*t),tilt=9+2*np.sin(2*PI*t+1)+13*tw)
    D['Jaw']=Rx(rad(2+1.5*np.sin(4*PI*t))); arms(D); curl(D,16,phase=2*PI*t); legs(D,off); return D,off
def gait(t,stride,lift,duty,phase=.5):
    def foot(u):
        u%=1
        if u<duty: return (stride*(.5-u/duty),0.0),0.0
        k=(u-duty)/(1-duty); e=k*k*(3-2*k)
        return (stride*(-.5+e),lift*np.sin(PI*k)),18*np.sin(2*PI*k)
    return foot(t),foot(t+phase)
def stalk(t):
    D={}; off=np.array([.035*np.sin(2*PI*t),-.02,-.17+.012*np.cos(4*PI*t)])
    spine(D,34,4,-30,twist=5*np.sin(2*PI*t),tilt=8)
    arms(D,(18+9*np.sin(2*PI*t),76,42),(14-9*np.sin(2*PI*t),72,55)); curl(D,26,phase=2*PI*t)
    (fl,pl),(fr,pr)=gait(t,.72,.24,.68); legs(D,off,fl,fr,pitch=(pl,pr)); return D,off
def walk(t):
    u=t+.07*np.sin(2*PI*t)**2                               # рваный ритм
    D={}; off=np.array([.055*np.sin(2*PI*u),0,-.09+.035*np.cos(4*PI*u)])
    spine(D,15,18,-24,twist=9*np.sin(2*PI*u),tilt=16+4*np.sin(4*PI*u))
    arms(D,(13*np.sin(2*PI*u+PI),80,14),(6*np.sin(2*PI*u),75,38)); curl(D,18,phase=2*PI*u)
    (fl,pl),(fr,pr)=gait(u,.85,.20,.62,.44); legs(D,off,fl,fr,pitch=(pl,pr*.3)); return D,off
def run(t):
    D={}; off=np.array([.02*np.sin(2*PI*t),-.12,-.21+.06*np.cos(4*PI*t)])
    spine(D,48,-6,-34,twist=12*np.sin(2*PI*t),tilt=5)
    arms(D,(-25+34*np.sin(2*PI*t+PI),68,35),(-25+34*np.sin(2*PI*t),68,35)); curl(D,10); D['Jaw']=Rx(rad(16))
    (fl,pl),(fr,pr)=gait(t,1.35,.48,.38); legs(D,off,fl,fr,pitch=(pl,pr)); return D,off
def sm(a,b,t): k=np.clip((t-a)/(b-a),0,1); return k*k*(3-2*k)
def lerp_pose(p,q,k):
    D={}
    for n in set(p[0])|set(q[0]):
        M=(1-k)*p[0].get(n,np.eye(3))+k*q[0].get(n,np.eye(3)); U,_,Vt=np.linalg.svd(M); D[n]=U@Vt
    return D,(1-k)*p[1]+k*q[1]
def lunge(t):
    # замах (приседает), бросок, удержание
    cr={};co=np.array([0,.08,-.42]); spine(cr,42,-4,-32,tilt=4); arms(cr,(-35,62,60),(-30,60,70)); curl(cr,30); legs(cr,co)
    at={};ao=np.array([0,-.55,-.30]); spine(at,52,-12,-38,tilt=-6); arms(at,(100,22,22),(86,30,38)); curl(at,12); at['Jaw']=Rx(rad(24))
    legs(at,ao,(.75,0),(-.05,.02),pitch=(0,25))
    if t<.34:
        D,off=lerp_pose(idle(0),(cr,co),sm(0,.34,t)); legs(D,off); return D,off
    k=sm(.36,.70,t); D,off=lerp_pose((cr,co),(at,ao),k)
    off=off+np.array([0,0,.14*np.sin(PI*sm(.36,.72,t))])
    legs(D,off,(.75*k,.08*np.sin(PI*k)),(-.05*k,.02*k),pitch=(0,25*k))
    return D,off
def crawl(t):
    D={}; off=np.array([.045*np.sin(2*PI*t),.12,-.78+.02*np.cos(4*PI*t)])
    D['Hips']=Rx(rad(72))@Rz(rad(7*np.sin(2*PI*t)))
    spine(D,20,-30,-52,twist=-12*np.sin(2*PI*t),tilt=24*np.sin(2*PI*t+.7))
    curl(D,6,phase=2*PI*t)
    (hl,_),(hr,_)=gait(t,.62,.22,.7); (fl,_),(fr,_)=gait(t+.25,.5,.18,.7)
    for (S,s),(fw,up),(lf,lu) in zip(SIDES,(hl,hr),(fl,fr)):
        R,P=fk(D,off)
        target=np.array([s*.52,-.78-fw,.05+up])
        ik(D,off,S+'UpperArm',S+'LowerArm',S+'Hand',target,np.array([s*.8,.3,1]),np.array([0,1.,0]),Rz(-s*rad(78)))
        ik(D,off,S+'UpperLeg',S+'LowerLeg',S+'Foot',np.array([s*.46,.62-lf,ankle_z(S,.10+lu,35)]),np.array([s*.9,-.2,1]),np.array([0,-1.,0]),Rx(rad(35)))
    return D,off
CAMERA=np.array([0,-.80,.24])          # глаза лежащего игрока в системе существа (Blender)
FACE=np.array([.014,-.195,2.27])       # центр лица в позе покоя
def face_of(D,off):
    R,P=fk(D,off); return P['Head']+R['Head']@(FACE-H0('Head')), R['Head']@np.array([0,-1.,0])
def over_pose(x):
    hz,hy,bend,neck,head,hip=x; D={}; off=np.array([0,hy,hz])
    D['Hips']=Rx(rad(hip)); spine(D,bend,neck,head,tilt=14)
    arms(D,(30,66,22),(24,70,30)); curl(D,22); D['Jaw']=Rx(rad(14)); legs(D,off,(.12,0),(-.06,0),width=.09)
    return D,off
def _solve():
    want=CAMERA+np.array([0,.05,.36]); look=CAMERA-want; look/=np.linalg.norm(look)
    def res(x):
        D,o=over_pose(x); c,n=face_of(D,o)
        return np.r_[(c-want)*12,(n-look)*2,(x-np.array([-.55,.0,75,15,10,40]))*np.array([.3,.3,.004,.006,.006,.006])]
    return least_squares(res,[-.5,0,75,10,10,40],bounds=([-.85,-.3,30,-30,-40,0],[-.1,.3,120,50,45,75])).x
OVER=_solve()
def standover(t):
    D,off=lerp_pose(idle(0),over_pose(OVER),sm(0,.72,t))
    q=sm(.72,1,t)
    k=sm(.25,.75,t)
    if k>0:   # ладони упираются в пол по обе стороны от головы игрока
        R,P=fk(D,off); E=dict(D)
        for S,sd in SIDES:
            goal=np.array([sd*.55,-.82,.07]); tgt=(1-k)*P[S+'Hand']+k*goal+np.array([0,0,.25*np.sin(PI*k)])
            ik(E,off,S+'UpperArm',S+'LowerArm',S+'Hand',tgt,np.array([sd,.2,.5]),np.array([0,1.,0]),Rz(-sd*rad(78)))
        D=lerp_pose((D,off),(E,off),sm(0,.3,k))[0]
    for S,sd in SIDES:
        for f in('Thumb','Index','Middle','Ring','Little'):
            for seg in('Proximal','Intermediate','Distal'):
                n=S+f+seg; D[n]=Ry(sd*rad((1-k)*16+k*4))
    D['Head']=D['Head']@Ry(rad(17*q)); D['Jaw']=D['Jaw']@Rx(rad(9*q))   # в конце медленно наклоняет голову набок
    legs(D,off,(.12*sm(0,.4,t),.10*np.sin(PI*sm(0,.4,t))),(-.06*sm(.3,.6,t),.06*np.sin(PI*sm(.3,.6,t))),width=.09*sm(0,.6,t))
    return D,off
CLIPS={'Idle':(idle,5.0,True),'Stalk':(stalk,2.6,True),'Walk':(walk,1.5,True),'Run':(run,.66,True),
       'Lunge':(lunge,1.2,False),'Crawl':(crawl,1.8,True),'StandOver':(standover,4.5,False)}
def sample(name):
    fn,dur,loop=CLIPS[name]; n=int(round(dur*FPS))
    return [fn(i/n) for i in range(n+1)]     # для циклов последний кадр == первому
