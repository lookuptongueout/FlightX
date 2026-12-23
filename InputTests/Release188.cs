using DriftFlight;
using DriftFlight.CarX;
using UnityEngine;

// Offline attitude response model. Uses the shipping MousePilot and turn rates.
// This holds airspeed fixed and excludes drag, sideslip, lift and terrain.
static class Release188 {
    static Vector3 Read(MousePilot pilot,FlightSession f,float gain=1){
        float p=0,r=0,y=0;
        pilot.Apply(f,ref p,ref r,ref y,gain);
        return new Vector3(p,r,y);
    }
    static (MousePilot,FlightSession) Aim(float down,float bank,float x,float y){
        var f=new FlightSession();
        var t=f.FlightBody.transform;
        t.rotation=Quaternion.AngleAxis(down,Vector3.right)*Quaternion.AngleAxis(bank,Vector3.forward);
        var pilot=new MousePilot();
        pilot.RecordView(t.rotation,75);
        pilot.Move(t,x/1.4f,y/1.4f,1);
        return (pilot,f);
    }
    static float Axis(float x)=>MathF.Abs(x)>.01f?Math.Clamp(x,-1,1):0;
    static (float time,float distance,float cross,float final) Turn(float down,float bank,float x,float y,
        float speed=300,float dt=.02f,int id=0,float gain=1){
        var (pilot,f)=Aim(down,bank,x,y);
        var body=f.FlightBody;
        var t=body.transform;
        var profile=f.Profile=FleetCatalog.Get(id);
        f.Speed=speed;
        float pr=FlightTuning.PitchRate(speed,gain)*profile.Turn*1.24f;
        if(profile.Armed&&profile.Burner&&profile.Propulsion=="jet")
            pr+=(FlightTuning.FighterRate(speed,gain)*(.65f+profile.Turn*.35f)-pr)*Mathf.InverseLerp(130,230,speed);
        float rr=FlightTuning.RollRate(speed,gain)*1.33f*profile.Turn;
        float yr=FlightTuning.YawRate(speed,gain)*profile.Turn;
        float settle=0,path=0,off=0;
        var normal=Vector3.Cross(t.forward,pilot.Heading).normalized;
        for(int i=0;i<MathF.Ceiling(12/dt);i++){
            var cmd=Read(pilot,f,gain)*gain;
            var before=t.forward;
            var rates=new Vector3(-Axis(cmd.x)*pr,Axis(cmd.z)*yr,-Axis(cmd.y)*rr)*Mathf.Deg2Rad;
            var target=t.rotation*rates;
            var w=body.angularVelocity;
            var accel=(target+w*(-1))*(7.1f*FlightTuning.ResponseGain(gain));
            float cap=MathF.Min(17,13*FlightTuning.ResponseGain(gain));
            if(accel.magnitude>cap)accel=accel.normalized*cap;
            w=body.angularVelocity=(w+accel*dt)*(1-.08f*dt);
            t.rotation=Quaternion.AngleAxis(w.magnitude*dt*Mathf.Rad2Deg,w)*t.rotation;
            path+=Vector3.Angle(before,t.forward);
            off=MathF.Max(off,MathF.Abs(Vector3.Dot(normal,t.forward)));
            if(Vector3.Angle(t.forward,pilot.Heading)>.5f)settle=(i+1)*dt;
        }
        return (settle,path,MathF.Asin(Math.Clamp(off,0,1))*Mathf.Rad2Deg,Vector3.Angle(t.forward,pilot.Heading));
    }
    public static void Run(Action<bool,string> check){
        foreach(var (down,bank,x,y) in new[]{
            (0,0,5,0),(0,0,0,5),(0,0,10,0),(0,0,30,0),(0,0,90,0),(0,0,-90,0),
            (0,0,90,45),(0,0,5,-65),(0,0,0,-65),(0,0,0,-16),(0,0,0,-22),(0,0,0,110),(0,0,180,0),
            (85,0,55,20),(90,0,60,0),(90,0,-60,0),(91,0,60,0),(-90,0,60,0),
            (0,180,55,0),(75,130,40,-40),(0,0,30,-60),(0,0,-150,50)}){
            var a=Turn(down,bank,x,y);
            float angle=MathF.Sqrt(x*x+y*y);
            string label=$"dive {down} bank {bank} aim {x},{y}";
            Console.WriteLine($"BENCH {label} settle {a.time:F2}s path {a.distance:F2} cross {a.cross:F2} final {a.final:F3}");
            check(a.final<.2f&&a.time<5.4f,"Stable finish "+label);
            check(a.distance<angle+2&&a.cross<3,"Direct heading path "+label);
            if(angle<=10)check(a.time<=1,"Small correction within one second "+label);
        }
        foreach(var profile in FleetCatalog.All.Where(p=>!p.Hover)){
            foreach(float dt in new[]{.01f,.02f,.033333f}){
                var a=Turn(89,0,55,10,profile.Dry,dt,profile.Id);
                check(a.time<7&&a.final<.25f&&a.cross<5,$"Steep dive {profile.Key} at {1/dt:F0} Hz ({a})");
            }
        }
        foreach(float gain in new[]{.15f,.5f,1f,2f,4f}){
            var a=Turn(80,0,15,-5,gain:gain);
            check(a.final<.25f&&a.time<10,$"Sensitivity {gain} holds heading ({a})");
        }
        foreach(float down in new[]{-90,-89,0,89,90,91}){
            foreach(int side in new[]{-1,1}){
                var (pilot,f)=Aim(down,0,65*side,0);
                var first=Read(pilot,f);
                check(side*first.y>.9f&&side*first.z>0&&side*first.z<.5f&&Math.Abs(first.x)<.01f,
                    $"Bank before pulling at {down} toward {side}");
                var t=f.FlightBody.transform;
                t.rotation=t.rotation*Quaternion.AngleAxis(-90*side,Vector3.forward);
                var aligned=Read(pilot,f);
                check(aligned.x>.9f&&Math.Abs(aligned.z)<.01f,"Pull after roll "+down+" side "+side);
            }
        }
        foreach(int side in new[]{-1,1}){
            var (pilot,f)=Aim(0,0,side*8,-60);
            var start=Read(pilot,f);
            check(start.y*side>.9f&&Math.Abs(start.x)<.01f,"Roll toward low target before positive pitch "+side);
            f.FlightBody.transform.rotation=Quaternion.AngleAxis(-172*side,Vector3.forward);
            check(Read(pilot,f).x>.9f,"Pull up after banking to low target "+side);
        }
        var (m,plane)=Aim(0,0,1,0);
        float still=Read(m,plane).z;
        plane.FlightBody.angularVelocity=Vector3.up*.3f;
        check(still>0&&Read(m,plane).z<0,"Brake before crossing the circle");
        m.Clear();
        check(Read(m,plane).magnitude==0,"Manual override gives up all mouse axes");
        (m,plane)=Aim(0,0,45,0);plane.Grounded=true;
        var taxi=Read(m,plane);
        check(taxi.y==0&&taxi.z>.95f,"Ground steering remains on rudder");
        plane.Grounded=false;
        foreach(var aircraft in FleetCatalog.All.Where(p=>p.Hover)){
            plane.Profile=aircraft;
            check(Read(m,plane).magnitude==0,"No plane steering for "+aircraft.Key);
        }
        (m,plane)=Aim(0,0,0,180);
        check(Read(m,plane).x>.9f,"Pitch sweep through vertical chooses pitch at the antipode");
        (m,plane)=Aim(0,0,60,0);
        m.Move(plane.FlightBody.transform,-120/1.4f,0,1);
        check(Read(m,plane).y<-.9f,"Reverse the bank on a new opposite command");
    }
}
