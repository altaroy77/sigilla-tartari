import bpy, math, sys, pathlib
from mathutils import Vector, noise
root=pathlib.Path.cwd()
out=root/'Assets'/'Sigilla'/'Art'/'Models'
source=root/'ArtSource'/'Environment'
bpy.ops.object.select_all(action='SELECT')
bpy.ops.object.delete(use_global=False)
for mat in list(bpy.data.materials):
    if not mat.users: bpy.data.materials.remove(mat)
bpy.context.preferences.filepaths.save_version=0
mat=bpy.data.materials.new('Limestone');mat.diffuse_color=(.54,.48,.39,1)
rocks=[]
for index in range(3):
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=4, radius=1)
    o=bpy.context.object;o.name=f'SM_Aegean_Bedrock_{index+1:02d}'
    for v in o.data.vertices:
        p=v.co.copy();n1=noise.noise_vector(p*1.65+Vector((index*11.2,9.3,17.1)))[0]
        n2=noise.noise_vector(p*4.8+Vector((6,7+index*3,11)))[1]
        r=1+.22*n1+.10*n2
        q=p*r
        # The limestone has a broad asymmetric mass, less spherical on its upper shelves.
        q.x*=.58 if index==0 else .60 if index==1 else .51
        q.y*=.54 if index==0 else .50 if index==1 else .62
        q.z*=.53 if index==0 else .44 if index==1 else .62
        q.x+=.10*q.z+.045*math.sin(q.y*8)
        q.y+=.10*q.x*q.z
        strata=.027*math.sin(q.z*47+q.x*3.1)+.018*math.sin(q.z*23-q.y*11)
        q.x+=p.x*strata;q.y+=p.y*strata
        q.z=max(-.43,q.z)
        v.co=q
    o.data.update();o.data.materials.append(mat)
    for f in o.data.polygons:f.use_smooth=True
    # Non-overlapping UV islands for textures and a target-engine-ready mesh.
    bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.uv.smart_project(angle_limit=math.radians(65),island_margin=.025)
    bpy.ops.object.mode_set(mode='OBJECT')
    rocks.append(o)
    bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o
    bpy.ops.export_scene.fbx(filepath=str(out/f'Aegean_Bedrock_{index+1:02d}.fbx'),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,bake_space_transform=False,add_leaf_bones=False,mesh_smooth_type='FACE')
    o.location.x=(index-1)*1.8
# Source remains original and editable, separate from runtime FBX.
bpy.ops.wm.save_as_mainfile(filepath=str(source/'AegeanBedrock.blend'))
# Three-model workbench review at a low oblique angle.
scene=bpy.context.scene
bpy.ops.object.camera_add(location=(3.6,-7.7,4.6))
cam=bpy.context.object;cam.rotation_euler=(Vector((0,0,0))-cam.location).to_track_quat('-Z','Y').to_euler();cam.data.type='ORTHO';cam.data.ortho_scale=6.9;scene.camera=cam
scene.render.engine='BLENDER_WORKBENCH';scene.display.shading.light='STUDIO';scene.display.shading.color_type='MATERIAL';scene.display.shading.show_shadows=True;scene.display.shading.show_cavity=True;scene.display.shading.cavity_type='BOTH';scene.display.shading.show_specular_highlight=False
scene.render.resolution_x=960;scene.render.resolution_y=480;scene.render.resolution_percentage=100
import tempfile
scene.render.filepath=str(pathlib.Path(tempfile.gettempdir())/'sigilla-bedrock-review.png')
bpy.ops.render.render(write_still=True)
print('BEDROCK_READY',[(o.name,len(o.data.vertices),len(o.data.polygons)) for o in rocks])
