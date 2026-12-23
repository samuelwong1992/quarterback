"""Check the moving shot after reopening it, including root motion and release."""
import bpy
import math

scene=bpy.context.scene
rig=bpy.data.objects['Summit 54']
feet=[rig.pose.bones[name] for name in ('mixamorig_LeftFoot_033','mixamorig_RightFoot_038')]
samples={}
roots={}
hips={}
for frame in range(1,scene.frame_end+1):
    scene.frame_set(frame)
    hips[frame]=1.5*(rig.matrix_world@rig.pose.bones['mixamorig_Hips_01'].head).z
    samples[frame]=[1.5*(rig.matrix_world@p.head) for p in feet]
    roots[frame]=1.5*rig.matrix_world.translation.copy()
    assert all(.13<foot.z<.65 for foot in samples[frame])
    assert rig.animation_data.action is not None
assert (roots[54]-roots[1]).length>5
assert (roots[49]-roots[45]).length>3*(roots[19]-roots[15]).length
# Expected load windows in this drill. Each foot must lift after supporting
# the turn. Check world positions from the saved file, independent of the solver.
windows=[(1,16,18),(0,19,24),(1,27,31),(0,35,36),(1,40,41),(0,45,46)]
if scene.frame_end==96:
    incoming=roots[49]-roots[45]
    plant=roots[66]-roots[62]
    outgoing=roots[90]-roots[86]
    assert plant.length<.35*min(incoming.length,outgoing.length)
    assert abs(math.degrees(incoming.angle(outgoing))-112)<.1
    dip=sum(hips[f] for f in range(40,50))/10-min(hips[f] for f in range(55,65))
    print('Hip drop in meters',dip)
    assert .055<dip<.21
    windows.extend([(1,50,52),(0,55,56),(1,61,67),(0,74,76),(1,80,81),(0,85,87),(1,90,92)])
for side,start,end in windows:
    anchor=samples[start][side]
    drift=max((samples[f][side]-anchor).length for f in range(start,end+1))
    print('Plant',start,end,'drift (mm)',drift*1000)
    assert drift<.003
    assert samples[end+3][side].z>anchor.z+.07
print('Passed heading, acceleration and',len(windows),'support windows')
