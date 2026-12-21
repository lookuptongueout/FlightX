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
        float travel;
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
        public float Health=1f;
        public bool Crashed => Health<=0;
        public bool Vapor => !Grounded&&Speed>Mathf.Max(110f,Profile.Lift*1.1f)&&Mathf.Abs(LoadFactor)>1.65f;
        public int ResetGeneration{get;private set;}
        public void ApplyCombatDamage(float damage,Vector3 direction,bool missile){
            if(disposed||Crashed)return;
            Health=ArcadeRules.Integrity(Health,damage);
            if(body&&direction.sqrMagnitude>.1f){
                body.AddForce(direction.normalized*(missile?9f:1.05f),ForceMode.VelocityChange);
                if(missile)body.AddTorque(Vector3.Cross(direction,body.transform.up)*.65f,ForceMode.VelocityChange);
            }
            if(Crashed){Engine.Fail();ParkingBrake=true;}
        }
        public bool Paused => link.Paused;
        public string View => presentation.View;
        public void CycleView(){presentation.CycleView();}
        public void SetLook(float x,float y,bool held=false){presentation.LookX=x;presentation.LookY=y;presentation.Freelook=held;}
        public void SetMouseLook(float x,float y,float zoom,bool held){presentation.Freelook|=held;presentation.Orbit(x,y,zoom); }
        public bool ShowHelp=true;
        public void EndRender()=>presentation.EndRender();
        public void ConfigureCockpit(bool clear,float fov,float mouseLook=2f,float padLook=2f,float speedFov=12){presentation.SpeedFov=speedFov;presentation.ClearCockpit=clear;presentation.CockpitFov=fov;presentation.MouseLookSensitivity=mouseLook;presentation.PadLookSensitivity=padLook;}
        public bool Airbrake {get;private set;}
        public bool Pushing {get;private set;}
        public string PresentationStatus => presentation.PilotStatus+" | "+presentation.Status;
        public void ToggleEngine(){if(!Crashed)Engine.Toggle();}
        public readonly EngineSpool Engine = new EngineSpool();
        public bool ParkingBrake=true, GearDown=true, Grounded=true, Burner;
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
        public bool BeingCarried;
        public bool HasBombBay=>Profile.Bomber&&link.FleetVisual!=null&&link.FleetVisual.HasBay;
        public bool BayOpen=>HasBombBay&&link.FleetVisual.BayProgress>.98f;
        public bool BayCommand=>HasBombBay&&link.FleetVisual.BayCommand;
        public void ToggleBay(){if(HasBombBay&&!Crashed)link.FleetVisual.BayCommand=!link.FleetVisual.BayCommand;}
        
        public float PitchCommand=>pitchCommand;
        public float RollCommand=>rollCommand;
        public float YawCommand=>yawCommand;
        public void IgnoreNativeCars(){link.IgnoreNativeCars();}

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

        public void Start()
        {
            var scale=body.transform.lossyScale;
            if(Mathf.Abs(scale.x-1)>0.05f || Mathf.Abs(scale.y-1)>0.05f || Mathf.Abs(scale.z-1)>0.05f)
                throw new InvalidOperationException("Rigidbody scale is not approximately 1. Send the scan report.");
            if(Vector3.Dot(body.transform.up,Vector3.up)<0.94f)
                throw new InvalidOperationException("Park upright on reasonably flat ground.");
            float initialGround;
            originalGroundKnown=TryGroundHeight(originalPos+Vector3.up*3f,12f,out initialGround);
            originalGroundOffset=originalPos.y-initialGround;
            suspensionAttempted=true;
            link.SuspendNative();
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
            impactRelay=body.gameObject.AddComponent<ImpactRelay>();
            impactRelay.Impact=OnImpact;
            presentation.Start(); if(Online){link.IgnoreNativeCars();link.StartMirror();}
        }

        void OnImpact(Collision hit)
        {
            if(disposed || Crashed || Time.time-lastImpact<.20f || hit.contactCount==0)return;
            float normalSpeed=0;
            bool belly=false;
            foreach(var c in hit.contacts)
            {
                normalSpeed=Mathf.Max(normalSpeed,Mathf.Abs(Vector3.Dot(hit.relativeVelocity,c.normal)));
                belly|=!GearAnimation.LockedDown(gearProgress) && c.normal.y>.50f;
            }
            float damage=FlightTuning.ImpactDamage(normalSpeed,belly);
            if(damage<=0)return;
            lastImpact=Time.time;
            Health=Mathf.Max(0,Health-damage);
            if(Crashed){Engine.Fail();ParkingBrake=true;}
        }

        public void Reset()
        {
            if(disposed || !body || Paused)return;
            body.isKinematic=false;body.detectCollisions=true;ResetGeneration++;Health=1f;lastImpact=Time.time;gearProgress=1f;GearDown=true;
            ParkingBrake=true;Grounded=true;airBlend=0;Engine.CutThrottle();Warp=false;BeingCarried=false; if(link.FleetVisual!=null)link.FleetVisual.BayCommand=false;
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

        // Ray-contact tricycle landing gear: separate from CarX's native simulation.
        // Intentionally needs only the installed PhysicsModule, not VehiclesModule.
        bool GearStep(float dt,float steering,bool braking)
        {
            bool any=false;
            Vector3 up=body.transform.up;
            
            float kph=Speed;
            float steerAngle=Mathf.Clamp(steering,-1f,1f)*Mathf.Lerp(34f,4f,Mathf.InverseLerp(10f,80f,kph));
            for(int i=0;i<3;i++)
            {
                float sprung=body.mass*(Profile.Id==0?1f/3f:SupportLoad.Fraction(body.centerOfMass.z,wheelCenters[0].z,wheelCenters[1].z,i));
                float spring=sprung*Physics.gravity.magnitude/Mathf.Max(.05f,travel*.5f);
                float damping=1.65f*Mathf.Sqrt(spring*sprung);
                Vector3 origin=body.transform.TransformPoint(wheelCenters[i])+up*travel*.5f;
                float steer=i==0?steerAngle:0;
                Quaternion wheelRot=Quaternion.AngleAxis(steer,up)*body.rotation;
                if(!GearAnimation.LockedDown(gearProgress))continue;
                bool hitFound=false; RaycastHit chosen=new RaycastHit();
                float max=wheelRadii[i]+travel;
                foreach(var h in Physics.RaycastAll(origin,-up,max,~0,QueryTriggerInteraction.Ignore))
                {
                    if(!h.collider || h.rigidbody==body || h.transform.IsChildOf(body.transform) || link.DonorHit(h) || (Online&&h.rigidbody))continue;
                    if(Vector3.Dot(h.normal,up)<.45f)continue;
                    if(!hitFound || h.distance<chosen.distance){chosen=h;hitFound=true;}
                }
                if(!hitFound)continue;
                any=true;
                float extension=Mathf.Clamp(chosen.distance-wheelRadii[i],0f,travel);
                Vector3 contact=chosen.point;
                Vector3 v=body.GetPointVelocity(contact);
                float load=Mathf.Clamp(spring*(travel-extension)-damping*Vector3.Dot(v,chosen.normal),0f,body.mass*Physics.gravity.magnitude*1.6f);
                body.AddForceAtPosition(chosen.normal*load,contact,ForceMode.Force);
                Vector3 fwd=Vector3.ProjectOnPlane(wheelRot*Vector3.forward,chosen.normal).normalized;
                Vector3 side=Vector3.Cross(chosen.normal,fwd).normalized;
                float along=Vector3.Dot(v,fwd), across=Vector3.Dot(v,side);
                float longForce=-along*sprung*(braking?14f:.10f);
                float sideForce=-across*sprung*8f;
                Vector3 grip=Vector3.ClampMagnitude(fwd*longForce+side*sideForce,load*(braking?1.05f:.92f));
                body.AddForceAtPosition(grip,contact,ForceMode.Force);
            }
            return any;
        }

        bool TryGroundHeight(Vector3 origin,float distance,out float height)
        {
            height=0f;float best=distance;bool found=false;
            foreach(var hit in Physics.RaycastAll(origin,Vector3.down,distance,~0,QueryTriggerInteraction.Ignore))
            {
                if(!hit.collider || hit.rigidbody==body || hit.transform.IsChildOf(body.transform) || link.DonorHit(hit))continue;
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

        public void Step(float dt,float pitch,float roll,float yaw,float throttle,bool brake,bool afterburner,bool pushback,float sensitivity=1f)
        {
            if(disposed || !body || Paused)return;
            if(Crashed){Warp=false;BeingCarried=false;Burner=false;pitchCommand=rollCommand=yawCommand=0;body.velocity=Vector3.zero;body.angularVelocity=Vector3.zero;return;}
            pitchCommand=pitch; rollCommand=roll; yawCommand=yaw;
            if(Profile.Ufo){
                float power=afterburner?1f:Mathf.Max(Mathf.Abs(throttle),Mathf.Max(Mathf.Abs(pitch),Mathf.Abs(roll)));
                Engine.AdjustThrottle(power-Engine.Throttle);
            }else Engine.AdjustThrottle(throttle*.32f*dt);
            Engine.Step(dt);
            if(BeingCarried){Warp=false;Burner=false;Grounded=false;Airbrake=false;Pushing=false;return;}
            Burner=Profile.Burner && Engine.Ready && afterburner && Engine.Throttle>.88f && Engine.Power>.75f;
            gearProgress=Mathf.MoveTowards(gearProgress,GearDown?1f:0f,dt/GearAnimation.Duration);
            Grounded=GearStep(dt,roll+yaw,ParkingBrake||brake);
            Airbrake=brake&&!Grounded;
            Pushing=pushback&&Grounded&&!ParkingBrake&&Speed<12f&&Engine.Throttle<.05f;
            if(Pushing)body.AddForce(-body.transform.forward*1.8f,ForceMode.Acceleration);
            airBlend=Mathf.MoveTowards(airBlend,Grounded?0f:1f,dt/1.2f);
            if(Profile.Ufo){
                Warp=Engine.Ready&&!ParkingBrake&&afterburner;
                var localUp=body.transform.InverseTransformDirection(Vector3.up);
                var angular=body.transform.InverseTransformDirection(body.angularVelocity);
                float active=Engine.Ready&&!ParkingBrake?1:0;
                // Level trim is independent of lift; the saucer does not inherit jet AoA recovery.
                var desired=new Vector3(-pitch*1.2f+localUp.z*2.8f,yaw*1.35f,-roll*1.2f-localUp.x*2.8f);
                body.AddRelativeTorque(Vector3.ClampMagnitude((desired*active-angular)*4f,9f),ForceMode.Acceleration);
                if(active>0){
                    float vertical=TractorRules.Vertical(throttle,Warp,body.position.y-resetPos.y);
                    Vector3 heading=Vector3.ProjectOnPlane(body.transform.forward,Vector3.up).normalized;
                    Vector3 plane=Vector3.ClampMagnitude(-pitch*heading+roll*Vector3.Cross(Vector3.up,heading),1);
                    Vector3 goal=brake&&!Warp?Vector3.zero:plane*72f+Vector3.up*vertical;
                    // Separate acceleration budgets keep climb authority during hard turns.
                    Vector3 delta=goal-body.velocity;
                    var lateral=Vector3.ClampMagnitude(Vector3.ProjectOnPlane(delta,Vector3.up)*4f,brake?70f:40f);
                    var climb=Mathf.Clamp(delta.y*4f,-48f,48f);
                    body.AddForce(-Physics.gravity+lateral+Vector3.up*climb,ForceMode.Acceleration);
                }
                AngleOfAttack=0;LoadFactor=active;
                float h0;Altitude=TryGroundHeight(body.worldCenterOfMass,3000f,out h0)?body.worldCenterOfMass.y-h0:-1f;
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
            float thrust=Engine.Ready&&!Pushing?.3f+6.9f*Engine.Power*Engine.Power:0f;
            if(Burner)thrust+=8.0f;
            thrust*=Profile.Thrust;
            body.AddForce(forward*thrust*governor,ForceMode.Acceleration);

            // Game-balanced lift (100 km/h reference), trim, stall, drag and rate-based fly-by-wire.
            float q=Mathf.Pow(forwardSpeed/(Profile.Lift/3.6f),2f);
            float bank=up.y>.2f?Mathf.Clamp(1f/Mathf.Max(.55f,up.y),1f,1.65f):1f;
            float trim=Mathf.Lerp(.95f,Mathf.Min(1.25f,bank/Mathf.Max(q,.1f)),airBlend);
            float stall=Mathf.Lerp(1f,.22f,Mathf.InverseLerp(18f,42f,Mathf.Abs(AngleOfAttack)))*Mathf.Lerp(1f,FlightTuning.LowSpeedLift(forwardSpeed*3.6f),airBlend);
            float effectiveAoA=Mathf.Clamp(AngleOfAttack,-36f,36f);
            float liftLimit=Mathf.Lerp(3.2f,5.1f,Mathf.InverseLerp(125f,245f,kph));
            LoadFactor=Mathf.Clamp(q*Mathf.Clamp(trim+.075f*effectiveAoA,-1.1f,2.3f)*stall,-2.4f,liftLimit);
            if(v>.5f)
            {
                Vector3 liftDir=Vector3.ProjectOnPlane(up,body.velocity.normalized).normalized;
                body.AddForce(liftDir*Physics.gravity.magnitude*LoadFactor,ForceMode.Acceleration);
                float drag=.002f*v*v+.08f*LoadFactor*LoadFactor+GearAnimation.Extension(gearProgress)*v*.013f+Mathf.Abs(slip)*v*.0009f;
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
            float pitchRate=FlightTuning.PitchRate(kph,sensitivity)*Profile.Turn;
            float stability=Mathf.InverseLerp(65f,145f,kph);
            float airPitch=Mathf.Abs(pitch)>.01f?
                pitch*pitchRate*FlightTuning.DepartureLimiter(AngleOfAttack,pitch,kph)
                -Mathf.Clamp(AngleOfAttack*1.25f,-pitchRate,pitchRate)*stability*.67f:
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
            float tr=roll*FlightTuning.RollRate(kph,sensitivity)*authority*airBlend*Profile.Turn;
            float yawRate=FlightTuning.YawRate(kph,sensitivity)*Profile.Turn;
            float ty=(yaw*yawRate*FlightTuning.DepartureLimiter(slip,-yaw,kph)+Mathf.Clamp(slip*.90f,-yawRate,yawRate))*authority*airBlend;
            if(local.z<0&&v>12f){var recover=Vector3.Cross(Vector3.forward,local.normalized);ty=recover.sqrMagnitude>.001f?recover.normalized.y*yawRate*airBlend:0;}
            ty=Mathf.Clamp(ty,-yawRate,yawRate);
            Vector3 target=new Vector3(-tp,ty,-tr)*Mathf.Deg2Rad;
            Vector3 current=body.transform.InverseTransformDirection(body.angularVelocity);
            Vector3 correction=(target-current)*Mathf.Lerp(3f,4.5f,airBlend)*FlightTuning.ResponseGain(sensitivity);
            correction.y*=airBlend;correction.z*=airBlend;
            if(Profile.Id!=0&&Grounded&&kph<Profile.Lift*.65f){
                // Small angular damping and level correction, not frozen orientation.
                var localUp=body.transform.InverseTransformDirection(Vector3.up);
                correction.x+=Mathf.Clamp((localUp.z-Mathf.Sin((link.FleetGeometry?.GroundPitch??0)*Mathf.Deg2Rad))*5f,-2f,2f)*(1-airBlend);
                correction.z+=Mathf.Clamp(-localUp.x*5f-current.z*2f,-3f,3f)*(1-airBlend);
            }
            body.AddRelativeTorque(Vector3.ClampMagnitude(correction,Mathf.Min(11f,8f*FlightTuning.ResponseGain(sensitivity))),ForceMode.Acceleration);

            if(Online&&link.NativeContact(out var normal,out float contactSpeed)&&Time.time-lastImpact>.2f){
                float damage=FlightTuning.ImpactDamage(contactSpeed,false);
                if(damage>0){lastImpact=Time.time;Health=Mathf.Max(0,Health-damage);if(Crashed){Engine.Fail();ParkingBrake=true;}}
            }
            float h;Altitude=TryGroundHeight(body.worldCenterOfMass,1000f,out h)?body.worldCenterOfMass.y-h:-1f;
        }

        public void HideCrash(){
            presentation.ShowAircraft(false);
            if(body){body.velocity=Vector3.zero;body.angularVelocity=Vector3.zero;body.isKinematic=true;body.detectCollisions=false;}
        }
        public void UpdateVisuals()
        {
            if(disposed || !body)return;
            link.RefreshMirror();
            gear.Update(gearProgress);
            presentation.Update(Engine,Speed,Burner,pitchCommand,rollCommand,yawCommand,Paused,Vapor,gearProgress,Airbrake);
        }

        public void Restore(Action<string> warning,bool keepParkedPosition=false)
        {
            if(disposed)return;disposed=true;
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
