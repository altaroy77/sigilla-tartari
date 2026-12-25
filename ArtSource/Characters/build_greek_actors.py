import bpy, math, pathlib, tempfile, bmesh, random
from mathutils import Vector, Matrix, Quaternion
root=pathlib.Path.cwd();original=(root/'ArtSource'/'Characters'/'build_returned_hero.py').read_text(encoding='utf-8-sig')
prefix=original.split('# Short linen chiton')[0]
bar_code='def bar'+original.split('def bar',1)[1].split('for s in (-1,1):',1)[0]
def create_actor(role):
 globalns={}
 exec(prefix,globalns);exec(bar_code,globalns)
 rig=globalns['rig'];body=globalns['body'];mat=globalns['mat'];rings=globalns['rings'];mesh=globalns['mesh'];bar=globalns['bar'];bind=globalns['bind'];rigid=globalns['rigid'];nearest=globalns['nearest_weights'];src=globalns['src'];out=globalns['out'];source=globalns['source'];hair=globalns['hair'];leather=globalns['leather'];linen=globalns['linen'];bronze=globalns['bronze']
 def cloth_weight(v):
  blend=max(0,min(.55,(1.02-v.z)*1.5));return {'pelvis':1-blend,'thigh_r' if v.x>=0 else 'thigh_l':blend}
 def ellipsoid(name,center,radii,material,bone):
  bpy.ops.mesh.primitive_uv_sphere_add(segments=24,ring_count=12,location=center);o=bpy.context.object;o.name=name;o.scale=radii;bpy.ops.object.transform_apply(location=True,rotation=True,scale=True);o.data.materials.append(material)
  for f in o.data.polygons:f.use_smooth=True
  bind(o,rigid(bone));return o
 if role!='Cyclops':
  main=mat('Priest_Linen' if role=='Priest' else 'Merchant_ClayCloth',(.76,.70,.53) if role=='Priest' else (.42,.20,.12),rough=.90)
  border=mat('Priest_Indigo' if role=='Priest' else 'Merchant_Apron',(.17,.30,.39) if role=='Priest' else (.57,.44,.28),rough=.86)
  rings('Draped sleeveless tunic',[(.99,.190,.158),(1.13,.205,.157),(1.30,.246,.175),(1.45,.255,.16)],main,nearest,pleat=.04)
  hem=.48 if role=='Priest' else .74
  rings('Hand-pleated chiton',[(hem,.313,.232),(hem+.035,.312,.23),(.86,.25,.183),(1.045,.202,.152)],main,cloth_weight,pleat=.08)
  rings('Hem woven border',[(hem-.001,.319,.238),(hem+.027,.319,.238)],border,cloth_weight,pleat=.08)
  rings('Leather rope belt',[(1.016,.208,.16),(1.053,.208,.16)],leather,rigid('pelvis'),N=24)
  for side in (-1,1):
   x=side*.144
   for a,b in [((x,.16,1.39),(x,.08,1.50)),((x,.08,1.50),(x,-.06,1.51)),((x,-.06,1.51),(x,-.15,1.40))]:bar('Fabric shoulder',a,b,.085,.023,main,nearest)
   foot='foot_r' if side>0 else 'foot_l';x=side*.114;bar('Leather sole',(x,-.11,.019),(x,.14,.019),.117,.021,leather,rigid(foot))
  if role=='Priest':
   bar('Ceremonial blue stole',(-.18,.18,1.43),(.14,.17,1.08),.105,.018,border,nearest)
   bar('Stole continuation',(.14,.17,1.08),(.20,.20,.72),.10,.018,border,cloth_weight)
   staff=bar('Priest olivewood staff',(.80,-.04,1.48),(.80,-.04,.20),.034,.035,leather,rigid('hand_r'))
   ellipsoid('Bronze staff finial',(.80,-.04,1.52),(.044,.045,.045),bronze,'hand_r')
  else:
   bar('Merchant apron',(-.17,.166,.98),(.16,.18,.77),.25,.025,border,cloth_weight);ellipsoid('Coin pouch',(.185,.146,.97),(.067,.043,.09),leather,'pelvis')
  hairmat=mat(role+'_Hair',(.29,.27,.25) if role=='Priest' else (.16,.08,.048),rough=.8)
  for file in ('Hair_Buzzed.fbx','Hair_Beard.fbx'):
   before=set(bpy.data.objects);bpy.ops.import_scene.fbx(filepath=str(src/file))
   for o in set(bpy.data.objects)-before:
    if o.type=='MESH':o.data.transform(Matrix.Rotation(math.pi,4,'Z')@o.matrix_world);o.matrix_world=Matrix.Identity(4);o.data.materials.clear();o.data.materials.append(hairmat);bind(o,rigid('Head'))
 else:
  giant=mat('Cyclops_Skin',(.47,.32,.21),rough=.81)
  for slot in body.material_slots:slot.material=giant
  for n in ('Eyes','Eyebrows'):
   o=bpy.data.objects.get(n)
   if o:bpy.data.objects.remove(o,do_unlink=True)
  # Remove ordinary human head only. The new one-eyed head remains bound to the same skeleton.
  bm=bmesh.new();bm.from_mesh(body.data);bad=[v for v in bm.verts if (body.matrix_world@v.co).z>1.585];bmesh.ops.delete(bm,geom=bad,context='VERTS');bm.to_mesh(body.data);bm.free();body.data.update()
  ellipsoid('One-eyed heavy skull',(0,.016,1.707),(.125,.121,.156),giant,'Head')
  ellipsoid('Broad jaw',(0,.046,1.615),(.105,.098,.070),giant,'Head')
  white=mat('Cyclops_Eye',(.87,.75,.49),rough=.40);iris=mat('Cyclops_Iris',(.66,.27,.07),rough=.42);pupil=mat('Cyclops_Pupil',(.06,.035,.025),rough=.25)
  ellipsoid('Single cyclops eye',(0,.126,1.737),(.060,.024,.044),white,'Head')
  ellipsoid('Amber iris',(0,.147,1.737),(.027,.009,.029),iris,'Head');ellipsoid('Dark pupil',(0,.154,1.737),(.012,.006,.020),pupil,'Head')
  ellipsoid('Heavy lowered brow',(0,.124,1.785),(.103,.035,.030),giant,'Head');ellipsoid('Broad nose',(0,.143,1.676),(.036,.041,.046),giant,'Head')
  bar('Mouth crease',(-.048,.136,1.633),(.048,.136,1.633),.013,.009,leather,rigid('Head'))
  for side in (-1,1):ellipsoid('Large ear',(side*.12,.008,1.70),(.037,.037,.060),giant,'Head')
  rough=mat('Cyclops_Rawhide',(.25,.15,.08),rough=.9);fur=mat('Cyclops_Cloth',(.45,.32,.17),rough=.94)
  rings('Rawhide waist wrap',[(.76,.29,.221),(.86,.25,.189),(1.04,.206,.15)],rough,cloth_weight,pleat=.08)
  rings('Broad bronze girdle',[(1.01,.209,.154),(1.10,.22,.155)],bronze,rigid('pelvis'),N=24)
  # Chest harness built from wood, bronze and heavy straps, keeping the massive torso open.
  bar('Diagonal rawhide harness',(-.20,.14,1.43),(.18,.15,1.08),.083,.035,rough,nearest)
  bar('Shoulder strap',(-.18,.14,1.43),(-.16,-.06,1.51),.085,.03,rough,nearest)
  for s in (-1,1):bar('Thick ankle strap',(s*.115,-.10,.14),(s*.115,.09,.14),.12,.032,rough,rigid('foot_r' if s>0 else 'foot_l'))
  club=bar('Cypress wood club',(.805,-.04,1.47),(.805,-.04,.75),.068,.068,rough,rigid('hand_r'))
  stone=mat('Cyclops_Club_Stone',(.39,.34,.29),rough=.88);ellipsoid('Heavy stone club head',(.80,-.04,.76),(.13,.135,.19),stone,'hand_r')
 for im in bpy.data.images:
  if im.source=='FILE' and im.filepath:
   try:im.pack()
   except:pass
 bpy.ops.wm.save_as_mainfile(filepath=str(source/f'Greek_{role}.blend'))
 bpy.ops.object.select_all(action='DESELECT')
 for o in bpy.context.scene.objects:
  if o.type in {'MESH','ARMATURE'}:o.select_set(True)
 bpy.context.view_layer.objects.active=rig
 bpy.ops.export_scene.fbx(filepath=str(out/f'Greek_{role}.fbx'),use_selection=True,object_types={'ARMATURE','MESH'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,add_leaf_bones=False,bake_anim=False,path_mode='AUTO',mesh_smooth_type='FACE')
 print('ACTOR_READY',role)
for role in ('Priest','Merchant','Cyclops'):create_actor(role)
