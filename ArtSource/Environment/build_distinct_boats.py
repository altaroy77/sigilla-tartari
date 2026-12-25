import bpy, math, random, pathlib, tempfile
from mathutils import Vector
root=pathlib.Path.cwd(); out=root/'Assets'/'Sigilla'/'Art'/'Models'; src=root/'ArtSource'/'Environment'
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False);bpy.context.preferences.filepaths.save_version=0
materials={}
for n,c in [('HarborHull_Oak',(.38,.22,.11)),('HarborHull_Cedar',(.55,.32,.16)),('HarborHull_Light',(.68,.46,.25)),('HarborHull_Tar',(.12,.12,.15)),('HarborCanvas',(.82,.72,.54)),('HarborCargo_Clay',(.62,.28,.16)),('HarborRope',(.66,.53,.32)),('HarborIron',(.22,.25,.26)),('WreckHull_Oak',(.33,.31,.25)),('WreckHull_Light',(.48,.43,.34)),('WreckHull_Tar',(.19,.18,.16))]:
 m=bpy.data.materials.new(n);m.diffuse_color=(*c,1);materials[n]=m
def mesh(name,v,f,mat,smooth=False):
 m=bpy.data.meshes.new(name);m.from_pydata(v,[],f);m.update();o=bpy.data.objects.new(name,m);bpy.context.collection.objects.link(o);m.materials.append(materials[mat]);
 for poly in m.polygons:poly.use_smooth=smooth
 return o
def apply(o,mod):
 bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o;bpy.ops.object.modifier_apply(modifier=mod.name)
def solid(o,thick):
 mod=o.modifiers.new('Structural plank thickness','SOLIDIFY');mod.thickness=thick;mod.offset=-1;apply(o,mod)
def beam(name,a,b,width,depth,mat):
 a,b=Vector(a),Vector(b);d=b-a;bpy.ops.mesh.primitive_cube_add(size=1,location=(a+b)*.5);o=bpy.context.object;o.name=name;o.dimensions=(width,depth,d.length);o.rotation_euler=d.to_track_quat('Z','Y').to_euler();bpy.ops.object.transform_apply(location=False,rotation=False,scale=True);o.data.materials.append(materials[mat]);mod=o.modifiers.new('Adzed edge','BEVEL');mod.width=.012;mod.segments=2;apply(o,mod);return o
def line(name,points,r,mat):
 curve=bpy.data.curves.new(name,'CURVE');curve.dimensions='3D';curve.resolution_u=2;curve.bevel_depth=r;curve.bevel_resolution=2;sp=curve.splines.new('POLY');sp.points.add(len(points)-1)
 for p,v in zip(sp.points,points):p.co=(*v,1)
 o=bpy.data.objects.new(name,curve);bpy.context.collection.objects.link(o);curve.materials.append(materials[mat]);bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o;bpy.ops.object.convert(target='MESH');return bpy.context.object
def lathe_jar(name,center,rad,height):
 v=[];f=[];N=18;profile=[(0,.15),(.10,.42),(.24,.75),(.48,1),(.72,.84),(.87,.45),(.95,.39),(1,.48)]
 for h,r in profile:
  for i in range(N):a=i*math.tau/N;v.append((center[0]+math.cos(a)*r*rad,center[1]+math.sin(a)*r*rad,center[2]+h*height))
 for j in range(len(profile)-1):
  for i in range(N):a=j*N+i;b=j*N+(i+1)%N;f.append((a,b,b+N,a+N))
 o=mesh(name,v,f,'HarborCargo_Clay',True);solid(o,.025)
 for s in (-1,1):line('Raised clay lug',[(center[0]+s*(rad*.53+math.sin(j*math.pi/12)*rad*.51),center[1],center[2]+height*(.73+j/12*.23)) for j in range(13)],.024,'HarborCargo_Clay')
def make(name,length,width,wreck):
 before=set(bpy.data.objects);rng=random.Random(107 if not wreck else 250);sides=(-1,1);count=28 if not wreck else 20
 def pt(t,f,side,offset=0):
  bulge=max(.025,math.sin((t+1)*math.pi/2))**(.63 if not wreck else .82);bulge*=1+.09*t if not wreck else 1-.12*t
  keel=-.45+.40*abs(t)**3;rim=.48+(.56 if t>0 else .30)*abs(t)**3;xx=side*(width*.5*bulge*math.sin(f*math.pi/2)**.83+offset*f)
  return (xx,t*length*.5,keel+(rim-keel)*f)
 # continuous watertight inner hull on harbour boat, genuinely open gaps on abandoned wreck
 for side in sides:
  v=[];faces=[];rows=9
  for j in range(count+1):
   t=-.992+1.984*j/count
   for k in range(rows):v.append(pt(t,k/(rows-1),side))
  for j in range(count):
   for k in range(rows-1):
    if wreck and side==1 and j>count*.40 and j<count*.76 and k>=3:continue
    a=j*rows+k;b=a+1;c=a+rows;d=c+1;faces.append((a,b,d,c) if side==1 else (a,c,d,b))
  o=mesh('Continuous curved shell' if not wreck else 'Surviving fractured hull shell',v,faces,'HarborHull_Tar' if not wreck else 'WreckHull_Tar',True);solid(o,.065)
  for band in range(7):
   v=[];faces=[];f0=band/7+.012;f1=(band+1)/7-.012
   for j in range(count+1):
    t=-.989+1.978*j/count;v.extend([pt(t,f0,side,.024),pt(t,f1,side,.024)])
   for j in range(count):
    if wreck and side==1 and j>count*.39 and j<count*.77 and band>=3:continue
    a=j*2;b=a+1;c=a+2;d=a+3;faces.append((a,b,d,c) if side==1 else (a,c,d,b))
   mat=('WreckHull_Oak' if band%3 else 'WreckHull_Light') if wreck else ['HarborHull_Oak','HarborHull_Cedar','HarborHull_Light'][band%3]
   o=mesh('Individually shaped strake %s %d'%(side,band),v,faces,mat,True);solid(o,.052)
  points=[pt(-.985+1.97*j/count,1,side) for j in range(count+1)]
  if wreck and side==1:points=points[:int(len(points)*.46)]
  line('Curved gunwale',points,.052,'WreckHull_Light' if wreck else 'HarborHull_Light')
 # Join the outer port and starboard shells at the shaped stem and stern.
 for t in ([-.992,.992] if not wreck else [-.992]):
  tip=[];tf=[]
  for j in range(9):
   f=j/8;tip.extend([pt(t,f,-1),pt(t,f,1)])
  for j in range(8):a=j*2;tf.append((a,a+1,a+3,a+2) if t>0 else (a,a+2,a+3,a+1))
  cap=mesh('Fitted stem closure',tip,tf,'WreckHull_Oak' if wreck else 'HarborHull_Oak',True);solid(cap,.07)
  line('Stemhead joined gunwale',[pt(t,1,-1),((pt(t,1,-1)[0]+pt(t,1,1)[0])*.5,t*length*.5,pt(t,1,1)[2]+.025),pt(t,1,1)],.057,'WreckHull_Light' if wreck else 'HarborHull_Light')
 # keel and individually curved frames along cross section
 line('Sculpted keel',[pt(-.99+1.98*i/26,0,1) for i in range(27)],.064,'WreckHull_Oak' if wreck else 'HarborHull_Oak')
 for t in ([-.68,-.44,-.16,.13,.42,.67] if not wreck else [-.66,-.32,.08,.42,.7]):
  points=[pt(t,f,-1) for f in np_lin(1,0,10)]+[pt(t,f,1) for f in np_lin(.04,1,10)];points=[(x*.93,y,z+.055) for x,y,z in points]
  line('Bent oak interior frame',points,.044,'WreckHull_Light' if wreck else 'HarborHull_Light')
 for j in range(5 if not wreck else 3):
  x=(j-(2 if not wreck else 1))*.22
  beam('River-worn floorboard',(x,-length*.28,-.12),(x,length*.28,-.12),.20,.062,'WreckHull_Oak' if wreck else 'HarborHull_Cedar')
 for t in ([-.50,.12,.56] if not wreck else [-.51,.48]):
  w=width*.43*max(.025,math.sin((t+1)*math.pi/2))**.63;y=t*length*.5;beam('Crosswise fitted seat',(-w,y,.20),(w,y,.22),.28,.075,'WreckHull_Light' if wreck else 'HarborHull_Light')
 if not wreck:
  beam('Mast thwart',(-width*.40,-.25,.25),(width*.40,-.25,.25),.38,.12,'HarborHull_Oak');line('Tapered short mast',[(0,-.25,.12),(.025,-.25,1.1),(.06,-.25,2.38)],.065,'HarborHull_Light')
  beam('Furled yard',(-1.06,-.25,1.93),(1.05,-.25,2.13),.07,.08,'HarborHull_Cedar');line('Furled flax sail',[(x,-.27+.045*math.sin(x*11),2.02+x*.095) for x in np_lin(-.96,.98,28)],.105,'HarborCanvas')
  for i in range(5):x=-.83+i*.4;line('Lashings around furled sail',[(x,-.27+.115*math.cos(j*math.tau/16),2.02+x*.095+.115*math.sin(j*math.tau/16)) for j in range(17)],.012,'HarborRope')
  for side in (-1,1):line('Mast guy rope',[(.06,-.25,2.25),(side*.68,.95,.45)],.018,'HarborRope')
  for i in range(3):lathe_jar('Aegean transport amphora',(i%2*.55-.28,.93+i//2*.66,-.06),.24+.03*i,.68+.045*i)
  for i in range(2):
   y=-1.05-i*.49
   for j in range(4):beam('Cedar cargo box plank',(-.34,y,-.04+j*.15),(.34,y,-.04+j*.15),.13,.14,'HarborHull_Oak')
  line('Coiled mooring rope',[(.56+.023*j/14*math.cos(j*.46),-1.42+.023*j/14*math.sin(j*.46),.08+j*.0006) for j in range(130)],.015,'HarborRope')
 else:
  beam('Shattered thwart end',(-.55,-.15,.18),(.05,-.15,.04),.19,.07,'WreckHull_Light');beam('Broken oar shaft',(-.41,.2,-.08),(.54,1.08,.12),.055,.055,'WreckHull_Oak');beam('Loose split plank',(-.69,.2,.3),(-.28,1.48,.61),.18,.05,'WreckHull_Light')
 # independently shaped steering oar
 if not wreck:beam('Steering oar shaft',(-.75,-1.7,.32),(-1.14,-2.62,.07),.055,.055,'HarborHull_Light');beam('Steering oar blade',(-1.14,-2.62,.07),(-1.24,-3.02,-.08),.21,.06,'HarborHull_Cedar')
 objects=[o for o in bpy.data.objects if o not in before];bpy.ops.object.select_all(action='DESELECT');[o.select_set(True) for o in objects];bpy.context.view_layer.objects.active=objects[0];bpy.ops.export_scene.fbx(filepath=str(out/(name+'.fbx')),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,bake_space_transform=False,add_leaf_bones=False,mesh_smooth_type='FACE');return objects
def np_lin(a,b,n):return [a+(b-a)*i/(n-1) for i in range(n)]
first=make('Messenian_Harbor_Craft',6.6,2.55,False)
for o in first:o.location.x-=3.4
second=make('Mani_Wrecked_Fisher',4.15,1.62,True)
for o in second:o.location.x+=3.4
bpy.ops.wm.save_as_mainfile(filepath=str(src/'Distinct_Aegean_Boats.blend'))
scene=bpy.context.scene;bpy.ops.object.camera_add(location=(7,-12,10));cam=bpy.context.object;cam.rotation_euler=(Vector((0,0,.4))-cam.location).to_track_quat('-Z','Y').to_euler();cam.data.type='ORTHO';cam.data.ortho_scale=13.2;scene.camera=cam;scene.render.engine='BLENDER_WORKBENCH';scene.display.shading.light='STUDIO';scene.display.shading.color_type='MATERIAL';scene.display.shading.show_shadows=True;scene.display.shading.show_cavity=True;scene.display.shading.cavity_type='BOTH';scene.render.resolution_x=960;scene.render.resolution_y=650;scene.render.resolution_percentage=100;scene.render.filepath=str(pathlib.Path(tempfile.gettempdir())/'sigilla-boats-review.png');bpy.ops.render.render(write_still=True);print('DISTINCT_BOATS_READY',len(first),len(second))
