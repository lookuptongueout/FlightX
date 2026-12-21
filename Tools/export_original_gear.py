# Run from the project directory with Blender:
# blender -b YOUR_ORIGINAL.blend -P Tools/export_original_gear.py -- Source/OriginalGear.bin
import bpy, struct, sys
from mathutils import Vector
from pathlib import Path

def chunks_for(o, split):
    m=o.data
    m.calc_loop_triangles()
    uvs=m.uv_layers.active.data
    parent=list(range(len(m.vertices)))
    def root(a):
        while a!=parent[a]:
            parent[a]=parent[parent[a]]
            a=parent[a]
        return a
    for e in m.edges:
        a,b=map(root,e.vertices)
        if a!=b: parent[b]=a
    def point(v):
        w=o.matrix_world@v
        return Vector((-w.y*.1,w.z*.1,w.x*.1-2.185935))
    coords=[point(v.co) for v in m.vertices]
    islands={}
    for i in range(len(coords)): islands.setdefault(root(i),[]).append(i)
    memberships={}
    for ids in islands.values():
        mid=[(min(coords[i][axis] for i in ids)+max(coords[i][axis] for i in ids))/2 for axis in range(3)]
        idx=(0 if mid[2]>1.8 else (1 if mid[0]<0 else 2)) if split else 0
        for i in ids: memberships[i]=idx
    buffers=[bytearray() for _ in range(3 if split else 1)]
    nm=o.matrix_world.to_3x3().inverted().transposed()
    for tri in m.loop_triangles:
        group=memberships[tri.vertices[0]]
        assert all(memberships[i]==group for i in tri.vertices)
        for li in (tri.loops[0],tri.loops[2],tri.loops[1]):
            p=coords[m.loops[li].vertex_index]
            n=(nm@m.corner_normals[li].vector).normalized()
            uv=uvs[li].uv
            buffers[group]+=struct.pack('<8f',*p,-n.y,n.z,n.x,*uv)
    return buffers

out=Path(sys.argv[sys.argv.index('--')+1])
groups=chunks_for(bpy.data.objects['F-35-landingOn'],True)+chunks_for(bpy.data.objects['F-35-landingOff'],False)
with out.open('wb') as f:
    f.write(b'DFG4')
    f.write(struct.pack('<I',len(groups)))
    for buf in groups:
        f.write(struct.pack('<I',len(buf)//32))
        f.write(buf)
print('Exported triangle counts:',[len(b)//96 for b in groups], 'to',out)
