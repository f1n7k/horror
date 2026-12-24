"""Простой программный растеризатор для черновой проверки (НЕ Blender и НЕ Unity)."""
import numpy as np
def render(tris,cols,eye,target,fov=65,W=1200,H=700,lights=None,emit=None,bg=(20,30,44),amb=.38,ortho=None):
    eye=np.array(eye,float); f=np.array(target,float)-eye; f/=np.linalg.norm(f)
    up=np.array([0,0,1.]) if abs(f[2])<.99 else np.array([0,1.,0])
    r=np.cross(f,up); r/=np.linalg.norm(r); u=np.cross(r,f)
    img=np.zeros((H,W,3))+np.array(bg)/255; zb=np.full((H,W),np.inf); foc=W/2/np.tan(np.radians(fov)/2)
    for t,c,e in zip(tris,cols,emit if emit is not None else [0]*len(tris)):
        n=np.cross(t[1]-t[0],t[2]-t[0]); l=np.linalg.norm(n)
        if l<1e-12: continue
        n/=l; cen=t.mean(0)
        if np.dot(n,eye-cen)<0 and ortho is None: n=-n
        cam=(t-eye)@np.stack([r,u,f]).T
        poly=list(cam)
        if ortho is None:   # отсечение ближней плоскостью
            out=[]
            for i in range(3):
                a,b=poly[i],poly[(i+1)%3]
                if a[2]>.05: out.append(a)
                if (a[2]>.05)!=(b[2]>.05): out.append(a+(b-a)*(.05-a[2])/(b[2]-a[2]))
            poly=out
            if len(poly)<3: continue
        if e: shade=np.array(c)
        else:
            light=amb+.32*abs(n@np.array([.35,-.55,.76]))
            light=np.array([light]*3)
            for p,lc,rad in (lights or []):
                d=p-cen; dist=np.linalg.norm(d)
                if dist<rad: light=light+np.array(lc)*max(0,n@d/dist)*(1-dist/rad)**2*1.6
            shade=np.array(c)*light
        pts=[]
        for p in poly:
            if ortho is None: pts.append((W/2+foc*p[0]/p[2],H/2-foc*p[1]/p[2],1/p[2]))
            else: pts.append((W/2+p[0]*W/ortho,H/2-p[1]*W/ortho,-p[2]))
        for k in range(1,len(pts)-1):
            (x0,y0,w0),(x1,y1,w1),(x2,y2,w2)=pts[0],pts[k],pts[k+1]
            ax,bx=int(max(0,min(x0,x1,x2))),int(min(W-1,max(x0,x1,x2)))+1
            ay,by=int(max(0,min(y0,y1,y2))),int(min(H-1,max(y0,y1,y2)))+1
            den=(y1-y2)*(x0-x2)+(x2-x1)*(y0-y2)
            if ax>=bx or ay>=by or abs(den)<1e-9: continue
            X,Y=np.meshgrid(np.arange(ax,bx)+.5,np.arange(ay,by)+.5)
            a=((y1-y2)*(X-x2)+(x2-x1)*(Y-y2))/den; b=((y2-y0)*(X-x2)+(x0-x2)*(Y-y2))/den; g=1-a-b
            inside=(a>=-1e-6)&(b>=-1e-6)&(g>=-1e-6)
            z=-(a*w0+b*w1+g*w2)   # меньше = ближе
            sub=zb[ay:by,ax:bx]; m=inside&(z<sub); sub[m]=z[m]; img[ay:by,ax:bx][m]=shade
    return (np.clip(img,0,1)*255).astype(np.uint8)
