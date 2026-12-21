"""Convert the supplied GPL Spitfire Mk Vb pilot mesh and retain its original SGI textures."""
from pathlib import Path
import ac3d, struct, numpy as np
root=Path(__file__).resolve().parents[1]
folder=root/'Models/spitfire/refit/Models'
parts=[p for p in ac3d.read(folder/'spitfireVb.ac')[1] if 'Pilot' in p['parents'] and p['name']!='Okygen-Tube']
skins=['Pilot_1.rgb','Pilot_2.rgb','Pilot_2n.rgb']
out=bytearray(b'FXP1')
def add(fmt,*data):out.extend(struct.pack('<'+fmt,*data))
for skin in skins:
    data=(folder/skin).read_bytes()
    add('i',len(data));out+=data
add('i',len(parts)+3)
for p in parts:
    name=p['name'].encode('ascii')
    add('B',len(name));out+=name
    tex=p['tex']
    add('b',skins.index(tex) if tex in skins else -1)
    v=p['vertices']
    # Origin at the pilot's eye. X right, Y up, Z through the windscreen.
    verts=np.column_stack((-v[:,2],v[:,1]-.515,3.804-v[:,0]))
    triangles=[]
    for _,indices,uv,_ in p['faces']:
        for j in range(1,len(indices)-1):
            triangles.extend([(*verts[indices[k]],*uv[k]) for k in (0,j+1,j)])
    add('i',len(triangles))
    out.extend(np.asarray(triangles,dtype='<f4').tobytes())
    print(p['name'],len(triangles)//3)
# Fit the newer aircraft with a curved hard shell, dark visor and cutouts for the mask.
def shell(name,visor):
    tag=name.encode()
    add('B',len(tag));out.extend(tag);add('b',-1)
    def point(i,j):
        t=i/36
        ang=(t-.5)*(2.47 if visor else 2*np.pi)
        q=j/14
        base=(.19-.46*np.cos(ang)**2 if visor else -.81+1.18*max(0,np.cos(ang))**2)
        elev=base+q*((.54 if visor else 1.569)-base)
        return ((.124 if visor else .118)*np.sin(ang)*np.cos(elev),
                -.018+(.139 if visor else .142)*np.sin(elev),
                -.159+(.170 if visor else .149)*np.cos(ang)*np.cos(elev),t,q)
    add('i',36*14*6)
    for i in range(36):
        for j in range(14):
            for a,b in [(0,0),(1,0),(1,1),(0,0),(1,1),(0,1)]:add('5f',*point(i+a,j+b))
shell('Flight shell',False)
shell('Sun visor',True)
# Corrugated oxygen tube connects the mask to the harness.
def hose(t):
    return np.array([-.105*t-.058*np.sin(np.pi*t),-.081-.49*t,-.016+.117*np.sin(np.pi*t)])
tag=b'Oxygen hose'
add('B',len(tag));out.extend(tag);add('b',-1)
add('i',90*10*6)
rings=[]
for j in range(91):
    t=j/90
    forward=hose(t+.0001)-hose(t-.0001);forward/=np.linalg.norm(forward)
    axis=np.cross(forward,[1,0,0]);axis/=np.linalg.norm(axis)
    side=np.cross(axis,forward)
    rings.append([(*list(hose(t)+(.015 if j%2==0 else .011)*(axis*np.cos(u)+side*np.sin(u))),0,0) for u in np.linspace(0,2*np.pi,11)])
for j in range(90):
    for i in range(10):
        for a,b in [(0,0),(1,0),(1,1),(0,0),(1,1),(0,1)]:add('5f',*rings[j+b][i+a])
(root/'Source/Assets/Pilot.bin').write_bytes(out)
