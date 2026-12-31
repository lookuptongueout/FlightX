using System;
namespace DriftFlight
{
    public static class FlightTuning
    {
        // Only support a resting skid. Brief cyclic pulses (especially mouse
        // input) need time to take effect before restoring a neutral axis.
        public static float RotorSupport(bool contact,float horizontalSpeed,float upright){
            if(!contact||upright<=.5f)return 0;
            float speed=Math.Max(0,Math.Min(1,(horizontalSpeed-8f)/12f));
            return (1-speed)*Math.Min(1,(upright-.5f)/.25f);
        }
        public static float RotorRighting(float error,float rate,float support,float idleSeconds)=>
            support*Math.Max(0,Math.Min(1,(idleSeconds-.25f)/.2f))*Math.Max(-3f,Math.Min(3f,10f*error-3f*rate));
        public static float MastYaw(bool disc,float yaw,float turn)=>
            yaw*(disc?1.25f:.84f)*(float)Math.Sqrt(turn);

        // Cyclic authority builds with translational speed. These are game rates.
        public static float Cyclic(bool ufo,bool roll,float axis,float agility,float speedKph){
            float speed=Math.Min(1,Math.Abs(speedKph)/165);
            float rate=ufo?(roll?94:78):(roll?73:52)*(.56f+.44f*agility)*(.82f+.28f*speed);
            return axis*rate;
        }
        // The signed command has no memory. Only the animation and network lever use [0,1].
        public static float CollectiveInput(bool up,bool down,float stick)=>
            up||down?(up?1f:0f)-(down?1f:0f):Math.Max(-1f,Math.Min(1f,stick));
        static float RotorGain(bool ufo,float forward)=>
            1f+(ufo?0f:.072f)*Math.Min(1f,Math.Max(0f,forward)/22f);
        public static float HoverTrim(bool ufo,float forward)=>.60f/RotorGain(ufo,forward);
        public static float VerticalDrag(bool ufo,float speed)=>
            speed*(ufo?1f/.75f:1f)*((ufo?.235f:.125f)+.006f*Math.Min(65,Math.Abs(speed)));
        public static float LiftRatio(bool ufo,float collective,float thrust,float forward){
            // At zero pitch there is no rotor thrust. Negative pitch adds a
            // downward force along the mast, capped at the upright climb margin.
            if(collective<=0)return collective*(ufo?.86f:.38f*thrust);
            float above=Math.Max(0,collective-.60f)/.40f;
            float staticLift=collective<=.60f?collective/.60f:1+above*1.10f*(ufo?1.0f:.38f*thrust);
            return staticLift*RotorGain(ufo,forward);
        }
        // World altitude in metres. Collective slews the set point instead of cancelling hold.
        public static float HoldTarget(float target,float height,float input,float dt,bool grounded){
            if(grounded)target=Math.Max(height,Math.Min(height+1,target));
            return target+2f*input*dt;
        }
        public static float HoldLever(bool ufo,float error,float verticalSpeed,float upright,float thrust,float forward,float rpm){
            if(upright<=0||rpm<.4f)return 0;
            float acceleration=Math.Max(-5f,Math.Min(5f,2f*error-2.65f*verticalSpeed));
            float required=1+acceleration/(9.81f*(ufo?.48f:1f));
            float lift=required/(Math.Max(.25f,upright)*Math.Min(1,rpm*rpm)*RotorGain(ufo,forward));
            float lever=lift<=1?.60f*lift:.60f+.40f*(lift-1)/(1.10f*(ufo?1.0f:.38f*thrust));
            return Math.Max(0,Math.Min(1,lever));
        }
        public static float RotorDrag(bool ufo,float speed,float limit)=>
            (ufo?.047f:.023f)+(ufo?7f:9f)*speed/(limit*limit);
        public static float FighterRate(float speed,float sensitivity)=>
            Math.Min(82f*RateGain(sensitivity),57.29578f*83f/Math.Max(1,speed/3.6f));
        public static float CameraBlend(float dt,float speed)=>1-(float)Math.Exp(-Math.Max(0,dt)*speed);
        // Keep screen travel proportional when zooming in.
        public static float MouseGain(float sensitivity,float fov)=>
            1.40f*sensitivity*(float)(Math.Tan(fov*Math.PI/360)/Math.Tan(75*Math.PI/360));
        public static float AimBank(float lateral,float forward,float side){
            if(forward<0&&Math.Abs(lateral)<.025f)lateral=side*.025f;
            return Math.Max(-1.23f,Math.Min(1.23f,(float)Math.Atan2(lateral,forward)*2.25f));
        }
        public static float SightBlend(float dt)=>1-(float)Math.Exp(-Math.Max(0,dt)*34);
        // Match sparse boundary curtains by the shipped tile suffix and mesh bounds.
        public static bool MapCurtain(string name,float height,int vertices){
            if(name==null||vertices<3||vertices>160||height<35||!name.StartsWith("tile",StringComparison.OrdinalIgnoreCase))return false;
            int i=4;
            while(i<name.Length&&char.IsDigit(name[i]))i++;
            if(i==4)return false;
            switch(name.Substring(i).ToLowerInvariant()){
                case "_col_glass_wall":case "_la_glasswall_col":case "_ebisu_glass_col":return true;
                case "_out_wall_col":return vertices<=40&&Math.Abs(height-84)<2;
                case "_barrer_col":return vertices<=32&&Math.Abs(height-62.1f)<1;
                case "_nring_col_wall":return vertices<=32&&Math.Abs(height-151.5f)<1;
                case "_col_wall":return vertices<=40&&Math.Abs(height-40.9f)<1;
                default:return false;
            }
        }
        public static bool LightPoleName(string name){
            var s=(name??"").Replace("_","").Replace("-","").Replace(" ","").ToLowerInvariant();
            if(s.Contains("wall")||s.Contains("bridge")||s.Contains("roadbed"))return false;
            return s.Contains("streetlight")||s.Contains("streetlamp")||s.Contains("streetlantern")||
                s.Contains("lamppost")||s.Contains("lampost")||s.Contains("lightpole")||s.Contains("lightpost")||
                s.Contains("lamppole")||s.Contains("lanternbigsingle")||s.Contains("lanternbigdouble")||
                s.Contains("fioranolanterns")||s.Contains("lanternsmallcirclelamp")||s.Contains("lanternsmallquadlamp");
        }
        public static bool BarrierName(string name){
            var s=(name??"").Replace("_","").Replace("-","").Replace(" ","").ToLowerInvariant();
            return s.Contains("invisiblewall")||s.Contains("invisiblebarrier")||s.Contains("invisibleboundary")||
                   s.Contains("invisiblefence")||s.StartsWith("airwall",StringComparison.Ordinal);
        }
        public static float CruiseDrag(float speed)=>.00132f*speed*speed;
        public static float NormalG(float deltaSpeed,float gravityAlongUp,float gravity,float dt){
            if(dt<=0f||gravity<.001f)return 0f;
            return (deltaSpeed/dt-gravityAlongUp)/gravity;
        }
        public static float SmoothG(float previous,float sample,float dt){
            if(float.IsNaN(sample)||float.IsInfinity(sample)||dt<=0)return previous;
            return previous+(sample-previous)*(1f-(float)Math.Exp(-dt/.145f));
        }
        // Peripheral shading is independent of control authority and pilot state.
        public static float PeripheralMask(float x,float y){
            float t=Math.Max(0,Math.Min(1,((float)Math.Sqrt(x*x+y*y)-.38f)/.84f));
            return t*t*(3-2*t);
        }
        public static float VisionStep(float prior,float g,float dt){
            if(float.IsNaN(g)||float.IsInfinity(g))return 0;
            float level=Math.Max(0,Math.Min(1,(g-4)/4));
            float target=.75f*level*level*(3-2*level);
            float next=prior+(target-prior)*CameraBlend(dt,target>prior?3f:4.4f);
            return Math.Max(0,Math.Min(.75f,next));
        }
        public static bool ExcessiveG(float g)=>g>=7f||g<=-3f;
        public static bool WarnG(float g)=>g>=4f||g<=-2f;
        public static string FormatG(float g)=>g.ToString("+0.0;-0.0;0.0",System.Globalization.CultureInfo.InvariantCulture)+" G";
        public const float SensitivityMin=.15f,SensitivityMax=4f,LookMin=.25f,LookMax=6f;
        public static float Sensitivity(float value)=>Math.Max(SensitivityMin,Math.Min(SensitivityMax,value));
        public static float RateGain(float s)=>1f+.24f*Math.Max(0,Sensitivity(s)-1);
        public static float ResponseGain(float s)=>1f+.36f*Math.Max(0,Sensitivity(s)-1);
        public static float RollRate(float speed,float s)=>85f*(1f+(RateGain(s)-1f)*(1f-.6f*Math.Max(0,Math.Min(1,(speed-100)/200))));
        public static float Axis(float v,float deadzone,float sensitivity)
        {
            deadzone=Math.Max(0,Math.Min(.85f,deadzone));
            float a=Math.Abs(v);
            if(a<=deadzone)return 0;
            return Math.Sign(v)*Math.Min(1,(a-deadzone)/(1-deadzone)*sensitivity);
        }
        public static bool HoldRotorHeading(bool contact,bool running,bool parked,float speed)=>
            contact&&(!running||parked)&&speed<3f;
        public static float WingLift(int damage)=>(damage&6)==6?.16f:(damage&6)!=0?.48f:1f;
        public static float WingRoll(int damage,float command,float flight){
            int wings=damage&6;
            if(wings==0)return command;
            if(wings==6)return command*.08f;
            return command*.22f+(wings==2?-62f:62f)*flight;
        }
        // Keep the low-speed allowance for taxiing and gentle touchdowns.
        public static float SceneryDamage(float normalSpeed,bool belly)=>
            ImpactDamage(normalSpeed+Math.Max(0,normalSpeed-(belly?5f:10f))*.16f,belly);
        public static float ImpactDamage(float normalSpeed,bool belly)
        {
            float severity=Math.Max(0,Math.Min(1,(normalSpeed-(belly?5f:10f))/(belly?30f:40f)));
            return severity*severity;
        }
        public static float AirAuthority(float speedKph)
        {
            // Preserve arcade steering near the top of a loop without changing lift.
            float t=Math.Max(0,Math.Min(1,(speedKph-25f)/70f));
            return .44f+.56f*t;
        }
        // Limit commanded turning rate at high speed to the acceleration available
        // to the flight path. Keep full low-speed arcade recovery authority.
        public static float PitchRate(float speedKph,float sensitivity=1f) => Math.Min(45f*RateGain(sensitivity), 57.29578f*37f/Math.Max(1f,speedKph/3.6f));
        public static float YawRate(float speedKph,float sensitivity=1f) => Math.Min(23f*RateGain(sensitivity), 57.29578f*23f/Math.Max(1f,speedKph/3.6f));
        public static float FlowAngle(float transverse,float forward) => (float)(Math.Atan2(transverse,forward)*180/Math.PI);
        public static float DepartureLimiter(float angle,float command,float speedKph) {
            if(angle*command<=0)return 1f;
            float speed=Math.Max(0,Math.Min(1,(speedKph-75)/75));
            float limit=Math.Max(0,Math.Min(1,(Math.Abs(angle)-12)/22));
            return 1-speed*limit;
        }
        public static float Governor(float speedKph,bool burner)
        {
            float t=Math.Max(0,Math.Min(1,(speedKph-(burner?330f:235f))/(burner?35f:15f)));
            return 1-t*t*(3-2*t);
        }
        public static bool ClipAxis(float origin,float delta,float extent,ref float enter,ref float exit)
        {
            if(Math.Abs(delta)<.000001f)return Math.Abs(origin)<=extent;
            float a=(-extent-origin)/delta,b=(extent-origin)/delta;
            if(a>b){float swap=a;a=b;b=swap;}
            enter=Math.Max(enter,a);exit=Math.Min(exit,b);
            return enter<=exit;
        }
        public static bool RoomCollisionMode(int mode)=>mode==1||mode==2;
        public static float CrashFade(float time)
        {
            if(time<.65f)return 0;
            if(time<1.5f)return (time-.65f)/.85f;
            if(time<1.85f)return 1;
            return Math.Max(0,1-(time-1.85f)/.8f);
        }
        public static float LowSpeedLift(float forwardKph)
        {
            float t=Math.Max(0,Math.Min(1,(forwardKph-28f)/32f));
            return .32f+.68f*t*t*(3-2*t);
        }
    }
}
