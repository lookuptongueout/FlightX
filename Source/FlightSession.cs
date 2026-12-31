using System;
using UnityEngine;

namespace DriftFlight.CarX
{
    internal sealed class FlightSession
    {
        readonly CarXBinding link;
        readonly Rigidbody body;
        readonly OriginalGearAsset gear=new OriginalGearAsset();
        readonly Vector3[] wheelCenters=new Vector3[3];
        readonly float[] wheelRadii=new float[3];
        float travel,lastPitch=-1f,lastRoll=-1f;
        readonly Vector3 originalPos, originalVelocity, originalAngularVelocity;
        readonly Quaternion originalRot;
        readonly bool originalKinematic, originalGravity, originalCollision;
        readonly float originalDrag, originalAngularDrag, originalMaxAngularVelocity;
        readonly RigidbodyConstraints originalConstraints;
        readonly RigidbodyInterpolation originalInterpolation;
        readonly CollisionDetectionMode originalDetection;
        bool disposed, suspensionAttempted;
        float gearProgress=1f, airBlend;
        Vector3 resetPos;
        float pitchCommand, rollCommand, yawCommand, lastImpact=-100;
        float originalGroundOffset;
        bool originalGroundKnown;
        ImpactRelay impactRelay;
        readonly FlightPresentation presentation;
        public bool CollisionDamage=true;
        public float Health=1f;
        public bool Crashed => Health<=0;
        public bool Vapor => !Profile.Hover&&!Grounded&&Speed>Mathf.Max(110f,Profile.Lift*1.1f)&&Mathf.Abs(LoadFactor)>1.65f;
        public int ResetGeneration{get;private set;}
        public int Damage;
        public int Lights=7;
        readonly float[] wounds=new float[5];
        public void ApplyCombatDamage(float damage,Vector3 direction,bool missile,Vector3 point){
            if(!body||disposed||Crashed)return;
            var b=link.VisualBounds;
            var p=body.transform.InverseTransformPoint(point)-b.center;
            int region=DamageRules.Zone(p.x/b.extents.x,p.z/b.extents.z,Profile.Rotor,Profile.Ufo);
            wounds[region]+=damage;
            Damage|=16;
            if(missile||wounds[region]>=.12f)Damage|=1<<region;
            if(disposed||Crashed)return;
            Health=ArcadeRules.Integrity(Health,damage);
            if(body&&direction.sqrMagnitude>.1f){
                body.AddForce(direction.normalized*(missile?9f:1.05f),ForceMode.VelocityChange);
                if(missile)body.AddTorque(Vector3.Cross(direction,body.transform.up)*.65f,ForceMode.VelocityChange);
            }
            if(Crashed){Collective=rotorLever=0;Engine.Fail();ParkingBrake=true;}
        }
        public bool Paused => link.Paused;
        public bool FreeCamera=>link.FreeCamera||link.Spectator.Watching;
        public bool PlayerList=>link.Spectator.PlayerList;
        public void RefreshSpectator(Component target)=>link.Spectator.Refresh(Online,link.Car as Component,target);
        public string View => presentation.View;
        public void CycleView(){presentation.CycleView();}
        public void CenterView(){presentation.Recenter();}
        public void SetLook(float x,float y,bool held=false){presentation.LookX=x;presentation.LookY=y;presentation.Freelook=held;}
        public void SetMouseLook(float x,float y,float zoom,bool held){presentation.Freelook|=held;presentation.Orbit(x,y,zoom); }
        public bool ShowHelp=true;
        public void EndRender()=>presentation.EndRender();
        public void ConfigureCockpit(bool clear,float fov,float mouseLook=2f,float padLook=2f,float speedFov=12){presentation.SpeedFov=speedFov;presentation.ClearCockpit=clear;presentation.CockpitFov=fov;presentation.MouseLookSensitivity=mouseLook;presentation.PadLookSensitivity=padLook;}
        public bool Airbrake {get;private set;}
        public bool Pushing {get;private set;}
        public string PresentationStatus => presentation.PilotStatus+" | "+presentation.Status;
        public float Collective{get;private set;}
        float rotorLever,holdAltitude;
        public float PowerCommand=>Profile.Hover?Collective:Engine.Throttle;
        public float Lever=>Profile.Hover?Mathf.Clamp01(rotorLever):Engine.Throttle;
        public void ToggleEngine(){
            if(Crashed)return;
            if(Warp)EndWarp();
            Engine.Toggle();Collective=rotorLever=0;HoverHold=SaucerHold=false;Warp=false;
        }
        public readonly EngineSpool Engine = new EngineSpool();
        public bool ParkingBrake=true, GearDown=true, Grounded=true, Burner;
        Vector3 lastVelocity;
        bool sampled;
        public float NormalG{get;private set;}=1;
        public float EdgeDim{get;private set;}
        void SampleLoad(float dt){
            Vector3 current=body.velocity,up=body.rotation*Vector3.up;
            var gravity=Physics.gravity;
            float projected=Vector3.Dot(current-lastVelocity,up);
            float g=FlightTuning.NormalG(sampled?projected:0,Vector3.Dot(gravity,up),gravity.magnitude,dt);
            NormalG=sampled?FlightTuning.SmoothG(NormalG,g,dt):g;
            sampled=true;lastVelocity=current;
        }
        public float Altitude=-1f, AngleOfAttack, LoadFactor;
        public float Speed { get { return body ? body.velocity.magnitude * 3.6f : 0f; } }
        public bool Valid { get { return !disposed && link.StillValid(); } }
        public bool Online=>link.Scope.Online;
        public string MirrorStatus=>link.MirrorStatus;
        public bool NativeMirrorActive=>link.NativeMirrorActive;
        public int NativeId=>link.NativeId;
        public AircraftProfile Profile=>link.Profile;public int AircraftId=>link.AircraftId;
        public Rigidbody FlightBody=>body;
        public float GearProgress=>gearProgress;
        public bool Warp{get;private set;}
        public bool SaucerHold;
        public bool SightZoom{set=>presentation.SightZoom=value;}
        public bool HoverHold{get;private set;}
        public bool BeingCarried;
        public bool HasBombBay=>Profile.Bomber&&link.FleetVisual!=null&&link.FleetVisual.HasBay;
        public bool BayOpen=>HasBombBay&&link.FleetVisual.BayProgress>.98f;
        public bool BayCommand=>HasBombBay&&link.FleetVisual.BayCommand;
        public void ToggleBay(){if(HasBombBay&&!Crashed)link.FleetVisual.BayCommand=!link.FleetVisual.BayCommand;}
        
        public float PitchCommand=>pitchCommand;
        public float RollCommand=>rollCommand;
        public float YawCommand=>yawCommand;
        public void IgnoreNativeCars(FlightSync sync){link.DriverSync=sync;link.IgnoreNativeCars();}

        public FlightSession(CarXBinding binding)
        {
            link=binding; body=binding.Body; presentation=new FlightPresentation(binding);
            originalPos=body.position; originalRot=body.rotation;
            originalVelocity=body.velocity; originalAngularVelocity=body.angularVelocity;
            originalKinematic=body.isKinematic; originalGravity=body.useGravity;
            originalCollision=body.detectCollisions;
            originalDrag=body.drag; originalAngularDrag=body.angularDrag;
            originalMaxAngularVelocity=body.maxAngularVelocity;
            originalConstraints=body.constraints; originalInterpolation=body.interpolation;
            originalDetection=body.collisionDetectionMode;
        }

        public FlightSession PrepareSwap(AircraftAsset assets,int id){
            if(Grounded&&Speed>5.4f)throw new InvalidOperationException("Stop taxiing or take off first.");
            var start=Grounded?body.position:resetPos;
            var facing=(Grounded?body.rotation:originalRot)*Vector3.forward;
            var heading=Quaternion.LookRotation(Vector3.ProjectOnPlane(facing,Vector3.up),Vector3.up);
            var replacement=link.Replacement(assets,id,start,heading,!Grounded);
            try{
                var next=new FlightSession(replacement){CollisionDamage=CollisionDamage,Lights=Lights};
                next.outgoingBody=body;
                next.Prepare();
                next.outgoingBody=null;
                next.Engine.CopyFrom(Engine);
                if(!Grounded){
                    next.body.position=body.position;next.body.rotation=body.rotation;
                    next.body.velocity=body.velocity;next.body.angularVelocity=body.angularVelocity;
                    next.Grounded=false;next.ParkingBrake=false;next.airBlend=1;
                    next.GearDown=next.Profile.FixedGear||GearDown;
                    next.gearProgress=next.Profile.FixedGear?1:gearProgress;
                    next.gear.Update(next.gearProgress);
                }
                return next;
            }catch{replacement.DestroyAircraft();throw;}
        }
        public void Start(){Prepare();Activate();}
        void Prepare()
        {
            var scale=body.transform.lossyScale;
            if(Mathf.Abs(scale.x-1)>0.05f || Mathf.Abs(scale.y-1)>0.05f || Mathf.Abs(scale.z-1)>0.05f)
                throw new InvalidOperationException("Rigidbody scale is not approximately 1. Send the scan report.");
            if(Vector3.Dot(body.transform.up,Vector3.up)<0.94f)
                throw new InvalidOperationException("Park upright on reasonably flat ground.");
            float initialGround;
            originalGroundKnown=TryGroundHeight(originalPos+Vector3.up*3f,12f,out initialGround);
            originalGroundOffset=originalPos.y-initialGround;
            body.isKinematic=false;body.detectCollisions=true;body.useGravity=true;
            body.constraints=RigidbodyConstraints.None;
            body.drag=0f;body.angularDrag=0.08f;body.maxAngularVelocity=4f;
            body.interpolation=RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
            body.velocity=Vector3.zero;body.angularVelocity=Vector3.zero;
            BuildGear();
            // Position virtual suspension near its static ride height on existing pavement.
            float correction=0f;
            for(int i=0;i<3;i++)
            {
                Vector3 p=body.transform.TransformPoint(wheelCenters[i]);
                float h;
                if(!TryGroundHeight(p+Vector3.up*4f,12f,out h))
                    throw new InvalidOperationException("No pavement below the aircraft gear. Test on a flat straightaway.");
                correction=Mathf.Max(correction,h+wheelRadii[i]-p.y);
            }
            if(correction>4f)throw new InvalidOperationException("Gear placement required too large a correction. Send the scan report.");
            if(correction>0f)body.position+=Vector3.up*(correction+.03f);
            Physics.SyncTransforms();
            resetPos=body.position;
        }
        public void Activate(){
            suspensionAttempted=true;
            link.SuspendNative();
            Physics.SyncTransforms();
            impactRelay=body.gameObject.AddComponent<ImpactRelay>();
            impactRelay.Impact=OnImpact;
            presentation.Start(); if(Online){link.IgnoreNativeCars();link.StartMirror();}
        }

        readonly BarrierFilter barriers=new BarrierFilter();
        public void PlayerImpact(float speed){
            if(!CollisionDamage||disposed||Crashed||Paused||BeingCarried||Time.time-lastImpact<.2f)return;
            float damage=FlightTuning.ImpactDamage(speed,false);
            if(damage<=0)return;
            lastImpact=Time.time;Health=Mathf.Max(0,Health-damage);
            if(Crashed){Collective=rotorLever=0;Engine.Fail();ParkingBrake=true;}
        }
        void OnImpact(Collision hit)
        {
            if(!CollisionDamage || disposed || Crashed || (Online&&link.NativeCollider(hit.collider)) || BarrierFilter.IgnoreForFlight(hit.collider) || hit.contactCount==0)return;
            float normalSpeed=0;
            bool belly=false;
            foreach(var c in hit.contacts)
            {
                normalSpeed=Mathf.Max(normalSpeed,Mathf.Abs(Vector3.Dot(hit.relativeVelocity,c.normal)));
                belly|=!GearAnimation.LockedDown(gearProgress) && c.normal.y>.50f;
            }
            bool scenery=!hit.rigidbody||hit.rigidbody.isKinematic;
            float damage=scenery?FlightTuning.SceneryDamage(normalSpeed,belly):FlightTuning.ImpactDamage(normalSpeed,belly);
            // An earlier scrape must not swallow a fatal head-on impact.
            if(Time.time-lastImpact<.20f&&(!scenery||damage<1f))return;
            if(damage<=0)return;
            if(!hit.rigidbody&&hit.collider&&!hit.collider.GetComponentInChildren<Renderer>(true)&&Time.time-lastImpact>1)
                Debug.Log("[FlightX] Static collision "+hit.collider.name+" layer "+hit.collider.gameObject.layer+" size "+hit.collider.bounds.size+" at "+hit.GetContact(0).point);
            lastImpact=Time.time;
            Health=Mathf.Max(0,Health-damage);
            if(Crashed){Collective=rotorLever=0;Engine.Fail();ParkingBrake=true;}
        }

        public void Reset()
        {
            if(disposed || !body || Paused)return;
            body.isKinematic=false;body.detectCollisions=true;ResetGeneration++;NormalG=1;EdgeDim=0;sampled=false;Health=1f;Damage=0;Array.Clear(wounds,0,wounds.Length);lastImpact=Time.time;gearProgress=1f;GearDown=true;
            ParkingBrake=true;Grounded=true;airBlend=0;Collective=rotorLever=0;HoverHold=SaucerHold=false;Engine.CutThrottle();Warp=false;BeingCarried=false; if(link.FleetVisual!=null)link.FleetVisual.BayCommand=false;
            if(Engine.Mode!=EngineSpool.State.Ready){Engine.Fail();}
            body.velocity=Vector3.zero;body.angularVelocity=Vector3.zero;
            body.position=resetPos;body.rotation=originalRot;
            pitchCommand=rollCommand=yawCommand=0;
            Physics.SyncTransforms();
            gear.Update(1f);link.RefreshMirror();presentation.ResetVapor();presentation.ShowAircraft(true);presentation.Recenter();
        }

        void BuildGear()
        {
            gear.Build(link);
            travel=Mathf.Clamp(.42f*(link.VisualBounds.size.z/15.72922f),.16f,.75f);
            for(int i=0;i<3;i++)
            {
                wheelCenters[i]=gear.Wheel(i);
                wheelRadii[i]=gear.Radius(i);
            }
        }

        // The online menu can pause CarX input while Unity keeps simulating
        // gravity. Virtual wheels and skids still need support every physics tick.
        public void StepPaused(){
            if(disposed||!body||body.isKinematic||Crashed||BeingCarried)return;
            sampled=false;
            if(Online)barriers.Check(body,link);
            Grounded=GearStep(0f,ParkingBrake);
        }

        // Ray-contact tricycle landing gear: separate from CarX's native simulation.
        // Intentionally needs only the installed PhysicsModule, not VehiclesModule.
        bool GearStep(float steering,bool braking)
        {
            if(!GearAnimation.LockedDown(gearProgress)){if(Profile.Rotor)HoldHeading(false);return false;}
            bool any=false;
            Vector3 up=body.transform.up;
            
            bool rotor=Profile.Rotor;
            bool poweredDisc=Profile.Ufo&&Engine.Ready&&!ParkingBrake;
            float kph=Speed;
            float steerAngle=Mathf.Clamp(steering,-1f,1f)*Mathf.Lerp(34f,4f,Mathf.InverseLerp(10f,80f,kph));
            for(int i=0;i<3;i++)
            {
                float sprung=body.mass*(Profile.Id==0?1f/3f:SupportLoad.Fraction(body.centerOfMass.z,wheelCenters[0].z,wheelCenters[1].z,i));
                Vector3 origin=body.transform.TransformPoint(wheelCenters[i])+up*travel*.5f;
                float steer=!rotor&&i==0?steerAngle:0;
                Quaternion wheelRot=Quaternion.AngleAxis(steer,up)*body.rotation;
                bool hitFound=false; RaycastHit chosen=new RaycastHit();
                float max=wheelRadii[i]+travel;
                foreach(var h in Physics.RaycastAll(origin,-up,max,~0,QueryTriggerInteraction.Ignore))
                {
                    if(!h.collider || BarrierFilter.IgnoreForFlight(h.collider) || h.rigidbody==body || h.transform.IsChildOf(body.transform) || link.DonorHit(h) || (Online&&(h.rigidbody||link.NativeCollider(h.collider))))continue;
                    if(Vector3.Dot(h.normal,up)<.45f)continue;
                    if(!hitFound || h.distance<chosen.distance){chosen=h;hitFound=true;}
                }
                if(!hitFound)continue;
                any=true;
                float extension=Mathf.Clamp(chosen.distance-wheelRadii[i],0f,travel);
                Vector3 contact=chosen.point;
                Vector3 v=body.GetPointVelocity(contact);
                float load=SupportLoad.Force(body.mass,sprung,Physics.gravity.magnitude,travel,extension,Vector3.Dot(v,chosen.normal));
                // A powered saucer has no wheelbase. Route support through the centre
                // so the virtual struts cannot fight pitch, roll or yaw.
                if(poweredDisc){
                    body.AddForce(chosen.normal*load,ForceMode.Force);
                    if(braking)body.AddForce(Vector3.ClampMagnitude(-Vector3.ProjectOnPlane(body.velocity,chosen.normal)*sprung*8f,load),ForceMode.Force);
                    continue;
                }
                body.AddForceAtPosition(chosen.normal*load,contact,ForceMode.Force);
                Vector3 fwd=Vector3.ProjectOnPlane(wheelRot*Vector3.forward,chosen.normal).normalized;
                Vector3 side=Vector3.Cross(chosen.normal,fwd).normalized;
                float along=Vector3.Dot(v,fwd), across=Vector3.Dot(v,side);
                float longForce=-along*sprung*(braking?14f:.10f);
                float sideForce=-across*sprung*8f;
                Vector3 grip=Vector3.ClampMagnitude(fwd*longForce+side*sideForce,load*(braking?1.05f:.92f));
                // Let the struts carry weight at their contact points. Applying
                // skid friction through the centre avoids tripping over a skid.
                if(rotor)body.AddForce(grip,ForceMode.Force);
                else body.AddForceAtPosition(grip,contact,ForceMode.Force);
            }
            if(rotor&&any){
                float support=FlightTuning.RotorSupport(any,Vector3.ProjectOnPlane(body.linearVelocity,Vector3.up).magnitude,up.y);
                if(support>0f){
                    // Correct pitch and roll only. Preserve yaw and collective.
                    var error=body.transform.InverseTransformDirection(Vector3.Cross(up,Vector3.up));
                    var rate=body.transform.InverseTransformDirection(body.angularVelocity);
                    body.AddRelativeTorque(new Vector3(FlightTuning.RotorRighting(error.x,rate.x,support,Time.time-lastPitch),0,
                        FlightTuning.RotorRighting(error.z,rate.z,support,Time.time-lastRoll)),ForceMode.Acceleration);
                }
            }
            if(rotor)HoldHeading(any);
            return any;
        }
        void HoldHeading(bool contact){
            // Lock only the parked yaw axis. Leave both suspension axes free,
            // and release before the first powered, unparked control step.
            bool hold=FlightTuning.HoldRotorHeading(contact,Engine.Ready,ParkingBrake,body.linearVelocity.magnitude);
            var flag=RigidbodyConstraints.FreezeRotationY;
            bool frozen=(body.constraints&flag)!=0;
            if(hold==frozen)return;
            if(hold){
                body.angularVelocity=Vector3.ProjectOnPlane(body.angularVelocity,Vector3.up);
                body.constraints|=flag;
            }else body.constraints&=~flag;
        }

        Rigidbody outgoingBody;
        bool TryGroundHeight(Vector3 origin,float distance,out float height)
        {
            height=0f;float best=distance;bool found=false;
            foreach(var hit in Physics.RaycastAll(origin,Vector3.down,distance,~0,QueryTriggerInteraction.Ignore))
            {
                if(!hit.collider || BarrierFilter.IgnoreForFlight(hit.collider) || hit.rigidbody==body || (outgoingBody&&hit.rigidbody==outgoingBody) || hit.transform.IsChildOf(body.transform) || link.DonorHit(hit) || (Online&&link.NativeCollider(hit.collider)))continue;
                if(hit.distance<best){best=hit.distance;height=hit.point.y;found=true;}
            }
            return found;
        }

        public void ToggleParking()
        {
            if(Grounded || ParkingBrake)ParkingBrake=!ParkingBrake;
        }
        public string ToggleGear()
        {
            if(Profile.FixedGear)return "This aircraft has fixed landing gear.";
            if(GearDown && (Grounded || (Altitude>=0 && Altitude<3.4f && Speed<85f)))
                return "Gear locked down near the ground.";
            GearDown=!GearDown;
            return GearDown?"Gear extending":"Gear retracting";
        }

        void EndWarp(){
            // Remove the burst once, on all axes. Ordinary flight retains its own drag.
            if(body)body.velocity*=TractorRules.ExitFactor(body.velocity.magnitude);
            sampled=false;Warp=false;
        }
        void StepLift(float dt,float pitch,float roll,float yaw,float input,bool brake,bool boost){
            bool disc=Profile.Ufo, powered=Engine.Ready&&!ParkingBrake;
            bool wasHolding=HoverHold,wasWarping=Warp;
            HoverHold=powered&&(disc?SaucerHold&&!boost:boost);
            if(HoverHold&&!wasHolding)holdAltitude=body.position.y;
            Warp=powered&&disc&&boost&&!brake;
            if(wasWarping&&!Warp)EndWarp();
            AngleOfAttack=0;LoadFactor=0;
            if(!powered){Collective=rotorLever=0;return;}
            var t=body.transform;
            var v=body.velocity;
            var planar=Vector3.ProjectOnPlane(v,Vector3.up);
            var mast=t.up;
            float speed=planar.magnitude;
            float cyclic=Mathf.Clamp01(Mathf.Max(Mathf.Abs(pitch),Mathf.Abs(roll)));
            Collective=input;
            float forwardSpeed=Vector3.Dot(t.forward,v);
            if(HoverHold){
                // Autohover changes blade pitch independently of the pilot's signed command.
                holdAltitude=FlightTuning.HoldTarget(holdAltitude,body.position.y,input,dt,Grounded);
                rotorLever=FlightTuning.HoldLever(disc,holdAltitude-body.position.y,v.y,mast.y,Profile.Thrust,forwardSpeed,Engine.Rpm);
            }else rotorLever=input;
            var cmd=new Vector3(-FlightTuning.Cyclic(disc,false,pitch,Profile.Turn,Speed),0,
                -FlightTuning.Cyclic(disc,true,roll,Profile.Turn,Speed))*Mathf.Deg2Rad;
            var rate=t.TransformDirection(cmd);
            if(HoverHold||(disc&&!Warp)){
                // Let the pilot steer while holding height. Level gently on release.
                var normal=Vector3.up;
                var error=Quaternion.FromToRotation(mast,normal);
                error.ToAngleAxis(out float degrees,out Vector3 axis);
                float assist=(HoverHold?2.5f:.53f)*(1-cyclic);
                var level=Vector3.ClampMagnitude(axis*Mathf.DeltaAngle(0,degrees)*Mathf.Deg2Rad*assist,1.28f);
                rate+=level;
            }
            rate+=mast*FlightTuning.MastYaw(disc,yaw,Profile.Turn);
            float response=disc?4.3f:3.15f*Mathf.Sqrt(Profile.Turn);
            body.AddTorque(Vector3.ClampMagnitude((rate-body.angularVelocity)*response,disc?5.3f:3.65f*Profile.Turn),ForceMode.Acceleration);
            if((Damage&8)!=0&&Profile.Rotor)body.AddRelativeTorque(Vector3.up*4,ForceMode.Acceleration);
            if(Warp){
                // Physics attitude, independent of freelook, collective and lateral drift.
                var nose=body.rotation*Vector3.forward;
                var speedAlongNose=TractorRules.NoseSpeed(Vector3.Dot(v,nose),nose.y,body.position.y-resetPos.y,dt);
                body.AddForce((nose*speedAlongNose-v)/Mathf.Max(.001f,dt)-Physics.gravity,ForceMode.Acceleration);
                return;
            }
            float gravity=Physics.gravity.magnitude;
            float weight=disc?.48f:1;
            float lift=FlightTuning.LiftRatio(disc,rotorLever,Profile.Thrust,forwardSpeed);
            lift*=Mathf.Clamp01(Engine.Rpm*Engine.Rpm)*((Damage&1)!=0?.54f:1);
            var force=mast*(lift*gravity*weight);
            if(disc){
                force-=Physics.gravity*(1-weight);
                force+=Vector3.ProjectOnPlane(mast,Vector3.up)*(lift*7.6f);
            }
            float drag=FlightTuning.RotorDrag(disc,Mathf.Min(96,speed),disc?92:Profile.Dry/3.6f);
            // Shorten the saucer's coast time constant by 25 percent.
            float damping=disc?1f/.75f:1;
            force-=planar*drag*damping;
            force-=Vector3.up*FlightTuning.VerticalDrag(disc,v.y);
            body.AddForce(force,ForceMode.Acceleration);
            LoadFactor=Vector3.Dot(force,mast)/Mathf.Max(.01f,gravity);
        }

        public void Step(float dt,float pitch,float roll,float yaw,float throttle,bool brake,bool afterburner,bool pushback,float sensitivity=1f)
        {
            if(disposed || !body || Paused)return;
            if(Crashed){Warp=false;BeingCarried=false;Burner=false;pitchCommand=rollCommand=yawCommand=0;body.velocity=Vector3.zero;body.angularVelocity=Vector3.zero;return;}
            barriers.Check(body,Online?link:null);
            SampleLoad(dt);
            EdgeDim=Grounded||BeingCarried||Warp?0:FlightTuning.VisionStep(EdgeDim,NormalG,dt);
            pitchCommand=pitch; rollCommand=roll; yawCommand=yaw;
            if(Profile.Hover){
                // A governor holds rotor RPM independently of the lever.
                Engine.AdjustThrottle(1-Engine.Throttle);
            }else Engine.AdjustThrottle(throttle*.54f*dt);
            Engine.Step(dt);
            if(BeingCarried){if(Profile.Rotor)HoldHeading(false);HoverHold=false;Collective=rotorLever=0;Warp=false;Burner=false;Grounded=false;Airbrake=false;Pushing=false;return;}
            Burner=Profile.Burner && Engine.Ready && afterburner && Engine.Throttle>.88f && Engine.Power>.75f;
            if(Online&&link.NativeContact(out var normal,out float contactSpeed))PlayerImpact(contactSpeed);
            if(Crashed)return;
            gearProgress=Mathf.MoveTowards(gearProgress,GearDown?1f:0f,dt/GearAnimation.Duration);
            if(Profile.Rotor){
                if(Mathf.Abs(pitch)>.001f)lastPitch=Time.time;
                if(Mathf.Abs(roll)>.001f)lastRoll=Time.time;
            }
            Grounded=GearStep(roll+yaw,ParkingBrake||brake);
            Airbrake=!Profile.Hover&&brake&&!Grounded;
            Pushing=!Profile.Hover&&pushback&&Grounded&&!ParkingBrake&&Speed<12f&&Engine.Throttle<.05f;
            if(Pushing)body.AddForce(-body.transform.forward*1.8f,ForceMode.Acceleration);
            airBlend=Mathf.MoveTowards(airBlend,Grounded?0f:1f,dt/.76f);
            if(Profile.Hover){
                StepLift(dt,pitch,roll,yaw,throttle,brake,afterburner);
                float h0;Altitude=TryGroundHeight(body.worldCenterOfMass,5000f,out h0)?body.worldCenterOfMass.y-h0:-1f;
                return;
            }
            float v=body.velocity.magnitude;
            float kph=v*3.6f;

            Vector3 forward=body.transform.forward, up=body.transform.up;
            Vector3 local=body.transform.InverseTransformDirection(body.velocity);
            float forwardSpeed=Mathf.Max(0f,local.z);
            AngleOfAttack=v>1f?FlightTuning.FlowAngle(-local.y,local.z):0f;
            float slip=v>1f?FlightTuning.FlowAngle(local.x,local.z):0f;
            float governor=Profile.Governor(kph,Burner);
            float thrust=Engine.Ready&&!Pushing?.38f+9.25f*Engine.Power*Engine.Power:0f;
            if(Burner)thrust+=10.25f;
            thrust*=Profile.Thrust*((Damage&1)!=0?.52f:1);
            body.AddForce(forward*thrust*governor,ForceMode.Acceleration);

            // Game-balanced lift (100 km/h reference), trim, stall, drag and rate-based fly-by-wire.
            float q=Mathf.Pow(forwardSpeed/(Profile.Lift/3.6f),2f);
            float bank=up.y>.2f?Mathf.Clamp(1f/Mathf.Max(.55f,up.y),1f,1.65f):1f;
            float trim=Mathf.Lerp(.95f,Mathf.Min(1.25f,bank/Mathf.Max(q,.1f)),airBlend);
            float stall=Mathf.Lerp(1f,.22f,Mathf.InverseLerp(18f,42f,Mathf.Abs(AngleOfAttack)))*Mathf.Lerp(1f,FlightTuning.LowSpeedLift(forwardSpeed*3.6f),airBlend);
            float effectiveAoA=Mathf.Clamp(AngleOfAttack,-36f,36f);
            bool fighter=Profile.Armed&&Profile.Burner&&Profile.Propulsion=="jet";
            float liftLimit=Mathf.Lerp(3.6f,fighter?8.65f:6.15f,Mathf.InverseLerp(125f,245f,kph));
            LoadFactor=Mathf.Clamp(q*Mathf.Clamp(trim+.075f*effectiveAoA,-1.1f,2.3f)*stall,-2.4f,liftLimit);
            if(v>.5f)
            {
                Vector3 liftDir=Vector3.ProjectOnPlane(up,body.velocity.normalized).normalized;
                LoadFactor*=FlightTuning.WingLift(Damage);
                body.AddForce(liftDir*Physics.gravity.magnitude*LoadFactor,ForceMode.Acceleration);
                float drag=FlightTuning.CruiseDrag(v)+.08f*LoadFactor*LoadFactor+GearAnimation.Extension(gearProgress)*v*.013f+Mathf.Abs(slip)*v*.0009f;
                if((Damage&6)!=0)drag+=Mathf.Min(14f,v*v*.0006f)*airBlend;
                if(Grounded)drag+=.25f;
                if(Airbrake)drag+=Mathf.Min(8f,.0045f*v*v);
                body.AddForce(-body.velocity.normalized*drag,ForceMode.Acceleration);
                body.AddForce(-body.transform.right*Mathf.Clamp(local.x*Mathf.Lerp(.4f,3f,airBlend),-30f,30f),ForceMode.Acceleration);
                // Crossflow drag is aerodynamic, not a velocity snap. Reverse flow
                // retains momentum but loses energy and can be flown out of.
                float fast=Mathf.InverseLerp(70f,155f,kph)*airBlend;
                float cross=Mathf.Clamp(local.y*1.15f,-22f,22f);
                body.AddForce(-up*cross*fast,ForceMode.Acceleration);
                if(local.z<0)body.AddForce(forward*Mathf.Min(23f,-local.z*1.4f)*airBlend,ForceMode.Acceleration);
            }
            float authority=FlightTuning.AirAuthority(kph);
            float pitchRate=FlightTuning.PitchRate(kph,sensitivity)*Profile.Turn*1.24f;
            if(fighter)pitchRate=Mathf.Lerp(pitchRate,FlightTuning.FighterRate(kph,sensitivity)*Mathf.Lerp(1,Profile.Turn,.35f),Mathf.InverseLerp(130,230,kph));
            float stability=Mathf.InverseLerp(65f,145f,kph);
            float airPitch=Mathf.Abs(pitch)>.01f?
                pitch*pitchRate*FlightTuning.DepartureLimiter(AngleOfAttack,pitch,kph)
                -Mathf.Clamp(AngleOfAttack*1.25f,-pitchRate,pitchRate)*stability*(fighter?.37f:.67f):
                Mathf.Clamp(-AngleOfAttack*1.8f,-pitchRate,pitchRate);
            // When pointing backward, prefer the shortest correction toward the
            // actual airflow direction, rather than applying independent 180° errors.
            if(local.z<0&&v>12f){
                Vector3 recover=Vector3.Cross(Vector3.forward,local.normalized);
                if(recover.sqrMagnitude<.001f)recover=Vector3.left;
                airPitch=Mathf.Clamp(-recover.normalized.x*pitchRate,-pitchRate,pitchRate);
            }
            airPitch=Mathf.Clamp(airPitch,-pitchRate,pitchRate);
            float groundPitch=pitch*27f*Mathf.InverseLerp(.42f*Profile.Lift,.78f*Profile.Lift,kph)*(Profile.Id==0?Profile.Turn:Mathf.Max(.78f,Profile.Turn));
            float tp=Mathf.Lerp(groundPitch,airPitch*authority,airBlend);
            float tr=roll*FlightTuning.RollRate(kph,sensitivity)*1.33f*authority*airBlend*Profile.Turn;
            float yawRate=FlightTuning.YawRate(kph,sensitivity)*Profile.Turn;
            float ty=(yaw*yawRate*FlightTuning.DepartureLimiter(slip,-yaw,kph)+Mathf.Clamp(slip*.90f,-yawRate,yawRate))*authority*airBlend;
            if(local.z<0&&v>12f){var recover=Vector3.Cross(Vector3.forward,local.normalized);ty=recover.sqrMagnitude>.001f?recover.normalized.y*yawRate*airBlend:0;}
            ty=Mathf.Clamp(ty,-yawRate,yawRate);
            if((Damage&8)!=0){tp*=.37f;ty*=.36f;}
            if((Damage&6)!=0){
                tr=FlightTuning.WingRoll(Damage,tr,airBlend);
                tp*=Mathf.Lerp(1f,(Damage&6)==6?.17f:.52f,airBlend);
                ty*=Mathf.Lerp(1f,.63f,airBlend);
            }
            Vector3 target=new Vector3(-tp,ty,-tr)*Mathf.Deg2Rad;
            Vector3 current=body.transform.InverseTransformDirection(body.angularVelocity);
            Vector3 correction=(target-current)*Mathf.Lerp(3.8f,7.1f,airBlend)*FlightTuning.ResponseGain(sensitivity);
            correction.y*=airBlend;correction.z*=airBlend;
            if(Profile.Id!=0&&Grounded&&kph<Profile.Lift*.65f){
                // Small angular damping and level correction, not frozen orientation.
                var localUp=body.transform.InverseTransformDirection(Vector3.up);
                correction.x+=Mathf.Clamp((localUp.z-Mathf.Sin((link.FleetGeometry?.GroundPitch??0)*Mathf.Deg2Rad))*5f,-2f,2f)*(1-airBlend);
                correction.z+=Mathf.Clamp(-localUp.x*5f-current.z*2f,-3f,3f)*(1-airBlend);
            }
            body.AddRelativeTorque(Vector3.ClampMagnitude(correction,Mathf.Min(17f,13f*FlightTuning.ResponseGain(sensitivity))),ForceMode.Acceleration);

            float h;Altitude=TryGroundHeight(body.worldCenterOfMass,1000f,out h)?body.worldCenterOfMass.y-h:-1f;
        }

        public void HideCrash(){
            presentation.ShowAircraft(false);
            if(body){body.velocity=Vector3.zero;body.angularVelocity=Vector3.zero;body.isKinematic=true;body.detectCollisions=false;}
        }
        public void UpdateVisuals(MousePilot mouse)
        {
            if(disposed || !body)return;
            link.RefreshMirror();
            gear.Update(gearProgress);
            presentation.Mouse=mouse;presentation.GroundClearance=Altitude;
            presentation.Systems(Damage,Lights,Warp);
            presentation.Update(Engine,Speed,Burner,pitchCommand,rollCommand,yawCommand,Paused,Vapor,gearProgress,Airbrake,Lever);
        }

        public void Restore(Action<string> warning,bool keepParkedPosition=false)
        {
            if(disposed)return;disposed=true;
            barriers.Dispose();
            // Disable/destroy only our temporary objects, then restore original state.
            try { presentation.Restore(); } catch(Exception e) { warning("Presentation restore: "+e.Message); }
            if(impactRelay){impactRelay.Impact=null;UnityEngine.Object.Destroy(impactRelay);}
            try { gear.Restore(); } catch(Exception e) { warning("Gear restore: "+e.Message); }
            if(!suspensionAttempted){link.DestroyAircraft();return;}
            if(body)
            {
                try
                {
                    Vector3 restorePos=originalPos;Quaternion restoreRot=originalRot;
                    if(keepParkedPosition&&originalGroundKnown&&!Crashed&&Grounded&&Speed<5.4f&&body.transform.up.y>.94f)
                    {
                        float ground;
                        if(TryGroundHeight(body.position+Vector3.up*3f,12f,out ground)){
                            restorePos=new Vector3(body.position.x,ground+originalGroundOffset,body.position.z);
                            restoreRot=Quaternion.LookRotation(Vector3.ProjectOnPlane(body.transform.forward,Vector3.up).normalized,Vector3.up);
                        }
                    }
                    body.isKinematic=true;
                    body.position=restorePos;body.rotation=restoreRot;
                    body.constraints=originalConstraints;
                    body.useGravity=originalGravity;body.detectCollisions=originalCollision;
                    body.drag=originalDrag;body.angularDrag=originalAngularDrag;
                    body.maxAngularVelocity=originalMaxAngularVelocity;
                    body.interpolation=originalInterpolation;
                    body.isKinematic=originalKinematic;body.collisionDetectionMode=originalDetection;
                    if(!originalKinematic){body.velocity=originalVelocity;body.angularVelocity=originalAngularVelocity;}
                    Physics.SyncTransforms();
                }
                catch(Exception e){warning("Rigidbody restore: "+e.Message);}
            }
            link.RestoreNative(warning);
        }
    }
}
