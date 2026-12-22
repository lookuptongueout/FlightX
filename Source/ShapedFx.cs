using System;
using System.Collections.Generic;
using UnityEngine;
namespace DriftFlight.CarX {
    // No image plane or alpha dependency. Every visible silhouette is geometry.
    internal static class ShapedFx {
        public static Mesh Axial(float[] z,float[] radius,int n=32,float irregular=0) {
            var v=new List<Vector3>();var uv=new List<Vector2>();var normals=new List<Vector3>();var tris=new List<int>();
            for(int j=0;j<z.Length;j++)for(int i=0;i<n;i++){
                float a=i*2*Mathf.PI/n;
                float r=radius[j]*(1+irregular*(.55f*Mathf.Sin(a*3+j*.73f)+.45f*Mathf.Sin(a*7-j)));
                v.Add(new Vector3(Mathf.Cos(a)*r,Mathf.Sin(a)*r,z[j]));
                uv.Add(new Vector2(i/(float)n,j/(float)(z.Length-1)));
                normals.Add(new Vector3(Mathf.Cos(a),Mathf.Sin(a),0));
            }
            for(int j=0;j<z.Length-1;j++)for(int i=0;i<n;i++){
                int a=j*n+i,b=j*n+(i+1)%n,c=a+n,d=b+n;
                tris.AddRange(new[]{a,c,b,b,c,d,b,c,a,d,c,b}); // double sided, including opaque fallback
            }
            var m=new Mesh{name="DriftFlight shaped effect"};m.SetVertices(v);m.SetUVs(0,uv);m.SetNormals(normals);m.SetTriangles(tris,0);m.RecalculateBounds();return m;
        }
        public static Texture2D Gradient(string kind){
            int w=96,h=128;var tex=new Texture2D(w,h,TextureFormat.RGBA32,false);
            var pixels=new Color[w*h];
            for(int y=0;y<h;y++)for(int x=0;x<w;x++){
                float t=y/(h-1f),u=x/(w-1f);
                float noise=.55f*Mathf.PerlinNoise(u*11,t*7)+.45f*Mathf.PerlinNoise(u*23+5,t*21+9);
                Color c;
                if(kind=="plume"){
                    c=Color.Lerp(new Color(.82f,.90f,1f),new Color(.27f,.37f,.57f),Mathf.SmoothStep(0,1,t));
                    float shock=.84f+.16f*Mathf.Cos(t*35f);c*=shock*Mathf.Lerp(.76f,1.13f,noise);c.a=Mathf.Pow(1-t,.65f)*.8f;
                }else if(kind=="fire"){
                    c=Color.Lerp(new Color(.73f,.17f,.025f),new Color(1f,.85f,.43f),Mathf.SmoothStep(.30f,.75f,noise));c.a=.85f;
                }else{
                    c=Color.Lerp(new Color(.29f,.27f,.24f),new Color(.67f,.65f,.60f),noise);c.a=.45f+.2f*noise;
                }
                pixels[y*w+x]=c;
            }
            tex.SetPixels(pixels);tex.Apply(false);tex.wrapMode=TextureWrapMode.Repeat;tex.filterMode=FilterMode.Bilinear;return tex;
        }
        public static void BindGradient(Material m,Texture2D t){
            EffectTextures.Bind(m,t);
            if(m && m.HasProperty("_UnlitColorMap"))m.EnableKeyword("_UNLIT_COLOR_MAP");
        }
        public static Mesh Disk(int segments=40){
            var v=new List<Vector3>{Vector3.zero};var uv=new List<Vector2>{new Vector2(.5f,.5f)};var tris=new List<int>();
            for(int i=0;i<segments;i++){float a=i*2*Mathf.PI/segments;float x=Mathf.Cos(a)*.5f,y=Mathf.Sin(a)*.5f;v.Add(new Vector3(x,y,0));uv.Add(new Vector2(x+.5f,y+.5f));}
            for(int i=0;i<segments;i++){int a=i+1,b=(i+1)%segments+1;tris.AddRange(new[]{0,a,b,0,b,a});}
            var m=new Mesh{name="FlightX radial effect"};m.SetVertices(v);m.SetUVs(0,uv);m.SetTriangles(tris,0);m.RecalculateNormals();m.RecalculateBounds();return m;
        }
        // Two crossed tapered surfaces with transparent texture, not a solid cone.
        public static Mesh Plume(){
            var v=new List<Vector3>();var uv=new List<Vector2>();var tris=new List<int>();
            for(int plane=0;plane<3;plane++){
                float a=plane*Mathf.PI/3f;var axis=new Vector3(Mathf.Cos(a),Mathf.Sin(a),0);
                int first=v.Count;
                for(int j=0;j<=32;j++){
                    float t=j/32f,w=.92f*Mathf.Pow(1-t,.60f)+.02f;var at=new Vector3(0,0,-t);
                    v.Add(at-axis*w*.5f);v.Add(at+axis*w*.5f);uv.Add(new Vector2(.5f-w*.5f,t));uv.Add(new Vector2(.5f+w*.5f,t));
                }
                for(int j=0;j<32;j++){int k=first+j*2;tris.AddRange(new[]{k,k+2,k+1,k+1,k+2,k+3,k+1,k+2,k,k+3,k+2,k+1});}
            }
            var m=new Mesh{name="FlightX tapered exhaust"};m.SetVertices(v);m.SetUVs(0,uv);m.SetTriangles(tris,0);m.RecalculateNormals();m.RecalculateBounds();return m;
        }
        public static Mesh Orb()=>Axial(new[]{-.50f,-.46f,-.36f,-.18f,0,.18f,.36f,.46f,.50f},
            new[]{0,.19f,.35f,.46f,.5f,.46f,.35f,.19f,0},20,.13f);
        public static GameObject Object(string name,Mesh mesh,Material mat,Transform parent,Vector3 pos,Vector3 size){
            var o=new GameObject(name);if(parent)o.transform.SetParent(parent,false);o.transform.localPosition=pos;o.transform.localScale=size;
            o.AddComponent<MeshFilter>().sharedMesh=mesh;o.AddComponent<MeshRenderer>().sharedMaterial=mat;return o;
        }
    }
}
namespace DriftFlight.CarX {
    internal sealed class FlareWake:MonoBehaviour {
        public int Side;
        const int Count=40;
        readonly Vector3[] points=new Vector3[Count];
        readonly float[] times=new float[Count];
        int head,used;float next;
        void OnEnable(){SoftFx.Draws.Add(Paint);}
        void OnDisable(){SoftFx.Draws.Remove(Paint);}
        void LateUpdate(){
            if(Time.time<next)return;
            next=Time.time+.032f;
            points[head]=transform.position;times[head]=Time.time;
            head=(head+1)%Count;used=Mathf.Min(Count,used+1);
        }
        void Paint(){
            var p=transform.position;
            if(!SoftFx.Visible(p,2))return;
            var back=-transform.forward;
            float flicker=.89f+.11f*Mathf.Sin(71*Time.time+Side);
            SoftFx.Puff(p,1.75f,new Color(1,.37f,.06f,.26f*flicker));
            for(int i=0;i<7;i++)
                SoftFx.Puff(p+back*(i*.15f),(.45f-.035f*i)*flicker,new Color(1,.86f-.09f*i,.48f-.07f*i,.96f-.11f*i),2);
            var prev=p;
            for(int index=1;index<=used;index++){
                int i=(head-index+Count)%Count;
                float t=Time.time-times[i];
                if(t<.014f||t>1.24f)continue;
                var q=points[i]+Vector3.up*(t*.92f)+Vector3.right*(Side*t*.28f*Mathf.Sin(times[i]*18));
                int segments=Mathf.Clamp(Mathf.CeilToInt((prev-q).magnitude/.17f),1,8);
                for(int j=1;j<=segments;j++)
                    SoftFx.Puff(Vector3.Lerp(prev,q,j/(float)segments),.63f+t*1.48f,new Color(.72f,.70f,.65f,.31f*(1-t/1.24f)),1,(j&1)==0);
                prev=q;
                if(t<.32f){
                    var spark=points[i]+transform.right*(t*2.4f*Mathf.Sin(times[i]*123))-Vector3.up*(t*t*6);
                    SoftFx.Puff(spark,.125f,new Color(1,.53f,.13f,.95f*(1-t/.32f)));
                }
            }
        }
    }
    internal sealed class ShapedProjectileTrail:MonoBehaviour {
        public Mesh Mesh;public Material Material;public bool Flare;
        Vector3 last;float next;
        void OnEnable(){last=transform.position;}
        void LateUpdate(){
            if(!Mesh||!Material||Time.time<next)return;
            next=Time.time+(Flare?.085f:.06f);
            var p=transform.position;
            if(Vector3.Distance(p,last)<.3f)return;
            var o=ShapedFx.Object("DriftFlight exhaust smoke",Mesh,Material,null,p,Vector3.one*.10f);
            var e=o.AddComponent<EffectSprite>();e.StartSize=Flare?.055f:.13f;e.EndSize=Flare?.17f:.55f;
            e.Duration=Flare?.46f:.85f;e.Tint=new Color(.67f,.68f,.67f,.42f);e.Velocity=Vector3.up*.5f;
            last=p;
        }
    }
}
