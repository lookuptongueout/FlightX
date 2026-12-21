"""Build rigid landing gear + independently hinged closed-door panels from DFG4.
Retains all non-door deployed triangles, and clips the original closed doors at
panel seams. Coordinates and UVs/normals remain in original body space.
"""
import struct,sys,collections
from pathlib import Path
import numpy as np
src,dst=map(Path,sys.argv[1:3])
with src.open('rb') as f:
    assert f.read(4)==b'DFG4';assert struct.unpack('<I',f.read(4))[0]==4
    data=[]
    for i in range(4):
        n=struct.unpack('<I',f.read(4))[0]
        data.append(np.frombuffer(f.read(n*32),dtype='<f4').copy().reshape(-1,3,8))
def islands(a):
    p=list(range(len(a)));coords={}
    def root(i):
        while p[i]!=i:p[i]=p[p[i]];i=p[i]
        return i
    for i,t in enumerate(a):
        for v in t:
            k=tuple(np.round(v[:3],4))
            if k in coords:p[root(i)]=root(coords[k])
            else:coords[k]=i
    d=collections.defaultdict(list)
    for i,t in enumerate(a):d[root(i)].append(t)
    return [np.array(v) for v in d.values()]
groups=[]
# Remove exactly the large open-door islands of the deployed mesh. Structural
# actuators/struts and tires are not discarded. Use bounding and triangle count
# checks so this cannot silently strip any other original component.
expected=[{228,224,210},{216,166},{216,166}]
for i,a in enumerate(data[:3]):
    keep=[];removed=[]
    for ts in islands(a):
        xyz=ts.reshape(-1,8)[:,:3];lo=xyz.min(0);hi=xyz.max(0);mid=(lo+hi)/2;size=hi-lo
        door=(len(ts) in expected[i] and size[2]>.9 and size[1]<.9 and
              (i==0 and mid[2]>2.5 or i!=0 and abs(mid[0])>1.5))
        if door:removed.append(len(ts))
        else:keep.append(ts)
    assert set(removed)==expected[i],(i,removed)
    groups.append(np.concatenate(keep))
    print('Gear',i,'kept',len(groups[-1]),'removed open door triangles',sum(removed))
# Split closed doors by planes. Intersections interpolate UV and normal.
def clip_poly(poly,axis,cut,positive):
    out=[]
    for i,v in enumerate(poly):
        u=poly[i-1];a=(u[axis]-cut)*(1 if positive else -1);b=(v[axis]-cut)*(1 if positive else -1)
        if (a<0)!=(b<0):
            w=u+(v-u)*(a/(a-b));w[axis]=cut
            normal=w[3:6];length=np.linalg.norm(normal)
            if length>1e-6:w[3:6]=normal/length
            out.append(w)
        if b>=0:out.append(v)
    return out
def part(a,planes):
    out=[]
    for tri in a:
        poly=list(tri)
        for ax,cut,positive in planes:
            if not poly:break
            poly=clip_poly(poly,ax,cut,positive)
        for i in range(1,len(poly)-1):
            v=np.array([poly[0],poly[i],poly[i+1]])
            if np.linalg.norm(np.cross(v[1,:3]-v[0,:3],v[2,:3]-v[0,:3]))>1e-9:out.append(v)
    return np.array(out,dtype='<f4')
closed=islands(data[3]);assert len(closed)==3
nose=next(x for x in closed if abs(x[:,:,0].mean())<1)
left=next(x for x in closed if x[:,:,0].mean()<-1)
right=next(x for x in closed if x[:,:,0].mean()>1)
# Aft nose flap and two front longitudinal doors; split each main bay into
# its original forward and aft door regions at the deployed-panel seam.
doors=[part(nose,[(2,3.61,False)]),
       part(nose,[(2,3.61,True),(0,0,False)]),
       part(nose,[(2,3.61,True),(0,0,True)]),
       part(left,[(2,-1.57,False)]),part(left,[(2,-1.57,True)]),
       part(right,[(2,-1.57,False)]),part(right,[(2,-1.57,True)])]
def area(a):return np.linalg.norm(np.cross(a[:,1,:3]-a[:,0,:3],a[:,2,:3]-a[:,0,:3]),axis=1).sum()/2
assert abs(sum(area(x) for x in doors)-area(data[3]))<1e-5, (sum(area(x) for x in doors),area(data[3]))
print('Door triangles:',[len(x) for x in doors], 'closed surface area preserved',area(data[3]))
# Pivot and axis in body units. Derive hinge along outer edge of the actual panel.
# The nose aft flap is transverse (X axis); longitudinal doors use an outer
# edge sampled across Z. Fit edge positions with least squares from mesh vertices.
def hinge(a,side):
    v=np.unique(a[:,:,:3].reshape(-1,3),axis=0)
    zmin,zmax=v[:,2].min(),v[:,2].max()
    samples=[]
    for i in range(8):
        low=zmin+(zmax-zmin)*i/8;high=zmin+(zmax-zmin)*(i+1)/8
        vv=v[(v[:,2]>=low-1e-5)&(v[:,2]<=high+1e-5)]
        if len(vv)==0:continue
        mx=(vv[:,0]*side).max()
        w=vv[(vv[:,0]*side)>mx-.045]
        samples.append(w.mean(0))
    samples=np.array(samples)
    cx=np.polyfit(samples[:,2],samples[:,0],1);cy=np.polyfit(samples[:,2],samples[:,1],1)
    z=(zmin+zmax)/2
    pivot=np.array([np.polyval(cx,z),np.polyval(cy,z),z])
    axis=np.array([cx[0],cy[0],1]);axis/=np.linalg.norm(axis)
    return pivot,axis
v=doors[0][:,:,:3].reshape(-1,3)
z=float(v[:,2].min());w=v[v[:,2]<z+.1]
pivots=[(np.array([0,w[:,1].mean(),z]),np.array([1,0,0]),48)]
for i,side in [(1,-1),(2,1),(3,-1),(4,-1),(5,1),(6,1)]:
    p,a=hinge(doors[i],side)
    # Right panel extends inward (negative x from hinge); positive Z rotation
    # lowers it. Left panel mirrored. Slightly wider on main bays.
    angle=side*(76 if i>=3 else 72)
    pivots.append((p,a,angle))
for i,(p,a,angle) in enumerate(pivots):
    print('Door',i,'pivot',np.round(p,3),'axis',np.round(a,3),'open',angle)
# Rig the original unskinned assemblies with separate supporting linkages.
# Keep wheel/strut clusters together; hinges use actual attachment regions.
# Door actuators are attached to their nearby body-side mounts, not the wheel.
parts=[]
def add(a,p,axis,angle):
    if len(a)==0:return
    parts.append((np.concatenate(a),np.array(p),np.array(axis),angle))
for i,g in enumerate(groups):
    core=[];rear=[];mounts=[]
    for a in islands(g):
        v=a[:,:,:3].reshape(-1,3);mid=v.mean(0)
        if i==0 and mid[2]<3.35:rear.append(a)
        elif (i==0 and mid[2]>4.5) or (i!=0 and mid[2]>-.7):mounts.append(a)
        else:core.append(a)
    p=[(0,-.65,3.68),(-1.865,-.45,-2.315),(1.865,-.45,-2.314)][i]
    add(core,p,(1,0,0),[-100,-98,-98][i])
    if i==0:
        # Aft drag brace swings around the rear attachment instead of wheel pivot.
        add(rear,(0,-.72,2.4),(1,0,0),-30)
        # Two separate small sets of door linkages. Their top attachment is
        # maintained while they hinge inwards toward the corresponding bay.
        for side in [-1,1]:
            for z in [4.95,5.72]:
                batch=[a for a in mounts if a[:,:,0].mean()*side>0 and ((a[:,:,2].mean()<5.335)==(z==4.95))]
                if batch:
                    v=np.concatenate(batch)[:,:,:3].reshape(-1,3);top=v[v[:,1]>v[:,1].max()-.06].mean(0)
                    add(batch,top,(0,0,1),-side*70)
        assert sum(len(a) for a in core+rear)+sum(len(a) for a in mounts)==len(g)
    else:
        # Forward trunnion/support follows its body attachment, not the strut.
        side=-1 if i==1 else 1
        add(mounts,(side*1.85,-.13,-.3),(0,0,1),-side*35)
assert sum(len(a) for a,*_ in parts)==sum(len(g) for g in groups)
def rot(v,p,axis,deg):
    t=np.deg2rad(deg);d=v-p
    return p+d*np.cos(t)+np.cross(axis,d)*np.sin(t)+np.outer(d@axis,axis)*(1-np.cos(t))
for i,(a,p,axis,angle) in enumerate(parts):
    v=a[:,:,:3].reshape(-1,3);r=rot(v,p,axis,angle)
    assert abs(np.linalg.norm(v-p,axis=1)-np.linalg.norm(r-p,axis=1)).max()<1e-5
    print('Articulated gear',i,'triangles',len(a),'stowed bounds',np.round(r.min(0),3),np.round(r.max(0),3))
# DFG6: each full-scale gear component and each door has pivot, axis, angle.
with dst.open('wb') as f:
    f.write(b'DFG6');f.write(struct.pack('<II',len(parts),len(doors)))
    for tri,p,a,angle in parts:
        f.write(struct.pack('<7f',*p,*a,angle));f.write(struct.pack('<I',len(tri)*3));f.write(tri.astype('<f4').tobytes())
    for tri,(p,a,angle) in zip(doors,pivots):
        f.write(struct.pack('<7f',*p,*a,angle));f.write(struct.pack('<I',len(tri)*3));f.write(tri.astype('<f4').tobytes())
