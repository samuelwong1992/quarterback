"""Review synchronized contact and ball positions on the mobile LOD."""
import bpy as b
from pathlib import Path
from mathutils import Vector as V
import math,sys
s=b.context.scene
out=Path(b.data.filepath).parent/'Review'
out.mkdir(exist_ok=True)
r=b.data.objects['Athlete']
src=b.data.objects['Uniform0']
s.camera.data.dof.use_dof=False
s.camera.data.lens=58
s.render.resolution_x=368
s.render.resolution_y=408
s.render.resolution_percentage=100
s.cycles.samples=4
s.cycles.max_bounces=2
s.render.use_persistent_data=True
b.data.objects['Grass'].hide_render=True
other=r.copy()
s.collection.objects.link(other)
other.animation_data_clear()
other.rotation_euler.z=math.pi
body=src.copy()
body.data=src.data.copy()
body.parent=other
body.modifiers['Skin'].object=other
s.collection.objects.link(body)
for mat in list(body.data.materials):
    if mat.name in ('S54_Jersey','S54_Shell'):
        new=mat.copy()
        node=new.node_tree.nodes['Principled BSDF']
        for link in list(node.inputs[0].links):new.node_tree.links.remove(link)
        node.inputs[0].default_value=(.024,.095,.32,1) if 'Jersey' in mat.name else (.73,.8,.87,1)
        body.data.materials[body.data.materials.find(mat.name)]=new
b.ops.mesh.primitive_uv_sphere_add(segments=32,ring_count=16)
ball=b.context.object
for v in ball.data.vertices:
    v.co.x*=1-.25*v.co.z**2
    v.co.y*=1-.25*v.co.z**2
ball.scale=(.091,.091,.148)
leather=b.data.materials.new('Brown leather')
leather.diffuse_color=(.21,.049,.012,1)
ball.data.materials.append(leather)
def at(name):return s.timeline_markers[name].frame
def wrist(side):
    return r.matrix_world@r.pose.bones[side+'Hand'].head
for j in [12,0,2,4,6,8,10,14,16,18,20,22,24]:
    for name in ['HighCatch','Pass','Swim','JukeLeft','Pick','Rip','LowCatch','Bull']:
        if '--retake' in sys.argv and name not in ('Pick','Swim','Bull','Rip'):continue
        line=name in ('Bull','Swim','Rip')
        body.hide_render=not line
        ball.hide_render=line
        eye=(-4.32,-1.38,1.32) if line else ((-2.95,-3.33,1.35) if name=='Pass' else (1.8,-4.05,1.18))
        s.camera.location=eye
        s.camera.rotation_euler=(V((0,0,1.12 if name in ('HighCatch','Pick') else .94))-V(eye)).to_track_quat('-Z','Y').to_euler()
        r.location.y=.445 if line else 0
        other.location.y=-.445
        if line:
            s.frame_set(at('Anchor' if name=='Bull' else 'Protect')+j)
            for p in r.pose.bones:other.pose.bones[p.name].matrix_basis=p.matrix_basis.copy()
        s.frame_set(at(name)+j)
        ball.rotation_euler=(math.pi*.43,0,.15)
        if name=='Pass':
            ball.location=wrist('Right')+V((.058,-.06,.055))+V((0,-.6,.11))*max(0,j-15)
        elif name=='JukeLeft':
            ball.location=wrist('Right')+V((-.022,.045,.089))
            ball.rotation_euler.x=.48
        elif not line:
            if j<12:
                s.frame_set(at(name)+12)
            ball.location=(wrist('Left')+wrist('Right'))/2+V((0,-.063-.42*max(0,12-j),.051+.064*max(0,12-j)))
            s.frame_set(at(name)+j)
        s.render.filepath=str(out/f'{name}-{j//2:02}.png')
        b.ops.render.render(write_still=True)
