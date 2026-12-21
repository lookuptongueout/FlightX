using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UObject=UnityEngine.Object;
namespace DriftFlight.CarX {
    // Rigid full-scale original assemblies and seven independently articulated
    // textured doors, fitted articulated wheel carriers and smooth stow slides.
    // Original triangle dimensions are preserved, no visibility or scale tricks.
    internal sealed class OriginalGearAsset {
        static readonly Vector3 Center=new Vector3(0f,.671997f,0f);
        static readonly Vector3 Size=new Vector3(13.15904f,4.00102f,15.72922f);
        static readonly Vector3[] Wheels={new Vector3(0f,-2.370f,3.780f),new Vector3(-2.173f,-2.129f,-2.077f),new Vector3(2.173f,-2.127f,-2.069f)};
        static readonly float[] Radii={.2775f,.436f,.436f};
        static readonly Vector3[] Hinges={new Vector3(0f,-.65f,3.68f),new Vector3(-1.865f,-.45f,-2.315f),new Vector3(1.865f,-.45f,-2.314f)};
        // Longitudinal stowage moves wheel centres into the original nose/main wells.
        
        readonly List<GameObject> objects=new List<GameObject>();
        readonly List<Mesh> meshes=new List<Mesh>();
        readonly Dictionary<Renderer,bool> originals=new Dictionary<Renderer,bool>();
        readonly List<GearPart> units=new List<GearPart>();
        struct GearPart {public Transform Primary,Carrier;public Vector3 Home,Axis,TwistAxis,Slide;public float Angle,Twist;}
        readonly List<Door> doors=new List<Door>();
        struct Door{public Transform Hinge;public Vector3 Axis;public float Angle;}
        Vector3 scale;Bounds bounds;
        FleetGear generic;
        FleetAsset.Geometry model;
        public Vector3 Map(Vector3 p)=>bounds.center+Vector3.Scale(p-Center,scale);
        public Vector3 Wheel(int i)=>model!=null?model.Wheels[i]:Map(Wheels[i]);
        public float Radius(int i)=>model!=null?model.Radius[i]:Radii[i]*Mathf.Min(scale.y,scale.z);
        public Vector3 Hinge(int i)=>model!=null?model.Wheels[i]+Vector3.up*model.Radius[i]*2:Map(Hinges[i]);
        public Vector3 Contact(int i)=>Wheel(i)-Vector3.up*Radius(i);
        static Vector3 V(BinaryReader r)=>new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
        public void Build(CarXBinding link){
            if(link.AircraftId!=0){model=link.FleetGeometry;generic=new FleetGear(link);generic.Build();return;}
            bounds=link.VisualBounds;scale=Vector3.Scale(bounds.size,new Vector3(1/Size.x,1/Size.y,1/Size.z));
            if(Mathf.Min(scale.x,scale.y,scale.z)<=.05f)throw new InvalidOperationException("Invalid original gear scale.");
            var original=link.Aircraft.GetComponent<Renderer>();if(!original||!original.sharedMaterial)throw new InvalidOperationException("Missing airframe material.");
            using(var stream=PackedAsset.Open(typeof(OriginalGearAsset).Assembly,"DriftFlight.HingedGear.bin"))
            using(var reader=new BinaryReader(stream??throw new InvalidDataException("Hinged gear asset missing"))){
                if(new string(reader.ReadChars(4))!="DFG8")throw new InvalidDataException("Hinged gear asset format");
                int unitsCount=(int)reader.ReadUInt32();if(unitsCount<3||unitsCount>96)throw new InvalidDataException("Gear component count");
                int count=(int)reader.ReadUInt32();if(count!=7)throw new InvalidDataException("Door count");
                ScanOriginals(link);
                for(int i=0;i<unitsCount;i++){
                    var pivot=Map(V(reader));var axis=Vector3.Scale(V(reader),scale).normalized;float angle=reader.ReadSingle();
                    var child=Map(V(reader));var childAxis=Vector3.Scale(V(reader),scale).normalized;float twist=reader.ReadSingle();
                    var slide=Vector3.Scale(V(reader),scale);
                    var outer=new GameObject("DriftFlight_GearHinge "+(i+1));objects.Add(outer);
                    outer.transform.SetParent(link.Body.transform,false);outer.transform.localPosition=pivot;
                    var carrier=ReadMesh(reader,link,original,child,"Gear "+(i+1));
                    carrier.SetParent(outer.transform,false);carrier.localPosition=child-pivot;
                    units.Add(new GearPart{Primary=outer.transform,Carrier=carrier,Home=pivot,Axis=axis,Angle=angle,TwistAxis=childAxis,Twist=twist,Slide=slide});
                }
                for(int i=0;i<count;i++){
                    var pivot=Map(V(reader));var axis=Vector3.Scale(V(reader),scale).normalized;float angle=reader.ReadSingle();
                    doors.Add(new Door{Hinge=ReadMesh(reader,link,original,pivot,"Gear door "+(i+1)),Axis=axis,Angle=angle});
                }
                if(stream.Position!=stream.Length)throw new InvalidDataException("Trailing gear data");
            }
            Update(1);
        }
        Transform ReadMesh(BinaryReader r,CarXBinding link,Renderer original,Vector3 pivot,string name){
            int n=r.ReadInt32();if(n<=0||n>65535||n%3!=0)throw new InvalidDataException("Invalid "+name);
            var vertices=new Vector3[n];var normals=new Vector3[n];var uv=new Vector2[n];var ix=new int[n];
            for(int i=0;i<n;i++){vertices[i]=Map(V(r))-pivot;var normal=V(r);normals[i]=new Vector3(normal.x/scale.x,normal.y/scale.y,normal.z/scale.z).normalized;uv[i]=new Vector2(r.ReadSingle(),r.ReadSingle());ix[i]=i;}
            var mesh=new Mesh{name="FlightX "+name};meshes.Add(mesh);mesh.vertices=vertices;mesh.normals=normals;mesh.uv=uv;mesh.triangles=ix;mesh.RecalculateBounds();mesh.RecalculateTangents();
            var go=new GameObject("DriftFlight_"+name);objects.Add(go);go.transform.SetParent(link.Body.transform,false);go.transform.localPosition=pivot;
            go.AddComponent<MeshFilter>().sharedMesh=mesh;var mr=go.AddComponent<MeshRenderer>();mr.sharedMaterial=original.sharedMaterial;
            var block=new MaterialPropertyBlock();original.GetPropertyBlock(block);mr.SetPropertyBlock(block);return go.transform;
        }
        void ScanOriginals(CarXBinding link){
            var car=link.Car as Component;if(car&&!link.Standalone)Scan(car.GetComponentsInChildren<Transform>(true));
            Scan(link.Body.GetComponentsInChildren<Transform>(true));
        }
        void Scan(Transform[] all){
            foreach(var t in all){
                if(!string.Equals(t.name,"F-35-landingOff",StringComparison.OrdinalIgnoreCase)&&!string.Equals(t.name,"F-35-landingOn",StringComparison.OrdinalIgnoreCase)&&!string.Equals(t.name,"F-35-landingOnLight",StringComparison.OrdinalIgnoreCase))continue;
                foreach(var r in t.GetComponentsInChildren<Renderer>(true))if(!originals.ContainsKey(r)){originals.Add(r,r.enabled);r.enabled=false;}
            }
        }
        public void Update(float progress){
            if(generic!=null){generic.Update(progress);return;}
            float fold=GearAnimation.Fold(progress),open=GearAnimation.Doors(progress);
            foreach(var u in units)if(u.Primary&&u.Carrier){
                u.Primary.localRotation=Quaternion.AngleAxis(u.Angle*fold,u.Axis);
                u.Primary.localPosition=u.Home+u.Slide*GearAnimation.StowSlide(fold);
                u.Carrier.localRotation=Quaternion.AngleAxis(u.Twist*GearAnimation.CarrierTwist(fold),u.TwistAxis);
            }
            foreach(var d in doors)if(d.Hinge)d.Hinge.localRotation=Quaternion.AngleAxis(d.Angle*open,d.Axis);
        }
        public void Restore(){
            if(generic!=null){generic.Dispose();generic=null;model=null;}
            foreach(var p in originals)if(p.Key)p.Key.enabled=p.Value;
            foreach(var go in objects)if(go){go.SetActive(false);UObject.Destroy(go);}
            foreach(var mesh in meshes)if(mesh)UObject.Destroy(mesh);
            originals.Clear();doors.Clear();units.Clear();objects.Clear();meshes.Clear();
        }
    }
}
