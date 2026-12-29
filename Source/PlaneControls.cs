using System;

namespace DriftFlight {
    // The original F-35 has its own axis convention. Slots 22+ are not planes.
    internal static class PlaneControls {
        internal static bool Applies(int id) => id >= 1 && id <= 21;

        internal static float Deflection(AircraftProfile plane, int kind, int side,
            float pitch, float roll, float yaw, float lowSpeed, float leading, bool airbrake) {
            // Hinges point right or up. Positive rotation raises a trailing edge
            // around X, but moves a rudder to the left around Y.
            switch (kind) {
                case 1: return side * roll * 20f;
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
