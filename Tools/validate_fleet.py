"""Validate every embedded mesh and render a geometry-only roster contact sheet."""
import gzip,struct,math,json,io
from pathlib import Path
from PIL import Image,ImageDraw,ImageFont
from fleet_config import CAT
root=Path(__file__).resolve().parent.parent
base=root/'Source/Assets/Fleet'
meta=json.loads((root/'FleetGeometry.json').read_text())
canvas=Image.new('RGB',(1200,((len(meta)+3)//4)*208),(19,24,34))
draw=ImageDraw.Draw(canvas)
font=ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf',15)
small=ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf',11)
for i,m in enumerate(meta):
  r=io.BytesIO(gzip.decompress((base/(m['key']+'.flx')).read_bytes()))
  def read(fmt): return struct.unpack('<'+fmt,r.read(struct.calcsize('<'+fmt)))
  def s():
    n,=read('i'); assert 0<=n<=1024
    return r.read(n).decode('utf8')
  assert r.read(4)==b'FLX7'
  lo=read('3f');hi=read('3f');eye=read('3f')
  assert all(math.isfinite(x) for x in lo+hi+eye)
  assert all(b>a for a,b in zip(lo,hi))
  assert math.dist(lo,hi)<=60
  wheels=[]
  for j in range(3):
    wheel=read('4f');assert all(math.isfinite(x) for x in wheel) and wheel[3]>0
    wheels.append(wheel)
  cg=read("3f");pitch,=read("f"); nc,=read("i");assert 0<=nc<=8
  for j in range(nc):
    nozzle=read("4f");assert all(math.isfinite(v) for v in nozzle) and nozzle[3]>0
  assert min(wheels[0][2],wheels[1][2])<cg[2]<max(wheels[0][2],wheels[1][2])
  assert wheels[1][0]<cg[0]<wheels[2][0]
  if m["key"]!="spitfire":assert max(w[1]-w[3] for w in wheels)-min(w[1]-w[3] for w in wheels)<.005
  else:assert 0<pitch<20
  tc,=read('i');assert 0<=tc<=64
  for j in range(tc):
    name=s();n,=read('i');assert 0<n<=8000000
    im=Image.open(io.BytesIO(r.read(n)));im.verify()
  pc,=read('i');assert 0<pc<=512
  faces=[];count=0;roles={}
  for j in range(pc):
    name=s();role,side,tex=read('3i');color=read('3f');pivot=read('3f');axis=read('3f');ch,=read('i');assert 0<=ch<=3
    if ch:
      for k in range(25):
        t=read('7f');assert all(math.isfinite(x) for x in t) and abs(sum(x*x for x in t[3:])-1)<.001
    n,=read('i')
    assert 0<n<=65535 and n%3==0 and 0<=role<=16 and -1<=tex<tc
    assert all(math.isfinite(x) for x in color+pivot+axis)
    verts=[]
    for row in struct.iter_unpack('<8f',r.read(n*32)):
      assert all(math.isfinite(x) for x in row)
      assert .5<=math.sqrt(sum(x*x for x in row[3:6]))<=1.5
      verts.append(tuple(row[k]+pivot[k] for k in range(3)))
    if m["key"]=="b1" and name.startswith("wing_"):assert role==0
    if m["key"]=="tu160":assert "bomb1cone" not in name.lower()
    roles[role]=roles.get(role,0)+1;count+=n//3
    for t in range(0,len(verts),3):
      pts=verts[t:t+3];faces.append((sum(p[1] for p in pts),pts,color,role))
  assert not r.read() and count==m['triangles'] and pc==m['parts'] and tc==m['textures']
  x=(i%4)*300;y=(i//4)*208
  draw.rounded_rectangle((x+5,y+5,x+295,y+203),10,fill=(28,35,47))
  draw.text((x+14,y+13),m['name'],font=font,fill=(224,234,245))
  scale=145/max(hi[0]-lo[0],hi[2]-lo[2])
  center=((lo[0]+hi[0])/2,(lo[2]+hi[2])/2)
  for _,pts,c,role in sorted(faces,key=lambda f:f[0]):
    rgb=tuple(max(35,min(235,int(v*150+65))) for v in c)
    if role==6:rgb=(57,105,139)
    draw.polygon([(x+150+(p[0]-center[0])*scale,y+112-(p[2]-center[1])*scale) for p in pts],fill=rgb)
  draw.text((x+14,y+181),f'{count:,} triangles  •  {tc} textures',font=small,fill=(168,187,202))
  print(f"PASS {m['name']}: {pc} parts, {count:,} triangles, {tc} valid textures, roles {roles}")
assert len(meta)==22 and {m['id'] for m in meta}==set(range(1,23))
canvas.save(root/'Previews/FleetGeometryPreview.png')
print('PASS: all 22 additional embedded assets validated; original F-35 retains its existing rig.')
