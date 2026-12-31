using System.Collections.Generic;
using UnityEngine;

namespace DriftFlight.CarX {
    // Only explicitly identified, unrendered static boundary colliders qualify.
    // Do not assume a separate collision mesh, inactive LOD or terrain is invisible.
    internal sealed class BarrierFilter {
        Collider[] nearby=new Collider[256];
        readonly List<Collider> ignored=new List<Collider>();
        Collider[] hull;
        float radius;
        // Restricted to aircraft hull and gear queries. Other game colliders stay enabled.
        public static bool IgnoreForFlight(Collider c){
            if(Marked(c))return true;
            if(!c||c.isTrigger||c.attachedRigidbody||c.GetType().Name=="TerrainCollider")return false;
            var size=c.bounds.size;
            if(size.y>50||Mathf.Max(size.x,size.z)>18||Mathf.Min(size.x,size.z)>7)return false;
            if(FlightTuning.LightPoleName(c.name)||
                (c is MeshCollider mc&&mc.sharedMesh&&FlightTuning.LightPoleName(mc.sharedMesh.name)))return true;
            var parent=c.transform.parent;
            return parent&&FlightTuning.LightPoleName(parent.name);
        }
        public static bool Marked(Collider c){
            if(!c||c.isTrigger||c.attachedRigidbody||c.GetType().Name=="TerrainCollider")return false;
            if(c is MeshCollider mc&&mc.sharedMesh){
                var m=mc.sharedMesh;
                if(m.vertexCount<=160&&m.bounds.size.y>=35&&FlightTuning.MapCurtain(m.name,m.bounds.size.y,m.vertexCount)&&
                   FlightTuning.MapCurtain(c.name,m.bounds.size.y,m.vertexCount))
                    return !c.GetComponentInChildren<Renderer>(true)&&!c.GetComponentInParent<Renderer>();
            }
            if(!FlightTuning.BarrierName(c.name)&&!FlightTuning.BarrierName(LayerMask.LayerToName(c.gameObject.layer)))return false;
            return !c.GetComponentInChildren<Renderer>(true)&&!c.GetComponentInParent<Renderer>()&&
                   !c.GetComponentInChildren<LODGroup>(true)&&!c.GetComponentInParent<LODGroup>();
        }
        static readonly System.Type raceCar=RoomScope.GameType("RaceCar");
        public static bool NativeCar(Collider c)=>c&&raceCar!=null&&c.GetComponentInParent(raceCar);
        public void Check(Rigidbody b,CarXBinding online){
            if(hull==null){
                hull=b.GetComponentsInChildren<Collider>(true);
                foreach(var c in hull)if(c&&c.attachedRigidbody==b)
                    radius=Mathf.Max(radius,Vector3.Distance(c.bounds.center,b.position)+c.bounds.extents.magnitude);
            }
            var step=b.velocity*Time.fixedDeltaTime;
            int n=Physics.OverlapSphereNonAlloc(b.position+step*.5f,radius+step.magnitude*.5f+2,nearby,~0,QueryTriggerInteraction.Ignore);
            if(n==nearby.Length){
                var all=Physics.OverlapSphere(b.position+step*.5f,radius+step.magnitude*.5f+2,~0,QueryTriggerInteraction.Ignore);
                n=all.Length;nearby=all;System.Array.Resize(ref nearby,n+64);
            }
            for(int i=0;i<n;i++){
                var c=nearby[i];nearby[i]=null;
                // Catch cars that just spawned or re-enabled their colliders
                // between full scans. FlightX handles peer impacts separately.
                if(!IgnoreForFlight(c)&&!(online!=null&&c&&c.attachedRigidbody!=b&&online.NativeCollider(c)))continue;
                for(int j=0;j<hull.Length;j++){
                    var own=hull[j];
                    if(!own||!own.enabled||own.attachedRigidbody!=b||Physics.GetIgnoreCollision(own,c))continue;
                    Physics.IgnoreCollision(own,c,true);ignored.Add(own);ignored.Add(c);
                }
            }
        }
        public void Dispose(){
            for(int i=0;i<ignored.Count;i+=2)
                if(ignored[i]&&ignored[i+1])Physics.IgnoreCollision(ignored[i],ignored[i+1],false);
            ignored.Clear();
        }
    }
}
