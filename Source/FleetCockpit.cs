using System;
using System.Collections.Generic;
using UnityEngine;
using UObject=UnityEngine.Object;
namespace DriftFlight.CarX {
    internal sealed class FleetCockpit:IDisposable {
        readonly CarXBinding link;
        readonly PanelFace face;
        readonly List<Material> mats=new List<Material>();
        Transform root,panel,stick,lever,posts;
        Texture2D display;
        Mesh surface;
        float refresh;
        public FleetCockpit(CarXBinding source){link=source;face=new PanelFace(link.Profile.Key);}
        bool inside,prepared;
        readonly List<(MeshFilter filter,Mesh outside,Mesh inside)> windows=new List<(MeshFilter,Mesh,Mesh)>();
        public Vector3 Eye=>root.position;
        // Build one reversible local cockpit cutaway. Shared asset meshes stay intact.
        void PrepareWindows(){
            prepared=true;
            foreach(var filter in link.FleetVisual.Hull){
                var mesh=filter.sharedMesh;var v=mesh.vertices;var tris=mesh.triangles;
                var keep=new List<int>(tris.Length);
                var toSeat=root.worldToLocalMatrix*filter.transform.localToWorldMatrix;
                for(int i=0;i<tris.Length;i+=3){
                    var a=toSeat.MultiplyPoint3x4(v[tris[i]]);
                    var b=toSeat.MultiplyPoint3x4(v[tris[i+1]]);
                    var c=toSeat.MultiplyPoint3x4(v[tris[i+2]]);
                    var lo=Vector3.Min(a,Vector3.Min(b,c));var hi=Vector3.Max(a,Vector3.Max(b,c));
                    if(CrewStation.Cut(lo.x,lo.y,lo.z,hi.x,hi.y,hi.z))continue;
                    keep.Add(tris[i]);keep.Add(tris[i+1]);keep.Add(tris[i+2]);
                }
                if(keep.Count==tris.Length)continue;
                var cut=UObject.Instantiate(mesh);cut.triangles=keep.ToArray();windows.Add((filter,mesh,cut));
            }
        }
        Material Mat(Color c,float smooth=.24f){
            Shader sh=Shader.Find("HDRP/Lit");if(!sh)sh=Shader.Find("Standard");if(!sh)sh=Shader.Find("Unlit/Color");
            if(!sh)throw new InvalidOperationException("No panel shader");
            var m=new Material(sh);mats.Add(m);foreach(var p in new[]{"_BaseColor","_Color","_UnlitColor"})if(m.HasProperty(p))m.SetColor(p,c);
            if(m.HasProperty("_Smoothness"))m.SetFloat("_Smoothness",smooth);return m;
        }
        Transform Part(string name,PrimitiveType shape,Vector3 pos,Vector3 scale,Material mat,Transform parent=null){
            var o=GameObject.CreatePrimitive(shape);o.name=name;
            var c=o.GetComponent<Collider>();if(c){c.enabled=false;UObject.Destroy(c);}
            var t=o.transform;t.SetParent(parent??root,false);t.localPosition=pos;t.localScale=scale;
            o.GetComponent<Renderer>().sharedMaterial=mat;return t;
        }
        Transform Sphere(string n,Vector3 p,Vector3 s,Material m,Transform parent=null)=>Part(n,PrimitiveType.Sphere,p,s,m,parent);
        Transform Box(string n,Vector3 p,Vector3 s,Material m,Transform parent=null)=>Part(n,PrimitiveType.Cube,p,s,m,parent);
        public void SetCockpit(bool active){
            if(!panel||inside==active)return;
            if(active&&!prepared)PrepareWindows();
            inside=active;panel.gameObject.SetActive(active);
            foreach(var w in windows)if(w.filter)w.filter.sharedMesh=inside?w.inside:w.outside;
        }

        public static void Grips(string key,float pitch,float roll,float throttle,out Vector3 left,out Vector3 right){
            if(PanelFace.HasYoke(key)){
                var center=new Vector3(0,-.29f,.35f-pitch*.055f);
                var arm=Quaternion.Euler(0,0,-roll*48)*Vector3.right*.154f;
                left=center-arm;right=center+arm;return;
            }
            bool side=key=="f16"||key=="f22";
            left=new Vector3(-.246f,-.355f,.16f+throttle*.138f);
            right=new Vector3((side?.232f:.015f)+roll*(side?.025f:.081f),-.311f,.305f-pitch*(side?.022f:.075f));
        }
        Transform Group(string name,Transform parent){
            var t=new GameObject(name).transform;t.SetParent(parent,false);return t;
        }
        public void Build(){
            var seat=CrewStation.For(link.Profile.Key);
            root=Group("FlightX flight deck",link.Body.transform);
            root.localScale=Vector3.one*seat.Scale;root.localPosition=new Vector3(seat.X,seat.Y,seat.Z);
            var dark=Mat(new Color(.048f,.056f,.065f));var edge=Mat(new Color(.14f,.15f,.16f));
            var handle=Mat(new Color(.084f,.073f,.065f));var red=Mat(new Color(.68f,.08f,.04f));
            panel=Group("Cockpit",root);
            posts=Group("Windshield surround",panel);
            float width=face.Wide?1.92f:1.04f;
            float x=face.Wide?.36f:0;
            Box("Lower bulkhead",new Vector3(x,-.56f,.746f),new Vector3(width,.67f,.16f),edge,panel);
            Box("Glare shield",new Vector3(x,-.205f,.647f),new Vector3(width+.06f,.044f,.265f),dark,panel);
            Box("Footwell",new Vector3(x,-.80f,.18f),new Vector3(width,.04f,1.3f),dark,panel);
            Box("Seat cushion",new Vector3(0,-.57f,-.1f),new Vector3(.44f,.10f,.49f),handle,panel);
            for(int i=-1;i<=1;i+=2){
                Box("Console",new Vector3(i*.35f,-.53f,.17f),new Vector3(.21f,.19f,.74f),dark,panel);
                for(int j=0;j<7;j++){
                    Box("Circuit breaker",new Vector3(i*.392f,-.424f,.11f+j*.055f),new Vector3(.031f,.025f,.034f),j==2?red:edge,panel);
                }
                var pillar=Box("Window post",new Vector3(i*(face.Wide?.54f:.41f),.114f,.704f),new Vector3(.025f,.83f,.041f),dark,posts);
                pillar.localRotation=Quaternion.Euler(-26,0,i*8);
            }
            stick=Group("Flight controls",panel);
            if(face.Yoke){
                Box("Yoke shaft",new Vector3(0,-.05f,.15f),new Vector3(.044f,.044f,.34f),edge,stick);
                Box("Yoke crossbar",new Vector3(0,-.05f,0),new Vector3(.315f,.036f,.035f),dark,stick);
                foreach(int i in new[]{-1,1})Box("Grip",new Vector3(i*.154f,0,0),new Vector3(.037f,.15f,.044f),handle,stick);
            }else{
                Box("Column",new Vector3(0,-.125f,0),new Vector3(.031f,.24f,.03f),edge,stick);
                if(link.Profile.Key=="spitfire"){
                    for(int j=0;j<20;j++){
                        var q=Quaternion.Euler(0,0,18*j);
                        Box("Spade grip",q*Vector3.up*.066f,new Vector3(.024f,.018f,.022f),handle,stick).localRotation=q;
                    }
                }else{
                    Sphere("Handgrip",Vector3.zero,new Vector3(.054f,.15f,.061f),handle,stick);
                    Sphere("Trigger",new Vector3(.009f,.061f,-.016f),Vector3.one*.022f,red,stick);
                }
            }
            lever=Group("Power quadrant",panel);
            Box("Lever stalk",new Vector3(0,-.055f,0),new Vector3(.017f,.108f,.023f),edge,lever);
            Sphere("Power handle",Vector3.zero,new Vector3(.092f,.046f,.047f),handle,lever);
            var unit=Group("Instruments",panel);
            unit.localPosition=new Vector3(face.Wide?.186f:0,-.39f,.626f);
            unit.localRotation=Quaternion.Euler(12,0,0);
            float half=face.Wide?.568f:.485f;
            surface=EffectTextures.Quad();unit.localScale=new Vector3(half*2,half*.625f,1);
            unit.gameObject.AddComponent<MeshFilter>().sharedMesh=surface;
            display=new Texture2D(PanelFace.W,PanelFace.H,TextureFormat.RGBA32,false);
            display.wrapMode=TextureWrapMode.Clamp;display.filterMode=FilterMode.Bilinear;
            var sh=Shader.Find("HDRP/Unlit");
            var material=sh&&sh.isSupported?new Material(sh):Mat(Color.white);
            if(!mats.Contains(material))mats.Add(material);
            VaporFx.SetTint(material,Color.white);EffectTextures.Bind(material,display);
            unit.gameObject.AddComponent<MeshRenderer>().sharedMaterial=material;
            panel.gameObject.SetActive(false);
        }
        public void Update(float yaw,float pitch,float roll,float throttle,float speed,float rpm,bool clear){
            if(!inside)return;
            if(posts.gameObject.activeSelf==clear)posts.gameObject.SetActive(!clear);
            Grips(link.Profile.Key,pitch,roll,throttle,out var l,out var r);
            stick.localPosition=face.Yoke?(l+r)*.5f:r;
            stick.localRotation=Quaternion.Euler(0,0,face.Yoke?-roll*48:-roll*14);
            lever.localPosition=face.Yoke?new Vector3(.33f,-.336f,.225f+throttle*.13f):l;
            if(Time.unscaledTime<refresh)return;
            refresh=Time.unscaledTime+.066f;
            var angles=link.Body.transform.eulerAngles;
            face.Draw(speed,rpm,Mathf.DeltaAngle(angles.x,0),Mathf.DeltaAngle(0,angles.z),angles.y,throttle,link.Body.velocity.y);
            display.LoadRawTextureData(face.Data);display.Apply(false);
        }
        public void Dispose(){
            SetCockpit(false);
            foreach(var w in windows)if(w.inside)UObject.Destroy(w.inside);
            windows.Clear();if(root){root.gameObject.SetActive(false);UObject.Destroy(root.gameObject);}
            if(surface)UObject.Destroy(surface);if(display)UObject.Destroy(display);
            foreach(var m in mats)if(m)UObject.Destroy(m);mats.Clear();
        }
    }
}
