"""Скелет The Listener. Координаты Blender: Z вверх, лицо смотрит в -Y, левая сторона +X. T-pose."""
import numpy as np
BONES={}  # name -> (parent, head, tail, radius)  порядок = родитель раньше ребёнка
def bone(n,p,h,t,r=.05): BONES[n]=(p,np.array(h,float),np.array(t,float),r)
bone('Hips',None,(0,.01,1.28),(0,.01,1.40),.10)
bone('Spine','Hips',(0,.01,1.40),(0,.035,1.56),.075)
bone('Chest','Spine',(0,.035,1.56),(0,.04,1.72),.11)
bone('UpperChest','Chest',(0,.04,1.72),(0,.02,1.90),.11)
bone('Neck','UpperChest',(0,.02,1.90),(0,-.04,2.06),.042)
bone('Neck2','Neck',(0,-.04,2.06),(.008,-.10,2.19),.038)
bone('Head','Neck2',(.008,-.10,2.19),(.02,-.11,2.42),.09)
bone('Jaw','Head',(.01,-.12,2.215),(.014,-.19,2.15),.035)
for S,s,lift in (('Left',1,.035),('Right',-1,-.01)):
    z=1.86+lift
    bone(S+'Shoulder','UpperChest',(s*.04,.02,1.84+lift/2),(s*.19,.03,z),.045)
    bone(S+'UpperArm',S+'Shoulder',(s*.19,.03,z),(s*.67,.045,z),.042)
    bone(S+'LowerArm',S+'UpperArm',(s*.67,.045,z),(s*1.17,.02,z),.032)
    bone(S+'Hand',S+'LowerArm',(s*1.17,.02,z),(s*1.29,.015,z),.028)
    fingers={'Thumb':((1.20,-.025),(1,-.75),(.065,.055,.045),.015),'Index':((1.29,-.028),(1,-.14),(.085,.07,.06),.0115),
             'Middle':((1.295,.004),(1,0),(.095,.08,.065),.012),'Ring':((1.29,.035),(1,.10),(.088,.074,.06),.0112),'Little':((1.275,.062),(1,.24),(.07,.058,.052),.010)}
    for f,((x,y),(dx,dy),L,r) in fingers.items():
        d=np.array([s*dx,dy,0.]); d/=np.linalg.norm(d); p=np.array([s*x,y,z]); par=S+'Hand'
        for i,(seg,l) in enumerate(zip(('Proximal','Intermediate','Distal'),L)):
            q=p+d*l+np.array([0,0,-.006*i]); n=f'{S}{f}{seg}'; bone(n,par,p,q,r*(1-.14*i)); p,par=q,n
    bone(S+'UpperLeg','Hips',(s*.095,.01,1.26),(s*.11,-.005,.69),.062)
    bone(S+'LowerLeg',S+'UpperLeg',(s*.11,-.005,.69),(s*.115,.035,.095),.042)
    bone(S+'Foot',S+'LowerLeg',(s*.115,.035,.095),(s*.125,-.15,.035),.038)
    bone(S+'Toes',S+'Foot',(s*.125,-.15,.035),(s*.13,-.25,.025),.024)
ORDER=list(BONES)
