"""In-place clip review, one image per distinct authored pose."""
from pathlib import Path
import bpy
from mathutils import Vector
s=bpy.context.scene
s.render.resolution_percentage=50
s.render.use_persistent_data=True
s.cycles.samples=4
s.cycles.max_bounces=2
s.render.image_settings.file_format='PNG'
s.camera=bpy.data.objects['Full player']
out=Path(bpy.data.filepath).parent/'Drills'
out.mkdir(exist_ok=True)
for start,count,angle in [(51,14,2.98),(83,14,1.53),(99,16,.35),(135,16,2.25),(67,14,1.53),(117,16,.35)]:
    cam=s.camera
    cam.location=(angle,-(19-angle**2)**.5,.75)
    delta=Vector((0,0,.61))-cam.location
    cam.rotation_euler=delta.to_track_quat('-Z','Y').to_euler()
    cam.data.dof.focus_distance=delta.length-.06
    for frame in range(start,start+count):
        s.frame_set(frame)
        s.render.filepath=str(out/f'{frame:03}.png')
        bpy.ops.render.render(write_still=True)
