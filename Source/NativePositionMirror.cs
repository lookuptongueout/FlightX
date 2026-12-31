using System;
using System.Reflection;
using UnityEngine;
namespace DriftFlight.CarX
{
    // Feed the real local player car's normal rigidbody, which the supplied
    // game's native serializer already reads. No packet crafting, remote car
    // mutation, room-rule changes or server validation bypasses.
    [DefaultExecutionOrder(-10000)]
    internal sealed class NativePositionMirror : MonoBehaviour
    {
        CarXBinding link;
        readonly SuspendedDriver driver=new SuspendedDriver();
        bool mirroring;
        Rigidbody anchor;
        Vector3 originalPos,originalVelocity,originalAngular;
        Quaternion originalRot;
        bool originalGravity,originalCollision,originalKinematic,originalLogic,changedLogic,active;
        RigidbodyConstraints originalConstraints;
        RigidbodyInterpolation originalInterpolation;
        CollisionDetectionMode originalDetection;
        MethodInfo setLogic;
        float nextCheck,maxCorrection;
        string error="";
        public string Status=>active&&!mirroring?"Native car parked until collision protection is ready":active?"Native car mirror active • local correction "+maxCorrection.ToString("0.0")+" m":string.IsNullOrEmpty(error)?"Native car mirror inactive":error;
        public bool Active=>active&&mirroring;
        public void Begin(CarXBinding value){
            link=value;anchor=value.Anchor;
            if(!anchor||!value.Body||value.Scope==null||!value.Scope.Online||!Owned())throw new InvalidOperationException("Native local player car not ready.");
            originalPos=anchor.position;originalRot=anchor.rotation;originalVelocity=anchor.linearVelocity;originalAngular=anchor.angularVelocity;
            originalGravity=anchor.useGravity;originalCollision=anchor.detectCollisions;originalKinematic=anchor.isKinematic;
            originalConstraints=anchor.constraints;originalInterpolation=anchor.interpolation;originalDetection=anchor.collisionDetectionMode;
            active=true;
            try{
                // Keep the native car active for the native network sampler.
                // Isolate the hidden local proxy from the simulation and scenery.
                anchor.detectCollisions=false;anchor.useGravity=false;
                anchor.collisionDetectionMode=CollisionDetectionMode.Discrete;
                anchor.isKinematic=false;anchor.constraints=RigidbodyConstraints.None;
                anchor.interpolation=RigidbodyInterpolation.None;
                // Prevent native auto-flip/respawn logic from fighting the owned proxy,
                // preserving its existing setting. The independent game network
                // sampler remains active; do not call SetLocalCarSync or touch packets.
                var car=value.Car;setLogic=car.GetType().GetMethod("SetLogicUpdate",new[]{typeof(bool)});
                var setting=car.GetType().GetField("m_isLogicUpdateEnabled",BindingFlags.Instance|BindingFlags.NonPublic);
                if(setLogic!=null&&setting?.GetValue(car) is bool logic){originalLogic=logic;changedLogic=true;setLogic.Invoke(car,new object[]{false});}
                Copy();
            }catch{Release();throw;}
        }
        bool Owned(){
            try{return link!=null&&link.Bound&&anchor&&link.Body&&CarXBinding.Alive(link.Control)&&CarXBinding.Alive(link.Car)&&
                Equals(RoomScope.Get(link.Control,"car"),link.Car)&&RoomScope.Flag(link.Car,"isLocalPlayer");}
            catch{return false;}
        }
        bool InContext()=>Owned()&&link.Scope.SameContext;
        void Copy(){
            if(!active)return;
            if(!InContext()){Release();return;}
            try{
                // Menus can restore native physics flags before the next pose update.
                // Keep the local car non-solid even while the flight is paused.
                if(anchor.detectCollisions)anchor.detectCollisions=false;
                if(link.Paused)return;
                if(!driver.Ensure(link.Car)){
                    // Never send a flying, solid car while the room or player
                    // is still initializing, or if ownership changes.
                    if(anchor.isKinematic)anchor.isKinematic=false;
                    anchor.position=originalPos;anchor.rotation=originalRot;
                    anchor.linearVelocity=Vector3.zero;anchor.angularVelocity=Vector3.zero;
                    mirroring=false;return;
                }
                mirroring=true;
                var b=link.Body;
                // Drive from the live aircraft pose and both velocities, never
                // a rendered camera/interpolated prediction.
                float correction=Vector3.Distance(anchor.position,b.position);
                if(Time.unscaledTime>=nextCheck){maxCorrection=correction;nextCheck=Time.unscaledTime+.5f;}
                // Native updates may restore flags on menu close; reassert only
                // these local proxy settings, not collision masks or room policy.
                if(anchor.isKinematic)anchor.isKinematic=false;
                anchor.useGravity=false;
                anchor.position=b.position;anchor.rotation=b.rotation;
                anchor.linearVelocity=b.linearVelocity;anchor.angularVelocity=b.angularVelocity;
            }catch(Exception e){error="Native mirror stopped: "+CarXBinding.Root(e);Release();}
        }
        // Sample before the game's ordinary Update sender and native physics;
        // repeat after aircraft visual update to keep the states coherent.
        void Update()=>Copy();
        void FixedUpdate()=>Copy();
        public void Refresh()=>Copy();
        public void Release(){
            if(!active)return;active=false;
            if(anchor)try{
                // Restore the original parked position only if it is still the
                // same live local car in the same room. Never move a replacement
                // vehicle or a car on a newly loaded map.
                bool restorePose=InContext();
                anchor.detectCollisions=false;anchor.isKinematic=false;
                if(restorePose){anchor.position=originalPos;anchor.rotation=originalRot;anchor.linearVelocity=originalVelocity;anchor.angularVelocity=originalAngular;}
                anchor.constraints=originalConstraints;anchor.useGravity=originalGravity;
                anchor.interpolation=originalInterpolation;anchor.isKinematic=originalKinematic;
                anchor.collisionDetectionMode=originalDetection;anchor.detectCollisions=originalCollision;
            }catch(Exception e){error="Native mirror restore: "+CarXBinding.Root(e);}
            if(changedLogic&&CarXBinding.Alive(link?.Car))try{setLogic.Invoke(link.Car,new object[]{originalLogic});}catch{}
            // Return the car to its parked pose before restoring contact.
            try{driver.Release(RoomScope.Paused);}
            catch(Exception e){Debug.LogWarning("[FlightX] Native driver restore: "+CarXBinding.Root(e));}
            changedLogic=mirroring=false;
        }
        void OnDisable()=>Release();
        void OnDestroy()=>Release();
    }
}
