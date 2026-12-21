# Blender: blender -b ORIGINAL.blend -P Tools/export_aircraft.py -- Source/Assets/Aircraft.bin
import bpy,struct,sys
from pathlib import Path
from mathutils import Vector
names=['F-35-airframe','F-35-canopy','F-35-cockpit','F-35-instrGlass-nav','F-35-instrGlass-sensor']
out=Path(sys.argv[sys.argv.index('--')+1])
with out.open('wb') as f:
 f.write(b'DFA6');f.write(struct.pack('<I',len(names)))
 for name in names:
  ob=bpy.data.objects[name];mesh=ob.data;mesh.calc_loop_triangles()
  uv=mesh.uv_layers.active.data;nm=ob.matrix_world.to_3x3().inverted().transposed()
  nameb=name.encode();f.write(struct.pack('<I',len(nameb)));f.write(nameb)
  f.write(struct.pack('<I',3*len(mesh.loop_triangles)))
  for tri in mesh.loop_triangles:
   for li in (tri.loops[0],tri.loops[2],tri.loops[1]):
    w=ob.matrix_world@mesh.vertices[mesh.loops[li].vertex_index].co
    n=(nm@mesh.corner_normals[li].vector).normalized()
    f.write(struct.pack('<8f',-w.y*.1,w.z*.1,w.x*.1-2.185935,-n.y,n.z,n.x,*uv[li].uv))
  print(name,len(mesh.loop_triangles),'triangles')
