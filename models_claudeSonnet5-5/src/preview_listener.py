import numpy as np, sys, render
from PIL import Image, ImageDraw
d=dict(np.load('listener_data.npz'))
def tris(v,extra=True,posed=None):
    T=[v[t] for t in d['f']]; C=[d['vc'][t].mean(0) for t in d['f']]
    ev,tv=(d['eye_v'],d['tooth_v']) if posed is None else posed[:2]
    T+=[ev[t] for t in d['eye_f']]; C+=[np.array([.36,.35,.33])]*len(d['eye_f'])
    pv=d['pupil_v'] if posed is None else posed[2]
    T+=[pv[t] for t in d['pupil_f']]; C+=[np.array([.01,.008,.01])]*len(d['pupil_f'])
    T+=[tv[t] for t in d['tooth_f']]; C+=[np.array([.55,.5,.38])]*len(d['tooth_f'])
    return T,C
L=[(np.array([-1.2,-1.5,2.8]),(.5,.65,.8),5),(np.array([1.5,.8,2.0]),(.5,.12,.1),4)]
def view(T,C,eye,tgt,W,H,fov=30,ortho=None): return Image.fromarray(render.render(T,C,eye,tgt,fov,W,H,lights=L,amb=.22,ortho=ortho,bg=(26,34,44)))
if __name__=='__main__':
    v=d['v']; T,C=tris(v)
    a=view(T,C,(0,-6,1.25),(0,0,1.25),900,800,ortho=3.1); b=view(T,C,(6,0,1.25),(0,0,1.25),400,800,ortho=1.3)
    c=view(T,C,(0,6,1.25),(0,0,1.25),900,800,ortho=3.1); face=view(T,C,(-.22,-.85,2.24),(.01,-.1,2.27),600,800,28)
    S=Image.new('RGB',(2800,800))
    for i,(im,x) in enumerate(zip((a,b,c,face),(0,900,1300,2200))): S.paste(im,(x,0))
    S.save('../Previews/listener_turnaround.png'); S.resize((1400,400)).save('/tmp/t.png'); face.save('/tmp/face.png')
