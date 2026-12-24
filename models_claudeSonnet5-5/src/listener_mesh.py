"""Меш существа: сглаженное объединение SDF-примитивов -> marching cubes -> QEM-децимация -> UV, веса, текстуры."""
import numpy as np, heapq, time
from scipy import ndimage, sparse
from skimage.measure import marching_cubes
from PIL import Image
from skeleton import BONES, ORDER
V3=lambda *a:np.array(a,float)
VOX=.0055; LO=V3(-1.62,-.36,-.02); HI=V3(1.62,.24,2.50)
N=((HI-LO)/VOX).astype(int)+1
vol=np.ones(N,np.float32)
def region(lo,hi,pad):
    i0=np.maximum(((lo-pad-LO)/VOX).astype(int),0); i1=np.minimum(((hi+pad-LO)/VOX).astype(int)+2,N)
    sl=tuple(slice(a,b) for a,b in zip(i0,i1))
    g=np.meshgrid(*[(LO[k]+np.arange(i0[k],i1[k])*VOX).astype(np.float32) for k in range(3)],indexing='ij')
    return sl,np.stack(g,-1)
def apply(sl,d,k,sub=False):
    a=vol[sl]
    if sub: d=-d; h=np.clip(.5+.5*(d-a)/k,0,1); vol[sl]=a*(1-h)+d*h+k*h*(1-h)   # гладкое вычитание
    else:   h=np.clip(.5+.5*(d-a)/k,0,1); vol[sl]=d*(1-h)+a*h-k*h*(1-h)
def limb(a,b,ra,rb,k=.02,sub=False):
    a,b=V3(*a),V3(*b); sl,p=region(np.minimum(a,b),np.maximum(a,b),max(ra,rb)+k+.02)
    ab=b-a; t=np.clip((p-a)@ab/(ab@ab),0,1)
    apply(sl,np.linalg.norm(p-a-t[...,None]*ab,axis=-1)-(ra+(rb-ra)*t),k,sub)
def ball(c,r,k=.02,sub=False):
    c=V3(*c); r=V3(*r) if np.ndim(r) else V3(r,r,r); sl,p=region(c-r,c+r,k+.02)
    q=(p-c)/r; k0=np.linalg.norm(q,axis=-1); k1=np.linalg.norm(q/r,axis=-1)
    apply(sl,(k0*(k0-1)/np.maximum(k1,1e-6)).astype(np.float32),k,sub)
J=lambda n:BONES[n][1]; E=lambda n:BONES[n][2]
def mix(a,b,t): return a+(b-a)*t
# --- торс: узкая грудная клетка, впалый живот, таз ---
ball((0,.02,1.29),(.125,.085,.10),.04)
limb((0,.01,1.33),(0,.04,1.55),.068,.062,.05)
ball((0,.022,1.67),(.146,.108,.19),.05); ball((0,.02,1.82),(.150,.090,.11),.05)
ball((0,-.10,1.46),(.085,.05,.14),.04,True)
for i in range(6):                      # рёбра
    z=1.77-i*.047
    for s in(1,-1):
        pts=[(s*.015,-.084+i*.004,z-.01),(s*.085,-.070,z-.022),(s*.128,-.01,z-.005),(s*.09,.085,z+.025)]
        for a,b in zip(pts,pts[1:]): limb(a,b,.0052,.0052,.026)
for i in range(16): z=1.30+i*.04; ball((0,.075+.045*np.sin(i/15*np.pi),z),(.014,.016,.014),.02)   # позвонки
for s,S in ((1,'Left'),(-1,'Right')):
    limb((s*.012,-.065,1.845),J(S+'UpperArm')+V3(0,-.035,0),.012,.014,.018)       # ключица
    ball((s*.085,.095,1.74),(.05,.022,.085),.03)                                   # лопатка
    a,b=J(S+'UpperArm'),E(S+'UpperArm'); c=E(S+'LowerArm'); h=E(S+'Hand')
    ball(a,(.052,.046,.046),.03); limb(a,mix(a,b,.45),.040,.033,.03); limb(mix(a,b,.45),b,.033,.024,.02)
    ball(b+V3(0,.012,0),.030,.012); limb(b,mix(b,c,.3),.027,.034,.02); limb(mix(b,c,.3),c,.034,.017,.03)
    ball(c+V3(0,.008,0),.022,.01); ball(mix(c,h,.55),(.065,.052,.018),.02)
    limb(J(S+'Shoulder'),a,.045,.04,.04); limb((s*.02,.04,1.93),mix(a,V3(0,.04,a[2]),.25),.028,.022,.035)
    for f in('Thumb','Index','Middle','Ring','Little'):
        r=BONES[S+f+'Proximal'][3]; limb(c,J(S+f+'Proximal'),.012,r,.014)
        for seg,r1 in (('Proximal',r*.82),('Intermediate',r*.70),('Distal',r*.36)):
            n=S+f+seg; limb(J(n),E(n),r*.86 if seg=='Proximal' else BONES[n][3]*.82,r1,.006); ball(J(n),BONES[n][3]*1.1,.004)
    a,b,c=J(S+'UpperLeg'),E(S+'UpperLeg'),E(S+'LowerLeg')
    limb(a,mix(a,b,.4),.066,.052,.03); limb(mix(a,b,.4),b,.052,.033,.02); ball(b+V3(0,-.012,0),.040,.015)
    limb(b,mix(b,c,.28),.033,.045,.02); limb(mix(b,c,.28),c,.045,.022,.03); ball(c,.030,.012)
    ball((s*.085,.075,1.24),(.06,.05,.07),.03); ball((s*.09,-.04,1.33),(.028,.022,.04),.02)
    limb(c,E(S+'Foot'),.030,.026,.02); ball(c+V3(0,.03,-.055),.030,.02)
    for i in range(5):
        x=s*(.095+i*.016); limb(E(S+'Foot')+V3(s*(i-2)*.008,0,0),(x+s*.004*i,-.265+.012*i,.014),.013,.007,.008)
# --- шея: длинная, с натянутыми жилами ---
limb((0,.025,1.88),(0,-.04,2.07),.046,.033,.04); limb((0,-.04,2.07),(.008,-.095,2.20),.033,.038,.02)
for s in(1,-1):
    limb((s*.038,-.085,2.19),(s*.012,-.040,1.87),.010,.011,.034)     # грудино-ключичная
    limb((s*.022,-.02,2.13),(s*.095,.045,1.89),.012,.018,.035)
ball((.002,-.068,2.075),(.012,.016,.022),.02)
# --- голова: вытянутый череп, глубокие глазницы, почти нет носа, длинный рот ---
H=V3(.014,-.105,2.30)
def hp(x,y,z): return H+V3(x,y,z)
ball(hp(0,.012,.018),(.078,.095,.118),.03)
ball(hp(0,-.035,-.045),(.060,.060,.075),.035)
for s,dz in ((1,.004),(-1,-.006)):
    limb(hp(s*.008,-.086,.034+dz),hp(s*.062,-.058,.026+dz),.012,.011,.016)      # надбровье
    ball(hp(s*.052,-.062,-.028),(.022,.022,.016),.016)                          # скула
    ball(hp(s*.048,-.066,-.066),(.020,.030,.026),.02,True)                      # впалая щека
    ball(hp(s*.033,-.092,.004+dz),(.022,.022,.0145),.012,True)                   # глазница
    limb(hp(s*.018,-.089,.0155+dz),hp(s*.048,-.083,.012+dz),.0046,.0038,.006)    # веко
    limb(hp(s*.019,-.087,-.009+dz),hp(s*.047,-.081,-.006+dz),.0038,.0032,.006)
    ball(hp(s*.077,.008,-.008),(.008,.016,.028),.008)                           # ушной бугор
    ball(hp(s*.084,.006,-.008),(.006,.008,.012),.004,True)
    ball(hp(s*.006,-.103,-.030),(.0032,.010,.0075),.003,True)                   # ноздри-щели
limb(hp(0,-.088,.012),hp(0,-.098,-.022),.007,.009,.012)
limb(hp(-.034,-.056,-.092),hp(.006,-.080,-.116),.012,.013,.026); limb(hp(.034,-.056,-.092),hp(.006,-.080,-.116),.012,.013,.026)
# рот приоткрыт, асимметричен, шире нормы
for a,b in (((-.047,-.070,-.052),(-.022,-.094,-.064)),((-.022,-.094,-.064),(.014,-.096,-.068)),((.014,-.096,-.068),(.050,-.064,-.046))):
    limb(hp(*a),hp(*b),.0042,.0042,.003,True)
ball(hp(0,-.084,-.069),(.02,.022,.0055),.004,True)
ball(hp(0,.02,.118),(.004,.06,.02),.02,True)

def extract():
    v,f,_,_=marching_cubes(vol,0,spacing=(VOX,)*3); v=v+LO
    # крупнейшая связная компонента
    A=sparse.coo_matrix((np.ones(len(f)*3),(f.ravel(),np.roll(f,1,1).ravel())),shape=(len(v),)*2)
    nc,lab=sparse.csgraph.connected_components(A,directed=False)
    big=np.bincount(lab).argmax(); f=f[lab[f[:,0]]==big]
    u,f=np.unique(f,return_inverse=True); v=v[u]; f=f.reshape(-1,3)
    if np.einsum('ij,ij->i',v[f[:,0]],np.cross(v[f[:,1]],v[f[:,2]])).sum()<0: f=f[:,::-1]
    return v,f,nc

def smooth(v,f,it=4):
    n=len(v); A=sparse.coo_matrix((np.ones(len(f)*3),(f.ravel(),np.roll(f,1,1).ravel())),shape=(n,n)).tocsr()
    A=((A+A.T)>0).astype(float); A=sparse.diags(1/np.asarray(A.sum(1)).ravel())@A
    for _ in range(it):
        v=v+.5*(A@v-v); v=v-.52*(A@v-v)
    return v,A

def decimate(v,f,target):
    """Схлопывание рёбер по квадрикам; голова и кисти получают больший вес."""
    V=v.copy(); F=f.tolist(); n=len(V)
    p=V[f]; nn=np.cross(p[:,1]-p[:,0],p[:,2]-p[:,0]); ar=np.linalg.norm(nn,axis=1); nn/=ar[:,None]+1e-20
    pl=np.c_[nn,-np.einsum('ij,ij->i',nn,p[:,0])]; K=(pl[:,:,None]*pl[:,None,:])*ar[:,None,None]
    imp=np.ones(n); imp[(V[:,2]>2.16)&(np.abs(V[:,0])<.2)]=14; imp[np.abs(V[:,0])>1.15]=5; imp[V[:,2]<.12]=2
    Q=np.zeros((n,4,4))
    for k in range(3): np.add.at(Q,f[:,k],K)
    Q*=imp[:,None,None]
    vf=[set() for _ in range(n)]
    for i,t in enumerate(F):
        for a in t: vf[a].add(i)
    ver=[0]*n; heap=[]
    def nbrs(a): return {x for i in vf[a] for x in F[i]}-{a}
    def push(E):
        a=E[:,0];b=E[:,1]; m=(V[a]+V[b])/2
        cand=np.stack([V[a],m,V[b]],1); h=np.concatenate([cand,np.ones((len(E),3,1))],2)
        err=np.einsum('eci,eij,ecj->ec',h,Q[a]+Q[b],h); j=err.argmin(1)
        ln=((V[a]-V[b])**2).sum(1)
        for i,(x,y) in enumerate(E.tolist()):
            heapq.heappush(heap,(float(err[i,j[i]]+ln[i]*1e-7*imp[x]),x,y,ver[x],ver[y],int(j[i])))
    e=np.sort(np.concatenate([f[:,[0,1]],f[:,[1,2]],f[:,[2,0]]]),1); push(np.unique(e,axis=0))
    alive=len(F); dead=[False]*len(F)
    def cr(a,b,c):
        ux,uy,uz=b[0]-a[0],b[1]-a[1],b[2]-a[2]; wx,wy,wz=c[0]-a[0],c[1]-a[1],c[2]-a[2]
        return uy*wz-uz*wy, uz*wx-ux*wz, ux*wy-uy*wx
    P=V.tolist()
    while alive>target and heap:
        _,a,b,va,vb,j=heapq.heappop(heap)
        if ver[a]!=va or ver[b]!=vb: continue
        shared=vf[a]&vf[b]
        if len(shared)!=2 or len(nbrs(a)&nbrs(b))!=2: continue
        new=P[a] if j==0 else P[b] if j==2 else [(P[a][k]+P[b][k])/2 for k in range(3)]
        ok=True
        for i in (vf[a]|vf[b])-shared:
            t=F[i]; o=cr(P[t[0]],P[t[1]],P[t[2]]); q=[new if x in(a,b) else P[x] for x in t]; m=cr(*q)
            d=o[0]*m[0]+o[1]*m[1]+o[2]*m[2]
            if d<=0 or d*d<.04*(o[0]**2+o[1]**2+o[2]**2)*(m[0]**2+m[1]**2+m[2]**2): ok=False;break
        if not ok: continue
        P[a]=list(new); V[a]=new; Q[a]=Q[a]+Q[b]; imp[a]=max(imp[a],imp[b])
        for i in shared:
            dead[i]=True; alive-=1
            for x in F[i]: vf[x].discard(i)
        for i in list(vf[b]):
            F[i]=[a if x==b else x for x in F[i]]; vf[a].add(i)
        vf[b]=set(); ver[b]+=1; ver[a]+=1
        nb=list(nbrs(a))
        if nb: push(np.array([(a,x) for x in nb]))
    F=np.array([t for i,t in enumerate(F) if not dead[i]]); u,F=np.unique(F,return_inverse=True)
    return V[u],F.reshape(-1,3)

FINGERS=('Thumb','Index','Middle','Ring','Little')
def weights(v,f,A):
    D=[];
    for n in ORDER:
        _,a,b,r=BONES[n]; ab=b-a; t=np.clip((v-a)@ab/(ab@ab),0,1)
        D.append(np.linalg.norm(v-a-t[:,None]*ab,axis=1)-r)
    D=np.array(D).T
    D[v[:,2]>2.17, :][:,0]=0
    near=D.argmin(1)
    idx={n:i for i,n in enumerate(ORDER)}
    adj=np.eye(len(ORDER),dtype=bool)
    for n,(p,*_) in BONES.items():
        if p: adj[idx[n],idx[p]]=adj[idx[p],idx[n]]=True
    W=np.exp(-np.maximum(D-D.min(1,keepdims=True),0)/.018)*adj[near]
    for _ in range(12):
        W/=W.sum(1,keepdims=True); W=.5*W+.5*(A@W)
    # не более 4 костей на вершину (ограничение мобильного скиннинга)
    drop=np.argsort(W,1)[:,:-4]; np.put_along_axis(W,drop,0,1); W/=W.sum(1,keepdims=True)
    return W

def vnormals(v,f):
    fn=np.cross(v[f[:,1]]-v[f[:,0]],v[f[:,2]]-v[f[:,0]]); n=np.zeros_like(v)
    for k in range(3): np.add.at(n,f[:,k],fn)
    return n/(np.linalg.norm(n,axis=1,keepdims=True)+1e-20)

def unwrap(v,f,W,size=2048):
    """Чарты: (часть тела, доминирующая ось нормали) -> связные куски -> плоская проекция -> упаковка."""
    vn=vnormals(v,f); fn=vn[f].mean(1); axis=np.abs(fn).argmax(1)*2+(fn[np.arange(len(f)),np.abs(fn).argmax(1)]>0)
    part=W[f].sum(1).argmax(1)
    group={}
    for i,n in enumerate(ORDER):
        s=n[:4] if n.startswith(('Left','Righ')) else ''
        group[i]=hash((s,'arm' if 'Arm' in n or 'Shoulder' in n else 'leg' if 'Leg' in n or 'Foot' in n or 'Toes' in n else
                       'hand' if 'Hand' in n or any(k in n for k in FINGERS) else 'head' if n in('Head','Jaw') else 'body'))
    key=[(group[p],a) for p,a in zip(part,axis)]
    edges={}
    for i,t in enumerate(f.tolist()):
        for k in range(3): edges.setdefault(tuple(sorted((t[k],t[(k+1)%3]))),[]).append(i)
    pairs=np.array([e for e in edges.values() if len(e)==2 and key[e[0]]==key[e[1]]])
    G=sparse.coo_matrix((np.ones(len(pairs)),(pairs[:,0],pairs[:,1])),shape=(len(f),)*2)
    nc,lab=sparse.csgraph.connected_components(G,directed=False)
    charts=[]
    for c in range(nc):
        ids=np.where(lab==c)[0]; a=axis[ids[0]]//2; u,w=[(1,2),(0,2),(0,1)][a]
        q=v[f[ids]][:,:,[u,w]].copy()
        if (a==0 and axis[ids[0]]%2==0) or (a==1 and axis[ids[0]]%2==1) or (a==2 and axis[ids[0]]%2==0): q[...,0]*=-1
        q-=q.reshape(-1,2).min(0)
        dens=1.9 if (v[f[ids]].mean((0,1))[2]>2.16 and abs(v[f[ids]].mean((0,1))[0])<.2) else 1.0
        charts.append((ids,q*dens,q.reshape(-1,2).max(0)*dens))
    charts.sort(key=lambda c:-c[2][1])
    def pack(sc,pad=3):
        x=y=row=pad; out=[]
        for ids,q,ext in charts:
            w,h=ext*sc
            if x+w+pad>size: x=pad; y+=row+pad; row=0
            if x+w+pad>size or y+h+pad>size: return None
            out.append((x,y)); x+=w+pad; row=max(row,h)
        return out
    lo,hi=10.,4000.
    for _ in range(30):
        mid=(lo+hi)/2
        if pack(mid): lo=mid
        else: hi=mid
    uv=np.zeros((len(f),3,2))
    for (ids,q,ext),o in zip(charts,pack(lo)): uv[ids]=(q*lo+np.array(o))/size
    return uv,nc

def noise3(p,scale,seed):
    r=np.random.default_rng(seed).random((64,64,64)).astype(np.float32)
    return ndimage.map_coordinates(r,((p*scale)%64).T,order=1,mode='grid-wrap')

def bake(v,f,uv,size=2048,out='../Listener/Textures/'):
    pos=np.zeros((size,size,3),np.float32); nrm=np.zeros((size,size,3),np.float32)
    tan=np.zeros((size,size,3),np.float32); mask=np.zeros((size,size),bool); vn=vnormals(v,f)
    for i,t in enumerate(f):
        q=uv[i]*size; lo=np.floor(q.min(0)).astype(int); hi=np.minimum(np.ceil(q.max(0)).astype(int)+1,size)
        X,Y=np.meshgrid(np.arange(lo[0],hi[0])+.5,np.arange(lo[1],hi[1])+.5)
        d=(q[1,1]-q[2,1])*(q[0,0]-q[2,0])+(q[2,0]-q[1,0])*(q[0,1]-q[2,1])
        if abs(d)<1e-9: continue
        a=((q[1,1]-q[2,1])*(X-q[2,0])+(q[2,0]-q[1,0])*(Y-q[2,1]))/d; b=((q[2,1]-q[0,1])*(X-q[2,0])+(q[0,0]-q[2,0])*(Y-q[2,1]))/d; c=1-a-b
        m=(a>-.02)&(b>-.02)&(c>-.02)
        if not m.any(): continue
        yy,xx=(Y[m]-.5).astype(int),(X[m]-.5).astype(int); bc=np.stack([a[m],b[m],c[m]],1)
        pos[yy,xx]=bc@v[f[i]]; nrm[yy,xx]=bc@vn[f[i]]; mask[yy,xx]=True
        e1,e2=v[f[i,1]]-v[f[i,0]],v[f[i,2]]-v[f[i,0]]; du1,du2=uv[i,1]-uv[i,0],uv[i,2]-uv[i,0]
        det=du1[0]*du2[1]-du2[0]*du1[1]
        tan[yy,xx]=(e1*du2[1]-e2*du1[1])/(det if abs(det)>1e-12 else 1e-12)
    P=pos[mask]; Nn=nrm[mask]; Nn/=np.linalg.norm(Nn,axis=1,keepdims=True)+1e-9
    def fbm(p,s,seed): return noise3(p,s,seed)*.65+noise3(p,s*2.7,seed+1)*.35
    blotch=fbm(P,14,1); fine=noise3(P,260,5); pore=noise3(P,420,7)
    col=np.array([.66,.665,.655],np.float32)+((blotch-.5)*.22)[:,None]*np.array([1,.9,.8])+((fine-.5)*.10)[:,None]
    def tint(m,c,s=1): 
        m=np.clip(m*s,0,1)[:,None]; col[:]=col*(1-m)+np.array(c,np.float32)*m
    tint(np.clip((fbm(P,7,9)-.56)*4,0,1),(.46,.46,.55),.65)                       # мраморные пятна
    vein=1-np.abs(fbm(P+fbm(P,30,13)[:,None]*.03,22,11)-.5)*2
    tint(np.clip((vein-.93)*14,0,1),(.32,.38,.50),.55)                             # вены
    tint(np.clip((fbm(P,28,21)-.66)*5,0,1),(.55,.42,.40),.4)                       # обморожение
    d=lambda c,r: np.clip(1-np.linalg.norm((P-np.array(c))/np.array(r),axis=1),0,1)
    for s in(1,-1): tint(d((.014+s*.033,-.19,2.302),(.042,.06,.034)),(.17,.12,.14),2.0)
    tint(d((.014,-.19,2.236),(.075,.075,.028)),(.20,.08,.09),2.2)                  # губы
    tip=np.clip((np.abs(P[:,0])-1.36)*9,0,1); tint(tip,(.22,.22,.28),.9)          # чёрные от мороза пальцы
    tint(np.clip((.14-P[:,2])*12,0,1),(.28,.27,.33),.8)
    # высота -> касательная нормаль
    def height(p): return noise3(p,95,31)*.0022+noise3(p,330,33)*.0007-np.clip(.5-np.abs(noise3(p,45,35)-.5)*9,0,1)*.0016
    T=tan[mask]; T-=Nn*np.einsum('ij,ij->i',T,Nn)[:,None]; T/=np.linalg.norm(T,axis=1,keepdims=True)+1e-9; Bt=np.cross(Nn,T)
    e=.0015; h0=height(P); gx=(height(P+T*e)-h0)/e; gy=(height(P+Bt*e)-h0)/e
    nm=np.stack([-gx*.8,-gy*.8,np.ones_like(gx)],1); nm/=np.linalg.norm(nm,axis=1,keepdims=True)
    smoothv=np.clip(.34+(blotch-.5)*.3-(pore>.75)*.1+d((.014,-.19,2.236),(.075,.075,.03))*.4,0,1)
    idx=ndimage.distance_transform_edt(~mask,return_distances=False,return_indices=True)
    def write(vals,name,mode):
        img=np.zeros((size,size,vals.shape[1]),np.float32); img[mask]=vals; img=img[idx[0],idx[1]]
        Image.fromarray((np.clip(img[::-1],0,1)*255).astype(np.uint8),mode).save(out+name)
    write(col,'Listener_BaseColor.png','RGB'); write(nm*.5+.5,'Listener_Normal.png','RGB')
    ms=np.zeros((len(P),4),np.float32); ms[:,3]=smoothv; write(ms,'Listener_MetallicSmoothness.png','RGBA')
    vc=np.zeros((len(v),3))                      # цвет по вершинам для чернового превью
    for k in range(3):
        px=np.clip((uv[:,k]*size).astype(int),0,size-1)
        img=np.zeros((size,size,3),np.float32); img[mask]=col; img=img[idx[0],idx[1]]; vc[f[:,k]]=img[px[:,1],px[:,0]]
    return vc

def sphere(c,r,n=12):
    v=[c+[0,0,r]]
    for i in range(1,n):
        th=np.pi*i/n
        for j in range(n*2):
            ph=np.pi*j/n; v.append(c+r*np.array([np.sin(th)*np.cos(ph),np.sin(th)*np.sin(ph),np.cos(th)]))
    v.append(c-[0,0,r]); v=np.array(v); m=n*2; f=[]
    for j in range(m):
        f.append((0,1+j,1+(j+1)%m))
        for i in range(n-2):
            a=1+i*m+j; b=1+i*m+(j+1)%m; f+=[(a,a+m,b+m),(a,b+m,b)]
        f.append((len(v)-1,1+(n-2)*m+(j+1)%m,1+(n-2)*m+j))
    return v,np.array(f)

def build():
    t=time.time(); v,f,nc=extract(); print('MC треугольников',len(f),'компонент',nc)
    v,_=smooth(v,f,3); v,f=decimate(v,f,34000); print('после децимации',len(f),round(time.time()-t),'с')
    v,A=smooth(v,f,1); W=weights(v,f,A); uv,nch=unwrap(v,f,W); print('UV-чартов',nch)
    vc=bake(v,f,uv)
    extra={}
    for name,parts in (('Eyes',[sphere(H+V3(s*.033,-.0735,.004+dz),.0128) for s,dz in((1,.004),(-1,-.006))]),):
        o=0;ev=[];ef=[]
        for a,b in parts: ev.append(a); ef.append(b+o); o+=len(a)
        extra[name]=(np.vstack(ev),np.vstack(ef))
    pv=[];pf=[];o=0
    for sx,dz,off in((1,.004,.0012),(-1,-.006,-.0022)):
        a,b=sphere(H+V3(sx*.033+off,-.0848,.004+dz),.0031,8); pv.append(a); pf.append(b+o); o+=len(a)
    extra['Pupils']=(np.vstack(pv),np.vstack(pf))
    # зубы: мелкие неровные конусы в щели рта (привязаны к Head и Jaw)
    rng=np.random.default_rng(5); tv=[];tf=[];tb=[]
    for jaw,z0,dr in ((False,-.0645,-1),(True,-.0735,1)):
        for i in range(9):
            x=(i-4)*.0046+rng.normal(0,.0008); y=-.0855+abs(i-4)**1.7*.0012; ln=rng.uniform(.002,.0048); o=len(tv)
            base=H+V3(x,y,z0)
            tv+=[base+V3(-.0019,0,0),base+V3(0,-.0017,0),base+V3(.0019,0,0),base+V3(0,.0017,0),base+V3(rng.normal(0,.001),0,dr*ln)]
            q=[(0,1,4),(1,2,4),(2,3,4),(3,0,4),(0,3,2),(0,2,1)]
            for a,b,c in q: tf.append((o+a,o+b,o+c) if dr>0 else (o+a,o+c,o+b))
            tb+=[ORDER.index('Jaw' if jaw else 'Head')]*5
    np.savez_compressed('listener_data.npz',v=v,f=f,uv=uv,W=W,vc=vc,bones=np.array(ORDER),
        pupil_v=extra['Pupils'][0],pupil_f=extra['Pupils'][1],eye_v=extra['Eyes'][0],eye_f=extra['Eyes'][1],tooth_v=np.array(tv),tooth_f=np.array(tf),tooth_bone=np.array(tb))
    edges=np.sort(np.concatenate([f[:,[0,1]],f[:,[1,2]],f[:,[2,0]]]),1); _,cnt=np.unique(edges,axis=0,return_counts=True)
    print('вершин',len(v),'треугольников',len(f),'открытых/неманифолдных рёбер',int((cnt!=2).sum()),
          'высота',round(float(v[:,2].max()-v[:,2].min()),3),'всего',round(time.time()-t),'с')
if __name__=='__main__': build()
