using UnityEngine;
namespace DriftFlight.CarX {
    // The pointer commands a world heading. The normal flight model still sets
    // turn authority, stall limits, bank rate and ground steering.
    internal sealed class MousePilot {
        Vector3 heading;
        bool tracking;
        public void Clear(){tracking=false;}
        public void Move(Transform t,float x,float y,float sensitivity){
            if(!tracking){
                if(Mathf.Abs(x)+Mathf.Abs(y)<.001f)return;
                heading=t.forward;tracking=true;
            }
            var right=Vector3.Cross(Vector3.up,heading);
            if(right.sqrMagnitude<.001f)right=t.right;
            heading=Quaternion.AngleAxis(x*sensitivity,Vector3.up)*Quaternion.AngleAxis(-y*sensitivity,right.normalized)*heading;
            heading=Vector3.RotateTowards(t.forward,heading,.61f,0).normalized;
        }
        public void Apply(FlightSession flight,ref float pitch,ref float roll,ref float yaw){
            if(!tracking)return;
            if(Mathf.Abs(pitch)+Mathf.Abs(roll)+Mathf.Abs(yaw)>.01f){Clear();return;}
            var t=flight.FlightBody.transform;
            var d=t.InverseTransformDirection(heading);
            var w=t.InverseTransformDirection(flight.FlightBody.angularVelocity);
            float bank=Mathf.Atan2(-t.right.y,t.up.y);
            float desired=Mathf.Clamp(Vector3.Cross(t.forward,heading).y*3.6f,-1.15f,1.15f);
            roll=flight.Grounded?0:Mathf.Clamp((desired-bank)*1.35f+w.z*.23f,-1,1);
            yaw=Mathf.Clamp(d.x*(flight.Grounded?3:2)-w.y*.29f,-1,1);
            pitch=Mathf.Clamp(d.y*4.6f+w.x*.35f,-1,1);
        }
        public void Draw(){
            if(!tracking||Event.current.type!=EventType.Repaint)return;
            var cam=Camera.main;if(!cam)return;
            var p=cam.WorldToScreenPoint(cam.transform.position+heading*1000);
            if(p.z<=0)return;
            Vector2 center=new Vector2(p.x,Screen.height-p.y);
            float r=Mathf.Clamp(Screen.height*.009f,7,16);
            for(int pass=0;pass<2;pass++){
                var last=center+Vector2.right*r;
                for(int i=1;i<=24;i++){
                    var a=i*Mathf.PI/12;
                    var next=center+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*r;
                    FlightHud.Line(last,next,pass==0?3:1.5f,pass==0?Color.black:Color.white);
                    last=next;
                }
            }
        }
    }
}
