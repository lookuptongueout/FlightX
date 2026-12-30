using System;
namespace DriftFlight.CarX {
    // Integrate relative mouse travel once per render frame. Deliver it to the
    // existing cyclic inputs over physics ticks, including frames with no tick.
    internal sealed class MouseCyclic {
        internal static bool Enabled(int layout,bool classicHeli,bool heliMouse,bool ufoMouse)=>
            layout==3?ufoMouse:layout==2&&!classicHeli&&heliMouse;
        float pitchTravel,rollTravel;
        const float MaxTravel=.075f;
        public void Clear(){pitchTravel=rollTravel=0;}
        static float Clamp(float x,float limit)=>Math.Max(-limit,Math.Min(limit,x));
        public void Add(float x,float y,float sensitivity){
            // Forward mouse travel pushes the cyclic forward (nose down).
            float gain=.0125f*sensitivity;
            pitchTravel=Clamp(pitchTravel-y*gain,MaxTravel);
            rollTravel=Clamp(rollTravel+x*gain,MaxTravel);
        }
        static float Step(ref float travel,float fraction,float dt,bool manual){
            if(manual){travel=0;return 0;}
            float command=Clamp(travel*fraction/dt,1);
            travel-=command*dt;
            if(Math.Abs(travel)<.00001f)travel=0;
            return command;
        }
        public void Apply(float dt,ref float pitch,ref float roll){
            if(dt<=0)return;
            float fraction=1-(float)Math.Exp(-dt/.042f);
            pitch+=Step(ref pitchTravel,fraction,dt,pitch!=0);
            roll+=Step(ref rollTravel,fraction,dt,roll!=0);
        }
    }
}
