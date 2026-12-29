using System;
using System.Collections.Generic;
using UnityEngine;
using UObject=UnityEngine.Object;
namespace DriftFlight.CarX {
    internal sealed partial class FleetCockpit:IDisposable {
        readonly CarXBinding link;
        readonly bool yoke;readonly Dictionary<string,float> home=new Dictionary<string,float>();
        readonly Dictionary<string,Transform> channels=new Dictionary<string,Transform>();
        readonly List<Mesh> meshes=new List<Mesh>();
        readonly List<Material> mats=new List<Material>();
        Transform root,panel,stick,lever,posts;
        public FleetCockpit(CarXBinding source){link=source;yoke=PanelFace.HasYoke(link.Profile.Key);}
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
        public void SetCockpit(bool active){
            if(!panel||inside==active)return;
            if(active&&!prepared)PrepareWindows();
            inside=active;panel.gameObject.SetActive(active);
            foreach(var w in windows)if(w.filter)w.filter.sharedMesh=inside?w.inside:w.outside;
        }

        public static void Grips(string key,float pitch,float roll,float throttle,out Vector3 left,out Vector3 right){
            if(key=="f15"){
                left=new Vector3(-.35f,-.638f,.31f+throttle*.115f);
                right=new Vector3(roll*.071f,-.55f,.401f-pitch*.065f);return;
            }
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
            panel=Group("Cockpit",root);
            bool fitted=link.Profile.Key=="f15"||link.Profile.Key=="an12";
            if(fitted)LoadInterior();
            if(link.Profile.Key!="f15")LoadInstruments(fitted);
            stick=channels["stick"];
            channels.TryGetValue("lever",out lever);
            channels.TryGetValue("post",out posts);
            panel.gameObject.SetActive(false);
        }
        void LoadInstruments(bool onlyYoke){
            var palette=new Dictionary<int,Material>();
            using(var stream=PackedAsset.Open(typeof(FleetCockpit).Assembly,"DriftFlight.Deck."+link.Profile.Key+".bin"))
            using(var r=new System.IO.BinaryReader(stream)){
                if(r.ReadInt32()!=0x31445846)throw new System.IO.InvalidDataException("Cockpit format");
                int count=r.ReadInt32();
                for(int i=0;i<count;i++){
                    var name=new string(r.ReadChars(r.ReadByte()));
                    var pivot=new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
                    if(onlyYoke&&name!="stick"){
                        r.ReadBytes(3);int skip=r.ReadInt32();
                        if(skip<3||skip>60000)throw new System.IO.InvalidDataException("Cockpit part");
                        stream.Seek(12L*skip,System.IO.SeekOrigin.Current);continue;
                    }
                    if(!channels.TryGetValue(name,out var joint)){
                        channels[name]=joint=Group(name,panel);joint.localPosition=pivot;home[name]=pivot.y;
                    }
                    int rgb=(r.ReadByte()<<16)|(r.ReadByte()<<8)|r.ReadByte();
                    if(!palette.TryGetValue(rgb,out var mat)){
                        var color=new Color((rgb>>16)/255f,((rgb>>8)&255)/255f,(rgb&255)/255f);
                        palette[rgb]=mat=Mat(color);
                        if((rgb==0x98ffba||rgb==0xffc855||rgb==0xedeede)&&mat.HasProperty("_EmissiveColor"))
                            mat.SetColor("_EmissiveColor",color*.48f);
                    }
                    int n=r.ReadInt32();
                    if(n<=0||n>60000||n%3!=0)throw new System.IO.InvalidDataException("Cockpit mesh");
                    var v=new Vector3[n];var normal=new Vector3[n];var ix=new int[n];
                    for(int j=0;j<n;j++){v[j]=Read(r);normal[j]=Read(r);ix[j]=j;}
                    var mesh=new Mesh{name=name};meshes.Add(mesh);
                    mesh.vertices=v;mesh.normals=normal;mesh.triangles=ix;mesh.RecalculateBounds();
                    var piece=Group("Instrument mesh",joint);
                    piece.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
                    piece.gameObject.AddComponent<MeshRenderer>().sharedMaterial=mat;
                }
            }
        }
        static Vector3 Read(System.IO.BinaryReader r)=>new Vector3(Mathf.HalfToFloat(r.ReadUInt16()),Mathf.HalfToFloat(r.ReadUInt16()),Mathf.HalfToFloat(r.ReadUInt16()));
        public void Update(float yaw,float pitch,float roll,float throttle,float speed,float rpm,bool clear){
            if(!inside)return;
            if(posts&&posts.gameObject.activeSelf==clear)posts.gameObject.SetActive(!clear);
            Grips(link.Profile.Key,pitch,roll,throttle,out var l,out var r);
            stick.localPosition=yoke?(l+r)*.5f:r;
            stick.localRotation=Quaternion.Euler(0,0,yoke?-roll*48:-roll*14);
            if(lever)lever.localPosition=link.Profile.Key=="an12"?new Vector3(.32f,-.75f,.524f+throttle*.098f):yoke?new Vector3(.33f,-.336f,.225f+throttle*.13f):l;
            var angles=link.Body.transform.eulerAngles;
            foreach(var p in channels){
                if(p.Key.StartsWith("pedal")){
                    p.Value.localRotation=Quaternion.Euler((p.Key=="pedal1"?-1:1)*yaw*14,0,0);continue;
                }
                if(p.Key.Length<3||!char.IsDigit(p.Key[1]))continue;
                float angle;
                switch(p.Key[0]){
                    case 'a':angle=135-speed*.78f;break;
                    case 'X':case 'b':angle=-angles.z;break;
                    case 'c':angle=-link.Body.position.y*.36f;break;
                    case 'N':case 'd':angle=angles.y;break;
                    case 'e':angle=90-Mathf.Clamp(link.Body.velocity.y*4,-115,115);break;
                    case 'f':angle=126-260*rpm;break;
                    case 'g':angle=126-260*throttle;break;
                    case 'h':angle=-Time.time*6;break;
                    default:p.Value.localPosition=new Vector3(p.Value.localPosition.x,(rpm-.5f)*.085f+home[p.Key],.567f);continue;
                }
                p.Value.localRotation=Quaternion.Euler(0,0,angle);
            }
        }
        public void ClearCuts(){
            SetCockpit(false);
            foreach(var w in windows)if(w.inside)UObject.Destroy(w.inside);
            windows.Clear();prepared=false;
        }
        public void Dispose(){
            SetCockpit(false);
            foreach(var w in windows)if(w.inside)UObject.Destroy(w.inside);
            windows.Clear();if(root){root.gameObject.SetActive(false);UObject.Destroy(root.gameObject);}
            foreach(var mesh in meshes)if(mesh)UObject.Destroy(mesh);meshes.Clear();
            foreach(var m in mats)if(m)UObject.Destroy(m);mats.Clear();
            foreach(var t in images)if(t)UObject.Destroy(t);images.Clear();
        }
    }
}
