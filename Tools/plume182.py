"""Blender volume asset bake. Field axes are axial, vertical and lateral."""
from pathlib import Path
import numpy as np, gzip
base=Path(__file__).resolve().parents[1]
rng=np.random.default_rng(182)
def noise(z,y,x,n):
 g=rng.uniform(-1,1,(n,n,n))
 def sample(t):
  t=t*n;i=np.floor(t).astype(int);u=t-i
  return i%n,(i+1)%n,u*u*(3-2*u)
 a,b,w=sample(z);c,d,v=sample(y);e,f,u=sample(x)
 def row(i,j):return g[i,j,e]*(1-u)+g[i,j,f]*u
 return (row(a,c)*(1-v)+row(a,d)*v)*(1-w)+(row(b,c)*(1-v)+row(b,d)*v)*w
def clip(a):return np.clip(a,0,1)
def make(hot):
 z,y,x=np.mgrid[-1:1:64j,-1:1:64j,-1:1:64j]
 def swirl(i,j,k):return noise(i,j,k,2)*.118+noise(i,j,k,5)*.062
 a=z+swirl(x,y,z);b=y+swirl(y,z,x);c=x+swirl(z,x,y)
 radius=(a*a+b*b+c*c)**.5
 field=sum(noise(a,b,c,n)*amp for n,amp in [(2,.28),(4,.18),(7,.143),(13,.101),(24,.079)])
 edge=clip((.97-np.maximum.reduce([abs(x),abs(y),abs(z)]))*7)
 if hot:
  heat=clip((.59-radius*.88+field*1.26)*1.58)
  opacity=clip(heat*1.45)**1.65*.54
  r=clip(heat*4.6);g=clip(heat*1.39-.31);b=clip((heat-.75)*1.97)
 else:
  density=clip((.67-radius+field)*2.8)
  opacity=.385*density**1.4
  shadow=clip(np.flip(np.cumsum(np.flip(density,axis=1),axis=1),axis=1)*.083)
  grey=.103+.413*(1-shadow)+field*.14
  r,g,b=grey*.992,grey,grey*1.046
 field=np.stack([r,g,b,opacity*edge],axis=-1)
 field=(clip(field)*255).astype('uint8')
 out=np.zeros((768,512,4),'uint8')
 for axis in range(3):
  for j,layer in enumerate(np.moveaxis(field,2-axis,0)[1::2]):
   yy=axis*256+j//8*64;xx=j%8*64
   out[yy:yy+64,xx:xx+64]=layer
 return out
atlas=[make(False),make(True)]
(base/'Source/Assets/Plume.bin').write_bytes(b''.join(t.tobytes() for t in atlas))
