using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;

namespace DriftFlight.CarX {
    internal sealed partial class FleetCockpit {
        readonly List<Texture2D> images=new List<Texture2D>();
        Vector3 Pivot(string channel){
            if(channel=="stick")return new Vector3(0,-.55f,.401f);
            if(channel=="lever")return link.Profile.Key=="f15"?new Vector3(-.35f,-.638f,.3675f):new Vector3(.32f,-.75f,.573f);
            if(channel.StartsWith("pedal"))return new Vector3(channel=="pedal1"?.2f:-.2f,-.81f,.95f);
            return Vector3.zero;
        }
        void LoadInterior(){
            using(var stream=PackedAsset.Open(typeof(FleetCockpit).Assembly,"DriftFlight.Deck."+link.Profile.Key+"-interior.bin"))
            using(var r=new BinaryReader(stream)){
                if(r.ReadInt32()!=0x31424143)throw new InvalidDataException("Interior format");
                int count=r.ReadInt32();
                if(count<1||count>256)throw new InvalidDataException("Interior textures");
                var load=Type.GetType("UnityEngine.ImageConversion, UnityEngine.ImageConversionModule",true)
                    .GetMethod("LoadImage",new[]{typeof(Texture2D),typeof(byte[]),typeof(bool)});
                for(int i=0;i<count;i++){
                    int size=r.ReadInt32();
                    if(size<=0||size>8000000)throw new InvalidDataException("Interior image size");
                    var image=new Texture2D(2,2,TextureFormat.RGBA32,true,false);
                    images.Add(image);
                    if(!(bool)load.Invoke(null,new object[]{image,PackedAsset.ReadExactly(r,size),true}))throw new InvalidDataException("Interior PNG");
                    image.anisoLevel=4;
                }
                int groups=r.ReadInt32();
                if(groups<1||groups>512)throw new InvalidDataException("Interior parts");
                for(int i=0;i<groups;i++){
                    string name=new string(r.ReadChars(r.ReadByte()));
                    var pivot=Pivot(name);
                    if(!channels.TryGetValue(name,out var joint)){
                        channels[name]=joint=Group(name,panel);joint.localPosition=pivot;
                    }
                    int ti=r.ReadInt32();
                    var mat=Mat(new Color(r.ReadByte()/255f,r.ReadByte()/255f,r.ReadByte()/255f),.18f);
                    if(ti>=0)foreach(var key in new[]{"_BaseColorMap","_MainTex","_UnlitColorMap"})
                        if(mat.HasProperty(key))mat.SetTexture(key,images[ti]);
                    if(mat.HasProperty("_DoubleSidedEnable")){mat.SetFloat("_DoubleSidedEnable",1);mat.EnableKeyword("_DOUBLESIDED_ON");}
                    foreach(var key in new[]{"_CullMode","_Cull","_CullModeForward"})if(mat.HasProperty(key))mat.SetInt(key,0);
                    int n=r.ReadInt32();
                    if(n<=0||n>60000||n%3!=0)throw new InvalidDataException("Interior mesh");
                    var v=new Vector3[n];var normals=new Vector3[n];var uv=new Vector2[n];var ix=new int[n];
                    for(int j=0;j<n;j++){
                        v[j]=Read(r)-pivot;normals[j]=Read(r);
                        uv[j]=new Vector2(Mathf.HalfToFloat(r.ReadUInt16()),Mathf.HalfToFloat(r.ReadUInt16()));ix[j]=j;
                    }
                    var mesh=new Mesh{name=name};meshes.Add(mesh);
                    mesh.vertices=v;mesh.normals=normals;mesh.uv=uv;mesh.triangles=ix;mesh.RecalculateBounds();mesh.UploadMeshData(true);
                    var go=Group("Interior",joint).gameObject;
                    go.AddComponent<MeshFilter>().sharedMesh=mesh;
                    go.AddComponent<MeshRenderer>().sharedMaterial=mat;
                }
            }
        }
    }
}
