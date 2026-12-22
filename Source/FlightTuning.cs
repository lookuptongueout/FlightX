using System;
namespace DriftFlight
{
    public static class FlightTuning
    {
        // Specific force at the centre of mass along the aircraft normal.
        // Remove gravity before normalization so steady level flight reads +1 G.
        // Cyclic commands body rates. Neutral stops rotation without resetting attitude.
        public static float Cyclic(bool ufo,bool roll,float axis,float agility,float speedKph){
            float rate=ufo?(roll?224:168):(roll?119:82)*agility;
            return axis*rate*(ufo?1:1-.22f*Math.Min(1,Math.Abs(speedKph)/260f));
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
        // Fictional arcade impact response. Only a sufficiently hard normal impact
        // or belly landing damages the aircraft; sliding contact is less punishing.
        public static float ImpactDamage(float normalSpeed,bool belly)
        {
            return Math.Max(0, Math.Min(1,(normalSpeed-(belly?1.2f:7f))/(belly?11f:17f)));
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
