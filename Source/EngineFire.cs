using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using Object=UnityEngine.Object;

namespace DriftFlight.CarX {
    // Three orthogonal stacks from the same 64^3 density field, baked in Blender.
    // Select a stack in object space, drawing the farthest slices first.
    internal sealed class EngineFire:IDisposable {
        static readonly Mesh[] stacks=new Mesh[6];
        static readonly Texture2D[] atlases=new Texture2D[2];
        static readonly Material[] materials=new Material[2];
        static int instances;
        readonly Transform parent;
        readonly List<MeshFilter> clouds=new List<MeshFilter>();
        readonly Light glow;
        readonly Transform[] embers=new Transform[45];
        readonly Material ember;
        static Mesh Stack(int key){
            if(stacks[key])return stacks[key];
            int axis=key/2;bool reverse=(key&1)!=0;
            var v=new Vector3[128];var uv=new Vector2[128];var ix=new int[192];
            for(int j=0;j<32;j++){
                int layer=reverse?31-j:j;
                for(int k=0;k<4;k++){
                    int u=k==1||k==2?1:0,w=k>=2?1:0;
                    float t=(2*layer+1)/63f-.5f;
                    v[4*j+k]=axis==0?new Vector3(t,u-.5f,w-.5f):axis==1?new Vector3(u-.5f,t,w-.5f):new Vector3(u-.5f,w-.5f,t);
                    uv[4*j+k]=new Vector2(((layer%8)*64+.5f+63*u)/512f,(axis*256+layer/8*64+.5f+63*w)/768f);
                }
                int b=4*j;bool flip=reverse^(axis==1);
                ix[6*j]=b;ix[6*j+1]=flip?b+2:b+1;ix[6*j+2]=flip?b+1:b+2;
                ix[6*j+3]=b;ix[6*j+4]=flip?b+3:b+2;ix[6*j+5]=flip?b+2:b+3;
            }
            var mesh=new Mesh{name="FlightX density stack"};
            mesh.vertices=v;mesh.uv=uv;mesh.triangles=ix;mesh.RecalculateNormals();mesh.RecalculateBounds();
            return stacks[key]=mesh;
        }
        static void Load(){
            if(materials[0]&&materials[1])return;
            using(var input=PackedAsset.Open(typeof(EngineFire).Assembly,"DriftFlight.Plume.bin"))
            using(var reader=new BinaryReader(input)){
                for(int i=0;i<2;i++){
                    var bytes=PackedAsset.ReadExactly(reader,512*768*4);
                    if(materials[i])continue;
                    var m=VaporFx.GlowMaterial(i==0?new Color(.76f,.76f,.78f,1):new Color(4,3.6f,2.3f,1),true);
                    if(!m)continue;
                    if(m.HasProperty("_EmissiveColor"))m.SetColor("_EmissiveColor",Color.black);
                    var t=new Texture2D(512,768,TextureFormat.RGBA32,false,false);
                    t.LoadRawTextureData(bytes);t.wrapMode=TextureWrapMode.Clamp;t.filterMode=FilterMode.Bilinear;t.Apply(false,true);
                    EffectTextures.Bind(m,t);
                    foreach(var property in new[]{"_UnlitColorMap","_MainTex"})if(m.HasProperty(property)){
                        m.SetTextureScale(property,Vector2.one);m.SetTextureOffset(property,Vector2.zero);
                    }
                    atlases[i]=t;materials[i]=m;
                }
            }
        }
        public EngineFire(Transform root,Vector3 source){
            Load();instances++;
            parent=new GameObject("FlightX turbulent plume").transform;
            parent.SetParent(root,false);parent.localPosition=source;
            glow=parent.gameObject.AddComponent<Light>();glow.type=LightType.Point;glow.range=4.8f;
            glow.color=new Color(1,.212f,.026f);glow.shadows=LightShadows.None;
            for(int i=0;i<38;i++){
                int index=i<13?1:0;
                if(!materials[index]){clouds.Add(null);continue;}
                var go=new GameObject(index==0?"Soot":"Flame");
                go.transform.SetParent(parent,false);
                clouds.Add(go.AddComponent<MeshFilter>());
                var r=go.AddComponent<MeshRenderer>();r.sharedMaterial=materials[index];
                r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;r.receiveShadows=false;
            }
            ember=VaporFx.GlowMaterial(new Color(6,2.4f,.36f),false);
            if(ember)for(int j=0;j<embers.Length;j++){
                var go=GameObject.CreatePrimitive(PrimitiveType.Sphere);
                var col=go.GetComponent<Collider>();if(col){col.enabled=false;Object.Destroy(col);}
                go.GetComponent<MeshRenderer>().sharedMaterial=ember;
                embers[j]=go.transform;go.transform.SetParent(parent,false);
            }
        }
        public void Tick(bool fire){
            var cam=Camera.main;if(!cam)return;
            var eye=cam.transform.position;float distance=(eye-parent.position).magnitude;
            bool near=distance<140;
            float time=Time.time;
            glow.enabled=fire&&near;glow.intensity=132+46*Mathf.Sin(time*37)+21*Mathf.Sin(time*57);
            for(int j=0;j<clouds.Count;j++){
                var mesh=clouds[j];if(!mesh)continue;
                var t=mesh.transform;bool hot=j<13;
                bool visible=(fire||!hot)&&distance<520&&(near||j%3==0);
                if(t.gameObject.activeSelf!=visible)t.gameObject.SetActive(visible);
                if(!visible)continue;
                float age=Mathf.Repeat((hot?j/13f:(j-13)/25f)+time*(hot?3.6f:.87f),1);
                float a=j*2.4f+age*1.84f;
                float r=hot?.98f*(1-.65f*age):1.21f+3.72f*age;
                r*=Mathf.Min(1,(1-age)*6)*Mathf.Min(1,age*19);
                float offset=age*(hot?.26f:.58f);
                t.localPosition=new Vector3(offset*Mathf.Sin(a),offset*Mathf.Cos(a),hot?-age*3.3f:-(fire?1.23f:0)-age*13f);
                if(!hot)t.position+=Vector3.up*(1.57f*age*age);
                t.localScale=new Vector3(r,r*.94f,hot?2.94f:r*1.55f)*(fire?1:.54f);
                t.localRotation=Quaternion.AngleAxis(j*98.5f+age*65,Vector3.forward);
                var ray=t.InverseTransformDirection(eye-t.position);
                int axis=Mathf.Abs(ray.x)>Mathf.Abs(ray.y)?0:1;
                if(Mathf.Abs(ray.z)>Mathf.Abs(ray[axis]))axis=2;
                var m=Stack(2*axis+(ray[axis]<0?1:0));
                if(mesh.sharedMesh!=m)mesh.sharedMesh=m;
            }
            if(ember)for(int i=0;i<embers.Length;i++){
                var t=embers[i];bool show=near&&fire;
                if(t.gameObject.activeSelf!=show)t.gameObject.SetActive(show);
                if(!show)continue;
                float phase=Mathf.Repeat(time*(2.2f+(i%6)*.31f)+i*.618f,1);
                float radius=.18f+phase*(.35f+i%8*.112f);
                t.localPosition=new Vector3(Mathf.Cos(i*2.4f)*radius,Mathf.Sin(i*2.4f)*radius,-phase*5.72f);
                t.localScale=new Vector3(.013f,.013f,.16f+i%5*.083f)*(1-phase);
            }
        }
        public void Dispose(){
            if(parent)Object.Destroy(parent.gameObject);
            if(ember)Object.Destroy(ember);
            if(--instances!=0)return;
            for(int i=0;i<2;i++){
                if(materials[i])Object.Destroy(materials[i]);materials[i]=null;
                if(atlases[i])Object.Destroy(atlases[i]);atlases[i]=null;
            }
            for(int i=0;i<6;i++){if(stacks[i])Object.Destroy(stacks[i]);stacks[i]=null;}
        }
    }
}
