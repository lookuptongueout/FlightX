using UnityEngine;
namespace DriftFlight.CarX {
    // Separate the pilot's world-space command, the camera and the aircraft.
    internal sealed class MousePilot {
        Vector3 heading;
        Quaternion rig,screen;
        float previousFov=75,turnSide=1;
        bool tracking,following,screenValid,inverted;
        public bool LevelChase;
        public bool Tracking=>tracking;
        public Vector3 Heading=>heading;
        public void Clear(){tracking=false;}
        public void Reset(){tracking=following=screenValid=false;previousFov=75;turnSide=1;}
        public void RecordView(Quaternion rotation,float fov){
            // The shared CarX camera is restored at frame end. Use the last
            // rendered flight axes instead of reading the restored transform.
            screen=rotation;screenValid=true;previousFov=fov;
        }
        public void Move(Transform t,float x,float y,float sensitivity){
            if(Mathf.Abs(x)+Mathf.Abs(y)<.001f)return;
            if(!tracking){heading=t.forward;tracking=true;inverted=t.up.y<-.25f;}
            var basis=screenValid?screen:t.rotation;
            float gain=FlightTuning.MouseGain(sensitivity,previousFov);
            var axis=basis*new Vector3(-y,x,0);
            heading=(Quaternion.AngleAxis(gain*axis.magnitude,axis.normalized)*heading).normalized;
            if(Mathf.Abs(x)>.001f)turnSide=Mathf.Sign(x);
        }
        public Quaternion Chase(Quaternion plane,float dt){
            if(!following){
                if(!tracking&&!LevelChase)return plane;
                rig=plane;following=true;
                var nose=plane*Vector3.forward;
                if(LevelChase&&Mathf.Abs(nose.y)<.99f){
                    var upright=Vector3.ProjectOnPlane(Vector3.up,nose);
                    rig=Quaternion.AngleAxis(Vector3.SignedAngle(plane*Vector3.up,upright,nose),nose)*plane;
                }
            }
            if(!tracking&&!LevelChase){
                rig=Quaternion.Slerp(rig,plane,FlightTuning.CameraBlend(dt,7));
                if(Quaternion.Angle(rig,plane)<.25f){following=false;rig=plane;}
                return rig;
            }
            // Exponential lag with a screen-sized bound. Only the camera trails
            // the command. The plane can be facing in the opposite direction.
            var old=rig*Vector3.forward;
            var target=tracking?heading:plane*Vector3.forward;
            float distance=Vector3.Angle(old,target);
            float step=Mathf.Max(distance*FlightTuning.CameraBlend(dt,11),distance-previousFov*.27f);
            var delta=Quaternion.FromToRotation(old,target);
            if(distance>179.8f)delta=Quaternion.AngleAxis(180*turnSide,rig*Vector3.up);
            rig=Quaternion.RotateTowards(Quaternion.identity,delta,step)*rig;
            // Transport the up vector through the poles, easing back to level
            // instead of flipping the whole view on a vertical pass.
            var forward=rig*Vector3.forward;
            float weight=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.78f,.99f,Mathf.Abs(forward.y)));
            if(weight>0){
                float tilt=Vector3.SignedAngle(rig*Vector3.up,Vector3.ProjectOnPlane(Vector3.up,forward),forward);
                float correction=Mathf.Clamp(tilt*FlightTuning.CameraBlend(dt,5),-90*dt,90*dt);
                rig=Quaternion.AngleAxis(correction*weight,forward)*rig;
            }
            return rig;
        }
        public void Apply(FlightSession flight,ref float pitch,ref float roll,ref float yaw){
            if(!tracking)return;
            var t=flight.FlightBody.transform;
            var local=t.InverseTransformDirection(heading);
            var w=t.InverseTransformDirection(flight.FlightBody.angularVelocity);
            float bank=Mathf.Atan2(-t.right.y,t.up.y);
            float lateral=Vector3.Dot(Vector3.Cross(Vector3.up,t.forward).normalized,heading);
            if(Mathf.Abs(lateral)>.025f)turnSide=Mathf.Sign(lateral);
            // Preserve the roll hemisphere in which the command began. A
            // horizontal mouse movement must not demand a half roll first.
            float polarity=inverted?-1:1;
            float desired=FlightTuning.AimBank(lateral,local.z,turnSide)+(inverted?Mathf.PI:0);
            float error=Mathf.DeltaAngle(bank*Mathf.Rad2Deg,desired*Mathf.Rad2Deg)*Mathf.Deg2Rad;
            roll=flight.Grounded?0:Mathf.Clamp(error*1.33f+w.z*.24f,-1,1);
            float side=local.z<0&&Mathf.Abs(local.x)<.025f?turnSide*polarity*.025f:local.x;
            float yawError=Mathf.Atan2(side,local.z);
            yaw=Mathf.Clamp(yawError*(flight.Grounded?2.6f:1.45f)-w.y*.36f,-1,1);
            // Pull into a banked turn, including a command straight behind.
            float elevation=Mathf.Atan2(local.y,Mathf.Max(.22f,local.z));
            if(local.z<0&&Mathf.Abs(local.y)<.2f)elevation+=polarity*Mathf.Abs(Mathf.Sin(bank))*(-local.z)*.55f;
            pitch=Mathf.Clamp(elevation*4.2f+w.x*.46f,-1,1);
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
