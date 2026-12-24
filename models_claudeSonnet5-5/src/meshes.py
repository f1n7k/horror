"""Разворачивает station_data в меши (координаты Blender)."""
import math, random, geom, station_data as S
def part_mesh(p, lod=0):
    kind,c,s,m,det,fit=p
    if kind=='box':
        v,f=geom.box(c,s); uv=[geom.uv_fit(v,q) if fit else geom.uv_world(v,q) for q in f]
    elif kind=='cyl':
        r,h,ax,seg=s; v,f=geom.cyl(c,r,h,ax,seg if lod==0 else max(5,seg//2)); uv=[geom.uv_world(v,q) for q in f]
    elif kind=='grid':
        x0,x1,z0,z1,nx,nz=c; fn=s
        v=[geom.B((x0+(x1-x0)*i/nx, fn(x0+(x1-x0)*i/nx, z0+(z1-z0)*j/nz), z0+(z1-z0)*j/nz)) for j in range(nz+1) for i in range(nx+1)]
        f=[]
        for j in range(nz):
            for i in range(nx):
                a=j*(nx+1)+i; q=(a,a+1,a+nx+2,a+nx+1)
                if geom.normal(v,q)[2]<0: q=q[::-1]
                f.append(q)
        uv=[geom.uv_world(v,q) for q in f]
    else:  # rock / drift: неровный купол
        r,h,seed=s; rnd=random.Random(seed); seg=10 if lod==0 else 6
        cx,cy_,cz=c; v=[]
        rings=[(1,-.1),(.82,.45),(.45,.85)]
        for rr,hh in rings:
            for i in range(seg):
                a=2*math.pi*i/seg; k=rnd.uniform(.8,1.2)
                v.append(geom.B((cx+r*rr*k*math.cos(a), cy_+h*hh*k, cz+r*rr*k*math.sin(a))))
        v.append(geom.B((cx,cy_+h,cz))); top=len(v)-1; f=[]
        for k in range(2):
            for i in range(seg):
                a=k*seg+i; b=k*seg+(i+1)%seg; f.append((a,b,b+seg,a+seg))
        f+=[(2*seg+i,2*seg+(i+1)%seg,top) for i in range(seg)]
        out=geom.normal(v,f[0]); mid=v[f[0][0]]; o=geom.B((cx,cy_,cz))
        if sum(out[k]*(mid[k]-o[k]) for k in range(3))<0: f=[q[::-1] for q in f]
        uv=[geom.uv_world(v,q) for q in f]
    return v,f,uv,m

def lightmap_uv(faces):
    n=math.ceil(math.sqrt(len(faces))); out=[]
    for i,f in enumerate(faces):
        cx,cy=(i%n)/n,(i//n)/n; pad=.08/n; s=1/n-2*pad; k=len(f)
        if k==4: pts=[(0,0),(1,0),(1,1),(0,1)]
        else: pts=[(.5+.5*math.cos(2*math.pi*j/k),.5+.5*math.sin(2*math.pi*j/k)) for j in range(k)]
        out.append([(cx+pad+s*a, cy+pad+s*b) for a,b in pts])
    return out

def object_mesh(name, lod=0):
    V=[];F=[];UV=[];M=[]
    for p in S.OBJ[name]['parts']:
        if lod and p[4]: continue
        v,f,uv,m=part_mesh(p,lod); o=len(V); V+=v
        F+=[tuple(i+o for i in q) for q in f]; UV+=uv; M+=[m]*len(f)
    return V,F,UV,M
