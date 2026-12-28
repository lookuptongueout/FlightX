using DriftFlight;
using DriftFlight.CarX;
static class Release185 {
    public static void Run(Action<bool,string> check){
        foreach(var (mesh,h,n) in new[]{("tile7_LA_GlassWall_col",194f,50),("tile3_Ebisu_Glass_Col",238f,138),("tile5_out_wall_col",84f,13),("tile5_col_glass_wall",44.7f,7),("tile2_nring_col_wall",151.5f,23),("tile2_col_wall",40.9f,31),("tile4_barrer_col",62.1f,8)})
            check(FlightTuning.MapCurtain(mesh,h,n),"Boundary mesh "+mesh);
        foreach(var name in new[]{"tile4_wall_col","tile4_wall_concrete","tile1_fence055","tile8_Cliff_Col","tile7_road_col","tile2_terrain","tile2_col_wall","tile4_barrer_col","tile5_out_wall_col","glass","tower"})
            check(!FlightTuning.MapCurtain(name,55,12),"Keep solid "+name);
        check(!FlightTuning.MapCurtain("tile5_col_glass_wall",4,8)&&!FlightTuning.MapCurtain("tile5_col_glass_wall",45,900),"Reject low or detailed walls");
        check(Math.Abs(FlightTuning.SightBlend(.02f)-(1-Math.Pow(1-FlightTuning.SightBlend(.01f),2)))<1e-5,"Sight damping frame independence");
        check(FlightTuning.CollectiveInput(true,false,0)==1&&FlightTuning.CollectiveInput(false,true,0)==-1,"Signed up and down commands");
        check(FlightTuning.CollectiveInput(false,false,0)==0&&FlightTuning.CollectiveInput(true,true,.8f)==0,"Released or opposing inputs return to neutral");
        check(FlightTuning.CollectiveInput(false,false,-.43f)==-.43f&&FlightTuning.CollectiveInput(false,false,2)==1,"Analog collective is proportional and bounded");
        foreach(var profile in FleetCatalog.All.Where(p=>p.Hover)){
            foreach(float speed in new[]{-15f,0f,11f,22f,80f}){
                float Lift(float input)=>FlightTuning.LiftRatio(profile.Ufo,input,profile.Thrust,speed);
                string where=profile.Key+" at "+speed+" m/s";
                check(Lift(0)==0&&Lift(1)>1&&Lift(-1)<0,"Release removes lift, up climbs, down adds thrust "+where);
                check(Lift(-1)<Lift(-.5f)&&Lift(-.5f)<0&&Lift(.5f)>0&&Lift(1)>Lift(.5f),"Proportional thrust "+where);
                check(Math.Abs(Lift(FlightTuning.HoverTrim(profile.Ufo,speed))-1)<.000001f,"Separate autohover trim "+where);
            }
            check(FlightTuning.LiftRatio(profile.Ufo,1,profile.Thrust,0)>1+(profile.Ufo?.86f:.38f*profile.Thrust),"Increased climb reserve "+profile.Key);
            foreach(int hz in new[]{30,50,120}){
                float height=70,target=height,speedY=-2,dt=1f/hz;
                for(int step=0;step<20*hz;step++){
                    float input=step<4*hz?1:step<10*hz?0:step<12*hz?-1:0;
                    float up=step>=5*hz&&step<9*hz?.84f:1;
                    target=FlightTuning.HoldTarget(target,height,input,dt,false);
                    float lever=FlightTuning.HoldLever(profile.Ufo,target-height,speedY,up,profile.Thrust,30,1);
                    float lift=FlightTuning.LiftRatio(profile.Ufo,lever,profile.Thrust,30);
                    speedY+=dt*((lift*up-1)*9.81f*(profile.Ufo?.48f:1)-FlightTuning.VerticalDrag(profile.Ufo,speedY));
                    height+=dt*speedY;
                    if(step==9*hz)check(Math.Abs(height-78)<.2f,"Altitude held in bank "+profile.Key+" "+hz);
                }
                check(Math.Abs(height-74)<.05f&&Math.Abs(speedY)<.05f,"Collective slews then holds "+profile.Key+" "+hz);
            }
            foreach(float initial in new[]{-4f,0f,4f}){
                float released=FlightTuning.CollectiveInput(false,false,0);
                float lift=FlightTuning.LiftRatio(profile.Ufo,released,profile.Thrust,0);
                float acceleration=(lift-1f)*9.81f*(profile.Ufo?.48f:1)-FlightTuning.VerticalDrag(profile.Ufo,initial);
                check(acceleration<0&&initial+acceleration*.02f<initial,"Gravity resumes on release "+profile.Key+" from "+initial);
            }
        }
        check(FlightTuning.LiftRatio(true,0,1,0)==0&&FlightTuning.LiftRatio(true,.60f,1,0)==1,"Disc collective response");
        foreach(var p in FleetCatalog.All.Where(p=>p.Rotor)){
            check(FlightTuning.LiftRatio(false,.60f,p.Thrust,0)==1&&FlightTuning.LiftRatio(false,1,p.Thrust,0)<1.6,"Trim and capped power "+p.Key);
            // Full collective, fixed forward speed and a sustained cyclic rate.
            // Integrate vertical acceleration only. No collision or Unity solver.
            foreach(bool roll in new[]{false,true}){
                float rate=FlightTuning.Cyclic(false,roll,1,p.Turn,165);
                double y=0,v=0;
                for(double t=0;t<360/rate;t+=.01){
                    double lift=FlightTuning.LiftRatio(false,1,p.Thrust,46)*Math.Cos(rate*t*Math.PI/180);
                    v+=.01*((lift-1)*9.81-v*(.125+.006*Math.Min(65,Math.Abs(v))));
                    y+=v*.01;
                }
                check(y< -30,"Vertical model "+p.Key+(roll?" roll ":" flip ")+Math.Round(y)+" m");
            }
        }
        foreach(var p in FleetCatalog.All.Where(p=>p.Armed&&p.Burner&&p.Propulsion=="jet")){
            float kph=320;
            float rate=FlightTuning.FighterRate(kph,1)*(1+.35f*(p.Turn-1));
            float g=kph/3.6f*rate*MathF.PI/180/9.81f;
            check(g>7&&g<10,"Fighter commanded turn acceleration "+p.Key+" "+g.ToString("F1")+" g");
        }
    }
}
