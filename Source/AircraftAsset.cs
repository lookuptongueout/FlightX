using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UObject=UnityEngine.Object;

namespace DriftFlight.CarX
{
    internal sealed class AircraftAsset : IDisposable
    {
        readonly FleetAsset fleet=new FleetAsset();
        public FleetAsset.Geometry FleetGeometry(int id)=>fleet.Get(id);
        readonly List<UObject> resources=new List<UObject>();
        readonly List<Mesh> meshes=new List<Mesh>();
        readonly List<string> names=new List<string>();
        Material skin,glass;
        SurfaceRig rig;
        CockpitRig cockpit;
        bool ready;
        static byte[] Bytes(string name){
            using(var s=PackedAsset.Open(typeof(AircraftAsset).Assembly,"DriftFlight."+name)){
                if(s==null)throw new InvalidDataException(name+" missing.");
                using(var m=new MemoryStream()){s.CopyTo(m);return m.ToArray();}
            }
        }
        Texture2D Texture(string name,bool linear)
        {
            var t=new Texture2D(2,2,TextureFormat.RGBA32,true,linear);resources.Add(t);
            var type=Type.GetType("UnityEngine.ImageConversion, UnityEngine.ImageConversionModule",false);
            var load=type?.GetMethod("LoadImage",new[]{typeof(Texture2D),typeof(byte[]),typeof(bool)});
            if(load==null||!(bool)load.Invoke(null,new object[]{t,Bytes(name),true}))throw new InvalidOperationException("Could not decode "+name);
            t.name=name;t.anisoLevel=4;return t;
        }
        Material MaterialFor(Shader shader,Color tint){
            var m=new Material(shader);resources.Add(m);
            foreach(var key in new[]{"_BaseColor","_Color","_UnlitColor"})if(m.HasProperty(key))m.SetColor(key,tint);
            return m;
        }
        public void Prepare()
        {
            if(ready)return;
            try{
                var shader=Shader.Find("HDRP/Lit");if(!shader)shader=Shader.Find("Standard");if(!shader)shader=Shader.Find("HDRP/Unlit");if(!shader)shader=Shader.Find("Unlit/Texture");
                if(!shader)throw new InvalidOperationException("No compatible aircraft shader.");
                skin=MaterialFor(shader,Color.white);
                glass=MaterialFor(shader,new Color(.06f,.11f,.15f,1));
                if(glass.HasProperty("_Smoothness"))glass.SetFloat("_Smoothness",.92f);
                if(skin.HasProperty("_Smoothness"))skin.SetFloat("_Smoothness",.32f);
                // Texture decoding is optional; spawn remains usable even without ImageConversion.
                try{
                    Texture2D color=Texture("Albedo.jpg",false);
                    foreach(var key in new[]{"_BaseColorMap","_MainTex","_UnlitColorMap"})if(skin.HasProperty(key))skin.SetTexture(key,color);
                    if(skin.HasProperty("_MaskMap")){
                        skin.SetTexture("_MaskMap",Texture("Mask.png",true));
                        skin.EnableKeyword("_MASKMAP");
                    }
                }catch(Exception ex){
                    foreach(var key in new[]{"_BaseColor","_Color","_UnlitColor"})if(skin.HasProperty(key))skin.SetColor(key,new Color(.36f,.38f,.42f));
                    UnityEngine.Debug.LogWarning("[DriftFlight] Aircraft texture fallback: "+ex.Message);
                }
                using(var r=new BinaryReader(new MemoryStream(Bytes("Aircraft.bin")))){
                    if(new string(r.ReadChars(4))!="DFA6"||r.ReadInt32()!=5)throw new InvalidDataException("Invalid aircraft asset.");
                    for(int i=0;i<5;i++){
                        int nl=r.ReadInt32();if(nl<1||nl>128)throw new InvalidDataException("Invalid mesh name");
                        string name=System.Text.Encoding.UTF8.GetString(r.ReadBytes(nl));
                        int n=r.ReadInt32();if(n<=0||n>65535||n%3!=0)throw new InvalidDataException("Invalid aircraft group");
                        var v=new Vector3[n];var normals=new Vector3[n];var uv=new Vector2[n];var ix=new int[n];
                        for(int j=0;j<n;j++){v[j]=new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());normals[j]=new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());uv[j]=new Vector2(r.ReadSingle(),r.ReadSingle());ix[j]=j;}
                        var mesh=new Mesh();resources.Add(mesh);mesh.name=name;mesh.vertices=v;mesh.normals=normals;mesh.uv=uv;mesh.triangles=ix;mesh.RecalculateBounds();mesh.RecalculateTangents();
                        names.Add(name);meshes.Add(mesh);
                    }
                    if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException("Unexpected aircraft data");
                }
                rig=new SurfaceRig(resources);rig.Load(skin);
                cockpit=new CockpitRig(resources);cockpit.Load(skin);
                ready=true;
            }catch{Dispose();throw;}
        }
        public CarXBinding Create(Vector3 position,Quaternion rotation,bool remote,int aircraftId=0)
        {
            if(aircraftId!=0)return fleet.Create(aircraftId,position,rotation,remote);
            Prepare();
            var root=new GameObject(remote?"DriftFlight_RemoteAircraft":"DriftFlight_LocalAircraft");
            try{
                root.transform.SetPositionAndRotation(position,rotation);
                var rb=root.AddComponent<Rigidbody>();rb.mass=1350f;rb.useGravity=!remote;rb.isKinematic=true;
                rb.interpolation=RigidbodyInterpolation.Interpolate;rb.detectCollisions=false;
                var link=new CarXBinding{Body=rb,Standalone=true,AssetCanopy=null};
                for(int i=1;i<meshes.Count;i++){
                    if(i==2)continue;
                    var go=new GameObject(names[i]);go.transform.SetParent(root.transform,false);
                    go.AddComponent<MeshFilter>().sharedMesh=meshes[i];
                    go.AddComponent<MeshRenderer>().sharedMaterial=(i==1||i>=3)?glass:skin;
                    
                    if(i==1)link.AssetCanopy=go.transform;
                }
                rig.Build(link,skin);cockpit.Build(link,skin);
                link.VisualBounds=meshes[0].bounds;
                link.CanopyBounds=CarXBinding.BoundsInBody(link.AssetCanopy,root.transform);
                // Compound arcade collision proxy: fuselage, wings, and tail planes.
                Box(root,new Vector3(0,-.10f,.15f),new Vector3(2.1f,2.05f,14.5f),0);
                Box(root,new Vector3(-3.25f,-.30f,-1.05f),new Vector3(5.1f,.46f,3.65f),-20);
                Box(root,new Vector3(3.25f,-.30f,-1.05f),new Vector3(5.1f,.46f,3.65f),20);
                Box(root,new Vector3(-2.15f,.23f,-5.5f),new Vector3(3.0f,.50f,2.7f),-12);
                Box(root,new Vector3(2.15f,.23f,-5.5f),new Vector3(3.0f,.50f,2.7f),12);
                rb.centerOfMass=new Vector3(0,-.25f,-.15f);
                return link;
            }catch{root.SetActive(false);UObject.Destroy(root);throw;}
        }
        internal static void Box(GameObject root,Vector3 pos,Vector3 size,float yaw){
            var go=new GameObject("DriftFlight_CollisionProxy");go.transform.SetParent(root.transform,false);go.transform.localPosition=pos;go.transform.localRotation=Quaternion.Euler(0,yaw,0);var c=go.AddComponent<BoxCollider>();c.size=size;
        }
        public void Dispose(){
            fleet.Dispose();
            foreach(var r in resources)if(r)UObject.Destroy(r);
            resources.Clear();meshes.Clear();names.Clear();ready=false;rig=null;cockpit=null;
        }
    }
}
