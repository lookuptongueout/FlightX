"""Bake pitch, roll and yaw hinges into the original v1.8.22 FLX7 meshes.
Run with Python + numpy, passing the pristine v1.8.22 checkout as the argument.
Coordinates are metres in aircraft space (+X right, +Y up, +Z nose).
"""
from collections import Counter
import gzip
import io
import json
from pathlib import Path
import struct
import sys
import numpy as np

# Wing, tail and fin. Station range, hinge Z at endpoints.
PLAN={
'f15':[(4,5.65,-4.3,-5),(1.86,4.28,-7.54,-8.17),(-.65,1.74,-7.6,-8.22)],
'a10':[(5.45,8.05,-.96,-.82),(.51,2.8,-7.34,-7.34),(.42,2.39,-6.98,-7.24)],
'f16':[(1.43,4.51,-2.92,-3.04),(1.03,2.73,-5.98,-6.42),(.29,2.18,-5.58,-6.81)],
'f22':[(4.32,6.76,-4.27,-3.78),(1.58,4.55,-7.25,-7.83),(-.59,1.95,-6.37,-5.34)],
'c130j':[(9.1,12.75,.67,1.03),(.86,4.94,-7.73,-7.73),(-.64,3.52,-7.59,-7.59)],
'kc135':[(9.42,12.83,-2.15,-4.12),(.65,4.43,-11.07,-12.07),(-.54,3.23,-10.08,-11.31)],
'su27':[(4.18,6.84,-4.29,-5.18),(1.99,4.52,-6.71,-7.85),(-.81,1.97,-5.75,-6.24)],
'mig29':[(3.63,4.72,-4.12,-4.53),(1.7,3.72,-6.67,-7.79),(.19,1.99,-6.42,-6.72)],
'su25':[(4.52,6.77,-1.62,-1.8),(.42,2.9,-5.96,-6.02),(.13,2.19,-5.47,-5.78)],
'su57':[(4.79,6.77,-5.06,-4.66),(2.68,4.85,-6.91,-7.66),(-.13,1.61,-6.09,-6.51)],
'tu22':[(4.72,7.39,-6.63,-8.92),(1.05,3.04,-11.18,-13.24),(.63,3.08,-10.68,-12.31)],
'tu95':[(10.88,13.54,-1.65,-2.66),(.42,4.06,-11.52,-14.05),(.12,3.62,-12.57,-13.73)],
'c172':[(2.55,5.32,.73,1.01),(.08,1.56,-3.21,-3.21),(-.21,1.25,-3.11,-3.68),(.62,2.55,.72,.73)],
'c208':[(4,5.93,.61,.62),(.16,2.38,-4.02,-4.02),(.03,1.59,-4,-4.26)],
'spitfire':[(2.62,4.98,.82,1.30),(.14,2.07,-4.20,-4.20),(-.55,1.12,-4.38,-4.38)],
}
# Height at hinge ends (lateral offset for fins), half-thickness, max chord.
BANDS = {
    'f15':[(-1.13,-1.19,.11,1.3),(-1.46,-1.49,.15,2.3),(1.725,1.725,.10,1.35)],
    'a10':[(.07,.26,.23,1.1),(.14,.14,.14,1.1),(2.96,2.96,.17,1.4)],
    'f16':[(-.92,-.93,.12,1.25),(-.88,-.90,.11,1.8),(0,0,.12,1.45)],
    'f22':[(-.98,-1.16,.16,1.35),(-.92,-.95,.23,2.4),(1.51,2.89,.20,1.55)],
    'c130j':[(-.70,-.52,.16,1.45),(-.80,-.80,.15,2.2),(0,0,.21,1.85)],
    'kc135':[(-1.52,-1.06,.17,1.55),(-1.34,-.79,.23,1.5),(0,0,.25,1.15)],
    'su27':[(-.96,-.93,.11,1.25),(-1.54,-1.54,.12,2.9),(1.775,1.79,.12,1.65)],
    'mig29':[(-.375,-.45,.09,1.3),(-.43,-.55,.1,2.15),(1.68,1.865,.11,1.15)],
    'su25':[(-.37,-.48,.13,1.35),(-.31,-.14,.12,1.6),(0,0,.1,1.65)],
    'su57':[(-.71,-.72,.14,1.2),(-.69,-.68,.12,2.7),(2.72,3.54,.15,1.6)],
    'tu22':[(-1.63,-1.79,.15,1.22),(-1.37,-1.30,.17,2.35),(0,0,.14,1.8)],
    'tu95':[(-1.26,-1.24,.1,1.1),(-.32,-.46,.13,1.7),(0,0,.15,1.25)],
    'c172':[(.61,.715,.1,.5),(-.05,-.05,.1,.6),(0,0,.15,1.1),(.49,.61,.1,.5)],
    'c208':[(.28,.33,.1,.7),(-.06,-.04,.10,.7),(0,0,.1,.85)],
    'spitfire':[(-.87,-.68,.12,.82),(-.026,-.026,.09,.85),(0,0,.1,.85)]
}

# Source part indices exclude ordnance, gear, propellers, cockpit and glass.
PARTS = {
    'f15': [2,3], 'a10':[5], 'f16':[0,1,2,3], 'f22':[8,9,10,11,12],
    'c130j':[5,10,15,21,25,26,28,61,66,67,74], 'kc135':[13,19,20,21,22,23],
    'su27':[0,1], 'mig29':[9,10,11], 'su25':[4], 'su57':[0,1,2,3,18],
    'tu22':[22,23,24,25,31], 'tu95':[13,14,2,0], 'c172':[24,13,2,23],
    'c208':[1,2,3,4], 'spitfire':[1,2]
}

TWIN = {'f15','a10','f22','su27','mig29','su57'}
SURFACES = [('aileron',1), ('elevator',4), ('rudder',3), ('flap',10)]


def hinge(key, j, side):
    s0,s1,z0,z1 = PLAN[key][j]
    h0,h1,width,depth = BANDS[key][j]
    x,y,z = np.eye(3)
    if j == 2:
        station, thickness = y, x
        h0 *= side
        h1 *= side
    else:
        station, thickness = side*x, y
    pivot = s0*station + h0*thickness + z0*z
    delta = (s1-s0)*station + (h1-h0)*thickness + (z1-z0)*z
    axis = delta / np.linalg.norm(delta)
    if j != 2:
        axis *= side
    up = thickness - station*(h1-h0)/(s1-s0)
    forward = z - station*(z1-z0)/(s1-s0)
    normals = np.array([forward, -station, station, -forward, up, -up])
    limits = normals @ pivot + [0,0,s1-s0,depth,width,width]
    return pivot, axis, normals, limits


def bisect(poly, normal, limit):
    inside, outside = [], []
    last = poly[-1]
    a = last[:3] @ normal - limit
    for vertex in poly:
        b = vertex[:3] @ normal - limit
        if (a > 0) != (b > 0):
            # Interpolate normal and UV with position, preserving texture seams.
            cross = last + (vertex-last)*(a/(a-b))
            inside.append(cross)
            outside.append(cross)
        (inside if b <= 0 else outside).append(vertex)
        last, a = vertex, b
    return inside, outside


def fan(poly):
    return [(poly[0],poly[i-1],poly[i]) for i in range(2,len(poly))]


def triangles(items):
    t = np.asarray(items, dtype='<f4').reshape(-1,3,8)
    a,b,c = t[:,:,:3].transpose(1,0,2)
    return t[np.linalg.norm(np.cross(b-a,c-a), axis=1)>1e-10]


def cut(t, normals, limits):
    # Partition, never duplicate, a triangle that straddles a hinge or tip.
    dist = t[:,:,:3] @ normals.T - limits
    inside = (dist <= 0).all((1,2))
    outside = (dist > 0).all(1).any(1)
    fixed, moving = [], []
    for tri in t[~(inside | outside)]:
        poly = tri.astype(float)
        rejected = []
        for normal, limit in zip(normals, limits):
            poly, rest = bisect(poly,normal,limit)
            rejected.extend(fan(rest))
            if len(poly)<3:
                break
        if len(poly)<3:
            fixed.append(tri)
        else:
            fixed.extend(rejected)
            moving.extend(fan(poly))
    return (np.concatenate([t[outside], triangles(fixed)]),
            np.concatenate([t[inside], triangles(moving)]))


def area(t):
    a,b,c = t[:,:,:3].astype(float).transpose(1,0,2)
    return np.linalg.norm(np.cross(b-a,c-a), axis=1).sum()/2


def seal(piece, normals, limits):
    """Close the exposed cuts from each skin edge to the local mid-plane."""
    faces = []
    for normal, limit in zip(normals[:3], limits[:3]):
        on = abs(piece[:,:,:3] @ normal-limit) < 2e-6
        for tri, mask in zip(piece[on.sum(1)==2], on[on.sum(1)==2]):
            a,b = tri[mask]
            if not mask[1]:
                a,b = b,a
            ends = np.array([a,b])
            # Project along the thickness axis, leaving station and chord intact.
            h = normals[4]
            ends[:,1 if h[1]==1 else 0] -= ends[:,:3] @ h - (limits[4]-limits[5])/2
            faces.extend([(b,a,ends[0]),(b,ends[0],ends[1])])
    cap = triangles(faces)
    a,b,c = cap[:,:,:3].transpose(1,0,2)
    n = np.cross(b-a,c-a)
    cap[:,:,3:6] = (n / np.linalg.norm(n,axis=1)[:,None])[:,None,:]
    return cap


def rig(key, raw):
    f = io.BytesIO(raw)
    def integer():
        return struct.unpack('<i', f.read(4))[0]
    def blob():
        return f.read(integer())
    assert f.read(4)==b'FLX7'
    f.read(36+48+16)
    f.read(16*integer())
    for _ in range(integer()):
        blob()
        blob()
    header = raw[:f.tell()]
    parts = []
    roles = Counter()
    count = 0
    spans = Counter()
    for i in range(integer()):
        start = f.tell()
        name = blob()
        role,side,texture = struct.unpack('<3i',f.read(12))
        color = f.read(12)
        origin = np.frombuffer(f.read(12),'<f4')
        axis = f.read(12)
        if integer():
            f.read(700)
        n = integer()
        vertices = f.read(n*32)
        if i not in PARTS[key]:
            parts.append(raw[start:f.tell()])
            roles[role] += 1
            count += n//3
            continue
        assert role == 0 and not name.startswith((b'deck20_',b'pilot_'))
        skin = np.frombuffer(vertices,'<f4').reshape(-1,3,8).copy()
        skin[:,:,:3] += origin
        original = area(skin)
        chunks = []
        caps = []
        for j in range(len(PLAN[key])):
            label, kind = SURFACES[j]
            for sign in ([0] if j==2 and key not in TWIN else [-1,1]):
                pivot, direction, planes, limits = hinge(key,j,sign)
                if key=='c172':
                    # The Skyhawk already includes complete separate skins.
                    if PARTS[key][j] != i:
                        continue
                    mask = skin[:,:,0].mean(1)*sign >= 0
                    remain, piece = skin[~mask], skin[mask]
                else:
                    remain, piece = cut(skin,planes,limits)
                if len(piece)==0 or area(piece)<1e-6:
                    continue
                skin = remain
                spans[kind,sign] += area(piece)
                prefix = 'outer20_' if name.startswith(b'outer20_') else ''
                if key != 'c172':
                    caps.append(seal(piece,planes,limits))
                chunks.append((f'{prefix}{label}_{sign}_{i}'.encode(),kind,sign,pivot,direction,piece))
        assert abs(original-area(skin)-sum(area(p[-1]) for p in chunks)) < .0002, (key,i)
        if caps:
            for idx, cap in enumerate(caps):
                *meta, piece = chunks[idx]
                chunks[idx] = (*meta,np.concatenate([piece,cap]))
                cap[:,:,3:6] *= -1
            skin = np.concatenate([skin]+[cap[:,::-1] for cap in caps])
        chunks.insert(0,(name,role,side,origin,np.frombuffer(axis,'<f4'),skin))
        for label,kind,sign,pivot,direction,mesh in chunks:
            mesh[:,:,:3] -= pivot
            for offset in range(0,len(mesh),21845):
                batch = mesh[offset:offset+21845]
                parts.append(struct.pack('<i',len(label))+label+struct.pack('<3i',kind,sign,texture)
                             + color + struct.pack('<6fii',*pivot,*direction,0,3*len(batch))+batch.tobytes())
                roles[kind] += 1
                count += len(batch)
    assert not f.read(1)
    for kind in [1,4,3]:
        if kind==3 and key not in TWIN:
            assert spans[kind,0]>.03, (key,spans)
        else:
            left,right = spans[kind,-1],spans[kind,1]
            assert min(left,right)>.03 and .80 < left/right < 1.25, (key,spans)
    print(key, 'moving skin area', ' '.join(f'{spans[k,s]:.3f}' for k,s in sorted(spans)))
    return header+struct.pack('<i',len(parts))+b''.join(parts), roles, count


def main(source):
    root = Path(__file__).resolve().parents[1]
    catalog = json.loads((source/'FleetGeometry.json').read_text(encoding='utf8'))
    for entry in catalog:
        key = entry['key']
        if key not in PLAN:
            continue
        path = Path('Source/Assets/Fleet')/(key+'.flx')
        assert 1 <= entry['id'] <= 21 and not entry['authoredControlParts']
        raw, roles, count = rig(key,gzip.decompress((source/path).read_bytes()))
        data = gzip.compress(raw,3,mtime=0)
        (root/path).write_bytes(data)
        entry.update(triangles=count, parts=sum(roles.values()), compressed=len(data),
                     roles=dict(sorted(roles.items())), authoredControlParts=sum(roles[r] for _,r in SURFACES))
        entry['rigSources'].append('FlightX 1.8.23 control hinges on supplied skin')
    (root/'FleetGeometry.json').write_bytes((json.dumps(catalog,indent=2,ensure_ascii=False)+'\n').encode())


if __name__=='__main__':
    main(Path(sys.argv[1]))
