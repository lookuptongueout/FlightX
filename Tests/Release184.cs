using DriftFlight;
using DriftFlight.CarX;
using System.Numerics;
using System.Reflection;
using System.IO.Compression;

static class Release184 {
    public static void Run(Assembly asm,Action<bool,string> check){
        foreach(var key in new[]{"an12","f15"}){
            using var file=PackedAsset.Open(asm,"DriftFlight.Deck."+key+"-interior.bin");
            using var r=new BinaryReader(file);
            check(r.ReadInt32()==0x31424143,"Textured interior "+key);
            int tex=r.ReadInt32();
            for(int j=0;j<tex;j++){
                int len=r.ReadInt32();
                if(len<32||len>8000000||r.ReadUInt32()!=0x474e5089)throw new Exception("Invalid cockpit PNG");
                file.Position+=len-4;
            }
            int parts=r.ReadInt32(),tris=0;
            var channels=new HashSet<string>();
            bool clear=true;
            float F()=>(float)BitConverter.UInt16BitsToHalf(r.ReadUInt16());
            for(int i=0;i<parts;i++){
                var name=new string(r.ReadChars(r.ReadByte()));channels.Add(name);
                int image=r.ReadInt32();r.ReadBytes(3);int n=r.ReadInt32();
                if(image< -1||image>=tex||n<3||n>60000||n%3!=0)throw new Exception("Bad textured interior mesh");
                tris+=n/3;
                for(int j=0;j<n;j++){
                    var v=new Vector3(F(),F(),F());var normal=new Vector3(F(),F(),F());
                    var uv=new Vector2(F(),F());
                    if(!(normal.LengthSquared()>.8&&normal.LengthSquared()<1.2&&v.Length()<5&&float.IsFinite(uv.Length())))throw new Exception("Interior vertex "+key);
                    if(name=="shell"&&v.Z>.025f&&Math.Abs(v.X)<.28f*v.Z&&v.Y>-.05f*v.Z&&v.Y<.12f*v.Z)clear=false;
                }
            }
            check(file.Position==file.Length&&tex>=5&&tris>40000&&clear,"Sourced mesh, UVs and central forward clearance "+key+" "+tris);
            check(channels.Contains("lever")&&channels.Contains("post")&&(key!="f15"||channels.Contains("stick")),"Sourced moving parts "+key);
        }
        foreach(var p in FleetCatalog.All.Where(x=>!x.Hover))Wing(asm,p,check);
        foreach(var p in FleetCatalog.All.Where(x=>x.Hover)){
            foreach(bool roll in new[]{false,true}){
                float rate=FlightTuning.Cyclic(p.Ufo,roll,1,p.Turn,225);
                check(rate*9>360&&FlightTuning.Cyclic(p.Ufo,roll,-1,p.Turn,225)==-rate&&FlightTuning.Cyclic(p.Ufo,roll,0,p.Turn,225)==0,
                    "Continuous cyclic rate and reversal "+p.Key+" "+(roll?"roll":"pitch"));
            }
        }
        check(FlightTuning.BarrierName("Invisible_Wall (3)")&&FlightTuning.BarrierName("AirWall")&&!FlightTuning.BarrierName("Concrete wall")&&!FlightTuning.BarrierName("Stairwall")&&!FlightTuning.BarrierName("Building collider"),"Explicit barrier names only");
        check(!TractorRules.InTransit(210)&&TractorRules.InTransit(210,425)&&!TractorRules.InTransit(440,425),"Bounded warp latency window");
        check(FlightTuning.CruiseDrag(85)<.002f*85*85,"Lower high speed drag");
        foreach(float dt in new[]{.01f,.02f,.03333333f}){
            float x=0,v=0,y=0,w=0;bool captured=true;
            var source=new List<(float x,float v)>();
            var passenger=new List<float>();
            for(int j=0;j<8/dt;j++){
                float t=j*dt;
                v+=Math.Clamp((t<3?425:t<5?-425:0)-v,-345*dt,345*dt);
                x+=v*dt;
                source.Add((x,v));passenger.Add(y);
                int lag=(int)Math.Ceiling(.16f/dt);
                var s=source[Math.Max(0,j-lag)];
                float diff=s.x-y;
                float cap=55+90*Math.Min(1,Math.Abs(s.v)/300);
                float goal=Math.Clamp(s.v+Math.Clamp(diff*10,-cap,cap),-TractorRules.FollowSpeed,TractorRules.FollowSpeed);
                w+=Math.Clamp(goal-w,-TractorRules.FollowAcceleration*dt,TractorRules.FollowAcceleration*dt);
                y+=w*dt;
                captured&=TractorRules.InTransit(Math.Abs(x-passenger[Math.Max(0,j-lag)]),v)&&TractorRules.InTransit(Math.Abs(diff),s.v);
            }
            check(captured&&Math.Abs(x-y)<.1,"Warp reversal and stop, simulated 160 ms each way "+dt);
            foreach(var vel in new[]{new Vector2(108,0),new Vector2(0,103),new Vector2(-108,0)}){
                var pos=Vector2.Zero;var dir=Vector2.UnitX;var target=new Vector2(450,0);bool hit=false;
                for(float t=0;t<ArcadeRules.ChaseLife;t+=dt){
                    var offset=target-pos;
                    var aim=offset+vel*ArcadeRules.Lead(offset.Length(),ArcadeRules.ChaseSpeed);
                    float angle=MathF.Atan2(dir.X*aim.Y-dir.Y*aim.X,Vector2.Dot(dir,aim));
                    dir=Vector2.Transform(dir,Matrix3x2.CreateRotation(Math.Clamp(angle,-5.8f*dt,5.8f*dt)));
                    var step=(dir*ArcadeRules.ChaseSpeed-vel)*dt;
                    float lo=0,hi=1;
                    if(FlightTuning.ClipAxis(-offset.X,step.X,ArcadeRules.Fuse,ref lo,ref hi)&&FlightTuning.ClipAxis(-offset.Y,step.Y,ArcadeRules.Fuse,ref lo,ref hi)){hit=true;break;}
                    target+=vel*dt;pos+=dir*ArcadeRules.ChaseSpeed*dt;
                }
                check(hit,"Swept missile intercept "+vel+" step "+dt);
            }
        }
    }
    static void Wing(Assembly asm,AircraftProfile p,Action<bool,string> check){
        var points=new List<Vector3>();Vector3 low,high;
        if(p.Id==0){
            using var r=new BinaryReader(PackedAsset.Open(asm,"DriftFlight.Aircraft.bin"));
            r.ReadBytes(8);r.ReadBytes(r.ReadInt32());
            Add(r.ReadBytes(32*r.ReadInt32()),Vector3.Zero);
            low=points.Aggregate(Vector3.Min);high=points.Aggregate(Vector3.Max);
        }else{
            using var file=PackedAsset.Raw(asm,"DriftFlight.Fleet."+p.Key+".flx");
            using var r=new BinaryReader(new GZipStream(file,CompressionMode.Decompress));
            bool indexed=new string(r.ReadChars(4))=="FLX8";
            Vector3 V()=>new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
            low=V();high=V();r.ReadBytes(76);r.ReadBytes(r.ReadInt32()*16);
            int textures=r.ReadInt32();
            for(int j=0;j<textures;j++){r.ReadBytes(r.ReadInt32());r.ReadBytes(r.ReadInt32());}
            int parts=r.ReadInt32();
            for(int j=0;j<parts;j++){
                r.ReadBytes(r.ReadInt32());int role=r.ReadInt32();r.ReadBytes(20);var pivot=V();r.ReadBytes(12);
                if(r.ReadInt32()!=0)r.ReadBytes(700);
                var bytes=PackedAsset.ReadVertices(r,r.ReadInt32(),indexed);
                if(role==0)Add(bytes,pivot);
            }
        }
        void Add(byte[] b,Vector3 pivot){
            for(int i=0;i<b.Length;i+=32)points.Add(pivot+new Vector3(BitConverter.ToSingle(b,i),BitConverter.ToSingle(b,i+4),BitConverter.ToSingle(b,i+8)));
        }
        var center=(low+high)/2;var extent=(high-low)/2;
        foreach(int side in new[]{-1,1}){
            int loose=0,kept=0;
            foreach(var v in points){
                var a=v-center;
                if(DamageRules.WingCut(side,a.X,a.Z,extent.X)>0)loose++;else kept++;
            }
            check(loose>=3&&kept>=3,"Wing cut splits actual packed hull "+p.Key+" "+side+" vertices "+loose);
        }
    }
}
