using System;
using System.IO;
using System.IO.Compression;
using System.Collections.Generic;
using UnityEngine;
using UObject=UnityEngine.Object;
namespace DriftFlight.CarX {
    internal sealed class FleetAsset : IDisposable {
        internal sealed class Part { public string Name;public int Role,Side;public Vector3 Pivot,Axis;public Mesh Mesh;public Material Mat;public FleetTrack Track; }
        internal sealed class Geometry {
            public Bounds Bounds;public Vector3 Eye, CenterOfMass;public float GroundPitch;public Vector3[] Nozzles;public float[] NozzleRadius;public Vector3[] Wheels=new Vector3[3];public float[] Radius=new float[3];
            internal readonly List<Part> Parts=new List<Part>();
        }
        readonly Dictionary<int,Geometry> loaded=new Dictionary<int,Geometry>();
        readonly List<UObject> owned=new List<UObject>();
        static string Str(BinaryReader r){int n=r.ReadInt32();if(n<0||n>1024)throw new InvalidDataException("Fleet string");return System.Text.Encoding.UTF8.GetString(r.ReadBytes(n));}
        static Vector3 V(BinaryReader r)=>new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
        public Geometry Get(int id){
            if(id<=0||!FleetCatalog.Valid(id))throw new ArgumentOutOfRangeException(nameof(id));
            if(loaded.TryGetValue(id,out var g))return g;
            var profile=FleetCatalog.Get(id);g=new Geometry();
            var created=new List<UObject>();
            try{
                using(var stream=PackedAsset.Raw(typeof(FleetAsset).Assembly,"DriftFlight.Fleet."+profile.Key+".flx"))
                using(var gzip=new GZipStream(stream??throw new InvalidDataException("Missing "+profile.Name),CompressionMode.Decompress))
                using(var r=new BinaryReader(gzip)){
                    string format=new string(r.ReadChars(4));bool indexed=format=="FLX8";if(format!="FLX7"&&!indexed)throw new InvalidDataException("Invalid fleet asset");
                    var lo=V(r);var hi=V(r);g.Bounds=new Bounds((lo+hi)*.5f,hi-lo);g.Eye=V(r);
                    if(g.Bounds.size.x<1||g.Bounds.size.z<1||g.Bounds.size.magnitude>60)throw new InvalidDataException("Fleet bounds");
                    for(int i=0;i<3;i++){g.Wheels[i]=V(r);g.Radius[i]=r.ReadSingle();}
                    g.CenterOfMass=V(r);g.GroundPitch=r.ReadSingle();int nc=r.ReadInt32();if(nc<0||nc>8)throw new InvalidDataException("Nozzle count");g.Nozzles=new Vector3[nc];g.NozzleRadius=new float[nc];for(int i=0;i<nc;i++){g.Nozzles[i]=V(r);g.NozzleRadius[i]=r.ReadSingle();}
                    int tc=r.ReadInt32();if(tc<0||tc>64)throw new InvalidDataException("Fleet texture count");
                    var textures=new Texture2D[tc];
                    var load=Type.GetType("UnityEngine.ImageConversion, UnityEngine.ImageConversionModule",false)?.GetMethod("LoadImage",new[]{typeof(Texture2D),typeof(byte[]),typeof(bool)});
                    for(int i=0;i<tc;i++){
                        string name=Str(r);int n=r.ReadInt32();if(n<=0||n>8000000)throw new InvalidDataException("Fleet texture size");
                        var bytes=r.ReadBytes(n);if(load==null)continue;
                        var tex=new Texture2D(2,2,TextureFormat.RGBA32,true,false);
                        if((bool)load.Invoke(null,new object[]{tex,bytes,true})){textures[i]=tex;tex.name=profile.Key+" "+name;tex.anisoLevel=4;created.Add(tex);}else UObject.Destroy(tex);
                    }
                    int count=r.ReadInt32();if(count<=0||count>512)throw new InvalidDataException("Fleet part count");
                    var shader=Shader.Find("HDRP/Lit");if(!shader)shader=Shader.Find("Standard");if(!shader)shader=Shader.Find("HDRP/Unlit");if(!shader)throw new InvalidOperationException("No aircraft shader");
                    var materials=new Dictionary<string,Material>();
                    for(int i=0;i<count;i++){
                        var p=new Part{Name=Str(r),Role=r.ReadInt32(),Side=r.ReadInt32()};
                        int ti=r.ReadInt32();var c=V(r);p.Pivot=V(r);p.Axis=V(r);int channel=r.ReadInt32();if(channel<0||channel>3)throw new InvalidDataException("Fleet motion channel");if(channel!=0){p.Track=new FleetTrack(channel);for(int k=0;k<FleetTrack.Samples;k++){p.Track.Positions[k]=V(r);p.Track.Rotations[k]=new Quaternion(r.ReadSingle(),r.ReadSingle(),r.ReadSingle(),r.ReadSingle());}}int n=r.ReadInt32();
                        if(n<=0||n>65535||n%3!=0||p.Role<0||p.Role>16||ti>=tc)throw new InvalidDataException("Fleet mesh count");
                        string mk=ti+":"+c.ToString("F3")+":"+p.Role;
                        if(!materials.TryGetValue(mk,out var mat)){
                            var selectedShader=profile.Ufo&&p.Role==16?Shader.Find("HDRP/Unlit"):shader;
                            if(!selectedShader||!selectedShader.isSupported)selectedShader=shader;
                            mat=new Material(selectedShader);created.Add(mat);materials[mk]=mat;
                            var tint=new Color(c.x,c.y,c.z,1);
                            foreach(var k in new[]{"_BaseColor","_Color","_UnlitColor"})if(mat.HasProperty(k))mat.SetColor(k,tint);
                            if(mat.HasProperty("_Smoothness"))mat.SetFloat("_Smoothness",p.Role==6?.88f:profile.Ufo?.70f:.28f);
                            if(profile.Ufo&&p.Role==0&&mat.HasProperty("_Metallic"))mat.SetFloat("_Metallic",.72f);
                            if(profile.Ufo&&p.Role==16){
                                if(mat.HasProperty("_EmissiveColor"))mat.SetColor("_EmissiveColor",tint*2.6f);
                                if(mat.HasProperty("_UnlitColor"))mat.SetColor("_UnlitColor",tint*2.0f);
                            }
                            if(ti>=0&&textures[ti])foreach(var k in new[]{"_BaseColorMap","_MainTex","_UnlitColorMap"})if(mat.HasProperty(k))mat.SetTexture(k,textures[ti]);
                            // The imported mesh is often explicitly double-sided (canopy, control panels).
                            if(mat.HasProperty("_DoubleSidedEnable")){mat.SetFloat("_DoubleSidedEnable",1);mat.EnableKeyword("_DOUBLESIDED_ON");}
                            if(mat.HasProperty("_CullMode"))mat.SetInt("_CullMode",0);
                            if(mat.HasProperty("_CullModeForward"))mat.SetInt("_CullModeForward",0);
                        }
                        var v=new Vector3[n];var normals=new Vector3[n];var uv=new Vector2[n];var ix=new int[n];
                        using(var vertices=new BinaryReader(new MemoryStream(PackedAsset.ReadVertices(r,n,indexed),false)))
                        for(int j=0;j<n;j++){v[j]=V(vertices);normals[j]=V(vertices);uv[j]=new Vector2(vertices.ReadSingle(),vertices.ReadSingle());ix[j]=j;}
                        if(profile.Key=="b2"&&p.Role==0&&channel==0)
                            ix=SplitSpirit(g,created,mat,v,normals,uv,ix);
                        var mesh=new Mesh{name=profile.Key+" "+p.Name};created.Add(mesh);mesh.vertices=v;mesh.normals=normals;mesh.uv=uv;mesh.triangles=ix;mesh.RecalculateBounds();
                        if(p.Role==6){
                            if(!materials.TryGetValue("glass",out mat)){
                                mat=VaporFx.GlowMaterial(new Color(.15f,.24f,.29f,profile.Key=="f16"?.035f:.085f),true);
                                if(mat){
                                    if(mat.HasProperty("_EmissiveColor"))mat.SetColor("_EmissiveColor",Color.black);
                                    if(mat.HasProperty("_UnlitColorMap"))mat.SetTexture("_UnlitColorMap",Texture2D.whiteTexture);
                                    created.Add(mat);
                                }
                                materials["glass"]=mat;
                            }
                            if(!mat)continue;
                        }
                        p.Mesh=mesh;p.Mat=mat;g.Parts.Add(p);
                    }
                }
                owned.AddRange(created);loaded[id]=g;return g;
            }catch{foreach(var o in created)if(o)UObject.Destroy(o);throw;}
        }
        // Build once per cached airframe, using the same source UVs and normals
        // for the local player, remote aircraft and garage preview.
        static int[] SplitSpirit(Geometry g,List<UObject> owned,Material material,Vector3[] v,Vector3[] normals,Vector2[] uv,int[] original){
            var faces=new Dictionary<int,List<int>>();
            for(int i=0;i<v.Length;i+=3){
                int panel=PlaneControls.SpiritPanel(v[i].x,v[i].z,v[i+1].x,v[i+1].z,v[i+2].x,v[i+2].z);
                if(!faces.TryGetValue(panel,out var indices))faces[panel]=indices=new List<int>();
                indices.Add(i);indices.Add(i+1);indices.Add(i+2);
            }
            if(faces.Count==1&&faces.ContainsKey(0))return original;
            foreach(var pair in faces){
                if(pair.Key==0)continue;
                int panel=Math.Abs(pair.Key),side=Math.Sign(pair.Key);
                Vector3 pivot=panel==1?new Vector3(3.19f*side,.03f,-4.42f):
                    panel==2?new Vector3(5.78f*side,.03f,-3.98f):new Vector3(0,.02f,-5.04f);
                Vector3 axis=panel==3?Vector3.right:new Vector3(1,0,side*(panel==1?.65f:.695f)).normalized;
                int count=pair.Value.Count;
                var pos=new Vector3[count];var norm=new Vector3[count];var tex=new Vector2[count];var tri=new int[count];
                for(int j=0;j<count;j++){
                    int k=pair.Value[j];pos[j]=v[k]-pivot;norm[j]=normals[k];tex[j]=uv[k];tri[j]=j;
                }
                string name=panel==3?"centre trim flap":(side<0?"left":"right")+" elevon "+panel;
                var mesh=new Mesh{name=name};owned.Add(mesh);
                mesh.vertices=pos;mesh.normals=norm;mesh.uv=tex;mesh.triangles=tri;mesh.RecalculateBounds();
                g.Parts.Add(new Part{Name=name,Role=16+panel,Side=side,Pivot=pivot,Axis=axis,Mesh=mesh,Mat=material});
            }
            return faces.TryGetValue(0,out var fixedSkin)?fixedSkin.ToArray():Array.Empty<int>();
        }
        internal CarXBinding Create(int id,Vector3 position,Quaternion rotation,bool remote){
            var data=Get(id);var profile=FleetCatalog.Get(id);var root=new GameObject("FlightX "+profile.Name);
            try{
                root.transform.SetPositionAndRotation(position,rotation);
                var rb=root.AddComponent<Rigidbody>();rb.mass=Mathf.Clamp(profile.Dimension*90f,800,3500);rb.useGravity=!remote;rb.isKinematic=true;rb.interpolation=RigidbodyInterpolation.Interpolate;rb.detectCollisions=false;
                var link=new CarXBinding{Body=rb,Standalone=true,AircraftId=id,VisualBounds=data.Bounds,FleetGeometry=data,FleetVisual=new FleetInstance{Rotor=profile.Rotor}};
                var visualRoot=root.transform;
                if(profile.Ufo){
                    visualRoot=new GameObject("Saucer shell").transform;
                    visualRoot.SetParent(root.transform,false);
                    link.FleetVisual.Shell=visualRoot;
                }
                var surfaces=new List<HingedSurface>();
                foreach(var p in data.Parts){
                    var go=new GameObject("DriftFlight_"+p.Name);go.transform.SetParent(visualRoot,false);go.transform.localPosition=p.Pivot;
                    if(p.Track!=null){
                        var carrier=new GameObject("DriftFlight motion "+p.Name);carrier.transform.SetParent(visualRoot,false);
                        go.transform.SetParent(carrier.transform,false);go.transform.localPosition=p.Pivot;
                        var motion=new FleetMotion{Transform=carrier.transform,Track=p.Track};link.FleetVisual.Motions.Add(motion);
                        motion.Apply(p.Track.Channel==1?1:0);
                    }
                    go.AddComponent<MeshFilter>().sharedMesh=p.Mesh;
                    var mr=go.AddComponent<MeshRenderer>();mr.sharedMaterial=p.Mat;
                    if(p.Name.StartsWith("deck20_",StringComparison.Ordinal)){
                        link.FleetVisual.Deck.Add(mr);mr.enabled=false;
                    }
                    if(p.Name.StartsWith("outer20_",StringComparison.Ordinal))link.FleetVisual.ExteriorOnly.Add(mr);
                    if(p.Name=="pilot_stick"){link.FleetVisual.Stick=go.transform;}
                    if(p.Name=="pilot_yoke"||p.Name=="deck20_yoke"){link.FleetVisual.Yoke=go.transform;link.FleetVisual.YokeHome=p.Pivot;}
                    if(p.Role==0)link.FleetVisual.Hull.Add(go.GetComponent<MeshFilter>());
                    if(!link.Aircraft&&p.Role==0)link.Aircraft=go.transform;
                    if(p.Role==6){link.FleetVisual.Glass.Add(mr);if(!link.AssetCanopy)link.AssetCanopy=go.transform;}
                    if(p.Role==7)link.FleetVisual.Frame.Add(mr);
                    if(p.Role==5)link.FleetVisual.Props.Add(go.transform);
                    if(profile.Ufo&&p.Role==16)link.FleetVisual.Lights.Add(mr);
                    if(p.Role==8)link.FleetVisual.Gear.Add(new FleetGearPart{Transform=go.transform,Unit=p.Side,Axis=p.Axis,Home=p.Pivot,Authored=p.Track!=null});
                    if(p.Role==9)link.FleetVisual.Doors.Add(new FleetGearPart{Transform=go.transform,Unit=p.Side,Axis=p.Axis,Home=p.Pivot,Authored=p.Track!=null});
                    if(p.Role>=1&&p.Role<=4||p.Role==10||p.Role==11||(p.Role>=13&&p.Role<=15)||p.Role>=17)surfaces.Add(new HingedSurface{Hinge=go.transform,Kind=p.Role,Side=p.Side,Axis=p.Axis});
                }
                link.Surfaces=surfaces.ToArray();link.CanopyBounds=new Bounds(data.Eye,Vector3.one);
                // Approximate arcade collision hull. Separate wing slabs rather than a giant all-aircraft cube.
                var b=data.Bounds;float length=b.size.z,span=b.size.x,height=b.size.y;
                AircraftAsset.Box(root,new Vector3(0,b.center.y-.12f,b.center.z),new Vector3(profile.Rotor?1.38f:Mathf.Min(span*.27f,length*.30f),profile.Rotor?1.23f:Mathf.Max(.42f,height*.54f),length*(profile.Rotor?.49f:.90f)),0);
                if(profile.Rotor){
                    // Cover the narrow boom without making the full rotor disc solid.
                    AircraftAsset.Box(root,new Vector3(0,.57f,b.min.z+length*.181f),
                        new Vector3(.52f,.59f,length*.29f),0);
                    AircraftAsset.Box(root,new Vector3(0,.02f,data.Eye.z),
                        new Vector3(profile.Key=="ah1s"?1:1.55f,1.48f,profile.Dimension*.25f),0);
                }
                else if(profile.Ufo)AircraftAsset.Box(root,b.center,new Vector3(span*.90f,height*.52f,length*.90f),0);
                else{
                    float y=b.center.y-height*.14f,w=Mathf.Max(.6f,span*.43f);
                    foreach(float side in new[]{-1f,1f})AircraftAsset.Box(root,new Vector3(side*span*.268f,y,b.center.z-length*.06f),new Vector3(w,Mathf.Max(.16f,height*.12f),length*.38f),side*12);
                }
                rb.centerOfMass=data.CenterOfMass;
                return link;
            }catch{root.SetActive(false);UObject.Destroy(root);throw;}
        }
        public void Dispose(){foreach(var o in owned)if(o)UObject.Destroy(o);owned.Clear();loaded.Clear();}
    }
    internal sealed class FleetGearPart {public Transform Transform;public Vector3 Axis,Home;public int Unit;public bool Authored;}
    internal sealed class FleetTrack {
        public const int Samples=25;
        public readonly int Channel;
        public readonly Vector3[] Positions=new Vector3[Samples];
        public readonly Quaternion[] Rotations=new Quaternion[Samples];
        public FleetTrack(int channel){Channel=channel;}
    }
    internal sealed class FleetMotion {
        public Transform Transform;public FleetTrack Track;
        public void Apply(float progress){
            if(!Transform)return;float i=Mathf.Clamp01(progress)*(FleetTrack.Samples-1);
            int a=Mathf.Min(FleetTrack.Samples-2,Mathf.FloorToInt(i));float t=i-a;
            Transform.localPosition=Vector3.Lerp(Track.Positions[a],Track.Positions[a+1],t);
            Transform.localRotation=Quaternion.Slerp(Track.Rotations[a],Track.Rotations[a+1],t);
        }
    }
    internal sealed class FleetInstance {
        public Transform Shell,Yoke,Stick;
        public Vector3 YokeHome;
        public void PoseYoke(float pitch,float roll){
            if(Stick)Stick.localRotation=Quaternion.Euler(-pitch*10f,0,-roll*12f);
            if(!Yoke)return;
            Yoke.localPosition=YokeHome-Vector3.forward*(.024f*pitch);
            Yoke.localRotation=Quaternion.AngleAxis(-32f*roll,Vector3.forward);
        }
        public readonly List<FleetMotion> Motions=new List<FleetMotion>();
        float sweep,bay;
        public bool BayCommand;
        public float BayProgress=>bay;
        public bool HasBay=>Motions.Exists(m=>m.Track.Channel==2);
        public void UpdateMotion(float speed,float gear,bool visible){
            sweep=Mathf.MoveTowards(sweep,gear>.1f?0:Mathf.InverseLerp(160,280,speed),Time.deltaTime*.37f);
            bay=Mathf.MoveTowards(bay,BayCommand?1:0,Time.deltaTime*.8f);
            foreach(var m in Motions)if(m.Track.Channel==2)m.Apply(bay);else if(m.Track.Channel==3)m.Apply(sweep);
        }
        public readonly List<FleetGearPart> Gear=new List<FleetGearPart>(),Doors=new List<FleetGearPart>();
        public readonly List<MeshFilter> Hull=new List<MeshFilter>();
        public readonly List<Renderer> Deck=new List<Renderer>(),ExteriorOnly=new List<Renderer>();
        public readonly List<Renderer> Glass=new List<Renderer>(),Frame=new List<Renderer>();
        public readonly List<Transform> Props=new List<Transform>();
        public readonly List<Renderer> Lights=new List<Renderer>();
        MaterialPropertyBlock lightBlock;
        void UpdateLights(float rpm,bool visible){
            if(Lights.Count==0)return;
            if(lightBlock==null)lightBlock=new MaterialPropertyBlock();
            float pulse=.72f+.28f*Mathf.Sin(Time.unscaledTime*2.3f);
            foreach(var light in Lights)if(light){
                var mat=light.sharedMaterial;if(!mat)continue;
                Color c=mat.HasProperty("_BaseColor")?mat.GetColor("_BaseColor"):mat.HasProperty("_UnlitColor")?mat.GetColor("_UnlitColor"):Color.cyan;
                var glow=c*Mathf.Lerp(.30f,2.7f,Mathf.Clamp01(rpm+.38f))*pulse;glow.a=1;
                light.GetPropertyBlock(lightBlock);lightBlock.SetColor("_UnlitColor",glow);lightBlock.SetColor("_EmissiveColor",glow);light.SetPropertyBlock(lightBlock);light.enabled=visible;
            }
        }
        public bool Rotor;float angle;
        public void Update(float rpm,bool cockpit,bool clear,bool visible){
            UpdateLights(rpm,visible);
            foreach(var r in Deck)if(r)r.enabled=visible&&cockpit;
            foreach(var r in ExteriorOnly)if(r)r.enabled=visible&&!cockpit;
            foreach(var r in Glass)if(r)r.enabled=visible&&!cockpit;
            foreach(var r in Frame)if(r)r.enabled=visible&&(!cockpit||!clear);
            if(!visible)return;
            foreach(var prop in Props)if(prop){
                var blades=prop.GetComponent<Renderer>();if(blades)blades.enabled=!cockpit||!clear;
            }
            if(Rotor){
                angle=Mathf.Repeat(angle+Mathf.Clamp01(rpm*3.1f)*1710*Time.deltaTime,360);
                foreach(var p in Props)if(p){
                    bool tail=p.name=="DriftFlight_tail";
                    p.localRotation=Quaternion.AngleAxis(tail?angle*5:p.name=="DriftFlight_counter"?-angle:angle,tail?Vector3.right:Vector3.up);
                }
                return;
            }
            angle=Mathf.Repeat(angle+rpm*Mathf.Lerp(420,2150,rpm)*Time.deltaTime,360);
            foreach(var p in Props)if(p)p.localRotation=Quaternion.AngleAxis(System.Text.RegularExpressions.Regex.IsMatch(p.name,@"helice[A-Z]+2_")?-angle:angle,Vector3.forward);
        }
    }
}
