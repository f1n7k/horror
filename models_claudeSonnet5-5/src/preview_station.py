import numpy as np, json, geom, meshes, render, station_data as S
from PIL import Image, ImageDraw
MAT=json.load(open('../Station/Textures/materials.json'))
def avg(m):
    try: return np.array(Image.open(f'../Station/Textures/{m}_BaseColor.png').convert('RGB').resize((1,1),Image.LANCZOS))[0,0]/255
    except FileNotFoundError: return np.array(MAT[m]['color'])
AV={m:avg(m) for m in MAT}
LC={'Cool':(.45,.75,1),'Red':(1,.18,.1),'Amber':(1,.65,.25)}
lights=[(np.array(geom.B(p)),LC[n.split('_')[1]],9) for n,p in S.MARK if n.startswith('LIGHT')]
def scene(skip):
    T=[];C=[];E=[]
    for n,o in S.OBJ.items():
        if o['group'] in skip: continue
        V,F,UV,M=meshes.object_mesh(n); V=np.array(V)
        for f,m in zip(F,M):
            if m=='GlassFrost' and o['group']=='Glass': continue
            for k in range(1,len(f)-1):
                t=V[[f[0],f[k],f[k+1]]]
                # крупные грани дробим, чтобы свет был неравномерным
                st=[t]
                while st:
                    t=st.pop(); e=[np.linalg.norm(t[(i+1)%3]-t[i]) for i in range(3)]; i=int(np.argmax(e))
                    if e[i]>1.2:
                        a,b,c=t[i],t[(i+1)%3],t[(i+2)%3]; h=(a+b)/2; st+=[np.array([a,h,c]),np.array([h,b,c])]
                    else: T.append(t);C.append(AV[m]);E.append('emit' in MAT[m])
    return T,C,E
full=scene(()); 
def shot(name,eye,tgt,sc=full,fov=75,**kw):
    T,C,E=sc; B=geom.B
    im=render.render(T,C,B(eye),B(tgt),fov,lights=lights,emit=E,**kw); Image.fromarray(im).save(f'../Previews/{name}.png')
shot('facade',(-19,8,-24),(0,0,9),fov=65)
shot('lobby',(7.8,1.75,11),(-3,1,5.5),fov=90,amb=.25)
shot('generator',(-8,2.1,16),(-17,.9,25),fov=85,amb=.25)
shot('operator',(-5,2.2,16),(3,.9,25),fov=85,amb=.25)
shot('top_cutaway',(0,48,-12),(0,0,13),scene(('Roof',))if False else scene(('Roof',)),fov=55) if False else None
nc=scene(('Roof','Lamps'))
keep=[i for i,t in enumerate(nc[0]) if not (t[:,2].min()>3.35)]
shot('top_cutaway',(0,42,-16),(0,0,13),tuple([a[i] for i in keep] for a in nc),fov=58)
sheet=Image.new('RGB',(1200,700*1),(0,0,0))
g=[Image.open(f'../Previews/{n}.png').resize((600,350)) for n in('facade','top_cutaway','lobby','generator','operator')]
sheet=Image.new('RGB',(1200,1050))
for i,im in enumerate(g): sheet.paste(im,((i%2)*600,(i//2)*350))
sheet.save('/tmp/sheet.png')
