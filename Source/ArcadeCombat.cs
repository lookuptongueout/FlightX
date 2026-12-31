using System;
using System.Collections.Generic;
using UnityEngine;
using UObject=UnityEngine.Object;
namespace DriftFlight.CarX
{
    internal sealed class ArcadeCombat:IDisposable
    {
        const ulong PracticeId=ulong.MaxValue;
        readonly FlightSync sync;
        readonly AircraftAsset assets;
        internal const float ShieldDuration=2.5f;
        readonly SaucerEffects saucer=new SaucerEffects();
        readonly CombatFx fx=new CombatFx();
        readonly ArcadeInventory ammo=new ArcadeInventory();
        readonly List<Bomb> bombs=new List<Bomb>();
        int bombAmmo=WeaponReadout.BombsMax,releaseRemaining;float nextBomb;
        readonly List<Shot> shots=new List<Shot>();
        readonly List<Burst> bursts=new List<Burst>();
        readonly List<FlightSync.TargetInfo> targets=new List<FlightSync.TargetInfo>();
        FlightSession flight;
        CarXBinding drone;OriginalGearAsset droneGear;FlightPresentation droneFx;
        Vector3 droneOrigin;float droneAngle,droneHealth;
        int resetGeneration;
        ulong roomKey,selected;
        float lockProgress,flareUntil,nextMissile,nextGun,nextFlare,noticeUntil;
        string notice="";
        bool wasCombat;
        float warningAt;
        public bool Flaring=>flight!=null&&!flight.Crashed&&Time.time<flareUntil;
        public bool Ready=>flight!=null&&!flight.Crashed;
        readonly Dictionary<ulong,FlightSync.TargetInfo> nativeTargets=new Dictionary<ulong,FlightSync.TargetInfo>();
        float nextNativeScan;
        public string Loadout=>flight!=null&&flight.Profile.Ufo?"LASER "+ammo.Gun+"  SHIELD "+(Flaring?"ACTIVE":Time.time<nextFlare?"RECHARGING":ammo.Flares.ToString()):flight!=null&&flight.Profile.Bomber?"BOMBS "+bombAmmo+"  FLARES "+ammo.Flares+"  BAY "+(flight.BayOpen?"OPEN":flight.BayCommand?"OPENING":"CLOSED"):"MISSILES "+ammo.Missiles+(flight!=null&&flight.Profile.Rotor?"  ROCKETS "+ammo.Rockets:"  GUN "+ammo.Gun)+"  FLARES "+ammo.Flares;
        public string TargetLabel=>selected!=0&&TryTarget(selected,out var t)?
            (selected==PracticeId?"PRACTICE "+Mathf.RoundToInt(droneHealth*100)+"%":t.Name)+"  "+(lockProgress>=1?"LOCKED":"LOCK "+Mathf.RoundToInt(lockProgress*100)+"%"):
            "NO TARGET";
        public bool Incoming{get{foreach(var s in shots)if(s.Kind==CombatEvent.Missile&&s.Target==sync.LocalId&&s.Owner!=sync.LocalId&&!s.Deflected)return true;return false;}}
        public string Message=>Time.time<noticeUntil?notice:"";
        public ArcadeCombat(FlightSync transport,AircraftAsset a){sync=transport;assets=a;sync.OnCombat=Receive;}
        void Say(string msg){notice=msg;noticeUntil=Time.time+2.5f;}
        public void Attach(FlightSession f){
            Detach();flight=f;resetGeneration=f.ResetGeneration;ammo.Rearm();bombAmmo=WeaponReadout.BombsMax;releaseRemaining=0;nextBomb=0;roomKey=sync.SessionKey;wasCombat=sync.CombatReady;
        }
        public void Crash(Vector3 pos){try{ClearShots();fx.Crash(pos);}catch(Exception e){Say("Crash effect: "+CarXBinding.Root(e));}}
        public void Detach(){
            StopVolley();plane.Reset();preview=missile=false;mode=0;nextPrediction=0;lastView=null;fx.Lock(false);flight=null;nativeTargets.Clear();nextNativeScan=0;selected=0;lockProgress=flareUntil=0;nextMissile=nextGun=nextFlare=0;RemoveDrone();ClearShots();sync.LocalFlaring=false;
        }
        void ClearShots(){
            foreach(var b in bombs)Kill(b.Visual);bombs.Clear();releaseRemaining=0;
            foreach(var s in shots)Kill(s.Visual);shots.Clear();foreach(var b in bursts)Kill(b.Visual);bursts.Clear();fx.Clear();saucer.Clear();
        }
        static void Kill(GameObject o){if(o){o.SetActive(false);UObject.Destroy(o);}}
        bool CanFire(){
            if(!Ready){Say("Aircraft disabled");return false;}
            if(!flight.Engine.Ready){Say("Start engine first");return false;}
            return true;
        }
        public void SpawnPractice(){
            if(flight==null||!flight.Profile.Armed||flight.Online){Say("Practice target is solo only");return;}
            RemoveDrone();
            try{
                var b=flight.FlightBody;
                var flat=Vector3.ProjectOnPlane(b.transform.forward,Vector3.up).normalized;if(flat.sqrMagnitude<.1f)flat=Vector3.forward;
                droneOrigin=b.position+flat*145f+Vector3.up*32f;
                droneAngle=0;droneHealth=1;
                drone=assets.Create(droneOrigin,Quaternion.LookRotation(flat),true);
                droneGear=new OriginalGearAsset();droneGear.Build(drone);droneGear.Update(0);
                droneFx=new FlightPresentation(drone);droneFx.StartRemote();
                preview=false;selected=PracticeId;lockProgress=0;Say("Practice target spawned");
            }catch(Exception e){RemoveDrone();Say("Practice target: "+CarXBinding.Root(e));}
        }
        void RemoveDrone(){
            if(drone==null)return;try{droneFx?.Restore();}catch{}try{droneGear?.Restore();}catch{}
            drone.DestroyAircraft();drone=null;droneFx=null;droneGear=null;
            if(selected==PracticeId){selected=0;lockProgress=0;}
        }
        bool TryTarget(ulong id,out FlightSync.TargetInfo t){
            t=new FlightSync.TargetInfo();
            if(id==PracticeId&&flight!=null&&!flight.Online&&drone?.Body&&droneHealth>0){
                t.Id=id;t.Body=drone.Body;t.Position=drone.Body.position;t.Eligible=true;return true;
            }
            if(id==sync.LocalId&&flight!=null&&Ready&&flight.FlightBody){
                t.Id=id;t.Body=flight.FlightBody;t.Position=flight.FlightBody.position;t.Velocity=flight.FlightBody.velocity;t.Eligible=true;t.Disc=flight.Profile.Ufo;t.Flaring=Flaring;return true;
            }
            if(sync.TryTarget(id,out t))return true;
            if(nativeTargets.TryGetValue(id,out t)&&t.Body){t.Position=t.Body.worldCenterOfMass;t.Velocity=t.Body.velocity;return true;}
            return false;
        }
        void RefreshTargets(){
            targets.Clear();
            if(flight!=null&&!flight.Online){
                if(TryTarget(PracticeId,out var p))targets.Add(p);
            }else {
                sync.AddTargets(targets);
                if(Time.unscaledTime>=nextNativeScan){
                    nextNativeScan=Time.unscaledTime+.2f;nativeTargets.Clear();
                    var type=RoomScope.GameType("RaceCar");
                    if(type!=null)foreach(var obj in UObject.FindObjectsByType(type,FindObjectsSortMode.None)){
                        if(!(obj is Component c)||RoomScope.Flag(c,"isLocalPlayer")||RoomScope.Flag(c,"isGhost")||RoomScope.Flag(RoomScope.Get(c,"networkPlayer"),"IsLocal")||(!RoomScope.Flag(c,"isNetworkCar")&&RoomScope.Get(c,"networkPlayer")==null))continue;
                        var b=RoomScope.Get(c,"getRigidbody") as Rigidbody??c.GetComponentInParent<Rigidbody>();
                        if(!b||sync.HiddenMirror(b)||sync.HasAircraft(RoomScope.NetworkId(c)))continue;
                        ulong key=CombatEvent.CarKey(RoomScope.NetworkId(c));
                        if(key==0)key=0xC000000000000000UL|(uint)c.GetInstanceID();
                        nativeTargets[key]=new FlightSync.TargetInfo{Id=key,Body=b,Position=b.worldCenterOfMass,Velocity=b.velocity,Eligible=true,Cosmetic=true};
                    }
                }
                if(flight==null&&sync.CombatReady){
                    var car=RoomScope.Get(RoomScope.StaticGet("PlayerCarControl","instance"),"car");
                    if(car!=null&&RoomScope.Flag(car,"isLocalPlayer")&&RoomScope.Get(car,"getRigidbody") is Rigidbody driver&&driver){
                        var key=CombatEvent.CarKey(RoomScope.NetworkId(car));
                        if(key!=0)nativeTargets[key]=new FlightSync.TargetInfo{Id=key,Body=driver,Eligible=true,Cosmetic=true};
                    }
                }
                foreach(var t in nativeTargets.Values)if(t.Body&&TryTarget(t.Id,out var updated))targets.Add(updated);
            }
        }
        readonly PlaneWeapons plane=new PlaneWeapons();
        bool preview,missile,trigger;
        int mode,queued;
        public string Weapon=>(flight!=null&&flight.Profile.MissilePlane?plane.Missile:missile)?"Missile":flight!=null&&flight.Profile.Rotor?"Rocket":"Gun";
        public string Mode=>WeaponReadout.Mode(mode);
        public int Guns=>ammo.Gun;
        public int Rockets=>ammo.Rockets;
        public int Missiles=>ammo.Missiles;
        public int Bombs=>bombAmmo;
        public int Flares=>ammo.Flares;
        public string Selector=>flight!=null&&flight.Profile.MissilePlane?Weapon.ToUpperInvariant():"PAD "+(missile?"MSL":"RKT")+" • "+Mode.ToUpperInvariant();
        public void StopVolley(){queued=0;trigger=false;plane.Stop();}
        public void PlaneFire(bool fire,bool swap){
            if(!Ready||!flight.Profile.MissilePlane)return;
            switch(plane.Step(fire,swap)){
                case PlaneWeapons.Action.Switched: Say(Weapon+" selected");break;
                case PlaneWeapons.Action.Gun: Gun();break;
                case PlaneWeapons.Action.Launch: FireMissile();break;
            }
        }
        public void HelicopterFire(bool fire,bool swap,bool cycle){
            if(!Ready||!flight.Profile.Armed||!flight.Profile.Rotor){StopVolley();return;}
            if(swap||cycle){
                if(swap)missile=!missile;
                if(cycle)mode=(mode+1)%4;
                queued=0;trigger=fire;Say(Weapon+" • "+Mode);return;
            }
            if(fire&&!trigger)queued=mode==0?1:mode==1?2:mode==2?(missile?ammo.Missiles:12):4;
            trigger=fire;
            if(missile&&queued>0&&(selected==0||lockProgress<1)){
                queued=0;Say("Wait for lock");return;
            }
            if(queued==0||Time.time<(missile?nextMissile:nextGun))return;
            if(!CanFire()){queued=0;return;}
            if(missile){
                if(selected==0||lockProgress<1||!TryTarget(selected,out _)||ammo.Missiles==0){
                    queued=0;Say(ammo.Missiles==0?"Out of missiles":"Wait for lock");return;
                }
                FireMissile();
            }else{
                if(ammo.Rockets==0){Say("Out of rockets");queued=0;return;}
                Gun();
            }
            queued--;
        }
        public void ToggleTarget(bool findOnly=false){
            if(!Ready)return;if(flight.Profile.Bomber){flight.ToggleBay();return;}if(!flight.Profile.Armed)return;
            fx.Lock(false);lockProgress=0;
            queued=0;
            if(!findOnly&&selected!=0){
                if(preview){preview=false;Say("Locking target");return;}
                selected=0;Say("Target cleared");return;
            }
            preview=findOnly;selected=PickTarget(0);
            if(selected==0)Say("No target ahead in lock range");
        }
        ulong PickTarget(ulong current){
            RefreshTargets();
            var b=flight.FlightBody;
            var options=new LockCandidates(current);
            foreach(var t in targets){
                var offset=t.Position-b.position;
                options.Consider(t.Id,offset.sqrMagnitude,Vector3.Dot(b.transform.forward,offset.normalized),t.Eligible);
            }
            return options.Pick();
        }
        public void CycleTarget(){
            if(!Ready||!flight.Profile.CanCycleTargets)return;
            ulong next=PickTarget(selected);
            if(next==0){Say("No target ahead in lock range");return;}
            if(next==selected){Say("No other target in range");return;}
            // Never carry a helicopter salvo across a target change.
            queued=0;selected=next;preview=false;lockProgress=0;fx.Lock(false);
            Say("Locking target");
        }
        public void Tick(float dt)
        {
            ulong key=sync.SessionKey;
            bool enabled=sync.CombatReady;
            if(roomKey!=key||wasCombat&&!enabled){nextLaunch=0;ClearShots();selected=0;lockProgress=flareUntil=0;}
            roomKey=key;wasCombat=enabled;
            if(flight==null){sync.LocalFlaring=false;fx.Lock(false);return;}
            if(resetGeneration!=flight.ResetGeneration){
                StopVolley();plane.Reset();preview=false;selected=0;lastView=null;nextPrediction=0;
                resetGeneration=flight.ResetGeneration;ammo.Rearm();bombAmmo=WeaponReadout.BombsMax;releaseRemaining=0;nextBomb=0;ClearShots();flareUntil=0;lockProgress=0;nextMissile=nextGun=nextFlare=0;Say("Aircraft reset / rearmed");
            }
            if(!Ready){selected=0;lockProgress=0;}
            if(Ready&&selected!=0&&TryTarget(selected,out var target)&&!flight.Paused){
                var delta=target.Position-flight.FlightBody.position;
                // Arcade lock: simply keep a selected visible game aircraft within the forward HUD region.
                bool eligible=!preview&&delta.magnitude<460f&&Vector3.Dot(flight.FlightBody.transform.forward,delta.normalized)>.30f;
                float old=lockProgress;lockProgress=ArcadeRules.LockStep(lockProgress,dt,eligible);
                if(old<1&&lockProgress>=1)Say("TARGET LOCKED");
            }else {lockProgress=0;if(!flight.Paused)selected=0;}
            fx.Lock(Ready&&lockProgress>=1&&!flight.Paused&&dt>0);
            if(Incoming&&Time.time>=warningAt){warningAt=Time.time+.54f;fx.PlayNamed("warning",flight.FlightBody.position,1f);}
            sync.LocalFlaring=Flaring;
        }
        Vector3 SpawnPoint(byte kind){
            var b=flight.FlightBody;
            if(kind==CombatEvent.Gun){
                Vector3 muzzle;
                switch(flight.Profile.Key){
                    case "ah1s":muzzle=new Vector3(0,-1.08f,5.74f);break;
                    case "mi28":muzzle=new Vector3(-.007f,-.797f,5.53f);break;
                    case "ah6":muzzle=new Vector3(-1.34f,-.59f,1.2f);break;
                    case "ka52":muzzle=new Vector3(1.07f,-.52f,3.38f);break;
                    case "f35":muzzle=new Vector3(-1.12f,.33f,3.53f);break;
                    case "f15":muzzle=new Vector3(1.28f,.06f,3.62f);break;
                    case "a10":muzzle=new Vector3(-.10f,-.53f,8.18f);break;
                    case "f16":muzzle=new Vector3(-.79f,-.13f,2.43f);break;
                    case "f22":muzzle=new Vector3(1.02f,-.04f,3.84f);break;
                    case "su27":muzzle=new Vector3(1.26f,-.12f,4.32f);break;
                    case "mig29":muzzle=new Vector3(-1.08f,-.16f,2.67f);break;
                    case "su25":muzzle=new Vector3(-.21f,-.61f,6.76f);break;
                    case "su57":muzzle=new Vector3(1.28f,-.08f,3.4f);break;
                    default:muzzle=new Vector3(0,0,flight.Profile.Dimension*.44f);break;
                }
                return b.transform.TransformPoint(muzzle);
            }
            if(kind==CombatEvent.Rocket)return b.transform.TransformPoint(new Vector3(
                (ammo.Rockets%2==0?-1:1)*flight.Profile.Dimension*.115f,-.48f,flight.Profile.Dimension*.12f));
            if(flight.AircraftId==0)return b.transform.TransformPoint(kind==CombatEvent.Flare?new Vector3(0,-.4f,-6.5f):
                kind==CombatEvent.Missile?new Vector3(ammo.Missiles%2==0?-1.0f:1.0f,-1.15f,1.3f):new Vector3(0,-.15f,7.8f));
            float d=flight.Profile.Dimension;
            return b.transform.TransformPoint(kind==CombatEvent.Flare?new Vector3(0,-d*.045f,-d*.24f):
                kind==CombatEvent.Missile?new Vector3((ammo.Missiles%2==0?-1:1)*d*.10f,-d*.052f,d*.14f):
                new Vector3(0,-d*.025f,d*.43f));
        }
        bool Emit(byte kind,ulong target){
            Vector3 origin=SpawnPoint(kind),dir=flight.FlightBody.transform.forward;
            if(!ammo.Available(kind)){Say("Out of "+(kind==CombatEvent.Missile?"missiles":kind==CombatEvent.Rocket?"rockets":kind==CombatEvent.Gun?"ammunition":"flares"));return false;}
            // Car targets use their stable room ID for a purely visual projectile.
            byte effect=kind==CombatEvent.Missile&&nativeTargets.ContainsKey(target)?CombatEvent.CarMissile:kind;
            if(flight.Online&&sync.CombatReady){
                ulong destination=effect==CombatEvent.CarMissile&&(target>>62)!=2?0:target;
                if(!sync.SendCombat(effect,destination,origin,dir)&&effect==CombatEvent.Missile){Say("Missile send failed");return false;}
            }
            ammo.Spend(kind);Create(effect,sync.LocalId,target,origin,dir);
            return true;
        }
        public void FireMissile(){
            if(!CanFire()||Time.time<nextMissile)return;
            if(flight.Profile.Bomber){
                if(!flight.BayOpen){Say("Open bomb bay first");return;}
                if(flight.Grounded){Say("Airborne release only");return;}
                if(bombAmmo<=0){Say("Out of bombs");return;}
                releaseRemaining=Math.Min(12,bombAmmo);nextMissile=Time.time+1f;return;
            }
            if(!flight.Profile.Armed)return;
            if(selected==0||lockProgress<1||!TryTarget(selected,out _)){Say("Select a target and wait for LOCKED");return;}
            if(Emit(CombatEvent.Missile,selected)){nextMissile=Time.time+1.25f;Say("Missile launched");}
        }
        public void Gun(){
            if(flight==null||!(flight.Profile.Armed||flight.Profile.Ufo)||Time.time<nextGun)return;
            bool rocket=flight.Profile.Rotor;
            nextGun=ArcadeRules.NextShot(Time.time,nextGun,rocket?ArcadeRules.RocketInterval:ArcadeRules.GunInterval);
            if(CanFire())Emit(rocket?CombatEvent.Rocket:CombatEvent.Gun,0);
        }
        public void Flare(){
            if(!Ready||Time.time<nextFlare)return;
            if(flight.Profile.Ufo){
                if(!flight.Engine.Ready||ammo.Flares==0)return;
                if(Emit(CombatEvent.Flare,0)){
                    nextFlare=Time.time+7;flareUntil=Time.time+ShieldDuration;
                    Say("Barrier shield active");
                }
                return;
            }
            if(!flight.Profile.Countermeasures)return;
            nextFlare=Time.time+ArcadeRules.FlareInterval;
            if(Emit(CombatEvent.Flare,0)){flareUntil=Time.time+ArcadeRules.FlareSeconds;Say("Flares deployed");}
        }
        void Receive(CombatEvent ev){
            if(ev==null)return;
            // The room can become ready before a driver has attached to a flight.
            if(flight==null&&roomKey!=sync.SessionKey){ClearShots();roomKey=sync.SessionKey;}
            if(ev.Kind==CombatEvent.Bomb){
                if(bombs.Count<144)Drop(new Vector3(ev.V[0],ev.V[1],ev.V[2]),new Vector3(ev.V[3],ev.V[4],ev.V[5]),ev.Sender);
                return;
            }
            if(!sync.CombatReady)return;
            var pos=new Vector3(ev.V[0],ev.V[1],ev.V[2]);var dir=new Vector3(ev.V[3],ev.V[4],ev.V[5]).normalized;
            Create(ev.Kind,ev.Sender,ev.Target,pos,dir);
        }
        void Create(byte kind,ulong owner,ulong target,Vector3 pos,Vector3 dir){
            if((kind==CombatEvent.Gun||kind==CombatEvent.Flare)&&TryTarget(owner,out var source)&&source.Disc){
                if(kind==CombatEvent.Flare){saucer.Shield(source.Body,ShieldDuration);return;}
                var pulse=new Shot{Kind=kind,Owner=owner,Pos=pos,Dir=dir,Speed=10000};
                RefreshTargets();
                bool hit=Intercept(pulse,pos+dir*(GunSpeed*GunLife),out ulong who,out var end);
                saucer.Beam(source.Body,pos,source.Body.transform.right,end,hit);
                if(hit)Hit(pulse,who,end,true);
                return;
            }
            if(shots.Count>=180)return;
            try{
                if(kind==CombatEvent.Flare){
                    var right=Vector3.Cross(Vector3.up,dir).normalized;if(right.sqrMagnitude<.1f)right=Vector3.right;
                    for(int i=0;i<2&&shots.Count<180;i++){
                        float side=(i%2==0?1f:-1f);
                        var d=(-dir*.7f+right*side*(.48f+UnityEngine.Random.Range(-.12f,.12f))-Vector3.up*(.4f+UnityEngine.Random.Range(-.12f,.12f))).normalized;
                        Add(kind,owner,0,pos+right*side*.7f,d,24f,2.25f);
                    }
                    fx.Play(kind,pos,.48f);return;
                }
                bool guided=CombatEvent.Guided(kind),rocket=kind==CombatEvent.Rocket;
                Add(kind,owner,target,pos,dir,guided?ArcadeRules.ChaseSpeed:rocket?ArcadeRules.RocketSpeed:GunSpeed,
                    guided?ArcadeRules.ChaseLife:rocket?ArcadeRules.RocketLife:GunLife);
                fx.Play(CombatEvent.Explosive(kind)?CombatEvent.Missile:kind,pos,guided?.65f:.35f);
            }catch(Exception e){Say("Effect unavailable: "+CarXBinding.Root(e));}
        }
        void Add(byte kind,ulong owner,ulong target,Vector3 pos,Vector3 d,float speed,float life){
            GameObject visual;
            try{visual=fx.Projectile(kind,pos,d);}
            catch(Exception e){visual=new GameObject("DriftFlight_SilentProjectile");visual.transform.position=pos;Say("Projectile visual unavailable: "+CarXBinding.Root(e));}
            shots.Add(new Shot{Kind=kind,Owner=owner,Target=target,Pos=pos,Dir=d,Speed=speed,Life=life,Visual=visual});
        }
        static float SegmentFraction(Vector3 a,Vector3 b,Vector3 p){
            var v=b-a;float n=v.sqrMagnitude;return n<.0001f?0:Mathf.Clamp01(Vector3.Dot(p-a,v)/n);
        }
        bool Intercept(Shot s,Vector3 next,out ulong who,out Vector3 point){
            who=0;point=next;ulong hitWho=0;Vector3 hitPoint=next;
            float nearest=1.001f;Vector3 move=next-s.Pos;float dist=move.magnitude;
            if(dist<=.001f)return false;
            // World colliders absorb all projectiles. Player hit detection uses their
            // actual collider geometry rather than a large target-center sphere.
            foreach(var hit in Physics.RaycastAll(s.Pos,move/dist,dist,~0,QueryTriggerInteraction.Ignore)){
                if(!hit.collider||hit.rigidbody||BarrierFilter.Marked(hit.collider))continue;float fraction=hit.distance/dist;
                if(fraction<nearest){nearest=fraction;hitWho=0;hitPoint=hit.point;}
            }
            if(CombatEvent.Explosive(s.Kind)||s.Kind==CombatEvent.Gun){
                if(!s.Deflected||s.Kind==CombatEvent.Gun){
                    foreach(var t in targets)CheckTarget(t);
                    if(TryTarget(sync.LocalId,out var local))CheckTarget(local);
                }
            }
            who=hitWho;point=hitPoint;return nearest<=1f;
            void CheckTarget(FlightSync.TargetInfo t){
                if(!t.Eligible||t.Id==s.Owner||s.Kind==CombatEvent.Missile&&t.Flaring&&!t.Disc)return;
                if(s.Kind==CombatEvent.CarMissile){if(!t.Cosmetic||t.Id!=s.Target)return;}
                else if(t.Cosmetic&&s.Owner!=sync.LocalId&&flight!=null)return;
                if(!t.Body)return;
                var bounds=t.Body.worldCenterOfMass;
                bool tracked=CombatEvent.Guided(s.Kind)&&s.Target==t.Id;
                Vector3 travel=s.Speed<1000f?t.Velocity*(dist/s.Speed):Vector3.zero;
                if(Vector3.Distance(s.Pos,bounds)>dist+26f+travel.magnitude)return;
                Ray ray=new Ray(s.Pos,move/dist);
                foreach(var c in t.Body.GetComponentsInChildren<Collider>(true)){
                    if(!c||!c.enabled||c.isTrigger||!c.gameObject.activeInHierarchy)continue;
                    // Collider.Raycast includes actual surface intersections; ClosestPoint
                    // handles the next step beginning inside an existing collision shape.
                    if(c is BoxCollider box){
                        // Our kinematic practice and peer proxies may have native contact
                        // disabled; test their actual oriented box geometry independently.
                        var a=box.transform.InverseTransformPoint(s.Pos)-box.center;
                        var d=box.transform.InverseTransformPoint(next-travel)-box.center-a;
                        var ext=box.size*.5f;
                        float padding=tracked?ArcadeRules.Fuse:s.Kind==CombatEvent.Rocket?.45f:0f;
                        if(ArcadeRules.HullEntry(a.x,a.y,a.z,d.x,d.y,d.z,ext.x,ext.y,ext.z,padding,nearest,out float enter)){
                            nearest=enter;hitWho=t.Id;hitPoint=Vector3.Lerp(s.Pos,next,enter);
                        }
                    }else if(c.Raycast(ray,out RaycastHit h,dist)){
                        float f=h.distance/dist;if(f<nearest){nearest=f;hitWho=t.Id;hitPoint=h.point;}
                    }else if((c.ClosestPoint(s.Pos)-s.Pos).sqrMagnitude<.0001f&&nearest>0){nearest=0;hitWho=t.Id;hitPoint=s.Pos;}
                }
            }
        }
        void Hit(Shot s,ulong who,Vector3 point,bool laser=false){
            if(who!=0&&TryTarget(who,out var t)&&t.Disc&&t.Flaring){saucer.Ripple(t.Body,point);return;}
            try{if(!laser&&bursts.Count<32)bursts.Add(new Burst{Visual=fx.Burst(point,CombatEvent.Explosive(s.Kind)),Large=CombatEvent.Explosive(s.Kind),Life=CombatEvent.Explosive(s.Kind)?.45f:.18f});}catch{}
            if(who==0)return;
            float damage=ArcadeRules.Damage(s.Kind);
            if(damage<=0)return;
            if(nativeTargets.ContainsKey(who)){Say("CAR IMPACT — local effects only");return;}
            if(who==sync.LocalId&&ArcadeRules.AcceptLocalDamage(Ready&&sync.CombatReady,sync.TryTarget(s.Owner,out _),s.Owner==sync.LocalId)){
                flight.ApplyCombatDamage(damage,s.Dir,s.Kind==CombatEvent.Missile,point);Say(s.Kind==CombatEvent.Missile?"MISSILE HIT":s.Kind==CombatEvent.Rocket?"ROCKET HIT":laser?"LASER HIT":"GUN HIT");
            }
            if(who==PracticeId&&flight!=null&&!flight.Online){
                droneHealth=ArcadeRules.Integrity(droneHealth,damage);
                if(droneHealth<=0){RemoveDrone();Say("Practice target destroyed");}
                else Say("Practice target "+Mathf.RoundToInt(droneHealth*100)+"% integrity");
            }
            // Remote damage is never commanded by the shooter; the recipient independently evaluates the game overlap.
        }
        float nextLaunch;
        void Drop(Vector3 pos,Vector3 velocity,ulong owner){
            var forward=velocity.sqrMagnitude>.001f?velocity.normalized:Vector3.down;
            bombs.Add(new Bomb{Pos=pos,Velocity=velocity,Life=30f,Owner=owner,
                Armed=owner!=sync.LocalId&&sync.CombatReady&&sync.TryTarget(owner,out _),
                Visual=fx.BombProjectile(pos,forward)});
        }
        void Blast(Bomb bomb,RaycastHit hit){
            try{fx.BombBlast(hit.point,hit.normal);}catch(Exception ex){Say("Blast visuals: "+CarXBinding.Root(ex));}
            if(!bomb.Armed||!sync.CombatReady||!sync.TryTarget(bomb.Owner,out var bomber)||!bomber.Body||
               sync.Scope==null||!sync.Scope.Valid||RoomScope.Paused)return;
            Rigidbody body;
            if(flight!=null){
                if(!flight.Online||flight.Crashed||flight.BeingCarried||!flight.Valid)return;
                body=flight.FlightBody;
            }else{
                var control=RoomScope.StaticGet("PlayerCarControl","instance");
                var car=RoomScope.Get(control,"car") as Component;
                if(!car||!RoomScope.Flag(car,"isLocalPlayer")||RoomScope.Flag(control,"blockControl"))return;
                body=RoomScope.Get(car,"getRigidbody") as Rigidbody;
            }
            if(!body||body.isKinematic)return;
            Vector3 delta=body.worldCenterOfMass-hit.point;
            float power=ArcadeRules.Blast(delta.magnitude,true);
            if(power<=0)return;
            Vector3 origin=hit.point+hit.normal*.25f;
            Vector3 path=body.worldCenterOfMass-origin;
            foreach(var h in Physics.RaycastAll(origin,path.normalized,path.magnitude,~0,QueryTriggerInteraction.Ignore))
                if(h.collider&&!h.rigidbody)return;
            var away=Vector3.ProjectOnPlane(delta,Vector3.up).normalized;
            if(flight!=null){if(flight.Profile.Ufo&&Flaring){saucer.Ripple(body,hit.point);return;}flight.ApplyCombatDamage(power,away+Vector3.up,false,hit.point);return;}
            if(Time.time<nextLaunch)return;
            nextLaunch=Time.time+.85f;
            float lift=Mathf.Max(0,13f*power-Mathf.Max(0,body.velocity.y));
            body.AddForce(away*(11f*power)+Vector3.up*lift,ForceMode.VelocityChange);
        }
        public void FixedStep(float dt,bool gunHeld)
        {
            if(flight!=null&&flight.Paused)return;
            if(flight!=null&&resetGeneration!=flight.ResetGeneration)Tick(0);
            if(gunHeld&&flight!=null&&!flight.Profile.MissilePlane)Gun();
            if(drone?.Body){
                droneAngle+=dt*.35f;
                var next=droneOrigin+new Vector3(Mathf.Sin(droneAngle)*24f,Mathf.Sin(droneAngle*.65f)*5f,(Mathf.Cos(droneAngle)-1f)*24f);
                var d=next-drone.Body.position;if(d.sqrMagnitude>.0001f)drone.Body.MoveRotation(Quaternion.LookRotation(d.normalized));
                drone.Body.MovePosition(next);droneFx?.UpdateRemote(.65f,110f,false,0,.24f,0,false);
            }
            if(flight!=null&&flight.Profile.Bomber&&Ready&&releaseRemaining>0){
                if(!flight.BayOpen||flight.Grounded){releaseRemaining=0;}
                else if(Time.time>=nextBomb){
                    nextBomb=Time.time+.20f;releaseRemaining--;bombAmmo--;
                    var body=flight.FlightBody;var pos=body.transform.TransformPoint(new Vector3(0,-flight.Profile.Dimension*.07f,0));
                    var vel=body.velocity-body.transform.up*2.5f;
                    Drop(pos,vel,sync.LocalId);
                    if(flight.Online)sync.SendCombat(CombatEvent.Bomb,0,pos,vel);
                }
            }
            for(int i=bombs.Count-1;i>=0;i--){
                var b=bombs[i];b.Life-=dt;b.Velocity+=Physics.gravity*dt;var next=b.Pos+b.Velocity*dt;
                var delta=next-b.Pos;float len=delta.magnitude;RaycastHit? nearest=null;
                if(len>.001f)foreach(var h in Physics.RaycastAll(b.Pos,delta/len,len,~0,QueryTriggerInteraction.Ignore)){
                    // Resolve against the local map. No network hit or force commands.
                    if(!h.collider||h.rigidbody||BarrierFilter.Marked(h.collider))continue;if(!nearest.HasValue||h.distance<nearest.Value.distance)nearest=h;
                }
                if(nearest.HasValue){try{Blast(b,nearest.Value);}catch{}Kill(b.Visual);bombs.RemoveAt(i);continue;}
                if(b.Life<=0||!b.Visual){Kill(b.Visual);bombs.RemoveAt(i);continue;}
                b.Pos=next;b.Visual.transform.SetPositionAndRotation(next,Quaternion.LookRotation(b.Velocity.normalized));
            }
            RefreshTargets();
            foreach(var t in targets)if(t.Disc&&t.Flaring)saucer.Shield(t.Body,.10f);
            for(int i=shots.Count-1;i>=0;i--){
                var s=shots[i];s.Life-=dt;
                bool liveOwner=s.Owner==sync.LocalId?(flight!=null&&Ready):sync.TryTarget(s.Owner,out _);
                // A missing remote pose should not erase an accepted launch. Keep
                // its visual briefly, but damage still requires a live sync match.
                s.OwnerMissing=liveOwner?0:s.OwnerMissing+dt;
                if(s.Life<=0||s.OwnerMissing>.30f){Kill(s.Visual);shots.RemoveAt(i);continue;}
                if(CombatEvent.Guided(s.Kind)&&!s.Deflected){
                    bool targetAvailable=TryTarget(s.Target,out var target);
                    if(targetAvailable)s.Missing=0;else s.Missing+=dt;
                    if(targetAvailable&&(!target.Flaring||target.Disc)){
                        var offset=target.Body.worldCenterOfMass-s.Pos;
                        var aim=offset+target.Velocity*ArcadeRules.Lead(offset.magnitude,s.Speed);
                        if(aim.sqrMagnitude>.001f)s.Dir=Vector3.RotateTowards(s.Dir,aim.normalized,dt*5.8f,0);
                    }else if(targetAvailable||s.Missing>.32f){s.Deflected=true;s.Target=0;s.Life=Mathf.Min(s.Life,1.2f);s.Dir=(s.Dir+Vector3.up*.30f).normalized;}
                }
                if(s.Kind==CombatEvent.Flare)s.Dir=(s.Dir-Vector3.up*(dt*.45f)).normalized;
                var next=Next(s,dt);
                if(s.Kind!=CombatEvent.Flare&&Intercept(s,next,out ulong who,out Vector3 point)){
                    Hit(s,who,point);Kill(s.Visual);shots.RemoveAt(i);continue;
                }
                if(s.Kind==CombatEvent.Gun)AdvanceGun(s,dt);
                s.Pos=next;if(s.Visual)s.Visual.transform.SetPositionAndRotation(next,Quaternion.LookRotation(s.Dir));
            }
            for(int i=bursts.Count-1;i>=0;i--){
                var b=bursts[i];b.Life-=dt;
                if(b.Life<=0||!b.Visual){Kill(b.Visual);bursts.RemoveAt(i);continue;}
                b.Visual.transform.localScale+=Vector3.one*(b.Large?12f:3f)*dt;
            }
        }
        const float GunSpeed=310f,GunLife=.85f;
        static Vector3 Next(Shot s,float dt)=>s.Pos+s.Dir*s.Speed*dt+(s.Kind==CombatEvent.Gun?Physics.gravity*(.5f*dt*dt):Vector3.zero);
        static void AdvanceGun(Shot s,float dt){
            var v=s.Dir*s.Speed+Physics.gravity*dt;
            s.Dir=v.normalized;s.Speed=v.magnitude;
        }
        readonly Shot prediction=new Shot{Kind=CombatEvent.Gun};
        Vector3 impact,localHit,smoothHit;
        string lastView;
        float nextPrediction;
        void Predict(){
            var s=prediction;bool rocket=flight.Profile.Rotor;
            s.Kind=rocket?CombatEvent.Rocket:CombatEvent.Gun;s.Speed=rocket?ArcadeRules.RocketSpeed:GunSpeed;s.Owner=sync.LocalId;s.Pos=SpawnPoint(s.Kind);s.Dir=flight.FlightBody.transform.forward;
            float dt=Time.fixedDeltaTime;
            for(float age=dt;age<(rocket?ArcadeRules.RocketLife:GunLife);age+=dt){
                var next=Next(s,dt);
                if(Intercept(s,next,out _,out impact))return;
                if(!rocket)AdvanceGun(s,dt);s.Pos=next;
            }
            impact=s.Pos;
        }
        // Car view has no aircraft HUD. Draw a minimum-width streak independently
        // of the particle budget so high-speed tracers remain visible at range.
        public void DrawDriverShots(){
            if(flight!=null||Event.current.type!=EventType.Repaint||!sync.CombatReady||shots.Count==0)return;
            var cam=Camera.main;if(!cam)return;
            foreach(var s in shots){
                if(s.Kind==CombatEvent.Flare||s.Owner==sync.LocalId)continue;
                var a=cam.WorldToScreenPoint(s.Pos);
                if(a.z<.25f||a.z>1000||a.x<0||a.x>Screen.width||a.y<0||a.y>Screen.height)continue;
                var ray=s.Pos-cam.transform.position;
                if(Physics.Raycast(cam.transform.position,ray.normalized,out var blocker,ray.magnitude,~0,QueryTriggerInteraction.Ignore)&&!blocker.rigidbody)continue;
                bool gun=s.Kind==CombatEvent.Gun;
                var b=cam.WorldToScreenPoint(s.Pos-s.Dir*(gun?6f:4f));
                Vector2 head=new Vector2(a.x,Screen.height-a.y),tail=new Vector2(b.x,Screen.height-b.y);
                if(b.z<.2f||(tail-head).sqrMagnitude<4)tail=head+Vector2.right*2f;
                FlightHud.Line(tail,head,gun?2:3,new Color(1,.48f,.08f,.85f));
                FlightHud.Line(tail,head,1,new Color(1,.96f,.76f,1));
            }
        }
        public void DrawTarget(){
            if(flight==null||!Ready||!flight.Profile.Armed||Event.current.type!=EventType.Repaint)return;
            var camera=Camera.main;if(!camera)return;
            var axis=camera.transform.position+flight.FlightBody.transform.forward*1000;
            var mount=flight.FlightBody.transform;
            if(Time.unscaledTime>=nextPrediction){
                Predict();localHit=mount.InverseTransformPoint(impact);nextPrediction=Time.unscaledTime+.02f;
            }
            var hit=camera.WorldToScreenPoint(mount.TransformPoint(localHit));
            if(lastView!=flight.View||hit.z<=0||smoothHit.z<=0)smoothHit=hit;
            else{
                var error=smoothHit-hit;error.z=0;
                smoothHit=hit+Vector3.ClampMagnitude(error,Screen.height*.009f)*(1-FlightTuning.SightBlend(Time.unscaledDeltaTime));
            }
            lastView=flight.View;
            FlightHud.Sight(camera.WorldToScreenPoint(axis),smoothHit);
            if(selected==0||!TryTarget(selected,out var target))return;
            var screen=camera.WorldToScreenPoint(target.Position);
            if(screen.z<=0||screen.x<0||screen.x>Screen.width||screen.y<0||screen.y>Screen.height)return;
            Color old=GUI.color;GUI.color=lockProgress>=1?new Color(.3f,1f,.38f):new Color(1,.85f,.27f);
            float halfW=22,halfH=22;
            if(target.Body){
                foreach(var col in target.Body.GetComponentsInChildren<Collider>()){
                    if(!col.enabled)continue;
                    var bounds=col.bounds;
                    for(int i=0;i<8;i++){
                        var p=camera.WorldToScreenPoint(bounds.center+Vector3.Scale(bounds.extents,new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1)));
                        if(p.z<=0)continue;halfW=Mathf.Max(halfW,Mathf.Abs(p.x-screen.x)+5);halfH=Mathf.Max(halfH,Mathf.Abs(p.y-screen.y)+5);
                    }
                }
            }
            halfW=Mathf.Min(halfW,Screen.width*.24f);halfH=Mathf.Min(halfH,Screen.height*.24f);
            float x=screen.x-halfW,y=Screen.height-screen.y-halfH,w=halfW*2,h=halfH*2,thickness=lockProgress>=1?3f:2f;
            var tex=Texture2D.whiteTexture;
            GUI.DrawTexture(new Rect(x,y,w,thickness),tex);GUI.DrawTexture(new Rect(x,y+h-thickness,w,thickness),tex);
            GUI.DrawTexture(new Rect(x,y,thickness,h),tex);GUI.DrawTexture(new Rect(x+w-thickness,y,thickness,h),tex);
            GUI.Label(new Rect(screen.x-50,Screen.height-screen.y+halfH,150,25),lockProgress>=1?"LOCKED":Mathf.RoundToInt(lockProgress*100)+"%");
            GUI.color=old;
        }
        public void Dispose(){sync.OnCombat=null;Detach();fx.Dispose();saucer.Dispose();}
        sealed class Bomb{public ulong Owner;public bool Armed;public Vector3 Pos,Velocity;public float Life;public GameObject Visual;}
        sealed class Shot{public byte Kind;public ulong Owner,Target;public Vector3 Pos,Dir;public float Speed,Life,Missing,OwnerMissing;public GameObject Visual;public bool Deflected;}
        sealed class Burst{public GameObject Visual;public float Life;public bool Large;}
    }
}
