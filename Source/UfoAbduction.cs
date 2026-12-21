using System;
using KSL.API;
using System.Collections.Generic;
using UnityEngine;
namespace DriftFlight.CarX {
    // An optional peer minigame. Remote packets advertise a beam/request only.
    // Every lift force is computed on and applied by the explicitly accepting local client.
    internal sealed class UfoAbduction:IDisposable {
        readonly FlightSync sync;
        readonly List<ulong> ids=new List<ulong>();
        FlightSession flight;
        ulong selected,pending,captor,blocked;
        ulong lastRoom;
        float captureStart,requestTimeout,nextScan;
        int resetGeneration;
        bool beam;
        public bool Allow;
        public bool Beam=>beam;
        public bool Captured=>captor!=0;
        public bool Pending=>pending!=0;
        public string Status{get;private set;}="";
        readonly FlightKeys keys;
        readonly PadInput pad;
        string SelectLabel=>keys.Name(KeyCode.K)+(pad.Enabled&&pad.Button(9)!="Unavailable"&&pad.Button(9)!="Unassigned"?" / "+pad.Button(9):"");
        string ReleaseLabel=>keys.Name(KeyCode.F5);
        public UfoAbduction(FlightSync s,FlightKeys keys,PadInput pad){sync=s;this.keys=keys;this.pad=pad;}
        public void DrawSettings(){
            Kino.UI.Toggle("Allow UFO abduction requests this session",ref Allow);
            Kino.UI.Label($"Each capture needs your acceptance. {SelectLabel} accepts or releases. {ReleaseLabel} releases.");
            if(!Allow)Release();
        }
        bool LocalBody(out Rigidbody b,out int nativeId){
            b=null;nativeId=-1;if(Kino.UI.IsVisible||InputFocus.Typing)return false;
            if(flight!=null){if(flight.Paused||flight.Crashed||!flight.Valid)return false;b=flight.FlightBody;return b;}
            if(!sync.TractorReady||RoomScope.Paused||!sync.Scope.Valid||!sync.Scope.Online)return false;
            var ctrl=RoomScope.StaticGet("PlayerCarControl","instance");
            var car=RoomScope.Get(ctrl,"car") as Component;
            if(!car||!RoomScope.Flag(car,"isLocalPlayer")||RoomScope.Flag(ctrl,"blockControl"))return false;
            int n=RoomScope.NetworkId(car);if(n<0)n=int.MaxValue;
            b=RoomScope.Get(car,"getRigidbody") as Rigidbody;nativeId=n;return b&&!b.isKinematic;
        }
        static bool InBeam(Vector3 source,Vector3 target,bool traveling=false){
            if(source==target)return false;
            var d=target-source;float h=-d.y,side=new Vector2(d.x,d.z).magnitude;
            if(traveling?!TractorRules.InTransit(d.magnitude):!TractorRules.InBeam(h,side))return false;
            var origin=source;float len=d.magnitude;
            if(len<.01f)return false;
            // Never pull through scenery. Ignore all rigidbodies here; safety comes
            // from independently verified local target and existing collision physics.
            foreach(var hit in Physics.RaycastAll(origin,d/len,len,~0,QueryTriggerInteraction.Ignore))
                if(hit.collider&&!hit.rigidbody)return false;
            return true;
        }
        bool ValidUfo=>flight!=null&&flight.Profile.Ufo&&!flight.Crashed&&!flight.Paused&&flight.Engine.Ready&&!flight.ParkingBrake;
        public void TargetAction(){
            if(Captured){Release();return;}
            if(Pending){Accept();return;}
            if(flight==null||!flight.Profile.Ufo)return;
            if(selected!=0){TurnOff();return;}
            SelectTarget(false);
        }
        public void ToggleBeam(){
            if(beam){TurnOff();return;}
            if(Captured){Status="Release your own capture first";return;}
            if(!ValidUfo){Status="Start the UFO and release parking brake";return;}
            beam=true;SelectTarget(false);Status=selected!=0?"Tractor beam — request sent":"Tractor beam active — no opted-in target";
        }
        public void TurnOff(){beam=false;selected=0;if(flight!=null&&flight.FlightBody&&flight.Profile.Ufo)UfoBeamFx.Set(flight.FlightBody,false,0);}
        public void Release(){
            if(captor!=0||pending!=0){blocked=captor!=0?captor:pending;Status="Abduction released";}
            if(flight!=null)flight.BeingCarried=false;
            captor=0;pending=0;captureStart=0;requestTimeout=0;
        }
        public void Escape(){Release();TurnOff();}
        void SelectTarget(bool cycle){
            if(!ValidUfo){selected=0;return;}
            sync.TractorIds(ids);
            ids.RemoveAll(id=>!sync.TryTractor(id,out var p,out var b,out var ufo)||ufo&&(p.Flags&UfoState.Beam)!=0||(p.Flags&UfoState.Allows)==0||(p.Flags&UfoState.Captured)!=0&&p.Captor!=sync.LocalId||!InBeam(flight.FlightBody.position,b));
            ids.Sort((a,b)=>{
                sync.TryTractor(a,out _,out var aa,out _);sync.TryTractor(b,out _,out var bb,out _);
                return (aa-flight.FlightBody.position).sqrMagnitude.CompareTo((bb-flight.FlightBody.position).sqrMagnitude);
            });
            if(ids.Count==0){selected=0;return;}
            int old=ids.IndexOf(selected);
            if(old<0||cycle)selected=ids[0];
            if(cycle)Status="Tractor target "+(selected&0xffff).ToString("X4");
        }
        bool RequestValid(ulong who,Rigidbody local){
            return who!=0&&sync.TryTractor(who,out var p,out var b,out var ufo)&&ufo&&(p.Flags&UfoState.Beam)!=0&&p.Target==sync.LocalId&&InBeam(b,local.worldCenterOfMass,captor==who);
        }
        void Accept(){
            if(!Allow||pending==0||!LocalBody(out var b,out _)||!RequestValid(pending,b)){Release();return;}
            captor=pending;pending=0;if(flight!=null)flight.BeingCarried=true;captureStart=Time.unscaledTime;Status=$"Tractor capture accepted — {ReleaseLabel} to release";
        }
        public void Tick(FlightSession f){
            ulong room=sync.SessionKey;
            if(f!=flight||lastRoom!=room||(f!=null&&f.ResetGeneration!=resetGeneration)){
                Escape();flight=f;lastRoom=room;resetGeneration=f?.ResetGeneration??0;blocked=0;
            }
            if(beam&&!ValidUfo)TurnOff();
            if(f!=null&&f.Profile.Ufo&&f.FlightBody){
                Vector3 passenger=Vector3.zero;
                bool carrying=selected!=0&&sync.TryTractor(selected,out var locked,out passenger,out _)&&
                    (locked.Flags&UfoState.Captured)!=0&&locked.Captor==sync.LocalId;
                UfoBeamFx.Set(f.FlightBody,beam,TractorRules.Range,carrying,carrying?(Vector3?)passenger:null);
            }
            if(beam&&Time.unscaledTime>=nextScan){
                nextScan=Time.unscaledTime+.3f;
                if(selected==0||!sync.TryTractor(selected,out var target,out var targetBody,out _)||(target.Flags&UfoState.Allows)==0||!InBeam(f.FlightBody.position,targetBody,(target.Flags&UfoState.Captured)!=0&&target.Captor==sync.LocalId))SelectTarget(false);
                if(selected!=0&&sync.TryTractor(selected,out var t,out _,out _)&&(t.Flags&UfoState.Captured)!=0&&t.Captor==sync.LocalId)Status="Tractor beam — capture accepted";
            }
            bool local=LocalBody(out var body,out var nativeId);
            if(!Allow||!local||!sync.TractorReady){if(Captured||Pending)Release();}
            else {
                if(Captured&&(!RequestValid(captor,body)||Time.unscaledTime-captureStart>TractorRules.MaxCaptureSeconds))Release();
                if(Pending&&(!RequestValid(pending,body)||Time.unscaledTime>requestTimeout))Release();
                // A declined or released beam may not repeatedly prompt the same player.
                if(blocked!=0&&sync.TryTractor(blocked,out var blockedState,out _,out _)&&
                    ((blockedState.Flags&UfoState.Beam)==0||blockedState.Target!=sync.LocalId))blocked=0;
                if(!Captured&&!Pending&&!beam){
                    sync.TractorIds(ids);
                    foreach(var id in ids)if(id!=blocked&&RequestValid(id,body)){pending=id;requestTimeout=Time.unscaledTime+8f;Status=$"UFO requests to lift your vehicle — {SelectLabel} accepts, {ReleaseLabel} declines";break;}
                }
            }
            var state=new UfoState();
            if(Allow&&local){state.Flags|=UfoState.Allows;if(nativeId>=0){state.Flags|=UfoState.NativeCar;state.NativeId=nativeId;var p=body.worldCenterOfMass;state.X=p.x;state.Y=p.y;state.Z=p.z;}}
            if(beam){state.Flags|=UfoState.Beam;state.Target=selected;}
            if(Captured){state.Flags|=UfoState.Captured;state.Captor=captor;}
            sync.SendTractor(state);
        }
        public void FixedStep(){
            if(!Captured)return;
            if(!Allow||!LocalBody(out var local,out _)||!RequestValid(captor,local)||!sync.TryPeerUfo(captor,out var source)||Time.unscaledTime-captureStart>TractorRules.MaxCaptureSeconds){Release();return;}
            var diff=source.position-Vector3.up*TractorRules.HoldHeight-local.worldCenterOfMass;
            // Match the replicated velocity, including during warp. Only this consenting
            // client's physics is driven. Never teleport a participant through obstacles.
            Vector3 velocity=sync.PeerVelocity(captor);
            float dt=Mathf.Clamp(Time.fixedDeltaTime,.005f,.05f);
            Vector3 correction=Vector3.ClampMagnitude(new Vector3(SyncRules.FollowCorrection(diff.x),
                SyncRules.FollowCorrection(diff.y),SyncRules.FollowCorrection(diff.z)),38f);
            var goal=Vector3.ClampMagnitude(velocity+correction,195f);
            // Velocity servo in world space, independent of saucer roll or heading.
            // Limit the closing velocity at pickup and never move the body by teleport.
            var next=Vector3.MoveTowards(local.velocity,goal,dt*185f);
            local.AddForce(next-local.velocity-(local.useGravity?Physics.gravity*dt:Vector3.zero),ForceMode.VelocityChange);
            local.angularVelocity*=Mathf.Exp(-dt*5f);
        }
        public string Guide=>Captured?$"TRACTOR CAPTURE • {ReleaseLabel} release":Pending?$"UFO LIFT REQUEST • {SelectLabel} accept / {ReleaseLabel} decline":beam?selected==0?"TRACTOR ACTIVE • no opted-in target":"TRACTOR ACTIVE • target "+(selected&0xffff).ToString("X4"):"TRACTOR STANDBY";
        public void Draw(){
            if(!Captured&&!Pending)return;
            var r=new Rect((Screen.width-470)*.5f,Screen.height*.17f,470,72);
            GUI.Box(r,Pending?"UFO TRACTOR REQUEST":"TRACTOR CAPTURE");
            GUI.Label(new Rect(r.x+14,r.y+25,r.width-28,43),Pending?$"{SelectLabel} accepts lift (you may fall after release)\n{ReleaseLabel} declines":$"{SelectLabel} or {ReleaseLabel} releases immediately");
        }
        public void Dispose(){Escape();flight=null;}
    }
}
