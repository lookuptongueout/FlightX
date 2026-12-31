using System;
using KSL.API;
using System.Collections.Generic;
using UnityEngine;
namespace DriftFlight.CarX {
    // A synchronized peer minigame. Remote packets advertise a beam/request only.
    // Every lift force is computed on and applied by the local FlightX client.
    internal sealed class UfoAbduction:IDisposable {
        readonly FlightSync sync;
        readonly List<ulong> ids=new List<ulong>();
        readonly UfoState outgoing=new UfoState();
        FlightSession flight;
        ulong selected,pending,captor,blocked;
        ulong lastRoom;
        float captureStart,nextScan,selectedAt;
        int resetGeneration;
        bool beam;
        bool Allow=>sync.TractorReady;
        public bool Beam=>beam;
        public bool Captured=>captor!=0;
        public bool Pending=>pending!=0;
        public string Status{get;private set;}="";
        readonly FlightKeys keys;
        string ReleaseLabel=>keys.Name(KeyCode.F5);
        public UfoAbduction(FlightSync s,FlightKeys keys){sync=s;this.keys=keys;}
        public void DrawSettings(){
            Kino.UI.Label($"Tractor beams capture automatically during sync. {ReleaseLabel} releases.");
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
        readonly RaycastHit[] beamHits=new RaycastHit[32];
        bool InBeam(Vector3 source,Vector3 target,bool traveling=false,float speed=0){
            if(source==target)return false;
            var d=target-source;float h=-d.y,side=new Vector2(d.x,d.z).magnitude;
            if(traveling?!TractorRules.InTransit(d.magnitude,speed):!TractorRules.InBeam(h,side))return false;
            var origin=source;float len=d.magnitude;
            if(len<.01f)return false;
            // Never pull through scenery. Ignore all rigidbodies here; safety comes
            // from independently verified local target and existing collision physics.
            var hits=beamHits;
            int count=Physics.RaycastNonAlloc(origin,d/len,hits,len,~0,QueryTriggerInteraction.Ignore);
            // A saturated buffer cannot prove clear line of sight.
            if(count==hits.Length){
                hits=Physics.RaycastAll(origin,d/len,len,~0,QueryTriggerInteraction.Ignore);
                count=hits.Length;
            }
            for(int i=0;i<count;i++){
                var hit=hits[i];
                if(hit.collider&&!hit.rigidbody&&!BarrierFilter.Marked(hit.collider))return false;
            }
            return true;
        }
        bool ValidUfo=>flight!=null&&flight.Profile.Ufo&&!flight.Crashed&&!flight.Paused&&flight.Engine.Ready&&!flight.ParkingBrake;
        public void TargetAction(){
            if(Captured){Release();return;}
            if(flight==null||!flight.Profile.Ufo)return;
            if(selected!=0){TurnOff();return;}
            SelectTarget();
        }
        public void ToggleBeam(){
            if(beam){TurnOff();return;}
            if(Captured){Status="Release your own capture first";return;}
            if(!ValidUfo){Status="Start the UFO and release parking brake";return;}
            beam=true;SelectTarget();Status=selected!=0?"Tractor beam — acquiring":"Tractor beam active — no target";
        }
        public void TurnOff(){beam=false;selected=0;if(flight!=null&&flight.FlightBody&&flight.Profile.Ufo)UfoBeamFx.Set(flight.FlightBody,false,0);}
        public void Release(){
            if(captor!=0||pending!=0){blocked=captor!=0?captor:pending;Status="Abduction released";}
            if(flight!=null)flight.BeingCarried=false;
            captor=0;pending=0;captureStart=0;
        }
        public void Escape(){Release();TurnOff();}
        void SelectTarget(){
            if(!ValidUfo){selected=0;return;}
            sync.TractorIds(ids);
            var origin=flight.FlightBody.position;
            ulong best=0;
            float nearest=float.MaxValue;
            foreach(var id in ids){
                if(!sync.TryTractor(id,out var p,out var pos,out var ufo)||
                    (ufo&&(p.Flags&UfoState.Beam)!=0)||(p.Flags&UfoState.Allows)==0||
                    ((p.Flags&UfoState.Captured)!=0&&p.Captor!=sync.LocalId))continue;
                float distance=(pos-origin).sqrMagnitude;
                if(id!=selected&&distance>=nearest)continue;
                if(!InBeam(origin,pos))continue;
                if(id==selected)return;
                best=id;nearest=distance;
            }
            if(selected!=best)selectedAt=Time.unscaledTime;
            selected=best;
        }
        bool RequestValid(ulong who,Rigidbody local){
            return who!=0&&sync.TryTractor(who,out var p,out var b,out var ufo)&&ufo&&(p.Flags&UfoState.Beam)!=0&&p.Target==sync.LocalId&&InBeam(b,local.worldCenterOfMass,captor==who,sync.PeerVelocity(who).magnitude);
        }
        void Accept(){
            if(!Allow||pending==0||!LocalBody(out var b,out _)||!RequestValid(pending,b)){Release();return;}
            captor=pending;pending=0;if(flight!=null)flight.BeingCarried=true;captureStart=Time.unscaledTime;Status=$"Tractor engaged — {ReleaseLabel} to release";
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
                nextScan=Time.unscaledTime+.065f;
                // Wait for the passenger's acknowledgement before switching to
                // another candidate. Pickup still needs a local in-beam check.
                bool keep=false;
                if(selected!=0&&sync.TryTractor(selected,out var target,out var targetBody,out _)&&(target.Flags&UfoState.Allows)!=0){
                    bool held=(target.Flags&UfoState.Captured)!=0;
                    bool acquiring=Time.unscaledTime-selectedAt<.40f;
                    keep=(!held||target.Captor==sync.LocalId)&&InBeam(f.FlightBody.position,targetBody,
                        held||acquiring,Mathf.Max(f.FlightBody.velocity.magnitude,sync.PeerVelocity(selected).magnitude));
                }
                if(!keep)SelectTarget();
                if(selected!=0&&sync.TryTractor(selected,out var t,out _,out _)&&(t.Flags&UfoState.Captured)!=0&&t.Captor==sync.LocalId)Status="Tractor beam — engaged";
            }
            bool local=LocalBody(out var body,out var nativeId);
            if(!Allow||!local||!sync.TractorReady){if(Captured||Pending)Release();}
            else {
                if(Captured&&(!RequestValid(captor,body)||Time.unscaledTime-captureStart>TractorRules.MaxCaptureSeconds))Release();
                // After release, block reacquisition until the sender stops or switches target.
                if(blocked!=0&&sync.TryTractor(blocked,out var blockedState,out _,out _)&&
                    ((blockedState.Flags&UfoState.Beam)==0||blockedState.Target!=sync.LocalId))blocked=0;
                if(!Captured&&!Pending&&!beam){
                    sync.TractorIds(ids);
                    foreach(var id in ids)if(id!=blocked&&RequestValid(id,body)){pending=id;Accept();break;}
                }
            }
            // SendTractor serializes immediately. Clear every optional field
            // when switching from a car to flight or leaving a beam.
            var state=outgoing;
            state.ResetPayload();
            if(Allow&&local){state.Flags|=UfoState.Allows;if(nativeId>=0){state.Flags|=UfoState.NativeCar;state.NativeId=nativeId;var p=body.worldCenterOfMass;state.X=p.x;state.Y=p.y;state.Z=p.z;}}
            if(beam){state.Flags|=UfoState.Beam;state.Target=selected;}
            if(Captured){state.Flags|=UfoState.Captured;state.Captor=captor;}
            sync.SendTractor(state);
        }
        public void FixedStep(){
            if(!Captured)return;
            if(!Allow||!LocalBody(out var local,out _)||!RequestValid(captor,local)||!sync.TryPeerUfo(captor,out var source)||Time.unscaledTime-captureStart>TractorRules.MaxCaptureSeconds){Release();return;}
            var diff=sync.PeerAnchor(captor,source.position)-Vector3.up*TractorRules.HoldHeight-local.worldCenterOfMass;
            // Match the replicated velocity, including during warp. Only this consenting
            // client's physics is driven. Never teleport a participant through obstacles.
            Vector3 velocity=sync.PeerVelocity(captor);
            float dt=Mathf.Clamp(Time.fixedDeltaTime,.005f,.05f);
            Vector3 correction=diff.normalized*TractorRules.ClosingSpeed(diff.magnitude,velocity.magnitude);
            var goal=Vector3.ClampMagnitude(velocity+correction,TractorRules.FollowSpeed);
            // Velocity servo in world space, independent of saucer roll or heading.
            // Limit the closing velocity at pickup and never move the body by teleport.
            var next=Vector3.MoveTowards(local.velocity,goal,dt*TractorRules.Acceleration(local.velocity.magnitude,velocity.magnitude));
            local.AddForce(next-local.velocity-(local.useGravity?Physics.gravity*dt:Vector3.zero),ForceMode.VelocityChange);
            local.angularVelocity*=Mathf.Exp(-dt*5f);
        }
        public string Guide=>Captured?$"TRACTOR CAPTURE • {ReleaseLabel} release":beam?selected==0?"TRACTOR ACTIVE • no target":"TRACTOR ACTIVE • target "+(selected&0xffff).ToString("X4"):"TRACTOR STANDBY";
        public void Dispose(){Escape();flight=null;}
    }
}
