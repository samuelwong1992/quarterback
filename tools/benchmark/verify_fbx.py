"""Check exported scale, animation and assembly in a fresh scene."""
from pathlib import Path
import bpy
import numpy as np
from mathutils import Vector

file = Path(bpy.data.filepath).parent / 'Unity/Assets/Summit54/Summit54.fbx'
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=str(file), anim_offset=0)
scene = bpy.context.scene
rig, = [o for o in scene.objects if o.type == 'ARMATURE']
assert rig.animation_data.action is not None
assert len(rig.data.bones)==22
for side in ['Left','Right']:
    for chain in [('UpperArm','LowerArm','Hand'),('UpperLeg','LowerLeg','Foot','Toes')]:
        joints=[rig.data.bones[side+key] for key in chain]
        assert all(b.parent==a for a,b in zip(joints,joints[1:]))
        if chain[0]=='UpperArm':
            assert abs((rig.matrix_world@(joints[0].head_local-joints[-1].head_local)).z)<.01
assert len(bpy.data.materials)==7
meshes=sorted((o for o in scene.objects if o.type=='MESH'),key=lambda o:o.name)
assert [o.name for o in meshes]==['Uniform0','Uniform1']
for obj,budget in zip(meshes,(30000,13000)):
    mesh=obj.data
    print(obj.name,len(mesh.loop_triangles),len(mesh.vertices))
    assert 5000<len(mesh.loop_triangles)<budget
    assert all(1<=len(v.groups)<=4 and abs(sum(g.weight for g in v.groups)-1)<.001 for v in mesh.vertices)
    head=obj.vertex_groups['Head'].index
    shell={v for p in mesh.polygons if mesh.materials[p.material_index].name=='S54_Shell' for v in p.vertices}
    assert shell and all(any(g.group==head and g.weight>.999 for g in mesh.vertices[i].groups) for i in shell)
frames=[]
for frame in (1,13,25,37,49):
    scene.frame_set(frame)
    points=np.array([o.matrix_world@Vector(c) for o in meshes for c in o.bound_box])
    print(frame,points[:,2].min(),points[:,2].max())
    assert 1.70<np.ptp(points[:,2])<1.90
    assert abs(points[:,2].min())<.03
    frames.append(np.array(rig.matrix_world@rig.pose.bones['Head'].head))
assert np.ptp(frames,axis=0)[0]>.07
assert np.linalg.norm(frames[0]-frames[-1])<.001
print('FBX passed T-pose, LOD, scale, animation, skinning and helmet binding checks.')

# FBX importers can offset a take relative to the original
# timeline origin. Use the action range to recover exact authored frames.
first,last=rig.animation_data.action.frame_range
print('Timeline',first,last)
assert abs(last-first-722)<.01
for start,length in [(51,14),(67,14),(83,14),(99,16),(117,16),(135,16)]:
    track=[]
    for offset in range(length+1):
        scene.frame_set(int(first)+start-1+offset)
        track.append([rig.matrix_world @ rig.pose.bones[name].head for name in
                     ('LeftFoot','RightFoot','Head')])

    track=np.array(track)
    print(start, np.ptp(track,axis=0).round(3), 'closure', abs(track[-1]-track[0]).max())
    assert abs(track[-1]-track[0]).max()<.001
    assert min(np.ptp(track[:,:2,2],axis=0))>.09
    assert abs(track[:length//2,0,2]-track[length//2:length,1,2]).max()<.025

import runpy
actions=runpy.run_path(str(Path(__file__).with_name('positions.py')))['actions']
for i,name in enumerate(actions):
    poses=[]
    for step in range(25):
        scene.frame_set(int(first)+152+26*i+step)
        poses.append([rig.matrix_world@rig.pose.bones[k].head for k in
                     ('Hips','Head','LeftHand','RightHand','LeftFoot','RightFoot')])
    poses=np.array(poses)
    assert np.isfinite(poses).all() and np.ptp(poses,axis=0).max()>.012,name
    if name in ('Protect','Bull','Swim','Rip','Carry','Anchor','Drop','Set'):
        assert np.abs(poses[0]-poses[-1]).max()<.002,name
    if name in ('Catch','HighCatch','LowCatch','Pick','Traffic'):
        assert .16<np.linalg.norm(poses[12,2]-poses[12,3])<.31,name
    if name=='Swat':assert poses[12,3,2]>1.9 and poses[12,2,2]<1.6
    if name=='Swim':assert poses[12,3,2]>1.5
    if name=='Rip':assert poses[7,3,2]+.25<poses[16,3,2]
    if name in ('HighCatch','Pick'): assert poses[12,2:4,2].min()>1.90
    if name=='LowCatch': assert poses[12,2:4,2].max()<1
    if name=='Pass': assert poses[15,3,2]>1.62 and poses[15,3,1]<-.25
    print(name,'max step',np.linalg.norm(np.diff(poses,axis=0),axis=2).max().round(3))
