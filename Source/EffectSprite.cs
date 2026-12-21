using System;
using UnityEngine;
namespace DriftFlight.CarX {
    // Small, camera-facing alpha-textured effect; owns no physical collider.
    internal sealed class EffectSprite:MonoBehaviour {
        MeshRenderer renderer;
        public float Age,Duration=1,StartSize=1,EndSize=2,Alpha=1;
        public Vector3 Velocity;
        public Color Tint=Color.white;
        public bool Expanding;
        public bool AutoDestroy=true, Billboard=true;
        Color current;
        int texture;
        bool flip;
        void Awake(){
            renderer=GetComponent<MeshRenderer>();if(renderer)renderer.enabled=false;
            flip=(GetInstanceID()&2)!=0;
            var n=gameObject.name.ToLowerInvariant();
            texture=n.Contains("soot")?3:n.Contains("smoke")||n.Contains("dust")||n.Contains("surge")||n.Contains("gases")?1:
                n.Contains("flame")||n.Contains("fireball")?2:0;
        }
        void OnEnable(){SoftFx.Draws.Add(Paint);}
        void OnDisable(){SoftFx.Draws.Remove(Paint);}
        void Paint(){
            var p=transform.position;
            float size=transform.localScale.x;
            if(!SoftFx.Visible(p,Mathf.Min(2,size*.3f)))return;
            if(Expanding){SoftFx.Ring(p,transform.rotation,size,current,44);return;}
            if(!Billboard){
                for(int i=0;i<17;i++)SoftFx.Puff(p-transform.forward*(.16f*i),.24f,new Color(1,.7f,.22f,.83f-i*.04f));
            }else SoftFx.Puff(p,size,current,texture,flip);
        }
        void LateUpdate(){
            Age+=Time.deltaTime;
            if(AutoDestroy&&Age>=Duration){Destroy(gameObject);return;}
            float t=Mathf.Clamp01(Age/Mathf.Max(.01f,Duration));
            if(AutoDestroy){transform.position+=Velocity*Time.deltaTime;transform.localScale=Vector3.one*Mathf.Lerp(StartSize,EndSize,Expanding?1-(1-t)*(1-t):t);}
            if(Billboard&&Camera.main)transform.rotation=Camera.main.transform.rotation;
            var tint=Tint;float fade=AutoDestroy?Mathf.Pow(1-t,1.25f):1; tint.a*=Alpha*(Expanding?1-t*t:fade);if(AutoDestroy&&!Expanding)transform.localScale*=Mathf.SmoothStep(1,0,Mathf.InverseLerp(.76f,1,t));
            if(texture==2){
                tint=Color.Lerp(new Color(1.18f,1.08f,.98f),new Color(.51f,.25f,.13f),Mathf.Clamp01(t*1.4f));
                tint.a=Alpha*(1-t*t);
            }
            if(texture==3)tint=new Color(.65f,.64f,.65f,Mathf.Clamp01((t-.05f)*6)*(1-t*t));
            current=tint;
        }
    }
    internal static class EffectTextures {
        public static Texture2D Create(string type){
            const int n=128;var texture=new Texture2D(n,n,TextureFormat.RGBA32,false);var pixels=new Color[n*n];
            for(int y=0;y<n;y++)for(int x=0;x<n;x++){
                float u=x/(n-1f)*2-1,v=y/(n-1f)*2-1,t=y/(n-1f);
                float r=Mathf.Sqrt(u*u+v*v),a=0;Color c=Color.white;
                float noise=Mathf.PerlinNoise(x*.057f+12,y*.057f+27)*.67f+Mathf.PerlinNoise(x*.16f+31,y*.16f+4)*.33f;
                if(type=="soft"){
                    a=Mathf.Pow(Mathf.Clamp01(1-r*r),3.7f);
                }else if(type=="smoke"){
                    a=Mathf.Pow(Mathf.Clamp01(1-r*r),2.3f)*Mathf.Lerp(.20f,.85f,noise);
                    c=Color.Lerp(new Color(.48f,.47f,.45f),new Color(.90f,.89f,.86f),noise);
                }else if(type=="vapor"){
                    a=Mathf.Pow(Mathf.Clamp01(1-Mathf.Abs(v)),2f)*Mathf.Sin(t*Mathf.PI);
                    // Trail UV is U=distance, V=cross section.
                    a=Mathf.Pow(Mathf.Clamp01(1-Mathf.Abs(v)),2.7f)*Mathf.Pow(Mathf.Clamp01(1-x/(n-1f)),.9f)*Mathf.Lerp(.4f,1,noise);
                }else if(type=="plume"){
                    float radial=Mathf.Abs(u)/(.91f*Mathf.Pow(1-t,.6f)+.03f);
                    float cell=Mathf.Abs(Mathf.Repeat(t*5.6f+.18f,1f)*2f-1f);
                    float diamond=Mathf.Exp(-65f*Mathf.Pow(radial-cell*.54f,2f));
                    float fall=Mathf.Pow(Mathf.Clamp01(1-radial),1.32f);
                    a=fall*Mathf.Pow(1-t,.88f)*(.69f+diamond*.76f)*(.82f+.28f*noise);
                    c=Color.Lerp(new Color(.62f,.52f,1),new Color(.27f,.43f,1),t);
                    c=Color.Lerp(c,new Color(1,.50f,.24f),Mathf.Clamp01(diamond*.92f+(1-t)*.38f));
                    c=Color.Lerp(c,new Color(1,.89f,.7f),fall*Mathf.Exp(-t*9f));
                }else if(type=="cloud"){
                    float field=noise+.4f*Mathf.PerlinNoise(x*.026f,y*.026f);
                    a=Mathf.Clamp01((1.1f-r*1.16f)*field*1.9f)*Mathf.SmoothStep(0,1,Mathf.Clamp01((field-.25f)*2));
                    c=Color.Lerp(new Color(.31f,.15f,.09f),new Color(1,.79f,.36f),Mathf.Clamp01(field*1.6f-r*.92f));
                }else if(type=="tractor"){
                    a=Mathf.Sin(t*Mathf.PI)*(.16f+.16f*noise)*Mathf.Clamp01(1-t*.50f);
                    c=new Color(.32f,.92f,1);
                }else if(type=="tractor-ring"){
                    a=Mathf.Sin(t*Mathf.PI)*.60f;c=new Color(.43f,.95f,1);
                }else if(type=="dry"){
                    a=Mathf.Pow(Mathf.Clamp01(1-r),2.4f)*Mathf.Lerp(.55f,1,noise);c=new Color(1,.57f,.18f);
                }else { // hot core, soft outer falloff
                    a=Mathf.Pow(Mathf.Clamp01(1-r),3.6f);
                    c=Color.Lerp(new Color(1,.26f,.04f),new Color(1,.97f,.80f),Mathf.Pow(Mathf.Clamp01(1-r),1.5f));
                }
                c.a=Mathf.Clamp01(a);pixels[y*n+x]=c;
            }
            texture.name="DriftFlight "+type;texture.SetPixels(pixels);texture.Apply(false);texture.wrapMode=TextureWrapMode.Clamp;texture.filterMode=FilterMode.Bilinear;return texture;
        }
        public static void Bind(Material m,Texture2D t){if(!m)return;foreach(string key in new[]{"_UnlitColorMap","_BaseColorMap","_MainTex"})if(m.HasProperty(key))m.SetTexture(key,t);}
        public static Mesh Quad(){
            var m=new Mesh();
            m.vertices=new[]{new Vector3(-.5f,-.5f,0),new Vector3(.5f,-.5f,0),new Vector3(-.5f,.5f,0),new Vector3(.5f,.5f,0)};
            m.uv=new[]{new Vector2(0,0),new Vector2(1,0),new Vector2(0,1),new Vector2(1,1)};
            m.triangles=new[]{0,2,1,1,2,3,1,2,0,3,2,1};m.RecalculateNormals();m.RecalculateBounds();return m;
        }
    }
}
