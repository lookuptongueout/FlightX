using System;
namespace DriftFlight {
    // A full cycle reverses continuously when gear is toggled mid-travel.
    // 0 = stowed, closed; 1 = deployed, doors open.
    public static class GearAnimation {
        public const float Duration=2.65f,DoorPhase=.27f;
        public static float Smooth(float t){t=Math.Max(0,Math.Min(1,t));return t*t*(3-2*t);}
        public static float Doors(float progress)=>Smooth(progress/DoorPhase);
        public static float Extension(float progress)=>Smooth((progress-DoorPhase)/(1-DoorPhase));
        public static float Fold(float progress)=>1-Extension(progress);
        public static float CarrierTwist(float fold)=>Smooth((fold-.13f)/.87f);
        public static float StowSlide(float fold)=>Smooth((fold-.35f)/.65f);
        public static bool LockedDown(float progress)=>Extension(progress)>=.995f;
    }
}
