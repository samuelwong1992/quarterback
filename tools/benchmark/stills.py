import bpy as b,os
from pathlib import Path
path=Path(b.data.filepath).parent
s=b.context.scene
for name,file,frame in [('Full player','Player',1),('Pads and helmet','Portrait',13),('QB view','Field',37)]:
    s.camera=b.data.objects[name]
    s.frame_set(frame)
    if file=='Field':
        s.render.resolution_x,s.render.resolution_y=1200,675
    s.render.filepath=str(path/(file+'.png'))
    b.ops.render.render(write_still=True)
