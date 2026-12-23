"""Bake football equipment and anatomy in Unity bone space (yards, +Z forward).
Run with Blender 4.3 in background mode. The game only needs the baked resource.
"""
from pathlib import Path
from io import BytesIO
import struct
import sys
sys.path.insert(0, str(Path(__file__).resolve().parent))
import athletic_fit
import numpy as np
from math import sin, cos, pi, sqrt

OUTPUT = Path(__file__).resolve().parents[1]/'Quarterback/Assets/Drive/Resources/Athletes.bytes'
parts = {}
weights = []
# Adult head and arm sections from MakeHuman hm08, fitted in joint space.
# See anatomy.md for the source and CC0 notice.
anatomy = np.load(Path(__file__).with_name('anatomy.npz'))


def anatomy_piece(name, color, side=1):
    points = anatomy[name].copy()
    points[:, 0] *= side
    faces = anatomy[name+'Faces']
    pieces.append((color, points, faces if side>0 else faces[:, ::-1]))

ink, white, metal = '111823', 'EEF4FC', '95A5B5'
shirt, trim, shell, skin, print_color = 'shirt', 'trim', 'shell', 'skin', 'print'
palette = [shirt, trim, shell, skin, print_color]


def part(name):
    global pieces
    pieces = parts[name] = []


def surface(color, rows, closed=True, caps=True):
    h, w = len(rows), len(rows[0])
    vertices = np.asarray(rows).reshape(-1, 3)
    faces = []
    for j in range(h-1):
        for i in range(w if closed else w-1):
            a, b = j*w+i, j*w+(i+1)%w
            faces.extend([(a, a+w, b+w), (b+w, b, a)])
    if caps:
        top = (h-1)*w
        for i in range(1, w-1):
            faces.extend([(0, i, i+1), (top, top+i+1, top+i)])
    pieces.append((color, vertices, np.array(faces)))


def profile(color, rings, x=0, n=20):
    surface(color, [[(x+w*cos(a), y, z+d*sin(a)) for a in np.arange(n)*(2*pi/n)]
                    for y, w, d, z in rings])


def oval(color, x, y, z, w, h, d, n=12):
    profile(color, [(y+h*sin(a), w*cos(a), d*cos(a), z)
                    for a in np.linspace(-1.51, 1.51, 9)], x, n)


def tube(color, radius, points, n=8):
    path = np.array(points, dtype=float)
    tangent = np.gradient(path, axis=0)
    tangent /= np.linalg.norm(tangent, axis=1)[:, None]
    u = np.eye(3)[np.argmin(abs(tangent[0]))]
    rows = []
    for p, t in zip(path, tangent):
        v = np.cross(u, t)
        v /= np.linalg.norm(v)
        u = np.cross(t, v)
        rows.append([p+radius*(u*cos(a)+v*sin(a)) for a in np.arange(n)*(2*pi/n)])
    surface(color, rows)


def facial_detail():
    """Linear tint, projected in helmet space, with neutral borders for mipmaps."""
    import bpy
    n = 768
    rng = np.random.default_rng(81)
    y,x = (np.indices((n,n))+.5)/n
    x = abs((x-.5)*.23)
    y = (y-.6)*.25
    def noise(scale):
        u,v = np.indices((n,n))/scale
        i,j = u.astype(int),v.astype(int)
        field = rng.normal(size=(n//scale+2,)*2)
        a,b = u-i,v-j
        return (1-a)*((1-b)*field[i,j]+b*field[i,j+1])+a*((1-b)*field[i+1,j]+b*field[i+1,j+1])
    pore,grain = noise(1),noise(3)
    mottling = .045*noise(13)+.028*noise(43)
    color = np.repeat((1+mottling+.05*pore+.025*grain)[:,:,None],3,axis=2)
    def blend(mask,tint):
        color[:] *= 1+np.clip(mask,0,1)[:,:,None]*(np.array(tint)-1)
    def spot(cx,cy,w,h):
        return np.exp(-((x-cx)/w)**2-((y-cy)/h)**2)
    def edge(d):
        return np.clip(.5+d/.002,0,1)
    blend(spot(.035,.004,.023,.014),(.47,.39,.36))
    blend(spot(.049,-.031,.021,.025)+spot(0,-.042,.016,.02),(1.09,.84,.77))
    blend(spot(.012,-.052,.006,.003),(.25,.16,.13))
    # Short whiskers, concentrated at the jaw and upper lip.
    beard = edge(-y-.092+np.maximum(0,x-.023)*.97+.0015*grain)
    beard = np.maximum(beard,spot(0,-.067,.027,.006))
    lips = np.exp(-(x/.028)**4-((y+.078+.001*np.cos(170*x))/.008)**4)
    blend(beard*(1-lips)*np.clip(.51+.24*pore+.14*grain,0,1),(.14,.22,.29))
    blend(lips,(.89,.53,.59))
    blend(spot(0,-.078,.029,.0016),(.38,.28,.25))
    # Broken hairline and uneven edges keep the brow and grease paint soft.
    t = (x-.013)/.054
    brow = .018+.007*np.sin(3*t)+.00055*grain
    blend(edge(t*.032)*edge((1-t)*.032)*edge(.005*(1-t*t)-abs(y-brow))*
          (.89+.14*pore),(.065,.055,.045))
    paint = (abs((x-.041)/.022)**5+abs((y+.014-.095*(x-.04))/.005)**4)
    blend(np.clip(1.55-paint+.21*grain,0,1)*(.97+.03*pore),(.03,.046,.065))
    image = bpy.data.images.new('FaceDetail',n,n,alpha=False)
    image.colorspace_settings.name = 'Non-Color'
    pixels = np.ones((n,n,4),dtype='f4')
    pixels[:,:,:3] = np.clip(color*.5,0,1)
    image.pixels.foreach_set(pixels.ravel())
    image.filepath_raw = str(OUTPUT.with_name('FaceDetail.png'))
    image.file_format = 'PNG'
    image.save()


def helmet(shape):
    part(f'helmet{shape}')
    # Recess the front below the brow so the cheek pads frame a real opening.
    rings = [(-.126,.124,.133,-.022,1.28),(-.097,.150,.164,-.012,1.22),
             (-.035,.159,.183,-.005,1.19),(.042,.161,.192,0,1.12),
             (.061,.160,.196,0,.91),(.063,.160,.196,0,0),
             (.083,.157,.192,0,0),(.103,.15,.181,-.003,0),(.122,.14,.167,-.006,0),
             (.143,.125,.149,-.008,0),
             (.161,.107,.125,-.01,0),(.175,.087,.104,-.01,0),(.186,.063,.079,-.01,0),
             (.195,.019,.025,-.01,0),(.196,.001,.001,-.01,0)]
    rows = [[(w*sin(a),y,z+d*cos(a)) for a in np.linspace(2*pi-gap,gap,41)]
            for y,w,d,z,gap in rings]
    surface(shell, rows, False, False)
    # Crown tape runs from the rear bumper over the dome to the front lip.
    stripe = [(y,z-d-.002) for y,w,d,z,g in rings[:-1]]
    stripe += [(y,z+d+.002) for y,w,d,z,g in rings[-2:4:-1]]
    surface(white, [[(x,y,z) for x in (-.015,.015)] for y,z in stripe], False, False)
    tube(ink,.005,[(.156*sin(a),.06,.192*cos(a)) for a in np.linspace(-1,1,17)])
    oval(ink,0,.009,-.039,.148,.163,.12,22)
    anatomy_piece(f'head{shape+1}', skin)
    # Narrow the eyelid opening for a focused expression.
    face = pieces[-1][1]
    x,y,z = face.T
    lids = np.exp(-((abs(x)-.036)/.018)**4-((y-.004)/.01)**2)
    y -= (y-.004)*lids*.29
    eye_x,eye_y,eye_z = anatomy[f'eye{shape+1}']
    oval(white,0,-.124,.14,.07,.028,.043)
    # Front bumper, mounting clips and recessed face mask bolts.
    tube(white,.010,[(.157*sin(a),.071,.193*cos(a)) for a in np.linspace(-.31,.31,13)])
    for x in (-.029,.029):
        tube(ink,.006,[(x,.08,.195),(x,.064,.199),(x,.055,.195)])
        oval(metal,x,.071,.205,.004,.004,.002)
    for s in (-1,1):
        x = s*eye_x
        oval('BBA999',x,eye_y,eye_z,.018,.017,.019,20)
        oval('462E20',x,eye_y,eye_z+.018,.007,.007,.002)
        oval('130F0F',x,eye_y,eye_z+.019,.003,.003,.002)
        oval('E6EAEB',x+.002,eye_y+.002,eye_z+.021,.0011,.0011,.0006,8)
        oval(ink,s*.114,-.033,.062,.032,.076,.061)
        oval(shell,s*.138,-.054,.014,.026,.069,.077)
        oval(ink,s*.162,-.039,.008,.004,.021,.021)
        oval(metal,s*.155,.025,.069,.009,.012,.012)
        tube(white,.009,[(s*.15,.019,.071),(s*.131,-.074,.104),(s*.059,-.12,.155)])
        tube(white,.008,[(s*.142,-.081,-.025),(s*.126,-.104,.057),(s*.06,-.13,.15)])
        for y,z in [(.124,.069),(.145,.04),(.13,-.06)]:
            vent = []
            for t in np.linspace(-1,1,9):
                zz = z+t*.018
                row = []
                for yy in (y-s*.004*sqrt(1.01-t*t),y+s*.004*sqrt(1.01-t*t)):
                    w,d,center = section([r[:4] for r in rings],yy)
                    row.append((s*(w*sqrt(1-((zz-center)/d)**2)+.0008),yy,zz))
                vent.append(row[::-1])
            surface(ink,vent,False,False)
        tube(ink,.007,[(s*.151,.024,.079),(s*.145,-.036,.158),(s*.137,-.089,.152),(s*.113,-.122,.176)])
        tube(ink,.006,[(s*.075,-.041,.221),(s*.078,-.095,.218),(s*.073,-.134,.209)])
    for y,z in [(-.045,.241),(-.102,.239),(-.139,.228)]:
        tube(ink,.007,[(.151*sin(a),y+.038*(1-cos(a)),z-.152*(1-cos(a)))
                        for a in np.linspace(-1.43,1.43,19)])


def section(rings,y):
    return [np.interp(y,np.array(rings)[:,0],np.array(rings)[:,j]) for j in (1,2,3)]


def numbers(garment):
    # Sample the actual shirt, including the padding on the front and back.
    from mathutils.bvhtree import BVHTree
    _,points,faces = next(piece for piece in garment if piece[0]==shirt)
    tree = BVHTree.FromPolygons(points.tolist(),faces.tolist(),all_triangles=True)
    def project(x,y,front):
        hit = tree.ray_cast((x,y,.45*front),(0,0,-front))[0]
        return (x,y,hit.z+.002*front)

    # Raised athletic block numerals follow the same curved panels as the jersey.
    digits = ['111101101101111','010110010010111','111001111100111','111001111001111',
              '101101111001001','111100111001111','111100111101111','111001001001001',
              '111101111101111','111101111001111']
    for digit,bits in enumerate(digits):
        for side in (-1,1):
            part(f'{digit}/{side}')
            for i,bit in enumerate(bits):
                if bit=='0':
                    continue
                x0 = (i%3-1.5)*.037+side*.065
                y0 = .295+(4-i//3)*.043
                for front in (-1,1):
                    rows = []
                    # Bevel the four outer corners of the varsity lettering.
                    y1 = y0+.043
                    cuts = np.linspace(y0,y1,6)
                    for y in sorted(set(cuts)):
                        bevel = max(.307-y,y-.498,0) if digit!=1 else 0
                        left = x0+(bevel if i%3==0 else 0)
                        right = x0+.037-(bevel if i%3==2 else 0)
                        rows.append([project(-front*x,y,front) for x in (left,(left+right)/2,right)])
                    surface(print_color,rows,False,False)


def equipment():
    for side in (-1,1):
        part(f'glove{side}')
        anatomy_piece('hand',white,side)
        # Curl the distal fingers towards the palm, leaving the thumb free.
        hand = pieces[-1][1]
        flex = np.clip((-hand[:,1]-.352)/.097,0,1)**2
        hand[:,0] -= .034*side*flex
        hand[:,1] += .031*flex
        profile(ink,[(-.299,.045,.051,0),(-.236,.047,.05,0)])
        profile(white,[(-.285,.047,.053,0),(-.256,.049,.054,0)])
        profile(trim,[(-.259,.05,.055,0),(-.25,.05,.054,0)])
    part('boot')
    profile(ink,[(-.499,.079,.169,.077),(-.481,.081,.174,.078),(-.463,.08,.167,.074),
                 (-.444,.075,.146,.056),(-.419,.069,.108,.022),(-.38,.062,.079,0),(-.361,.06,.075,0)])
    profile(shirt,[(-.504,.078,.166,.077),(-.49,.082,.174,.077)])
    for s in (-1,1):
        for z in (-.035,.11,.19):
            profile(metal,[(-.517,.011,.012,z),(-.501,.015,.016,z)],s*.044,8)
        tube(trim,.006,[(s*.066,-.412,-.014),(s*.079,-.473,.083),(s*.069,-.46,.145)])
    for j in range(5):
        tube(white,.004,[(x,-.393-j*.013,.089+j*.024-abs(x)*.32) for x in (-.033,0,.033)])


def build():
    parts.clear()
    for shape in (-1,0,1):
        helmet(shape)
        for _,points,_ in pieces:
            points *= [.84,.865,.86]
    part('body')
    weights.clear()
    for color,points,faces,influences in athletic_fit.panels():
        pieces.append((color,points,faces))
        weights.append(influences)
    numbers(pieces)
    equipment()
    for _,points,_ in parts['boot']:
        points *= [.86,1,.86]
    return parts


def occlusion(group):
    # Cosine-weighted visibility on each rigid part. The bias avoids self-hits
    # on nearly coplanar panels and the finite radius keeps the face readable.
    from mathutils import Vector
    from mathutils.bvhtree import BVHTree
    verts, faces = [], []
    for _,v,f in group:
        faces.extend((f+len(verts)).tolist())
        verts.extend(v.tolist())
    tree = BVHTree.FromPolygons(verts,faces,all_triangles=True)
    triangles = np.array(faces)
    positions = np.asarray(verts)
    a,b,c = positions[triangles].transpose(1,0,2)
    normals = np.zeros_like(positions)
    np.add.at(normals,triangles.ravel(),np.repeat(np.cross(b-a,c-a),3,axis=0))
    normals /= np.maximum(1e-10,np.linalg.norm(normals,axis=1,keepdims=True))
    rays = []
    for i in range(32):
        r = sqrt((i+.5)/32)
        rays.append(Vector((r*cos(i*2.4),r*sin(i*2.4),sqrt(1-r*r))))
    result = bytearray()
    for p,n in zip(verts,normals):
        normal = Vector(n)
        origin = Vector(p)+.0015*normal
        frame = normal.to_track_quat('Z','Y')
        hits = sum(tree.ray_cast(origin,frame@ray,.09)[0] is not None for ray in rays)
        result.append(round(255*hits/len(rays)))
    return result


def bake():
    with BytesIO() as out:
        out.write(b'QB03')
        for name, pieces in build().items():
            out.write(struct.pack('<B',len(name))+name.encode()+struct.pack('<H',len(pieces)))
            shade = occlusion(pieces)
            offset = 0
            for j,(color,vertices,faces) in enumerate(pieces):
                assert np.isfinite(vertices).all() and faces.max()<len(vertices)
                tag = palette.index(color)+1 if color in palette else 0
                rgb = bytes(3) if tag else bytes.fromhex(color)
                out.write(struct.pack('<B3sHH',tag,rgb,len(vertices),len(faces)))
                out.write(vertices.astype('<f4').tobytes())
                out.write(shade[offset:offset+len(vertices)])
                if name=='body':
                    # Highest influence first, four byte indices and four UNorm8 weights.
                    values = weights[j]
                    assert np.max(np.count_nonzero(values,axis=1))<=4
                    ids = np.argsort(-values,axis=1)[:,:4]
                    fractions = np.rint(np.take_along_axis(values,ids,axis=1)*255)
                    fractions[:,0] += 255-fractions.sum(axis=1)
                    out.write(np.column_stack((ids,fractions)).astype('u1').tobytes())
                offset += len(vertices)
                out.write(faces.astype('<u2').tobytes())
        OUTPUT.write_bytes(out.getvalue())


if __name__ == '__main__':
    facial_detail()
    bake()
