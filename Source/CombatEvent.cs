using System;
using System.IO;
namespace DriftFlight
{
    // Fictional game event. No network-authoritative hit or damage commands.
    public sealed class CombatEvent
    {
        public const int Size=60;
        public const byte Missile=1,Gun=2,Flare=3,Bomb=4,Rocket=5,CarMissile=6;
        public static bool Guided(byte kind)=>kind==Missile||kind==CarMissile;
        public static bool Explosive(byte kind)=>Guided(kind)||kind==Rocket;
        public static ulong CarKey(int id)=>id<0||id==int.MaxValue?0:0x8000000000000000UL|(uint)id;
        public ulong Channel,Sender,Target;
        public uint Sequence;
        public byte Kind;
        public readonly float[] V=new float[6];
        public byte[] Encode(){
            using(var s=new MemoryStream(Size))using(var w=new BinaryWriter(s)){
                w.Write(0x37434644);w.Write((byte)1);w.Write(Kind);w.Write((ushort)0);
                w.Write(Channel);w.Write(Sender);w.Write(Target);w.Write(Sequence);
                foreach(float f in V)w.Write(f);return s.ToArray();
            }
        }
        public static bool TryDecode(byte[] data,out CombatEvent ev){
            ev=null;if(data==null||data.Length!=Size)return false;
            try{
                using(var r=new BinaryReader(new MemoryStream(data))){
                    if(r.ReadInt32()!=0x37434644||r.ReadByte()!=1)return false;
                    var p=new CombatEvent{Kind=r.ReadByte()};if(p.Kind<1||p.Kind>CarMissile||r.ReadUInt16()!=0)return false;
                    p.Channel=r.ReadUInt64();p.Sender=r.ReadUInt64();p.Target=r.ReadUInt64();p.Sequence=r.ReadUInt32();
                    if(p.Channel==0||p.Sender==0||p.Sender==p.Target||(p.Kind==Missile?p.Target==0:p.Kind!=CarMissile&&p.Target!=0))return false;
                    if(p.Kind==Missile&&p.Target>0x3FFFFFFFFFFFFFFFUL)return false;
                    if(p.Kind==CarMissile&&p.Target!=0&&p.Target!=CarKey((int)(p.Target&0x7fffffff)))return false;
                    for(int i=0;i<6;i++){float f=r.ReadSingle();if(float.IsNaN(f)||float.IsInfinity(f))return false;p.V[i]=f;}
                    for(int i=0;i<3;i++)if(Math.Abs(p.V[i])>1_000_000)return false;
                    float mag=p.V[3]*p.V[3]+p.V[4]*p.V[4]+p.V[5]*p.V[5];if(p.Kind==Bomb?mag>175f*175f:mag<.85f||mag>1.15f)return false;
                    ev=p;return true;
                }
            }catch{return false;}
        }
    }
    // Different event kinds can arrive out of send order on the same channel.
    internal static class DamageRules {
        internal static float WingCut(float side,float x,float z,float extent)=>
            side*x-extent*.52f+.142f*(float)Math.Sin(27*z);
        // Engine, port, starboard, tail, body. Coordinates normalized by half-extents.
        internal static int Zone(float x,float z,bool rotor,bool ufo){
            if(ufo)return 4;
            if(rotor)return z<-.37f?3:z<.44f?0:4;
            if(z<-.54f&&Math.Abs(x)>.135f&&Math.Abs(x)<.55f)return 3;
            if(Math.Abs(x)>.39f)return x<0?1:2;
            return z<.08f?0:4;
        }
    }
    public sealed class CombatHistory {
        readonly uint[] seq=new uint[CombatEvent.CarMissile+1];
        readonly bool[] seen=new bool[CombatEvent.CarMissile+1];
        public bool Fresh(byte kind,uint number)=>kind>=1&&kind<=CombatEvent.CarMissile&&(!seen[kind]||FlightPacket.Newer(number,seq[kind]));
        public void Commit(byte kind,uint number){seen[kind]=true;seq[kind]=number;}
    }
    // A held trigger must be released before firing a newly selected weapon.
    internal sealed class PlaneWeapons {
        public enum Action { None, Switched, Gun, Launch }
        public bool Missile{get;private set;}
        bool held,blocked;
        public void Stop(){blocked=true;held=false;}
        public void Reset(){Missile=false;Stop();}
        public Action Step(bool fire,bool swap){
            if(swap){Missile=!Missile;blocked=held=fire;return Action.Switched;}
            if(!fire){blocked=held=false;return Action.None;}
            if(blocked)return Action.None;
            bool first=!held;
            held=true;
            return !Missile?Action.Gun:first?Action.Launch:Action.None;
        }
    }

    // Acquire by distance, cycle by stable ID so moving targets cannot reorder the list.
    internal struct LockCandidates {
        readonly ulong current;
        ulong nearest,first,after;
        float best;
        public LockCandidates(ulong current){
            this.current=current;nearest=first=after=0;best=460f*460f;
        }
        public void Consider(ulong id,float distanceSquared,float forward,bool eligible){
            if(id==0||!eligible||forward<=.30f||!(distanceSquared>=0&&distanceSquared<460f*460f))return;
            if(ArcadeRules.Nearer(distanceSquared,best,true)){nearest=id;best=distanceSquared;}
            if(first==0||id<first)first=id;
            if(id>current&&(after==0||id<after))after=id;
        }
        public ulong Pick()=>current==0?nearest:after!=0?after:first;
    }
    public static class WeaponReadout
    {
        public const int BombsMax=24;
        public static int Alert(int count,int capacity)=>count<=0?2:count*4<=capacity?1:0;
        public static string Mode(int mode)=>mode==0?"Single":mode==1?"Salvo":mode==2?"Full salvo":"Ripple";
    }
    public sealed class ArcadeInventory
    {
        public const int MissilesMax=6,GunMax=250,RocketsMax=64,FlaresMax=48;
        public int Missiles{get;private set;}=MissilesMax;
        public int Rockets{get;private set;}=RocketsMax;
        public int Gun{get;private set;}=GunMax;
        public int Flares{get;private set;}=FlaresMax;
        public void Rearm(){Rockets=RocketsMax;Missiles=MissilesMax;Gun=GunMax;Flares=FlaresMax;}
        public bool Spend(byte kind){
            switch(kind){case CombatEvent.Missile:if(Missiles<=0)return false;Missiles--;return true;
                case CombatEvent.Rocket:if(Rockets<=0)return false;Rockets--;return true;
                case CombatEvent.Gun:if(Gun<=0)return false;Gun--;return true;
                case CombatEvent.Flare:if(Flares<=0)return false;Flares--;return true;default:return false;}
        }
        public bool Available(byte kind)=>kind==CombatEvent.Rocket?Rockets>0:kind==CombatEvent.Missile?Missiles>0:kind==CombatEvent.Gun?Gun>0:kind==CombatEvent.Flare&&Flares>0;
    }
    public static class ArcadeRules
    {
        public const float ChaseSpeed=195f,ChaseLife=6.4f,Fuse=2.15f;
        public const float GunInterval=.14f/1.6f,RocketInterval=.16f,RocketSpeed=245f,RocketLife=2.25f;
        // Carry fractional frame time, without replaying a backlog after a stall.
        public static float NextShot(float now,float due,float interval)=>(now-due>=interval?now:due)+interval;
        public static float Damage(byte kind)=>kind==CombatEvent.Missile?MissileDamage:kind==CombatEvent.Rocket?RocketDamage:kind==CombatEvent.Gun?GunDamage:0;
        public static bool ValidWeapon(byte kind,AircraftProfile profile){
            if(kind==CombatEvent.Rocket)return profile.Rotor&&profile.Armed;
            if(kind==CombatEvent.Gun)return profile.Ufo||profile.MissilePlane;
            if(CombatEvent.Guided(kind))return profile.Armed;
            return kind==CombatEvent.Flare&&(profile.Countermeasures||profile.Ufo);
        }
        // Relative motion across a simulation tick, expressed in hull-local axes.
        // Keep an earlier scenery hit ahead of a later aircraft hit.
        public static bool HullEntry(float x,float y,float z,float dx,float dy,float dz,
            float width,float height,float depth,float padding,float nearest,out float enter){
            enter=0;float exit=1;
            return FlightTuning.ClipAxis(x,dx,width+padding,ref enter,ref exit)&&
                FlightTuning.ClipAxis(y,dy,height+padding,ref enter,ref exit)&&
                FlightTuning.ClipAxis(z,dz,depth+padding,ref enter,ref exit)&&enter<nearest;
        }
        public static float Lead(float distance,float speed)=>Math.Min(1.65f,distance/Math.Max(1,speed));
        public const float LockSeconds=.85f,FlareSeconds=2.3f,FlareInterval=.13f,MissileDamage=.34f,GunDamage=.10f,RocketDamage=.25f;
        public static float Blast(float distance,bool bothOptedIn){
            if(!bothOptedIn||!(distance>=0&&distance<56f))return 0;
            return Math.Min(1,(56f-distance)/44f);
        }
        public static bool Nearer(float distanceSquared,float best,bool eligible)=>eligible&&distanceSquared>=0&&distanceSquared<best;
        public static float LockStep(float old,float dt,bool eligible){
            if(!eligible)return 0;
            return Math.Max(0,Math.Min(1,old+Math.Max(0,dt)/LockSeconds));
        }
        public static bool Deflect(bool targetAvailable,bool gameFlareActive)=>!targetAvailable||gameFlareActive;
        public static bool AcceptLocalDamage(bool localConsents,bool sourceConsents,bool sourceIsSelf)=>localConsents&&sourceConsents&&!sourceIsSelf;
        public static float Integrity(float old,float damage){
            if(float.IsNaN(damage)||float.IsInfinity(damage)||damage<0)return old;
            return old-damage<=.000001f?0:Math.Min(1,old-damage);
        }
    }
}
