# Offline render directly from the same FLX7 UFO asset that is embedded in the DLL.
# Run: blender -b --factory-startup --python Tools/preview_ufo_blender.py
import bpy, gzip, struct, io, math
from pathlib import Path
from mathutils import Vector
root=Path(__file__).resolve().parents[1]
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
f=io.BytesIO(gzip.decompress((root/'Source/Assets/Fleet/ufo.flx').read_bytes()))
def read(fmt):return struct.unpack('<'+fmt,f.read(struct.calcsize('<'+fmt)))
def string():return f.read(read('i')[0]).decode()
assert f.read(4)==b'FLX7'
bounds=read('6f');read('3f');read('12f');read('3f');read('f');f.read(read('i')[0]*16)
for _ in range(read('i')[0]):string();f.read(read('i')[0])
count=read('i')[0]
for j in range(count):
 n=string();role,side,ti=read('3i');rgb=read('3f');pv=read('3f');axis=read('3f');ch=read('i')[0]
 if ch:f.read(25*7*4)
 num=read('i')[0];verts=[];normals=[]
 for k in range(num):
  x,y,z,nx,ny,nz,u,v=read('8f')
  verts.append((x+pv[0],-(z+pv[2]),y+pv[1]));normals.append((nx,-nz,ny))
 mesh=bpy.data.meshes.new('UFO '+n);mesh.from_pydata(verts,[],[(i,i+1,i+2) for i in range(0,num,3)]);mesh.update()
 obj=bpy.data.objects.new(n,mesh);bpy.context.collection.objects.link(obj)
 mat=bpy.data.materials.new(n+str(role));mat.use_nodes=True;p=mat.node_tree.nodes.get('Principled BSDF')
 p.inputs['Base Color'].default_value=(*rgb,1);p.inputs['Metallic'].default_value=.72 if role==0 else .0;p.inputs['Roughness'].default_value=.32
 if role==16:
  p.inputs['Emission Color'].default_value=(*rgb,1);p.inputs['Emission Strength'].default_value=3.0
 obj.data.materials.append(mat)
 for poly in mesh.polygons:poly.use_smooth=True
try:
 mesh.normals_split_custom_set_from_vertices(normals)
except:pass
scene=bpy.context.scene
scene.render.engine='CYCLES';scene.cycles.samples=40;scene.cycles.use_denoising=False
scene.render.resolution_x=1000;scene.render.resolution_y=680;scene.render.resolution_percentage=100
scene.world.color=(.045,.055,.075)
scene.world.use_nodes=True;scene.world.node_tree.nodes.get('Background').inputs[0].default_value=(.018,.025,.045,1)
scene.world.node_tree.nodes.get('Background').inputs[1].default_value=.5
def area(name,pos,energy,color,size):
 l=bpy.data.lights.new(name,'AREA');l.energy=energy;l.color=color;l.shape='DISK';l.size=size
 o=bpy.data.objects.new(name,l);bpy.context.collection.objects.link(o);o.location=pos;o.rotation_euler=(-o.location).to_track_quat('-Z','Y').to_euler()
area('Cold key',(4,-6,8),1700,(.62,.8,1),6)
area('Steel rim',(-6,5,6),2100,(.48,.67,1),5)
area('Subtle warm bounce',(5,5,-4),900,(.85,.67,.5),5)
area('Underside angle',(-3,-3,-7),1300,(.22,.52,.77),5)
cam=bpy.data.cameras.new('Preview');camera=bpy.data.objects.new('Preview',cam);bpy.context.collection.objects.link(camera);scene.camera=camera;cam.type='ORTHO';cam.ortho_scale=12.7
scene.view_settings.view_transform='AgX'
scene.use_nodes=True;nodes=scene.node_tree.nodes;nodes.clear();layers=nodes.new('CompositorNodeRLayers');glare=nodes.new('CompositorNodeGlare');glare.glare_type='FOG_GLOW';glare.threshold=1.5;glare.quality='HIGH';output=nodes.new('CompositorNodeComposite');scene.node_tree.links.new(layers.outputs['Image'],glare.inputs['Image']);scene.node_tree.links.new(glare.outputs['Image'],output.inputs['Image'])
for name,pos in [('UFO_171_Top',(10,-11,6)),('UFO_171_Underside',(8,-10,-7))]:
 camera.location=pos;camera.rotation_euler=(-camera.location).to_track_quat('-Z','Y').to_euler()
 scene.render.filepath=str(root/'Previews'/ (name+'.png'));bpy.ops.render.render(write_still=True)
