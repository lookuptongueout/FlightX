// Small CPU-only substitutes for the Unity operations used by MousePilot.
// These tests run the shipping controller without loading a scene.
using N=System.Numerics;
using UnityEngine;
namespace DriftFlight.CarX {
    internal sealed class FlightSession { public Body FlightBody=new();public bool Grounded;public float Speed=300;public AircraftProfile Profile=FleetCatalog.All[0]; }
    internal sealed class Body { public Transform transform=new();public Vector3 angularVelocity; }
    static class FlightHud { public static void Line(Vector2 a,Vector2 b,float w,Color color){} }
}
namespace UnityEngine {
    public static partial class Mathf {
        public const float PI=MathF.PI,Rad2Deg=180/PI,Deg2Rad=PI/180;
        public static float Atan2(float y,float x)=>MathF.Atan2(y,x);
        public static float Max(float a,float b)=>Math.Max(a,b);
        public static float Min(float a,float b)=>Math.Min(a,b);
        public static float Sin(float a)=>MathF.Sin(a);
        public static float Cos(float a)=>MathF.Cos(a);
        public static float Sign(float a)=>a>=0?1:-1;
        public static float SmoothStep(float a,float b,float t)=>a+(b-a)*t*t*(3-2*t);
        public static float InverseLerp(float a,float b,float t)=>Clamp01((t-a)/(b-a));
        public static float DeltaAngle(float a,float b)=>(b-a+540)%360-180;
    }
    public struct Vector3 {
        internal N.Vector3 v;
        public Vector3(float x,float y,float z){v=new(x,y,z);}
        public float x=>v.X;
        public float y=>v.Y;
        public float z=>v.Z;
        public float magnitude=>v.Length();
        public Vector3 normalized=>magnitude<1e-6f?new():new(){v=N.Vector3.Normalize(v)};
        public static Vector3 forward=>new(0,0,1);
        public static Vector3 up=>new(0,1,0);
        public static Vector3 right=>new(1,0,0);
        public static Vector3 Cross(Vector3 a,Vector3 b)=>new(){v=N.Vector3.Cross(a.v,b.v)};
        public static float Dot(Vector3 a,Vector3 b)=>N.Vector3.Dot(a.v,b.v);
        public static Vector3 ProjectOnPlane(Vector3 a,Vector3 n)=>new(){v=a.v-Dot(a,n)*n.v};
        public static float Angle(Vector3 a,Vector3 b)=>MathF.Atan2(Cross(a,b).magnitude,Dot(a,b))*Mathf.Rad2Deg;
        public static float SignedAngle(Vector3 a,Vector3 b,Vector3 n)=>Angle(a,b)*Mathf.Sign(Dot(n,Cross(a,b)));
        public static Vector3 operator +(Vector3 a,Vector3 b)=>new(){v=a.v+b.v};
        public static Vector3 operator *(Vector3 a,float b)=>new(){v=a.v*b};
    }
    public struct Quaternion {
        internal N.Quaternion q;
        public static Quaternion identity=>new(){q=N.Quaternion.Identity};
        public static Quaternion AngleAxis(float a,Vector3 n)=>n.magnitude<1e-6f?identity:new(){q=N.Quaternion.CreateFromAxisAngle(n.normalized.v,a*Mathf.Deg2Rad)};
        public static Quaternion FromToRotation(Vector3 a,Vector3 b)=>AngleAxis(Vector3.Angle(a,b),Vector3.Cross(a,b));
        public static float Angle(Quaternion a,Quaternion b)=>2*MathF.Acos(Mathf.Clamp01(MathF.Abs(N.Quaternion.Dot(a.q,b.q))))*Mathf.Rad2Deg;
        public static Quaternion Slerp(Quaternion a,Quaternion b,float t)=>new(){q=N.Quaternion.Slerp(a.q,b.q,t)};
        public static Quaternion RotateTowards(Quaternion a,Quaternion b,float step)=>Slerp(a,b,Mathf.Clamp01(step/Math.Max(1e-6f,Angle(a,b))));
        public static Vector3 operator *(Quaternion q,Vector3 v)=>new(){v=N.Vector3.Transform(v.v,q.q)};
        public static Quaternion operator *(Quaternion a,Quaternion b)=>new(){q=N.Quaternion.Normalize(a.q*b.q)};
    }
    public class Transform {
        public Quaternion rotation=Quaternion.identity;
        public Vector3 position=>new();
        public Vector3 up=>rotation*Vector3.up;
        public Vector3 right=>rotation*Vector3.right;
        public Vector3 forward=>rotation*Vector3.forward;
        public Vector3 InverseTransformDirection(Vector3 d)=>new(){v=N.Vector3.Transform(d.v,N.Quaternion.Inverse(rotation.q))};
    }
    public enum EventType { Repaint,Layout,MouseUp }
    public class Event { public static Event current;public EventType type;public EventType rawType=>type;public bool shift; }
    public class Camera {
        public static Camera main;
        public static bool operator !(Camera camera)=>camera==null;
        public Transform transform;
        public Vector3 WorldToScreenPoint(Vector3 p)=>throw new NotSupportedException();
    }
    public static class Screen {public const int height=1080;}
    public struct Color {public static Color white,black;}
    public struct Vector2 {
        public Vector2(float x,float y){}
        public static Vector2 right;
        public static Vector2 operator +(Vector2 a,Vector2 b)=>new();
        public static Vector2 operator *(Vector2 a,float b)=>new();
    }
}
