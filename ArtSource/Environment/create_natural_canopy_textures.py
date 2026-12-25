"""Original Mediterranean foliage card and bark textures. No external images."""
from PIL import Image,ImageDraw,ImageFilter
from pathlib import Path
import math,random,numpy as np
out=Path('Assets/Sigilla/Art/Textures/NaturalCanopy');N=1024
for species in ('Pine','Olive','Cypress','Fir'):
 r=random.Random(13717+sum(map(ord,species)));im=Image.new('RGBA',(N,N),(0,0,0,0));d=ImageDraw.Draw(im)
 def line(a,b,c,w):d.line([a,b],fill=c,width=w)
 def spray(a,b,depth=0):
  dx,dy=b[0]-a[0],b[1]-a[1];L=math.hypot(dx,dy);angle=math.atan2(dy,dx)
  line(a,b,(92,76,45,255),max(2,int(5-depth)))
  for i in range(1,12):
   t=i/12;x=a[0]+dx*t;y=a[1]+dy*t
   for side in (-1,1):
    if species in ('Pine','Fir'):
     for j in range(5 if species=='Pine' else 4):
      th=angle+side*r.uniform(.25,1.3)+r.uniform(-.24,.24);ll=r.uniform(43,94)*(1-.32*t)
      base=(r.randint(39,70),r.randint(74,108),r.randint(29,55),255);end=(x+math.cos(th)*ll,y+math.sin(th)*ll);line((x,y),end,base,r.randint(2,4));
      if j%2==0:line((x,y),(end[0],end[1]),(r.randint(62,95),r.randint(91,126),r.randint(39,65),255),1)
    else:
     th=angle+side*r.uniform(.4,1.0);ll=r.uniform(34,65)*(1-.22*t);wid=ll*(.19 if species=='Olive' else .12);vx,vy=math.cos(th),math.sin(th);ux,uy=-vy,vx
     tip=(x+vx*ll,y+vy*ll);mid=(x+vx*ll*.52,y+vy*ll*.52);col=(r.randint(64,109),r.randint(84,127),r.randint(51,82),255) if species=='Olive' else (r.randint(30,58),r.randint(63,94),r.randint(34,55),255)
     d.polygon([(x,y),(mid[0]+ux*wid,mid[1]+uy*wid),tip,(mid[0]-ux*wid,mid[1]-uy*wid)],fill=col);line((x,y),tip,(112,125,83,200),1)
 for i in range(7):
  a=(N*.5+r.uniform(-26,26),N*.9-r.uniform(0,320));angle=-math.pi/2+(i-3)*.255+r.uniform(-.12,.12);length=r.uniform(340,620)*(1-abs(i-3)*.07);b=(a[0]+math.cos(angle)*length,a[1]+math.sin(angle)*length);spray(a,b)
  for j in range(2,6):
   t=j/6;origin=(a[0]+(b[0]-a[0])*t,a[1]+(b[1]-a[1])*t)
   for side in (-1,1):
    th=angle+side*r.uniform(.5,1.1);ll=r.uniform(100,190)*(1-t*.35);spray(origin,(origin[0]+math.cos(th)*ll,origin[1]+math.sin(th)*ll),1)
 im.resize((512,512),Image.Resampling.LANCZOS).save(out/(species+'_Spray.png'))
# bark pattern: deep seams and weathered grey-brown ridges, with vertical directional texture
r=np.random.default_rng(744);h=w=512;coarse=Image.fromarray(np.uint8(r.random((64,64))*255)).resize((w,h),Image.Resampling.BICUBIC);noise=np.asarray(coarse).astype(float)/255;arr=np.zeros((h,w,3));yy,xx=np.mgrid[:h,:w];ridge=np.sin((xx+4*np.sin(yy/31)+2*np.sin(yy/11))*.105)+.42*np.sin(xx*.31+np.sin(yy/28)*3);shade=np.clip(.72+.18*ridge+.23*(noise-.5)+.055*r.normal(size=(h,w)),.27,1.08);arr[:]=np.array([105,83,64]);arr*=shade[:,:,None];Image.fromarray(np.uint8(np.clip(arr,0,255))).save(out/'Bark.png')
