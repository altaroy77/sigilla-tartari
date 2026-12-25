import bpy, math, random, pathlib, tempfile
from mathutils import Vector
root=pathlib.Path.cwd();out=root/'Assets'/'Sigilla'/'Art'/'Models';source=root/'ArtSource'/'Environment'
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
bpy.context.preferences.filepaths.save_version=0
def mat(n,c):
 m=bpy.data.materials.new(n);m.diffuse_color=(*c,1);return m
bark=mat('Aegean_Olive_Bark',(.29,.25,.19));dark=mat('Aegean_Leaf_Shadow',(.20,.29,.12));mid=mat('Aegean_Leaf_Mid',(.32,.43,.20));pale=mat('Aegean_Leaf_Silver',(.48,.53,.30))
def object_mesh(name,v,f,materials,indices=None,smooth=False):
 m=bpy.data.meshes.new(name);m.from_pydata(v,[],f);m.update();o=bpy.data.objects.new(name,m);bpy.context.collection.objects.link(o)
 for mm in materials:m.materials.append(mm)
 for i,p in enumerate(m.polygons):p.use_smooth=smooth;p.material_index=indices[i] if indices else 0
 return o
def tree(variant):
 rng=random.Random(257+variant*77);bv=[];bf=[];uv=[]
 def twig(points,radii,N=9):
  off=len(bv);vectors=[Vector(p) for p in points]
  for j,p in enumerate(vectors):
   axis=(vectors[min(j+1,len(vectors)-1)]-vectors[max(0,j-1)]).normalized()
   side=axis.cross(Vector((0,1,0)))
   if side.length<.05:side=axis.cross(Vector((1,0,0)))
   side.normalize();face=side.cross(axis).normalized()
   for i in range(N):
    a=2*math.pi*i/N;r=radii[j]*(1+.10*math.sin(3*a+j*.9)+.06*math.cos(5*a))
    bv.append(p+(side*math.cos(a)+face*math.sin(a))*r);uv.append((i/N,j/(len(vectors)-1)))
  for j in range(len(points)-1):
   for i in range(N):a=off+j*N+i;b=off+j*N+(i+1)%N;bf.append((a,b,b+N,a+N))
  bf.append(tuple(off+i for i in range(N-1,-1,-1)));bf.append(tuple(off+(len(points)-1)*N+i for i in range(N)))
 leaning=.15 if variant==0 else .32
 twig([(0,0,0),(.04,.04,.55),(-.10,.09,1.15),(.10,-.04,1.75),(leaning,.08,2.4)],[.24,.19,.15,.13,.075],12)
 lv=[];lf=[];mids=[]
 for k in range(7):
  a=k*2*math.pi/7+rng.uniform(-.22,.22);h=1.41+(k%4)*.21
  tip=Vector((math.cos(a)*(1.02+rng.random()*.32)+leaning, math.sin(a)*(.95+rng.random()*.28),2.40+rng.random()*.43))
  twig([(0,0,h),(.31*math.cos(a),.28*math.sin(a),h+.46),tip],[.10,.066,.027])
  for j in range(4):
   aa=a+(j-1.6)*.75;cl=tip+Vector((math.cos(aa)*(.32+rng.random()*.27),math.sin(aa)*(.30+rng.random()*.23),rng.uniform(-.12,.28)))
   twig([tip,tip.lerp(cl,.55),cl],[.030,.018,.009],6)
   # Hundreds of overlapping narrow olive leaves with visible depth and irregular clustered crown.
   for i in range(56):
    while True:
     x,y,z=[rng.uniform(-1,1) for _ in range(3)]
     if x*x+y*y+z*z<1:break
    center=cl+Vector((x*.55,y*.51,z*.36));length=rng.uniform(.09,.17);width=length*.44
    phi=rng.uniform(0,2*math.pi);theta=rng.uniform(-.95,.95)
    along=Vector((math.cos(phi)*math.cos(theta),math.sin(phi)*math.cos(theta),math.sin(theta)))
    across=along.cross(Vector((0,0,1)))
    if across.length<.05:across=Vector((1,0,0))
    across.normalize();bend=along.cross(across).normalized()
    off=len(lv);lv.extend([center-along*length*.5,center+across*width*.5,center+along*length*.5,center-across*width*.5,center+bend*.018])
    mi=1 if rng.random()<.54 else 0 if rng.random()<.72 else 2
    for face in [(0,1,4),(1,2,4),(2,3,4),(3,0,4)]:lf.append(tuple(off+u for u in face));mids.append(mi)
 trunk=object_mesh('Olive_Trunk_'+str(variant),bv,bf,[bark],smooth=True)
 layer=trunk.data.uv_layers.new(name='UVMap')
 for f in trunk.data.polygons:
  for loop in f.loop_indices:layer.data[loop].uv=uv[trunk.data.loops[loop].vertex_index]
 leaves=object_mesh('Olive_Leaves_'+str(variant),lv,lf,[dark,mid,pale],mids,smooth=True)
 bpy.ops.object.select_all(action='DESELECT');trunk.select_set(True);leaves.select_set(True);bpy.context.view_layer.objects.active=trunk
 bpy.ops.export_scene.fbx(filepath=str(out/f'Aegean_Olive_{variant+1:02d}.fbx'),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,bake_space_transform=False,add_leaf_bones=False,mesh_smooth_type='FACE')
 trunk.location.x=leaves.location.x=(variant-.5)*4.2
 return trunk,leaves
models=[tree(i) for i in range(2)]
bpy.ops.wm.save_as_mainfile(filepath=str(source/'AegeanOliveTrees.blend'))
scene=bpy.context.scene;bpy.ops.object.camera_add(location=(4.8,-9.6,7.7));cam=bpy.context.object;cam.rotation_euler=(Vector((0,0,1.4))-cam.location).to_track_quat('-Z','Y').to_euler();cam.data.type='ORTHO';cam.data.ortho_scale=8.5;scene.camera=cam
scene.render.engine='BLENDER_WORKBENCH';scene.display.shading.light='STUDIO';scene.display.shading.color_type='MATERIAL';scene.display.shading.show_shadows=True;scene.display.shading.show_cavity=True;scene.display.shading.cavity_type='BOTH';scene.render.resolution_x=960;scene.render.resolution_y=630;scene.render.resolution_percentage=100
scene.render.filepath=str(pathlib.Path(tempfile.gettempdir())/'sigilla-olive-review.png');bpy.ops.render.render(write_still=True)
print('OLIVE_READY',[(o.name,len(o.data.vertices),len(o.data.polygons)) for pair in models for o in pair])
