using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UObject=UnityEngine.Object;

namespace DriftFlight.CarX
{
    // Optional presentation features never prevent the validated physics prototype running.
    internal sealed class FlightPresentation
    {
        readonly CarXBinding link;
        readonly Dictionary<Renderer,bool> hidden=new Dictionary<Renderer,bool>();
        readonly Dictionary<Renderer,bool> forced=new Dictionary<Renderer,bool>();
        readonly Dictionary<Behaviour,bool> muted=new Dictionary<Behaviour,bool>();
        readonly List<UObject> created=new List<UObject>();
        Camera camera;
        Exterior exterior;
        bool systemsFailed;
        public void Systems(int damage,int lights,bool warp){
            var shell=link.FleetVisual?.Shell;
            if(shell)shell.Rotate(Vector3.up,72f*Time.deltaTime,Space.Self);
            if(systemsFailed)return;
            try{UpdateSystems(damage,lights,warp);}
            catch(Exception e){
                systemsFailed=true;cockpit?.ClearCuts();exterior?.Dispose();exterior=null;
                Status+=" | Exterior: "+CarXBinding.Root(e);
            }
        }
        void UpdateSystems(int damage,int lights,bool warp){
            if(exterior==null)exterior=new Exterior(link);
            if(exterior.Sections!=(damage&14))cockpit?.ClearCuts();
            exterior.Tick(damage,lights,warp,crashHidden.Count==0);
        }
        float oldFov,oldNear,extraFov;
        Vector3 oldPosition,flightPosition;
        Quaternion oldRotation,flightRotation;
        public bool SightZoom;
        public MousePilot Mouse;
        public float GroundClearance;
        float flightFov,flightNear,sightBlend;
        public float SpeedFov=12;
        public void EndRender(){
            if(!camera)return;
            // Relinquish the camera at frame end. Leave a newer camera owner's changes intact.
            if(camera.fieldOfView==flightFov)camera.fieldOfView=oldFov;
            if(camera.nearClipPlane==flightNear)camera.nearClipPlane=oldNear;
            if(camera.transform.position==flightPosition&&camera.transform.rotation==flightRotation)
                camera.transform.SetPositionAndRotation(oldPosition,oldRotation);
            camera=null;
        }
        float orbitYaw,orbitPitch=10,zoomFactor=1f,nextDonorScan;
        IPilot pilot;
        // Some source models already contain crew. An exterior-only view has no seat.
        bool IncludePilot=>!link.Profile.Ufo&&!link.Profile.NoseCamera&&link.Profile.Key!="ah64";
        void StartPilot(){
            string key=link.Profile.Key;
            pilot=key=="c172"||key=="c208"?(IPilot)new NativePilot(link):new MilitaryPilot(link);
            try{pilot.Build();}catch{pilot.Dispose();pilot=null;throw;}
        }
        FleetCockpit cockpit;
        Component pilotSource;
        bool remotePilotFailed,remoteAudioFailed;
        FmodJetAudio fmod;
        
        int view;
        readonly VaporFx vapor=new VaporFx();
        public float LookX,LookY,MouseLookSensitivity=2f,PadLookSensitivity=2f;
        public bool Freelook;
        public bool ClearCockpit=true;public float CockpitFov=93f;
        readonly Dictionary<Renderer,bool> crashHidden=new Dictionary<Renderer,bool>();
        public void ShowAircraft(bool show){
            if(show){foreach(var p in crashHidden)if(p.Key)p.Key.enabled=p.Value;crashHidden.Clear();return;}
            foreach(var r in link.Body.GetComponentsInChildren<Renderer>(true))if(r&&!crashHidden.ContainsKey(r)){crashHidden[r]=r.enabled;r.enabled=false;}
            vapor.Clear();
        }
        public void Recenter(){orbitYaw=0;orbitPitch=view==2?0:10;Freelook=false;LookX=LookY=0;}
        public string Status {get;private set;}="";
        public string PilotStatus=>pilot?.Description??"";
        public string View => view==0?"NATIVE":view==1?"CHASE":(link.Profile.Ufo||link.Profile.NoseCamera)?"FIRST PERSON":"COCKPIT";
        public FlightPresentation(CarXBinding binding){link=binding;view=binding.Standalone?1:0;}
        void Attempt(string name,Action a){try{a();}catch(Exception e){Status+=(Status.Length==0?"":" | ")+name+": "+CarXBinding.Root(e);}}
        public void Start()
        {
            if(IncludePilot)Attempt("Pilot",()=>{StartPilot();});
            if(link.AircraftId!=0&&!link.Profile.Ufo&&!link.Profile.Imported)Attempt("Fleet cockpit",()=>{
                cockpit=new FleetCockpit(link);
                try{cockpit.Build();}catch{cockpit.Dispose();cockpit=null;throw;}
            });

            Attempt("Car visuals",HideDonor);
            Attempt("Car sound",MuteDonor);
            Attempt("Jet audio",()=>CreateAudio(false));
            Attempt("Exhaust",CreatePlume);
            Attempt("Surfaces",PrepareMesh);if(!link.Profile.Ufo)Attempt("Wing vapor",()=>vapor.Build(link));
        }
        bool AircraftVisual(Transform t)
        {
            while(t && t!=link.Body.transform){
                if(t.name.StartsWith("F-35",StringComparison.OrdinalIgnoreCase)||
                   t.name.StartsWith("DriftFlight_",StringComparison.Ordinal))return true;
                t=t.parent;
            }return false;
        }
        void HideDonor()
        {
            var car=(Component)link.Car;
            var model=RoomScope.Get(car,"carModel");
            var visual=model as Component??(model as GameObject)?.transform;
            foreach(var root in new Component[]{car,link.Anchor,visual})
            if(root)foreach(var r in root.GetComponentsInChildren<Renderer>(true))
                if(r && !hidden.ContainsKey(r)&&!r.transform.IsChildOf(link.Body.transform))
                {hidden[r]=r.enabled;forced[r]=r.forceRenderingOff;r.enabled=false;r.forceRenderingOff=true;}
        }
        void MuteDonor()
        {
            foreach(var root in new Component[]{(Component)link.Car,link.Anchor})
            if(root)foreach(var b in root.GetComponentsInChildren<Behaviour>(true))
            {
                if(!b||muted.ContainsKey(b))continue;
                string n=b.GetType().Name;
                if(n.StartsWith("FMODCar",StringComparison.Ordinal)||n=="FMODTyreSound"||n.StartsWith("FMODWheel",StringComparison.Ordinal))
                {muted[b]=b.enabled;b.enabled=false;}
            }
            if(muted.Count==0)throw new InvalidOperationException("No matching local FMOD car audio components.");
            foreach(var root in new Component[]{(Component)link.Car,link.Anchor})if(root)
                foreach(var light in root.GetComponentsInChildren<Light>(true))
                    if(light&&light.type!=LightType.Directional&&!muted.ContainsKey(light)&&!light.transform.IsChildOf(link.Body.transform)){
                        muted.Add(light,light.enabled);light.enabled=false;
                    }
        }
        void CreateAudio(bool remote){
            fmod=new FmodJetAudio(link.Profile.Propulsion,remote);
            try{fmod.Start();Status+=(Status.Length>0?" | ":"")+"Aircraft audio (FMOD)";}
            catch{fmod.Dispose();fmod=null;throw;}
        }
        float flame,heat;
        Vector3[] ports;
        float[] radii;
        void CreatePlume(){
            if(link.Profile.Prop||link.Profile.Ufo)return;
            ports=link.AircraftId==0?new[]{new Vector3(0,-.166f,-6.215f)}:link.FleetGeometry.Nozzles;
            radii=link.AircraftId==0?new[]{.39f}:link.FleetGeometry.NozzleRadius;
            if(ports!=null&&ports.Length>0)SoftFx.Draws.Add(PaintExhaust);
        }
        void Exhaust(float rpm,bool burner,bool running){
            heat=running?Mathf.InverseLerp(.46f,1,rpm):0;
            flame=Mathf.MoveTowards(flame,running&&burner&&link.Profile.Burner?1:0,Time.deltaTime*(burner?4:3));
        }
        void PaintExhaust(){
            if(!link.Body||crashHidden.Count>0||(view==2&&!link.Spectator.Watching)||heat+flame<.01f)return;
            var root=link.Body.transform;
            var toCamera=(SoftFx.Cam.transform.position-root.position).normalized;
            float aft=Vector3.Dot(-root.forward,toCamera);
            if(aft<-.12f)return;
            for(int i=0;i<ports.Length;i++){
                Vector3 p=root.TransformPoint(ports[i]);float r=radii[i];
                if(!SoftFx.Visible(p))continue;
                SoftFx.Puff(p,r*2.1f,new Color(1,.54f,.16f,heat*(.22f+.49f*flame)));
                if(flame<.02f)continue;
                float length=r*flame*(7.6f+2.6f*heat+.25f*Mathf.Sin(Time.time*34+i));
                SoftFx.Jet(p,p-root.forward*length,r,flame);
                float overlap=Mathf.Lerp(.44f,.15f,Mathf.Pow(Mathf.Clamp01(aft),5));
                for(int j=0;j<42;j++){
                    float t=(j+.35f)/42;
                    float pulse=Mathf.Pow(.5f+.5f*Mathf.Cos(32*t-.55f*Mathf.Sin(Time.time*17+i)),4);
                    Vector3 pos=p-root.forward*(length*t);
                    float strength=overlap*flame*(1-t*t);
                    float diameter=r*(2.52f-1.36f*t);
                    SoftFx.Puff(pos,diameter,new Color(.40f,.35f,1,.19f*strength));
                    SoftFx.Puff(pos,diameter*(.26f+.32f*pulse),new Color(1,.44f+.35f*pulse,.31f,.55f*pulse*strength));
                }
            }
        }
        void PrepareMesh()
        {
            if(link.Surfaces==null||(link.AircraftId==0&&link.Surfaces.Length!=12))throw new InvalidOperationException("Articulated surface rig unavailable");
        }
        void Animate(float p,float r,float y,float speed,float gear=0,bool airbrake=false)
        {
            if(link.Surfaces==null)return;
            float lowSpeed=gear*Mathf.Clamp01((100f-speed)/70f);
            float leading=Mathf.Clamp01(lowSpeed*.65f+Mathf.Max(0,p)*.45f);
            foreach(var s in link.Surfaces){
                float angle=0;
                if(link.AircraftId==0){
                    if(s.Kind==1)angle=r*19f+s.Side*(-lowSpeed*12f+(airbrake?9f:0));
                    else if(s.Kind==2)angle=s.Side*(leading*12f+Mathf.Abs(r)*3f);
                    else if(s.Kind==3)angle=y*18f;
                    else if(s.Kind==4)angle=s.Side*p*19f+r*9f;
                }else if(PlaneControls.Applies(link.AircraftId)){
                    angle=PlaneControls.Deflection(link.Profile,s.Kind,s.Side,p,r,y,lowSpeed,leading,airbrake);
                }else continue;
                s.Set(angle,Time.deltaTime);
            }
        }
        void RestoreCamera()
        {
            EndRender();
        }
        public void ResetVapor(){vapor.Clear();}
        public void CycleView(){RestoreCamera();view=link.Standalone?(view==1?2:1):(view+1)%3;orbitYaw=0;orbitPitch=view==2?0:10;}
        public void Orbit(float x,float y,float zoom){
            orbitYaw+=x*5f*MouseLookSensitivity;orbitPitch=Mathf.Clamp(orbitPitch-y*4f*MouseLookSensitivity,-65f,75f);
            zoomFactor=Mathf.Clamp(zoomFactor-zoom*.6f,.62f,1.65f);
        }
        void PositionCamera()
        {
            if(view==0||link.FreeCamera||link.Spectator.Watching){if(crashHidden.Count==0)pilot?.SetCockpit(false);return;}
            Camera c=Camera.main;
            if(!c)return;
            RestoreCamera();camera=c;oldFov=c.fieldOfView;oldNear=c.nearClipPlane;
            oldPosition=c.transform.position;oldRotation=c.transform.rotation;
            float kph=link.Body.velocity.magnitude*3.6f;
            float desired=SyncRules.FieldOfView(75,kph,SpeedFov)-75;
            if(link.Profile.Ufo&&SpeedFov>0)desired+=18*Mathf.InverseLerp(310,1350,kph);
            extraFov=Mathf.Lerp(extraFov,desired,1-Mathf.Exp(-Time.deltaTime*3.2f));
            var b=link.VisualBounds;var t=link.Body.transform;
            orbitYaw=Mathf.Repeat(orbitYaw+LookX*115f*PadLookSensitivity*Time.unscaledDeltaTime+180f,360f)-180f;
            orbitPitch=Mathf.Clamp(orbitPitch-LookY*85f*PadLookSensitivity*Time.unscaledDeltaTime,-65f,75f);
            if(!Freelook){
                float t0=1-Mathf.Exp(-6f*Time.unscaledDeltaTime);
                orbitYaw=Mathf.LerpAngle(orbitYaw,0,t0);
                orbitPitch=Mathf.Lerp(orbitPitch,view==2?0:10,t0);
            }
            var look=Quaternion.Euler(orbitPitch,orbitYaw,0);
            if(link.FleetVisual==null&&link.AssetCanopy){var canopy=link.AssetCanopy.GetComponent<Renderer>();if(canopy)canopy.enabled=view!=2&&crashHidden.Count==0;}
            if(link.CockpitFrame){
                var frame=link.CockpitFrame.GetComponent<Renderer>();
                if(frame)frame.enabled=crashHidden.Count==0&&(view!=2||!ClearCockpit);
            }
            if(crashHidden.Count==0)pilot?.SetCockpit(view==2);
            if(view==2)
            {
                var cb=link.CanopyBounds;
                var eye=t.TransformPoint(link.AircraftId==0?new Vector3(cb.center.x,1.00f,4.58f):link.FleetGeometry.Eye);
                if(cockpit!=null)eye=cockpit.Eye;
                if(cockpit==null&&!link.Profile.Imported&&pilot!=null&&pilot.Eye(out var actualEye))eye=actualEye;
                float tilt=link.Profile.Key=="mi28"?4f:link.Profile.Key=="c130j"?9f:link.Profile.Key=="tu22"?7f:
                    link.Profile.Key=="mh6"||link.Profile.Key=="c172"||link.Profile.Key=="c208"?6f:0f;
                c.transform.SetPositionAndRotation(eye,t.rotation*Quaternion.Euler(orbitPitch+tilt,orbitYaw,0));
                c.fieldOfView=Mathf.Clamp(CockpitFov,75f,105f)+extraFov*.42f;c.nearClipPlane=.025f;
            }else{
                var target=t.TransformPoint(b.center+Vector3.forward*b.size.z*.08f);
                var heading=Mouse!=null?Mouse.Chase(t.rotation,Time.unscaledDeltaTime):t.rotation;
                var rotation=heading*look;
                var pos=target-(rotation*Vector3.forward)*(b.size.z*1.28f*zoomFactor);
                if(Mouse!=null&&Mouse.Tracking&&GroundClearance>=0)
                    pos.y=Mathf.Max(pos.y,link.Body.worldCenterOfMass.y-GroundClearance+1.1f);
                c.transform.SetPositionAndRotation(pos,rotation);
                c.fieldOfView=75f+extraFov;c.nearClipPlane=.15f;
            }
            flightPosition=c.transform.position;flightRotation=c.transform.rotation;
            sightBlend=Mathf.Lerp(sightBlend,SightZoom?1:0,1-Mathf.Exp(-10*Time.unscaledDeltaTime));
            c.fieldOfView*=Mathf.Lerp(1,.56f,sightBlend);
            flightFov=c.fieldOfView;flightNear=c.nearClipPlane;
            Mouse?.RecordView(flightRotation,flightFov);
        }
        Vector3 crew;float power;
        void SmoothCrew(ref float pitch,ref float roll,ref float yaw,float throttle){
            float alpha=1-Mathf.Exp(-11f*Time.deltaTime);
            crew=Vector3.Lerp(crew,new Vector3(pitch,roll,yaw),alpha);
            power=Mathf.Lerp(power,throttle,alpha);
            pitch=crew.x;roll=crew.y;yaw=crew.z;
        }
        public void Update(EngineSpool e,float speed,bool burner,float pitch,float roll,float yaw,bool paused,bool vaporOn,float gear,bool airbrake,float lever)
        {
            bool watching=link.Spectator.Watching;
            bool cockpitView=view==2&&!watching;
            if(watching){
                EndRender();
                if(crashHidden.Count==0){
                    pilot?.SetCockpit(false);
                    if(link.FleetVisual==null&&link.AssetCanopy){
                        var canopy=link.AssetCanopy.GetComponent<Renderer>();
                        if(canopy)canopy.enabled=true;
                    }
                }
            }
            // Reapply snapshot-only donor states in case the normal car refreshes its visuals.
            if(Time.unscaledTime>=nextDonorScan){nextDonorScan=Time.unscaledTime+.33f;Attempt("Donor refresh",HideDonor);}
            foreach(var r in hidden.Keys)if(r){r.enabled=false;r.forceRenderingOff=true;}
            foreach(var b in muted.Keys)if(b)b.enabled=false;
            if(fmod!=null)try{fmod.Update(e.Rpm,speed,burner,paused,cockpitView,(int)e.Mode);}catch{fmod.Dispose();fmod=null;Status+=" | FMOD playback lost";}
            if(!paused)SmoothCrew(ref pitch,ref roll,ref yaw,lever);
            if(link.Controls!=null)link.Controls.Update(e,pitch,roll,yaw);
            link.FleetVisual?.PoseYoke(pitch,roll);
            if(pilot!=null&&crashHidden.Count==0)Attempt("Pilot pose",()=>pilot.Update(e,pitch,roll,yaw,power));
            if(cockpit!=null&&crashHidden.Count==0){
                cockpit.SetCockpit(cockpitView);
                cockpit.Update(yaw,pitch,roll,power,speed,e.Rpm,false);
            }
            Exhaust(e.Rpm,burner,e.Ready);
            if(link.CustomExterior)link.CustomExterior.forceRenderingOff=cockpitView;
            link.FleetVisual?.Update(e.Rpm,cockpitView,ClearCockpit,crashHidden.Count==0);
            if(!paused)link.FleetVisual?.UpdateMotion(speed,gear,crashHidden.Count==0);
            vapor.Set(vaporOn&&!paused,Mathf.Clamp01((speed-90f)/100f+(Mathf.Abs(pitch)+Mathf.Abs(roll))*.36f));
            if(!paused){Attempt("Camera",PositionCamera);Attempt("Surface animation",()=>Animate(pitch,roll,yaw,speed,gear,airbrake));}
            if(Status.Length>700)Status=Status.Substring(Status.Length-700);
        }
        bool remoteWarp;
        public void FlyPast(Camera listener,float speed){
            if(!listener||fmod==null||!link.Body||crashHidden.Count>0)return;
            var rel=link.Body.position-listener.transform.position;
            fmod.Pass(rel.magnitude,speed,Vector3.Dot(rel.normalized,listener.transform.right),remoteWarp);
        }
        public void StartRemote(){Attempt("Remote exhaust",CreatePlume);Attempt("Remote surfaces",PrepareMesh);if(!link.Profile.Ufo)Attempt("Remote vapor",()=>vapor.Build(link));}
        public void UpdateRemote(float rpm,float speed,bool burner,float pitch,float roll,float yaw,bool vaporOn,float gear=0,float throttle=0,int engineState=0,bool airbrake=false,bool warp=false)
        {
            remoteWarp=link.Profile.Ufo&&warp;
            float audioRadius=SyncRules.PassRadius(remoteWarp)+40f;
            var audioCam=Camera.main;
            float audioDistance=audioCam?Vector3.Distance(audioCam.transform.position,link.Body.position):1000;
            if(audioDistance<audioRadius&&fmod==null&&!remoteAudioFailed){try{CreateAudio(true);}catch{remoteAudioFailed=true;}}
            if(audioDistance>audioRadius+50f&&fmod!=null&&!fmod.PassPlaying){fmod.Dispose();fmod=null;}
            if(fmod!=null)try{fmod.Update(rpm,speed,burner,false,false,engineState,audioDistance);}catch{fmod.Dispose();fmod=null;remoteAudioFailed=true;}
            Exhaust(rpm,burner,engineState==(int)EngineSpool.State.Ready);
            link.FleetVisual?.Update(rpm,false,false,crashHidden.Count==0);
            link.FleetVisual?.UpdateMotion(speed,gear,crashHidden.Count==0);
            if(crashHidden.Count>0)return;
            SmoothCrew(ref pitch,ref roll,ref yaw,throttle);throttle=power;
            link.FleetVisual?.PoseYoke(pitch,roll);
            link.Controls?.UpdateVisual((EngineSpool.State)engineState,throttle,pitch,roll,yaw);
            var cam=Camera.main;
            float distance=cam?Vector3.Distance(cam.transform.position,link.Body.position):1000f;
            if(pilot!=null&&(distance>110f||(pilot is NativePilot&&link.PilotSource&&link.PilotSource!=pilotSource))){
                pilot.Dispose();pilot=null;
            }
            if(IncludePilot&&distance<75f&&pilot==null&&!remotePilotFailed){
                try{pilotSource=link.PilotSource;StartPilot();}
                catch{pilot?.Dispose();pilot=null;remotePilotFailed=true;}
            }
            pilot?.Update(null,pitch,roll,yaw,throttle);
            vapor.Set(vaporOn,Mathf.Clamp01((speed-90f)/100f+(Mathf.Abs(pitch)+Mathf.Abs(roll))*.36f));Attempt("Remote surfaces",()=>Animate(pitch,roll,yaw,speed,gear,airbrake));
            if(Status.Length>700)Status=Status.Substring(Status.Length-700);
        }
        public void Restore()
        {
            SoftFx.Draws.Remove(PaintExhaust);RestoreCamera();vapor.Dispose();fmod?.Dispose();fmod=null;cockpit?.Dispose();cockpit=null;exterior?.Dispose();exterior=null;
            
            foreach(var p in hidden)if(p.Key){p.Key.enabled=p.Value;p.Key.forceRenderingOff=forced[p.Key];}
            foreach(var p in muted)if(p.Key)p.Key.enabled=p.Value;
            pilot?.Dispose();pilot=null;
            foreach(var obj in created)if(obj){if(obj is GameObject go)go.SetActive(false);UObject.Destroy(obj);}
            hidden.Clear();muted.Clear();created.Clear();
        }
    }
}
