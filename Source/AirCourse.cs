using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UObject=UnityEngine.Object;

namespace DriftFlight.CarX
{
    // Local-only aerial challenge. Rendered obstacles have no Unity colliders:
    // all clearance, contact penalties and timing concern only this pilot's run.
    internal sealed class AirCourse : IDisposable
    {
        sealed class Gate {
            public Vector3 Position;
            public Quaternion Rotation;
            public float Radius,HalfHeight,Bank;
            public MeshRenderer Renderer;
        }
        sealed class Candidate {
            public Gate[] Gates;
            public int Coverage;
            public float Top,Score;
            public bool Compact;
        }
        readonly List<UObject> assets=new List<UObject>();
        GameObject root;
        IEnumerator<Candidate> layoutSearch;Candidate bestLayout;
        public bool Building=>layoutSearch!=null;
        Gate[] gates;
        CourseRun run;
        Vector3 previous;Quaternion previousRot;
        bool havePrevious;
        int generation,variant=-1;
        Scene scene;
        float messageUntil;
        string message="";
        Material steel,waiting,selected,preview,passed;
        public bool Active=>root&&gates!=null&&run!=null;
        public string Status{get;private set;}="No air course summoned.";
        public string Summary=>!Active?Status:run.Finished?"Finished: "+Clock(run.Score)+"  |  Best: "+Clock(run.Best):
            "Gate "+(run.Next+1)+"/"+CourseRules.GateCount+(run.Started?"  |  "+Clock(run.Score):"  •  Cross start gate");
        public string Toggle(FlightSession f){
            if(Active||Building){Clear();return Status="Air course removed.";}
            return Summon(f);
        }

        public string Summon(FlightSession flight){
            if(flight==null||!flight.Valid||flight.Crashed||!flight.FlightBody)return Status="Enter flight mode before summoning a course.";
            Clear();
            try{
                var b=flight.FlightBody;var origin=b.position;
                Vector3 forward=Vector3.ProjectOnPlane(b.transform.forward,Vector3.up);
                if(forward.sqrMagnitude<.02f)forward=Vector3.ProjectOnPlane(b.velocity,Vector3.up);
                if(forward.sqrMagnitude<.02f)forward=Vector3.forward;
                scene=SceneManager.GetActiveScene();
                generation=flight.ResetGeneration;
                variant=(variant+1)%3;layoutSearch=FindLayouts(origin,forward.normalized,flight.Grounded).GetEnumerator();bestLayout=null;
                Status="Finding clear airspace for the course…";
                TickBuild(flight);
                return Status;
            }catch(Exception e){Clear();Status="Air course unavailable: "+CarXBinding.Root(e);Notice(Status);return Status;}
        }
        // One or two candidate footprints per update, instead of blocking the game
        // with a whole-map terrain scan when the player summons the course.
        public void TickBuild(FlightSession flight){
            if(!Building)return;
            if(flight==null||!flight.Valid||flight.Crashed||generation!=flight.ResetGeneration||SceneManager.GetActiveScene()!=scene){Clear();return;}
            try{
                for(int step=0;step<2;step++){
                    if(!layoutSearch.MoveNext()){FinishLayout(bestLayout);return;}
                    var candidate=layoutSearch.Current;
                    if(candidate!=null&&(bestLayout==null||candidate.Score>bestLayout.Score))bestLayout=candidate;
                    if(candidate!=null&&candidate.Coverage==CourseRules.GateCount*4-1){FinishLayout(candidate);return;}
                }
            }catch(Exception e){Clear();Status="Air course unavailable: "+CarXBinding.Root(e);Notice(Status);}
        }
        void FinishLayout(Candidate result){
            layoutSearch?.Dispose();layoutSearch=null;bestLayout=null;
            if(result==null){Status="No suitable airspace found. Summon again from a different position over the map.";Notice(Status);return;}
            MakeVisuals(result);run=new CourseRun();havePrevious=false;RefreshColors();
            Status=CourseRules.Name(variant)+" — "+CourseRules.GateCount+" gates. Cross gate 1 to start."+(result.Coverage<CourseRules.GateCount*4-1?" Partly over open sky.":"");
        }
        static bool Terrain(Vector3 point,float top,out float height){
            height=float.NegativeInfinity;
            foreach(var hit in Physics.RaycastAll(new Vector3(point.x,top,point.z),Vector3.down,3000f,~0,QueryTriggerInteraction.Ignore)){
                if(!hit.collider||hit.rigidbody||hit.normal.y<.10f)continue;
                height=Mathf.Max(height,hit.point.y);
            }
            return !float.IsNegativeInfinity(height);
        }
        // Different layouts are considered based on terrain beneath gate centres,
        // lateral aperture edges and intervening midpoints. Prefer full coverage, then larger radius.
        IEnumerable<Candidate> FindLayouts(Vector3 origin,Vector3 forward,bool grounded){
            float top=Mathf.Max(800f,origin.y+500f);
            bool originTerrain=Terrain(origin,top,out float anchorHeight);
            foreach(float radius in new[]{115f,100f,85f,75f}){
                float lead=grounded?Mathf.Max(110f,radius*1.10f):Mathf.Max(65f,radius*.60f);
                foreach(float heading in new[]{0f,60f,-60f,120f,-120f,180f}){
                    var f=Quaternion.AngleAxis(heading,Vector3.up)*forward;
                    var side=Vector3.Cross(Vector3.up,f).normalized;
                    foreach(int turn in new[]{1,-1}){
                        int count=CourseRules.GateCount;
                        var g=new Gate[count];float high=float.NegativeInfinity;
                        int coverage=0,total=0;
                        if(originTerrain)high=anchorHeight;
                        for(int i=0;i<count;i++){
                            var p=CourseRules.Layout(i,radius,lead,variant);
                            g[i]=new Gate{Position=origin+side*(p.X*turn)+f*p.Z,Radius=p.Radius,HalfHeight=p.HalfHeight,Bank=p.Bank*turn};
                        }
                        for(int i=0;i<count;i++){
                            var thisGate=g[i];
                            var ahead=(i<count-1?g[i+1].Position-g[i].Position:g[i].Position-g[i-1].Position);
                            var cross=Vector3.Cross(Vector3.up,ahead.normalized);
                            Sample(thisGate.Position);
                            Sample(thisGate.Position+cross*thisGate.Radius);
                            Sample(thisGate.Position-cross*thisGate.Radius);
                            if(i<count-1)Sample(Vector3.Lerp(thisGate.Position,g[i+1].Position,.5f));
                            if(i%8==7)yield return null;
                            void Sample(Vector3 p){
                                total++;
                                if(Terrain(p,top,out float h)){coverage++;high=Mathf.Max(high,h);}
                            }
                        }
                        // When the map is very small, allow an open weave partly over
                        // empty sky rather than forcing obstacles into native roads.
                        if(coverage==0&&!originTerrain){yield return null;continue;}
                        float baseY=Mathf.Max(float.IsNegativeInfinity(high)?origin.y+38f:high+36f,origin.y+(grounded?0f:-8f));
                        for(int i=0;i<count;i++){
                            var p=CourseRules.Layout(i,radius,lead,variant);
                            var pos=g[i].Position;pos.y=baseY+p.Height;g[i].Position=pos;
                        }
                        for(int i=0;i<count;i++){
                            Vector3 tangent=i==0?g[1].Position-g[0].Position:
                                i==count-1?g[i].Position-g[i-1].Position:
                                (g[i].Position-g[i-1].Position).normalized+(g[i+1].Position-g[i].Position).normalized;
                            g[i].Rotation=Quaternion.LookRotation(tangent.normalized,Vector3.up)*Quaternion.Euler(0,0,g[i].Bank);
                        }
                        float score=1000f*coverage/total+radius*.34f-Mathf.Abs(heading)*.045f-Mathf.Max(0,high-origin.y)*.055f;
                        var candidate=new Candidate{Gates=g,Coverage=coverage,Top=high,Score=score,Compact=radius<120f};
                        // Validate physical corridor for static geometry in addition to downcasts.
                        // All ring centres are ≥36m above the highest sampled surface.
                        yield return ClearCorridor(candidate)?candidate:null;
                    }
                }
            }
        }
        static bool ClearCorridor(Candidate c){
            foreach(var gate in c.Gates)
                foreach(var col in Physics.OverlapSphere(gate.Position,gate.Radius+1f,~0,QueryTriggerInteraction.Ignore))
                    if(col&&!col.attachedRigidbody)return false;
            for(int i=0;i<c.Gates.Length-1;i++){
                var a=c.Gates[i].Position;var d=c.Gates[i+1].Position-a;
                foreach(var h in Physics.SphereCastAll(a,7f,d.normalized,d.magnitude,~0,QueryTriggerInteraction.Ignore))
                    if(h.collider&&!h.rigidbody)return false;
            }
            return true;
        }
        Material Mat(Color tint){
            var shader=Shader.Find("HDRP/Lit");if(!shader)shader=Shader.Find("Standard");
            var m=shader?new Material(shader):VaporFx.GlowMaterial(tint,false);assets.Add(m);
            foreach(var k in new[]{"_BaseColor","_Color","_UnlitColor"})if(m.HasProperty(k))m.SetColor(k,tint);
            if(m.HasProperty("_Smoothness"))m.SetFloat("_Smoothness",.34f);
            if(m.HasProperty("_Glossiness"))m.SetFloat("_Glossiness",.34f);
            if(m.HasProperty("_Metallic"))m.SetFloat("_Metallic",.42f);
            return m;
        }
        Material Highlight(Color tint){
            var material=VaporFx.GlowMaterial(tint,false);
            if(!material)return Mat(tint);
            assets.Add(material);
            return material;
        }
        void MakeVisuals(Candidate c){
            gates=c.Gates;root=new GameObject("DriftFlight_AirCourse");
            // Original three-dimensional annular gate, not a solid disc; alternating
            // white panels help visual depth/scale without excessive glow.
            Mesh ring=RingMesh();assets.Add(ring);
            steel=Mat(new Color(.73f,.76f,.79f,1));waiting=Mat(new Color(.23f,.34f,.43f,1));
            selected=Highlight(new Color(.10f,.85f,.95f,1));
            preview=Highlight(new Color(1f,.32f,.025f,1));
            passed=Mat(new Color(.21f,.27f,.30f,1));
            for(int i=0;i<gates.Length;i++){
                var g=gates[i];var go=new GameObject("Air Gate "+(i+1));go.transform.SetParent(root.transform,false);
                go.transform.SetPositionAndRotation(g.Position,g.Rotation);go.transform.localScale=new Vector3(g.Radius,g.HalfHeight,Mathf.Min(g.Radius,g.HalfHeight));
                go.AddComponent<MeshFilter>().sharedMesh=ring;g.Renderer=go.AddComponent<MeshRenderer>();
                g.Renderer.sharedMaterials=new[]{waiting,steel};
            }
        }
        static Mesh RingMesh(){
            const int n=64;
            var v=new Vector3[n*4];
            var main=new List<int>();var accents=new List<int>();
            for(int i=0;i<n;i++){
                float a=i*Mathf.PI*2/n;var d=new Vector3(Mathf.Cos(a),Mathf.Sin(a),0);
                int k=4*i;v[k]=d+Vector3.back*.018f;v[k+1]=d*1.045f+Vector3.back*.018f;
                v[k+2]=d+Vector3.forward*.018f;v[k+3]=d*1.045f+Vector3.forward*.018f;
            }
            for(int i=0;i<n;i++){
                int a=i*4,b=((i+1)%n)*4;
                var list=i%8<2?accents:main;
                // Front, back, inner and outer faces, consistently wound.
                list.AddRange(new[]{a,b,a+1,a+1,b,b+1,a+2,a+3,b+2,a+3,b+3,b+2,
                    a,a+2,b,a+2,b+2,b,a+1,b+1,a+3,a+3,b+1,b+3});
            }
            var m=new Mesh{name="DriftFlight hollow obstacle gate"};m.vertices=v;m.subMeshCount=2;
            m.SetTriangles(main,0);m.SetTriangles(accents,1);m.RecalculateNormals();m.RecalculateBounds();return m;
        }
        void RefreshColors(){
            if(!Active)return;
            for(int i=0;i<gates.Length;i++){
                var g=gates[i];if(!g.Renderer)continue;
                g.Renderer.sharedMaterials=new[]{i<run.Next?passed:i==run.Next?selected:i==run.Preview?preview:waiting,steel};
            }
        }
        public void Restart(FlightSession flight){
            if(!Active)return;
            run.Restart();havePrevious=false;generation=flight.ResetGeneration;RefreshColors();
            Notice("Restarted — fly through gate 1.");
        }
        void Notice(string text){message=text;messageUntil=Time.unscaledTime+2.6f;}
        public void Tick(FlightSession flight,float dt){
            if(!Active)return;
            if(flight==null||!flight.Valid||SceneManager.GetActiveScene()!=scene){Clear();return;}
            if(generation!=flight.ResetGeneration){Restart(flight);return;}
            if(flight.Crashed||flight.Paused){havePrevious=false;return;}
            if(run.Finished)return;
            var current=flight.FlightBody.position;
            if(!havePrevious){previous=current;previousRot=flight.FlightBody.rotation;havePrevious=true;return;}
            var delta=current-previous;
            // Teleports/resets must not award gates.
            if(delta.sqrMagnitude>90f*90f){previous=current;previousRot=flight.FlightBody.rotation;return;}
            // Score the swept physics segment against the same aperture as
            // the renderer. No hidden bank/heading requirement or circular proxy.
            run.Tick(dt);
            Vector3 segmentStart=previous;
            Quaternion startRot=previousRot;
            float remaining=dt;
            while(!run.Finished){
                var gate=gates[run.Next];
                Quaternion inverse=Quaternion.Inverse(gate.Rotation);
                Vector3 a=inverse*(segmentStart-gate.Position),b=inverse*(current-gate.Position);
                var hit=CourseRules.CrossEllipse(a.x,a.y,a.z,b.x,b.y,b.z,gate.Radius,gate.HalfHeight,out float fraction);
                if(hit==CourseRules.Pass.None)break;
                if(hit==CourseRules.Pass.Clear){
                    var center=Vector3.Lerp(a,b,fraction);
                    var pose=inverse*Quaternion.Slerp(startRot,flight.FlightBody.rotation,fraction);
                    foreach(var local in new[]{Vector3.right*5.6f,Vector3.left*5.6f,Vector3.forward*7f,Vector3.back*7f,Vector3.up*1.6f,Vector3.down*1.6f}){
                        var point=center+pose*local;
                        if(!CourseRules.FitsEllipse(point.x,point.y,gate.Radius+.35f,gate.HalfHeight+.35f)){hit=CourseRules.Pass.ClearWithClip;break;}
                    }
                }
                int index=run.Next;
                if(run.Crossing(index,hit,remaining,fraction)){
                    RefreshColors();
                    Notice(run.Finished?"Course complete! "+Clock(run.Score):
                        hit==CourseRules.Pass.ClearWithClip?"Gate "+(index+1)+" cleared  •  wing clip +3 s":
                        index==0?"Timer started":"Gate "+(index+1)+" cleared");
                    segmentStart=Vector3.Lerp(segmentStart,current,fraction);
                    startRot=Quaternion.Slerp(startRot,flight.FlightBody.rotation,fraction);
                    remaining*=1-fraction;if(remaining<.000001f)break;
                }else{
                    Notice(hit==CourseRules.Pass.Frame?"Frame hit — +3 s. Cross the opening.":"Gate missed — cross the opening.");
                    break;
                }
            }
            previous=current;previousRot=flight.FlightBody.rotation;
        }
        static string Clock(float s){if(s<0)return "—";return ((int)s/60).ToString("00")+":"+(s%60).ToString("00.00");}
        public void Draw(FlightSession flight){
            if(flight==null)return;
            if(Building){GUI.Box(new Rect(Screen.width-330,76,310,45),"Finding clear airspace… F6 cancels");return;}
            if(!Active){if(Time.unscaledTime<messageUntil)GUI.Label(new Rect(Screen.width-370,76,350,40),message,new GUIStyle(GUI.skin.label){wordWrap=true,fontSize=13});return;}
            float width=Mathf.Min(325f,Screen.width*.38f),x=Screen.width-width-20f,y=76f;
            GUI.Box(new Rect(x,y,width,130),"");
            var text=new GUIStyle(GUI.skin.label){fontSize=13};
            GUILayout.BeginArea(new Rect(x+11,y+5,width-22,122));
            GUILayout.Label(CourseRules.Name(variant)+"  •  "+(run.Finished?"COMPLETE":"Gate "+(run.Next+1)+"/"+gates.Length),text);
            string distance="";
            if(!run.Finished)distance="   |   "+Vector3.Distance(flight.FlightBody.position,gates[run.Next].Position).ToString("0")+" m";
            GUILayout.Label((run.Started?Clock(run.Score):"Cross gate 1 to start")+distance,text);
            GUILayout.Label("Best "+Clock(run.Best)+"   |   +"+run.Penalty.ToString("0")+" s  •  Misses "+run.Misses,text);
            if(!run.Finished){float bank=gates[run.Next].Bank;GUILayout.Label(Mathf.Abs(bank)<30?"Aim through the opening • 90–125 km/h":"Suggested bank "+(bank<0?"R ":"L ")+Mathf.Abs(bank).ToString("0")+"°",text);}
            GUILayout.Label(Time.unscaledTime<messageUntil?message:"F6 remove  •  restart in mod menu",text);
            GUILayout.EndArea();
            if(run.Finished)return;
            var cam=Camera.main;if(!cam)return;
            var marker=new GUIStyle(text){alignment=TextAnchor.MiddleCenter,fontStyle=FontStyle.Bold};
            var current=DrawMarker(cam,run.Next,false,marker,default);
            if(run.Preview>=0)DrawMarker(cam,run.Preview,true,marker,current);
        }
        Rect DrawMarker(Camera cam,int index,bool upcoming,GUIStyle style,Rect current){
            var pos=gates[index].Position;
            var sp=cam.WorldToScreenPoint(pos);
            string label=(upcoming?"NEXT ":"GATE ")+(index+1);
            Rect box;
            if(sp.z>0&&sp.x>48&&sp.x<Screen.width-48&&sp.y>40&&sp.y<Screen.height-40){
                // Keep the centre of the opening clear, even for aligned gates.
                box=new Rect(sp.x-48,Screen.height-sp.y+(upcoming?8:-31),96,23);
            }else{
                var local=cam.transform.InverseTransformPoint(pos);
                string direction=Mathf.Abs(local.x)>Mathf.Abs(local.y)?(local.x<0?"← LEFT":"RIGHT →"):(local.y>0?"↑ HIGH":"↓ LOW");
                if(sp.z<0)direction="TURN BACK  "+(local.x<0?"←":"→");
                label+="  "+direction;
                box=new Rect(Screen.width*.5f-116,upcoming?96:70,232,24);
            }
            if(upcoming&&box.Overlaps(current))
                box.y=current.yMax+box.height+3<Screen.height?current.yMax+3:current.yMin-box.height-3;
            var shadow=box;shadow.x++;shadow.y++;
            style.normal.textColor=Color.black;
            GUI.Label(shadow,label,style);
            style.normal.textColor=upcoming?new Color(1f,.53f,.12f):new Color(.28f,.95f,1f);
            GUI.Label(box,label,style);
            return box;
        }
        public void Clear(){
            layoutSearch?.Dispose();layoutSearch=null;bestLayout=null;
            if(root){root.SetActive(false);UObject.Destroy(root);}root=null;
            foreach(var a in assets)if(a)UObject.Destroy(a);assets.Clear();
            gates=null;run=null;havePrevious=false;message="";messageUntil=0;Status="No air course summoned.";
        }
        public void Dispose(){Clear();}
    }
}
