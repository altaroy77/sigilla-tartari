"""Original game-ready Mediterranean trees; tapered trunks, branching twigs, porous foliage cards. Blender 5.x."""
import bpy,math,random,sys
from mathutils import Vector
from pathlib import Path
out=Path.cwd()/'Assets'/'Sigilla'/'Art'/'Models'/'NaturalCanopy';out.mkdir(exist_ok=True,parents=True)
class MeshData:
 def __init__(self):self.v=[];self.f=[];self.uv=[]
 def quad(self,points,uv):k=len(self.v);self.v.extend(points);self.f.append((k,k+1,k+2,k+3));self.uv.append(uv)
 def tube(self,pts,radii,sides,rng):
  base=len(self.v);distance=[0]
  for i,p in enumerate(pts):
   if i:distance.append(distance[-1]+(p-pts[i-1]).length)
   axis=(pts[min(len(pts)-1,i+1)]-pts[max(0,i-1)]).normalized(); ref=Vector((0,0,1)) if abs(axis.z)<.88 else Vector((1,0,0));u=axis.cross(ref).normalized();v=axis.cross(u).normalized()
   for j in range(sides):
    a=j*2*math.pi/sides;rad=radii[i]*(1+.085*math.sin(3*a+i*.77)+.035*rng.uniform(-1,1));self.v.append(p+(u*math.cos(a)+v*math.sin(a))*rad)
  for i in range(len(pts)-1):
   for j in range(sides):
    a=base+i*sides+j;b=base+i*sides+(j+1)%sides;c=b+sides;e=a+sides;self.f.append((a,b,c,e));self.uv.append(((j/sides,distance[i]*.7),((j+1)/sides,distance[i]*.7),((j+1)/sides,distance[i+1]*.7),(j/sides,distance[i+1]*.7)))
 def obj(self,name,mat,smooth):
  mesh=bpy.data.meshes.new(name);mesh.from_pydata([tuple(v) for v in self.v],[],self.f);mesh.update();layer=mesh.uv_layers.new(name='UVMap')
  for p,coords in zip(mesh.polygons,self.uv):
   p.use_smooth=smooth
   for index,uv in zip(p.loop_indices,coords):layer.data[index].uv=uv
  o=bpy.data.objects.new(name,mesh);bpy.context.collection.objects.link(o);o.data.materials.append(mat);return o
def randvec(r):return Vector((r.uniform(-1,1),r.uniform(-1,1),r.uniform(-.5,.7))).normalized()
def material(name,color):m=bpy.data.materials.new(name);m.diffuse_color=(*color,1);return m
def tree(species,seed,index):
 bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False);r=random.Random(seed);body=MeshData();leaf=MeshData();pine=species=='Pine';olive=species=='Olive';cypress=species=='Cypress';fir=species=='Fir';height=r.uniform(10.0,13.8) if pine else r.uniform(4.5,6.6) if olive else r.uniform(11,15) if cypress else r.uniform(12,18);radius=r.uniform(.31,.43) if pine else r.uniform(.28,.5) if olive else r.uniform(.22,.37)
 bend=Vector((r.uniform(-.6,.6),r.uniform(-.6,.6),0));trunk=[Vector((0,0,0))+bend*(t*t)+Vector((.12*math.sin(t*5+seed)*t,.15*math.sin(t*6)*t,height*t)) for t in (0,.12,.28,.45,.62,.78,.9,1)];body.tube(trunk,[radius*1.35,radius*.98,radius*.79,radius*.64,radius*.46,radius*.30,radius*.16,.024],14,r)
 def card(center,size,axis):
  direction=axis.normalized();normal=randvec(r);side=direction.cross(normal)
  if side.length<.05:side=direction.cross(Vector((0,0,1)))
  if side.length<.05:side=Vector((1,0,0))
  side.normalize();w=size*r.uniform(.42,.70);start=center-direction*size*.24;end=center+direction*size*.76;leaf.quad((start-side*w,start+side*w,end+side*w,end-side*w),((0,0),(1,0),(1,1),(0,1)))
 def cluster(point,direction,radius,n):
  for k in range(n):
   q=point+randvec(r)*r.uniform(.12,radius);a=(direction*.65+randvec(r)*.75).normalized();card(q,r.uniform(.50,1.02)*radius*1.85,a)
  # Tilted horizontal fans maintain readable canopy masses from an overhead game camera.
  for k in range(max(3,n//3)):
   a=r.uniform(0,math.tau);u=Vector((math.cos(a),math.sin(a),r.uniform(-.19,.19))).normalized();v=Vector((-math.sin(a),math.cos(a),r.uniform(-.18,.18))).normalized();q=point+randvec(r)*r.uniform(.15,radius*.85);w=radius*r.uniform(.65,1.0);h=radius*r.uniform(.75,1.10);leaf.quad((q-u*w-v*h,q+u*w-v*h,q+u*w+v*h,q-u*w+v*h),((0,0),(1,0),(1,1),(0,1)))
 roots=4 if olive else 3
 for k in range(roots):
  a=(k*2*math.pi/roots)+r.uniform(-.3,.3);end=Vector((math.cos(a)*radius*1.7,math.sin(a)*radius*1.7,-.02));body.tube([Vector((0,0,.24)),end],[radius*.44,.027],7,r)
 if pine or olive:
  count=r.randint(9,12) if pine else r.randint(8,10)
  for i in range(count):
   ang=i*2*math.pi/count+r.uniform(-.25,.25);d=Vector((math.cos(ang),math.sin(ang),0));level=r.choice([.57,.64,.71,.78]) if pine else r.choice([.27,.36,.45,.54]);base=Vector((bend.x*level**2,bend.y*level**2,height*level));reach=height*(r.uniform(.31,.52) if pine else r.uniform(.37,.58));end=base+d*reach+Vector((0,0,height*(r.uniform(.13,.25) if pine else r.uniform(.24,.36))));mid=base+d*reach*.52+Vector((0,0,height*.12));body.tube([base,mid,end],[radius*r.uniform(.35,.52),radius*.18,.027],9,r)
   for j in range(4):
    t=r.uniform(.45,.98);q=base.lerp(end,t)+Vector((0,0,.08*height));turn=ang+r.uniform(-.95,.95);dd=Vector((math.cos(turn),math.sin(turn),r.uniform(.10,.62)));tail=q+dd*reach*r.uniform(.22,.43);body.tube([q,q.lerp(tail,.60)+Vector((0,0,.12)),tail],[radius*.16,.05,.009],6,r)
    for k in range(3):
     q2=q.lerp(tail,(k+1)/3);tw=(dd+randvec(r)*.54).normalized();tip=q2+tw*r.uniform(.28,.63);body.tube([q2,tip],[.026,.005],5,r);cluster(tip,tw,r.uniform(.7,1.25) if pine else r.uniform(.45,.75),r.randint(11,17))
   cluster(end,d+Vector((0,0,.4)),r.uniform(.9,1.4) if pine else .8,17)
  for i in range(16):cluster(trunk[-2]+randvec(r)*r.uniform(.4,reach*.45),randvec(r),1.0 if pine else .65,11)
 else:
  tiers=14 if cypress else 11
  for j in range(tiers):
   t=.13+.87*j/tiers;z=height*t;reach=(height*.12*(1-t)**.55 if cypress else height*.22*(1-t)**.82);count=r.randint(5,8)
   for i in range(count):
    a=i*2*math.pi/count+j*1.17+r.uniform(-.25,.25);d=Vector((math.cos(a),math.sin(a),0));base=Vector((bend.x*t*t,bend.y*t*t,z));tip=base+d*reach*r.uniform(.76,1.12)+Vector((0,0,reach*(.62 if cypress else -.08)));body.tube([base,base.lerp(tip,.5),tip],[radius*.20,.05,.008],7,r)
    for k in range(3):cluster(base.lerp(tip,(k+1)/3),d+Vector((0,0,.5 if cypress else .1)),r.uniform(.36,.64) if cypress else r.uniform(.6,.95),r.randint(7,11))
  cluster(trunk[-1],Vector((0,0,1)),.6,15)
 name=f'Natural_{species}_{index:02}';b=body.obj(name+'_Bark',material('Natural_Tree_Bark',(.25,.19,.12)),True);l=leaf.obj(name+'_Foliage',material('Natural_'+species+'_Spray',(.10,.23,.09)),False)
 bpy.ops.object.select_all(action='DESELECT');b.select_set(True);l.select_set(True);bpy.context.view_layer.objects.active=b
 bpy.ops.export_scene.fbx(filepath=str(out/(name+'.fbx')),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,global_scale=1.0,apply_scale_options='FBX_SCALE_ALL',add_leaf_bones=False,path_mode='AUTO',bake_anim=False)
 print(name,'height',height,'geometry faces',len(body.f),len(leaf.f),flush=True)
for species,count in (('Pine',4),('Olive',3),('Cypress',2),('Fir',3)):
 for i in range(1,count+1):tree(species,9000+sum(map(ord,species))*17+i*733,i)
