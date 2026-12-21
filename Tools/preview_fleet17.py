"""Textured orthographic inspection of exported mesh poses (not a game render)."""
import gzip,io,struct,json,ctypes,subprocess,tempfile
from pathlib import Path
import numpy as np
from PIL import Image,ImageDraw,ImageFont
from scipy.spatial.transform import Rotation
root=Path(__file__).resolve().parents[1]
libpath=Path(tempfile.gettempdir())/'flightx_qa_raster.so'
subprocess.run(['g++','-O3','-shared','-fPIC',str(root/'Tools/qa_raster.cpp'),'-o',str(libpath)],check=True)
raster=ctypes.CDLL(str(libpath)).raster
raster.argtypes=[ctypes.c_int,ctypes.c_int,ctypes.c_int]+[ctypes.c_void_p]*4
meta=json.loads((root/'FleetGeometry.json').read_text())
def load(m):
 f=io.BytesIO(gzip.decompress((root/'Source/Assets/Fleet'/ (m['key']+'.flx')).read_bytes()))
 def ints(n=1):return struct.unpack('<'+'i'*n,f.read(4*n))
 def floats(n):return np.frombuffer(f.read(n*4),dtype='<f4')
 def string():return f.read(ints()[0]).decode()
 assert f.read(4)==b'FLX7'
 bounds=floats(6).reshape(2,3);eye=floats(3);wheels=floats(12).reshape(3,4);cg=floats(3);pitch=floats(1)[0];nozzles=floats(ints()[0]*4)
 tex=[]
 for i in range(ints()[0]):
  name=string();tex.append(np.asarray(Image.open(io.BytesIO(f.read(ints()[0]))).convert('RGB')))
 parts=[]
 for j in range(ints()[0]):
  name=string();role,side,ti=ints(3);tint=floats(3);pivot=floats(3);axis=floats(3);ch=ints()[0]
  track=floats(175).reshape(25,7) if ch else None
  v=floats(ints()[0]*8).reshape(-1,3,8)
  assert np.isfinite(v).all() and np.isfinite(pivot).all() and np.isfinite(axis).all()
  if ch:assert np.max(np.abs(np.linalg.norm(track[:,3:],axis=1)-1))<.001
  rgb=np.broadcast_to(tint*255,(len(v),3)).copy()
  if ti>=0:
   t=tex[ti];uv=np.mean(v[:,:,6:],axis=1)%1
   rgb=t[np.minimum((1-uv[:,1])*t.shape[0],t.shape[0]-1).astype(int),np.minimum(uv[:,0]*t.shape[1],t.shape[1]-1).astype(int)]*tint
  parts.append((name,role,side,pivot,axis,ch,track,v[:,:,:3],rgb))
 assert not f.read()
 return bounds,wheels,parts
def render(m,gear,control,view):
 bounds,wheels,parts=load(m);tris=[];colors=[]
 for name,role,side,pivot,axis,ch,track,v,col in parts:
  if not ch and role==8 and gear==0:continue
  if ch==1 and gear==0 and role==8:continue # reflects runtime stowed endpoint safety
  v=v.copy()
  a=0
  if control:
   a={1:side*20,2:-10,3:25,4:18,10:-14,11:20,13:18 if side>0 else 0,14:-18 if side>0 else 0,15:18+side*10}.get(role,0)
  if abs(a)>0:v=Rotation.from_rotvec(np.deg2rad(a)*axis).apply(v.reshape(-1,3)).reshape(-1,3,3)
  v+=pivot
  if ch:
   row=track[int((gear if ch==1 else 0)*24)];v=Rotation.from_quat(row[3:]).apply(v.reshape(-1,3)).reshape(-1,3,3)+row[:3]
  tris.append(v);colors.append(col)
 tri=np.concatenate(tris);col=np.concatenate(colors)
 cam=np.array(view,float);cam/=np.linalg.norm(cam);right=np.cross([0,1,0],cam);right/=np.linalg.norm(right);up=np.cross(cam,right)
 norm=np.cross(tri[:,1]-tri[:,0],tri[:,2]-tri[:,0]);norm/=np.maximum(np.linalg.norm(norm,axis=1)[:,None],1e-8)
 light=np.array([.4,.8,.4]);shade=.44+.56*np.abs(norm@light)
 col=np.clip(col*shade[:,None]+12,0,255).astype('uint8')
 x=tri@right;y=tri@up;depth=(tri@cam).mean(1)
 s=240/max(np.ptp(x),np.ptp(y));cx=(x.min()+x.max())/2;cy=(y.min()+y.max())/2
 xy=np.ascontiguousarray(np.stack([2*(148+(x-cx)*s),2*(92-(y-cy)*s),tri@cam],axis=2),dtype=np.float32)
 rgb=np.empty((368,592,3),np.uint8);rgb[:]=[35,43,53];z=np.full((368,592),-np.inf,np.float32)
 col=np.ascontiguousarray(col,np.uint8)
 raster(592,368,len(tri),xy.ctypes.data,col.ctypes.data,rgb.ctypes.data,z.ctypes.data)
 return Image.fromarray(rgb).resize((296,184),Image.Resampling.LANCZOS)
if __name__=='__main__':
 font=ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf',15)
 for gear,control,view,label in [(1,0,(.85,.26,.9),'GearDown'),(0,1,(.75,-.45,-1),'GearUpControls')]:
  canvas=Image.new('RGB',(1200,((len(meta)+3)//4)*210),(16,22,30));d=ImageDraw.Draw(canvas)
  for i,m in enumerate(meta):
   x=i%4*300;y=i//4*210
   canvas.paste(render(m,gear,control,view),(x+2,y+24));d.text((x+6,y+5),m['name'],font=font,fill='white')
   print(label,m['key'],flush=True)
  canvas.save(root/'Previews'/('Fleet17_'+label+'.png'))
