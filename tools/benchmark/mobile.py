"""Rebind the fitted player to one T-pose skeleton shared by both mobile LODs."""
import bpy as b
import bmesh
from mathutils import Matrix,Vector

def prepare(scene,source):
    ctx=b.context
    mapping={'Hips':'Hips','Spine':'Spine','Spine1':'Chest','Spine2':'UpperChest','Neck':'Neck','Head':'Head'}
    for side in ('Left','Right'):
        for key,value in zip(('Shoulder','Arm','ForeArm','Hand','UpLeg','Leg','Foot','ToeBase'),
                             ('Shoulder','UpperArm','LowerArm','Hand','UpperLeg','LowerLeg','Foot','Toes')):
            mapping[side+key]=side+value
    names={next(p.name for p in source.pose.bones if p.name.startswith('mixamorig_'+k+'_')):v for k,v in mapping.items()}
    def resolve(name):
        p=source.pose.bones[name]
        while p and p.name not in names:
            p=p.parent
        return names[p.name] if p else None
    # Preserve the fitted proportions in the rest skeleton. Do not animate
    # bone scale, which is discarded by Mecanim Humanoid retargeting.
    def snapshot():
        result={}
        for name,label in names.items():
            m=source.matrix_world@source.pose.bones[name].matrix
            result[label]=Matrix.Translation(1.5*m.translation)@m.to_quaternion().to_matrix().to_4x4()
        return result
    frames={}
    for f in range(1,152):
        scene.frame_set(f)
        frames[f]=snapshot()
    source.animation_data_clear()
    for p in source.pose.bones:
        a=p['calibration']
        p.matrix_basis=Matrix([a[i:i+4] for i in range(0,16,4)])
    ctx.view_layer.update()
    rest=snapshot()
    data=b.data.armatures.new('Athlete')
    rig=b.data.objects.new('Athlete',data)
    scene.collection.objects.link(rig)
    b.ops.object.select_all(action='DESELECT')
    ctx.view_layer.objects.active=rig
    rig.select_set(True)
    b.ops.object.mode_set(mode='EDIT')
    for name,label in names.items():
        joint=data.edit_bones.new(label)
        joint.tail=(0,.1,0)
        joint.matrix=rest[label]
        parent=resolve(source.pose.bones[name].parent.name)
        if parent:joint.parent=data.edit_bones[parent]
    b.ops.object.mode_set(mode='OBJECT')
    def active(o):
        b.ops.object.select_all(action='DESELECT')
        o.select_set(True)
        ctx.view_layer.objects.active=o
    # Remove duplicate material slots from accessories. Keep the four UV
    # textures, white fabric, metallic shell and the dark face cage.
    slots={'S54_Padding':'S54_Facemask','S54_Belt':'S54_Facemask','S54_Straps':'S54_Ivory',
           'S54_Sleeve':'S54_Ivory','S54_Hardware':'S54_Ivory','S54_Tape':'S54_Ivory','S54_Socks':'S54_Ivory'}
    meshes=[]
    for o in list(source.children_recursive):
        if o.type!='MESH':continue
        active(o)
        for mod in list(o.modifiers):
            b.ops.object.modifier_apply(modifier=mod.name)
        mesh=o.data
        mesh.transform(Matrix.Scale(1.5,4)@o.matrix_world)
        o.parent=None
        o.matrix_world=Matrix.Identity(4)
        mat=mesh.materials[0].name
        if mat in slots:mesh.materials[0]=b.data.materials[slots[mat]]
        while len(mesh.uv_layers)>1:mesh.uv_layers.remove(mesh.uv_layers[-1])
        if not o.vertex_groups:
            o.vertex_groups.new(name='Head').add(range(len(mesh.vertices)),1,'REPLACE')
        else:
            groups=[resolve(g.name) for g in o.vertex_groups]
            weights=[]
            for v in mesh.vertices:
                w={}
                for g in v.groups:
                    key=groups[g.group]
                    if key:w[key]=w.get(key,0)+g.weight
                weights.append(w)
            o.vertex_groups.clear()
            for label in names.values():o.vertex_groups.new(name=label)
            for i,w in enumerate(weights):
                if not w:w={'Hips':1}
                for key,value in w.items():o.vertex_groups[key].add([i],value,'REPLACE')
        bm=bmesh.new()
        bm.from_mesh(mesh)
        bmesh.ops.remove_doubles(bm,verts=list(bm.verts),dist=.00001)
        if mat=='S54_Skin':
            # The upper calf is concealed under padded pants.
            bmesh.ops.delete(bm,geom=[v for v in bm.verts if .55<v.co.z<.8],context='VERTS')
        bm.to_mesh(mesh)
        bm.free()
        meshes.append(o)
    # glTF split the shell into three primitive streams. Join them before
    # welding so the reducer can collapse edges across primitive boundaries.
    shell=[o for o in meshes if o.name.startswith('helmet_')]
    active(shell[0])
    for item in shell[1:]:
        meshes.remove(item)
        item.select_set(True)
    b.ops.object.join()
    shell[0].data.remesh_voxel_size=.0022
    b.ops.object.voxel_remesh()
    shell[0].vertex_groups.clear()
    shell[0].vertex_groups.new(name='Head').add(range(len(shell[0].data.vertices)),1,'REPLACE')
    for poly in shell[0].data.polygons:poly.use_smooth=True
    for item in [next(o for o in meshes if o.name=='Object_7')]:
        bm=bmesh.new()
        bm.from_mesh(item.data)
        bmesh.ops.remove_doubles(bm,verts=list(bm.verts),dist=.00035)
        bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
        bm.to_mesh(item.data)
        bm.free()
    lods=[]
    for level in range(2):
        pieces=[]
        for src in meshes:
            o=src.copy()
            o.data=src.data.copy()
            scene.collection.objects.link(o)
            active(o)
            factor=(.16 if level==0 else .047)
            if o.name.startswith('Object_13.'):factor*=2.5
            if o.name.startswith('Object_7.'):factor*=.62
            if o.name.startswith('Object_16.'):factor=.92 if level==0 else .46
            if o.name.startswith('Object_9.'):factor=.31 if level==0 else .11
            if not o.name.startswith('Object_'):factor*=.125
            if o.name.startswith('helmet_'):factor=(3800 if level==0 else 1000)/max(1,2*len(o.data.polygons))
            dec=o.modifiers.new('Reduce','DECIMATE')
            dec.ratio=min(1,max(48/max(1,len(o.data.polygons)),factor))
            dec.use_collapse_triangulate=True
            b.ops.object.modifier_apply(modifier=dec.name)
            pieces.append(o)
        active(pieces[0])
        for o in pieces:o.select_set(True)
        b.ops.object.join()
        mesh=ctx.object
        mesh.name='Uniform'+str(level)
        mesh.data.name=mesh.name
        b.ops.object.vertex_group_limit_total(group_select_mode='ALL',limit=4)
        b.ops.object.vertex_group_normalize_all(lock_active=False)
        mod=mesh.modifiers.new('Skin','ARMATURE')
        mod.object=rig
        mesh.parent=rig
        lods.append(mesh)
        print('Budget',mesh.name,len(mesh.data.polygons),len(mesh.data.materials),flush=True)
    for obj in [source]+list(source.children_recursive)+meshes:
        b.data.objects.remove(obj,do_unlink=True)
    for f,mats in frames.items():
        for joint in rig.pose.bones:
            key=joint.name
            # Convert world motion into rest-relative joint rotation.
            delta=rest[key].inverted()
            if joint.parent:
                parent=joint.parent.name
                delta=delta@rest[parent]@mats[parent].inverted()
            delta=delta@mats[key]
            q=delta.to_quaternion()
            if joint.rotation_quaternion.dot(q)<0:q.negate()
            joint.rotation_quaternion=q
            joint.keyframe_insert(data_path='rotation_quaternion',frame=f)
            if not joint.parent:
                joint.location=delta.translation
                joint.keyframe_insert(data_path='location',frame=f)
    scene.frame_set(1)
    return rig,lods
