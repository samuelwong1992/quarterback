"""Author football actions in meters on the mobile T-pose rig, 24 samples/second.
Each pose is solved in armature space before converting back to local keys.
"""
import math as m
from mathutils import Vector as V, Matrix, Euler

actions=['Release','BreakLeft','BreakRight','Catch','HighCatch','LowCatch','Traffic',
         'Pick','Swat','FlipLeft','FlipRight','Protect','Bull','Swim','Rip',
         'Drop','Pass','Carry','JukeLeft','JukeRight','Anchor','Set']
def smooth(x):
    x=min(1,max(0,x))
    return x*x*(3-2*x)
def ramp(t,a,b):return smooth((t-a)/(b-a))
def peak(t,c,w):return smooth(1-abs(t-c)/w)

def author(scene,rig):
    bones=list(rig.pose.bones)
    rest={p.name:p.bone.matrix_local.copy() for p in bones}
    children={p.name:[p.name]+[q.name for q in p.children_recursive] for p in bones}
    original={}
    for frame in [1,*range(51,66),*range(135,152)]:
        scene.frame_set(frame)
        original[frame]={p.name:p.matrix.copy() for p in bones}
    def pos(name):return pose[name].translation.copy()
    def move(name,transform):
        for key in children[name]:pose[key]=transform@pose[key]
    def pivot(name,r):
        offset=Matrix.Translation(pos(name))
        move(name,offset@r.to_matrix().to_4x4()@offset.inverted())
    def rotate(name,x=0,y=0,z=0):
        pivot(name,Euler(tuple(map(m.radians,(x,y,z)))))
    def aim(name,direction,target):
        pivot(name,V(direction).rotation_difference(V(target)))
    def solve(chain,goal,pole):
        upper,lower,end=chain
        a,b,c=map(pos,chain)
        u,v=(a-b).length,(b-c).length
        axis=V(goal)-a
        length=max(abs(u-v)+.002,min(u+v-.003,axis.length))
        axis.normalize()
        bend=(V(pole)-axis*axis.dot(V(pole))).normalized()
        d=(length*length+u*u-v*v)/(2*length)
        mid=axis*d+bend*m.sqrt(max(0,u*u-d*d))
        aim(upper,b-a,mid)
        aim(lower,pos(end)-pos(lower),axis*length-mid)
    def foot(sign,x,y,z):
        side='Left' if sign==1 else 'Right'
        key=side+'Foot'
        solve([side+k for k in ('UpperLeg','LowerLeg','Foot')],(x,y,z),(sign*.24,-1,0))
        pivot(key,original[1][key].to_quaternion()@pose[key].to_quaternion().inverted())
    def hand(sign,goal,fingers=(0,-1,.2),pole=None):
        side='Left' if sign==1 else 'Right'
        solve([side+k for k in ('UpperArm','LowerArm','Hand')],goal,pole or (sign*.64,.3,-1))
        key=side+'Hand'
        aim(key,pose[key].to_3x3()@V((0,1,0)),fingers)
    def source(frame):
        i=int(frame)
        return {k:a.lerp(original.get(i+1,original[i])[k],frame-i) for k,a in original[i].items()}
    scene.frame_end=153+26*(len(actions)-1)+24
    for n,name in enumerate(actions):
        start=153+26*n
        scene.timeline_markers.new(name,frame=start)
        for j in range(25):
            t=j/24
            cycle=2*m.pi*t
            step=m.sin(cycle)
            pulse=peak(t,.5,.43)
            sign=-1 if name.endswith('Right') else 1
            run=name.startswith(('Break','Juke')) or name=='Carry'
            pose=source(51+14*t if run else 135+16*t if name=='Drop' else 1)
            if name in ('Release','Set'):
                go=ramp(t,.12,.83) if name=='Release' else 0
                move('Hips',Matrix.Translation((.026*step,-.12*go,-.05+.11*go)))
                rotate('Spine',6-12*go,z=-12+24*go)
                rotate('Head',-7+8*go,z=12-24*go)
                foot(1,.155,-.17,.149)
                foot(-1,-.16,.24-.54*go,.149+.23*pulse)
                for s in (-1,1):
                    hand(s,(s*.27,-.17+s*(.17-.36*go),1.06+.18*s*go))
            elif run:
                bank=sign*pulse if name!='Carry' else 0
                cut=name.startswith('Break')
                shift=.095*bank
                move('Hips',Matrix.Translation((shift,0,-.082*abs(bank))))
                rotate('Spine',4,bank*13,bank*18)
                rotate('Head',-6,-bank*7,bank*19)
                if abs(bank)>.001:
                    # Keep the stance ankle at the authored contact height.
                    for s in (-1,1):
                        key=('Left' if s==1 else 'Right')+'Foot'
                        goal=pos(key)+V((-shift,.0,.082*abs(bank)))
                        goal.x+=s*.088*abs(bank)
                        solve([('Left' if s==1 else 'Right')+k for k in ('UpperLeg','LowerLeg','Foot')],goal,(.18*s,-1,0))
                        pivot(key,source(51+14*t)[key].to_quaternion()@pose[key].to_quaternion().inverted())
                if not cut:
                    c=pos('Chest')
                    hand(-1,c+V((-.17,-.21,-.04)),(.4,-.7,.55))
                    if bank:hand(1,(.34+.18*abs(bank),-.2,1.15+.14*step))
            elif name in ('Catch','HighCatch','LowCatch','Traffic','Pick','Swat'):
                high=name in ('HighCatch','Pick','Swat')
                low=name=='LowCatch'
                traffic=name=='Traffic'
                pick=name=='Pick'
                reach=ramp(t,.08,.50)
                secure=ramp(t,.52,.87)
                jump=.205*peak(t,.50,.29) if high else 0
                load=peak(t,.20,.2)+peak(t,.82,.17)
                move('Hips',Matrix.Translation((0,-.06*reach,jump+.09*pulse-.085*load-.13*pulse*low)))
                if pick:
                    # Attack the outside shoulder, turn away on the descent.
                    move('Hips',Matrix.Translation((.094*pulse,0,0)))
                    rotate('Hips',z=17*pulse-34*secure)
                    rotate('UpperChest',z=14*pulse-18*secure)
                if traffic:
                    move('Hips',Matrix.Translation((-.065*pulse,.065*secure,0)))
                    rotate('UpperChest',x=15*secure,z=18*secure)
                rotate('Spine',(-29 if high else 14 if low else -17)*pulse,z=12*pulse if traffic else 0)
                rotate('Head',(14 if high else -6)*pulse)
                for s in (-1,1):
                    foot(s,s*.215,.14*s,.149+jump*(1.15+.25*s))
                    if name=='Swat' and s==1:continue
                    goal=V((s*(.14 if traffic else .112),-.45,2.20 if high else .78 if low else 1.46))
                    if pick:
                        goal.x+=.34
                        goal.y+=.18
                        goal.z-=.074
                    if name=='Swat':goal=V((-.31+.6*secure,-.45,2.14-.86*secure))
                    else:goal=goal.lerp(V((s*.11-(.31 if pick else .105),-.15 if pick else -.27,1.18)),secure)
                    startHand=pos(('Left' if s==1 else 'Right')+'Hand')
                    hand(s,startHand.lerp(goal,reach),(-s*.52,-.74,(-.56 if low else .6)*(1-secure)))
            elif name.startswith('Flip'):
                open=ramp(t,.12,.82)
                move('Hips',Matrix.Translation((sign*.07*step,0,-.045*pulse)))
                rotate('Hips',z=sign*(44*open-20))
                rotate('Spine',-6,z=-sign*32*open)
                rotate('Head',z=-sign*20*open)
                for s in (-1,1):
                    q=t if s==sign else t-.39
                    foot(s,s*.205,.1*s+.27*ramp(q,0,.45),.15+.117*peak(q,.22,.22))
                    hand(s,(s*.36,-.22,.98+.19*open))
            elif name in ('Protect','Bull','Swim','Rip','Anchor'):
                defense=name in ('Bull','Swim','Rip')
                heavy=name in ('Bull','Anchor')
                strike=peak(t,.48,.32)
                move('Hips',Matrix.Translation((.037*step,-.075*strike if defense else .052*strike,-.107-.055*strike)))
                rotate('Spine',(4 if defense else -12)+(7 if defense else -7)*strike,
                       (-8 if defense else 4)*strike,(-33 if not heavy else -8)*step)
                rotate('Head',-5 if defense else 9,z=10*step)
                for s in (-1,1):
                    q=(t+(.5 if s<0 else 0))%1
                    foot(s,s*(.33 if not defense else .26),.115*s+.065*step,.149+.063*peak(q,.25,.24))
                    x=s*(.285 if defense else .176)
                    y=-.32-(.245 if defense else .20)*strike
                    z=1.14+.055*strike
                    if name=='Anchor':
                        y+=.055*strike
                        z+=.04*strike
                    if s==-1 and name=='Swim':
                        x-=.14*step
                        z+=.55*strike
                        y+=.21*step
                    if s==-1 and name=='Rip':
                        z+=-.36*peak(t,.3,.25)+.32*peak(t,.65,.27)
                        x+=.16*strike
                    hand(s,(x,y,z),(0,-.84,.53))
            else:
                throw=name=='Pass'
                coil=peak(t,.32,.32) if throw else 0
                fire=ramp(t,.36,.62) if throw else 0
                follow=ramp(t,.62,.93) if throw else 0
                if throw:
                    move('Hips',Matrix.Translation((.055*(fire-coil),-.139*fire,.06-.043*coil)))
                    foot(-1,-.205,.21,.15+.095*follow)
                    foot(1,.22,-.09-.23*ramp(t,.2,.48),.15+.08*peak(t,.3,.15))
                rotate('Spine',-21+16*follow,z=-18-23*coil+53*fire)
                rotate('Head',15-11*follow,z=15+16*coil-31*fire)
                ball=V((-.17,-.26,1.39+.018*step))
                if throw:
                    path=[(0,ball),(.32,V((-.46,.18,1.62))),(.48,V((-.48,.04,1.88))),
                          (.625,V((-.22,-.49,1.81))),(.8,V((.19,-.41,1.36))),(1,V((.27,-.27,1.02)))]
                    for (a,p),(b,q) in zip(path,path[1:]):
                        if a<=t<=b:
                            ball=p.lerp(q,ramp(t,a,b))
                            break
                hand(-1,ball,(.35,-.85,.35-follow),(-1,.35,-.18))
                hand(1,(.023+.31*coil,-.26-.21*coil,1.4-.25*fire))
            for p in bones:
                key=p.name
                local=rest[key].inverted()
                if p.parent:
                    parent=p.parent.name
                    local=local@rest[parent]@pose[parent].inverted()
                local=local@pose[key]
                q=local.to_quaternion()
                if p.rotation_quaternion.dot(q)<0:q.negate()
                p.rotation_quaternion=q
                p.keyframe_insert(data_path='rotation_quaternion',frame=start+j)
                if not p.parent:
                    p.location=local.translation
                    p.keyframe_insert(data_path='location',frame=start+j)
    scene.frame_set(1)
