using System;
using System.Reflection;
using System.Collections.Generic;
using UnityEngine;
using UObject=UnityEngine.Object;
namespace DriftFlight.CarX
{
    internal sealed class CarXBinding
    {
        public object Control,Car;
        public Component PilotSource; // Visual donor only for a matched remote aircraft.
        public Rigidbody Body,Anchor;
        public MeshRenderer CustomExterior;
        public AircraftProfile CustomProfile;
        public int AircraftId;public AircraftProfile Profile=>CustomProfile??FleetCatalog.Get(AircraftId);
        public FleetAsset.Geometry FleetGeometry; public FleetInstance FleetVisual;
        public Transform Aircraft,AssetCanopy,CockpitFrame;
        public HingedSurface[] Surfaces;
        public CockpitControls Controls;
        public Bounds VisualBounds,CanopyBounds;
        public bool Standalone,Bound;
        bool originalBlock,attempted;
        float invalidSince=-1;
        NativePositionMirror mirror;
        public bool MirrorEnabled=true;
        public string MirrorStatus=>!Scope.Online?"Solo flight":mirror?mirror.Status:"Native car mirror off";
        public bool NativeMirrorActive=>mirror&&mirror.Active;
        public int NativeId=>RoomScope.NetworkId(Car);
        public void RefreshMirror(){if(mirror)mirror.Refresh();}
        public void StartMirror(){
            if(!Scope.Online||!MirrorEnabled||mirror)return;
            mirror=Body.gameObject.AddComponent<NativePositionMirror>();
            try{mirror.Begin(this);}catch(Exception e){Debug.LogWarning("[FlightX] Native mirror: "+Root(e));UObject.Destroy(mirror);mirror=null;}
        }
        public bool ContextPaused {get;private set;}
        public RoomScope Scope;
        public bool Paused=>RoomScope.Paused||ContextPaused;
        public readonly SpectatorView Spectator=new SpectatorView();
        public bool FreeCamera{
            get{try{return Scope!=null&&RoomScope.Flag(Scope.State,"isFreeCamActive");}catch{return false;}}
        }
        public string Failure{get;private set;}
        public FlightSync DriverSync;
        readonly HashSet<Collider> carColliders=new HashSet<Collider>();
        public bool NativeCollider(Collider c)=>c&&(carColliders.Contains(c)||BarrierFilter.NativeCar(c));
        readonly Dictionary<Collider,int> nativeContacts=new Dictionary<Collider,int>();
        bool DriverContact(Collider other){
            return other&&nativeContacts.TryGetValue(other,out var id)&&
                DriverSync?.SyncedDriver(id,other.attachedRigidbody)==true;
        }
        Collider[] ownContacts;Vector3 previousContactPosition;bool contactPositionKnown;
        public bool NativeContact(out Vector3 normal,out float speed){
            normal=Vector3.zero;speed=0;
            if(!Body||Scope==null||!Scope.Online||!Scope.CollisionsAllowed||DriverSync==null||nativeContacts.Count==0)return false;
            if(ownContacts==null)ownContacts=Body.GetComponentsInChildren<Collider>(true);
            var previous=contactPositionKnown?previousContactPosition:Body.position;
            previousContactPosition=Body.position;contactPositionKnown=true;
            float deepest=0;
            Collider chosen=null;
            foreach(var other in nativeContacts.Keys){
                if(!other||!other.enabled||!other.gameObject.activeInHierarchy||other.isTrigger)continue;
                if((other.bounds.center-Body.position).sqrMagnitude>Mathf.Pow(VisualBounds.extents.magnitude+12f,2))continue;
                if(!DriverContact(other))continue;
                foreach(var own in ownContacts){
                    if(!own||!own.enabled||!own.bounds.Intersects(other.bounds))continue;
                    if(Physics.ComputePenetration(own,own.transform.position,own.transform.rotation,other,other.transform.position,other.transform.rotation,out Vector3 n,out float depth)&&depth>deepest){
                        deepest=depth;normal=n;chosen=other;
                    }
                }
            }
            // The high-speed sweep requires the same live FlightX match as overlap contact.
            // This is local response only; the native car and room rules are untouched.
            if(!chosen){
                var delta=Body.position-previous;
                if(delta.sqrMagnitude>.04f&&delta.sqrMagnitude<64f){
                    float dist=delta.magnitude;
                    foreach(var h in Physics.SphereCastAll(previous,Mathf.Clamp(VisualBounds.size.x*.09f,.45f,1.5f),delta/dist,dist,~0,QueryTriggerInteraction.Ignore)){
                        if(h.distance>dist||!DriverContact(h.collider))continue;
                        float approach=-Vector3.Dot(Body.velocity,h.normal);
                        if(approach>0){chosen=h.collider;normal=h.normal;deepest=Mathf.Max(.026f,dist-h.distance);break;}
                    }
                }
            }
            if(!chosen||deepest<=.001f)return false;
            Vector3 otherVelocity=chosen.attachedRigidbody?chosen.attachedRigidbody.velocity:Vector3.zero;
            speed=Mathf.Max(0,-Vector3.Dot(Body.velocity-otherVelocity,normal));
            // Local-only contact: push/deflect our aircraft; never impart impulses or damage
            // to another player's unmodified native car or change native collision rules.
            Body.position+=normal*Mathf.Min(deepest+.025f,2f);
            Body.AddForce(normal*(speed*1.15f),ForceMode.VelocityChange);
            return true;
        }
        static void Block(object control,bool state){
            var m=control.GetType().GetMethod("SetBlockControl",new[]{typeof(bool)});
            if(m==null)throw new MissingMethodException("PlayerCarControl.SetBlockControl");
            m.Invoke(control,new object[]{state});
        }
        public static bool Alive(object o){if(o==null)return false;var unity=o as UObject;return ReferenceEquals(unity,null)||unity!=null;}
        public static string Root(Exception e){while(e.InnerException!=null)e=e.InnerException;return e.Message;}
        public static CarXBinding TryCreate(AircraftAsset assets,RoomScope scope,out string error,int aircraftId=0)
        {
            error="";
            if(scope==null||!scope.Valid){error=scope?.Reason??"Freeride not ready";return null;}
            CarXBinding result=null;
            try{
                var ctrl=RoomScope.StaticGet("PlayerCarControl","instance");
                var car=RoomScope.Get(ctrl,"car") as Component;
                var anchor=RoomScope.Get(car,"getRigidbody") as Rigidbody;
                if(!Alive(ctrl)||!car||!anchor||!RoomScope.Flag(car,"isLocalPlayer"))throw new InvalidOperationException("The local car is not ready.");
                if(!scope.Online&&RoomScope.Flag(car,"isNetworkCar"))throw new InvalidOperationException("Solo mode contains a network car.");
                if(RoomScope.Flag(ctrl,"blockControl"))throw new InvalidOperationException("Close menus and stop the car before spawning.");
                if(anchor.velocity.magnitude>1.5f||anchor.transform.up.y<.94f)throw new InvalidOperationException("Park upright in a clear area before spawning.");
                var forward=Vector3.ProjectOnPlane(anchor.transform.forward,Vector3.up).normalized;
                var heading=Quaternion.LookRotation(forward,Vector3.up);
                var rotation=heading;
                Vector3 pos=Vector3.zero;bool found=false;
                var model=aircraftId==0?null:assets.FleetGeometry(aircraftId);
                if(model!=null)rotation*=Quaternion.Euler(-model.GroundPitch,0,0);
                float spacing=model==null?1:Mathf.Max(1,model.Bounds.size.magnitude/17f);
                foreach(var offset in new[]{Vector3.zero,new Vector3(0,0,18),new Vector3(15,0,12),new Vector3(-15,0,12),new Vector3(0,0,-18),new Vector3(0,0,35),new Vector3(25,0,25),new Vector3(-25,0,25),new Vector3(0,0,-35)}){
                    var center=anchor.position+heading*(offset*spacing);
                    if(FindSpawn(center,rotation,anchor,out pos,model)){found=true;break;}
                }
                if(!found)throw new InvalidOperationException("No clear flat aircraft spawn near car. Park on an open road or wide area.");
                result=assets.Create(pos,rotation,false,aircraftId);
                result.Control=ctrl;result.Car=car;result.Anchor=anchor;result.Scope=scope;result.originalBlock=false;result.Bound=true;
                result.IgnoreNativeCars();
                return result;
            }catch(Exception e){if(result!=null)result.DestroyAircraft();error=Root(e);return null;}
        }
        static bool Ground(Vector3 p,out float h){
            h=0;float best=1000;bool found=false;
            foreach(var hit in Physics.RaycastAll(p+Vector3.up*12,Vector3.down,30f,~0,QueryTriggerInteraction.Ignore)){
                if(!hit.collider||hit.rigidbody||hit.normal.y<.84f||hit.distance>=best)continue;
                h=hit.point.y;best=hit.distance;found=true;
            }return found;
        }
        static bool FindSpawn(Vector3 center,Quaternion rotation,Rigidbody anchor,out Vector3 pos,FleetAsset.Geometry model=null,Rigidbody outgoing=null){
            pos=center;float ground;if(!Ground(center,out ground)||Mathf.Abs(ground-center.y)>4f)return false;
            foreach(var delta in model==null?new[]{new Vector3(-4,0,0),new Vector3(4,0,0),new Vector3(0,0,6),new Vector3(0,0,-6)}:model.Wheels){
                float h;if(!Ground(center+rotation*new Vector3(delta.x,0,delta.z),out h)||Mathf.Abs(h-ground)>1.1f)return false;
            }
            float support=2.7f;
            if(model!=null){support=0;for(int i=0;i<3;i++)support=Mathf.Max(support,-(rotation*model.Wheels[i]).y+model.Radius[i]);support+=.12f;}
            pos=new Vector3(center.x,ground+support,center.z);
            var boxCenter=model==null?pos+Vector3.up*.3f:pos+rotation*model.Bounds.center;
            var boxHalf=model==null?new Vector3(5.8f,1.7f,7.25f):model.Bounds.extents*.94f;
            // A pitched taildragger has empty space under its tail. The low rear
            // corner of the tilted bounds must not turn the runway into an obstacle.
            if(model!=null && Mathf.Abs(model.GroundPitch)>.01f){
                float theta=Mathf.Abs(model.GroundPitch)*Mathf.Deg2Rad;
                float sn=Mathf.Sin(theta),cs=Mathf.Cos(theta);
                float top=boxCenter.y+boxHalf.y*cs+boxHalf.z*sn;
                float floor=ground+.09f;
                boxHalf.z=boxHalf.z*cs+boxHalf.y*sn;
                boxHalf.y=(top-floor)*.5f;
                boxCenter.y=floor+boxHalf.y;
                rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(rotation*Vector3.forward,Vector3.up),Vector3.up);
            }
            foreach(var collider in Physics.OverlapBox(boxCenter,boxHalf,rotation,~0,QueryTriggerInteraction.Ignore))
                if(collider&&(!outgoing||collider.attachedRigidbody!=outgoing)&&collider.attachedRigidbody!=anchor&&!collider.transform.IsChildOf(anchor.transform))return false;
            return true;
        }
        public CarXBinding Replacement(AircraftAsset assets,int id,Vector3 start,Quaternion heading,bool airborne){
            if(!StillValid()||Paused)throw new InvalidOperationException("Flight unavailable");
            var model=id==0?null:assets.FleetGeometry(id);
            var rotation=heading*Quaternion.Euler(-(model?.GroundPitch??0f),0,0);
            if(!FindSpawn(start,rotation,Anchor,out var pos,model,Body))
                throw new InvalidOperationException("No space for this aircraft at the reset point.");
            if(airborne){
                Bounds bounds=model==null?new Bounds(Vector3.zero,new Vector3(11.6f,5.5f,16f)):model.Bounds;
                foreach(var c in Physics.OverlapBox(Body.position+Body.rotation*bounds.center,bounds.extents,Body.rotation,~0,QueryTriggerInteraction.Ignore))
                    if(c&&c.attachedRigidbody!=Body&&c.attachedRigidbody!=Anchor)
                        throw new InvalidOperationException("Move clear of obstacles before swapping.");
            }
            var next=assets.Create(pos,rotation,false,id);
            next.Control=Control;next.Car=Car;next.Anchor=Anchor;next.Scope=Scope;next.originalBlock=originalBlock;
            next.Bound=true;next.MirrorEnabled=MirrorEnabled;next.DriverSync=DriverSync;
            return next;
        }
        public void SuspendNative(){
            if(!Bound||!Body||!Alive(Control)||!Scope.Valid)throw new InvalidOperationException("Flight scope not ready.");
            attempted=true;Block(Control,true);
            // Local owned car is blocked; optional native position mirror starts after flight setup.
        }
        public bool StillValid(){
            try{
                if(!Bound||!Body||!Body.gameObject.activeInHierarchy||!Alive(Control)||!Alive(Car)||!Anchor||!Equals(RoomScope.Get(Control,"car"),Car)||!RoomScope.Flag(Car,"isLocalPlayer"))return false;
                if(!Scope.SameContext)return false;
                ContextPaused=RoomScope.Paused||!Scope.Valid;
                if(ContextPaused){if(invalidSince<0)invalidSince=Time.unscaledTime;return true;}
                invalidSince=-1;
                // CarX may release its input lock when closing a native UI. Reacquire only for this same local anchor.
                if(!RoomScope.Flag(Control,"blockControl"))Block(Control,true);
                return true;
            }
            catch{return false;}
        }
        public bool DonorHit(RaycastHit hit){
            var car=Car as Component;
            return hit.collider&&(hit.rigidbody==Anchor||(Anchor&&hit.transform.IsChildOf(Anchor.transform))||(car&&hit.transform.IsChildOf(car.transform)));
        }
        public void IgnoreNativeCars(){
            if(!Body)return;
            Type type=RoomScope.GameType("RaceCar");if(type==null)return;
            var mine=Body.GetComponentsInChildren<Collider>(true);ownContacts=mine;
            nativeContacts.Clear();carColliders.Clear();
            bool allow=DriverSync!=null&&Scope!=null&&Scope.Online&&Scope.CollisionsAllowed;
            var anchorColliders=allow&&Anchor?Anchor.GetComponentsInChildren<Collider>(true):Array.Empty<Collider>();
            foreach(var o in UObject.FindObjectsByType(type,FindObjectsSortMode.None)){
                if(!(o is Component c))continue;
                bool contact=allow&&!RoomScope.Flag(c,"isLocalPlayer")&&RoomScope.Flag(c,"isNetworkCar")&&!RoomScope.Flag(c,"isGhost");
                int networkId=contact?RoomScope.NetworkId(c):-1;
                var colliders=new HashSet<Collider>(c.GetComponentsInChildren<Collider>(true));
                var nativeBody=RoomScope.Get(c,"getRigidbody") as Rigidbody;
                if(nativeBody)foreach(var collider in nativeBody.GetComponentsInChildren<Collider>(true))colliders.Add(collider);
                // CarX collision strategies also use CarModel.colliders.
                // Some network models keep these outside the RaceCar subtree.
                if(RoomScope.Get(RoomScope.Get(c,"carModel"),"colliders") is Collider[] model)
                    foreach(var collider in model)colliders.Add(collider);
                foreach(var native in colliders){
                    if(!native||native.attachedRigidbody==Body)continue;
                    carColliders.Add(native);
                    if(networkId>=0&&networkId!=int.MaxValue&&native.enabled&&!native.isTrigger){
                        foreach(var anchor in anchorColliders)
                            if(anchor&&anchor.enabled&&!anchor.isTrigger&&!Physics.GetIgnoreLayerCollision(anchor.gameObject.layer,native.gameObject.layer)&&!Physics.GetIgnoreCollision(anchor,native)){
                                nativeContacts[native]=networkId;break;
                            }
                    }
                    foreach(var own in mine)if(own&&native!=own&&!Physics.GetIgnoreCollision(own,native))Physics.IgnoreCollision(own,native,true);
                }
            }
        }
        public void RestoreNative(Action<string> warning){
            if(mirror){mirror.Release();UObject.Destroy(mirror);mirror=null;}
            if(attempted&&Alive(Control))try{if(Equals(RoomScope.Get(Control,"car"),Car))Block(Control,originalBlock);}catch(Exception ex){warning("Driver input restore: "+Root(ex));}
            DestroyAircraft();
        }
        public void DestroyAircraft(){if(mirror){mirror.Release();UObject.Destroy(mirror);mirror=null;}if(Body){Body.gameObject.SetActive(false);UObject.Destroy(Body.gameObject);}Bound=false;}
        public static Bounds BoundsInBody(Transform model,Transform body){
            var f=model.GetComponent<MeshFilter>();
            if(!f||!f.sharedMesh)throw new InvalidOperationException("Mesh missing: "+model.name);
            Bounds b=f.sharedMesh.bounds,result=new Bounds();bool first=true;
            for(int i=0;i<8;i++){var v=new Vector3((i&1)==0?b.min.x:b.max.x,(i&2)==0?b.min.y:b.max.y,(i&4)==0?b.min.z:b.max.z);var p=body.InverseTransformPoint(model.TransformPoint(v));if(first){result=new Bounds(p,Vector3.zero);first=false;}else result.Encapsulate(p);}
            return result;
        }
        public static string Diagnostic(){
            var s=RoomScope.Discover();return "FlightX 1.4 | "+Application.unityVersion+" | "+(s.Valid?(s.Online?"Online Freeride":"Solo Freeride"):s.Reason);
        }
    }
}
