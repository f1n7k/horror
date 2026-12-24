import numpy as np, anim, preview_listener as PL
from anim import *
from PIL import Image, ImageDraw
d=np.load('listener_data.npz'); v,W=d['v'],d['W']; idx={n:i for i,n in enumerate(ORDER)}
def skin(D,off):
    R,P=fk(D,off); Rm=np.array([R[n] for n in ORDER]); T=np.array([P[n]-R[n]@H0(n) for n in ORDER])
    out=np.einsum('vb,bij,vj->vi',W,Rm,v)+W@T
    rig=lambda pts,b: pts@R[b].T+(P[b]-R[b]@H0(b))
    tv=np.array([rig(p,ORDER[b]) for p,b in zip(d['tooth_v'],d['tooth_bone'])])
    return out,(rig(d['eye_v'],'Head'),tv,rig(d['pupil_v'],'Head'))
sheet=Image.new('RGB',(1600,840)); 
for k,name in enumerate(CLIPS):
    fr=anim.sample(name); prev=None; step=0; low=9
    for D,o in fr:
        R,P=fk(D,o); pts=np.array([P[n] for n in ORDER])
        if prev is not None: step=max(step,np.linalg.norm(pts-prev,axis=1).max())
        prev=pts
    for i in range(0,len(fr),max(1,len(fr)//8)): low=min(low,skin(*fr[i])[0][:,2].min())
    loop=max(np.abs(fr[0][0][n]-fr[-1][0][n]).max() for n in fr[0][0])
    print(f'{name:10s} кадров {len(fr):3d} макс. сдвиг сустава/кадр {step:.3f} м, нижняя точка {low:+.3f} м, стык цикла {loop:.4f}' if CLIPS[name][2] else f'{name:10s} кадров {len(fr):3d} макс. сдвиг сустава/кадр {step:.3f} м, нижняя точка {low:+.3f} м')
    pick={'Idle':.2,'Stalk':.15,'Walk':.2,'Run':.15,'Lunge':.9,'Crawl':.15,'StandOver':1.0}[name]
    out,extra=skin(*fr[int(pick*(len(fr)-1))]); T,C=PL.tris(out,posed=extra)
    im=PL.view(T,C,(5,-3.2,1.5),(0,-.2,1.05),400,420,fov=34); ImageDraw.Draw(im).text((10,10),name,fill='white')
    sheet.paste(im,((k%4)*400,(k//4)*420))
c,n=face_of(*standover(1.0)); print('StandOver: расстояние лицо–камера',round(float(np.linalg.norm(c-CAMERA)),3),'м; лицо смотрит на камеру, cos=',round(float(n@(CAMERA-c)/np.linalg.norm(CAMERA-c)),3))
out,extra=skin(*standover(.85)); T,C=PL.tris(out,posed=extra)
pov=PL.view(T,C,tuple(CAMERA),tuple(face_of(*standover(.85))[0]),400,420,fov=70); ImageDraw.Draw(pov).text((10,10),'StandOver: player view',fill='white')
sheet.paste(pov,(1200,420)); sheet.save('../Previews/listener_animations.png')
