import bpy,math,random,pathlib,tempfile
from mathutils import Vector
root=pathlib.Path.cwd();out=root/'Assets'/'Sigilla'/'Art'/'Models';source=root/'ArtSource'/'Environment'
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False);bpy.context.preferences.filepaths.save_version=0
mats=[]
for n,c in [('Greece_Pine_Bark',(.31,.22,.15)),('Greece_Pine_Shadow',(.13,.25,.18)),('Greece_Pine_Middle',(.24,.38,.23)),('Greece_Pine_Sun',(.38,.47,.29)),('Greece_Scrub_Dry',(.48,.46,.24)),('Greece_Scrub_Flower',(.71,.61,.35))]:
 m=bpy.data.materials.new(n);m.diffuse_color=(*c,1);mats.append(m)
def object_mesh(n,v,f,mi):
 m=bpy.data.meshes.new(n);m.from_pydata(v,[],f);m.update();o=bpy.data.objects.new(n,m);bpy.context.collection.objects.link(o)
 for mat in mats:m.materials.append(mat)
 for p,i in zip(m.polygons,mi):p.material_index=i;p.use_smooth=False
 return o
def tube(v,f,mi,points,radii,N=9):
 off=len(v);points=[Vector(p) for p in points]
 for j,p in enumerate(points):
  axis=(points[min(len(points)-1,j+1)]-points[max(0,j-1)]).normalized();side=axis.cross(Vector((0,1,0)))
  if side.length<.05:side=axis.cross(Vector((1,0,0)))
  side.normalize();face=side.cross(axis).normalized()
  for i in range(N):a=i*math.tau/N;v.append(p+(side*math.cos(a)+face*math.sin(a))*radii[j]*(1+.07*math.sin(a*3+j)))
 for j in range(len(points)-1):
  for i in range(N):a=off+j*N+i;b=off+j*N+(i+1)%N;f.append((a,b,b+N,a+N));mi.append(0)
 f.extend([tuple(off+j for j in range(N-1,-1,-1)),tuple(off+(len(points)-1)*N+j for j in range(N))]);mi.extend([0,0])
def tuft(v,f,mi,c,rx,ry,rz,rng,seed,scrub=False):
 c=Vector(c);off=len(v);N=11;B=6
 for j in range(B+1):
  th=math.pi*j/B
  for i in range(N):
   a=i*math.tau/N;r=1+.14*math.sin(a*3+seed+j*.5)+.07*rng.uniform(-1,1);v.append(c+Vector((math.sin(th)*math.cos(a)*rx*r,math.sin(th)*math.sin(a)*ry*r,math.cos(th)*rz*r)))
 for j in range(B):
  for i in range(N):a=off+j*N+i;b=off+j*N+(i+1)%N;f.append((a,a+N,b+N,b));base=1 if j>=4 else 3 if j<2 else 2;mi.append(4 if scrub and rng.random()<.30 else base)
 # handful of needles/lanceolate leaf planes break each crown contour.
 for i in range(14):
  a=rng.uniform(0,math.tau);z=rng.uniform(-.45,.65);center=c+Vector((math.cos(a)*rx*.92,math.sin(a)*ry*.92,z*rz));d=Vector((math.cos(a),math.sin(a),rng.uniform(.05,.4))).normalized();side=Vector((-d.y,d.x,.03)).normalized();length=rng.uniform(.09,.24);w=length*.40;k=len(v);v.extend([center-side*w*.5,center+side*w*.5,center+d*length]);f.append((k,k+1,k+2));mi.append(3 if not scrub else 4)
def export(name,objects):
 bpy.ops.object.select_all(action='DESELECT');[o.select_set(True) for o in objects];bpy.context.view_layer.objects.active=objects[0];bpy.ops.export_scene.fbx(filepath=str(out/(name+'.fbx')),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,bake_space_transform=False,add_leaf_bones=False,mesh_smooth_type='FACE')
for variant in range(4):
 rng=random.Random(301+variant*73);v=[];f=[];mi=[];lv=[];lf=[];lmi=[];h=3.45+variant*.36;lean=Vector((rng.uniform(-.32,.32),rng.uniform(-.25,.25),0));tube(v,f,mi,[(0,0,0),(lean.x*.2,lean.y*.2,h*.23),(lean.x*.65,lean.y*.65,h*.57),(lean.x,lean.y,h)],[.24,.19,.12,.055],11)
 for j in range(6+variant%2):
  a=j*math.tau/(6+variant%2)+rng.uniform(-.35,.35);radius=1.05+variant*.15+rng.uniform(-.25,.45);tip=Vector((lean.x+math.cos(a)*radius,lean.y+math.sin(a)*radius,h+rng.uniform(-.25,.14)));start=Vector((lean.x*.65,lean.y*.65,h*.72));mid=start.lerp(tip,.48)+Vector((0,0,.24));tube(v,f,mi,[start,mid,tip],[.08,.054,.022],7)
  for k in range(3):
   aa=a+(k-1)*.66;cl=tip+Vector((math.cos(aa)*(.32+rng.random()*.32),math.sin(aa)*(.30+rng.random()*.30),rng.uniform(-.11,.22)));tuft(lv,lf,lmi,cl,.61+rng.random()*.26,.56+rng.random()*.24,.30+rng.random()*.22,rng,j+k)
 tuft(lv,lf,lmi,(lean.x,lean.y,h+.29),.74,.72,.47,rng,8)
 bark=object_mesh('Windswept pine trunk '+str(variant),v,f,mi);leaves=object_mesh('Umbrella pine crown '+str(variant),lv,lf,lmi);export(f'Aegean_StonePine_{variant+1:02d}',[bark,leaves]);bark.location.x=leaves.location.x=(variant-1.5)*5.5
for variant in range(3):
 rng=random.Random(899+variant*44);v=[];f=[];mi=[];N=5+variant
 for j in range(N):
  a=j*math.tau/N+rng.uniform(-.3,.3);rad=.32+rng.uniform(0,.15);c=(math.cos(a)*rad,math.sin(a)*rad,.26+rng.uniform(-.04,.18));tuft(v,f,mi,c,.23+rng.random()*.1,.18+rng.random()*.15,.22+rng.random()*.13,rng,j,True)
 o=object_mesh('Individual aromatic shrub '+str(variant),v,f,mi);export(f'Aegean_Scrub_{variant+1:02d}',[o]);o.location=(variant*2.2-2.2,-4,0)
bpy.ops.wm.save_as_mainfile(filepath=str(source/'MediterraneanTreesAndScrub.blend'));print('MEDITERRANEAN_ASSETS_READY')
