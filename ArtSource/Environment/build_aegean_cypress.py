import bpy, math, random, pathlib
from mathutils import Vector
root=pathlib.Path.cwd(); out=root/'Assets'/'Sigilla'/'Art'/'Models'; src=root/'ArtSource'/'Environment'
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False);bpy.context.preferences.filepaths.save_version=0
mats=[]
for n,c in [('Aegean_Olive_Bark',(.24,.18,.12)),('Aegean_Leaf_Shadow',(.15,.26,.18)),('Aegean_Leaf_Mid',(.25,.39,.24)),('Aegean_Leaf_Silver',(.39,.48,.28))]:
 m=bpy.data.materials.new(n);m.diffuse_color=(*c,1);mats.append(m)
rng=random.Random(995);v=[];faces=[];slots=[]
def cluster(center,radii,bands=7,sides=10,seed=0):
 c=Vector(center);off=len(v)
 for j in range(bands+1):
  theta=math.pi*j/bands
  for i in range(sides):
   a=i*math.tau/sides; bump=1+.09*math.sin(3*a+seed+j*.8)+rng.uniform(-.06,.06)
   v.append(c+Vector((math.sin(theta)*math.cos(a)*radii[0]*bump,math.sin(theta)*math.sin(a)*radii[1]*bump,math.cos(theta)*radii[2])))
 for j in range(bands):
  for i in range(sides):
   a=off+j*sides+i;b=off+j*sides+(i+1)%sides;faces.append((a,a+sides,b+sides,b));slots.append(1+(0 if rng.random()<.30 else 1 if rng.random()<.82 else 2))
# continuously tapering central crown and staggered sprays, not stacked spheres
cluster((0,0,2.1),(.48,.46,1.93),seed=1)
for j in range(10):
 z=.65+j*.34;rad=.58*(1-j/12);a=j*2.39;r=rad*.42
 cluster((math.cos(a)*r, math.sin(a)*r,z),(.46*(1-j/13),.40*(1-j/13),.64*(1-j/20)),5,8,j)
mesh=bpy.data.meshes.new('Cypress crown');mesh.from_pydata(v,[],faces);mesh.update();obj=bpy.data.objects.new('Aegean_Cypress_Crown',mesh);bpy.context.collection.objects.link(obj)
for m in mats:mesh.materials.append(m)
for p,i in zip(mesh.polygons,slots):p.material_index=i;p.use_smooth=False
bpy.ops.mesh.primitive_cone_add(vertices=10,radius1=.13,radius2=.035,depth=3.0,location=(0,0,1.5));tr=bpy.context.object;tr.name='Aegean_Cypress_Trunk';tr.data.materials.append(mats[0]);bpy.ops.object.select_all(action='DESELECT');obj.select_set(True);tr.select_set(True)
bpy.ops.export_scene.fbx(filepath=str(out/'Aegean_Cypress.fbx'),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,bake_space_transform=False,add_leaf_bones=False,mesh_smooth_type='FACE')
bpy.ops.wm.save_as_mainfile(filepath=str(src/'AegeanCypress.blend'));print('CYPRESS_READY',len(v),len(faces))
