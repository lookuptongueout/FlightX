"""Fit original unscaled gear pieces inside the supplied visual shell.
DFG8 adds an independently rotating wheel carrier and sliding hinge carriage.
All dimensions here are local coordinates of the provided game mesh.
"""
import sys
from pathlib import Path
import numpy as np
from scipy.ndimage import distance_transform_edt, map_coordinates
from scipy.optimize import differential_evolution
# Reuse the exact original panel split and connected-component classification.
exec((Path(__file__).parent/'rig_gear_v13.py').read_text().split('# Rig the original unskinned')[0])
# Vertical silhouette envelope from original airframe and closed gear doors.
with (src.parent/'Assets'/'Aircraft.bin').open('rb') as f:
    assert f.read(4)==b'DFA6'; f.read(4)
    n=struct.unpack('<I',f.read(4))[0];assert f.read(n)==b'F-35-airframe'
    n=struct.unpack('<I',f.read(4))[0]
    body=np.frombuffer(f.read(n*32),dtype='<f4').reshape(-1,3,8)[:,:,:3]
shell=np.concatenate([body,data[3][:,:,:3]])
step=.025; x0=-3.5; z0=-4.; nx=281;nz=441
low=np.full((nx,nz),np.inf);high=np.full((nx,nz),-np.inf)
for t in shell:
    x=t[:,0];y=t[:,1];z=t[:,2]
    a=np.maximum([0,0],np.ceil([(x.min()-x0)/step,(z.min()-z0)/step]).astype(int))
    b=np.minimum([nx-1,nz-1],np.floor([(x.max()-x0)/step,(z.max()-z0)/step]).astype(int))
    if np.any(b<a):continue
    X,Z=np.meshgrid(x0+np.arange(a[0],b[0]+1)*step,z0+np.arange(a[1],b[1]+1)*step,indexing='ij')
    den=(z[1]-z[2])*(x[0]-x[2])+(x[2]-x[1])*(z[0]-z[2])
    if abs(den)<1e-10:continue
    u=((z[1]-z[2])*(X-x[2])+(x[2]-x[1])*(Z-z[2]))/den
    v=((z[2]-z[0])*(X-x[2])+(x[0]-x[2])*(Z-z[2]))/den
    w=1-u-v;mask=(u>=-1e-5)&(v>=-1e-5)&(w>=-1e-5)
    Y=u*y[0]+v*y[1]+w*y[2]
    sl=(slice(a[0],b[0]+1),slice(a[1],b[1]+1))
    low[sl]=np.minimum(low[sl],np.where(mask,Y,np.inf));high[sl]=np.maximum(high[sl],np.where(mask,Y,-np.inf))
bad=~np.isfinite(low)|~np.isfinite(high)
_,nearest=distance_transform_edt(bad,return_indices=True)
low=low[tuple(nearest)];high=high[tuple(nearest)]
X,Z=np.meshgrid(x0+np.arange(nx)*step,z0+np.arange(nz)*step,indexing='ij')
# Avoid protrusion through the cockpit floor as well as external skin.
high=np.where((abs(X)<.6)&(Z>3.1)&(Z<6.1),np.minimum(high,-.065),high)
def bounds(v):
    inds=[(v[:,0]-x0)/step,(v[:,2]-z0)/step]
    l=map_coordinates(low,inds,order=1,mode='nearest',prefilter=False)
    h=map_coordinates(high,inds,order=1,mode='nearest',prefilter=False)
    return l,h
def penalty(v,margin=.015):
    l,h=bounds(v);y=v[:,1]
    return np.maximum(0,np.maximum(l+margin-y,y-h+margin))
def rot(v,p,axis,deg):
    a=np.deg2rad(deg);d=v-p
    return p+d*np.cos(a)+np.cross(axis,d)*np.sin(a)+np.outer(d@axis,axis)*(1-np.cos(a))
def samples(a):
    v=a[:,:,:3]
    return np.unique(np.round(np.concatenate([v.reshape(-1,3),v.mean(1)]),5),axis=0)
def fit(core,wheel,p0,wcenter,nose=False):
    va=samples(np.concatenate(core));vb=samples(np.concatenate(wheel)) if wheel else np.empty((0,3))
    # Main wheel carrier twists about the strut axis in addition to the main fold.
    # Allow its own rotation only, never resizing or translating the mesh.
    def transform(t,a,b):
        p=np.array(t[:3]);axis=np.array([1,t[3],t[4]]);axis/=np.linalg.norm(axis)
        return rot(a,p,axis,t[5])+t[7:10],rot(rot(b,wcenter,np.array([0.,1.,0.]),t[6]),p,axis,t[5])+t[7:10]
    # Sample at most 450 points per part during search, then refine all vertices.
    def subset(v,n=450):
        if len(v)<=n:return v
        return v[np.linspace(0,len(v)-1,n,dtype=int)]
    pa,pb=subset(va),subset(vb)
    def cost(t,a=pa,b=pb):
        aa,bb=transform(t,a,b);v=np.concatenate([aa,bb]);d=penalty(v)
        return 150*np.mean(d*d)+35*np.max(d)**2+.002*np.sum((np.array(t[:3])-p0)**2)+.0005*(t[3]**2+t[4]**2)+.001*np.sum(t[7:10]**2)
    lim=[(p0[0]-.22,p0[0]+.22),(p0[1]-.34,p0[1]+.40),(p0[2]-.40,p0[2]+.40),(-.38,.38),(-.38,.38),((65,123) if nose else (-123,-76)),(-115,115) if wheel else (0,0),(-.55,.55),(-.45,.55),(-.85,.75)]
    opt=differential_evolution(cost,lim,seed=71,popsize=16,maxiter=230,tol=.0001,polish=False)
    # Refine using full vertex/centroid set.
    from scipy.optimize import minimize
    refined=minimize(lambda t:cost(t,va,vb),opt.x,method='Powell',bounds=lim,options={'maxiter':70,'xtol':1e-4})
    t=refined.x if refined.fun<cost(opt.x,va,vb) else opt.x
    p=t[:3];ax=np.array([1,t[3],t[4]]);ax/=np.linalg.norm(ax)
    return p,ax,t[5],t[6],t[7:10],transform(t,va,vb)
parts=[]
def add(ts,p,axis,angle,child=None,twist=0,slide=None):
    if not ts:return
    tri=np.concatenate(ts);p=np.array(p);axis=np.array(axis,dtype=float);axis/=np.linalg.norm(axis)
    child=p if child is None else np.array(child)
    parts.append((tri,p,axis,angle,child,np.array([0.,1.,0.]),twist,np.zeros(3) if slide is None else slide))
def fit_support(ts,p0,axis0,ang0):
    if not ts:return
    a=samples(np.concatenate(ts));p0=np.array(p0)
    # Small linkages use their own mount as a fixed hinge; find a rigid fold
    # within the local shell and keep the anchor near existing attachment.
    def obj(t):
        p=t[:3];axis=np.array(t[3:6]);axis/=max(1e-9,np.linalg.norm(axis))
        d=penalty(rot(a,p,axis,t[6]))
        return 150*np.mean(d*d)+35*np.max(d)**2+.01*np.sum((p-p0)**2)+.00015*((t[6]-ang0)/30)**2
    lim=[(p0[k]-.18,p0[k]+.18) for k in range(3)]+[(-1,1)]*3+[(-170,170)]
    opt=differential_evolution(obj,lim,seed=31,popsize=8,maxiter=65,polish=True)
    t=opt.x;add(ts,t[:3],t[3:6],t[6])
for i,g in enumerate(groups):
    core=[];wheel=[];rear=[];mounts=[]
    wcenter=np.array([(0,-2.37,3.78),(-2.173,-2.129,-2.077),(2.173,-2.127,-2.069)][i])
    for a in islands(g):
        v=a[:,:,:3].reshape(-1,3);mid=v.mean(0)
        if i==0 and mid[2]<3.35:rear.append(a)
        elif (i==0 and mid[2]>4.5) or (i!=0 and mid[2]>-.7):mounts.append(a)
        elif (i!=0 and abs(mid[0])>2.0 and v[:,1].max()<-1.55) or (i==0 and v[:,1].max()<-1.98):wheel.append(a)
        else:core.append(a)
    p0=np.array([(0,-.65,3.68),(-1.865,-.45,-2.315),(1.865,-.45,-2.314)][i])
    p,ax,ang,twist,slide,(aa,bb)=fit(core,wheel,p0,wcenter,i==0)
    # The nose actuator with 180 triangles is a separately mounted linkage.
    # Its deployed pose is preserved; fit its own hinge after the main fold.
    repair=[]
    if i==0:
        repair=[a for a in core if len(a)==180 and a[:,:,0].mean()>0]
        assert len(repair)==1
        core=[a for a in core if not any(a is b for b in repair)]
    add(core,p,ax,ang,slide=slide)
    add(wheel,p,ax,ang,wcenter,twist,slide)
    print('CORE',i,'pivot',np.round(p,3),'axis',np.round(ax,3),'fold',round(ang,2),'wheel twist',round(twist,2),'slide',np.round(slide,3),'max protrusion',round(max(penalty(np.concatenate([aa,bb]),0)),4),flush=True)
    if i==0:
        for a in repair:
            v=a[:,:,:3].reshape(-1,3);top=v[v[:,1]>v[:,1].max()-.04].mean(0)
            fit_support([a],top,(1,0,0),100)
        fit_support(rear,(0,-.72,2.4),(1,0,0),-30)
        for side in [-1,1]:
            for z in [4.95,5.72]:
                batch=[a for a in mounts if a[:,:,0].mean()*side>0 and ((a[:,:,2].mean()<5.335)==(z==4.95))]
                if batch:
                    v=np.concatenate(batch)[:,:,:3].reshape(-1,3);top=v[v[:,1]>v[:,1].max()-.06].mean(0)
                    # Very small clusters can include separated actuator islands.
                    # Each existing connected piece gets its own fixed mount.
                    for island in batch:
                        iv=island[:,:,:3].reshape(-1,3);itop=iv[iv[:,1]>iv[:,1].max()-.035].mean(0)
                        fit_support([island],itop,(0,0,1),-side*70)
    else:
        side=-1 if i==1 else 1
        fit_support(mounts,(side*1.85,-.13,-.3),(0,0,1),-side*35)
assert sum(len(a) for a,*_ in parts)==sum(len(g) for g in groups)
outside=[]
for i,(a,p,ax,ang,cp,cax,twist,slide) in enumerate(parts):
    v=samples(a);r=rot(rot(v,cp,cax,twist),p,ax,ang)+slide;d=penalty(r,0)
    # Pairwise rigid distances are maintained through both hinge rotations.
    assert np.max(np.abs(np.linalg.norm(v[1:]-v[:-1],axis=1)-np.linalg.norm(r[1:]-r[:-1],axis=1)))<1e-5
    print('Part',i,'triangles',len(a),'max shell protrusion',round(float(d.max()),4),'outside samples',int((d>.015).sum()),flush=True)
    outside.append((float(d.max()),int((d>.015).sum())))
print('Total endpoint samples outside >15mm:',sum(b for a,b in outside),'max',max(a for a,b in outside),flush=True)
with dst.open('wb') as f:
    f.write(b'DFG8');f.write(struct.pack('<II',len(parts),len(doors)))
    for tri,p,a,angle,cp,ca,twist,slide in parts:
        f.write(struct.pack('<17f',*p,*a,angle,*cp,*ca,twist,*slide));f.write(struct.pack('<I',len(tri)*3));f.write(tri.astype('<f4').tobytes())
    for tri,(p,a,angle) in zip(doors,pivots):
        f.write(struct.pack('<7f',*p,*a,angle));f.write(struct.pack('<I',len(tri)*3));f.write(tri.astype('<f4').tobytes())
