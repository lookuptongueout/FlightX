using System;
using System.Collections.Generic;
using UnityEngine;
using Object=UnityEngine.Object;

namespace DriftFlight.CarX {
    // Private copies only. A single aircraft's damage must never edit a cached fleet mesh.
    internal sealed class Breakaway:IDisposable {
        readonly CarXBinding link;
        readonly Dictionary<MeshFilter,Mesh> original=new Dictionary<MeshFilter,Mesh>();
        readonly Dictionary<BoxCollider,(Vector3 center,Vector3 size)> proxies=new Dictionary<BoxCollider,(Vector3,Vector3)>();
        readonly List<Mesh> copies=new List<Mesh>();
        readonly List<Falling> pieces=new List<Falling>();
        sealed class Falling {
            public Transform root;
            public Vector3 velocity,spin;
            public float age;
        }
        public Breakaway(CarXBinding source){link=source;}
        struct Vertex {
            public Vector3 position,normal;
            public Vector2 uv;
            public float distance;
            public static Vertex Cut(Vertex a,Vertex b){
                float t=a.distance/(a.distance-b.distance);
                return new Vertex{position=Vector3.Lerp(a.position,b.position,t),
                    normal=Vector3.Lerp(a.normal,b.normal,t).normalized,uv=Vector2.Lerp(a.uv,b.uv,t)};
            }
        }
        sealed class Slice {
            readonly List<Vector3> pos=new List<Vector3>(),normal=new List<Vector3>();
            readonly List<Vector2> uv=new List<Vector2>();
            readonly List<int> indices=new List<int>();
            readonly Vertex[] polygon=new Vertex[4];
            public void Add(Vertex[] tri,bool loose){
                int n=0;
                for(int i=0;i<3;i++){
                    var a=tri[i];var b=tri[(i+1)%3];
                    if((a.distance>0)==loose)polygon[n++]=a;
                    if((a.distance>0)!=(b.distance>0))polygon[n++]=Vertex.Cut(a,b);
                }
                int start=pos.Count;
                for(int i=0;i<n;i++){
                    var v=polygon[i];pos.Add(v.position);normal.Add(v.normal);uv.Add(v.uv);
                    if(i>=2){indices.Add(start);indices.Add(start+i-1);indices.Add(start+i);}
                }
            }
            public Mesh Build(){
                var mesh=new Mesh{name="FlightX fracture"};
                if(pos.Count>65535)mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
                mesh.SetVertices(pos);mesh.SetNormals(normal);mesh.SetUVs(0,uv);mesh.SetTriangles(indices,0);mesh.RecalculateBounds();
                return mesh;
            }
        }
        IEnumerable<MeshFilter> Skin(){
            if(link.FleetVisual!=null){
                foreach(var m in link.FleetVisual.Hull)yield return m;
                if(link.Profile.Rotor)foreach(var t in link.FleetVisual.Props)if(t.name.EndsWith("_tail"))yield return t.GetComponent<MeshFilter>();
            }else foreach(var m in link.Aircraft.GetComponentsInChildren<MeshFilter>())yield return m;
            if(link.Surfaces!=null)foreach(var s in link.Surfaces)foreach(var m in s.Hinge.GetComponentsInChildren<MeshFilter>())yield return m;
        }
        public void Separate(int flag,Vector3 velocity){
            var body=link.Body.transform;var bounds=link.VisualBounds;
            float side=flag==2?-1:1;
            var pivot=bounds.center+(flag==8?Vector3.back*bounds.extents.z*.74f:Vector3.right*bounds.extents.x*.67f*side);
            if(flag!=8)foreach(var proxy in body.GetComponentsInChildren<BoxCollider>()){
                if(proxy.name!="DriftFlight_CollisionProxy"||proxy.transform.localPosition.x*side<bounds.extents.x*.26f)continue;
                proxies[proxy]=(proxy.center,proxy.size);
                var size=proxy.size;float removed=size.x*.54f;size.x-=removed;proxy.size=size;
                proxy.center-=Vector3.right*(side*removed*.5f);
            }
            var root=new GameObject("FlightX separated section").transform;
            root.SetPositionAndRotation(body.TransformPoint(pivot),body.rotation);
            pieces.Add(new Falling{root=root,velocity=velocity+body.TransformDirection(side*3,-2,-3),spin=new Vector3(72,42*side,135*side)});
            foreach(var filter in Skin()){
                if(!filter||!filter.sharedMesh)continue;
                Mesh src=filter.sharedMesh;
                var matrix=body.worldToLocalMatrix*filter.transform.localToWorldMatrix;
                var positions=src.vertices;
                var distances=new float[positions.Length];bool touched=false;
                for(int i=0;i<positions.Length;i++){
                    var p=matrix.MultiplyPoint3x4(positions[i])-bounds.center;
                    float d=flag==8?-p.z-bounds.extents.z*(link.Profile.Rotor?.52f:.73f):side*p.x-bounds.extents.x*.52f+.142f*Mathf.Sin(27*p.z);
                    distances[i]=d;if(d>0)touched=true;
                }
                if(!touched)continue;
                if(!original.ContainsKey(filter))original.Add(filter,src);
                var remain=new Slice();var loose=new Slice();var tri=new Vertex[3];
                var ix=src.triangles;var normals=src.normals;var uv=src.uv;
                for(int i=0;i<ix.Length;i+=3){
                    for(int j=0;j<3;j++){
                        int k=ix[i+j];
                        tri[j]=new Vertex{position=positions[k],normal=normals[k],uv=uv[k],distance=distances[k]};
                    }
                    remain.Add(tri,false);loose.Add(tri,true);
                }
                var cut=remain.Build();var scrap=loose.Build();copies.Add(cut);copies.Add(scrap);
                filter.sharedMesh=cut;
                var chip=new GameObject("Detached "+filter.name);
                chip.transform.SetPositionAndRotation(filter.transform.position,filter.transform.rotation);
                chip.transform.localScale=filter.transform.lossyScale;chip.transform.SetParent(root,true);
                chip.AddComponent<MeshFilter>().sharedMesh=scrap;
                chip.AddComponent<MeshRenderer>().sharedMaterial=filter.GetComponent<MeshRenderer>().sharedMaterial;
            }
        }
        public void Tick(){
            for(int i=pieces.Count-1;i>=0;i--){
                var p=pieces[i];float dt=Time.deltaTime;p.age+=dt;
                if(!p.root||p.age>4){if(p.root)Object.Destroy(p.root.gameObject);pieces.RemoveAt(i);continue;}
                p.velocity=(p.velocity+Physics.gravity*dt)*Mathf.Exp(-.47f*dt);
                p.root.position+=p.velocity*dt;p.root.Rotate(p.spin*dt,Space.Self);
            }
        }
        public void Dispose(){
            foreach(var entry in proxies)if(entry.Key){entry.Key.center=entry.Value.center;entry.Key.size=entry.Value.size;}
            proxies.Clear();
            foreach(var item in original)if(item.Key)item.Key.sharedMesh=item.Value;
            foreach(var p in pieces)if(p.root)Object.Destroy(p.root.gameObject);
            foreach(var m in copies)if(m)Object.Destroy(m);
            pieces.Clear();copies.Clear();original.Clear();
        }
    }
}
