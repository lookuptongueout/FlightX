using UnityEngine;
namespace DriftFlight.CarX {
    internal sealed class UfoBeamFx:MonoBehaviour {
        bool shown,locked;
        float length,blend;
        Vector3 origin,axis,endpoint;
        bool ground;
        public static void Set(Rigidbody body,bool active,float range,bool carrying=false,Vector3? passenger=null){
            if(!body)return;
            var fx=body.GetComponent<UfoBeamFx>();
            if(!active){if(fx){fx.shown=false;fx.blend=0;}return;}
            if(!fx)fx=body.gameObject.AddComponent<UfoBeamFx>();
            fx.shown=true;fx.locked=carrying;
            var start=body.position+Vector3.down*1.12f;
            var aim=passenger.HasValue?passenger.Value-start:Vector3.down;
            fx.axis=carrying&&aim.sqrMagnitude>1&&aim.y<-.5f?aim.normalized:Vector3.down;
            fx.length=carrying&&passenger.HasValue?Mathf.Clamp(aim.magnitude+6,10,range):range;
        }
        void OnEnable(){SoftFx.Draws.Add(Paint);}
        void OnDisable(){SoftFx.Draws.Remove(Paint);}
        void LateUpdate(){
            if(!shown)return;
            blend=Mathf.MoveTowards(blend,locked?1:0,Time.deltaTime*3.6f);
            origin=transform.TransformPoint(new Vector3(0,-1.13f,0));
            float reach=length;ground=false;
            foreach(var hit in Physics.RaycastAll(origin,axis,length,~0,QueryTriggerInteraction.Ignore)){
                if(!hit.collider||hit.rigidbody||hit.distance>=reach)continue;
                reach=hit.distance;ground=true;
            }
            endpoint=origin+axis*reach;
        }
        void Paint(){
            if(!shown||(endpoint-origin).sqrMagnitude<.1f||!SoftFx.Visible((origin+endpoint)*.5f))return;
            float reach=(endpoint-origin).magnitude;
            var rot=Quaternion.LookRotation(axis,Vector3.forward);
            float radius=2.4f+.22f*reach;
            // Soft light slices and thin filaments. No filled cylinder or cone.
            float start=Mathf.Clamp01((SoftFx.Cam.transform.position.y-origin.y)/10f)*.09f;
            for(int i=0;i<36;i++){
                float u=Mathf.Lerp(start,1,i/35f);
                var center=Vector3.Lerp(origin,endpoint,u);
                float width=Mathf.Lerp(.96f,radius,u);
                float gain=Mathf.Clamp(reach/(width*4),.32f,1);
                SoftFx.Puff(center,2.9f*width,new Color(.12f,.87f,1,(.029f+.042f*blend)*gain));
                for(int side=-1;side<=1;side+=2){
                    var edge=Vector3.Cross(axis,SoftFx.Cam.transform.position-center).normalized;
                    SoftFx.Puff(center+side*edge*width,.48f+reach*.034f,new Color(.24f,.95f,1,.12f*gain));
                }
            }
            SoftFx.Puff(origin,2.7f,new Color(.52f,1,1,.35f+.51f*blend));
            SoftFx.Ring(origin,rot,.96f,new Color(.35f,1,1,.64f),38);
            if(ground){
                var basePoint=endpoint-axis*.07f;
                SoftFx.Ring(basePoint,rot,radius,new Color(.27f,1,1,.68f),74);
                SoftFx.Puff(basePoint,2.5f*radius,new Color(.25f,.97f,1,.20f));
            }
            if(blend<.01f)return;
            for(int i=0;i<3;i++){
                float u=Mathf.Repeat(i/3f-Time.time*.31f,1);
                SoftFx.Ring(Vector3.Lerp(origin,endpoint,u),rot,Mathf.Lerp(.85f,radius,u),
                    new Color(.78f,.52f,1,.63f*blend*Mathf.Sin(u*3.14159f)),50);
            }
            for(int j=0;j<70;j++){
                float u=Mathf.Repeat(j/70f-Time.time*.39f,1);
                float a=u*12+Time.time*1.8f;
                var p=Vector3.Lerp(origin,endpoint,u)+rot*new Vector3(Mathf.Cos(a),Mathf.Sin(a),0)*Mathf.Lerp(.7f,radius*.85f,u);
                SoftFx.Puff(p,.28f,new Color(.78f,.64f,1,blend*.63f));
            }
        }
    }
}
