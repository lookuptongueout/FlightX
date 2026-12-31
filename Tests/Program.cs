using DriftFlight;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
static void Require(bool ok, string label) {if(!ok)throw new Exception(label);Console.WriteLine("PASS: "+label);}
Require(FlightTuning.LiftRatio(true,1,1,0)>2.05f,"Saucer liftoff margin.");
Require(FlightTuning.LiftRatio(true,0,1,0)==0&&Math.Abs(FlightTuning.LiftRatio(true,.6f,1,0)-1)<.001f,"Saucer neutral and hover trim preserved.");
Require(FlightTuning.Cyclic(true,false,1,1,0)>0&&FlightTuning.Cyclic(true,true,1,1,0)>0,"Saucer responds at zero airspeed.");
Require(CrewStation.For("tu22").Y<-.24f&&CrewStation.For("tu22").Y>-.43f,"Blinder eye between roof and instruments.");
Require(CrewStation.For("c130j").Z<7.84f,"Hercules eye is aft of the pilot yoke.");
Require(!FleetCatalog.All.Single(p=>p.Key=="tu95").NoseCamera&&CrewStation.For("tu95").Z<10.8f,"Bear uses the flight deck.");
var havoc=FleetCatalog.Get(24);
Require(havoc.Key=="mi28"&&havoc.Name=="Mi-28N Havoc"&&havoc.Imported&&havoc.FixedGear&&havoc.Rotor&&havoc.Armed&&!havoc.NoseCamera&&FleetCatalog.All.All(p=>p.Key!="mi24"),"Saved Hind slot selects the fixed-gear Mi-28N with cockpit.");
EngineSpool e=new();
Require(e.Mode==EngineSpool.State.Off && e.Rpm==0, "Cold start is off.");
e.Toggle();e.AdjustThrottle(1);
Require(e.Throttle==0&&!e.Ready,"Throttle interlock while starting.");
for(int i=0;i<245;i++) e.Step(.02f);
Require(!e.Ready&&e.Rpm>0,"Not ready at 4.9 seconds.");
for(int i=0;i<10;i++)e.Step(.02f);
Require(e.Ready&&Math.Abs(e.Rpm-EngineSpool.IdleRpm)<.001,"Ready at approximately 5 seconds.");
e.AdjustThrottle(1f);e.Step(.02f);
Require(e.Rpm<.4f,"Spool does not jump instantly.");
for(int i=0;i<400;i++)e.Step(.02f);
Require(e.Power>.95f&&e.Throttle==1f,"Throttle persists and engine spools up.");
e.Toggle();for(int i=0;i<400;i++)e.Step(.02f);
Require(e.Mode==EngineSpool.State.Off&&e.Rpm==0,"Shutdown spools down.");

e.Toggle();for(int i=0;i<260;i++)e.Step(.02f);
e.Toggle();for(int i=0;i<50;i++)e.Step(.02f);
Require(e.Mode==EngineSpool.State.Stopping&&e.Rpm>0.15f&&e.Rpm<EngineSpool.IdleRpm,"Idle shutdown takes multiple seconds.");
for(int i=0;i<160;i++)e.Step(.02f);
Require(e.Mode==EngineSpool.State.Off&&e.Rpm==0,"Idle shutdown reaches zero at four seconds.");
e.Toggle(); for(int i=0;i<260;i++)e.Step(.02f);
e.AdjustThrottle(.85f);e.CutThrottle();Require(e.Throttle==0&&e.Ready,"Reset clears throttle while retaining a running engine.");
e.Fail();Require(e.Mode==EngineSpool.State.Off&&e.Throttle==0&&e.Rpm==0,"Crash disables engine immediately.");
Require(FlightTuning.Axis(.05f,.15f,1)==0,"Controller deadzone.");
Require(FlightTuning.Axis(-1,.15f,1)==-1&&FlightTuning.Axis(1,.15f,1)==1,"Controller full range.");
Require(FlightTuning.Axis(.50f,.15f,.5f)>0&&FlightTuning.Axis(.50f,.15f,.5f)<.5f,"Controller sensitivity.");
Require(FlightTuning.ImpactDamage(10,false)==0&&FlightTuning.ImpactDamage(50,false)==1,"Minor contact and major impact.");
Require(FlightTuning.ImpactDamage(4,true)==0&&FlightTuning.ImpactDamage(20,true)==.25f&&FlightTuning.ImpactDamage(35,true)==1,"Belly landing damage.");
Require(FlightTuning.ImpactDamage(30,false)==.25f,"Non-fatal medium hit.");
Require(FlightTuning.SceneryDamage(10,false)==0&&FlightTuning.SceneryDamage(45,false)==1&&FlightTuning.SceneryDamage(30,false)>.25f&&FlightTuning.SceneryDamage(4,true)==0,"Harder head-on impacts, soft touchdown unaffected");
Require(FlightTuning.HoldRotorHeading(true,false,false,0)&&FlightTuning.HoldRotorHeading(true,true,true,0)&&!FlightTuning.HoldRotorHeading(false,false,false,0)&&!FlightTuning.HoldRotorHeading(true,true,false,0),"Parked rotor yaw releases on power and unpark or liftoff");
Require(FlightTuning.WingLift(0)==1&&FlightTuning.WingLift(2)<.5f&&FlightTuning.WingLift(6)<.2f,"Wing loss reduces lift progressively");
Require(FlightTuning.WingRoll(2,100,1)<0&&FlightTuning.WingRoll(4,-100,1)>0&&FlightTuning.WingRoll(6,0,1)==0&&FlightTuning.WingRoll(0,105,1)==105,"Asymmetric roll toward missing wing and intact control");
foreach(float dt in new[]{.01f,.02f,.033f}){
    float pos=-35,vel=0,anchor=0,worst=0;
    for(float t=0;t<6;t+=dt){
        float speed=t<1?0:t<3?Math.Min(425,(t-1)*345):0;
        float delta=anchor-pos;
        float goal=Math.Clamp(speed+Math.Sign(delta)*TractorRules.ClosingSpeed(Math.Abs(delta),speed),-480,480);
        float cap=dt*TractorRules.Acceleration(Math.Abs(vel),speed);
        vel+=Math.Clamp(goal-vel,-cap,cap);
        pos+=vel*dt;anchor+=speed*dt;
        worst=Math.Max(worst,Math.Abs(anchor-pos));
        if(t>.9f&&t<1)Require(Math.Abs(anchor-pos)<.15f,"Tractor pickup settles "+dt);
    }
    Require(worst<85&&Math.Abs(anchor-pos)<.1f&&Math.Abs(vel)<.15f,"Tractor grip during warp and stop "+dt);
}
foreach(string lamp in new[]{"streetlantern_lod2","la_streetlight","spb_lamppost_riverside_lod1","lampost_v2","light_pole","parking_streetlight_double","lantern_big_single","Fiorano_Lanterns_3"})
    Require(FlightTuning.LightPoleName(lamp),"Ignore light fixture "+lamp);
foreach(string solid in new[]{"electric_pole_wood","windpole","traffic_signal","streetlight_wall","road","tree","bridge","spotlight"})
    Require(!FlightTuning.LightPoleName(solid),"Keep solid "+solid);
Require(!SyncRules.Spectating(false,true,true)&&!SyncRules.Spectating(true,false,false)
    &&SyncRules.Spectating(true,false,true)&&SyncRules.Spectating(true,true,false),
    "Online spectator handoff for native watch UI and remote target, restoring on local target.");
Require(FleetCatalog.All.Where(a=>PlaneControls.Applies(a.Id)).Select(a=>a.Key).SequenceEqual(
    "f15 a10 f16 f22 c130j kc135 b1 b2 su27 mig29 su25 su57 an12 il76 il78 tu160 tu22 tu95 c172 c208 spitfire".Split()),
    "Control rig scope excludes F-35, helicopters, UFO and Halo.");
Require(SyncRules.SpectatorAnchor(true,false,.1f,44,235)&&!SyncRules.SpectatorAnchor(false,false,.1f,44,235)
    &&!SyncRules.SpectatorAnchor(true,true,.1f,44,235)&&!SyncRules.SpectatorAnchor(true,false,.6f,44,235)
    &&!SyncRules.SpectatorAnchor(true,false,.1f,400,235),"Spectator requires a fresh confirmed target on the same track.");
Require(FlightTuning.LowSpeedLift(20)<FlightTuning.LowSpeedLift(48)&&FlightTuning.LowSpeedLift(100)==1,"Low-speed lift loss preserves tested normal flight.");

ulong channel=FlightPacket.ChannelFor("RoomA","flightcode");
Require(channel==FlightPacket.ChannelFor("RoomA"," flightcode ")&&channel!=FlightPacket.ChannelFor("RoomB","flightcode"),"Private room/code channel isolation.");
Require(FlightPacket.ChannelFor("RoomA","")!=FlightPacket.ChannelFor("RoomB",""),"Room isolation without manual group code.");
var packet=new FlightPacket{Channel=channel,Sender=23,Sequence=42,Flags=(byte)(FlightPacket.Flying|FlightPacket.Burner)};
packet.V[0]=100;packet.V[1]=50;packet.V[2]=-100;packet.V[6]=1;packet.V[7]=12;packet.V[10]=.55f;packet.V[11]=1;packet.V[12]=.5f;packet.V[15]=.9f;packet.V[16]=43;
var wire=packet.Encode();
Require(wire.Length==FlightPacket.Size&&FlightPacket.TryDecode(wire,out var decoded)&&decoded.Sequence==42&&decoded.Sender==23&&decoded.V[10]==.55f,"Aircraft packet roundtrip.");
Require(!FlightPacket.TryDecode(wire[..(wire.Length-1)],out _)&&!FlightPacket.TryDecode(new byte[256],out _),"Reject truncated/oversized payload.");
var corrupt=(byte[])wire.Clone();corrupt[0]^=255;Require(!FlightPacket.TryDecode(corrupt,out _),"Reject bad protocol magic.");
packet.V[1]=float.NaN;Require(!FlightPacket.TryDecode(packet.Encode(),out _),"Reject nonfinite aircraft coordinates.");
packet.V[1]=50;packet.V[6]=0;Require(!FlightPacket.TryDecode(packet.Encode(),out _),"Reject invalid aircraft rotation.");
packet.V[6]=1;packet.V[11]=2;Require(!FlightPacket.TryDecode(packet.Encode(),out _),"Reject invalid gear state.");
packet.V[11]=1;packet.V[15]=-1;Require(!FlightPacket.TryDecode(packet.Encode(),out _),"Reject invalid integrity.");
Require(FlightPacket.Newer(43,42)&&!FlightPacket.Newer(42,42)&&!FlightPacket.Newer(41,42)&&FlightPacket.Newer(0,uint.MaxValue),"Packet sequence rejects replay and handles wrap.");
packet.Flags=0;packet.V[15]=0;Require(FlightPacket.TryDecode(packet.Encode(),out _),"Idle peer packet roundtrip.");

// v0.7 arcade combat state and wire protocol (no game executable needed).
var arms=new ArcadeInventory();
Require(arms.Missiles==6&&arms.Gun==250&&arms.Rockets==64&&arms.Flares==48,"Initial fictional loadout.");
for(int i=0;i<ArcadeInventory.MissilesMax;i++)Require(arms.Spend(CombatEvent.Missile),"Missile inventory decrement "+i);
Require(!arms.Spend(CombatEvent.Missile)&&arms.Missiles==0,"Reject empty missile launch.");
for(int i=0;i<ArcadeInventory.GunMax;i++){if(!arms.Spend(CombatEvent.Gun))throw new Exception("Gun inventory");}
Require(!arms.Spend(CombatEvent.Gun)&&arms.Gun==0,"Gun exhaustion.");
for(int i=0;i<64;i++)Require(arms.Spend(CombatEvent.Rocket),"Unguided rocket "+i);
Require(!arms.Spend(CombatEvent.Rocket)&&arms.Rockets==0,"No extra rocket after 64");
foreach(float hz in new[]{30f,50f,60f,120f}){
    float due=0;int fired=0;
    for(int frame=0;frame<14*hz;frame++){
        float now=frame/hz;
        if(now<due)continue;
        fired++;due=ArcadeRules.NextShot(now,due,ArcadeRules.GunInterval);
    }
    Require(fired==160,"Gun and laser cadence at "+hz+" Hz, 160 shots in 14 seconds");
}
Require(ArcadeRules.NextShot(10,1,.1f)>10,"No fire backlog");
foreach(byte kind in new[]{CombatEvent.Rocket,CombatEvent.Gun}){
    float health=1;int hits=kind==CombatEvent.Rocket?4:10;
    for(int i=1;i<=hits;i++){
        health=ArcadeRules.Integrity(health,ArcadeRules.Damage(kind));
        Require((health==0)==(hits==i),"Damage and final shot "+kind+" / "+i);
    }
}
Require(ArcadeRules.Damage(CombatEvent.CarMissile)==0&&ArcadeRules.Damage(CombatEvent.Flare)==0,"No damage from cosmetic or countermeasure effects");
foreach(var profile in FleetCatalog.All){
    Require(ArcadeRules.ValidWeapon(CombatEvent.Rocket,profile)==(profile.Armed&&profile.Rotor),"Rockets limited to armed helicopters "+profile.Key);
    Require(ArcadeRules.ValidWeapon(CombatEvent.Gun,profile)==(profile.MissilePlane||profile.Ufo),"Gun and laser validation "+profile.Key);
}
for(int i=0;i<ArcadeInventory.FlaresMax;i++){if(!arms.Spend(CombatEvent.Flare))throw new Exception("Flares inventory");}
Require(!arms.Spend(CombatEvent.Flare)&&arms.Flares==0,"Countermeasure exhaustion.");
arms.Rearm();Require(arms.Missiles==6&&arms.Gun==250&&arms.Rockets==64&&arms.Flares==48,"Ground/reset rearm.");
// Different input devices share the same weapon state and target ordering.
{
    var weapons=new PlaneWeapons();
    Require(weapons.Step(true,false)==PlaneWeapons.Action.Gun&&weapons.Step(true,false)==PlaneWeapons.Action.Gun,"Hold for sustained cannon fire");
    Require(weapons.Step(true,true)==PlaneWeapons.Action.Switched&&weapons.Missile&&weapons.Step(true,false)==PlaneWeapons.Action.None,"Switching with trigger down cannot launch");
    weapons.Step(false,false);
    Require(weapons.Step(true,false)==PlaneWeapons.Action.Launch&&weapons.Step(true,false)==PlaneWeapons.Action.None,"One launch per fresh press");
    weapons.Stop();Require(weapons.Step(true,false)==PlaneWeapons.Action.None,"Menu exit requires a fresh trigger press");
    weapons.Step(false,false);weapons.Step(false,true);
    Require(!weapons.Missile&&weapons.Step(true,false)==PlaneWeapons.Action.Gun,"Switch back to gun");
    weapons.Reset();Require(!weapons.Missile,"Aircraft reset starts with gun");
    ulong Pick(ulong current){
        var candidates=new LockCandidates(current);
        candidates.Consider(19,400,.9f,true);candidates.Consider(3,300,.7f,true);candidates.Consider(6,64,.8f,true);
        candidates.Consider(7,1,.2f,true);candidates.Consider(8,460*460,.8f,true);candidates.Consider(9,10,1,false);
        return candidates.Pick();
    }
    Require(Pick(0)==6&&Pick(6)==19&&Pick(19)==3&&Pick(3)==6,"Nearest first, cycle valid targets and wrap");
    Require(Pick(7)==19,"Cycle past a target that left the lock area");
    var single=new LockCandidates(ulong.MaxValue);
    Require(single.Pick()==0,"No target available");
    single.Consider(ulong.MaxValue,200,1,true);
    Require(single.Pick()==ulong.MaxValue,"Single practice target keeps its lock");
    foreach(var profile in FleetCatalog.All)
        Require(profile.CanCycleTargets==(profile.Armed&&!profile.Ufo&&!profile.Bomber),"Target cycling scope "+profile.Key);
    foreach(var profile in FleetCatalog.All)
        Require(profile.MissilePlane==(profile.Armed&&!profile.Rotor&&!profile.Ufo&&!profile.Bomber),"Weapon selector scope "+profile.Key);
}
float prog=0;for(int i=0;i<30;i++)prog=ArcadeRules.LockStep(prog,.02f,true);
Require(prog>0&&prog<1,"Lock requires acquisition interval.");
for(int i=0;i<20;i++)prog=ArcadeRules.LockStep(prog,.02f,true);
Require(prog==1&&ArcadeRules.LockStep(prog,.02f,false)==0,"Lock completes and drops when target invalid.");
float integrity181=1;
for(int hit181=1;hit181<=3;hit181++){
    integrity181=ArcadeRules.Integrity(integrity181,ArcadeRules.MissileDamage);
    Require(Math.Abs(integrity181-Math.Max(0,1-.34f*hit181))<.0001f&&(hit181==3)==(integrity181==0),"Missile hit "+hit181+" of three.");
}
Require(ArcadeRules.Integrity(.75f,float.NaN)==.75f&&ArcadeRules.Integrity(.75f,-1)==.75f,"Invalid damage rejected.");
{
    bool Cross(float side,float drift,float padding,float first=1.001f)=>
        ArcadeRules.HullEntry(side,0,-5,drift,0,10,.5f,.5f,1,padding,first,out _);
    Require(Cross(3,-6,0)&&!Cross(3,0,0),"Sweep covers a moving target crossing the shot between ticks");
    Require(Cross(2.5f,0,ArcadeRules.Fuse)&&!Cross(3,0,ArcadeRules.Fuse),"Guided proximity fuse bounded at the hull");
    Require(!Cross(0,0,ArcadeRules.Fuse,.1f)&&Cross(0,0,ArcadeRules.Fuse,.8f),"Scenery nearer than the contact blocks the shot");
}
var ev=new CombatEvent{Channel=channel,Sender=11,Target=22,Sequence=50,Kind=CombatEvent.Missile};
ev.V[0]=100;ev.V[1]=50;ev.V[2]=-100;ev.V[5]=1;
{
    var cosmetic=new CombatEvent{Channel=channel,Sender=11,Target=CombatEvent.CarKey(33),Kind=CombatEvent.CarMissile};
    cosmetic.V[5]=1;
    Require(CombatEvent.TryDecode(cosmetic.Encode(),out var carVisual)&&carVisual.Target==CombatEvent.CarKey(33),"Observer car-target missile uses shared native ID");
    cosmetic.Target=22;Require(!CombatEvent.TryDecode(cosmetic.Encode(),out _),"Car effect cannot target a pilot");
    cosmetic.Kind=CombatEvent.Rocket;Require(!CombatEvent.TryDecode(cosmetic.Encode(),out _),"Rockets cannot home");
    cosmetic.Target=0;Require(CombatEvent.TryDecode(cosmetic.Encode(),out _),"Untargeted rockets replicate");
}
var cb=ev.Encode();
Require(cb.Length==CombatEvent.Size&&CombatEvent.TryDecode(cb,out var ce)&&ce.Kind==CombatEvent.Missile&&ce.Target==22&&ce.Sender==11,"Missile event roundtrip.");
Require(!CombatEvent.TryDecode(cb[..(cb.Length-1)],out _)&&!CombatEvent.TryDecode(new byte[344],out _),"Malformed combat length rejected.");
ev.Target=11;Require(!CombatEvent.TryDecode(ev.Encode(),out _),"Self-target rejected.");
ev.Target=0;Require(!CombatEvent.TryDecode(ev.Encode(),out _),"Missing missile target rejected.");
ev.Kind=CombatEvent.Gun;Require(CombatEvent.TryDecode(ev.Encode(),out _),"Gun event roundtrip.");
ev.Kind=CombatEvent.Flare;Require(CombatEvent.TryDecode(ev.Encode(),out _),"Flare event roundtrip.");
ev.Target=22;Require(!CombatEvent.TryDecode(ev.Encode(),out _),"Targeted flare rejected.");
ev.Target=0;ev.Kind=9;Require(!CombatEvent.TryDecode(ev.Encode(),out _),"No arbitrary damage-message type.");
ev.Kind=CombatEvent.Gun;ev.V[0]=float.NaN;Require(!CombatEvent.TryDecode(ev.Encode(),out _),"Nonfinite combat event rejected.");
ev.V[0]=10;ev.V[5]=0;Require(!CombatEvent.TryDecode(ev.Encode(),out _),"Invalid direction rejected.");
packet.Flags=(byte)(FlightPacket.Flying|FlightPacket.Combat|FlightPacket.Flaring|FlightPacket.Vapor);
packet.V[15]=1;Require(FlightPacket.TryDecode(packet.Encode(),out var cp)&&(cp.Flags&FlightPacket.Combat)!=0&&(cp.Flags&FlightPacket.Vapor)!=0,"Combat and vapor snapshot flags.");

Require(ArcadeRules.Deflect(true,true)&&ArcadeRules.Deflect(false,false)&&!ArcadeRules.Deflect(true,false),"Active flare or lost game target deflects missile.");
Require(ArcadeRules.AcceptLocalDamage(true,true,false)&&!ArcadeRules.AcceptLocalDamage(false,true,false)&&!ArcadeRules.AcceptLocalDamage(true,false,false)&&!ArcadeRules.AcceptLocalDamage(true,true,true),"Both aircraft consent; no self damage.");
// v0.9: verify extra presentation fields, and reject invalid states.
packet.V[17]=.72f;packet.V[18]=(float)EngineSpool.State.Ready;packet.V[19]=1;
Require(FlightPacket.TryDecode(packet.Encode(),out var visual)&&visual.V[17]==.72f&&visual.V[18]==2&&visual.V[19]==1,"v0.9 replicated cockpit throttle, engine mode and airbrake.");
packet.V[17]=1.1f;Require(!FlightPacket.TryDecode(packet.Encode(),out _),"Reject invalid synced throttle.");packet.V[17]=.72f;
packet.V[18]=1.5f;Require(!FlightPacket.TryDecode(packet.Encode(),out _),"Reject fractional engine mode.");packet.V[18]=2;
packet.V[19]=.3f;Require(!FlightPacket.TryDecode(packet.Encode(),out _),"Reject invalid airbrake bit.");packet.V[19]=1;
var oldVersion=packet.Encode();oldVersion[4]=2;Require(!FlightPacket.TryDecode(oldVersion,out _),"Reject older aircraft protocol header.");

string assetRoot=Path.Combine(AppContext.BaseDirectory,"Assets");
using(var r=new BinaryReader(File.OpenRead(Path.Combine(assetRoot,"Rig.bin")))){
    Require(new string(r.ReadChars(4))=="DFR9"&&r.ReadInt32()==12,"Embedded rig has 12 distinct control surfaces.");
    static System.Numerics.Vector3 Vec(BinaryReader r)=>new(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
    static System.Numerics.Vector3[] Mesh(BinaryReader r){
        int n=r.ReadInt32();if(n<0||n%3!=0||n>160000)throw new InvalidDataException("rig mesh length");
        var v=new System.Numerics.Vector3[n];
        for(int i=0;i<n;i++){
            v[i]=Vec(r);var normal=Vec(r);float u=r.ReadSingle(),w=r.ReadSingle();
            if(!float.IsFinite(v[i].X)||!float.IsFinite(v[i].Y)||!float.IsFinite(v[i].Z)||!float.IsFinite(normal.X)||!float.IsFinite(u)||!float.IsFinite(w))throw new InvalidDataException("Nonfinite rig data");
        }return v;
    }
    static double Area(System.Numerics.Vector3[] a){
        double sum=0;for(int i=0;i<a.Length;i+=3)sum+=System.Numerics.Vector3.Cross(a[i+1]-a[i],a[i+2]-a[i]).Length()/2;return sum;
    }
    var fixedMesh=Mesh(r);double area=Area(fixedMesh);var caps=Mesh(r);Require(fixedMesh.Length>10000&&caps.Length>0,"Fixed airframe is separate and contains sealed hinge seams.");
    var names=new HashSet<string>();var kinds=new int[5];
    for(int i=0;i<12;i++){
        int nl=r.ReadInt32();string name=System.Text.Encoding.UTF8.GetString(r.ReadBytes(nl));
        int kind=r.ReadInt32(),side=r.ReadInt32();var pivot=Vec(r);var axis=Vec(r);
        var mesh=Mesh(r);var cap=Mesh(r);area+=Area(mesh);kinds[kind]++;
        Require(names.Add(name)&&Math.Abs(side)==1&&Math.Abs(axis.Length()-1)<.00001&&mesh.Length>30&&cap.Length>0,"Independent capped hinge: "+name);
        var q=System.Numerics.Quaternion.CreateFromAxisAngle(axis,.33f);
        var a=mesh[0];var b=mesh[1];var a2=System.Numerics.Vector3.Transform(a-pivot,q)+pivot;var b2=System.Numerics.Vector3.Transform(b-pivot,q)+pivot;
        Require(Math.Abs(System.Numerics.Vector3.Distance(a,b)-System.Numerics.Vector3.Distance(a2,b2))<.0001f,"Rigid rotation preserves shape: "+name);
    }
    Require(kinds[1]==4&&kinds[2]==4&&kinds[3]==2&&kinds[4]==2,"Four trailing, four leading, two rudder and two stabilator hinges.");
    Require(Math.Abs(area-308.19932)<.005,"Split preserves original airframe skin surface area.");
    Require(r.BaseStream.Position==r.BaseStream.Length,"Complete rig asset validated.");
}
using(var r=new BinaryReader(File.OpenRead(Path.Combine(assetRoot,"CockpitRig.bin")))){
    Require(new string(r.ReadChars(4))=="DFCB","Cockpit control geometry asset.");
    int sum=0;
    for(int i=0;i<4;i++){int n=r.ReadInt32();Require(n>0&&n%3==0,"Separate cockpit mesh "+i);if(i==3)Require(n==2040,"Both obstructing windshield-frame islands isolated.");sum+=n;r.BaseStream.Seek(n*32,SeekOrigin.Current);}
    Require(sum==10146&&r.BaseStream.Position==r.BaseStream.Length,"Cockpit partition retains every original triangle.");
}

// v1.0 tests: preserve takeoff/lift while retaining input at zero-forward-speed,
// stronger AB governor, bounded crash transition and segment/box game collisions.
Require(FlightTuning.AirAuthority(0)>=.4f&&FlightTuning.AirAuthority(120)==1,"Vertical and near-stationary arcade recovery control authority.");
Require(FlightTuning.Governor(250,false)==0&&FlightTuning.Governor(250,true)==1&&FlightTuning.Governor(365,true)==0,"Separate dry and increased afterburner speed governors.");
Require(FlightTuning.CrashFade(0)==0&&FlightTuning.CrashFade(1.5f)==1&&FlightTuning.CrashFade(1.75f)==1&&FlightTuning.CrashFade(2.65f)<.0001f,"Crash fade covers reset then reveals respawn.");
Require(!FlightTuning.RoomCollisionMode(0)&&FlightTuning.RoomCollisionMode(1)&&FlightTuning.RoomCollisionMode(2)&&!FlightTuning.RoomCollisionMode(-1),"Respect verified native room collision modes; unknown disabled.");
float enter=0,exit=1;
Require(FlightTuning.ClipAxis(-3,6,1,ref enter,ref exit)&&FlightTuning.ClipAxis(.2f,0,1,ref enter,ref exit)&&FlightTuning.ClipAxis(0,0,1,ref enter,ref exit)&&Math.Abs(enter-1f/3f)<.00001,"Projectile segment hits oriented box after transforming to local space.");
enter=0;exit=1;Require(!FlightTuning.ClipAxis(2,0,1,ref enter,ref exit),"Parallel segment outside collision box misses.");
enter=0;exit=1;Require(FlightTuning.ClipAxis(.1f,2,1,ref enter,ref exit)&&enter==0,"Segment starting inside box registers contact.");
enter=0;exit=1;Require(!FlightTuning.ClipAxis(-3,1,1,ref enter,ref exit),"Segment stopping before box does not hit.");

// v1.1 summonable course: pure layout and segment-based scoring.
foreach(float radius in new[]{150f,120f,92f,75f}){
    var points=Enumerable.Range(0,CourseRules.GateCount).Select(i=>CourseRules.Layout(i,radius,150)).ToArray();
    Require(points.Length==50&&points[0].X==0&&points[0].Z==150&&points[0].Height==0&&points.All(p=>float.IsFinite(p.X)&&float.IsFinite(p.Z)&&p.Radius>=11.5f),"Fifty playable gates and stable start at radius "+radius);
    Require(points.Max(p=>p.Height)-points.Min(p=>p.Height)>=30&&points.Select(p=>p.Radius).Distinct().Count()>1,"Varied altitude and aperture sizes at radius "+radius);
    Require(points.Zip(points.Skip(1),(a,b)=>Math.Sqrt(Math.Pow(a.X-b.X,2)+Math.Pow(a.Z-b.Z,2))).All(d=>d>35),"Distinct gate centres with no overlapping sequence at radius "+radius);
}
Require(CourseRules.Cross(0,0,-100,0,0,100,20,out float crossing)==CourseRules.Pass.Clear&&Math.Abs(crossing-.5f)<.00001,"Swept crossing catches a high-speed centre pass.");
Require(CourseRules.Cross(0,0,4,0,0,-4,20,out _)==CourseRules.Pass.WrongWay,"Reverse crossing not awarded.");
Require(CourseRules.Cross(0,0,-4,0,0,-1,20,out _)==CourseRules.Pass.None,"No gate awarded without plane crossing.");
Require(CourseRules.Cross(17,0,-4,17,0,4,20,out _)==CourseRules.Pass.Frame,"Near rim clips frame.");
Require(CourseRules.Cross(27,0,-4,27,0,4,20,out _)==CourseRules.Pass.Miss,"Passing outside gate aperture misses.");
Require(CourseRules.Cross(42,0,-4,42,0,4,20,out _)==CourseRules.Pass.None,"Unrelated travel does not count as a miss.");
Require(CourseRules.Cross(-22,0,-4,22,0,4,20,out _)==CourseRules.Pass.Clear,"Interpolated crossing point, not endpoints, determines success.");
// Landing support is additive, contact-only and independent per cyclic axis.
{
    Require(FlightTuning.RotorSupport(false,0,1)==0&&FlightTuning.RotorSupport(true,20,1)==0&&FlightTuning.RotorSupport(true,0,-1)==0,"No leveling in low flight, fast passes or inverted");
    Require(FlightTuning.RotorRighting(.3f,-.5f,1,0)==0&&FlightTuning.RotorRighting(.3f,-.5f,1,.24f)==0,"No leveling against held or pulsed cyclic");
    foreach(var rotor in FleetCatalog.All.Where(p=>p.Rotor))
    foreach(float sign in new[]{-1f,1f})
    foreach(float dt in new[]{.01f,.02f}){
        float tilt=sign*.26f,rate=sign*.45f,peak=0;
        float support=FlightTuning.RotorSupport(true,3,MathF.Cos(tilt));
        Require(support==1&&sign*FlightTuning.MastYaw(false,sign,rotor.Turn)>.4f,"Skid contact retains mast yaw "+rotor.Key);
        foreach(bool roll in new[]{false,true}){
            float command=FlightTuning.Cyclic(false,roll,sign,rotor.Turn,0)*MathF.PI/180;
            float correction=FlightTuning.RotorRighting(-MathF.Sin(tilt),rate,support,dt);
            Require(sign*command>.3f&&correction==0,"Full cyclic on touchdown "+rotor.Key+" roll="+roll);
        }
        for(float t=0;t<3.5f;t+=dt){
            support=FlightTuning.RotorSupport(true,3,MathF.Cos(tilt));
            rate+=(-rate*3.15f*MathF.Sqrt(rotor.Turn)+FlightTuning.RotorRighting(-MathF.Sin(tilt),rate,support,t))*dt;
            tilt+=rate*dt;peak=Math.Max(peak,Math.Abs(tilt));
        }
        Require(peak<.4f&&Math.Abs(tilt)<.01f&&Math.Abs(rate)<.03f,"Hands-off touchdown "+rotor.Key+" / "+sign+" / "+dt);
    }
}
// Gravity remains active in the online menu. Exercise the parked suspension
// at 50 Hz with different gear travels and nose/tail support distributions.
foreach(float travel in new[]{.16f,.42f,.75f})
foreach(float nose in new[]{-10f,10f}){
    const float mass=4200f,gravity=9.81f,dt=.02f;
    float offset=.01f,velocity=0f,lowest=offset;
    for(int step=0;step<1500;step++){
        float support=0;
        for(int wheel=0;wheel<3;wheel++){
            float sprung=mass*SupportLoad.Fraction(nose*.2f,nose,0,wheel);
            support+=SupportLoad.Force(mass,sprung,gravity,travel,travel*.5f+offset,velocity);
        }
        velocity+=(support/mass-gravity)*dt;
        offset+=velocity*dt;lowest=Math.Min(lowest,offset);
    }
    Require(lowest>-.002f&&Math.Abs(offset)<.0001f,"Parked support holds ride height under gravity "+travel+" / "+nose);
}
var run=new CourseRun();
Require(run.Next==0&&run.Preview==1,"First two rings marked before starting.");
run.Tick(10);Require(run.Elapsed==0&&!run.Started,"Timer waits for start gate.");
Require(!run.Crossing(1,CourseRules.Pass.Clear,.02f,.5f)&&run.Next==0,"Out-of-order checkpoint rejected.");
Require(run.Crossing(0,CourseRules.Pass.Clear,.02f,.5f)&&Math.Abs(run.Elapsed-.01f)<.00001,"Start crossing begins timer at fractional step.");
run.Tick(1);Require(!run.Crossing(1,CourseRules.Pass.Frame,.02f,.5f)&&run.Next==1&&run.Penalty==3,"Contact gives three-second penalty but does not skip gate.");
Require(!run.Crossing(1,CourseRules.Pass.WrongWay,.02f,.5f)&&run.Misses==1,"Wrong-way pass recorded without advancing.");
Require(run.Preview==2,"Miss and rim contact preserve the preview.");
for(int i=1;i<CourseRules.GateCount;i++){
    Require(run.Next==i&&run.Preview==(i+1<CourseRules.GateCount?i+1:-1),"Current and upcoming markers at gate "+(i+1));
    run.Tick(1);Require(run.Crossing(i,CourseRules.Pass.Clear,.02f,.5f),"Sequential gate "+(i+1)+" awarded.");
}
Require(run.Preview==-1,"No preview after finishing.");
Require(run.Finished&&run.Best==run.Score&&run.Score>50,"Finish records elapsed time with penalty.");
float best=run.Best;run.Tick(100);Require(run.Score==best,"Finished timer stops.");
run.Restart();Require(!run.Started&&!run.Finished&&run.Score==0&&run.Best==best,"Restart clears run and retains same-course best.");

Require(run.Next==0&&run.Preview==1,"Restart restores both ring markers.");

// v1.2: high-speed flight envelope and noncircular obstacle course variants.
Require(FlightTuning.PitchRate(0)==45&&FlightTuning.PitchRate(100)==45,"Low-speed pitch remains fully available.");
Require(FlightTuning.PitchRate(330)<26&&FlightTuning.PitchRate(330)>20,"High-speed pitch rate matches flight-path acceleration.");
Require(FlightTuning.YawRate(320)<16&&FlightTuning.YawRate(100)==23,"High-speed yaw limit retains normal taxi/slow-flight authority.");
Require(Math.Abs(FlightTuning.FlowAngle(0,-40))>179,"Reverse flow no longer resets angle to zero.");
Require(FlightTuning.FlowAngle(20,0)>89&&FlightTuning.FlowAngle(-20,0)<-89,"Cross-flow reports signed angles.");
Require(FlightTuning.DepartureLimiter(30,1,300)<.2f&&FlightTuning.DepartureLimiter(30,-1,300)==1,"Departure limiter restricts worsening input, not recovery.");
Require(FlightTuning.DepartureLimiter(30,1,30)==1,"Low-speed pilot commands unaffected by high-speed limiter.");
foreach(var variant in Enumerable.Range(0,3))
foreach(var radius in new[]{75f,92f,120f,150f}){
    var pts=Enumerable.Range(0,CourseRules.GateCount).Select(i=>CourseRules.Layout(i,radius,110,variant)).ToArray();
    Require(pts.All(p=>p.HalfHeight>7&&p.Radius>=11.5f&&float.IsFinite(p.Bank))&&pts.Count(p=>Math.Abs(p.Bank)>30)>=3,$"Variant {variant+1}, radius {radius}: banked oval gates have valid apertures.");
    Require(pts.Zip(pts.Skip(1),(a,b)=>Math.Sqrt(Math.Pow(a.X-b.X,2)+Math.Pow(a.Z-b.Z,2)+Math.Pow(a.Height-b.Height,2))).All(d=>d>35),$"Variant {variant+1}, radius {radius}: distinct gate positions.");
}
Require(CourseRules.FitsEllipse(5.6f,0,18,8)&&!CourseRules.FitsEllipse(0,9,18,8),"Aircraft wings fit only within elliptical aperture.");
Require(CourseRules.BankAligned(1,0,32)&&!CourseRules.BankAligned(.7071f,.7071f,32),"Technical gates reject excessive bank misalignment.");
Require(CourseRules.Layout(6,120,110,0).X!=CourseRules.Layout(6,120,110,1).X,"Course summons generate genuinely different routes.");

// FlightX v1.3: full-sized hinged gear phases, independent sensitivity and flare bursts.
Require(GearAnimation.Doors(0)==0&&GearAnimation.Fold(0)==1&&GearAnimation.Extension(0)==0,"Stowed wheels, closed doors.");
Require(GearAnimation.Doors(.15f)>0&&GearAnimation.Doors(.15f)<1&&GearAnimation.Fold(.15f)==1,"Doors open before gear moves.");
Require(GearAnimation.Doors(.55f)==1&&GearAnimation.Fold(.55f)>0&&GearAnimation.Fold(.55f)<1,"Wheels hinge while doors remain open.");
Require(GearAnimation.Doors(1)==1&&GearAnimation.Fold(1)==0&&GearAnimation.LockedDown(1),"Fully deployed support and open doors.");
Require(!GearAnimation.LockedDown(.65f),"No full wheel support while gear is still travelling.");
Require(FlightTuning.Sensitivity(10)==4&&FlightTuning.Sensitivity(.01f)==.15f,"Expanded flight sensitivity clamps.");
Require(FlightTuning.PitchRate(40,4)>FlightTuning.PitchRate(40)&&FlightTuning.PitchRate(330,4)==FlightTuning.PitchRate(330),"Higher sensitivity gives responsive low-speed pitch without increasing high-speed departure envelope.");
Require(FlightTuning.RollRate(180,4)>FlightTuning.RollRate(180,1)&&FlightTuning.ResponseGain(4)>1,"Higher sensitivity changes rate and responsiveness, not just deadzone.");
Require(ArcadeInventory.FlaresMax==48&&ArcadeRules.FlareInterval<=.14f,"48 flare charges at rapid hold-to-dispense cadence.");
foreach(var v in Enumerable.Range(0,3)){
 var pts=Enumerable.Range(0,CourseRules.GateCount).Select(i=>CourseRules.Layout(i,115,110,v)).ToArray();
 Require(pts.Zip(pts.Skip(1),(a,b)=>b.Z>a.Z).Count(p=>p)>12&&pts.Zip(pts.Skip(1),(a,b)=>b.Z<a.Z).Count(p=>p)>12,"Multiple traverses with switchbacks: "+v);
 var moves=pts.Zip(pts.Skip(1),(a,b)=>Math.Sign(b.X-a.X)).Skip(25).Where(x=>x!=0).ToArray();
 Require(moves.Zip(moves.Skip(1),(a,b)=>a!=b).Count(x=>x)>=2,"Later gates continue alternating left/right turns: "+v);
}
Require(CourseRules.CrossEllipse(0,0,10,0,0,-10,20,9,out var fr)==CourseRules.Pass.Clear&&Math.Abs(fr-.5f)<.001,"Reverse traversal of visible aperture counts.");
Require(CourseRules.CrossEllipse(17,0,-100,17,0,100,20,9,out _)==CourseRules.Pass.Clear,"Wide elliptical aperture scored using actual shape.");
Require(CourseRules.CrossEllipse(0,12,-4,0,12,4,20,9,out _)==CourseRules.Pass.Miss,"Vertical miss outside ellipse fails.");
Require(CourseRules.CrossEllipse(0,0,0,0,0,5,20,9,out _)==CourseRules.Pass.Clear,"Exact plane endpoint does not prevent clearing.");
var clipped=new CourseRun();Require(clipped.Crossing(0,CourseRules.Pass.ClearWithClip,.02f,.5f)&&clipped.Next==1&&clipped.Penalty==3,"Visible center pass advances even if wing clips frame.");

// v1.4: exact requested spacing; all 50 gates can score in order.
Require(CourseRules.GateCount==50&&Math.Abs(CourseRules.SpacingFactor-.65f)<.00001,"Fifty gates; 35 percent shorter horizontal legs.");
foreach(var v in Enumerable.Range(0,3)){
    var ps=Enumerable.Range(0,50).Select(i=>CourseRules.Layout(i,115,110,v)).ToArray();
    var spans=ps.Zip(ps.Skip(1),(a,b)=>Math.Sqrt(Math.Pow(a.X-b.X,2)+Math.Pow(a.Z-b.Z,2))).ToArray();
    Require(spans.All(d=>d>57&&d<71),"Expected 65 percent spacing at reference size: "+v);
    Require(ps.Skip(25).Count(p=>Math.Abs(p.Bank)>25)>=7,"Technical turns throughout second half: "+v);
    Require(ps.Skip(25).Max(p=>p.Height)-ps.Skip(25).Min(p=>p.Height)>35,"Second-half climbs and descents: "+v);
    var complete=new CourseRun();
    for(int i=0;i<50;i++){complete.Tick(.5f);Require(complete.Crossing(i,CourseRules.Pass.Clear,.02f,.5f),"Course "+v+" gate "+(i+1)+" counts");}
    Require(complete.Finished&&complete.Next==50&&complete.Best>0,"50-gate course "+v+" completes.");
}
Require(GearAnimation.CarrierTwist(0)==0&&GearAnimation.StowSlide(0)==0&&GearAnimation.CarrierTwist(1)==1&&GearAnimation.StowSlide(1)==1,"Independent full-size carrier and slide endpoints.");
Require(GearAnimation.StowSlide(.2f)==0&&GearAnimation.CarrierTwist(.2f)>0,"Wheel starts turning before final stow carriage slide.");
var mirrorPacket=new FlightPacket{Channel=channel,Sender=12,Sequence=10,Flags=FlightPacket.Flying|FlightPacket.NativeMirror,NativeId=17};
mirrorPacket.V[6]=1;
Require(FlightPacket.TryDecode(mirrorPacket.Encode(),out var mp)&&mp.NativeId==17&&(mp.Flags&FlightPacket.NativeMirror)!=0,"Room-scoped native mirror identity roundtrip.");
mirrorPacket.NativeId=-1;Require(!FlightPacket.TryDecode(mirrorPacket.Encode(),out _),"Reject unassociated native mirror flag.");

// FlightX v1.5: stable aircraft identities and performance profiles.
Require(FleetCatalog.All.Length==34,"34 selectable aircraft profiles.");
Require(FleetCatalog.All.Select(p=>p.Key).Distinct().Count()==34,"Unique fleet keys.");
foreach(var p in FleetCatalog.All){
    Require(FleetCatalog.Valid(p.Id)&&ReferenceEquals(FleetCatalog.Get(p.Id),p)&&p.Dimension>0&&p.Thrust>0&&p.Turn>0&&p.Lift>0&&p.Dry>0,"Valid fleet profile: "+p.Name);
    var fp=new FlightPacket{Channel=channel,Sender=17,Flags=FlightPacket.Flying,AircraftId=(ushort)p.Id};
    fp.V[6]=1;
    Require(FlightPacket.TryDecode(fp.Encode(),out var rx)&&rx.AircraftId==p.Id,"Aircraft identity roundtrip: "+p.Name);
    if(p.Id!=0)Require(p.Governor(0,false)==1&&p.Governor(p.Dry,false)==0&&p.Governor(p.Boost,true)==0,"Map-sized speed envelope: "+p.Name);
}
var badFleet=new FlightPacket{Channel=channel,Sender=17,Flags=FlightPacket.Flying,AircraftId=34};badFleet.V[6]=1;
Require(!FlightPacket.TryDecode(badFleet.Encode(),out _),"Unknown fleet ID is rejected.");
Require(FleetCatalog.Get(0).Governor(280,true)==FlightTuning.Governor(280,true),"Original F-35 governor preserved.");

Require(Math.Abs(SupportLoad.Fraction(2,10,0,0)-.2f)<.001f,"Static main/nose gear load distribution");
Require(Math.Abs(SupportLoad.Fraction(-2,-10,0,0)-.2f)<.001f,"Taildragger support load distribution");
Require(Math.Abs(SupportLoad.Fraction(2,10,0,0)+SupportLoad.Fraction(2,10,0,1)+SupportLoad.Fraction(2,10,0,2)-1)<.001f,"Static load fractions sum to one");

// v1.7 bomber/propulsion role separation.
Require(FleetCatalog.Get(7).Bomber&&FleetCatalog.Get(7).Countermeasures&&FleetCatalog.Get(7).Burner&&!FleetCatalog.Get(7).Armed,"B-1 game bomb bay and flares, afterburner, no fighter gun/missile loadout.");
Require(FleetCatalog.Get(8).Bomber&&FleetCatalog.Get(8).Countermeasures&&!FleetCatalog.Get(8).Burner&&!FleetCatalog.Get(8).Armed,"B-2 game bomb bay and flares, no fictitious afterburner.");
Require(!FleetCatalog.Get(6).Countermeasures&&!FleetCatalog.Get(19).Armed&&FleetCatalog.Get(22).Ufo,"Tanker/light aircraft do not inherit fighter weapons; UFO independent profile.");

// 1.7.1: the independent tractor request cannot contain a force or damage instruction.
var tractor=new UfoState{Channel=channel,Sender=91,Target=92,Flags=UfoState.Beam,Sequence=1};
Require(UfoState.TryDecode(tractor.Encode(),out var decodedTractor)&&decodedTractor.Target==92,"Tractor request packet roundtrip.");
tractor.Target=91;Require(!UfoState.TryDecode(tractor.Encode(),out _),"Reject self-targeted beam request.");
tractor.Target=92;tractor.Flags=0;Require(!UfoState.TryDecode(tractor.Encode(),out _),"Reject target without an active beam.");
var participant=new UfoState{Channel=channel,Sender=92,Flags=UfoState.Allows|UfoState.NativeCar,NativeId=23,X=10,Y=1,Z=-20};
Require(UfoState.TryDecode(participant.Encode(),out var decodedParticipant)&&decodedParticipant.NativeId==23,"Opted-in native car participant state.");
participant.Flags=UfoState.NativeCar;Require(!UfoState.TryDecode(participant.Encode(),out _),"Reject native car participation without opt-in.");
participant.Flags=UfoState.Captured;participant.NativeId=-1;participant.Captor=91;Require(!UfoState.TryDecode(participant.Encode(),out _),"Reject capture state without local opt-in.");
participant.Flags=UfoState.Allows|UfoState.Captured;Require(UfoState.TryDecode(participant.Encode(),out _),"Valid accepted capture state.");
foreach(int hz in new[]{30,45,60,90,120,144}){
    bool wasFast=false;
    float due=0;
    int count=0;
    for(int frame=0;frame<hz*60;frame++){
        float now=(float)frame/hz;
        if(TractorRules.SendDue(now,true,.22f,ref wasFast,ref due))count++;
    }
    Require(Math.Abs(count-1440)<=1,"UFO and tractor cadence over one minute at "+hz+" FPS, sent "+count);
    Require(TractorRules.SendDue(62,true,.22f,ref wasFast,ref due)&&!TractorRules.SendDue(62.01f,true,.22f,ref wasFast,ref due),"No replay burst after a stall at "+hz+" FPS.");
}
{
    float due=0;bool fast=false;
    Require(TractorRules.SendDue(0,false,.22f,ref fast,ref due)&&!TractorRules.SendDue(.1f,false,.22f,ref fast,ref due)&&TractorRules.SendDue(.11f,true,.22f,ref fast,ref due),"Active tractor wakes from slow idle updates.");
}
Require(TractorRules.BeamDetail(1)==8&&TractorRules.BeamDetail(80)==5&&TractorRules.BeamDetail(150)==3,"Bounded tractor beam samples near and far.");
{
    var state=new UfoState{Channel=1,Sender=2,Sequence=8,Flags=UfoState.NativeCar|UfoState.Captured|UfoState.Allows,NativeId=3,Captor=4,X=1,Y=2,Z=3};
    var first=state.Encode();
    state.ResetPayload();
    Require(UfoState.TryDecode(state.Encode(),out var idle)&&idle.Flags==0&&idle.NativeId==-1&&idle.Captor==0&&idle.Target==0&&idle.X==0&&idle.Y==0&&idle.Z==0,"Release clears recycled tractor payload.");
    Require(UfoState.TryDecode(first,out var oldState)&&oldState.Captor==4&&oldState.NativeId==3,"Reusing tractor state preserves sent data.");
    state.Flags=UfoState.Beam;state.Target=7;state.ResetPayload();
    Require(state.Flags==0&&state.Target==0,"No stale beam target after release.");
}
Require(TractorRules.InBeam(15,3)&&!TractorRules.InBeam(15,20)&&!TractorRules.InBeam(-5,0)&&!TractorRules.InBeam(51,0),"Tractor beam bounds.");
Require(!TractorRules.CanCapture(false,true,true,true,15,3)&&!TractorRules.CanCapture(true,false,true,true,15,3)&&!TractorRules.CanCapture(true,true,true,false,15,3)&&TractorRules.CanCapture(true,true,true,true,15,3),"Capture requires opt-in, local acceptance, active beam, UFO and geometry.");
Require(TractorRules.LiftAccel(200,0)<=30&&TractorRules.LiftAccel(-200,0)>=-20,"Bounded local game lift acceleration.");

// Verify the release DLL and matching data pack, including the exact
// FLX8 decoder invoked by FleetAsset. The original editable files are the oracle.
if(args.Length==2&&args[0]=="--packed"){
    // Check the built module, including code paths that the offline physics tests do not run.
    using(var image=new PEReader(File.OpenRead(args[1]))){
        var metadata=image.GetMetadataReader();
        var sceneMethods=new HashSet<string>();
        foreach(var handle in metadata.MemberReferences){
            var member=metadata.GetMemberReference(handle);
            if(member.Parent.Kind!=HandleKind.TypeReference)continue;
            var type=metadata.GetTypeReference((TypeReferenceHandle)member.Parent);
            if(metadata.GetString(type.Namespace)=="UnityEngine.SceneManagement"&&metadata.GetString(type.Name)=="Scene")
                sceneMethods.Add(metadata.GetString(member.Name));
        }
        Require(!sceneMethods.Contains("get_handle"),"FlightX has no dependency on Unity's version-specific scene handle getter.");
        Require(sceneMethods.Contains("op_Equality")&&sceneMethods.Contains("op_Inequality"),"Scene identity checks use Unity scene comparisons.");
    }
    var asm=System.Reflection.Assembly.LoadFile(Path.GetFullPath(args[1]));
    string root=Path.GetFullPath(Path.Combine(Path.GetDirectoryName(args[1])!,"../../../.."));
    using var manifest=System.Text.Json.JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"PackedResources.json")));
    var resourceNames=asm.GetManifestResourceNames();
    string packPath=Path.Combine(root,DriftFlight.CarX.AssetPackIdentity.FileName);
    var pack=new DriftFlight.CarX.AssetPack(packPath);
    DriftFlight.CarX.PackedAsset.Sidecar=pack;
    Release182.Run(asm,Require);
    Release184.Run(asm,Require);
    Release185.Run(Require);
    Require(Enumerable.Range(0,4).Select(WeaponReadout.Mode).SequenceEqual(new[]{"Single","Salvo","Full salvo","Ripple"}),"Controller firing order");
    foreach(int capacity in new[]{ArcadeInventory.MissilesMax,ArcadeInventory.GunMax,ArcadeInventory.FlaresMax,WeaponReadout.BombsMax}){
        Require(WeaponReadout.Alert(capacity/4+1,capacity)==0,"Normal HUD count "+capacity);
        Require(WeaponReadout.Alert(capacity/4,capacity)==1,"Low HUD count "+capacity);
        Require(WeaponReadout.Alert(0,capacity)==2,"Empty HUD count "+capacity);
    }
    var military=new DriftFlight.CarX.PilotData(DriftFlight.CarX.PackedAsset.Open(asm,"DriftFlight.Pilot.bin"));
    Require(military.Parts.Count==25&&military.Fabric.All(t=>t.Length==512*512*3),"Decoded articulated pilot and flight-suit textures");
    foreach(bool period in new[]{true,false}){
        var kit=military.Parts.Where(p=>p.Used(period)).ToArray();
        Require(kit.Any(p=>p.Name==(period?"Lens":"Sun visor"))&&kit.Any(p=>p.Name=="Mask"),"Headgear "+(period?"period":"contemporary"));
        var first=kit.Where(p=>!p.Head).ToList();
        Require(first.Count==11&&first.Any(p=>p.Name=="Pilot-Body")&&first.Count(p=>p.Name.EndsWith("Arm"))==4,"First-person suit with moving arms only below head");
        Require(first.All(p=>Enumerable.Range(0,p.Points.Length/5).All(i=>p.Points[5*i+1]<-.13f)),"Military pilot in rest pose clears forward view");
    }
    Require(pack.Count==63,"All 63 external asset records are present.");
    Require(resourceNames.Length==1&&resourceNames[0]=="DriftFlight.Logo.png","Only the icon is embedded in the DLL.");
    Require(new FileInfo(args[1]).Length<1024*1024,"Maykr DLL is less than 1 MB.");
    string temp=Path.Combine(Path.GetTempPath(),"FlightXPackTest-"+Guid.NewGuid().ToString("N"));
    try{
        bool missing=false;try{new DriftFlight.CarX.AssetPack(temp);}catch(FileNotFoundException){missing=true;}
        Require(missing,"Missing external pack rejected.");
        File.WriteAllText(temp,"incomplete");
        bool truncated=false;try{new DriftFlight.CarX.AssetPack(temp);}catch(InvalidDataException){truncated=true;}
        Require(truncated,"Incomplete external pack rejected.");
        var corruptPack=File.ReadAllBytes(packPath);corruptPack[corruptPack.Length-1]^=1;File.WriteAllBytes(temp,corruptPack);
        bool rejected=false;try{new DriftFlight.CarX.AssetPack(temp);}catch(InvalidDataException){rejected=true;}
        Require(rejected,"Same-length corrupted external pack rejected by checksum.");
    }finally{if(File.Exists(temp))File.Delete(temp);}
    foreach(var entry in manifest.RootElement.EnumerateArray()){
        string full=entry.GetProperty("resource").GetString()!;
        string kind=entry.GetProperty("kind").GetString()!;
        string expected=entry.GetProperty("raw_sha256").GetString()!;
        using(var raw=DriftFlight.CarX.PackedAsset.Raw(asm,full))
            Require(raw!=null,"Asset available: "+full);
        byte[] actual;
        if(kind=="fleet"){
            using var gzip=new System.IO.Compression.GZipStream(DriftFlight.CarX.PackedAsset.Raw(asm,full)!,System.IO.Compression.CompressionMode.Decompress);
            using var reader=new BinaryReader(gzip);
            using var output=new MemoryStream();
            using var writer=new BinaryWriter(output);
            string format=new string(reader.ReadChars(4));
            Require(format=="FLX7"||format=="FLX8","Supported fleet format "+full);
            writer.Write(System.Text.Encoding.ASCII.GetBytes("FLX7"));
            void Copy(int n)=>writer.Write(DriftFlight.CarX.PackedAsset.ReadExactly(reader,n));
            int Int(){int n=reader.ReadInt32();writer.Write(n);return n;}
            void Name(){Copy(Int());}
            Copy(36+48+16);
            Copy(Int()*16);
            int textures=Int();
            for(int t=0;t<textures;t++){Name();Copy(Int());}
            var profile=FleetCatalog.All.Single(a=>full=="DriftFlight.Fleet."+a.Key+".flx");
            var travel=PlaneControls.Applies(profile.Id)?new PlaneTravel(profile):null;
            var spirit=new Dictionary<int,int>();
            int parts=Int();
            for(int p=0;p<parts;p++){
                Name();
                int role=Int(), side=Int();
                Copy(28);
                float AxisComponent(){float value=reader.ReadSingle();writer.Write(value);return value;}
                var axis=new System.Numerics.Vector3(AxisComponent(),AxisComponent(),AxisComponent());
                int partChannel=Int();if(partChannel!=0)Copy(25*28);
                int n=Int();
                var vertices=DriftFlight.CarX.PackedAsset.ReadVertices(reader,n,format=="FLX8");
                if(profile.Key=="b2"&&role==0&&partChannel==0){
                    for(int offset=0;offset<vertices.Length;offset+=96){
                        float V(int j)=>BitConverter.ToSingle(vertices,offset+j);
                        int panel=PlaneControls.SpiritPanel(V(0),V(8),V(32),V(40),V(64),V(72));
                        if(panel!=0)spirit[panel]=spirit.GetValueOrDefault(panel)+1;
                    }
                }
                travel?.Sample(role,side,axis,vertices);
                writer.Write(vertices);
            }
            if(profile.Key=="b2"){
                Require(spirit.Count==5&&spirit[1]==10&&spirit[-1]==10&&spirit[2]==4&&spirit[-2]==4&&spirit[3]==12,"B-2 five new hinge panels use the expected 40 packed faces");
                foreach(int hingeKind in new[]{17,18,19}){
                    float Angle(int side,float pitch,float roll)=>PlaneControls.Deflection(profile,hingeKind,side,pitch,roll,0,0,0,false);
                    Require(Angle(1,1,0)>0&&Angle(-1,-1,0)<0&&Angle(1,0,1)==-Angle(-1,0,1),"B-2 hinge pitch and roll "+hingeKind);
                }
            }
            if(travel!=null)Require(travel.Complete,"Both directions of pitch, roll and yaw move packed surfaces on "+profile.Key);
            Require(gzip.ReadByte()==-1,"No unexpected trailing fleet data "+full);
            writer.Flush();actual=output.ToArray();
        } else{
            using var stream=DriftFlight.CarX.PackedAsset.Open(asm,kind=="gzip"?full.Substring(0,full.Length-3):full);
            using var output=new MemoryStream();stream.CopyTo(output);actual=output.ToArray();
        }
        string hash=Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(actual)).ToLowerInvariant();
        Require(hash==expected,"Bit-for-bit identical asset "+full);
    }
    Require(resourceNames.Length+pack.Count==manifest.RootElement.GetArrayLength(),"No missing or duplicate assets.");
}

// 1.8 regression checks. Always test the same logic used by the mod.
var history18=new CombatHistory();
Require(history18.Fresh(CombatEvent.Missile,31),"Accept first missile sequence.");
history18.Commit(CombatEvent.Missile,31);
Require(!history18.Fresh(CombatEvent.Missile,31),"Suppress repeated missile transport.");
history18.Commit(CombatEvent.Gun,35);
Require(history18.Fresh(CombatEvent.Missile,34),"Gun packet cannot suppress delayed missile.");
Require(!history18.Fresh(CombatEvent.Gun,34),"Reject stale gun packet.");
history18.Commit(CombatEvent.Flare,uint.MaxValue);
Require(history18.Fresh(CombatEvent.Flare,0),"Handle per-kind packet sequence wrap.");
Require(TractorRules.Vertical(0,false,0)==0,"No climb or descent at neutral.");
Require(TractorRules.Vertical(-1,false,500)==-26&&TractorRules.Vertical(1,false,500)==26,"Independent vertical command.");
Require(TractorRules.Vertical(0,true,1601)==0&&TractorRules.Vertical(0,true,0)>120,"Warp climb tapers off at ceiling.");
Require(TractorRules.InTransit(45)&&!TractorRules.InTransit(156)&&!TractorRules.InTransit(float.NaN),"Bounded accepted travel range.");
Require(TractorRules.InBeam(45,0)&&TractorRules.InBeam(10,6)&&!TractorRules.InBeam(8,12),"Wider pickup while still bounding sideways reach.");
Require(TractorRules.Follow(0,0)==0&&TractorRules.Follow(200,80)==92,"Bounded follower acceleration.");
foreach(int delay in new[]{0,5,10}){
    float sourceY=30,sourceSpeed=0,passenger=5,v=0,maxGap=0;
    var queue=new Queue<(float y,float v)>();
    for(int j=0;j<1100;j++){
        float request=TractorRules.Vertical(0,j>=150&&j<850,sourceY);
        sourceSpeed+=.02f*Math.Clamp((request-sourceSpeed)*4,-48f,48f);
        sourceY+=sourceSpeed*.02f;
        queue.Enqueue((sourceY,sourceSpeed));var sample=queue.Peek();if(queue.Count>delay)queue.Dequeue();
        v+=.02f*TractorRules.Follow(sample.y-TractorRules.HoldHeight-passenger,sample.v-v);
        passenger+=v*.02f;maxGap=Math.Max(maxGap,Math.Abs(passenger-sourceY));
    }
    Require(TractorRules.InTransit(maxGap)&&Math.Abs(sourceY-passenger-TractorRules.HoldHeight)<.1f&&Math.Abs(v)<.1f,"Simulated warp and stop at "+delay*20+" ms delay.");
}
Require(CrewStation.For("ufo")==null,"UFO excluded from crew placement.");
foreach(var profile18 in FleetCatalog.All.Where(a=>!a.Ufo)){
    var seat=CrewStation.For(profile18.Key);
    Require(seat!=null&&seat.Scale>=.5f&&seat.Scale<=1.1f&&seat.Z>0&&float.IsFinite(seat.Y),"Pilot station for "+profile18.Name);
}
if(args.Length==2&&args[0]=="--packed"){
    string dir=Path.GetFullPath(Path.Combine(Path.GetDirectoryName(args[1])!,"../../../.."));
    using var geometry=System.Text.Json.JsonDocument.Parse(File.ReadAllText(Path.Combine(dir,"FleetGeometry.json")));
    foreach(var model in geometry.RootElement.EnumerateArray()){
        string key18=model.GetProperty("key").GetString()!;
        if(key18=="ufo")continue;
        var seat=CrewStation.For(key18)!;
        var profile=FleetCatalog.All.Single(p=>p.Key==key18);
        if(profile.Imported){
            var camera=model.GetProperty("eye");
            Require(Math.Abs(seat.X-camera[0].GetSingle())<.0001f&&Math.Abs(seat.Y-camera[1].GetSingle())<.0001f&&Math.Abs(seat.Z-camera[2].GetSingle())<.0001f,"Seat matches imported eye "+key18);
            var maxZ=model.GetProperty("bounds")[1][2].GetSingle();
            Require(profile.NoseCamera==(seat.Z>maxZ),"View matches model interior availability "+key18);
            bool transport=key18=="kc135"||key18=="c130j";
            if(transport)Require(!profile.NoseCamera&&model.GetProperty("roles").GetProperty("6").GetInt32()>0,"Cockpit and glazing "+key18);
            if(key18=="mi28"){
                var roles=model.GetProperty("roles");
                Require(roles.GetProperty("5").GetInt32()==2&&roles.GetProperty("6").GetInt32()==1,"Havoc rotor pair and canopy.");
            }
            if(!profile.FixedGear){
                var units=model.GetProperty("gearUnits").EnumerateArray().Select(u=>u.GetInt32());
                Require(units.SequenceEqual(key18=="spitfire"?new[]{1,2}:new[]{0,1,2}),"Retractable gear assemblies "+key18);
            }
            Require(Sightline.Check(Path.Combine(dir,"Source","Assets","Fleet",key18+".flx"),seat,true)==(transport||key18=="mi28"?15:1),"Clear forward view without cutting imported aircraft "+key18);
            continue;
        }
        int count=Sightline.Check(Path.Combine(dir,"Source","Assets","Fleet",key18+".flx"),seat);
        Require(count==36,$"Clear cockpit static sightlines {key18} {count}/36");
        var instruments=new PanelFace(key18);
        instruments.Draw(0,0,0,0,0,0,0);var cold=(byte[])instruments.Data.Clone();
        instruments.Draw(183,.7f,-13,49,237,.65f,16);
        Require(!instruments.Data.SequenceEqual(cold)&&Enumerable.Range(0,PanelFace.W*PanelFace.H).All(i=>instruments.Data[4*i+3]==255),"Live panel texture "+key18);
        var bounds18=model.GetProperty("bounds");
        bool within(float value,int index)=>value>=bounds18[0][index].GetSingle()&&value<=bounds18[1][index].GetSingle();
        Require(within(seat.X,0)&&within(seat.Y,1)&&within(seat.Z,2)&&within(seat.TipY,1)&&within(seat.TipZ,2),"Eye and tip anchors within "+key18+" model bounds.");
    }
}

// 1.8.1 motion, release events, audio, opt-in and identity checks.
var drop181=new CombatEvent{Channel=22,Sender=42,Kind=CombatEvent.Bomb,Sequence=202};
drop181.V[0]=7;drop181.V[1]=128;drop181.V[2]=235;drop181.V[3]=24;drop181.V[4]=-3;drop181.V[5]=58;
Require(CombatEvent.TryDecode(drop181.Encode(),out var release181)&&release181.V.SequenceEqual(drop181.V),"Replicate bomber release position and initial velocity.");
drop181.Target=25;Require(!CombatEvent.TryDecode(drop181.Encode(),out _),"Bomb cannot nominate a victim.");
drop181.Target=0;drop181.V[4]=188;Require(!CombatEvent.TryDecode(drop181.Encode(),out _),"Reject excessive release speed.");
drop181.V[4]=float.NaN;Require(!CombatEvent.TryDecode(drop181.Encode(),out _),"Reject nonfinite bomb motion.");
history18.Commit(CombatEvent.Bomb,202);
Require(!history18.Fresh(CombatEvent.Bomb,202)&&history18.Fresh(CombatEvent.Bomb,203),"Reject repeated release and allow the next bomb.");
Require(ArcadeRules.Blast(1,false)==0&&ArcadeRules.Blast(56,true)==0&&ArcadeRules.Blast(float.NaN,true)==0,"No blast outside consent or radius.");
Require(ArcadeRules.Blast(0,true)==1&&ArcadeRules.Blast(34,true)==.5f,"Radial blast falloff.");
Require(SyncRules.Pose(true,8,42)&&SyncRules.Pose(false,1,5)&&!SyncRules.Pose(false,3,5)&&!SyncRules.Pose(false,1,90),"Pose fallback requires tight alignment.");
Require(ArcadeRules.Nearer(25,100,true)&&!ArcadeRules.Nearer(1,25,false)&&!ArcadeRules.Nearer(48,25,true),"Nearest eligible target wins.");
Require(SyncRules.FieldOfView(75,0,12)==75&&SyncRules.FieldOfView(75,310,12)==87&&SyncRules.FieldOfView(75,600,0)==75,"FOV endpoints and off switch.");
float priorFov=75;
for(int speed181=0;speed181<=660;speed181++){
    float f=SyncRules.FieldOfView(75,speed181,12);if(f<priorFov||f>87)throw new Exception("FOV bounds");priorFov=f;
}
Require(priorFov==87,"FOV monotonically bounded through warp speeds.");
Require(SyncRules.PassStrength(210,15,48)>0&&SyncRules.PassStrength(90,15,25)==0&&SyncRules.PassStrength(300,100,25)>0&&SyncRules.PassStrength(300,113,25)==0&&SyncRules.PassStrength(1200,175,25,true)>0&&SyncRules.PassStrength(1200,201,25,true)==0&&SyncRules.PassStrength(200,20,2)==0,"Flyby requires speed, proximity and closing motion.");
foreach(bool prop in new[]{true,false}){
    using var wave=new MemoryStream();FlybySound.Write(wave,prop);var sound=wave.ToArray();
    Require(sound.Length==134444&&BitConverter.ToInt32(sound,24)==32000&&BitConverter.ToInt32(sound,40)==134400,"Flyby sample rate and PCM size "+prop);
    double energy=0,tail=0;
    for(int i=0;i<67200;i++){double value=BitConverter.ToInt16(sound,44+i*2)/32768d;if(i>=9600&&i<16000)energy+=value*value;if(i>=60800)tail+=value*value;}
    Require(energy>10&&tail<energy*.05,"Audible peak and receding tail "+prop);
    if(Environment.GetEnvironmentVariable("FX_AUDIO_PREVIEW")=="1")File.WriteAllBytes(prop?"prop_pass.wav":"pass.wav",sound);
}
foreach(float rate in new[]{.01f,.02f,.03333f}){
    System.Numerics.Vector3 ship=new(0,30,0),cargo=ship-new System.Numerics.Vector3(0,7.5f,0),velocity=default;
    float worst=0;
    for(int i=0;i<20/rate;i++){
        float t=i*rate;
        var motion=new System.Numerics.Vector3(49*MathF.Cos(.8f*t),Math.Clamp((t-4)*42,0,155)-Math.Clamp((t-11)*42,0,155),49*MathF.Sin(.8f*t));
        var error=ship-new System.Numerics.Vector3(0,7.5f,0)-cargo;
        var adjust=new System.Numerics.Vector3(SyncRules.FollowCorrection(error.X),SyncRules.FollowCorrection(error.Y),SyncRules.FollowCorrection(error.Z));
        if(adjust.Length()>38)adjust=System.Numerics.Vector3.Normalize(adjust)*38;
        var step=motion+adjust-velocity;velocity+=step.Length()>185*rate?System.Numerics.Vector3.Normalize(step)*(185*rate):step;
        ship+=motion*rate;cargo+=velocity*rate;
        if(t>1)worst=Math.Max(worst,(ship-cargo-new System.Numerics.Vector3(0,7.5f,0)).Length());
    }
    Require(worst<1.5,"Turning and climbing follow test at step "+rate);
}

for(int kind=0;kind<3;kind++){
    bool good=true;float peak=0;
    for(int y=0;y<=96;y++)for(int x=0;x<=96;x++){
        FxField.Sample(kind,x/96f,y/96f,out var red,out var green,out var blue,out var a);
        good &= a>=0&&a<=1&&red>=0&&red<=1&&green>=0&&green<=1&&blue>=0&&blue<=1;
        if(y==0||y==96||x==96||kind!=0&&x==0)good &= a<.001f;
        peak=Math.Max(peak,a);
    }
    Require(good&&peak>.4f,"Soft edges and bounded RGBA texture "+kind);
}
