using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UObject=UnityEngine.Object;

namespace DriftFlight.CarX {
    // Only local aircraft get the imported exterior. The template supplies the
    // cockpit, gameplay rig and network identity without sending user files.
    internal sealed class CustomAircraft:IDisposable {
        public readonly AircraftProfile Profile;
        public readonly string Stem;
        readonly Mesh mesh;
        readonly Material mat;
        readonly Texture2D texture;
        public CustomAircraft(CustomModel data){
            Profile=data.Profile;Stem=data.Stem;
            try{
                var points=new Vector3[data.Faces.Count];
                var uv=new Vector2[points.Length];
                var indices=new int[points.Length];
                for(int i=0;i<points.Length;i++){
                    var f=data.Faces[i];var v=data.Points[f.pos];
                    points[i]=new Vector3(v[0],v[1],v[2]);indices[i]=i;
                    if(f.uv>=0){var t=data.UV[f.uv];uv[i]=new Vector2(t[0],t[1]);}
                }
                mesh=new Mesh{name=Profile.Name};
                if(points.Length>65535)mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
                mesh.vertices=points;mesh.uv=uv;mesh.triangles=indices;mesh.RecalculateBounds();
                var size=mesh.bounds.size;
                float dim=Mathf.Max(size.x,size.y,size.z);
                if(dim<.0001f)throw new InvalidDataException("Empty dimensions");
                var center=mesh.bounds.center;
                for(int i=0;i<points.Length;i++)points[i]=(points[i]-center)*(data.Scale*Profile.Dimension/dim);
                mesh.vertices=points;mesh.RecalculateBounds();mesh.RecalculateNormals();
                var shader=Shader.Find("HDRP/Lit")??Shader.Find("Standard");
                if(!shader)throw new InvalidOperationException("Missing aircraft shader");
                mat=new Material(shader);
                if(mat.HasProperty("_Smoothness"))mat.SetFloat("_Smoothness",.35f);
                if(mat.HasProperty("_CullMode"))mat.SetInt("_CullMode",0);
                if(mat.HasProperty("_DoubleSidedEnable")){mat.SetFloat("_DoubleSidedEnable",1);mat.EnableKeyword("_DOUBLESIDED_ON");}
                if(data.Texture!=null){
                    var load=Type.GetType("UnityEngine.ImageConversion, UnityEngine.ImageConversionModule",false)?.GetMethod("LoadImage",new[]{typeof(Texture2D),typeof(byte[]),typeof(bool)});
                    texture=new Texture2D(2,2,TextureFormat.RGBA32,true,false);
                    if(load==null||!(bool)load.Invoke(null,new object[]{texture,data.Texture,true}))throw new InvalidDataException("PNG decode failed");
                    foreach(string key in new[]{"_BaseColorMap","_MainTex"})if(mat.HasProperty(key))mat.SetTexture(key,texture);
                }
            }catch{Dispose();throw;}
        }
        public void Apply(CarXBinding link,bool solo){
            if(link.AircraftId!=Profile.Id)throw new InvalidOperationException("Custom template mismatch");
            var root=link.Body.transform;
            foreach(var r in root.GetComponentsInChildren<MeshRenderer>(true))r.forceRenderingOff=true;
            var go=new GameObject("FlightX custom exterior");
            go.transform.SetParent(root,false);
            var center=link.VisualBounds.center;
            center.y=link.VisualBounds.min.y-mesh.bounds.min.y;
            go.transform.localPosition=center;
            go.AddComponent<MeshFilter>().sharedMesh=mesh;
            link.CustomExterior=go.AddComponent<MeshRenderer>();
            link.CustomExterior.sharedMaterial=mat;
            // Never grant an online handling advantage from a local config.
            if(solo)link.CustomProfile=Profile;
        }
        public void Dispose(){
            if(mesh)UObject.Destroy(mesh);
            if(texture)UObject.Destroy(texture);
            if(mat)UObject.Destroy(mat);
        }
    }
}
