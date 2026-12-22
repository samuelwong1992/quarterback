"""Fit the MakeHuman clothing surface to the game's ten bone body rig."""
from pathlib import Path
import numpy as np
from math import cos, sin

# Bind pose in yards. Both arms are abducted to leave room under the pads.
ANGLE = .72
SHOULDER = .239
HIP = .11


def smooth(a,b,value):
    u = np.clip((value-a)/(b-a),0,1)
    return u*u*(3-2*u)


def subdivide(points, quads):
    # Share edge midpoints so there is no crease at the sagittal plane.
    edges = np.stack((quads,np.roll(quads,-1,axis=1)),axis=-1)
    unique, indices = np.unique(np.sort(edges.reshape(-1,2),axis=1),axis=0,return_inverse=True)
    mid = indices.reshape(quads.shape)+len(points)
    center = np.arange(len(quads))[:,None]+len(points)+len(unique)
    faces = np.stack([quads,mid,np.broadcast_to(center,quads.shape),np.roll(mid,1,axis=1)],axis=-1)
    mean = np.zeros_like(points)
    np.add.at(mean,edges[:,:,0],points[edges[:,:,1]])
    counts = np.bincount(quads.ravel(),minlength=len(points))
    points = .52*points+.48*mean/np.maximum(1,counts[:,None])
    return np.vstack([points,points[unique].mean(1),points[quads].mean(1)]),faces.reshape(-1,4)


def fit():
    with np.load(Path(__file__).with_name('athletic_fit.npz')) as source:
        p,quads = subdivide(source['points'].astype(float),source['faces'])
    x,y,z = p.T
    sign = np.where(x<0,-1,1)
    x = abs(x)
    arm = smooth(1.77,2.55,x)*smooth(6.53,5.32,y)*smooth(2,2.4,y)
    leg = smooth(1.75,.32,y)*smooth(.02,.52,x)
    torso = smooth(1.05,3.35,y)
    trunk = np.stack([x*.115,(y-1.15)*.105,(z-.21)*.115],axis=1)
    # Pads broaden the upper back and chest. Preserve the taper to the waist.
    pad = smooth(3.5,5.45,y)*smooth(7.15,6.04,y)
    trunk[:,0] *= 1+.09*pad
    trunk[:,1] += pad*.038*smooth(.75,2.3,x)
    trunk[:,2] *= 1.04+.23*pad
    # Flatten the plate over the sternum and extend the trapezius pads.
    h = trunk[:,1].copy()
    chest = smooth(.19,.38,h)*smooth(.62,.48,h)
    trunk[:,2] *= 1-.15*chest*(trunk[:,2]>0)
    trunk[:,2] += pad*.008
    trunk[:,0] *= 1+.105*smooth(.03,.18,h)*smooth(.41,.24,h)
    trunk[:,1] += .026*pad*smooth(.6,1.7,x)
    trunk[:,2] += np.sign(z-.21)*.028*smooth(.39,.54,h)*smooth(.69,.60,h)
    # Diagonal jersey folds gather near the belt and under the ribs.
    phi = np.arctan2(z-.2,p[:,0])
    folds = smooth(.075,.129,h)*smooth(.32,.156,h)
    wave = .009*np.sin(106*h+3*np.sin(phi*2)+.8*np.cos(6*phi))+.004*np.sin(177*h-4*phi)
    trunk[:,0] += np.abs(np.cos(phi))*wave*folds
    trunk[:,2] += np.sin(phi)*wave*folds
    # Convert the legs from the source's spread stance to a vertical bind.
    leg_y = np.interp(y,[-8.3,-7.46,-3.109,1.152,2],[-.96,-.87,-.46,0,.093])
    center = np.interp(y,[-7.46,-3.109,1.152],[1.964,1.525,1.098])
    depth = np.interp(y,[-7.46,-3.109,1.152],[.189,.308,-.038])
    width = np.interp(y,[-7.46,-5,-3,-1,1.15],[.127,.118,.116,.113,.112])
    legs = np.stack([HIP+(x-center)*width,leg_y,(z-depth)*.115],axis=1)
    # Thigh shells and knee pads sit over the quadriceps and patella.
    quad = np.exp(-((leg_y+.224)/.165)**2)
    patella = np.exp(-((leg_y+.46)/.071)**2)
    legs[:,0] += .007*quad+.008*patella-.005*smooth(-.45,-.61,leg_y)
    legs[:,0] += (legs[:,0]-HIP)*(.07*quad+.076*patella)
    legs[:,2] += .026*patella+.01*quad
    crease = np.exp(-((leg_y+.356)/.071)**2)*np.sin(140*leg_y+24*legs[:,0])
    legs[:,2] += .004*crease*np.sign(legs[:,2])
    legs[:,0] += .004*crease*np.sign(legs[:,0]-HIP)
    legs[:,2] -= .023*quad*smooth(.086,.14,legs[:,2])
    # Ease the quadriceps into the hip and reinforce the outer thigh panel.
    legs[:,0] += .012*np.exp(-((leg_y+.086)/.116)**2)*smooth(.14,.2,legs[:,0])
    guard = np.exp(-((leg_y+.211)/.122)**6-((legs[:,0]-.118)/.073)**6)
    legs[:,2] += .012*guard*smooth(.04,.11,legs[:,2])
    # Map the bent source arm into a straight bind, keeping the biceps, wrist
    # and forearm cross sections perpendicular to their respective bones.
    upper = np.stack([(x-1.882)*.753+(y-5.815)*.657,
                      (x-1.882)*.657-(y-5.815)*.753,z-.21],axis=1)
    delta = np.stack([x-3.553,y-3.899,z-.192],axis=1)
    along = np.array([1.33,-1.265,1.876])
    along /= np.linalg.norm(along)
    lateral = np.cross([.657,-.753,0],along)
    lateral /= np.linalg.norm(lateral)
    lower = delta@np.stack([lateral,along,np.cross(lateral,along)]).T
    # Positive local X points outwards, positive Z toward the palm side.
    lower[:,0] *= -1
    t = smooth(1.83,3.18,upper[:,1]+.62*(z-.21))
    dist = (1-t)*upper[:,1]*.126+t*(.32+lower[:,1]*.104)
    w = .131+.038*smooth(.22,.07,dist)-.015*smooth(.39,.57,dist)
    across = ((1-t)*upper[:,0]+t*lower[:,0])*w
    front = ((1-t)*upper[:,2]+t*lower[:,2])*w
    arms = np.stack([SHOULDER+dist*sin(ANGLE)+across*cos(ANGLE),
                     .49-dist*cos(ANGLE)+across*sin(ANGLE),front],axis=1)
    coords = trunk+(legs-trunk)*leg[:,None]+(arms-trunk)*arm[:,None]
    cap = np.exp(-((x-2.22)/.95)**4)*smooth(4.56,5.94,y)*smooth(6.76,6.43,y)
    coords[:,0] += .018*cap
    coords[:,1] -= .029*cap
    coords[:,2] += .035*cap*np.tanh(z*3)
    # Keep the foam broad over the deltoids but slope it away from the neck.
    coords[:,1] -= .015*smooth(1.32,2.25,x)*smooth(5.3,6.4,y)
    # Soften the transition from the rigid pads into the upper arm.
    coords[:,0] += .011*np.exp(-((coords[:,1]+.03)/.13)**2)*smooth(.115,.18,coords[:,0])*(1-arm)
    coords[:,0] *= sign
    neighbors = np.roll(quads,1,axis=1)
    count = np.maximum(1,np.bincount(quads.ravel(),minlength=len(p)))
    ease = (.62*cap+.24*smooth(.33,.53,coords[:,1])+.26*quad*leg
            +.19*arm*np.exp(-((dist-.32)/.085)**2))[:,None]
    for _ in range(3):
        avg = np.zeros_like(coords)
        np.add.at(avg,quads,coords[neighbors])
        coords += ease*(avg/count[:,None]-coords)
    # Ease across the waist and hold the top of the shoulder pad to the
    # chest, allowing the arms to swing under it without lifting the collar.
    leg *= smooth(.058,-.14,leg_y+.026*np.tanh(z*3))
    arm *= 1-.77*smooth(.419,.58,coords[:,1])
    # Hips, chest, then left and right thigh, shin, upper arm and forearm.
    weights = np.zeros((len(p),10))
    weights[:,0] = (1-torso)*(1-leg)*(1-arm)
    weights[:,1] = torso*(1-leg)*(1-arm)
    knee = smooth(.37,.55,-leg_y)
    elbow = smooth(.247,.393,dist)
    for side,base in [(-1,2),(1,6)]:
        on = sign==side
        weights[on,base:base+4] = np.stack([leg*(1-knee),leg*knee,arm*(1-elbow),arm*elbow],axis=1)[on]
    # Scalar coordinates for cutting the uniform at hems.
    height = coords[:,1]
    sleeve = np.where((x>1.88)&(y>2),dist,-.5)
    keep = (height>-.86)&(height<.697)&(sleeve<.592)
    quads = quads[keep[quads].all(axis=1)]
    # Extend the open collar edge of the source garment up under the jaw.
    edges = np.stack((quads,np.roll(quads,-1,axis=1)),axis=-1).reshape(-1,2)
    _,first,counts = np.unique(np.sort(edges,axis=1),axis=0,return_index=True,return_counts=True)
    boundary = edges[first[counts==1]]
    collar = boundary[height[boundary[:,0]]>.55]
    ring,indices = np.unique(collar,return_inverse=True)
    cap = coords[ring].copy()
    cap[:,1] = .73
    cap[:,2] = .016+(cap[:,2]-.016)*.91
    extension = np.column_stack((collar[:,::-1],len(coords)+indices.reshape(-1,2)))
    return (np.vstack((coords,cap)),np.vstack((quads,extension)),
            np.vstack((weights,weights[ring])),np.r_[sleeve,sleeve[ring]])


def panels():
    p,quads,w,sleeve = fit()
    height = p[:,1]
    # Clip adjacent polygons at identical interpolated points and carry bone
    # influences across the cut so contrasting fabrics stay sewn together.
    # Drop the center of the collar to form a V.
    collar = height + smooth(.4,.54,height)*(.061*smooth(.121,0,abs(p[:,0]))*smooth(.01,.12,p[:,2])-.09*smooth(.085,.156,abs(p[:,0])))
    # Outside seam on the pants, aligned with each leg instead of world X.
    seam = p[:,2]-.02+.045*smooth(-.22,-.4,height)
    seam = np.where(abs(p[:,0])>.135,seam,.25)
    loop = abs(p[:,0]) + .3*(p[:,2]<0)
    data = np.column_stack((p,w,loop,seam,sleeve,collar))
    groups = {}
    def add(poly, color):
        if color=='belt':
            cut(poly,-4,[(.026,'9EA7AF'),(.063,'111823'),(.078,'trim'),(.141,'111823'),
                         (.156,'trim'),(None,'111823')])
            return
        if color=='trousers' and abs(np.mean(poly,axis=0)[0])>.154:
            cut(poly,-3,[(-.019,'trim'),(-.014,'shirt'),(-.009,'trim'),(.012,'shirt'),(None,'trim')])
            return
        if color=='trousers':
            color='trim'
        verts,faces,seen = groups.setdefault(color,([],[],{}))
        ids = []
        for row in poly:
            key = tuple(np.round(row[:3],7))
            if key not in seen:
                seen[key] = len(verts)
                verts.append(row)
            ids.append(seen[key])
        for j in range(1,len(ids)-1):
            if len({ids[0],ids[j],ids[j+1]})==3:
                faces.append((ids[0],ids[j],ids[j+1]))

    def cut(poly,axis,bands):
        for value,color in bands:
            if value is None:
                add(poly,color)
                return
            low,high = [],[]
            a = poly[-1]
            for b in poly:
                if (a[axis]<value)!=(b[axis]<value):
                    point = a+(b-a)*((value-a[axis])/(b[axis]-a[axis]))
                    low.append(point)
                    high.append(point)
                (low if b[axis]<value else high).append(b)
                a = b
            if low:
                add(low,color)
            if not high:
                return
            poly = high

    for quad in quads:
        if sleeve[quad].mean()>.08:
            cut(data[quad],-2,[(.139,'shirt'),(.152,'print'),(.161,'shirt'),(.177,'print'),(.19,'shirt'),(None,'skin')])
        else:
            cut(data[quad],-1,[(-.67,'F2F5FA'),(-.654,'shirt'),(-.643,'F2F5FA'),
                              (-.605,'shirt'),(-.514,'F2F5FA'),(-.5,'shirt'),(.046,'trousers'),(.081,'belt'),
                              (.605,'shirt'),(.612,'print'),(.635,'111823'),(None,'skin')])
    for color,(verts,faces,_) in groups.items():
        points = np.array(verts)
        yield color,points[:,:3],np.array(faces),points[:,3:13]
