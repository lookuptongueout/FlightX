using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UObject=UnityEngine.Object;
namespace DriftFlight.CarX {
    internal sealed class HingedSurface {
        public Transform Hinge;
        public Vector3 Axis;
        public int Kind,Side;
        float angle;
        public void Set(float value,float dt) {
            angle=Mathf.MoveTowards(angle,value,dt*100f);
            if(Hinge)Hinge.localRotation=Quaternion.AngleAxis(angle,Axis);
        }
        public void Reset(){angle=0;if(Hinge)Hinge.localRotation=Quaternion.identity;}
    }
    internal sealed class SurfaceRig {
        sealed class Part {public string Name;public Vector3 Pivot,Axis;public int Kind,Side;public Mesh Skin,Cap;}
        readonly List<Part> parts=new List<Part>();
        readonly List<UObject> resources;
        Mesh fixedSkin,fixedCap;
        Material seam;
        public SurfaceRig(List<UObject> owned){resources=owned;}
        static Vector3 ReadV(BinaryReader r)=>new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
        Mesh ReadMesh(BinaryReader r,string name,Vector3 pivot){
            int count=r.ReadInt32();if(count==0)return null;
            if(count<0||count>160000||count%3!=0)throw new InvalidDataException("Bad articulated mesh: "+name);
            var mesh=new Mesh{ name=name };resources.Add(mesh);
            if(count>65535)mesh.indexFormat=IndexFormat.UInt32;
            var v=new Vector3[count];var n=new Vector3[count];var uv=new Vector2[count];var ix=new int[count];
            for(int j=0;j<count;j++){v[j]=ReadV(r)-pivot;n[j]=ReadV(r);uv[j]=new Vector2(r.ReadSingle(),r.ReadSingle());ix[j]=j;}
            mesh.vertices=v;mesh.normals=n;mesh.uv=uv;mesh.triangles=ix;mesh.RecalculateBounds();mesh.RecalculateTangents();
            return mesh;
        }
        public void Load(Material skin){
            using(var stream=PackedAsset.Open(typeof(SurfaceRig).Assembly,"DriftFlight.Rig.bin"))
            using(var r=new BinaryReader(stream??throw new InvalidDataException("Rig missing"))){
                if(new string(r.ReadChars(4))!="DFR9")throw new InvalidDataException("Rig format");
                int count=r.ReadInt32();if(count!=12)throw new InvalidDataException("Rig part count");
                fixedSkin=ReadMesh(r,"Fixed airframe",Vector3.zero);fixedCap=ReadMesh(r,"Fixed seam faces",Vector3.zero);
                for(int i=0;i<count;i++){
                    int nl=r.ReadInt32();if(nl<=0||nl>80)throw new InvalidDataException("Rig part name");
                    var p=new Part{Name=System.Text.Encoding.UTF8.GetString(r.ReadBytes(nl)),Kind=r.ReadInt32(),Side=r.ReadInt32(),Pivot=ReadV(r),Axis=ReadV(r)};
                    if(p.Kind<1||p.Kind>4||Mathf.Abs(p.Side)!=1||p.Axis.sqrMagnitude<.95f)throw new InvalidDataException("Rig hinge parameters");
                    p.Skin=ReadMesh(r,p.Name,p.Pivot);p.Cap=ReadMesh(r,p.Name+" seam",p.Pivot);parts.Add(p);
                }
                if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException("Rig trailing bytes");
            }
            seam=new Material(skin.shader);resources.Add(seam);
            foreach(var key in new[]{"_BaseColor","_Color","_UnlitColor"})if(seam.HasProperty(key))seam.SetColor(key,new Color(.14f,.15f,.16f));
            if(seam.HasProperty("_Smoothness"))seam.SetFloat("_Smoothness",.28f);
            if(seam.HasProperty("_CullMode"))seam.SetFloat("_CullMode",0);
            if(seam.HasProperty("_DoubleSidedEnable")){seam.SetFloat("_DoubleSidedEnable",1);seam.EnableKeyword("_DOUBLESIDED_ON");}
        }
        static Transform Child(Transform parent,string name,Mesh mesh,Material m){
            var o=new GameObject(name);o.transform.SetParent(parent,false);
            o.AddComponent<MeshFilter>().sharedMesh=mesh;o.AddComponent<MeshRenderer>().sharedMaterial=m;return o.transform;
        }
        public void Build(CarXBinding link,Material skin){
            var root=link.Body.transform;
            link.Aircraft=Child(root,"F-35 fixed airframe",fixedSkin,skin);
            if(fixedCap)Child(link.Aircraft,"Fixed seam faces",fixedCap,seam);
            link.Surfaces=new HingedSurface[parts.Count];
            for(int i=0;i<parts.Count;i++){
                var p=parts[i];var t=Child(root,p.Name,p.Skin,skin);t.localPosition=p.Pivot;
                if(p.Cap)Child(t,"Sealed edges",p.Cap,seam);
                link.Surfaces[i]=new HingedSurface{ Hinge=t,Axis=p.Axis.normalized,Kind=p.Kind,Side=p.Side};
            }
        }
    }
}
