using System;
using System.Collections.Generic;
using UnityEngine;
using UObject=UnityEngine.Object;
namespace DriftFlight.CarX {
    internal interface IPilot:IDisposable {
        void Build();
        void SetCockpit(bool cockpit);
        bool Eye(out Vector3 p);
        void Update(EngineSpool engine,float pitch,float roll,float yaw,float throttle);
        string Description{get;}
    }
    // Articulated FlightGear Spitfire pilot from the bundled model, with a separate
    // contemporary helmet and visor. The original pilot source and notices ship with the project.
    internal sealed class MilitaryPilot:IPilot {
        static readonly Dictionary<string,Mesh> shapes=new Dictionary<string,Mesh>();
        static readonly Dictionary<string,Material> materials=new Dictionary<string,Material>();
        static Texture2D[] fabric;
        static PilotData data;
        readonly CarXBinding link;
        readonly Dictionary<string,Transform> parts=new Dictionary<string,Transform>();
        Transform origin,head;
        public string Description=>"Military flight suit + moving controls";
        public MilitaryPilot(CarXBinding l){link=l;}
        static void Load(){
            if(data!=null)return;
            var loaded=new PilotData(PackedAsset.Open(typeof(MilitaryPilot).Assembly,"DriftFlight.Pilot.bin"));
            fabric=new Texture2D[3];
            for(int i=0;i<3;i++){
                var tex=new Texture2D(512,512,TextureFormat.RGB24,false);
                fabric[i]=tex;tex.LoadRawTextureData(loaded.Fabric[i]);tex.Apply(false,true);
            }
            data=loaded;
        }
        static Mesh Shape(PilotData.Panel part){
            if(shapes.TryGetValue(part.Name,out var cached)&&cached)return cached;
            var a=part.Points;int n=a.Length/5;
            var vertices=new Vector3[n];var uv=new Vector2[n];var ix=new int[n];
            for(int i=0,j=0;i<n;i++,j+=5){
                vertices[i]=new Vector3(a[j],a[j+1],a[j+2]);uv[i]=new Vector2(a[j+3],a[j+4]);ix[i]=i;
            }
            var mesh=new Mesh{name=part.Name,vertices=vertices,uv=uv,triangles=ix};
            mesh.RecalculateNormals();mesh.RecalculateBounds();shapes[part.Name]=mesh;return mesh;
        }
        static Material Surface(PilotData.Panel p,bool period){
            string id=p.Name+(period?" old":"");
            if(materials.TryGetValue(id,out var cached)&&cached)return cached;
            var sh=Shader.Find("HDRP/Lit");if(!sh)sh=Shader.Find("Standard");if(!sh)sh=Shader.Find("Unlit/Color");
            var m=new Material(sh);materials[id]=m;
            bool visor=p.Name=="Sun visor";
            Color color=visor?new Color(.035f,.072f,.095f):p.Name=="Flight shell"?new Color(.49f,.53f,.52f):
                p.Skin<0?new Color(.12f,.13f,.115f):!period&&p.Name=="Mask"?new Color(.32f,.42f,.42f):
                !period&&(p.Name.StartsWith("Pilot-")||p.Name=="Collar")?new Color(.43f,.54f,.46f):Color.white;
            foreach(var k in new[]{"_Color","_BaseColor","_UnlitColor"})if(m.HasProperty(k))m.SetColor(k,color);
            if(p.Skin>=0)EffectTextures.Bind(m,fabric[p.Skin]);
            if(m.HasProperty("_Smoothness"))m.SetFloat("_Smoothness",visor?.94f:p.Skin<0?.41f:.18f);
            if(m.HasProperty("_Metallic"))m.SetFloat("_Metallic",visor?.45f:0);
            if(m.HasProperty("_DoubleSidedEnable")){m.SetFloat("_DoubleSidedEnable",1);m.EnableKeyword("_DOUBLESIDED_ON");}
            foreach(var key in new[]{"_CullMode","_CullModeForward"})if(m.HasProperty(key))m.SetInt(key,0);
            return m;
        }
        public void Build(){
            Load();
            var seat=CrewStation.For(link.Profile.Key);bool period=link.Profile.Key=="spitfire";
            origin=new GameObject("FlightX military pilot").transform;origin.SetParent(link.Body.transform,false);
            origin.localPosition=new Vector3(seat.X,seat.Y,seat.Z);origin.localScale=Vector3.one*seat.Scale;
            head=new GameObject("Head and breathing gear").transform;head.SetParent(origin,false);
            foreach(var p in data.Parts){
                if(!p.Used(period))continue;
                var o=new GameObject(p.Name);o.transform.SetParent(p.Head?head:origin,false);
                o.AddComponent<MeshFilter>().sharedMesh=Shape(p);
                o.AddComponent<MeshRenderer>().sharedMaterial=Surface(p,period);
                parts.Add(p.Name,o.transform);
            }
        }
        public bool Eye(out Vector3 point){point=origin?origin.position:default;return origin;}
        // In first person hide only the helmet, including in sparsely modeled cabins.
        public void SetCockpit(bool active){
            if(head&&head.gameObject.activeSelf==active)head.gameObject.SetActive(!active);
        }
        void ImportedPose(float pitch,float roll){
            Vector3 Relative(Vector3 point)=>origin.InverseTransformPoint(link.Body.transform.TransformPoint(point));
            var left=new Vector3(-.2f,-.535f,.145f);
            var right=new Vector3(.2f,-.535f,.145f);
            float scale=origin.localScale.x;
            switch(link.Profile.Key){
                case "il76":case "kc135":case "c130j":
                    var yoke=link.FleetVisual.Yoke;
                    if(yoke){
                        bool il=link.Profile.Key=="il76",kc=link.Profile.Key=="kc135";
                        float span=il?.100f:kc?.071f:.107f;
                        var handle=new Vector3(span,il?.015f:kc?.018f:.063f,il?-.007f:kc?0f:.002f);
                        right=origin.InverseTransformPoint(yoke.TransformPoint(handle));
                        handle.x=-span;
                        left=origin.InverseTransformPoint(yoke.TransformPoint(handle));
                    }
                    break;
                case "f16":
                    right=Relative(new Vector3(.178f,-.523f,3.283f));
                    left=Relative(new Vector3(-.247f,-.545f,2.992f));break;
                case "f22":right=Relative(new Vector3(0,-.302f,5.57f));break;
                case "su27":right=Relative(new Vector3(0,-.229f,5.152f));break;
                case "mi28":
                    right=Relative(new Vector3(0,.769f,1.635f));
                    left=Relative(new Vector3(-.282f,.749f,1.508f));break;
                case "mh6":
                    right=Relative(new Vector3(.394f,-.024f,2.644f));
                    left=Relative(new Vector3(.167f,-.179f,2.556f));break;
                case "ah6":
                    right=new Vector3(-.04f,-.337f,.3f)/scale;
                    left=new Vector3(-.325f,-.53f,.265f)/scale;break;
                case "su57":right=new Vector3(0,-.394f,.292f)/scale;break;
                case "a10":right=new Vector3(.016f,-.328f,.085f)/scale;break;
                case "mig29":right=new Vector3(0,-.468f,.272f)/scale;break;
                case "su25":right=new Vector3(.013f,-.57f,.158f)/scale;break;
                case "spitfire":right=new Vector3(.06f,-.49f,.427f)/scale;break;
            }
            var stick=link.FleetVisual?.Stick;
            if(stick){
                // The grip is measured in aircraft coordinates at neutral. Apply the
                // actual lever's pivot and current rotation before solving the elbow.
                var neutral=link.Body.transform.InverseTransformPoint(origin.TransformPoint(right));
                right=origin.InverseTransformPoint(stick.TransformPoint(neutral-stick.localPosition));
            }else if(!link.FleetVisual.Yoke){
                var motion=new Vector3(roll*.074f,0,-pitch*.072f);
                right+=motion;
                if(link.Profile.Key=="tu95"||link.Profile.Key=="kc135"){
                    left+=new Vector3(0,roll*.09f,-pitch*.072f);
                    right+=new Vector3(-motion.x,-roll*.09f,0);
                }
            }
            Arm(false,left);Arm(true,right);
        }
        // The meshes share eye-relative coordinates. Rotate each rigid piece about
        // its original joint, then place the joint at the end of the parent piece.
        static void Move(Transform t,Vector3 from,Vector3 to,Quaternion rotation,float length=1f){
            t.localScale=Vector3.one*length;
            t.localRotation=rotation;t.localPosition=to-rotation*(from*length);
        }
        void Arm(bool right,Vector3 target){
            float s=right?1:-1;
            var shoulder=new Vector3(.18f*s,-.246f,-.133f);
            var elbow=new Vector3(right?.153f:-.253f,-.516f,-.019f);
            var palm=new Vector3(right?.015f:-.313f,-.52f,.283f);
            target.y=Mathf.Min(target.y,-.178f);
            var reach=target-shoulder;
            var bend=Vector3.ProjectOnPlane(new Vector3(s*.55f,-1,-.25f),reach).normalized;
            float a=(elbow-shoulder).magnitude,b=(palm-elbow).magnitude;
            float extend=Mathf.Max(1f,(reach.magnitude+.001f)/(a+b));
            a*=extend;b*=extend;
            float d=Mathf.Max(reach.magnitude,.1f),along=(a*a+d*d-b*b)/(2*d);
            var joint=shoulder+reach.normalized*along+bend*Mathf.Sqrt(Mathf.Max(0,a*a-along*along));
            Move(parts[right?"Pilot-RUArm":"Pilot-LUArm"],shoulder,shoulder,Quaternion.FromToRotation(elbow-shoulder,joint-shoulder),extend);
            Move(parts[right?"Pilot-RLArm":"Pilot-LLArm"],elbow,joint,Quaternion.FromToRotation(palm-elbow,target-joint),extend);
        }
        void Boot(bool right,float yaw){
            var knee=new Vector3(right?.17f:-.17f,-.721f,.297f);
            var foot=new Vector3(right?.18f:-.18f,-.881f,.40f);
            var q=Quaternion.Euler((right?-1:1)*yaw*14,0,0);
            Move(parts[right?"Pilot-RLLeg":"Pilot-LLLeg"],knee,knee,q);
            Move(parts[right?"Boot-R":"Boot-L"],foot,knee+q*(foot-knee),q);
        }
        public void Update(EngineSpool engine,float pitch,float roll,float yaw,float throttle){
            if(!origin)return;
            var c=link.Controls;
            if(link.AircraftId==0&&c!=null){
                Arm(false,origin.InverseTransformPoint(c.LeftGrip));
                Arm(true,origin.InverseTransformPoint(Vector3.Lerp(c.RightGrip,c.SwitchGrip,c.SwitchReach)));
            }else if(link.Profile.Imported){
                ImportedPose(pitch,roll);
            }else{
                FleetCockpit.Grips(link.Profile.Key,pitch,roll,throttle,out var l,out var r);Arm(false,l);Arm(true,r);
            }
            Boot(false,yaw);Boot(true,yaw);
        }
        public void Dispose(){if(origin){origin.gameObject.SetActive(false);UObject.Destroy(origin.gameObject);}parts.Clear();origin=null;}
        public static void Clear(){
            foreach(var m in shapes.Values)if(m)UObject.Destroy(m);shapes.Clear();
            foreach(var m in materials.Values)if(m)UObject.Destroy(m);materials.Clear();
            if(fabric!=null)foreach(var t in fabric)if(t)UObject.Destroy(t);fabric=null;data=null;
        }
    }
}
