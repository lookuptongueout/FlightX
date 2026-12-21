"""Split the original textured mesh into an airframe and physical hinged geometry.
Coordinates below are in the exported asset's own units, inferred from its texture
seams, not real aircraft design specifications. No simulator flight data here.
Run: python Tools/rig_surfaces.py Source/Assets/Aircraft.bin Source/Assets/Rig.bin
"""
import sys,struct,math,collections
from pathlib import Path
import numpy as np
inp,out=map(Path,sys.argv[1:3])
with inp.open('rb') as f:
 assert f.read(4)==b'DFA6';f.read(4)
 l=struct.unpack('<I',f.read(4))[0]; assert f.read(l)==b'F-35-airframe'
 n=struct.unpack('<I',f.read(4))[0];tri=np.frombuffer(f.read(n*32),dtype='<f4').reshape(-1,3,8).astype(float)
# Planes in model space represented by a*x+b*y+c*z+d >= 0
def plane(a,b,c,d):return np.array([a,b,c,d],float)
def span(side,lo,hi):return [plane(side,0,0,-lo),plane(-side,0,0,hi)]
def between_z(lo,hi):return [plane(0,0,1,-lo),plane(0,0,-1,hi)]
def unit(v):
 v=np.array(v,float);return v/np.linalg.norm(v)
regions=[]
# Outboard and inboard trailing edge seams are deliberately different slopes.
# Leading and trailing control geometries and the fixed parts never share vertices.
for side,label in [(-1,'L'),(1,'R')]:
 for key,lo,hi,slope,offset in [('FlaperonInner',2.18,4.56,.27,-4.60),('FlaperonOuter',4.56,6.60,.23,-4.72)]:
  mid=(lo+hi)/2
  regions.append((key+'_'+label,1,side,np.array([side*mid,.04,slope*mid+offset]),unit([side,0,slope]),span(side,lo,hi)+[plane(slope*side,0,-1,offset),plane(0,0,1,4.97),plane(0,-1,0,.50)]))
 # Separate leading edge flap segments, hinge following the actual sloped painted seam.
 for key,lo,hi,slope,offset in [('LeadingInner',2.25,4.56,-.66,1.14),('LeadingOuter',4.56,6.60,-.66,1.20)]:
  mid=(lo+hi)/2
  regions.append((key+'_'+label,2,side,np.array([side*mid,.04,slope*mid+offset]),unit([side,0,slope]),span(side,lo,hi)+[plane(-slope*side,0,1,-offset),plane(0,0,-1,.60),plane(0,-1,0,.66),plane(0,0,1,3.20)]))
 # Rudder: angled fin hinge, only the aft portion, above tailplane and fuselage.
 regions.append(('Rudder_'+label,3,side,np.array([side*1.95,1.47,-5.47-.57*1.47]),unit([side*.28,1,-.57]),[plane(side,0,0,-1.20),plane(0,1,0,-.37),plane(0,-.57,-1,-5.47)]))
 # All-moving stabilator: split from center fuselage at the painted root seam.
 regions.append(('Stabilator_'+label,4,side,np.array([side*1.18,.14,-6.42]),unit([side,0,0]),[plane(side,0,-.39,-3.85),plane(0,0,-1,-4.94),plane(0,-1,0,.26),plane(0,1,0,.29)]))
# Partition each triangle into region polygon(s) and fixed residual. Halfspace splitting
# interpolates position, shader normal and UV together, preserving the original image.
eps=1e-8
def split(poly,p):
 inside=[];outside=[]
 for a,b in zip(poly,poly[1:]+poly[:1]):
  da=float(a[:3]@p[:3]+p[3]);db=float(b[:3]@p[:3]+p[3])
  if da>=-eps:inside.append(a)
  if da<=eps:outside.append(a)
  if da*db<0 and abs(da)>eps and abs(db)>eps:
   c=a+(b-a)*(da/(da-db));inside.append(c);outside.append(c)
 return inside,outside
def area(poly):
 if len(poly)<3:return 0.
 return sum(np.linalg.norm(np.cross(poly[i][:3]-poly[0][:3],poly[i+1][:3]-poly[0][:3]))/2 for i in range(1,len(poly)-1))
def triang(poly,arr):
 for i in range(1,len(poly)-1):
  p=[poly[0],poly[i],poly[i+1]]
  if area(p)>1e-10:arr.extend(p)
def clip(poly,planes):
 candidate=poly;left=[]
 for p in planes:
  candidate,outside=split(candidate,p)
  if area(outside)>1e-10:left.append(outside)
  if area(candidate)<1e-10:return [],left
 return candidate,left
fixed=[];groups=[[] for _ in regions]
for t in tri:
 remaining=[list(t)]
 for j,r in enumerate(regions):
  next_remaining=[]
  for poly in remaining:
   # Reject obviously out-of-region polygons before splitting.
   points=np.array(poly)[:,:3]
   if any(np.max(points@p[:3]+p[3])<-eps for p in r[5]):next_remaining.append(poly);continue
   ins,outs=clip(poly,r[5]);next_remaining.extend(outs)
   if len(ins)>=3:triang(ins,groups[j])
  remaining=next_remaining
 for poly in remaining:triang(poly,fixed)
# Add seam cap surfaces to the moving and fixed groups. Use only boundary edges
# along the region's clip planes, not natural mesh borders. Weld by position.
def key(v):return tuple(np.round(v[:3],5))
def caps(group,planes):
 edges=collections.Counter();vertices={}
 for a,b,c in np.array(group).reshape(-1,3,8):
  for v,w in [(a,b),(b,c),(c,a)]:
   k,l=key(v),key(w)
   if k==l:continue
   vertices[k]=v;vertices[l]=w
   edges[tuple(sorted((k,l)))]+=1
 result=[]
 for plane_ in planes:
  normal=-unit(plane_[:3]);adj=collections.defaultdict(set)
  for (a,b),n in edges.items():
   if n!=1:continue
   if abs(np.dot(a,plane_[:3])+plane_[3])<3e-5 and abs(np.dot(b,plane_[:3])+plane_[3])<3e-5:
    adj[a].add(b);adj[b].add(a)
  # If plane meets more than one clip plane, endpoints can lie on different boundaries.
  # Connect nearby end pairs on this same plane, keeping perpendicular cuts closed.
  ends=list(k for k,v in adj.items() if len(v)==1)
  while len(ends)>=2:
   a=ends.pop(0);b=min(ends,key=lambda q:np.linalg.norm(np.array(q)-a));ends.remove(b)
   if a!=b:adj[a].add(b);adj[b].add(a)
  seen=set()
  for a in list(adj):
   for b in list(adj[a]):
    edge=tuple(sorted((a,b)))
    if edge in seen:continue
    loop=[a];prev=a;cur=b;seen.add(edge)
    for _ in range(len(adj)+1):
     if cur==a:break
     loop.append(cur);nxt=[v for v in adj[cur] if v!=prev and tuple(sorted((cur,v))) not in seen]
     if not nxt:break
     new=nxt[0];seen.add(tuple(sorted((cur,new))));prev,cur=cur,new
    if cur!=a or len(loop)<3:continue
    points=np.array(loop);center=points.mean(0)
    # All seam caps are internal edge faces: use neutral dark seam material via UV
    # sampled from the supplied texture's dark panels.
    def v(p):return np.r_[p,normal,0.495,0.495]
    for i in range(len(points)):
     x,y=points[i],points[(i+1)%len(points)]
     if np.dot(np.cross(x-center,y-center),normal)<0:x,y=y,x
     if np.linalg.norm(np.cross(x-center,y-center))>1e-9:result.extend([v(center),v(x),v(y)])
 return result
def mesh_area(arr):
 t=np.array(arr).reshape(-1,3,8)[:,:,:3];return float(np.linalg.norm(np.cross(t[:,1]-t[:,0],t[:,2]-t[:,0]),axis=1).sum()/2)
original_area=mesh_area(tri.reshape(-1,8));partition_area=mesh_area(fixed)+sum(mesh_area(g) for g in groups)
print('Original area %.5f; partition %.5f; relative error %.9f'%(original_area,partition_area,(partition_area-original_area)/original_area))
assert abs(partition_area-original_area)/original_area<.00005
# Separate cap array so the moving seam caps can share an original neutral material.
capgroups=[]
for g,r in zip(groups,regions):
 cap=caps(g,r[5]);capgroups.append(cap)
 print(r[0],len(g)//3,'skin triangles',len(cap)//3,'cap triangles','bounds',np.round(np.array(g)[:,:3].min(0),3),np.round(np.array(g)[:,:3].max(0),3))
 assert len(g)>12
# Store fixed airframe and each independently rotatable mesh. No animation weight data.
with out.open('wb') as f:
 f.write(b'DFR9');f.write(struct.pack('<I',len(regions)))
 def write(arr):
  a=np.array(arr,dtype='<f4').reshape(-1,8)
  # Normalize interpolated normals on split edges.
  if len(a):
   norm=np.linalg.norm(a[:,3:6],axis=1)
   a[:,3:6]/=np.maximum(norm[:,None],1e-10)
  f.write(struct.pack('<I',len(a)));f.write(a.tobytes())
 write(fixed)
 # Add reverse-facing cap to fixed geometry separately; seams remain hidden at neutral.
 fixed_caps=[]
 for j,cap in enumerate(capgroups):
  for a,b,c in np.array(cap).reshape(-1,3,8):
   center=(a[:3]+b[:3]+c[:3])/3+a[3:6]*.002
   if any(k!=j and all(center@p[:3]+p[3]>=-1e-5 for p in r[5]) for k,r in enumerate(regions)):continue
   for t in (a,c,b):v=t.copy();v[3:6]*=-1;fixed_caps.append(v)
 write(fixed_caps)
 for r,g,cap in zip(regions,groups,capgroups):
  name,kind,side,pivot,axis,_=r
  name=name.encode();f.write(struct.pack('<I',len(name)));f.write(name)
  f.write(struct.pack('<ii6f',kind,side,*pivot,*axis));write(g);write(cap)
print('Rig saved',out, out.stat().st_size,'bytes,',len(regions),'independent surfaces')
# Optional offline visual verification data (not required by the game).
if '--preview-data' in sys.argv:np.savez('/tmp/driftflight-rig-preview.npz',fixed=np.array(fixed),**{r[0]:np.array(g) for r,g in zip(regions,groups)})
