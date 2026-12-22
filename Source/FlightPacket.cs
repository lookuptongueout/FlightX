using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
namespace DriftFlight
{
    // Stable, fixed-size transport format. KSL handles the actual transport.
    // The session key is a room/code selector, NOT identity authentication.
    public sealed class FlightPacket
    {
        public const int Size=116;
        public byte Damage,Lights;public bool Warp;
        public const byte Flying=1,Burner=2,Crashed=4,Combat=8,Flaring=16,Vapor=32,NativeMirror=64;
        public ulong Channel,Sender;
        public uint Sequence;
        public ushort AircraftId;
        public int NativeId=-1; // room-scoped native player ID only, not an account ID
        public byte Flags;
        // xyz, xyzw quaternion, xyz velocity, RPM, gear, pitch, roll, yaw, health, speed, throttle, engine state, airbrake.
        public readonly float[] V=new float[20];
        public static ulong ChannelFor(string room,string code){
            using(var sha=SHA256.Create())return BitConverter.ToUInt64(sha.ComputeHash(Encoding.UTF8.GetBytes(room+"\n"+code.Trim())),0);
        }
        public byte[] Encode(){
            using(var stream=new MemoryStream(Size))using(var w=new BinaryWriter(stream)){
                w.Write(0x37464C44);w.Write((byte)6);w.Write(Flags);w.Write(AircraftId);w.Write(Channel);w.Write(Sender);w.Write(Sequence);w.Write(NativeId);
                foreach(float v in V)w.Write(v);w.Write(Damage);w.Write(Lights);w.Write(Warp);w.Write((byte)0);return stream.ToArray();
            }
        }
        public static bool Newer(uint a,uint b)=>unchecked((int)(a-b))>0;
        public static bool TryDecode(byte[] data,out FlightPacket p){
            p=null;if(data==null||data.Length!=Size)return false;
            try{
                using(var r=new BinaryReader(new MemoryStream(data))){
                    if(r.ReadInt32()!=0x37464C44||r.ReadByte()!=6)return false;
                    var v=new FlightPacket{Flags=r.ReadByte()};v.AircraftId=r.ReadUInt16();if((v.Flags&~127)!=0||!FleetCatalog.Valid(v.AircraftId))return false;
                    v.Channel=r.ReadUInt64();v.Sender=r.ReadUInt64();v.Sequence=r.ReadUInt32();v.NativeId=r.ReadInt32();if((v.Flags&NativeMirror)!=0&&((v.Flags&Flying)==0||v.NativeId<0))return false;if(v.Channel==0||v.Sender==0)return false;
                    for(int i=0;i<20;i++){float f=r.ReadSingle();if(float.IsNaN(f)||float.IsInfinity(f))return false;v.V[i]=f;}
                    v.Damage=r.ReadByte();v.Lights=r.ReadByte();byte warp=r.ReadByte();
                    if(v.Damage>31||v.Lights>15||warp>1||r.ReadByte()!=0)return false;
                    v.Warp=warp!=0;if(v.Warp&&!FleetCatalog.Get(v.AircraftId).Ufo)return false;
                    if((v.Flags&Flying)!=0){
                        for(int i=0;i<3;i++)if(Math.Abs(v.V[i])>1_000_000)return false;
                        float q=0;for(int i=3;i<7;i++)q+=v.V[i]*v.V[i];if(q<.75f||q>1.25f)return false;
                        for(int i=7;i<10;i++)if(Math.Abs(v.V[i])>490)return false;
                        for(int i=10;i<=11;i++)if(v.V[i]<0||v.V[i]>1)return false;
                        for(int i=12;i<=14;i++)if(Math.Abs(v.V[i])>1.01f)return false;
                        if(v.V[15]<0||v.V[15]>1||v.V[16]<0||v.V[16]>1800)return false;
                        if(v.V[17]<0||v.V[17]>1||v.V[18]<0||v.V[18]>3||v.V[18]!=(int)v.V[18]||v.V[19]!=0&&v.V[19]!=1)return false;
                    }
                    p=v;return true;
                }
            }catch{return false;}
        }
    }
}
