import numpy as np, anim
from skeleton import ORDER
out={}
for n,(fn,dur,loop) in anim.CLIPS.items():
    fr=anim.sample(n); I=np.eye(3)
    out[n+'_D']=np.array([[D.get(b,I) for b in ORDER] for D,o in fr]); out[n+'_off']=np.array([o for D,o in fr])
    out[n+'_P']=np.array([[anim.fk(D,o)[1][b] for b in ORDER] for D,o in fr])
np.savez_compressed('listener_clips.npz',**out)
