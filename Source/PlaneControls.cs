using System;

namespace DriftFlight {
    // The original F-35 has its own axis convention. Slots 22+ are not planes.
    internal static class PlaneControls {
        internal static bool Applies(int id) => id >= 1 && id <= 21;

        // The B-2 FLX groups two pairs of trailing panels and the centre
        // trim flap with the fixed skin. Select complete faces by their seams.
        internal static int SpiritPanel(float x0,float z0,float x1,float z1,float x2,float z2){
            float left=Math.Min(x0,Math.Min(x1,x2)),right=Math.Max(x0,Math.Max(x1,x2));
            float front=Math.Max(z0,Math.Max(z1,z2)),back=Math.Min(z0,Math.Min(z1,z2));
            if(left>=-1.42f&&right<=1.42f&&front< -4.9f&&back< -5.4f)return 3;
            if(front> -2.58f||back> -3.90f||left< -8.20f||right>8.20f)return 0;
            float span=Math.Max(Math.Abs(left),Math.Abs(right));
            if(span<3.75f||(span<5.2f&&back> -5f))return 0;
            if(left>=3.05f)return left>5.7f?2:1;
            if(right<=-3.05f)return right< -5.7f?-2:-1;
            return 0;
        }

        internal static float Deflection(AircraftProfile plane, int kind, int side,
            float pitch, float roll, float yaw, float lowSpeed, float leading, bool airbrake) {
            // Hinges point right or up. Positive rotation raises a trailing edge
            // around X, but moves a rudder to the left around Y.
            switch (kind) {
                case 1: return side * roll * 20f;
                case 17: return pitch*20f+side*roll*8f;
                case 18: return pitch*19f+side*roll*15f;
                case 19: return pitch*16f;
                case 2: return -leading * 11f;
                case 3: return -yaw * 22f;
                case 4: return pitch * 18f + (plane.Armed && plane.Burner ? side * roll * 7f : 0);
                case 10: return -lowSpeed * 23f;
                case 11: return airbrake ? 36f : side * roll > .02f ? side * roll * 24f : 0;
                case 13:
                case 14: // Split drag rudders on the flying wing.
                    return (kind == 13 ? 1 : -1) * (airbrake ? 1 : Math.Max(0, side * yaw)) * 28f;
                case 15: return pitch * 19f + side * roll * 20f;
                default: return 0;
            }
        }
    }
}
