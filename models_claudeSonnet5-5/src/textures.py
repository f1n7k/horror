"""Бесшовные PBR-наборы: BaseColor, Normal (OpenGL, Unity), MetallicSmoothness (R=metal, A=smooth)."""
import numpy as np, json
from PIL import Image, ImageDraw, ImageFont
T='../Station/Textures/'; rng=np.random.default_rng(3)
def noise(n,beta):
    f=np.fft.fftfreq(n); r=np.hypot(*np.meshgrid(f,f)); r[0,0]=1
    a=np.fft.ifft2(np.fft.fft2(rng.standard_normal((n,n)))/r**beta).real
    a-=a.min(); return a/a.max()
def save(a,name): Image.fromarray((np.clip(a,0,1)*255).astype(np.uint8)).save(T+name+'.png',optimize=True)
MAT={}
def pbr(name,color,metal,smooth,bump,n=1024,wear=None,grime=.35,frost=0,pattern=None,speck=0):
    big,mid,fine=noise(n,1.8),noise(n,1.2),noise(n,.5)
    c=np.array(color)/255*(1+(mid-.5)[...,None]*.22+(fine-.5)[...,None]*.1)
    c*=1-grime*np.clip(big-.55,0,1)[...,None]
    h=mid*.6+fine*.4; m=np.full((n,n),float(metal)); s=smooth+(.5-mid)*.2
    if wear:
        w=np.clip((noise(n,1.45)-.66)*9,0,1); c=c*(1-w[...,None])+np.array(wear)/255*(.7+fine*.6)[...,None]*w[...,None]
        h-=w*.35; s=s*(1-w)+.15*w; m*=1-w*.7
    if pattern=='tiles' or pattern=='panels':
        k=4 if pattern=='tiles' else 2; y,x=np.mgrid[0:n,0:n]
        g=(x%(n//k)<4)|((y%(n//k)<4) if pattern=='tiles' else False); c[g]*=.55; h[g]-=1.0
    if pattern=='weave':
        y,x=np.mgrid[0:n,0:n]; wv=np.sin(x*np.pi/4)*np.sin(y*np.pi/4); h+=wv*.4; c*=1+wv[...,None]*.06
    if speck: sp=noise(n,.1)>1-speck; c[sp]*=.6
    if frost:
        fr=np.clip((noise(n,1.35)-(1-frost))*4,0,1); c=c*(1-fr[...,None])+np.array([.80,.87,.92])*fr[...,None]; s=s*(1-fr)+.35*fr; m*=1-fr
    gx=(np.roll(h,-1,1)-np.roll(h,1,1))*bump; gy=(np.roll(h,1,0)-np.roll(h,-1,0))*bump
    nv=np.dstack([-gx,-gy,np.ones_like(h)]); nv/=np.linalg.norm(nv,axis=2,keepdims=True)
    save(c,name+'_BaseColor'); save(nv*.5+.5,name+'_Normal')
    ms=np.zeros((n,n,4)); ms[...,0]=m; ms[...,3]=s; save(ms,name+'_MetallicSmoothness')
    MAT[name]=dict(color=[x/255 for x in color],metal=metal,smooth=smooth,maps=True)
pbr('PaintBlue',(48,72,96),.35,.45,3,wear=(112,56,36),frost=.12)
pbr('PaintPanel',(137,150,156),.1,.3,2,pattern='panels',wear=(90,88,84))
pbr('PaintOchre',(150,108,44),.3,.4,3,wear=(105,48,30))
pbr('Concrete',(92,96,98),0,.18,5,speck=.02,grime=.6)
pbr('FloorVinyl',(56,70,76),0,.5,1.5,pattern='tiles',speck=.03,grime=.6)
pbr('MetalDark',(52,58,66),.85,.48,2,wear=(96,62,46),frost=.10)
pbr('MetalRust',(120,58,38),.55,.22,6,wear=(70,76,82))
pbr('Rubber',(24,26,28),0,.25,3,512)
pbr('PlasticDark',(36,40,45),0,.5,1,512)
pbr('FabricRed',(132,44,34),0,.1,3,512,pattern='weave')
pbr('Wood',(104,77,52),0,.25,3,512,pattern='panels')
pbr('Snow',(208,218,228),0,.3,5,grime=.15,speck=.004)
pbr('Ice',(138,184,208),0,.82,4,512,grime=.1)
pbr('Paper',(202,197,180),0,.12,1,512,grime=.5)
pbr('PaperPlain',(196,202,200),0,.25,1,512)
# стекло с инеем: альфа гуще к краям
n=1024; y,x=np.mgrid[0:n,0:n]/(n-1); edge=1-np.minimum(np.minimum(x,1-x),np.minimum(y,1-y))*2
fr=np.clip(edge**3*1.3+(noise(n,1.3)-.55)*1.2,0,1); drops=(noise(n,.35)>.86)*.25
g=np.zeros((n,n,4)); g[...,:3]=np.array([.42,.58,.68])+fr[...,None]*np.array([.4,.33,.27]); g[...,3]=np.clip(.16+fr*.75+drops,0,.95)
save(g,'GlassFrost_BaseColor'); MAT['GlassFrost']=dict(color=[.5,.65,.75],alpha=.35,metal=0,smooth=.85)
font=lambda s:ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf',s)
# диагностический экран
im=Image.new('RGB',(1024,640),(4,18,24)); d=ImageDraw.Draw(im)
for i in range(0,1024,64): d.line([i,0,i,640],fill=(10,44,52))
for i in range(0,640,64): d.line([0,i,1024,i],fill=(10,44,52))
d.text((30,20),'YŌHAKU STATION // DIAGNOSTICS',font=font(34),fill=(100,220,230))
for i,(k,v,bad) in enumerate([('MAIN POWER','OFFLINE',1),('AUX GENERATOR','STANDBY',0),('HEATING','FAILURE',1),('EXT. TEMP','-52 C',0),('AIRLOCK','CYCLING',1),('CREW SIGNAL','0 / 11',1)]):
    d.text((30,100+i*52),f'{k:<16}',font=font(26),fill=(90,170,185)); d.text((360,100+i*52),v,font=font(26),fill=(230,80,60) if bad else (120,230,170))
pts=[(30+i*6,540+int(rng.normal(0,6))-(80 if i in(71,72) else 0)) for i in range(160)]; d.line(pts,fill=(100,230,200),width=3)
im.save(T+'Screen_BaseColor.png'); MAT['Screen']=dict(color=[.1,.45,.5],emit=1.2,metal=0,smooth=.7)
for k,(a,b) in {'AIRLOCK':('ШЛЮЗ','AIRLOCK'),'LOBBY':('ВЕСТИБЮЛЬ','LOBBY'),'MEDICAL':('МЕДБЛОК','MEDICAL'),'RESEARCH':('ЛАБОРАТОРИЯ','RESEARCH'),
  'GENERATOR':('ГЕНЕРАТОРНАЯ','GENERATOR'),'CONTROL':('ОПЕРАТОРСКАЯ','CONTROL'),'STORAGE':('СКЛАД','STORAGE')}.items():
    im=Image.new('RGB',(512,128),(22,36,50)); d=ImageDraw.Draw(im); d.rectangle([4,4,507,123],outline=(190,200,205),width=3); d.rectangle([14,16,28,112],fill=(196,142,50))
    d.text((270,46),a,font=font(44),fill=(226,232,236),anchor='mm'); d.text((270,96),b,font=font(26),fill=(130,190,205),anchor='mm')
    im.save(T+f'Sign_{k}_BaseColor.png'); MAT['Sign_'+k]=dict(color=[.25,.35,.45],metal=0,smooth=.4)
for k,c,e in [('LampCool',(150,225,255),3),('LampRed',(255,40,25),3),('LampAmber',(255,165,60),2.5)]:
    MAT[k]=dict(color=[v/255 for v in c],emit=e,metal=0,smooth=.6)
json.dump(MAT,open('../Station/Textures/materials.json','w'),indent=1)
