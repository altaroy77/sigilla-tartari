import bpy, math, pathlib, tempfile
from mathutils import Vector, Quaternion, Matrix
from mathutils.kdtree import KDTree
root=pathlib.Path.cwd();src=root/'ArtSource'/'CC0'/'Selected'; out=root/'Assets'/'Sigilla'/'Art'/'Models'/'Characters'; source=root/'ArtSource'/'Characters'
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
bpy.context.preferences.filepaths.save_version=0
bpy.ops.import_scene.fbx(filepath=str(src/'Superhero_Male_FullBody.fbx'))
rig=next(o for o in bpy.context.scene.objects if o.type=='ARMATURE')
rig.name='TheReturned_Rig'
body=bpy.data.objects['SuperHero_Male'];body.name='Hero_body'
def mat(n,c,metal=0,rough=.60,tex=None):
 m=bpy.data.materials.new(n);m.diffuse_color=(*c,1);m.use_nodes=True
 p=m.node_tree.nodes.get('Principled BSDF');p.inputs['Base Color'].default_value=(*c,1);p.inputs['Metallic'].default_value=metal;p.inputs['Roughness'].default_value=rough
 if tex:
  im=m.node_tree.nodes.new('ShaderNodeTexImage');im.image=bpy.data.images.load(str(src/tex),check_existing=True);m.node_tree.links.new(im.outputs['Color'],p.inputs['Base Color'])
 return m
skin=mat('Hero_Skin',(.64,.42,.29),rough=.67,tex='T_Superhero_Male_Ligh.png')
eye=mat('Hero_Eyes',(.62,.44,.28),rough=.38,tex='T_Eye_Brown.png')
hair=mat('Hero_Hair',(.10,.055,.029),rough=.67)
linen=mat('Hero_Linen',(.69,.64,.50),rough=.86)
blue=mat('Hero_SeaCloth',(.065,.19,.20),rough=.83)
trim=mat('Hero_WovenTrim',(.42,.54,.48),rough=.80)
bronze=mat('Hero_Bronze',(.56,.34,.12),.62,.35)
gold=mat('Hero_BurnishedBronze',(.78,.53,.23),.58,.29)
leather=mat('Hero_Leather',(.18,.085,.044),.04,.69)
steel=mat('Hero_Steel',(.56,.62,.65),.71,.32)
for slot in body.material_slots:slot.material=skin
for slot in bpy.data.objects['Eyes'].material_slots:
 slot.material=eye if 'Eyes' in slot.name else hair
for slot in bpy.data.objects['Eyebrows'].material_slots:slot.material=hair
# Reuse original skin weights when clothing needs to deform with the torso.
kd=KDTree(len(body.data.vertices))
for v in body.data.vertices:kd.insert(body.matrix_world@v.co,v.index)
kd.balance()
def nearest_weights(v):
 co,i,d=kd.find(Vector(v))
 groups=body.data.vertices[i].groups
 vals={body.vertex_groups[g.group].name:g.weight for g in groups if g.weight>.008 and body.vertex_groups[g.group].name in rig.data.bones}
 return vals if vals else {'pelvis':1}
def bind(o,fn):
 # Geometry is authored in world metres. Retain the imported rig's transform.
 o.parent=rig;o.matrix_parent_inverse=rig.matrix_world.inverted()
 groups={}
 for v in o.data.vertices:
  ws=fn(v.co);ws=dict(sorted(ws.items(),key=lambda x:-x[1])[:4]);total=sum(ws.values())
  if not total:ws={'pelvis':1};total=1
  for name,w in sorted(ws.items(),key=lambda x:-x[1])[:4]:
   if w<=.001:continue
   if name not in groups:groups[name]=o.vertex_groups.new(name=name)
   groups[name].add([v.index],w/total,'REPLACE')
 mod=o.modifiers.new('Deform with universal rig','ARMATURE');mod.object=rig
 return o
def mesh(name,v,f,m,weights,materials=None,indices=None,smooth=True):
 me=bpy.data.meshes.new(name);me.from_pydata(v,[],f);me.update();o=bpy.data.objects.new(name,me);bpy.context.collection.objects.link(o)
 for mm in materials or [m]:me.materials.append(mm)
 for i,p in enumerate(me.polygons):
  p.use_smooth=smooth
  if indices:p.material_index=indices[i]
 # Normalized UVs for the custom clothing (solid-color shader uses no texture).
 uv=me.uv_layers.new(name='UVMap')
 for p in me.polygons:
  for k in p.loop_indices:
   co=me.vertices[me.loops[k].vertex_index].co;uv.data[k].uv=((co.x+1)*.5, max(0,min(1,co.z/1.9)))
 bind(o,weights);return o
def rings(name,profile,m,weights,N=48,pleat=0,center=(0,0),cap=True,border=False):
 v=[];f=[]
 for j,(z,rx,ry) in enumerate(profile):
  for i in range(N):
   a=2*math.pi*i/N; corr=1+pleat*math.cos(12*a)*(1-j/max(1,len(profile)-1))
   v.append((center[0]+math.cos(a)*rx*corr,center[1]+math.sin(a)*ry*corr,z))
 for j in range(len(profile)-1):
  for i in range(N):
   a=j*N+i;b=j*N+(i+1)%N;c=a+N;d=b+N;f.append((a,b,d,c))
 if cap:
  # Narrow inward lips at ends are not filled across the character's body.
  pass
 return mesh(name,v,f,m,weights,materials=[m,trim] if border else None,indices=[1 if k<N else 0 for k in range(len(f))] if border else None)
def rigid(b):return lambda x:{b:1}
def skirt_weights(v):
 z=v.z;x=v.x;blend=max(0,min(.53,(1.02-z)*1.6));return {'pelvis':1-blend,'thigh_r' if x>=0 else 'thigh_l':blend}
# Short linen chiton with a pleated sea-green skirt and a reinforced leather/brass waist.
rings('Woven chiton torso',[(1.00,.185,.135),(1.08,.188,.139),(1.18,.215,.151),(1.28,.246,.165),(1.39,.264,.17),(1.455,.245,.147)],linen,nearest_weights,pleat=.015)
rings('Pleated sea-green skirt',[(.67,.315,.229),(.705,.308,.224),(.78,.282,.210),(.90,.23,.174),(1.02,.198,.150),(1.045,.198,.150)],blue,skirt_weights,pleat=.065,border=True)

rings('Leather waist belt',[(1.006,.202,.151),(1.076,.204,.151)],leather,rigid('pelvis'),N=48)
# Bronze cuirass shown through the linen straps; sculpted front has a central ridge and soft edges.
v=[];f=[];num=25
for j,(z,rx,ry) in enumerate([(1.073,.203,.157),(1.15,.222,.166),(1.25,.25,.185),(1.37,.267,.191),(1.435,.253,.170)]):
 for i in range(num):
  a=.12+(math.pi-.24)*i/(num-1);front=math.sin(a);v.append((math.cos(a)*rx,front*ry+.017*front**7,z))
for j in range(4):
 for i in range(num-1):
  a=j*num+i;f.append((a,a+1,a+1+num,a+num))
chest=mesh('Hammered bronze breastplate',v,f,bronze,nearest_weights)
# slim bronze collars on the fabric shoulder straps using squared solid profiles.
def bar(name,a,b,width,depth,m,weight):
 a=Vector(a);b=Vector(b);d=(b-a).normalized();side=d.cross(Vector((0,1,0)))
 if side.length<.05:side=d.cross(Vector((0,0,1)))
 side.normalize();face=side.cross(d).normalized();verts=[]
 for q in (a,b):
  for s,t in ((-1,-1),(1,-1),(1,1),(-1,1)):verts.append(q+side*s*width*.5+face*t*depth*.5)
 return mesh(name,verts,[(0,3,2,1),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)],m,weight,smooth=False)
for s in (-1,1):
 x=s*.155
 for a,b in [((x,.151,1.39),(x,.105,1.49)),((x,.105,1.49),(x,-.06,1.515)),((x,-.06,1.515),(x,-.146,1.40))]:
  bar('Linen shoulder strap',a,b,.071,.033,linen,nearest_weights)
 # Leather pteryges at the hip with varied length and bronze-headed studs.
 for i in range(4):
  angle=(i-1.5)*.24+s*.48; x=.18*math.sin(angle); y=.158*math.cos(angle)
  bar('Layered leather pteryx',(x,y,1.01),(x*1.38,y*1.45,.84-(i%2)*.035),.047,.028,leather,skirt_weights)
# Belt medallion and geometric edges, painted rather than excessive fantasy decoration.
bar('Bronze belt clasp',(-.045,.163,1.035),(.045,.163,1.035),.065,.024,gold,rigid('pelvis'))
bar('Cuirass lower bronze rim',(-.18,.092,1.08),(.18,.092,1.08),.035,.035,gold,nearest_weights)
def cuff(side):
 s=side;bone='lowerarm_r' if s>0 else 'lowerarm_l';N=20;v=[];f=[]
 for x,radz,rady in [(s*.49,.067,.068),(s*.54,.072,.076),(s*.65,.062,.060),(s*.687,.055,.056)]:
  for i in range(N):
   a=2*math.pi*i/N;v.append((x,-.066+math.cos(a)*rady,1.455+math.sin(a)*radz))
 for j in range(3):
  for i in range(N):a=j*N+i;b=j*N+(i+1)%N;f.append((a,b,b+N,a+N) if s>0 else (a,a+N,b+N,b))
 mesh('Bronze forearm guard',v,f,bronze,rigid(bone))
 for z in [s*.50,s*.68]:bar('Guard fastening',(z,-.124,1.48),(z,-.014,1.48),.035,.025,leather,rigid(bone))
for side in (-1,1):
 cuff(side);x=side*.114;calf='calf_r' if side>0 else 'calf_l';foot='foot_r' if side>0 else 'foot_l'
 # Shaped greave surfaces follow the front curve of the calf and keep hinge clear.
 vv=[];ff=[];N=15
 for z,rx,ry in [(.15,.066,.059),(.28,.076,.083),(.43,.079,.084),(.48,.068,.071)]:
  for i in range(N):
   a=.22+(math.pi-.44)*i/(N-1);vv.append((x+rx*math.cos(a),-.061+ry*math.sin(a)+.045,z))
 for j in range(3):
  for i in range(N-1):a=j*N+i;ff.append((a,a+1,a+N+1,a+N))
 mesh('Front bronze greave',vv,ff,bronze,rigid(calf))
 for z in (.21,.41):rings('Leather calf tie',[(z-.017,.084,.085),(z+.017,.084,.085)],leather,rigid(calf),N=24,center=(x,-.058))
 outline=[(-.040,-.115),(.041,-.115),(.058,-.065),(.068,.063),(.058,.113),(.027,.151),(-.025,.147),(-.057,.101),(-.065,.038),(-.055,-.065)]
 sv=[(x+u,y,z) for z in (.008,.025) for u,y in outline];N=len(outline);sf=[tuple(range(N-1,-1,-1)),tuple(range(N,2*N))]
 for k in range(N):sf.append((k,(k+1)%N,(k+1)%N+N,k+N))
 mesh('Thin rounded leather sandal sole',sv,sf,leather,rigid(foot),smooth=False)
 for y in (-.028,.051):bar('Sandal strap',(x-.056,y,.048),(x+.056,y,.061),.022,.013,leather,rigid(foot))
# Xiphos: a short, leaf-shaped double-edged blade, a real hilt and a hand-bound prop.
sword_x=.805;yy=-.037;zs=[1.36,1.15,.93,.80];widths=[.031,.057,.044,.002];verts=[]
for z,w in zip(zs,widths):
 verts.extend([(sword_x-w,yy,z),(sword_x,yy+.013,z),(sword_x+w,yy,z),(sword_x,yy-.013,z)])
faces=[]
for j in range(len(zs)-1):
 for i in range(4):a=j*4+i;b=j*4+(i+1)%4;faces.append((a,b,b+4,a+4))
faces.extend([(0,3,2,1),(12,13,14,15)])
mesh('Xiphos leaf blade',verts,faces,steel,rigid('hand_r'),smooth=False)
bar('Xiphos grip',(sword_x,yy,1.37),(sword_x,yy,1.52),.040,.041,leather,rigid('hand_r'))
bar('Xiphos guard',(sword_x-.073,yy,1.36),(sword_x+.073,yy,1.36),.033,.040,bronze,rigid('hand_r'))
bar('Xiphos pommel',(sword_x-.024,yy,1.53),(sword_x+.024,yy,1.53),.045,.043,bronze,rigid('hand_r'))
# Add prealigned CC0 hair and beard, rigid to the actual imported head joint.
for file in ('Hair_Buzzed.fbx','Hair_Beard.fbx'):
 before=set(bpy.data.objects)
 bpy.ops.import_scene.fbx(filepath=str(src/file))
 for o in set(bpy.data.objects)-before:
  if o.type!='MESH':continue
  o.data.transform(Matrix.Rotation(math.pi,4,"Z")@o.matrix_world);o.matrix_world=Matrix.Identity(4)
  o.data.materials.clear();o.data.materials.append(hair);bind(o,rigid('Head'))
# Material source images are packed into the editable source. The runtime has named materials.
for im in bpy.data.images:
 if im.source=='FILE' and im.filepath:
  try:im.pack()
  except:pass
bpy.ops.wm.save_as_mainfile(filepath=str(source/'Returned_Greek_Hero.blend'))
# Compose clothing into one deformable renderer while retaining editable individual parts in the source.
def join_parts(parts,name):
 if not parts:return
 bpy.ops.object.select_all(action='DESELECT')
 for o in parts:o.select_set(True)
 bpy.context.view_layer.objects.active=parts[0];bpy.ops.object.join();parts[0].name=name
excluded={'Hero_body','Eyes','Eyebrows','Hair_Buzzed','Hair_Beard'}
outfit=[o for o in bpy.context.scene.objects if o.type=='MESH' and o.name not in excluded and not o.name.startswith('Xiphos')]
weapon=[o for o in bpy.context.scene.objects if o.type=='MESH' and o.name.startswith('Xiphos')]
join_parts(outfit,'Hero_Clothing')
join_parts(weapon,'Hero_Weapon_Xiphos')
bpy.ops.object.select_all(action='DESELECT')
for o in bpy.context.scene.objects:
 if o.type in {'MESH','ARMATURE'}:o.select_set(True)
bpy.context.view_layer.objects.active=rig
bpy.ops.export_scene.fbx(filepath=str(out/'Returned_Greek_Hero.fbx'),use_selection=True,object_types={'ARMATURE','MESH'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,add_leaf_bones=False,bake_anim=False,path_mode='AUTO',mesh_smooth_type='FACE')
# Stress pose: lower arms without changing the saved T-pose or the exported rig.
def pose_world(bone,axis,angle):
 pb=rig.pose.bones[bone];pb.rotation_mode='QUATERNION';local=(rig.matrix_world@pb.bone.matrix_local).to_3x3().inverted()@Vector(axis)
 pb.rotation_quaternion=Quaternion(local.normalized(),math.radians(angle))
pose_world('upperarm_r',(0,1,0),68);pose_world('upperarm_l',(0,1,0),-66)
pose_world('lowerarm_r',(0,0,1),-13);pose_world('lowerarm_l',(0,0,1),13)
pose_world('thigh_r',(1,0,0),-8);pose_world('thigh_l',(1,0,0),8)
bpy.context.view_layer.update()
scene=bpy.context.scene
bpy.ops.object.camera_add(location=(3.0,5.9,2.9))
cam=bpy.context.object;cam.rotation_euler=(Vector((0,0,.92))-cam.location).to_track_quat('-Z','Y').to_euler();cam.data.type='ORTHO';cam.data.ortho_scale=2.28;scene.camera=cam
scene.render.engine='BLENDER_WORKBENCH';scene.display.shading.light='STUDIO';scene.display.shading.color_type='MATERIAL';scene.display.shading.show_shadows=True;scene.display.shading.show_cavity=True;scene.display.shading.cavity_type='BOTH';scene.render.resolution_x=700;scene.render.resolution_y=920;scene.render.resolution_percentage=100
scene.render.filepath=str(pathlib.Path(tempfile.gettempdir())/'sigilla-hero-review.png');bpy.ops.render.render(write_still=True)
print('HERO_READY',[(o.name,len(o.data.vertices)) for o in bpy.context.scene.objects if o.type=='MESH'])


