"""Export just the hero and its animation from the packed scene."""
from pathlib import Path
import bpy as b
import numpy as np
import shutil

out=Path(b.data.filepath).parent/'Unity'/'Assets'/'Summit54'
out.mkdir(exist_ok=True,parents=True)
here=Path(__file__).parent
shutil.copyfile(here/'CREDITS.txt',out/'CREDITS.txt')
(out/'Editor').mkdir(exist_ok=True)
shutil.copyfile(here/'Summit54Preview.cs',out/'Editor'/'Summit54Preview.cs')
shutil.copyfile(here/'Unity.md',out.parent.parent/'README.md')
scene=b.context.scene
rig=b.data.objects['Summit 54']
# Check foot planting and rigid helmet attachment on all frames of the loop.
tracks=[]
helmet=b.data.objects['helmet_1']
head=rig.pose.bones['mixamorig_Head_06']
for f in range(1,50):
    scene.frame_set(f)
    state=[tuple(rig.matrix_world@rig.pose.bones[name].head) for name in
           ['mixamorig_LeftFoot_033','mixamorig_RightFoot_038','mixamorig_Hips_01','mixamorig_Head_06']]
    tracks.append(state)
    relative=(rig.matrix_world@head.matrix).inverted()@helmet.matrix_world
    if f==1:
        start=np.array(relative)
    assert np.allclose(start,relative,atol=.001)
tracks=np.array(tracks)
print('Foot drift, peak hip travel',np.ptp(tracks,axis=0))
assert np.ptp(tracks[:,:2],axis=0).max()<.004
assert np.ptp(tracks[:,2,0])>.04
assert np.allclose(tracks[0],tracks[-1],atol=.0001)
scene.frame_set(1)
for image in b.data.images:
    if image.name.startswith('Render Result'):continue
    assert image.packed_file, image.name
    print('Packed',image.name,len(image.packed_file.data))

materials={'Bodymat':'Skin','sepatu_key.obj':'Cleats','pants':'Pants','shirt_0':'Jersey',
 'Mat.3':'Shell','Mat.8_1':'Facemask','Mat.2_2mat':'Belt','Mat.2':'Ivory',
 'Default':'Socks','default':'Hardware','Plastic_Matte':'Straps','material':'Padding',
 'Fabric-Linen':'Tape','Fabric-Silk':'Sleeve'}
textures={'Image_0':'Cleats','Image_1':'Pants','Image_3':'Skin','Image_5':'SkinNormal','kit.png':'Jersey'}
for name,stem in textures.items():
    image=b.data.images[name]
    data=image.packed_file.data
    target=out/(stem+('.png' if data.startswith(b'\x89PNG') else '.jpg'))
    target.write_bytes(data)
    image.filepath_raw=str(target)
# FBX handles a direct albedo connection. The glTF multiply node used
# by the original pants material otherwise prevents texture discovery.
pants=b.data.materials['pants'].node_tree
base=next(node for node in pants.nodes if node.type=='TEX_IMAGE' and node.image.name=='Image_1')
pants.links.new(base.outputs['Color'],pants.nodes.get('Principled BSDF').inputs['Base Color'])
# Unique temporary names avoid case-insensitive collisions during FBX import.
for mat in b.data.materials:
    if mat.name in materials:
        mat.name='S54_'+materials[mat.name]
import runpy
rig,lods=runpy.run_path(str(here/'mobile.py'))['prepare'](scene,rig)
b.ops.object.select_all(action='DESELECT')
for obj in [rig]+list(rig.children_recursive):
    obj.select_set(True)
b.context.view_layer.objects.active=rig
b.ops.export_scene.fbx(filepath=str(out/'Summit54.fbx'),use_selection=True,
    object_types={'ARMATURE','EMPTY','MESH'},global_scale=1,
    apply_scale_options='FBX_SCALE_UNITS',add_leaf_bones=False,use_armature_deform_only=False,
    bake_anim=True,bake_anim_use_nla_strips=False,bake_anim_use_all_actions=False,
    bake_anim_simplify_factor=0,bake_anim_step=1,path_mode='STRIP',use_custom_props=False)

lods[1].hide_render=True
lods[1].hide_set(True)
scene.camera=b.data.objects['Full player']
scene.camera.location*=1.5
scene.camera.data.dof.focus_distance*=1.5
b.context.preferences.filepaths.save_version=0
b.ops.wm.save_as_mainfile(filepath=str(out.parents[2]/'Mobile.blend'),compress=True)
