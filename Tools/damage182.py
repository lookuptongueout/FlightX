"""Blender preview using flight mesh, textures, and the two actual volume atlases."""
from pathlib import Path
import io,random,tempfile
exec((Path(__file__).parent/'airframes182.py').read_text().replace("args=sys.argv[sys.argv.index('--')+1:]","args=[]"))
exec((Path(__file__).parent/'plume182.py').read_text())
reset()
f=io.BytesIO(gzip.decompress((base/'Source/Assets/Fleet/f16.flx').read_bytes()))
def read(fmt):return struct.unpack('<'+fmt,f.read(struct.calcsize('<'+fmt)))
def num():return read('i')[0]
def string():return f.read(num())
f.read(104);f.read(16*num())
textures=[]
with tempfile.TemporaryDirectory() as working:
 for i in range(num()):
  name=string().decode();data=string()
  path=Path(working)/('map'+str(i)+Path(name).suffix)
  path.write_bytes(data);textures.append(bpy.data.images.load(str(path)));textures[-1].pack()
def obj(points,tris,uv,mat):
 mesh=bpy.data.meshes.new('mesh');mesh.from_pydata(points,[],tris);mesh.update()
 params=mesh.uv_layers.new()
 for l in mesh.loops:params.data[l.index].uv=uv[l.vertex_index]
 o=bpy.data.objects.new('flight',mesh);scene.collection.objects.link(o);mesh.materials.append(mat);return o
for i in range(num()):
 name=string();role,side,tex=read('iii');color=read('3f');x,z,y=read('3f');f.read(12)
 if num():f.read(700)
 n=num();pts=[];uv=[];faces=[]
 for j in range(0,n,3):
  tri=[]
  for t in range(3):
   a,b,d,_,_,_,u,v=read('8f');tri.append((V((a+x,d+y,b+z)),V((u,v))))
  if role in (8,9):continue
  for loose in (False,True):
   poly=[]
   for e in range(3):
    p,pu=tri[e];q,qu=tri[(e+1)%3]
    a=-p.x-2.63+.142*sin(27*p.y);b=-q.x-2.63+.142*sin(27*q.y)
    if (a>0)==loose:poly.append((p,pu))
    if (a>0)!=(b>0):poly.append((p.lerp(q,a/(a-b)),pu.lerp(qu,a/(a-b))))
   m=len(pts)
   for pt,ts in poly:
    if loose:pt=V((-4.5,-5.9,-1.05))+M.Rotation(-.71,3,'Y')@(pt-V((-3.4,-2,0)))
    pts.append(pt);uv.append(ts)
   for k in range(2,len(poly)):faces.append((m,m+k,m+k-1))
 if not pts:continue
 mat=bpy.data.materials.new('flight');mat.use_nodes=True
 node=mat.node_tree.nodes['Principled BSDF'];node.inputs['Roughness'].default_value=.42
 node.inputs['Base Color'].default_value=(*color,1)
 if tex>=0:
  image=mat.node_tree.nodes.new('ShaderNodeTexImage');image.image=textures[tex]
  mat.node_tree.links.new(image.outputs[0],node.inputs[0])
 if role==6:node.inputs['Base Color'].default_value=(.024,.048,.056,1);node.inputs['Metallic'].default_value=.88
 obj(pts,faces,uv,mat)
random.seed(182)
for j in range(66):
 x=random.uniform(-.6,.6);y=random.uniform(-12,-6.9);z=random.uniform(-.88,.36)
 dx=-.6*x;dz=-.6*(z+.4)
 rod(Y,(x,y,z),(x+.17*dx,y+random.uniform(.06,.59),z+.17*dz),random.uniform(.001,.008),.002,n=5)
for x,y,z,c in [(4.88,-3.3,-.54,L),(0,-6.8,2.04,R),(0,-7,-.1,W)]:egg(c,(x,y,z),(.049,.049,.049))
for x in [-.65,.65]:box(L,(x,-4,.05),(.044,.9,.042))
for j in range(17):
 y=-3.9+j*.222
 rod(D,(-2.61,y,-.5),(-2.73-random.random()*.107,y,-.5+random.random()*.119),.031,.006,n=5)
bake()
for m in bpy.data.materials:
 if m.name.split('.')[0] in (L,R,W,Y) and m.use_nodes:
  shader=m.node_tree.nodes.get('Principled BSDF')
  if shader:
   shader.inputs["Emission Color"].default_value=(*rgb(m.name[:6]),1)
   shader.inputs['Emission Strength'].default_value=9
for idx,tex in enumerate(atlas):
 image=bpy.data.images.new('plume',width=512,height=768,alpha=True,float_buffer=True)
 a=tex.astype(np.float32)/255;a[:,:,:3]**=2.2
 image.pixels.foreach_set(a.ravel())
 mat=bpy.data.materials.new('Smoke');mat.use_nodes=True
 n=mat.node_tree.nodes;links=mat.node_tree.links
 inp=n.new('ShaderNodeTexImage');inp.image=image
 blend=n.new('ShaderNodeMixShader')
 trans=n.new('ShaderNodeBsdfTransparent');out=n.get('Material Output')
 glow=n.new('ShaderNodeEmission');glow.inputs[1].default_value=4.6 if idx else .68
 links.new(inp.outputs[0],glow.inputs[0]);links.new(inp.outputs[1],blend.inputs[0])
 links.new(trans.outputs[0],blend.inputs[1]);links.new(glow.outputs[0],blend.inputs[2]);links.new(blend.outputs[0],out.inputs[0])
 pts=[];uv=[];faces=[]
 for j in range(32):
  for u,v in [(0,0),(1,0),(1,1),(0,1)]:
   pts.append(((j*2+1)/63-.5,.5-v,u-.5))
   uv.append(((j%8*64+.5+63*u)/512,(j//8*64+.5+63*v)/768))
  faces.append(tuple(range(4*j,4*j+4)))
 for j in range(13 if idx else 25):
  t=j/(13 if idx else 25)
  ob=obj(pts,faces,uv,mat)
  if idx:
   r=.98*(1-.65*t);ob.location=(.23*sin(j*2.4)*t,-6.89-3.3*t,-.55+.3*t*cos(j*2.4));ob.scale=(r,2.94,r*.94)
  else:
   r=1.21+t*3.72;ob.location=(.52*sin(j*2.4)*t,-8.12-13*t,-.55+1.57*t*t+.52*t*cos(j*2.4));ob.scale=(r,r*1.55,r)
  ob.rotation_euler[1]=j*1.72
scene.cycles.transparent_max_bounces=190
scene.cycles.max_bounces=2
scene.world.node_tree.nodes['Background'].inputs[0].default_value=(.23,.34,.49,1)
bpy.ops.object.light_add(type='POINT',location=(0,-7.55,-.55))
lamp=bpy.context.object;lamp.data.energy=273;lamp.data.color=(1,.231,.033)
bpy.ops.object.light_add(type='SUN',location=(3,8,20))
lamp=bpy.context.object;lamp.data.energy=1.45;lamp.data.color=(1,.86,.67);lamp.rotation_euler=(.52,-.41,.25)
render('damage-volume',(-15,-17,6),(0,-5.8,-.15),55,1200,690)
