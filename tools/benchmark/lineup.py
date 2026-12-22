"""Third-person roster inspection, using the optimized skinned geometry."""
from pathlib import Path
import bpy as b
from mathutils import Vector
s=b.context.scene
out=Path(b.data.filepath).parent
s.camera.location=(.2,6.1,1.8)
s.camera.rotation_euler=(Vector((0,0,1))-s.camera.location).to_track_quat('-Z','Y').to_euler()
s.camera.data.lens=52
s.camera.data.dof.use_dof=False
s.frame_set(13)
s.render.resolution_x=1200
s.render.resolution_y=700
s.render.resolution_percentage=100
s.cycles.samples=28
s.cycles.max_bounces=3
b.data.objects['Grass'].hide_render=True
light=b.data.objects['Sideline bounce']
light.location=(.35,2.2,3.1)
light.rotation_euler=(Vector((0,0,1))-light.location).to_track_quat('-Z','Y').to_euler()
light.data.energy=105
src=b.data.objects['Uniform0']
for role,x,scale in [('Receiver',1.34,(.92,.92,.98)),('Lineman',-1.34,(1.12,1.1,1.025))]:
    rig=src.parent.copy()
    s.collection.objects.link(rig)
    rig.location.x=x
    rig.scale=scale
    body=src.copy()
    body.data=src.data.copy()
    body.parent=rig
    body.modifiers['Skin'].object=rig
    s.collection.objects.link(body)
    mats=body.data.materials
    index=mats.find('S54_Jersey')
    mat=mats[index]=mats[index].copy()
    kit=b.data.images.load(str(out/'Unity/Assets/Summit54'/(role+'.png')))
    for node in mat.node_tree.nodes:
        if node.type=='TEX_IMAGE' and node.image.name=='kit.png':node.image=kit
s.render.filepath=str(out/'Lineup.png')
b.ops.render.render(write_still=True)
