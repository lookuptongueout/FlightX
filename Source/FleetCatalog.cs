using System;
namespace DriftFlight {
 public sealed class AircraftProfile {
  public readonly int Id; public readonly string Key,Name,Group,Propulsion;
  public readonly float Dimension,Thrust,Turn,Dry,Boost,Lift;
  public readonly bool Burner,FixedGear,Armed;
  public AircraftProfile(int id,string key,string name,string group,float dimension,float thrust,float turn,float dry,float boost,float lift,bool burner,bool fixedGear,string propulsion,bool armed){
   Id=id;Key=key;Name=name;Group=group;Dimension=dimension;Thrust=thrust;Turn=turn;Dry=dry;Boost=boost;Lift=lift;Burner=burner;FixedGear=fixedGear;Propulsion=propulsion;Armed=armed;
  }
  public bool Imported => Key=="il76" || Key=="falcon" || Key=="sabre" || Key=="seraph" || Key=="banshee" || Key=="pelican" || Key=="ah6" || Key=="mh6" || Key=="ah64" || Key=="ah1s" || Key=="ka52" || Key=="mi28" || Key=="f15" || Key=="f16" || Key=="f22" || Key=="su27" || Key=="su57" || Key=="a10" || Key=="mig29" || Key=="su25" || Key=="spitfire" || Key=="c172" || Key=="c208" || Key=="c130j" || Key=="kc135" || Key=="tu22" || Key=="tu95";
  public bool NoseCamera => Key=="banshee" || Key=="pelican" || Key=="seraph";
  public bool Bomber=>Key=="b1"||Key=="b2"; public bool Countermeasures=>Armed||Bomber;
  public bool MissilePlane=>Armed&&!Hover&&!Bomber;
  public bool CanCycleTargets=>MissilePlane||(Rotor&&Armed);
  public bool Rotor=>Propulsion=="rotor";public bool Hover=>Rotor||Ufo;
  public bool Prop=>Propulsion=="prop";public bool Ufo=>Propulsion=="ufo";
  public float Governor(float speed,bool boost){
   if(Id==0)return FlightTuning.Governor(speed,boost);
   float high=boost&&Burner?Boost:Dry, band=boost&&Burner?35:20;
   float t=Math.Max(0,Math.Min(1,(speed-(high-band))/band));
   return 1-t*t*(3-2*t);
  }
 }
 public static class FleetCatalog {
  public static readonly AircraftProfile[] All={
   new AircraftProfile(0,"f35","F-35 Lightning II","USA",15.73f,1,1,250,365,100,true,false,"jet",true),
   new AircraftProfile(1,"f15","F-15C Eagle","USA",19.5f,1.1f,1.05f,260,385,103,true,false,"jet",true),
   new AircraftProfile(2,"a10","A-10 Thunderbolt II","USA",17.9f,0.72f,0.77f,205,205,80,false,false,"jet",true),
   new AircraftProfile(3,"f16","F-16 Fighting Falcon","USA",15.1f,1.05f,1.16f,255,375,93,true,false,"jet",true),
   new AircraftProfile(4,"f22","F-22 Raptor","USA",18.9f,1.13f,1.08f,265,390,102,true,false,"jet",true),
   new AircraftProfile(5,"c130j","C-130J Super Hercules","USA",26,0.72f,0.49f,180,180,74,false,false,"prop",false),
   new AircraftProfile(6,"kc135","KC-135 Stratotanker","USA",27,0.82f,0.42f,220,220,95,false,false,"jet",false),
   new AircraftProfile(7,"b1","B-1B Lancer","USA",29,0.88f,0.54f,230,330,104,true,false,"jet",false),
   new AircraftProfile(8,"b2","B-2 Spirit","USA",31,0.76f,0.5f,210,210,90,false,false,"jet",false),
   new AircraftProfile(9,"su27","Su-27 Flanker","Russia / USSR",21,1.04f,1.06f,260,375,99,true,false,"jet",true),
   new AircraftProfile(10,"mig29","MiG-29 Fulcrum","Russia / USSR",17.2f,1.02f,1.12f,250,365,95,true,false,"jet",true),
   new AircraftProfile(11,"su25","Su-25 Frogfoot","Russia / USSR",15.5f,0.72f,0.76f,205,205,83,false,false,"jet",true),
   new AircraftProfile(12,"su57","Su-57 Felon","Russia / USSR",19.8f,1.12f,1.12f,265,390,99,true,false,"jet",true),
   new AircraftProfile(13,"an12","An-12BK Cub","Russia / USSR",25,0.68f,0.45f,170,170,75,false,false,"prop",false),
   new AircraftProfile(14,"il76","Il-76 Candid","Russia / USSR",28,0.78f,0.44f,215,215,94,false,false,"jet",false),
   new AircraftProfile(15,"il78","Il-78 Midas","Russia / USSR",28,0.78f,0.42f,210,210,94,false,false,"jet",false),
   new AircraftProfile(16,"tu160","Tu-160 Blackjack","Russia / USSR",30,0.91f,0.51f,245,340,106,true,false,"jet",false),
   new AircraftProfile(17,"tu22","Tu-22 Blinder","Russia / USSR",28,0.84f,0.52f,230,320,98,true,false,"jet",false),
   new AircraftProfile(18,"tu95","Tu-95MR Bear","Russia / USSR",29,0.7f,0.42f,175,175,82,false,false,"prop",false),
   new AircraftProfile(19,"c172","Cessna 172SP Skyhawk","Light aircraft",11,0.47f,0.85f,120,120,53,false,true,"prop",false),
   new AircraftProfile(20,"c208","Cessna 208 Caravan","Light aircraft",12,0.58f,0.68f,155,155,65,false,true,"prop",false),
   new AircraftProfile(21,"spitfire","Supermarine Spitfire Mk Vb","Light aircraft",11,0.69f,1.08f,185,185,65,false,false,"prop",false),
   new AircraftProfile(22,"ufo","UFO • Flying Saucer","Experimental",11,0.95f,1.2f,260,260,70,false,true,"ufo",false),
   new AircraftProfile(23,"ah1s","AH-1 Cobra","Helicopters",13.5f,1,1,239,239,1,false,true,"rotor",true),
   new AircraftProfile(24,"mi28","Mi-28N Havoc","Helicopters",17.2f,.84f,.79f,268,268,1,false,true,"rotor",true),
   new AircraftProfile(25,"ah6","AH-6 Little Bird","Helicopters",8.4f,1.21f,1.31f,214,214,1,false,true,"rotor",true),
   new AircraftProfile(26,"mh6","MH-6 Little Bird","Helicopters",8.4f,1.24f,1.32f,211,211,1,false,true,"rotor",false),
   new AircraftProfile(27,"ka52","Ka-52 Alligator","Helicopters",14.5f,1.08f,1.04f,257,257,1,false,false,"rotor",true),
   new AircraftProfile(28,"ah64","AH-64E Apache Guardian","Helicopters",17.8f,.97f,.96f,260,260,1,false,true,"rotor",true),
   new AircraftProfile(29,"falcon","UH-144 Falcon","Halo",13,1.06f,1.02f,260,260,1,false,true,"rotor",true),
   new AircraftProfile(30,"sabre","YSS-1000 Sabre","Halo",18,1.15f,1.07f,267,390,98,true,true,"jet",true),
   new AircraftProfile(31,"seraph","Seraph","Halo",17,1.1f,1.12f,264,380,97,true,true,"jet",true),
   new AircraftProfile(32,"banshee","Space Banshee","Halo",10,1.14f,1.24f,239,335,81,true,true,"jet",true),
   new AircraftProfile(33,"pelican","Pelican","Halo",20,.91f,.76f,238,238,1,false,true,"rotor",false),
  };
  public static bool Valid(int id)=>id>=0&&id<All.Length;
  public static AircraftProfile Get(int id)=>Valid(id)?All[id]:All[0];
 }
}
