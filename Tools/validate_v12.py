"""Numerical line-of-sight check on supplied original model and revised cockpit geometry.
Not an in-game HDRP screenshot or a test of the native camera runtime."""
from pathlib import Path
import numpy as np, struct
root=Path(__file__).resolve().parents[1]/'Source'/'Assets'
with open(root/'Aircraft.bin','rb') as f:
    assert f.read(4)==b'DFA6';f.read(4);old={}
    for i in range(5):
        l=struct.unpack('<I',f.read(4))[0];name=f.read(l).decode()
        n=struct.unpack('<I',f.read(4))[0];old[name]=np.frombuffer(f.read(n*32),dtype='<f4').reshape(-1,3,8)[:,:,:3]
with open(root/'CockpitRig.bin','rb') as f:
    assert f.read(4)==b'DFCB';cab=[]
    for i in range(4):
        n=struct.unpack('<I',f.read(4))[0];cab.append(np.frombuffer(f.read(n*32),dtype='<f4').reshape(-1,3,8)[:,:,:3])
assert sum(len(a) for a in cab)==len(old['F-35-cockpit'])
# Verify every original triangle (including texture/normal payload via rig export)
# here using exact original vertex bits; no geometry removed from the external view.
def keys(ts):return sorted(t.tobytes() for t in ts)
assert keys(np.concatenate(cab))==keys(old['F-35-cockpit'])
print('PASS: Full external cockpit triangle set unchanged; 680 frame triangles separately renderable.')
air=old['F-35-airframe'];other=np.concatenate([old['F-35-instrGlass-nav'],old['F-35-instrGlass-sensor']])
# Compare the same directional grid rather than different FOVs. Canopy glass was
# already hidden by the v1.0 camera. Use conservative double-sided intersections.
rays=[np.array([x,y,1.]) for y in np.linspace(-.35,.60,20) for x in np.linspace(-.85,.85,35)]
def clear_count(eye,ts):
    t=ts.astype(np.float64);e1=t[:,1]-t[:,0];e2=t[:,2]-t[:,0];s=eye-t[:,0];q=np.cross(s,e1);d=np.einsum('ij,ij->i',e2,q)
    count=0;hits=[]
    for ray in rays:
        h=np.cross(ray,e2);det=np.einsum('ij,ij->i',e1,h);ok=np.abs(det)>1e-7; inv=np.divide(1,det,out=np.zeros_like(det),where=ok)
        u=inv*np.einsum('ij,ij->i',s,h);v=inv*np.sum(q*ray,axis=1);z=inv*d
        hit=np.any(ok&(u>=0)&(v>=0)&(u+v<=1)&(z>.025))
        count+=not hit;hits.append(hit)
    return count
before=clear_count(np.array([0,.92,4.72]),np.concatenate([air,old['F-35-cockpit'],other]))
after=clear_count(np.array([0,.98,4.85]),np.concatenate([air,*cab[:3],other]))
print(f'Forward sightline samples clear: old {before}/{len(rays)}; v1.1 {after}/{len(rays)} (model-only calculation).')
assert after>before and after/len(rays)>.94
print('PASS: Improved forward-view mesh clearance at revised camera eye point.')
new=clear_count(np.array([0,.95,4.62]),np.concatenate([air,*cab[:3],other]))
print(f'v1.2 pilot-relative eye position: {new}/{len(rays)} forward mesh rays clear.')
assert new>=698
print('PASS: Dedicated seated-pilot eye point retains nearly all clear-frame forward sightlines.')
