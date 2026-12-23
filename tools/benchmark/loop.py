"""Draft motion preview, one frame for every two at 24 fps."""
from pathlib import Path
import bpy as b

scene=b.context.scene
scene.camera=b.data.objects['Full player']
scene.render.resolution_percentage=50
scene.render.use_persistent_data=True
scene.cycles.samples=5
scene.cycles.max_bounces=2
scene.cycles.use_animated_seed=False
scene.render.image_settings.file_format='PNG'
scene.render.filepath=str(Path(b.data.filepath).parent/'Frames'/'pose-')
scene.frame_end=47
scene.frame_step=2
b.ops.render.render(animation=True)
