"""Separate the original cockpit's control grip geometry by connected components."""
from pathlib import Path
import struct,sys,collections
import numpy as np
inp,out=map(Path,sys.argv[1:3])
with inp.open('rb') as f:
 assert f.read(4)==b'DFA6';f.read(4)
 for i in range(3):
  l=struct.unpack('<I',f.read(4))[0];name=f.read(l)
  n=struct.unpack('<I',f.read(4))[0];data=np.frombuffer(f.read(n*32),dtype='<f4').reshape(-1,3,8)
assert name==b'F-35-cockpit'
par=list(range(n//3));coord={}
def find(i):
 while par[i]!=i:par[i]=par[par[i]];i=par[i]
 return i
for i,tri in enumerate(data):
 for v in tri:
  k=tuple(np.round(v[:3],4))
  if k in coord:par[find(i)]=find(coord[k])
  else:coord[k]=i
islands=collections.defaultdict(list)
for i,t in enumerate(data):islands[find(i)].append(t)
groups=[[],[],[],[]]
for t in islands.values():
 a=np.array(t).reshape(-1,8);lo=a[:,:3].min(0);hi=a[:,:3].max(0)
 j=0
 if lo[0]>=.265 and hi[0]<=.346 and lo[1]>=.21 and hi[1]<.41 and lo[2]>=4.81 and hi[2]<=4.945:j=1
 if lo[0]>=-.441 and hi[0]<=-.34 and lo[1]>=.245 and hi[1]<=.38 and lo[2]>=4.82 and hi[2]<=4.95:j=2
 # Two original connected structural islands: overhead spine and forward
 # windshield arch. Preserve their complete geometry in a separate renderer.
 if len(t)==480 and np.allclose(lo,[-.538,.346,3.635],atol=.003) and np.allclose(hi,[.538,1.090,5.074],atol=.003):j=3
 if len(t)==200 and np.allclose(lo,[-.524,.319,5.023],atol=.003) and np.allclose(hi,[.524,.959,5.137],atol=.003):j=3
 groups[j].extend(a)
assert sum(len(g) for g in groups)==n
assert len(groups[1])>100 and len(groups[2])>100
assert len(groups[3])==680*3
with out.open('wb') as f:
 f.write(b'DFCB')
 for g in groups:
  a=np.array(g,dtype='<f4');f.write(struct.pack('<I',len(a)));f.write(a.tobytes())
print('Cockpit original triangles',n//3,'partitioned fixed',len(groups[0])//3,'stick',len(groups[1])//3,'throttle',len(groups[2])//3,'frame',len(groups[3])//3)
