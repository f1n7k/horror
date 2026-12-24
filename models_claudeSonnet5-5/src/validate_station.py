"""Проверка проходимости: заливка сетки 0.1 м капсулой игрока (r=0.3, рост 1.75)."""
import numpy as np, collections, station_data as S, meshes
from PIL import Image, ImageDraw, ImageFont
R=.3; G=.1; X0,X1,Z0,Z1=-23,23,-12,32
nx,nz=int((X1-X0)/G),int((Z1-Z0)/G); blocked=np.zeros((nz,nx),bool)
for n,c,s,parent in S.COL:
    if parent and parent.startswith('Door_'): continue   # двери открываются скриптом
    y0,y1=c[1]-s[1]/2,c[1]+s[1]/2
    floor=0 if c[2]>=-.2 else -.9
    if y1<=floor+.3 or y0>=floor+1.75 or n.startswith('Stair_') or n=='Porch': continue
    i0=max(0,int((c[0]-s[0]/2-R-X0)/G)); i1=max(0,min(nx,int(np.ceil((c[0]+s[0]/2+R-X0)/G))))
    j0=max(0,int((c[2]-s[2]/2-R-Z0)/G)); j1=max(0,min(nz,int(np.ceil((c[2]+s[2]/2+R-Z0)/G))))
    blocked[j0:j1,i0:i1]=True
cell=lambda x,z:(int((z-Z0)/G),int((x-X0)/G))
seen=np.zeros_like(blocked); q=collections.deque([cell(0,-10)]); seen[q[0]]=True
while q:
    j,i=q.popleft()
    for a,b in ((j+1,i),(j-1,i),(j,i+1),(j,i-1)):
        if 0<=a<nz and 0<=b<nx and not blocked[a,b] and not seen[a,b]: seen[a,b]=True; q.append((a,b))
def near(x,z,r=1.5):
    j,i=cell(x,z); k=int(r/G); return seen[max(0,j-k):j+k+1, max(0,i-k):i+k+1].any()
fail=0
for n,(x0,x1,z0,z1) in S.ROOMS.items():
    j0,i0=cell(x0,z0); j1,i1=cell(x1,z1)
    free=(~blocked[j0:j1,i0:i1]).sum(); got=seen[j0:j1,i0:i1].sum()
    print(f'{n:10s} доступно {got/max(free,1):6.1%} свободной площади'); fail+= got<.9*free
inter=[n for n in S.OBJ if n.startswith('Interact_')]
bad=[n for n in inter if not near(S.OBJ[n]['pivot'][0],S.OBJ[n]['pivot'][2])]
print('интерактивных объектов:',len(inter),'недостижимых:',bad)
# дверные проёмы не перекрыты мебелью (зона 0.8 м по обе стороны)
for n,c,s,p in S.COL:
    if p and p.startswith('Door_'):
        along_x=s[0]>s[2]
        for d in (-.8,-.4,0,.4,.8):
            j,i=cell(c[0]+(0 if along_x else d), c[2]+(d if along_x else 0))
            if not seen[j,i]: print('ПЕРЕКРЫТО',n,d); fail+=1
names=collections.Counter(n for n,*_ in S.COL)
tri=0; inward=0
for name in S.OBJ:
    for p in S.OBJ[name]['parts']:
        v,f,uv,m=meshes.part_mesh(p); tri+=sum(len(q)-2 for q in f)
        if p[0] in('box','cyl'):   # знаковый объём > 0 => нормали наружу
            vol=sum(np.dot(v[q[0]],np.cross(v[q[k]],v[q[k+1]])) for q in f for k in range(1,len(q)-1))
            inward+= vol<=0
print('объектов:',len(S.OBJ),'коллайдеров:',len(S.COL),'треугольников LOD0:',tri,'вывернутых тел:',inward,'ОШИБОК:',fail+len(bad))
# ---- герметичность: двери ЗАКРЫТЫ, из помещения нельзя выйти наружу ----
full=np.zeros_like(blocked)
for n,c,s,parent in S.COL:
    if c[1]+s[1]/2<=.3 or c[1]-s[1]/2>=1.75 or n.startswith(('Stair_','Porch','Boundary')): continue
    i0,i1=[max(0,min(nx,int((c[0]+k*(s[0]/2)-X0)/G)+(k>0))) for k in(-1,1)]
    j0,j1=[max(0,min(nz,int((c[2]+k*(s[2]/2)-Z0)/G)+(k>0))) for k in(-1,1)]
    full[j0:j1,i0:i1]=True
from scipy import ndimage
lab,_=ndimage.label(~full); out=lab[cell(0,-10)]; leaks=[]
for n,(x0,x1,z0,z1) in S.ROOMS.items():
    j0,i0=cell(x0+.4,z0+.4); j1,i1=cell(x1-.4,z1-.4)
    if (lab[j0:j1,i0:i1]==out).any(): leaks.append(n)
print('помещения с дырой наружу при закрытых дверях:',leaks); fail+=len(leaks)
# ---- план ----
K=28; W,Hh=int((X1-X0)*K),int((Z1-Z0)*K)
im=Image.new('RGB',(W,Hh),(205,214,224)); d=ImageDraw.Draw(im)
px=lambda x,z:((x-X0)*K,(Z1-z)*K)
def rect(c,s,fill):
    a=px(c[0]-s[0]/2,c[2]+s[2]/2); b=px(c[0]+s[0]/2,c[2]-s[2]/2); d.rectangle([a,b],fill=fill)
for n,(x0,x1,z0,z1) in S.ROOMS.items(): d.rectangle([px(x0,z1),px(x1,z0)],fill=(62,76,92))
rect((0,0,-2.3),(4,0,4.4),(100,110,122))
for n,c,s,p in S.COL:
    if n.startswith(('Floor','Ceiling','Ground','Boundary','Stair','Drift','IceRock')): continue
    y0=c[1]-s[1]/2
    if y0>2.0: continue
    col=(235,160,60) if p and p.startswith('Door_') else (90,200,230) if 'Glass' in n else (15,20,28) if n.startswith(('Ext','Air','Lob','Cor','Gen_','Op_')) else (150,105,90)
    rect(c,s,col)
font=ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf',20)
RU={'Airlock':'Тамбур-шлюз','Lobby':'Вестибюль','Medical':'Медблок','Research':'Лаборатория','Corridor':'Главный коридор','Generator':'Генераторная','Operator':'Операторская','Storage':'Склад'}
for n,(x0,x1,z0,z1) in S.ROOMS.items():
    y=(z0+z1)/2 if n!='Operator' else 23
    d.text(px((x0+x1)/2 if n!='Corridor' else 7,y),RU[n],font=font,fill='white',anchor='mm')
d.text(px(0,-6),'▲ ВХОД (спавн z=-10)',font=font,fill=(30,40,55),anchor='mm')
d.text((12,10),'YŌHAKU — станция 42×30 м, вид сверху. Юг внизу, X вправо, Z вверх.',font=font,fill=(20,30,40))
im.save('../Station/YOHaku_Station_Layout.png')
