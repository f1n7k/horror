"""Чистая геометрия (без bpy). Вход: координаты Unity (x, y-вверх, z-внутрь).
Выход: координаты Blender (-x, -z, y), грани с внешними нормалями."""
import math
def B(p): return (-p[0], -p[2], p[1])

def box(c, s):
    cx,cy,cz = B(c); hx,hy,hz = s[0]/2, s[2]/2, s[1]/2
    v=[(cx+dx*hx, cy+dy*hy, cz+dz*hz) for dx in(-1,1) for dy in(-1,1) for dz in(-1,1)]
    f=[(0,1,3,2),(4,6,7,5),(0,4,5,1),(2,3,7,6),(0,2,6,4),(1,5,7,3)]
    return v,f

def cyl(c, r, h, axis, seg):
    c=B(c); a={'x':0,'z':1,'y':2}[axis]        # ось Unity -> индекс Blender
    u,w=[(1,2),(2,0),(0,1)][a]
    v=[]
    for e in (-h/2,h/2):
        for i in range(seg):
            t=2*math.pi*i/seg; p=list(c)
            p[a]+=e; p[u]+=r*math.cos(t); p[w]+=r*math.sin(t); v.append(tuple(p))
    f=[(i,(i+1)%seg,seg+(i+1)%seg,seg+i) for i in range(seg)]
    f+=[tuple(range(seg-1,-1,-1)), tuple(range(seg,2*seg))]
    return v,f

def normal(v,f):
    nx=ny=nz=0.0
    for i in range(len(f)):
        a=v[f[i]]; b=v[f[(i+1)%len(f)]]
        nx+=(a[1]-b[1])*(a[2]+b[2]); ny+=(a[2]-b[2])*(a[0]+b[0]); nz+=(a[0]-b[0])*(a[1]+b[1])
    l=math.sqrt(nx*nx+ny*ny+nz*nz) or 1.0
    return (nx/l,ny/l,nz/l)

def uv_world(v,f,tile=2.0):
    n=normal(v,f); a=max(range(3),key=lambda i:abs(n[i]))
    u,w=[(1,2),(0,2),(0,1)][a]
    s = -1 if (a==0 and n[0]<0) or (a==1 and n[1]>0) else 1
    return [(s*v[i][u]/tile, v[i][w]/tile) for i in f]

def uv_fit(v,f):
    """UV 0..1 на грани (таблички, экраны), читается без зеркалирования."""
    n=normal(v,f); up=(0,0,1) if abs(n[2])<.9 else (0,1,0)
    r=(up[1]*n[2]-up[2]*n[1], up[2]*n[0]-up[0]*n[2], up[0]*n[1]-up[1]*n[0])
    t=(n[1]*r[2]-n[2]*r[1], n[2]*r[0]-n[0]*r[2], n[0]*r[1]-n[1]*r[0])
    P=[(sum(v[i][k]*r[k] for k in range(3)), sum(v[i][k]*t[k] for k in range(3))) for i in f]
    x0,y0=min(p[0] for p in P),min(p[1] for p in P)
    w=max(p[0] for p in P)-x0 or 1; h=max(p[1] for p in P)-y0 or 1
    return [((p[0]-x0)/w,(p[1]-y0)/h) for p in P]
