import sys,bpy,math,numpy as np,xml.etree.ElementTree as ET
from pathlib import Path
from mathutils import Vector,Euler
sys.path.insert(0,str(Path("Tools").resolve()))
import ac3d
src=Path('Models/Interiors').resolve()
configs={
'f15':('Cockpit/all-interior.xml',(-5.11,1.45,0)),
'an12':('Interior/Panel/panel.xml',(.67,.39,-.51))}
def cv(v):return Vector((-v[2],-v[0],v[1]))
def mat(f,t,c):
 tex=(f.parent/t).resolve() if t else None
 key=str(tex) if tex and tex.is_file() else str(c)
 if key in mats:return mats[key]
 m=mats[key]=bpy.data.materials.new('original')
 m.diffuse_color=(*c[:3],1)
 if tex and tex.is_file() and root in tex.parents:
  try:
   used.add(tex)
   image=bpy.data.images.load(str(tex),check_existing=True)
   m.use_nodes=True
   nt=m.node_tree;n=nt.nodes.new('ShaderNodeTexImage');n.image=image
   nt.nodes.active=n
   nt.links.new(n.outputs[0],nt.nodes.get('Principled BSDF').inputs['Base Color'])
  except Exception as e:raise RuntimeError(tex) from e
 return m
def resolve(f,path):
 if not path:return None
 if '/Models/' in path:p=root/'Models'/path.split('/Models/')[1]
 else:p=f.parent/path.strip()
 p=p.resolve()
 return p if root in p.parents and p.is_file() else None
def add(f,pos=Vector(),rot=Euler((0,0,0)).to_matrix(),d=0):
 if not f or d>6:return
 used.add(f)
 if f.suffix=='.xml':
  try:doc=ET.parse(f).getroot()
  except:return
  add(resolve(f,doc.findtext('path')),pos,rot,d+1)
  for item in doc.findall('model'):
   def val(s):return float(item.findtext('offsets/'+s,'0'))
   off=Vector((val('y-m'),-val('x-m'),val('z-m')))
   r=Euler(tuple(math.radians(val(v+'-deg')) for v in ['pitch','roll','heading'])).to_matrix()
   add(resolve(f,item.findtext('path')),pos+rot@off,rot@r,d+1)
  return
 if f.suffix!='.ac':return
 if f in cache:
  for ob in cache[f]:
   o=ob.copy();sc.collection.objects.link(o);o.location=pos;o.rotation_euler=rot.to_euler()
  return
 try:colors,parts=ac3d.read(f)
 except:return
 cache[f]=[]
 for q in parts:
  if q['tex'].lower().startswith('windowice') or q['name'].lower() in ['glass','canopy','vitres','glass.001']:continue
  faces=[i for i in q['faces'] if colors[i[0]][3]<.7]
  if not faces:continue
  me=bpy.data.meshes.new(q['name'])
  me.from_pydata([cv(v) for v in q['vertices']],[],[list(i[1]) for i in faces]);me.update()
  uv=me.uv_layers.new()
  idx={}
  for face,(mi,ids,uvs,flag) in zip(me.polygons,faces):
   if mi not in idx:idx[mi]=len(idx);me.materials.append(mat(f,q['tex'],colors[mi]))
   face.material_index=idx[mi]
   for loop,pair in zip(face.loop_indices,uvs):uv.data[loop].uv=pair
  o=bpy.data.objects.new(q['name'],me);sc.collection.objects.link(o);cache[f].append(o);o.location=pos;o.rotation_euler=rot.to_euler()

# Load geometry, UVs and XML placement metadata only. No simulator logic.
import gzip,struct,tempfile
from collections import defaultdict
for k,(path,eye) in configs.items():
 root=src/k
 bpy.ops.wm.read_factory_settings(use_empty=True)
 sc=bpy.context.scene;mats={};cache={};used=set()
 add(root/'Models'/path)
 bpy.context.view_layer.update()
 origin=cv((eye[0],eye[1],-eye[2]))
 groups=defaultdict(bytearray);textures={};images=[]
 for ob in sc.objects:
  me=ob.data; me.calc_loop_triangles()
  rel=[ob.matrix_world@v.co-origin for v in me.vertices]
  if not rel or max(v.y for v in rel)<-.19:continue
  name=ob.name.split('.')[0].lower()
  channel='shell'
  if k=='f15':
   if 'hud-glass-mount' in name:channel='post'
   elif 'stick' in name:channel='stick'
   elif 'throttle' in name and 'panel' not in name:channel='lever'
   elif 'rudder-pedal' in name:channel='pedal1' if 'right' in name else 'pedal-1'
  elif name in ['t1','t2','t3','t4']:channel='lever'
  elif name in ['seat','seatblock','planchet','engineer','engineer_corner']:continue
  uv=me.uv_layers.active.data
  for tri in me.loop_triangles:
   a,b,c=[rel[j] for j in tri.vertices]
   if min(v.y for v in (a,b,c))>1.65 or max(v.y for v in (a,b,c))<-.19:continue
   if max(abs(f) for v in (a,b,c) for f in v)>3.2:continue
   if max(v.z for v in (a,b,c))>-.04 and min(v.z for v in (a,b,c))<.12 and max(v.y for v in (a,b,c))<.2:continue
   axis=(b-a).cross(c-a)
   if axis.length<1.e-10:continue
   axis.normalize()
   matl=me.materials[tri.material_index]
   tex=next((n.image for n in matl.node_tree.nodes if n.type=="TEX_IMAGE"),None) if matl.node_tree else None
   if tex and tex not in textures:
    textures[tex]=len(images)
    with tempfile.TemporaryDirectory() as tmp:
     dest=Path(tmp)/'img.png'
     if max(tex.size)>1024:tex.scale(*[max(1,round(n*1024/max(tex.size))) for n in tex.size])
     tex.file_format='PNG';tex.save(filepath=str(dest));images.append(dest.read_bytes())
   rgb=(255,255,255) if tex else tuple(int(min(1,max(0,f))**.4545*255) for f in matl.diffuse_color[:3])
   # Put HUD glass and forward framing on the switchable clear-view layer.
   sight=channel=='shell' and any(v.y>.025 and abs(v.x)<.29*v.y and -.06*v.y<v.z<.13*v.y for v in (a,b,c))
   buf=groups[('post' if sight else channel,textures.get(tex,-1),rgb)]
   for v,loop in zip((a,b,c),tri.loops):
    buf.extend(struct.pack('<8e',v.x,v.z,v.y,axis.x,axis.z,axis.y,*uv[loop].uv))
 chunks=[(key,buf[i:i+960000]) for key,buf in sorted(groups.items()) for i in range(0,len(buf),960000)]
 out=bytearray(b'CAB1'+struct.pack('<i',len(images)))
 for img in images:out+=struct.pack('<i',len(img))+img
 out+=struct.pack('<i',len(chunks))
 for (channel,ix,rgb),buf in chunks:out+=struct.pack('<B',len(channel))+channel.encode()+struct.pack('<i3Bi',ix,*rgb,len(buf)//16)+buf
 file=Path('Source/Assets/Decks')/(k+'-interior.bin')
 file.write_bytes(gzip.compress(out,6,mtime=0))
 print('Cabin',k,sorted(set(q[0] for q in groups)),len(chunks),len(images),sum(len(v)//48 for v in groups.values()),file.stat().st_size,flush=True)
 if '--inventory' in sys.argv:
  Path(k+'-used.txt').write_text(chr(10).join(sorted(str(item.relative_to(root)) for item in used)))
