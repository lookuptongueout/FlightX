using UnityEngine;

namespace DriftFlight.CarX {
    // Every participant tests its own hull against the relative path. No peer
    // can send a damage instruction. Native car drivers receive a local shove.
    internal sealed class PeerContacts {
        Rigidbody local;
        Collider[] hull;
        readonly System.Collections.Generic.List<BoxCollider> boxes=new System.Collections.Generic.List<BoxCollider>();
        float refresh,shoved=-1;
        public Rigidbody Local(FlightSession flight){
            Rigidbody body=null;
            if(flight!=null){
                if(!flight.Valid||!flight.Online||flight.Paused||flight.Crashed||flight.BeingCarried)return null;
                body=flight.FlightBody;
            }else{
                if(Time.time<shoved+.45f)return null;
                var ctrl=RoomScope.StaticGet("PlayerCarControl","instance");
                var car=RoomScope.Get(ctrl,"car") as Component;
                if(!car||!RoomScope.Flag(car,"isLocalPlayer")||RoomScope.Flag(ctrl,"blockControl"))return null;
                body=RoomScope.Get(car,"getRigidbody") as Rigidbody;
            }
            if(!body||body.isKinematic)return null;
            if(local!=body||Time.time>=refresh){
                local=body;hull=body.GetComponentsInChildren<Collider>();refresh=Time.time+1;
            }
            return body;
        }
        public void Sweep(Rigidbody mine,FlightSession flight,Rigidbody other,Vector3 velocity,float dt,Vector3? start=null){
            var correction=start.HasValue?start.Value-other.position+mine.velocity*dt:Vector3.zero;
            var relative=mine.velocity-velocity;
            float speed=relative.magnitude;
            if(speed<=7||Vector3.Distance(mine.position,other.position+correction)>45+speed*dt)return;
            if(flight==null&&Time.time<shoved+.45f)return;
            int steps=Mathf.Clamp(Mathf.CeilToInt(speed*dt/.23f),1,64);
            var travel=relative*dt;
            other.GetComponentsInChildren<BoxCollider>(false,boxes);
            foreach(var b in boxes){
                if(!b||!b.enabled||b.isTrigger||b.attachedRigidbody!=other)continue;
                var otherBounds=b.bounds;
                foreach(var a in hull){
                    if(!a||!a.enabled||!a.gameObject.activeInHierarchy||a.isTrigger||a.attachedRigidbody!=mine||a.GetType().Name=="WheelCollider")continue;
                    // Reject disjoint swept bounds before sampling up to 65 poses.
                    var swept=a.bounds;
                    swept.center-=correction;
                    var end=swept;
                    end.center+=travel;
                    swept.Encapsulate(end);
                    if(!swept.Intersects(otherBounds))continue;
                    var center=a.transform.position-correction;
                    for(int i=0;i<=steps;i++){
                        if(!Physics.ComputePenetration(b,b.transform.position,b.transform.rotation,
                            a,center+relative*(i*dt/steps),a.transform.rotation,out var normal,out var depth))continue;
                        float approach=Vector3.Dot(relative,normal);
                        if(approach<=7)continue;
                        if(flight!=null)flight.PlayerImpact(approach);
                        else{
                            shoved=Time.time;
                            mine.AddForce((-normal+Vector3.up*.42f).normalized*Mathf.Clamp(approach*.55f,4,22),ForceMode.VelocityChange);
                        }
                        return;
                    }
                }
            }
        }
    }
}
