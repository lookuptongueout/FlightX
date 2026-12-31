using System;
using System.IO;
namespace DriftFlight {
    // Independent room-scoped cosmetic tractor status. Not a remote force command.
    // A receiver simulates only its own local rigidbody while sync is enabled.
    public sealed class UfoState {
        public const int Size=60;
        public const byte Allows=1,Beam=2,Captured=4,NativeCar=8;
        public ulong Channel,Sender,Target,Captor;
        public uint Sequence;
        public byte Flags;
        public int NativeId=-1;
        public float X,Y,Z;
        internal void ResetPayload(){
            Flags=0;Captor=Target=0;NativeId=-1;X=Y=Z=0;
        }
        public byte[] Encode(){
            using(var s=new MemoryStream(Size))using(var w=new BinaryWriter(s)){
                w.Write(0x314F4655);w.Write((byte)1);w.Write(Flags);w.Write((ushort)0);
                w.Write(Channel);w.Write(Sender);w.Write(Sequence);w.Write(Target);w.Write(Captor);w.Write(NativeId);
                w.Write(X);w.Write(Y);w.Write(Z);return s.ToArray();
            }
        }
        public static bool TryDecode(byte[] data,out UfoState state){
            state=null;if(data==null||data.Length!=Size)return false;
            try{using(var r=new BinaryReader(new MemoryStream(data))){
                if(r.ReadInt32()!=0x314F4655||r.ReadByte()!=1)return false;
                var p=new UfoState{Flags=r.ReadByte()};if((p.Flags&~15)!=0||r.ReadUInt16()!=0)return false;
                p.Channel=r.ReadUInt64();p.Sender=r.ReadUInt64();p.Sequence=r.ReadUInt32();p.Target=r.ReadUInt64();p.Captor=r.ReadUInt64();p.NativeId=r.ReadInt32();
                p.X=r.ReadSingle();p.Y=r.ReadSingle();p.Z=r.ReadSingle();
                if(p.Channel==0||p.Sender==0||p.Target==p.Sender||p.Captor==p.Sender)return false;
                if((p.Flags&Beam)==0&&p.Target!=0)return false;
                if((p.Flags&Captured)!=0?((p.Flags&Allows)==0||p.Captor==0):p.Captor!=0)return false;
                if((p.Flags&NativeCar)!=0?((p.Flags&Allows)==0||p.NativeId<0):p.NativeId!=-1)return false;
                if((p.Flags&NativeCar)!=0&&(p.Flags&Beam)!=0)return false;
                if(!(Math.Abs(p.X)<=1_000_000&&Math.Abs(p.Y)<=1_000_000&&Math.Abs(p.Z)<=1_000_000))return false;
                state=p;return true;
            }}catch{return false;}
        }
    }
    public static class TractorRules {
        public const float WarpSpeed=425f,ExitSpeed=6f,FollowSpeed=480f,FollowAcceleration=980f;
        public static float WarpClimb(float height)=>(float)Math.Sqrt(125*125+Math.Max(0,2*245*(3200-height)))-125;
        // Slow along the nose near the ceiling. Clamping just Y bends the trajectory.
        public static float ExitFactor(float magnitude)=>magnitude>ExitSpeed?ExitSpeed/magnitude:1f;
        public static float NoseSpeed(float forwardSpeed,float noseY,float height,float dt){
            float limit=noseY>0?Math.Min(WarpSpeed,WarpClimb(height)/noseY):WarpSpeed;
            return Math.Min(limit,Math.Max(0,forwardSpeed)+345f*dt);
        }
        // Preserve fractional frame time at 24 Hz instead of rounding every
        // interval up to a whole frame. Never replay missed sends after a stall.
        public static bool SendDue(float now,bool fast,float idleInterval,ref bool wasFast,ref float due){
            if(fast&&!wasFast)due=now;
            wasFast=fast;
            if(now<due)return false;
            const float interval=1f/24f;
            due=fast?(now-due>=interval?now:due)+interval:now+idleInterval;
            return true;
        }
        public static int BeamDetail(float distance)=>distance<45f?8:distance<130f?5:3;
        public const float Range=50f,MinHeight=2.5f,HoldHeight=7.5f,MaxCaptureSeconds=120f;
        // Allow room for pickup, then match the moving anchor without oscillating.
        public static float Radius(float height)=>4f+Math.Max(0,height)*.30f;
        public static float ClosingSpeed(float distance,float sourceSpeed){
            float max=Math.Min(175f,80f+Math.Abs(sourceSpeed)*.4f);
            float braking=(float)Math.Sqrt(Math.Max(0,2*FollowAcceleration*.68f*distance));
            return Math.Min(max,Math.Min(distance*15f,braking));
        }
        public static float Acceleration(float speed,float sourceSpeed)=>
            speed>sourceSpeed+80f?FollowAcceleration*1.55f:FollowAcceleration;
        public static bool InTransit(float distance,float speed=0)=>distance>=0 &&
            distance<=155f+Math.Min(WarpSpeed,Math.Abs(speed))*.65f;
        public static float Vertical(float input,bool warp,float height){
            if(!warp)return Math.Max(-1f,Math.Min(1f,input))*26f;
            return Math.Min(160f,(float)Math.Sqrt(Math.Max(0f,2*36*(1600-height))));
        }
        public static float Follow(float error,float relativeSpeed){
            return Math.Max(-92f,Math.Min(92f,12f*error+7f*relativeSpeed));
        }
        public static bool InBeam(float height,float horizontal){
            return height>=MinHeight&&height<=Range&&horizontal>=0&&horizontal<=Radius(height);
        }
        public static bool CanCapture(bool optedIn,bool accepted,bool active,bool sourceIsUfo,float height,float horizontal){
            return optedIn&&accepted&&active&&sourceIsUfo&&InBeam(height,horizontal);
        }
        public static float LiftAccel(float error,float relativeSpeed){
            return Math.Max(-20,Math.Min(30,2.1f*error-2.4f*relativeSpeed+9.81f));
        }
    }
}
