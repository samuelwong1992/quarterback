"""Inspect both mobile meshes from gameplay and portrait angles."""
import bpy as b
from pathlib import Path
from mathutils import Vector
s=b.context.scene
out=Path(b.data.filepath).parent
s.cycles.samples=24
s.cycles.max_bounces=3
s.camera.data.dof.use_dof=False
b.data.objects['Grass'].hide_render=True
for n,frame,eye,level in [('Near',1,(2.3,-6,1.14),0),('Behind',54,(-2.3,6,1.5),0),('Distance',84,(1.1,-7.5,1.65),1)]:
    for i in range(2):b.data.objects['Uniform'+str(i)].hide_render=i!=level
    s.render.resolution_percentage=75 if not level else 50
    s.frame_set(frame)
    s.camera.location=eye
    s.camera.rotation_euler=(Vector((0,0,.91))-s.camera.location).to_track_quat('-Z','Y').to_euler()
    s.render.filepath=str(out/(n+'.png'))
    b.ops.render.render(write_still=True)
