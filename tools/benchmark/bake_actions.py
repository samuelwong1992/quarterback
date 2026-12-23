"""Append game actions to the mobile rig and export both LODs."""
from pathlib import Path
import bpy as b
import runpy
out=Path(b.data.filepath).parent
rig=b.data.objects['Athlete']
runpy.run_path(str(Path(__file__).with_name('positions.py')))['author'](b.context.scene,rig)
b.ops.object.select_all(action='DESELECT')
for o in [rig,*rig.children]:
    o.hide_set(False)
    o.select_set(True)
b.context.view_layer.objects.active=rig
b.ops.export_scene.fbx(filepath=str(out/'Unity/Assets/Summit54/Summit54.fbx'),use_selection=True,
    object_types={'ARMATURE','MESH'},apply_scale_options='FBX_SCALE_UNITS',add_leaf_bones=False,
    bake_anim=True,bake_anim_use_nla_strips=False,bake_anim_use_all_actions=False,
    bake_anim_simplify_factor=0,bake_anim_step=1,path_mode='STRIP',use_custom_props=False)
b.data.objects['Uniform1'].hide_set(True)
b.context.preferences.filepaths.save_version=0
b.ops.wm.save_as_mainfile(filepath=str(out/'Positions.blend'),compress=True)
