using UnityEngine;
namespace DriftFlight.CarX {
    // Separate the pilot's world-space command, the camera and the aircraft.
    internal sealed class MousePilot {
        Vector3 heading,mouseAxis;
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
            mouseAxis=axis.normalized;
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
        // Subtract the rotation already under way before asking for more stick.
        // Inputs are normalized here. FlightSession still owns all forces and limits.
        static float Stick(float requested,float measured,float limit,float gain){
            return Mathf.Clamp((requested-.62f*measured)/Mathf.Max(.01f,limit*gain),-1,1);
        }
        public void Apply(FlightSession flight,ref float pitch,ref float roll,ref float yaw,float gain=1){
            if(!tracking||flight.Profile.Hover)return;
            var t=flight.FlightBody.transform;
            var local=t.InverseTransformDirection(heading);
            var w=t.InverseTransformDirection(flight.FlightBody.angularVelocity);
            if(flight.Grounded){
                // Keep the previous taxi and takeoff controls.
                float lateral=Vector3.Dot(Vector3.Cross(Vector3.up,t.forward).normalized,heading);
                if(Mathf.Abs(lateral)>.025f)turnSide=Mathf.Sign(lateral);
                float polarity=inverted?-1:1;
                float side=local.z<0&&Mathf.Abs(local.x)<.025f?turnSide*polarity*.025f:local.x;
                yaw=Mathf.Clamp(Mathf.Atan2(side,local.z)*2.6f-w.y*.36f,-1,1);
                roll=0;
                float elevation=Mathf.Atan2(local.y,Mathf.Max(.22f,local.z));
                if(local.z<0&&Mathf.Abs(local.y)<.2f){
                    float bank=Mathf.Atan2(-t.right.y,t.up.y);
                    elevation+=polarity*Mathf.Abs(Mathf.Sin(bank))*(-local.z)*.55f;
                }
                pitch=Mathf.Clamp(elevation*4.2f+w.x*.46f,-1,1);
                return;
            }

            // Project the shortest turn onto the aircraft's own right/up axes.
            // Even in a vertical dive this direction needs no horizon reference.
            var tangent=new Vector3(local.x,local.y,0);
            float span=tangent.magnitude;
            float angle=Mathf.Atan2(span,local.z);
            if(local.z<0&&span<.0001f){
                // Exactly astern has no unique shortest path. Honor the mouse sweep.
                tangent=t.InverseTransformDirection(Vector3.Cross(mouseAxis,t.forward));
                if(tangent.magnitude<.001f)tangent=new Vector3(turnSide,0,0);
            }
            var dir=tangent.normalized;
            // Bank the lift vector toward the mouse before a positive-G pull.
            // Directly below, keep the chosen side through small sign changes.
            if(Mathf.Abs(dir.x)>.05f)turnSide=Mathf.Sign(dir.x);
            float align=Mathf.Atan2(dir.x,dir.y);
            if(dir.y<0&&Mathf.Abs(dir.x)<=.05f)align=turnSide*Mathf.Abs(align);
            float pull=Mathf.SmoothStep(0,1,Mathf.InverseLerp(9,19,angle*Mathf.Rad2Deg));
            if(dir.y<0)align*=pull;
            float turn=Mathf.SmoothStep(0,1,Mathf.InverseLerp(4,21,angle*Mathf.Rad2Deg));
            float level=Mathf.Atan2(t.right.y,t.up.y);
            if(inverted)level=Mathf.DeltaAngle(180,level*Mathf.Rad2Deg)*Mathf.Deg2Rad;
            level*=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.01f,.13f,1-Mathf.Abs(t.forward.y)));
            float bankError=turn*align+(1-turn)*level;

            var profile=flight.Profile;
            float speed=flight.Speed;
            float pitchLimit=FlightTuning.PitchRate(speed,gain)*profile.Turn*1.24f;
            if(profile.Armed&&profile.Burner&&profile.Propulsion=="jet"){
                float fighter=FlightTuning.FighterRate(speed,gain)*(.65f+.35f*profile.Turn);
                pitchLimit+=(fighter-pitchLimit)*Mathf.InverseLerp(130,230,speed);
            }
            float yawLimit=FlightTuning.YawRate(speed,gain)*profile.Turn;
            float rollLimit=FlightTuning.RollRate(speed,gain)*profile.Turn*1.33f;
            // Roll into a large turn before pulling hard. While bank builds,
            // constrain the turn rate to what the weaker rudder can coordinate.
            // Restore full precision on small corrections without chasing roll.
            float sideLimit=yawLimit*(1-.70f*turn);
            float rate=Mathf.Min(pitchLimit*1.55f,sideLimit*1.55f/Mathf.Max(.001f,Mathf.Abs(dir.x)));
            rate=Mathf.Min(rate,angle*Mathf.Rad2Deg*5.9f);
            roll=Stick(bankError*Mathf.Rad2Deg*5.2f,-w.z*Mathf.Rad2Deg,rollLimit,gain);
            // Attenuate both axes together while the nose is on the wrong side
            // of the turn plane. Preserve fine negative pitch for small trims.
            if(dir.y<0)rate*=1-pull*Mathf.Clamp01(-dir.y*5);
            pitch=Stick(rate*dir.y,-w.x*Mathf.Rad2Deg,pitchLimit,gain);
            yaw=Stick(rate*dir.x,w.y*Mathf.Rad2Deg,yawLimit,gain);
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
