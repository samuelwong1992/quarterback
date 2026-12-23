"""Bake a moving review shot from the seven in-place cycles. Blender 4.3."""
import math as m
import sys
from pathlib import Path
import bpy as b
from mathutils import Vector, Matrix, Quaternion

scene=b.context.scene
rig=b.data.objects['Summit 54']
out=Path(b.data.filepath).parent
bones=list(rig.pose.bones)
def bone(name):
    return next(p for p in bones if p.name.startswith('mixamorig_'+name+'_'))
def smooth(t):
    t=max(0,min(1,t))
    return t*t*(3-2*t)
def mix(a,b,t):
    return a+(b-a)*t
def update():
    b.context.view_layer.update()

# Cache the original poses before replacing the action on this copy.
source={}
for frame in range(1,152):
    scene.frame_set(frame)
    source[frame]=[p.matrix_basis.copy() for p in bones]
rig.animation_data_clear()
scene.frame_start=1
redirect='--redirect' in sys.argv
shot='Redirect' if redirect else 'Pursuit'
scene.frame_end=96 if redirect else 54
scene.render.fps=24
dt=1/24
yard=.9144/1.5
cam=scene.camera=b.data.objects['Full player']
cam.data.lens=63
scene.render.resolution_x=608
scene.render.resolution_y=400
scene.render.resolution_percentage=100
scene.cycles.samples=4
scene.cycles.max_bounces=2
scene.render.use_persistent_data=True
scene.render.image_settings.file_format='PNG'
scene.render.filepath=f'//{shot}/step-'
b.data.objects['Grass'].hide_render=True
light=b.data.objects['Sideline bounce']
initial=light.location.copy()
base=rig.matrix_world.copy()
weights=[1,0,0,0,0,0,0]
phase=yaw=rate=previous=drive=brake=0
root=Vector((-.86,.36,0))
locks=[None,None]
raw=[]
corrected=[]
def pivot(p,q):
    t=Matrix.Translation(p.head)
    p.matrix=t@q.to_matrix().to_4x4()@t.inverted()@p.matrix
    update()

def plant(index,side,cycle,run,move):
    hip,knee,ankle=[bone(side+k) for k in ('UpLeg','Leg','Foot')]
    world=rig.matrix_world
    pos=world@ankle.head-offset
    end=mix(.50,.22,run)
    anchor,rotation,heading=pos,ankle.matrix.copy(),yaw
    strength=0
    if move<.12 or cycle>=end+.115:
        locks[index]=None
        if offset.length<1e-6: return
    else:
        if locks[index] and cycle>=locks[index][0]:
            _,anchor,rotation,heading=locks[index]
        locks[index]=(cycle,anchor,rotation,heading)
        strength=smooth(move/.55)*(1-smooth((cycle-end)/.115))
    delta=anchor-pos
    if delta.length>.31*yard:
        delta=delta.normalized()*.31*yard
    goal=world.inverted()@(pos+strength*delta)
    a,b,c=hip.head.copy(),knee.head.copy(),ankle.head.copy()
    u,v=(a-b).length,(b-c).length
    axis=(goal-a).normalized()
    dist=min((goal-a).length,u+v-.0001)
    goal=a+axis*dist
    bend=b-a
    bend=(bend-axis*bend.dot(axis)).normalized()
    along=(u*u-v*v+dist*dist)/(2*dist)
    mid=a+axis*along+bend*m.sqrt(max(0,u*u-along*along))
    orient=ankle.matrix.copy()
    pivot(hip,(b-a).rotation_difference(mid-a))
    pivot(knee,(ankle.head-knee.head).rotation_difference(goal-knee.head))
    angle=max(-32,min(32,heading-yaw))
    mat=orient.lerp(Matrix.Rotation(m.radians(angle),4,'Z')@rotation,strength)
    mat.translation=ankle.head
    ankle.matrix=mat
    update()
    if strength>.99:
        raw.append((pos-anchor).length*1500)
        corrected.append((world@ankle.head-anchor).length*1500)

for frame in range(1,scene.frame_end+1):
    t=(frame-1)*dt
    scene.frame_set(frame)
    speed=1.32*smooth((t-.1)/.34)+4.54*smooth((t-.90)/.66)
    heading=54*smooth((t-.80)/.30)
    travel=m.radians(90-36*smooth((t-.86)/.48))
    if redirect:
        speed+=-4.42*smooth((t-2.05)/.57)+4.18*smooth((t-2.65)/.70)
        heading-=112*smooth((t-2.37)/.48)
        travel-=m.radians(112*smooth((t-2.42)/.49))
    distance=.5*(previous+speed)*dt
    root+=Vector((m.sin(travel),-m.cos(travel),0))*distance*yard
    rate+=max(-2400*dt,min(2400*dt,(heading-yaw)*15-rate))
    yaw+=max(-abs(heading-yaw),min(abs(heading-yaw),rate*dt))
    rig.matrix_world=Matrix.Translation(root)@Matrix.Rotation(m.radians(yaw),4,'Z')@base
    drive=mix(drive,min(1,max(0,(speed-previous)/dt/10)),1-m.exp(-10*dt))
    brake=mix(brake,min(1,max(0,(previous-speed)/dt/10)),1-m.exp(-13*dt))
    previous=speed
    local=travel-m.radians(yaw)
    x,z=m.sin(local),m.cos(local)
    move=smooth(speed/1.55)
    lateral=abs(x)/(abs(x)+abs(z))
    run=move*(1-lateral)
    cut=min(1,max(-1,rate/360))
    targets=[1-move,run*(1-abs(cut)),run*max(0,cut),run*max(0,-cut),move*lateral if x>0 else 0,move*lateral if x<0 else 0,0]
    weights=[mix(a,b,1-m.exp(-18*dt)) for a,b in zip(weights,targets)]
    sprint=sum(weights[1:4])
    stride=mix(2.46*(1-.32*brake),.61,lateral)
    phase=(phase+min(distance/stride,2.65*dt))%1
    pose=None
    total=0
    for w,start,n in zip(weights,[1,51,83,67,117,99,135],[48,14,14,14,16,16,16]):
        if w<.0001: continue
        sample=(t*.5%1 if start==1 else phase)*n
        f=start+int(sample)
        mats=[a.lerp(b,sample%1) for a,b in zip(source[f],source[f+1])]
        total+=w
        pose=mats if pose is None else [a.lerp(b,w/total) for a,b in zip(pose,mats)]
    for p,mat in zip(bones,pose):
        p.matrix_basis=mat
    update()
    facing=Quaternion((0,0,1),m.radians(yaw))
    load=brake*sprint
    offset=facing@Vector((0,.046,-.095))*load*yard
    hips=bone('Hips')
    hips.matrix=Matrix.Translation(rig.matrix_world.inverted().to_3x3()@offset)@hips.matrix
    update()
    across=facing@Vector((1,0,0))
    lead=max(-24,min(24,(heading-yaw)*.62))
    pivot(bone('Spine'),Quaternion(across,m.radians(10*drive*sprint-8*load)))
    pivot(bone('Spine2'),Quaternion((0,0,1),m.radians(lead*.32)))
    pivot(bone('Head'),Quaternion((0,0,1),m.radians(lead*.68))@Quaternion(across,m.radians(-7*drive*sprint+6*load)))
    plant(0,'Left',phase,sprint,1-weights[0])
    plant(1,'Right',(phase+.5)%1,sprint,1-weights[0])
    cam.location=root+Vector((.38,-4.36,1.01))
    delta=root+Vector((.12,0,.61))-cam.location
    cam.rotation_euler=delta.to_track_quat('-Z','Y').to_euler()
    cam.data.dof.focus_distance=delta.length-.05
    light.location=initial+root
    for obj in [cam,light,rig]+bones:
        for prop in ('location','rotation_quaternion' if obj.rotation_mode=='QUATERNION' else 'rotation_euler','scale'):
            obj.keyframe_insert(data_path=prop,frame=frame)
print('Full-contact samples, mean ankle error in millimeters before and after IK',len(raw),sum(raw)/len(raw),sum(corrected)/len(raw),max(corrected))
assert len(raw)>15 and sum(corrected)<sum(raw)*.45
scene.frame_start=40 if redirect else 1
scene.frame_set(scene.frame_start)
b.context.preferences.filepaths.save_version=0
b.ops.wm.save_as_mainfile(filepath=str(out/f'{shot}.blend'),compress=True)
