using DriftFlight;
using DriftFlight.CarX;
using System.Numerics;
using System.Reflection;

static class Release182 {
    public static void Run(Assembly asm,Action<bool,string> check){
        const float earth=9.81f;
        foreach(float step in new[]{1f/30,1f/50,1f/100}){
            check(Math.Abs(FlightTuning.NormalG(0,-earth,earth,step)-1)<.001,"Level or parked +1 G "+step);
            check(Math.Abs(FlightTuning.NormalG(-earth*step,-earth,earth,step))<.001,"Free fall 0 G "+step);
            check(Math.Abs(FlightTuning.NormalG(0,earth,earth,step)+1)<.001,"Inverted level -1 G "+step);
            check(Math.Abs(FlightTuning.NormalG(2*earth*step,-earth,earth,step)-3)<.001,"Pull-up +3 G "+step);
            check(Math.Abs(FlightTuning.NormalG(2*earth*step,0,earth,step)-2)<.001,"Sideways bank +2 G "+step);
            float load=1;
            for(int i=0;i<(int)Math.Round(1/step);i++)load=FlightTuning.SmoothG(load,5,step);
            check(Math.Abs(load-4.996)<.001,"Frame-independent G filter "+step);
        }
        check(FlightTuning.WarnG(-2)&&FlightTuning.WarnG(4)&&!FlightTuning.WarnG(1),"Signed G warning thresholds");
        check(FlightTuning.FormatG(2.34f)=="+2.3 G"&&FlightTuning.FormatG(-1.04f)=="-1.0 G"&&FlightTuning.FormatG(.01f)=="0.0 G","G readout sign and rounding");
        check(FlightTuning.ExcessiveG(-3)&&FlightTuning.ExcessiveG(7)&&!FlightTuning.ExcessiveG(-2.99f)&&!FlightTuning.ExcessiveG(6.99f),"Red thresholds for excessive positive and negative G");
        var decks=new HashSet<string>();
        foreach(var profile in FleetCatalog.All.Where(p=>!p.Ufo&&p.Id!=0)){
            using var stream=PackedAsset.Open(asm,"DriftFlight.Deck."+profile.Key+".bin");
            using var reader=new BinaryReader(stream);
            check(reader.ReadInt32()==0x31445846,"3D cabin signature "+profile.Key);
            var parts=new HashSet<string>();
            int count=reader.ReadInt32();bool clear=true;int triangles=0;
            float F()=>(float)BitConverter.UInt16BitsToHalf(reader.ReadUInt16());
            for(int i=0;i<count;i++){
                var name=new string(reader.ReadChars(reader.ReadByte()));parts.Add(name);
                var p=new Vector3(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
                reader.ReadBytes(3);int n=reader.ReadInt32();
                if(n<3||n>60000||n%3!=0)throw new Exception("Cabin triangle list");
                triangles+=n/3;
                for(int k=0;k<n;k++){
                    var v=new Vector3(F(),F(),F())+p;
                    var normal=new Vector3(F(),F(),F());
                    if(!(normal.LengthSquared()>.8f&&normal.LengthSquared()<1.2f&&v.Length()<4))throw new Exception(profile.Key+" "+name+" mesh record");
                    if(name=="shell"&&v.Z>.025f&&Math.Abs(v.X)<=.4f*v.Z&&v.Y>-.06f*v.Z)clear=false;
                }
            }
            check(stream.Position==stream.Length&&triangles>15000&&clear,"3D instrument assembly below central sightline "+profile.Key);
            check(new[]{"stick","lever","pedal1","pedal-1","post"}.All(parts.Contains),"Control joints "+profile.Key);
            check(decks.Add(string.Join("/",parts)+"_"+triangles),"Distinct deck geometry "+profile.Key);
        }
        using(var plume=PackedAsset.Open(asm,"DriftFlight.Plume.bin")){
            var bytes=new byte[512*768*8];plume.ReadExactly(bytes);
            for(int i=0;i<6;i++){
                int active=0;
                for(int j=i*512*256*4+3;j<(i+1)*512*256*4;j+=4)if(bytes[j]>0)active++;
                check(active>3000&&active<100000,"Nonempty volumetric density stack "+i);
            }
        }
        check(FleetCatalog.All.Count(p=>p.Rotor)==5&&FleetCatalog.Get(26).Key=="mh6"&&!FleetCatalog.Get(26).Armed,"Helicopter roster and utility variant");
        foreach(var profile in FleetCatalog.All.Where(p=>p.Rotor)){
            using var file=PackedAsset.Raw(asm,"DriftFlight.Fleet."+profile.Key+".flx");
            using var r=new BinaryReader(new System.IO.Compression.GZipStream(file,System.IO.Compression.CompressionMode.Decompress));
            bool indexed=new string(r.ReadChars(4))=="FLX8";
            r.ReadBytes(36);var wheel=new Vector3[3];
            for(int j=0;j<3;j++){
                wheel[j]=new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
                wheel[j].Y-=r.ReadSingle();
            }
            check(wheel[0].Z>0&&wheel[1].Z<0&&wheel[1].X<0&&wheel[2].X>0&&wheel.All(w=>Math.Abs(w.Y-wheel[0].Y)<.001f&&w.Y<0),"Level tricycle or skid support "+profile.Key);
            r.ReadBytes(16);r.ReadBytes(r.ReadInt32()*16);
            if(r.ReadInt32()!=0)throw new Exception("Unexpected rotor texture");
            int parts=r.ReadInt32();var rotors=new HashSet<string>();
            for(int i=0;i<parts;i++){
                var name=new string(r.ReadChars(r.ReadInt32()));int role=r.ReadInt32();r.ReadBytes(44);
                if(r.ReadInt32()!=0)r.ReadBytes(700);
                if(role==5)rotors.Add(name);
                PackedAsset.ReadVertices(r,r.ReadInt32(),indexed);
            }
            check(rotors.SetEquals(new[]{"main",profile.Key=="ka52"?"counter":"tail"}),"Independent rotor pivots "+profile.Key);
        }
        check(DamageRules.Zone(-.7f,0,false,false)==1&&DamageRules.Zone(.7f,0,false,false)==2,"Separate wing hit regions");
        check(DamageRules.Zone(.18f,-.8f,false,false)==3&&DamageRules.Zone(0,-.8f,false,false)==0&&DamageRules.Zone(0,.8f,false,false)==4,"Tail, engine and forward hull");
        var p182=new FlightPacket{AircraftId=22,Flags=FlightPacket.Flying,Sender=30,Channel=22,Lights=15,Damage=17,Warp=true};
        p182.V[6]=1;p182.V[7]=TractorRules.WarpSpeed;p182.V[16]=TractorRules.WarpSpeed*3.6f;
        check(FlightPacket.TryDecode(p182.Encode(),out var got)&&got.Damage==17&&got.Warp&&got.Lights==15,"Full warp replication");
        foreach(var i in new[]{112,113,114,115}){
            var packet=p182.Encode();packet[i]=255;
            check(!FlightPacket.TryDecode(packet,out _),"Reject malformed systems field "+i);
        }
        p182.AircraftId=23;check(!FlightPacket.TryDecode(p182.Encode(),out _),"Reject helicopter warp");
        check(TractorRules.WarpClimb(3201)==0&&TractorRules.WarpClimb(1500)>425,"Warp altitude taper");
        foreach(float dt in new[]{.01f,.02f,.03333f}){
            float y=0,v=0,cargo=-7.5f,speed=0,peak=0,error=0;
            for(float t=0;t<13;t+=dt){
                float target=Math.Min(TractorRules.WarpSpeed,TractorRules.WarpClimb(y));
                v+=Math.Clamp((target-v)*6.5f,-340,340)*dt;
                float delta=Math.Clamp(v+SyncRules.FollowCorrection(y-7.5f-cargo),-TractorRules.FollowSpeed,TractorRules.FollowSpeed)-speed;
                speed+=Math.Clamp(delta,-TractorRules.FollowAcceleration*dt,TractorRules.FollowAcceleration*dt);
                y+=v*dt;cargo+=speed*dt;peak=Math.Max(v,peak);error=Math.Max(error,Math.Abs(y-7.5f-cargo));
            }
            check(peak>420&&error<1&&Math.Abs(y-3200)<.2f&&Math.Abs(v)<.5,$"Warp and carry through acceleration and braking {dt} peak {peak} error {error} height {y} end {v}");
        }
    }
}
