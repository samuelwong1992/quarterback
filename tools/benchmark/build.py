"""Build the isolated Summit 54 benchmark with Blender 4.3. See README.md."""
from pathlib import Path
from math import radians
import math
import os
import random
import bpy as b
from mathutils import Vector, Matrix, Euler

source=Path(os.environ["BENCH_INPUT"])
output=Path(os.environ["BENCH_OUTPUT"])
output.mkdir(exist_ok=True,parents=True)
b.ops.wm.read_factory_settings(use_empty=True)
b.ops.import_scene.gltf(filepath=str(source/'player.glb'))
s=b.context.scene
s.frame_set(1)
rig=next(x for x in s.objects if x.type=='ARMATURE')
b.data.objects.remove(b.data.objects['Icosphere'],do_unlink=True)
def bone(key):
    return next(p for p in rig.pose.bones if p.name.startswith('mixamorig_'+key+'_'))

# Keep a neutral frame for reference, then replace the imported clip.
base={p.name:p.matrix_basis.copy() for p in rig.pose.bones}
helmet=b.data.objects['Null_1']
helmet_world=helmet.matrix_world.copy()
for obj in list(s.objects):
    obj.animation_data_clear()
for act in list(b.data.actions):
    b.data.actions.remove(act)
helmet.parent=rig
helmet.parent_type='BONE'
helmet.parent_bone=bone('Head').name
b.context.view_layer.update()
helmet.matrix_world=helmet_world
b.context.view_layer.update()

def place(key, transform):
    p=bone(key)
    p.matrix=transform
    b.context.view_layer.update()

def turn(key,xyz):
    p=bone(key)
    m=p.matrix.copy()
    r=Euler([radians(a) for a in xyz]).to_matrix().to_4x4()
    place(key,Matrix.Translation(m.translation)@r@Matrix.Translation(-m.translation)@m)

def aim(key,end,vector):
    p=bone(key)
    m=p.matrix.copy()
    delta=(bone(end).head-p.head).rotation_difference(Vector(vector))
    place(key,Matrix.Translation(m.translation)@delta.to_matrix().to_4x4()@Matrix.Translation(-m.translation)@m)

units=rig.matrix_world.to_scale().x
neutral={p.name:p.matrix.copy() for p in rig.pose.bones}
def stance(drop,shift,scan, gait=None, phase=0, bank=0):
    run=gait=='Run'
    lateral=gait=='Shuffle'
    wave=math.cos(2*math.pi*phase)
    if gait:
        load=math.sin(4*math.pi*phase)
        drop=(.042+.029*load+.033*abs(bank)) if run else (.116+.014*load)
        shift=.013*wave
        scan=bank*14

    for p in rig.pose.bones:
        p.matrix_basis=base[p.name]
    b.context.view_layer.update()
    hips=bone('Hips')
    place('Hips',Matrix.Translation(Vector((shift,.032 if run else .106,-drop-.014))/units)@hips.matrix)
    bone('Spine').scale *= 1.14
    bone('Head').scale *= .927
    for side in ['Left','Right']:
        bone(side+'Hand').scale *= .92
    b.context.view_layer.update()
    if gait:
        turn('Hips',(0,0,-wave*(8 if run else 3)))
    turn('Spine',(11 if run else 21,bank*13,wave*15 if run else 0))
    turn('Spine1',(12,0,0))
    turn('Spine2',(4,0,scan*.25))
    turn('Neck',(-17,0,0))
    turn('Head',(-8 if run else -18,-bank*6,scan-(wave*7 if run else 0)))
    for side,name in [(1,'Left'),(-1,'Right')]:
        upper,lower,foot=[name+x for x in ('UpLeg','Leg','Foot')]
        # Two-bone IK with a forward, slightly outward knee pole.
        start=bone(upper).head.copy()
        ankle=Vector((side*.181,.006+side*.035,.099))/units
        pitch=0
        if gait:
            # Opposite foot is a half cycle ahead. During support the ankle
            # travels against the root at constant speed. Recover heel first.
            t=(phase+(0 if side==1 else .5))%1
            if run:
                # Ankle fore/aft offset, clearance and plantar flexion.
                path=[(-.155,0,0),(-.048,0,0),(.059,0,0),(.166,0,0),
                      (.273,.032,11),(.322,.111,29),(.314,.204,46),
                      (.239,.279,59),(.116,.317,62),(-.012,.299,50),
                      (-.121,.245,31),(-.214,.177,15),(-.257,.099,3),(-.233,.037,-4)]
                y,z,pitch=path[round(t*14)%14]
                ankle=Vector((side*(.078+.042*abs(bank))-.043*bank,y,.099+z))/units
            else:
                # Keep both knees bent and the feet apart through the gather.
                q=max(0,(t-.5)*2)
                offset=.5-2*t+2*q*q*(3-2*q)
                lift=.073*math.sin(math.pi*q)**2
                x=side*(.175 if lateral else .127)
                y=.027+side*.019
                if lateral:
                    x+=bank*.185*offset
                else:
                    y+=.271*offset
                ankle=Vector((x,y,.099+lift))/units
        d=ankle-start
        axis=d.normalized()
        a=(bone(lower).head-start).length
        c=(bone(foot).head-bone(lower).head).length
        pole=Vector((side*.19,-1,0))
        bend=(pole-axis.dot(pole)*axis).normalized()
        along=(a*a-c*c+d.length_squared)/(2*d.length)
        knee=start+along*axis+bend*math.sqrt(max(0,a*a-along*along))
        aim(upper,lower,knee-start)
        aim(lower,foot,ankle-knee)
        flat=neutral[bone(foot).name].copy()
        flat.translation=bone(foot).head
        place(foot,flat)
        turn(foot,(pitch,0,bank*9))
        if run:
            pump=side*math.cos(2*math.pi*(phase+.08))
            aim(name+'Arm',name+'ForeArm',(side*.32,.15+1.16*pump,-1))
            aim(name+'ForeArm',name+'Hand',(-side*.28,-1,-.04-1.24*pump))
        else:
            reach=side*wave*.36 if gait else 0
            aim(name+'Arm',name+'ForeArm',(side*.43,.16+reach,-1))
            aim(name+'ForeArm',name+'Hand',(-side*.19,-1,-.39-reach))
        turn(name+'Hand',(14,side*8,0))
        for finger in ('Index1','Index2','Index3'):
            turn(name+'Hand'+finger,(0,side*10,0))
    for p in rig.pose.bones:
        for prop in ('rotation_quaternion','location','scale'):
            p.keyframe_insert(data_path=prop,frame=s.frame_current)
s.frame_start=1
s.frame_end=49
for f,drop,shift,scan in [(1,.109,0,0),(13,.127,.022,9),(25,.103,0,1),(37,.122,-.021,-10),(49,.109,0,0),(50,.109,0,0)]:
    s.frame_set(f)
    stance(drop,shift,scan)
s.frame_set(1)
rig.animation_data.action.name='Linebacker'
for start,count,gait,bank in [(51,14,'Run',0),(67,14,'Run',-1),(83,14,'Run',1),
                              (99,16,'Shuffle',-1),(117,16,'Shuffle',1),(135,16,'Back',0)]:
    for step in range(count+1):
        s.frame_set(start+step)
        stance(0,0,0,gait,step/count,bank)
# Store a separate calibration pose for the mobile Humanoid exporter.
# No keys are added to the game clips.
s.frame_end=151
s.frame_set(1)
def calibration():
    for p in rig.pose.bones:
        p.matrix_basis=base[p.name]
    b.context.view_layer.update()
    place('Hips',Matrix.Translation(Vector((0,0,-.014))/units)@bone('Hips').matrix)
    bone('Spine').scale*=1.14
    bone('Head').scale*=.927
    for sign,side in [(1,'Left'),(-1,'Right')]:
        bone(side+'Hand').scale*=.92
        aim(side+'Arm',side+'ForeArm',(sign,0,0))
        aim(side+'ForeArm',side+'Hand',(sign,0,0))
        aim(side+'Hand',side+'HandIndex1',(sign,0,0))
        aim(side+'UpLeg',side+'Leg',(sign*.04,-.035,-1))
        aim(side+'Leg',side+'Foot',(sign*.04,.035,-1))
        foot=bone(side+'Foot')
        flat=neutral[foot.name].copy()
        flat.translation=foot.head
        place(side+'Foot',flat)
    for p in rig.pose.bones:
        p['calibration']=[x for row in p.matrix_basis for x in row]
calibration()
s.frame_set(1)
kit=b.data.images.load(str(source/'kit.png'))
def shader(name):
    return b.data.materials[name].node_tree.nodes.get('Principled BSDF')
for m in b.data.materials:
    if m.name=='shirt_0':
        for socket in ['Roughness','Normal']:
            inp=shader('shirt_0').inputs[socket]
            for link in list(inp.links):
                m.node_tree.links.remove(link)
        shader('shirt_0').inputs['Roughness'].default_value=.62
        for node in m.node_tree.nodes:
            if node.type=='TEX_IMAGE' and node.image.name=='Image_6':
                node.image=kit
for name in ['pants','shirt_0','Bodymat']:
    bs=shader(name)
    for l in list(bs.inputs['Metallic'].links):
        b.data.materials[name].node_tree.links.remove(l)
    bs.inputs['Metallic'].default_value=0
shader('Bodymat').inputs['Subsurface Weight'].default_value=.085
shader('Bodymat').inputs['Subsurface Scale'].default_value=.003
shader('Mat.3').inputs['Base Color'].default_value=(.37,.184,.033,1)
shader('Mat.3').inputs['Metallic'].default_value=.68
shader('Mat.3').inputs['Roughness'].default_value=.26
shader('Mat.8_1').inputs['Base Color'].default_value=(.018,.012,.019,1)
shader('frosted_glass').inputs['Base Color'].default_value=(.018,.024,.035,1)
shader('frosted_glass').inputs['Roughness'].default_value=.14


for name in ['shirt_0','pants','Fabric-Silk']:
    tree=b.data.materials[name].node_tree
    bs=shader(name)
    bs.inputs['Sheen Weight'].default_value=.17
    coord=tree.nodes.new('ShaderNodeTexCoord')
    noise=tree.nodes.new('ShaderNodeTexNoise')
    tree.links.new(coord.outputs['UV'],noise.inputs[0])
    noise.inputs['Scale'].default_value=610
    noise.inputs['Detail'].default_value=1.5
    bump=tree.nodes.new('ShaderNodeBump')
    bump.inputs['Strength'].default_value=.32
    bump.inputs['Distance'].default_value=.00042
    if bs.inputs['Normal'].links:
        tree.links.new(bs.inputs['Normal'].links[0].from_socket,bump.inputs['Normal'])
    tree.links.new(noise.outputs[0],bump.inputs['Height'])
    tree.links.new(bump.outputs[0],bs.inputs['Normal'])
b.data.objects.remove(b.data.objects['Loft_frosted glass_0'],do_unlink=True)
# Remove disconnected source jersey nodes and old branding before packing.
jersey=b.data.materials['shirt_0'].node_tree
for node in list(jersey.nodes):
    if node.type=='TEX_IMAGE' and node.image!=kit:
        jersey.nodes.remove(node)
b.data.orphans_purge(do_recursive=True)
rig.name='Summit 54'
s.render.fps=24
s.frame_set(1)
# EXPORT
# STAGE
s.render.engine='CYCLES'
s.cycles.samples=48
s.cycles.max_bounces=5
s.cycles.use_adaptive_sampling=True
s.cycles.adaptive_threshold=.025
s.cycles.use_denoising=False
s.world=b.data.worlds.new("Orlando")
s.world.use_nodes=True
n=s.world.node_tree
sky=n.nodes.new('ShaderNodeTexEnvironment')
sky.image=b.data.images.load(str(source/'stadium.hdr'))
coordinates=n.nodes.new('ShaderNodeTexCoord')
rotation=n.nodes.new('ShaderNodeMapping')
rotation.inputs['Rotation'].default_value.z=1.04
n.links.new(coordinates.outputs['Generated'],rotation.inputs[0])
n.links.new(rotation.outputs[0],sky.inputs[0])
n.links.new(sky.outputs[0],n.nodes.get('Background').inputs[0])
s.view_settings.exposure=-.72
s.view_settings.look='AgX - Medium High Contrast'
def material(name,rgb):
    mat=b.data.materials.new(name)
    mat.use_nodes=True
    p=mat.node_tree.nodes['Principled BSDF']
    p.inputs['Base Color'].default_value=(*rgb,1)
    p.inputs['Roughness'].default_value=.86
    return mat
def plane(name,size,z,rgb):
    b.ops.mesh.primitive_plane_add(size=size,location=(0,0,z))
    obj=b.context.object
    obj.name=name
    obj.data.materials.append(material(name,rgb))
    return obj
field=plane('Practice field',180,.001,(.027,.085,.009))
surface=field.data.materials[0].node_tree
bs=surface.nodes.get('Principled BSDF')
coord=surface.nodes.new('ShaderNodeTexCoord')
noise=surface.nodes.new('ShaderNodeTexNoise')
surface.links.new(coord.outputs['Object'],noise.inputs[0])
noise.inputs['Scale'].default_value=135
noise.inputs['Detail'].default_value=3
ramp=surface.nodes.new('ShaderNodeValToRGB')
ramp.color_ramp.elements[0].color=(.006,.024,.007,1)
ramp.color_ramp.elements[1].color=(.07,.21,.031,1)
surface.links.new(noise.outputs[0],ramp.inputs[0])
surface.links.new(ramp.outputs[0],bs.inputs[0])
for j in range(-1,15):
    mark=plane('Yard line',70,.0016,(.54,.6,.54))
    mark.scale.y=.001
    mark.location.y=.85+j*3.04
    for k in range(1,5):
        h=plane('Hash',.38,.0016,(.54,.6,.54))
        h.scale.y=.145
        h.location=(.95,mark.location.y+.608*k,.0016)

# Cut turf with individual blades near the cleats.
rng=random.Random(54)
verts=[]
tri=[]
grasscolors=[]
for j in range(78000):
    x=rng.uniform(-1.4,1.4)
    y=rng.uniform(-1.25,1.7)
    h=rng.uniform(.007,.016)
    dx,dy=rng.uniform(-.002,.002),rng.uniform(-.002,.002)
    start=len(verts)
    verts.extend([(x-dx,y-dy,.001),(x+dx,y+dy,.001),
                  (x+rng.uniform(-.006,.006),y+rng.uniform(-.003,.008),h)])
    tri.append((start,start+1,start+2))
    grasscolors.append(3 if abs(y-.85)<.035 or (.76<x<1.14 and abs(y-.242)<.029) else rng.randrange(3))
mesh=b.data.meshes.new("Turf")
mesh.from_pydata(verts,[],tri)
for rgb in [(.026,.114,.018),(.062,.167,.022),(.057,.127,.016),(.64,.68,.59)]:
    mesh.materials.append(material('Blade',rgb))
mesh.polygons.foreach_set('material_index',grasscolors)
s.collection.objects.link(b.data.objects.new('Grass',mesh))

# Soft sideline bounce fills the face beneath the helmet brim.
b.ops.object.light_add(type='AREA',location=(.85,-1.65,1.02))
fill=b.context.object
fill.name='Sideline bounce'
fill.data.energy=18
fill.data.size=1.9
fill.rotation_euler=(Vector((0,0,.91))-fill.location).to_track_quat('-Z','Y').to_euler()

def camera(name,where,focus,lens):
    b.ops.object.camera_add(location=where)
    cam=b.context.object
    cam.name=name
    delta=Vector(focus)-cam.location
    cam.rotation_euler=delta.to_track_quat('-Z','Y').to_euler()
    cam.data.lens=lens
    cam.data.dof.use_dof=True
    cam.data.dof.focus_distance=delta.length-.065
    cam.data.dof.aperture_fstop=6.3
    return cam

full=camera('Full player',(1.24,-3.87,.72),(0,0,.57),106)
close=camera('Pads and helmet',(.58,-1.72,.97),(0,-.07,.937),105)
field_cam=camera('QB view',(-1.2,-5.8,1.12),(0,0,.58),63)
s.render.resolution_x=832
s.render.resolution_y=1120
s.camera=full
s.frame_set(1)
credits=b.data.texts.new('Credits.txt')
credits.write(Path(__file__).with_name('CREDITS.txt').read_text())
b.ops.file.pack_all()
b.context.preferences.filepaths.save_version=0
b.ops.wm.save_as_mainfile(filepath=str(output/'Summit54.blend'),compress=True)
