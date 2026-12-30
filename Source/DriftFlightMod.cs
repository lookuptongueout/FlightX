using System;
using System.IO;
using System.Reflection;
using KSL.API;
using UnityEngine;

namespace DriftFlight.CarX
{
    [DefaultExecutionOrder(10000)]
    [KSLMeta("FlightX", "1.8.24", "DriftFlight")]
    public sealed class DriftFlightMod : BaseMod
    {
        FlightSession flight;
        readonly AircraftAsset aircraftAssets=new AircraftAsset();
        FlightSync sync;
        ArcadeCombat combat;
        UfoAbduction tractor;
        string status="Ready. Park any car in an open Freeride area; Ctrl+F9 spawns the selected aircraft.";
        readonly float[] heldAt = new float[13];
        const int PitchUp=0,PitchDown=1,RollRight=2,RollLeft=3,YawRight=4,YawLeft=5,ThrottleUp=6,ThrottleDown=7,Brake=8,Burner=9,Push=10,GunHold=11,FlareHold=12;
        readonly FlightKeys keys=new FlightKeys();
        readonly PadInput pad=new PadInput();
        readonly AirCourse course=new AirCourse();
        bool soundsEnabled=true,nativeMirror=true,showAudio;
        bool assetsReady;
        ReleaseInstall installer;
        Texture2D icon;
        public override Texture2D GetIcon(){if(!icon)icon=Kino.Utils.LoadEmbeddedTexture(Assembly.GetExecutingAssembly(),"DriftFlight.Logo.png");return icon;}
        bool clearCockpit=true;float cockpitFov=93f,speedFov=12f;
        int toggleId;
        string FlightKey=>FlightKeys.LiveName(toggleId,"Ctrl+F9");
        bool collisionDamage=true,firstGuide=true,manualGuide;
        float guideAirTime;
        bool hideSelection,showGarage,showPanel=true,legacy,mouseAim=true,padZoom;
        bool classicHeli,heliMouse=true,ufoMouse=true;
        bool MouseCyclicEnabled=>MouseCyclic.Enabled(pad.Layout,classicHeli,heliMouse,ufoMouse);
        readonly MouseCyclic cyclic=new MouseCyclic();
        bool ModernHeli=>pad.Layout==2&&!classicHeli;
        readonly MousePilot pointer=new MousePilot();
        readonly FlightCursor flightCursor=new FlightCursor();
        readonly PeripheralVision vision=new PeripheralVision();
        readonly UpdateChecker updates=new UpdateChecker();
        float aimSensitivity=1;
        void OnApplicationFocus(bool focused){if(!focused){flightCursor.Release();ClearKeys();}}
        void OnApplicationPause(bool paused){if(paused){flightCursor.Release();ClearKeys();}}
        int centerFrame=-1;
        void CenterView(){
            centerFrame=Time.frameCount;cyclic.Clear();
            pad.CenterLook();pointer.Reset();flight.CenterView();
        }
        void ChangeView(){CenterView();flight.CycleView();}
        void ToggleMouse(){
            if(pad.Layout==3){
                ufoMouse=!ufoMouse;cyclic.Clear();Kino.Prefs.Set("fx1824.ufoMouse",ufoMouse);return;
            }
            if(ModernHeli){
                heliMouse=!heliMouse;cyclic.Clear();Kino.Prefs.Set("fx187.heliMouse",heliMouse);return;
            }
            mouseAim=!mouseAim;pointer.Clear();Kino.Prefs.Set("fx185_mouse",mouseAim);
        }
        bool showPad,showHelp=true,invertKeyboard,armedAfterburner;
        GarageSelector selector;
        bool selectedF35 { get=>selector!=null&&selector.Selected;set{if(selector!=null)selector.Set(value);} }
        float nextAutoSpawn,nextNativeIgnore;
        float keyboardSensitivity=1f,mouseLookSensitivity=2f,padLookSensitivity=2f;
        bool controllerGuide;float keyboardActivity=-100;float crashTime=-1;bool crashReset;

        void MountPack(AssetPack pack){
            PackedAsset.Sidecar=pack;
            assetsReady=true;
            Say("FlightX "+ReleaseRules.Current+" ready • Aircraft asset pack verified.");
        }
        bool TryAssets(){
            try{
                string path=installer?.AssetPath??Path.Combine(Kino.Paths.Mods,"FlightX",AssetPackIdentity.FileName);
                if(installer!=null&&!File.Exists(path))installer.ReusePrevious();
                try{MountPack(new AssetPack(path));}
                catch(InvalidDataException){
                    if(installer==null||!installer.ReusePrevious())throw;
                    MountPack(new AssetPack(path));
                }
                updates.FinishLayout();
                return true;
            }catch(Exception e){
                PackedAsset.Sidecar=null;assetsReady=false;
                Say("Aircraft pack unavailable ("+e.GetType().Name+").");
                return false;
            }
        }
        System.Collections.IEnumerator ReleaseCamera(){
            var end=new WaitForEndOfFrame();
            while(true){yield return end;flight?.EndRender();}
        }
        void Start()
        {
            StartCoroutine(ReleaseCamera());
            try{installer=new ReleaseInstall(Kino.Paths.Mods,Location);}
            catch(Exception ex){Debug.LogWarning("[FlightX] Installer setup failed: "+ex.GetType().Name);}
            updates.Load(installer,()=>assetsReady,MountPack,s=>Debug.LogWarning("[FlightX] "+s));
            try{RaceInput.Start(()=>flight!=null&&crashTime<0&&InputAllowed());}
            catch(Exception ex){Debug.LogWarning("[FlightX] Race input integration unavailable: "+CarXBinding.Root(ex));}
            aimSensitivity=Mathf.Clamp(Kino.Prefs.Get("fx186.mouseAim",1f),.15f,3f);
            TryAssets();
            ClearKeys();
            classicHeli=Kino.Prefs.Get("fx187.classicHeli",false);
            heliMouse=Kino.Prefs.Get("fx187.heliMouse",true);
            ufoMouse=Kino.Prefs.Get("fx1824.ufoMouse",true);
            pad.Load();legacy=Kino.Prefs.Get("fx185_legacy",false);mouseAim=Kino.Prefs.Get("fx185_mouse",true);
            FlightAudioMix.Load();
            try{
                collisionDamage=Kino.Prefs.Get("fx1816.collisionDamage",true);
                firstGuide=!Kino.Prefs.Get("fx1816.guideDismissed",false);
                hideSelection=Kino.Prefs.Get("fx189.hideSelection",false);
                showGarage=Kino.Prefs.Get("fx184_showGarage",false);
                showPanel=Kino.Prefs.Get("fx184_showPanel",true);
            }catch{}
            selector=new GarageSelector(aircraftAssets){Visible=showGarage};
            sync=new FlightSync(aircraftAssets);combat=new ArcadeCombat(sync,aircraftAssets);tractor=new UfoAbduction(sync,keys);
            try{invertKeyboard=Kino.Prefs.Get("v05_kb_invert",false);keyboardSensitivity=FlightTuning.Sensitivity(Kino.Prefs.Get("v05_kb_sensitivity",1f));
                mouseLookSensitivity=Mathf.Clamp(Kino.Prefs.Get("v13_mouseLook",2f),FlightTuning.LookMin,FlightTuning.LookMax);padLookSensitivity=Mathf.Clamp(Kino.Prefs.Get("v13_padLook",2f),FlightTuning.LookMin,FlightTuning.LookMax);
                nativeMirror=Kino.Prefs.Get("v14_nativeMirror",true);soundsEnabled=Kino.Prefs.Get("v12_sound",true);FmodJetAudio.SetEnabled(soundsEnabled);
                speedFov=Mathf.Clamp(Kino.Prefs.Get("fx181_speedFov",12f),0,20);
                aviationHud=Kino.Prefs.Get("v16_aviationHud",true);clearCockpit=Kino.Prefs.Get("v11_clearCockpit",true);cockpitFov=Mathf.Clamp(Kino.Prefs.Get("v11_cockpitFov",93f),75,105);
            }catch{}
            toggleId=Kino.Input.Bind(new[]{KeyCode.LeftControl,KeyCode.F9},ToggleFlight,"FlightX: Toggle flight mode",ActionType.Pressed);
            keys.Bind(KeyCode.F10,()=>{if(InputAllowed()){selectedF35=false;Stop("Despawned aircraft; back to parked car.",true);}},"FlightX: Restore car",ActionType.Pressed);
            keys.Bind(KeyCode.I,()=>WhenFlight(()=>flight.ToggleEngine()),"FlightX: Engine start/stop",ActionType.Pressed);
            keys.Bind(KeyCode.P,()=>WhenFlight(()=>flight.ToggleParking()),"FlightX: Parking brake",ActionType.Pressed);
            keys.Bind(KeyCode.G,()=>WhenFlight(()=>Say(flight.ToggleGear())),"FlightX: Landing gear",ActionType.Pressed);
            BindHold(KeyCode.DownArrow,PitchUp,"Pitch up"); BindHold(KeyCode.UpArrow,PitchDown,"Pitch down");
            keys.Bind(KeyCode.R,()=>WhenFlight(()=>{ClearKeys();armedAfterburner=false;flight.Reset();}),"FlightX: Reset aircraft",ActionType.Pressed);
            keys.Bind(KeyCode.V,()=>WhenFlight(()=>ChangeView()),"FlightX: Camera",ActionType.Pressed);
            keys.Bind(KeyCode.F8,()=>WhenFlight(()=>{if(firstGuide)SetGuide(false);else showHelp=!showHelp;}),"FlightX: Toggle controls guide",ActionType.Pressed);
            BindHold(KeyCode.B,Push,"Ground pushback");
            BindHold(KeyCode.J,GunHold,"Fire gun (hold)");
            keys.Bind(KeyCode.K,()=>{if(InputAllowed()){keyboardActivity=Time.unscaledTime;controllerGuide=false;TargetAction();}},"FlightX: Toggle nearest target / bay / release capture",ActionType.Pressed);
            keys.Bind(KeyCode.F5,()=>{if(InputAllowed())tractor?.Escape();},"FlightX: Escape tractor beam",ActionType.Pressed);
            keys.Bind(KeyCode.L,()=>WhenFlight(SecondaryAction),"FlightX: Missile / bomb / UFO tractor beam",ActionType.Pressed);
            BindHold(KeyCode.N,FlareHold,"Deploy flares (hold)");
            keys.Bind(KeyCode.F6,ToggleFlightMenu,"FlightX: Flight menu / swap aircraft",ActionType.Pressed);
            keys.Bind(KeyCode.F7,()=>WhenFlight(()=>combat?.SpawnPractice()),"FlightX: Solo practice target",ActionType.Pressed);
            BindHold(KeyCode.RightArrow,RollRight,"Roll right / ground steer"); BindHold(KeyCode.LeftArrow,RollLeft,"Roll left / ground steer");
            BindHold(KeyCode.E,YawRight,"Yaw right"); BindHold(KeyCode.Q,YawLeft,"Yaw left");
            BindHold(KeyCode.W,ThrottleUp,"Increase throttle"); BindHold(KeyCode.S,ThrottleDown,"Decrease throttle");
            BindHold(KeyCode.Space,Brake,"Wheel brakes"); keys.Bind(KeyCode.LeftShift,()=>WhenFlight(ToggleBoost),"FlightX: Afterburner toggle",ActionType.Pressed);
            keys.Bind(KeyCode.H,()=>WhenFlight(ToggleSaucerHold),"FlightX: Saucer autohover",ActionType.Pressed);
            keys.Bind(KeyCode.Z,()=>WhenFlight(ToggleMouse),"FlightX: Mouse steering",ActionType.Pressed);
            keys.Bind(KeyCode.C,()=>WhenFlight(pad.ToggleLook),"FlightX: Toggle freelook",ActionType.Pressed);
            keys.Bind(KeyCode.Mouse2,()=>WhenFlight(CenterView),"FlightX: Center camera",ActionType.Pressed);
            keys.Bind(KeyCode.Mouse1,()=>{},"FlightX: Zoom",ActionType.Hold);
            if(assetsReady)Say("FlightX v1.8.24 loaded. Choose an aircraft in FlightX or press "+FlightKey+" in Freeride.");
        }

        void BindHold(KeyCode key,int index,string label)
        {
            keys.Bind(key,()=>{if(flight!=null && InputAllowed()){heldAt[index]=Time.unscaledTime;keyboardActivity=Time.unscaledTime;controllerGuide=false;}},"FlightX: "+label,ActionType.Hold);
        }
        bool Held(int i){return flight!=null && InputAllowed() && Time.unscaledTime-heldAt[i]<.10f;}
        float Axis(int a,int b){return (Held(a)?1f:0f)-(Held(b)?1f:0f);}
        void ClearKeys(){cyclic.Clear();pad.CenterLook();pointer.Reset();padZoom=false;combat?.StopVolley();if(flight!=null)flight.SightZoom=false;for(int i=0;i<heldAt.Length;i++)heldAt[i]=float.NegativeInfinity;}
        void WhenFlight(Action a) { if(flight!=null && InputAllowed()){keyboardActivity=Time.unscaledTime;controllerGuide=false;if(crashTime<0)a();} }

        void TargetAction(){
            if(tractor!=null&&(tractor.Pending||tractor.Captured||flight!=null&&flight.Profile.Ufo)){tractor.TargetAction();return;}
            if(flight!=null&&crashTime<0)combat?.ToggleTarget();
        }
        void SecondaryAction(){
            if(flight!=null&&flight.Profile.Ufo){if(tractor!=null){tractor.ToggleBeam();}return;}
            combat?.FireMissile();
        }
        void LightSwitch(string label,int bit){
            bool value=(flight.Lights&bit)!=0;
            if(Kino.UI.Toggle(label,ref value))flight.Lights=value?flight.Lights|bit:flight.Lights&~bit;
        }
        void ToggleSaucerHold(){if(flight.Profile.Ufo){armedAfterburner=false;flight.SaucerHold=!flight.SaucerHold;}}
        void ToggleBoost(){if(flight.Profile.Ufo)flight.SaucerHold=false;armedAfterburner=!armedAfterburner;}
        bool flightMenu,swapOpen,kinoSwap;
        int pendingSwap=-1;
        Vector2 swapScroll;
        void ToggleFlightMenu(){
            if(!flightMenu&&(flight==null||!InputAllowed()||crashTime>=0))return;
            flightMenu=!flightMenu;swapOpen=false;ClearKeys();
            if(flightMenu)flightCursor.ShowMenu();else flightCursor.Release();
        }
        void DrawFlightMenu(){
            float width=Mathf.Min(Screen.width-20,355),height=Mathf.Min(Screen.height-40,swapOpen?544:207);
            GUILayout.BeginArea(new Rect(Screen.width-width-20,20,width,height),GUI.skin.box);
            GUILayout.Label("FLIGHTX   /   "+flight.Profile.Name);
            if(GUILayout.Button(swapOpen?"Back to flight menu":"Swap aircraft",GUILayout.Height(32)))swapOpen=!swapOpen;
            if(swapOpen){
                swapScroll=GUILayout.BeginScrollView(swapScroll);
                foreach(var p in FleetCatalog.All){
                    if(p.Id==flight.AircraftId)continue;
                    if(GUILayout.Button(p.Name,GUILayout.Height(29)))pendingSwap=p.Id;
                }
                GUILayout.EndScrollView();
            }else{
                if(GUILayout.Button(course.Active||course.Building?"Remove air course":"Summon air course",GUILayout.Height(30))){
                    Say(course.Toggle(flight));ToggleFlightMenu();
                }
                if(course.Active&&GUILayout.Button("Restart air course"))course.Restart(flight);
            }
            if(GUILayout.Button("Return to flight  ["+keys.Name(KeyCode.F6)+"]",GUILayout.Height(30)))ToggleFlightMenu();
            GUILayout.EndArea();
        }
        void SwapAircraft(int id){
            if(flight==null||!FleetCatalog.Valid(id)||id==flight.AircraftId)return;
            if(flightMenu)ToggleFlightMenu();
            kinoSwap=false;
            if(flight.Crashed||crashTime>=0||flight.BeingCarried||tractor.Captured||tractor.Beam||tractor.Pending||flight.Warp){
                Say("Finish recovery, tractor operations or warp before swapping.");return;
            }
            bool cockpit=flight.View=="COCKPIT"||flight.View=="FIRST PERSON";
            FlightSession next;
            try{next=flight.PrepareSwap(aircraftAssets,id);}
            catch(Exception ex){Say("Swap cancelled. "+CarXBinding.Root(ex));return;}
            try{
                Stop("Changing aircraft");
                next.ConfigureCockpit(clearCockpit,cockpitFov,mouseLookSensitivity,padLookSensitivity,speedFov);
                next.Activate();if(cockpit)next.CycleView();
                flight=next;combat.Attach(flight);nextNativeIgnore=0;
                Say("Now flying "+flight.Profile.Name);
            }catch(Exception ex){
                flight=null;selectedF35=false;next.Restore(Say);
                Say("Aircraft activation failed. "+CarXBinding.Root(ex));
            }
        }
        bool InputAllowed()=>!flightMenu&&Application.isFocused&&assetsReady&&!Kino.UI.IsVisible&&!RoomScope.Paused&&(flight==null||!flight.Paused&&!flight.FreeCamera&&!flight.PlayerList)&&!InputFocus.Typing;
        public override void OnUIDraw()
        {
            Kino.UI.Label("FlightX 1.8.24 — standalone aircraft");
            updates.Draw();
            if(!assetsReady){
                Kino.UI.Label(status);
                if(!updates.Busy&&Kino.UI.Button("Retry aircraft asset pack")&&!TryAssets())updates.Retry();
                return;
            }
            if(Kino.UI.Toggle("Show in garage",ref showGarage)){
                Kino.Prefs.Set("fx184_showGarage",showGarage);
                if(selector!=null)selector.Visible=showGarage;
            }
            if(showGarage&&selector!=null&&selector.Custom==null&&
               Kino.UI.Slider(ref selector.DisplayScale,.15f,1f,"Garage aircraft scale "+(selector.DisplayScale*100).ToString("0")+"%"))
                selector.ScalePreview();
            if(Kino.UI.Toggle("Hide aircraft selection panel",ref hideSelection))Kino.Prefs.Set("fx189.hideSelection",hideSelection);
            if(Kino.UI.Toggle("Show flight panel",ref showPanel))Kino.Prefs.Set("fx184_showPanel",showPanel);
            if(Kino.UI.Button(firstGuide?"Dismiss first flight guide":"Show first flight guide"))SetGuide(!firstGuide);
            if(Kino.UI.Toggle("Collision damage",ref collisionDamage)){
                if(flight!=null)flight.CollisionDamage=collisionDamage;
                Kino.Prefs.Set("fx1816.collisionDamage",collisionDamage);
            }
            if(Kino.UI.Toggle("Aviation HUD in first person",ref aviationHud))Kino.Prefs.Set("v16_aviationHud",aviationHud);
            Kino.UI.Label(status);
            if(Kino.UI.Toggle("Sound effects",ref soundsEnabled)){Kino.Prefs.Set("v12_sound",soundsEnabled);FmodJetAudio.SetEnabled(soundsEnabled);}
            if(Kino.UI.Button(showAudio?"Hide audio settings":"Audio settings"))showAudio=!showAudio;
            if(showAudio)FlightAudioMix.Draw();
            if(Kino.UI.Toggle("Invert keyboard pitch",ref invertKeyboard))Kino.Prefs.Set("v05_kb_invert",invertKeyboard);
            if(Kino.UI.Slider(ref keyboardSensitivity,FlightTuning.SensitivityMin,FlightTuning.SensitivityMax,"Keyboard sensitivity "+keyboardSensitivity.ToString("0.00")))Kino.Prefs.Set("v05_kb_sensitivity",keyboardSensitivity);
            if(Kino.UI.Toggle("Clear propellers and removable canopy frames",ref clearCockpit))Kino.Prefs.Set("v11_clearCockpit",clearCockpit);
            if(Kino.UI.Slider(ref speedFov,0f,20f,"FlightX speed FOV +"+speedFov.ToString("0")+"° (0 = off)"))Kino.Prefs.Set("fx181_speedFov",speedFov);
            if(Kino.UI.Slider(ref cockpitFov,75,105,"Cockpit FOV "+cockpitFov.ToString("0")+"°"))Kino.Prefs.Set("v11_cockpitFov",cockpitFov);
            if(Kino.UI.Slider(ref aimSensitivity,.15f,3f,"Mouse aim sensitivity "+aimSensitivity.ToString("0.00")))Kino.Prefs.Set("fx186.mouseAim",aimSensitivity);
            if(Kino.UI.Slider(ref mouseLookSensitivity,FlightTuning.LookMin,FlightTuning.LookMax,"Mouse freelook sensitivity "+mouseLookSensitivity.ToString("0.00")))Kino.Prefs.Set("v13_mouseLook",mouseLookSensitivity);
            if(Kino.UI.Slider(ref padLookSensitivity,FlightTuning.LookMin,FlightTuning.LookMax,"Controller freelook sensitivity "+padLookSensitivity.ToString("0.00")))Kino.Prefs.Set("v13_padLook",padLookSensitivity);
            flight?.ConfigureCockpit(clearCockpit,cockpitFov,mouseLookSensitivity,padLookSensitivity,speedFov);
            if(Kino.UI.Button(showPad?"Hide input settings":"Input settings"))showPad=!showPad;
            if(showPad){
                if(Kino.UI.Toggle("Use 1.8.4 plane bindings",ref legacy))Kino.Prefs.Set("fx185_legacy",legacy);
                if(pad.Layout==2&&Kino.UI.Toggle("Use 1.8.6 helicopter keyboard bindings",ref classicHeli)){
                    Kino.Prefs.Set("fx187.classicHeli",classicHeli);ClearKeys();keys.SelectLayout(classicHeli?2:4);
                }
                Kino.UI.Label(pad.Layout==3?"UFO bindings":pad.Layout==2?"Helicopter bindings":legacy?"Classic plane bindings":"Plane bindings");
                pad.Draw(keys);keys.Draw(pad);}else{pad.Cancel();keys.Cancel();}
            if(flight!=null){
                LightSwitch("Navigation lights",1);LightSwitch("Anti-collision lights",2);
                LightSwitch("Landing lights",4);
            }
            sync?.Draw();tractor?.DrawSettings();
            if(flight!=null&&flight.Profile.Ufo)Kino.UI.Label(tractor?.Guide??"TRACTOR STANDBY");
            if(flight==null){if(Kino.UI.Toggle("Mirror native car position in online Freeride",ref nativeMirror))Kino.Prefs.Set("v14_nativeMirror",nativeMirror);}
            else if(flight.Online)Kino.UI.Label(flight.MirrorStatus+" (change before next flight)");
            Kino.UI.Label("Native visibility follows the game's ordinary sync; use mod-permitted rooms.");
            Kino.UI.Label("Optional WAV overrides: "+FmodJetAudio.OverrideFolder);
            if(flight==null)
            {
                Kino.UI.Label("Enable Show in garage for the picker and aircraft preview.");
                selector?.DrawKsl();
                if(Kino.UI.Button(selectedF35?"Deselect aircraft":"Select aircraft / auto-spawn")){selectedF35=!selectedF35;nextAutoSpawn=0;}
                Kino.UI.Label(selectedF35?"Selected: spawns when Freeride is ready and car is parked.":"Park in a clear area, or select an aircraft before entering Freeride.");
                if(Kino.UI.Button("Scan flight mode (read-only)"))Scan();
            }
            else
            {
                if(Kino.UI.Button(kinoSwap?"Cancel aircraft swap":"Swap aircraft"))kinoSwap=!kinoSwap;
                if(kinoSwap)foreach(var p in FleetCatalog.All)
                    if(p.Id!=flight.AircraftId&&Kino.UI.Button(p.Name)){pendingSwap=p.Id;kinoSwap=false;break;}
                Kino.UI.Label("Engine: "+flight.Engine.Mode+" | Speed: "+flight.Speed.ToString("0")+" km/h");
                if(!string.IsNullOrEmpty(flight.PresentationStatus))Kino.UI.Label(flight.PresentationStatus);
                Kino.UI.Label("Air course: "+course.Summary);
                if(Kino.UI.Button(course.Active||course.Building?"Remove air course":"Summon air course at aircraft"))Say(course.Toggle(flight));
                if(course.Active&&Kino.UI.Button("Restart air course"))course.Restart(flight);
                if(Kino.UI.Button("Restore original car")){selectedF35=false;Stop("Returning to original car.",true);}
            }
        }

        void Scan()
        {
            try
            {
                string path=Path.Combine(Application.persistentDataPath,"DriftFlightProbe.txt");
                File.WriteAllText(path,CarXBinding.Diagnostic());
                Say("Diagnostic saved: "+path);
            }
            catch(Exception e){Say("Diagnostic failed: "+CarXBinding.Root(e));}
        }

        void ToggleFlight()
        {
            if(!InputAllowed())return;
            if(RoomScope.Garage){selector?.Toggle();return;}
            if(flight!=null){selectedF35=false;Stop("Flight mode disabled.",true);return;}
            if(Kino.UI.IsVisible){Say("Close KSL menu, park in Freeride, then press "+FlightKey+".");return;}
            var scope=RoomScope.Discover();
            if(!scope.Valid){Say(scope.Reason);return;}
            var link=CarXBinding.TryCreate(aircraftAssets,scope,out string error,selector?.AircraftId??0);
            if(link==null){Say(error);return;}
            FlightSession candidate=null;
            try
            {
                selector?.Custom?.Apply(link,!scope.Online);
                link.MirrorEnabled=nativeMirror;candidate=new FlightSession(link){CollisionDamage=collisionDamage};candidate.ConfigureCockpit(clearCockpit,cockpitFov,mouseLookSensitivity,padLookSensitivity,speedFov);candidate.Start();
                ClearKeys();
                flight=candidate;guideAirTime=0;armedAfterburner=false;crashTime=-1;crashReset=false;combat?.Attach(flight);
                Say(flight.Profile.Name+" active. "+keys.Name(KeyCode.I)+" starts the engine. When ready, "+keys.Name(KeyCode.P)+" releases parking.");
            }
            catch(Exception e)
            {
                if(candidate!=null)candidate.Restore(Say);else link.DestroyAircraft();
                Say("Flight activation cancelled: "+CarXBinding.Root(e));
            }
        }

        // Also check the scoped solo state during paused/frozen physics frames.
        void Update()
        {
            updates.Tick(flight!=null);
            if(!assetsReady){flightCursor.Release();return;}
            if(sync==null){sync=new FlightSync(aircraftAssets);combat=new ArcadeCombat(sync,aircraftAssets);tractor=new UfoAbduction(sync,keys);}
            if(selector==null)selector=new GarageSelector(aircraftAssets){Visible=showGarage};
            if(flight==null)selector.Tick();else selector.Clear();
            sync.LocalVapor=flight!=null&&flight.Vapor;
            sync.LocalFlaring=combat!=null&&combat.Flaring;
            try{sync.Tick(flight);tractor?.Tick(flight);}catch(Exception e){Say("Sync error: "+CarXBinding.Root(e));}
            if(flight!=null && !flight.Valid){Stop("Flight scope changed. Returned to parked car.");return;}
            if(flight!=null&&flight.Online)flight.RefreshSpectator(SpectatorView.Target());
            if(pendingSwap>=0){int id=pendingSwap;pendingSwap=-1;SwapAircraft(id);}
            if(flightMenu&&(flight==null||flight.Crashed||flight.FreeCamera||flight.PlayerList||Kino.UI.IsVisible||RoomScope.Paused))ToggleFlightMenu();
            bool courseWasBuilding=course.Building;course.TickBuild(flight);if(courseWasBuilding&&!course.Building)Say(course.Status);
            bool allowed=InputAllowed();
            var aircraft=flight!=null?flight.Profile:selector.Profile;
            int layout=aircraft.Ufo?3:aircraft.Rotor?2:legacy?0:1;
            if(layout!=pad.Layout)ClearKeys();
            pad.SelectLayout(layout);keys.SelectLayout(ModernHeli?4:layout);
            bool captured=flight!=null&&allowed&&crashTime<0;
            if(!captured&&!flightMenu)flightCursor.Release();
            bool firstCapture=captured&&flightCursor.Capture();
            keys.Tick(allowed&&!firstCapture,flightMenu&&Application.isFocused);
            if(flightMenu){
                if(Application.isFocused)flightCursor.ShowMenu();allowed=false;
            }
            pad.Poll(allowed);
            if(pad.Activity&&Time.unscaledTime-keyboardActivity>.18f)controllerGuide=true;
            if(flight!=null){
                if(flight.Crashed&&crashTime<0){
                    flightCursor.Release();crashTime=0;crashReset=false;armedAfterburner=false;ClearKeys();
                    combat?.Crash(flight.FlightBody.position);flight.HideCrash();
                }
                if(crashTime>=0){
                    if(!flight.Paused)crashTime+=Time.deltaTime;
                    if(crashTime>=1.5f&&!crashReset&&!flight.Paused){
                        crashReset=true;flight.Reset();combat?.Tick(0);Say("Aircraft restored at starting position");
                    }
                    if(crashTime>2.65f&&crashReset)crashTime=-1;
                    else{flight.SetLook(0,0);return;}
                }
            }
            if(allowed&&pad.Take(13))ToggleFlight();
            if(flight==null&&selectedF35&&allowed&&Time.unscaledTime>=nextAutoSpawn){
                nextAutoSpawn=Time.unscaledTime+3f;
                if(!RoomScope.Garage&&RoomScope.Discover().Valid)ToggleFlight();
            }
            bool active=flight!=null&&allowed;
            if(flight!=null&&Time.unscaledTime>=nextNativeIgnore){nextNativeIgnore=Time.unscaledTime+.8f;flight.IgnoreNativeCars(sync==null?(Func<Rigidbody,bool>)null:sync.HiddenMirror);}
            if(allowed&&flight==null&&tractor!=null&&(tractor.Pending||tractor.Captured)&&pad.Take(9))tractor.TargetAction();
            if(!active){flight?.SetLook(0,0);ClearKeys();try{combat?.Tick(0);}catch{}return;}
            if(firstGuide&&!manualGuide){
                guideAirTime=flight.Engine.Ready&&!flight.Grounded&&!flight.BeingCarried&&!flight.Crashed?guideAirTime+Time.deltaTime:0;
                if(guideAirTime>=12)SetGuide(false);
            }
            if(pad.Take(1))flight.ToggleParking();
            if(pad.Take(2))Say(flight.ToggleGear());
            if(pad.Take(6))ChangeView();
            if(pad.Take(7)){ClearKeys();armedAfterburner=false;flight.Reset();}
            if(pad.Take(8))flight.ToggleEngine();
            if(pad.Take(3)){
                if(layout==3)ToggleSaucerHold();
                else ToggleBoost();
            }
            if(layout==3&&pad.Take(5))ToggleBoost();
            if(layout>=2&&pad.Take(14))padZoom=!padZoom;
            if(layout!=0&&pad.Take(layout==1?5:11))flight.Lights=flight.Lights==0?7:0;
            if(pad.Take(15))Say(course.Toggle(flight));
            if(layout==0&&Input.GetKeyDown(KeyCode.Mouse1))pad.ToggleLook();
            if(centerFrame==Time.frameCount)pad.CenterLook();
            flight.SetLook(pad.Freelook?pad.LookX:0,pad.Freelook?pad.LookY:0,pad.Freelook);
            InputFocus.Mouse(out float mx,out float my,out float zoom);
            if(firstCapture||!captured||centerFrame==Time.frameCount)mx=my=zoom=0;
            bool looking=pad.Freelook;
            if(Mathf.Abs(zoom)>.01f||(looking||layout==1&&mouseAim||MouseCyclicEnabled)&&!pad.Activity&&Mathf.Abs(mx)+Mathf.Abs(my)>.04f){controllerGuide=false;keyboardActivity=Time.unscaledTime;}
            if(MouseCyclicEnabled&&!controllerGuide&&!pad.Activity&&!looking&&!firstCapture&&captured&&centerFrame!=Time.frameCount)
                cyclic.Add(mx,my,aimSensitivity);
            else cyclic.Clear();
            if(layout!=1||!mouseAim||controllerGuide||pad.Activity)pointer.Clear();
            else if(!looking)pointer.Move(flight.FlightBody.transform,mx,my,aimSensitivity);
            if(layout==1&&!looking&&Mathf.Abs(zoom)>.001f)flight.Engine.AdjustThrottle(zoom*.6f);
            flight.SightZoom=padZoom||pad.Zoom||layout!=0&&keys.Held(KeyCode.Mouse1);
            flight.SetMouseLook(looking?mx:0,looking?my:0,layout==1&&!looking?0:zoom,looking);
            try{
                if(pad.Take(9))TargetAction();
                if(pad.FindPressed)combat?.ToggleTarget(true);
                if(layout==2)combat?.HelicopterFire(pad.Fire,pad.Take(5),pad.ModePressed);
                else if(pad.Take(10))SecondaryAction();
                if(pad.Take(12)||pad.FlareHeld||Held(FlareHold))combat?.Flare();
                combat?.Tick(Time.deltaTime);
            }catch(Exception ex){Say("Combat input: "+CarXBinding.Root(ex));}
        }
        void FixedUpdate()
        {
            if(!assetsReady)return;
            try{sync?.FixedStep(Time.fixedDeltaTime,flight);}catch(Exception e){Say("Sync physics: "+CarXBinding.Root(e));}
            if(flight==null){try{tractor?.FixedStep();combat?.FixedStep(Time.fixedDeltaTime,false);}catch{}return;}
            try
            {
                if(!flight.Valid){Stop("Flight scope changed. Returned to parked car.");return;}
                if(flight.Paused)return;
                bool allowed=InputAllowed()&&crashTime<0;
                if(crashTime>=0){if(crashReset)flight.Step(Time.fixedDeltaTime,0,0,0,0,true,false,false);return;}
                float kp=Axis(PitchUp,PitchDown),kr=Axis(RollRight,RollLeft),ky=Axis(YawRight,YawLeft);
                if(allowed&&kp==0&&kr==0&&ky==0){
                    pointer.Apply(flight,ref kp,ref kr,ref ky,keyboardSensitivity);
                    if(invertKeyboard)kp=-kp;
                }else pointer.Clear();
                if(allowed&&MouseCyclicEnabled&&!pad.Freelook&&!controllerGuide)
                    cyclic.Apply(Time.fixedDeltaTime,ref kp,ref kr);
                else cyclic.Clear();
                // Read the actual rebound keys here. The normal hold buffer extends release by 100 ms.
                float power=flight.Profile.Hover
                    ?(allowed?FlightTuning.CollectiveInput(keys.Held(KeyCode.W),keys.Held(KeyCode.S),pad.Throttle):0f)
                    :Mix(Axis(ThrottleUp,ThrottleDown),allowed?pad.Throttle:0);
                float sensitivity=Mathf.Abs(kp)+Mathf.Abs(kr)+Mathf.Abs(ky)>.01f?keyboardSensitivity:controllerGuide?pad.Sensitivity:keyboardSensitivity;
                flight.Step(Time.fixedDeltaTime,
                    Mix(kp*keyboardSensitivity*(invertKeyboard?-1:1),allowed?pad.Pitch:0),
                    Mix(kr*keyboardSensitivity,allowed?pad.Roll:0),
                    Mix(ky*keyboardSensitivity,allowed?pad.Yaw:0),
                    power,
                    Held(Brake)||(allowed&&pad.Brake),armedAfterburner,Held(Push),sensitivity);
                tractor?.FixedStep();
            }
            catch(Exception e){Stop("Flight physics error; original vehicle restored: "+CarXBinding.Root(e));return;}
            try{course.Tick(flight,Time.fixedDeltaTime);}catch(Exception e){course.Clear();Say("Air course cleared: "+CarXBinding.Root(e));}
            try{combat?.FixedStep(Time.fixedDeltaTime,Held(GunHold)||(InputAllowed()&&pad.Gun));}
            catch(Exception ex){Say("Combat simulation: "+CarXBinding.Root(ex));}
        }
        static float Mix(float keyboard,float analog)=>Mathf.Abs(keyboard)>.01f?Mathf.Clamp(keyboard,-1,1):Mathf.Clamp(analog,-1,1);
        void LateUpdate()
        {
            // Recheck after CarX processes player-list selections this frame.
            var target=SpectatorView.Target();
            flight?.RefreshSpectator(target);
            sync?.RefreshHiddenCars(target);
            if(flight==null){sync?.FlyPast(Camera.main);return;}
            if(flightMenu&&Application.isFocused)flightCursor.ShowMenu();
            else if(InputAllowed()&&crashTime<0)flightCursor.Capture();else flightCursor.Release();
            pointer.LevelChase=pad.Layout==1&&mouseAim&&!controllerGuide;
            try{flight.UpdateVisuals(pointer);NativeNameTags.Refresh();sync?.FlyPast(Camera.main);}
            catch(Exception e){Stop("Gear visual error; original vehicle restored: "+CarXBinding.Root(e));}
        }

        void Stop(string reason,bool keepParkedPosition=false)
        {
            flightMenu=swapOpen=kinoSwap=false;pendingSwap=-1;
            flightCursor.Release();armedAfterburner=false;crashTime=-1;crashReset=false;course.Clear();tractor?.Escape();
            if(flight==null){Say(reason);return;}
            FlightSession old=flight;flight=null;ClearKeys();
            combat?.Detach();sync?.LeaveFlight();old.Restore(Say,false);Say(reason);
        }
        void Cleanup(){
            try{RaceInput.Stop();}catch(Exception ex){Debug.LogWarning("[FlightX] Race input cleanup: "+CarXBinding.Root(ex));}
            vision.Dispose();updates.Close();flightCursor.Release();SoftFx.Clear();course.Dispose();if(flight!=null)Stop("Mod stopped; returned to parked car.");tractor?.Dispose();tractor=null;combat?.Dispose();combat=null;sync?.Dispose();sync=null;selector?.Dispose();selector=null;aircraftAssets.Dispose();MilitaryPilot.Clear();}
        void OnDisable(){Cleanup();}
        void OnDestroy(){Cleanup();}
        void Say(string message){if(status==message)return;status=message;try{Kino.Log.Info("[FlightX] "+message);}catch{Debug.Log("[FlightX] "+message);}}

        void SetGuide(bool show){
            firstGuide=manualGuide=show;guideAirTime=0;
            Kino.Prefs.Set("fx1816.guideDismissed",!show);
        }
        void DrawFirstFlight(){
            string Pair(KeyCode a,KeyCode b)=>keys.Name(a)+" / "+keys.Name(b);
            string engine=controllerGuide?pad.Button(8):keys.Name(KeyCode.I);
            string park=controllerGuide?pad.Button(1):keys.Name(KeyCode.P);
            string power=controllerGuide?(pad.Layout==0?pad.AxisName(4)+" / "+pad.AxisName(5):pad.AxisName(3)):Pair(KeyCode.W,KeyCode.S);
            string pitch=controllerGuide?pad.AxisName(1):invertKeyboard?Pair(KeyCode.DownArrow,KeyCode.UpArrow):Pair(KeyCode.UpArrow,KeyCode.DownArrow);
            string roll=controllerGuide?pad.AxisName(0):Pair(KeyCode.LeftArrow,KeyCode.RightArrow);
            string yaw=controllerGuide?pad.AxisName(2):Pair(KeyCode.Q,KeyCode.E);
            bool mouse=!controllerGuide&&(MouseCyclicEnabled||pad.Layout==1&&mouseAim);
            string stage=flight.Engine.Ready?"Engine ready":flight.Engine.Mode==EngineSpool.State.Starting?
                "Starting engine  "+(flight.Engine.StartupProgress*100).ToString("0")+"%":"Start engine  ·  "+engine;
            var box=new Rect(20,20,Mathf.Min(470,Screen.width-40),258);
            GUI.Box(box,"");
            var style=new GUIStyle(GUI.skin.label){fontSize=15,wordWrap=true};
            GUILayout.BeginArea(new Rect(32,27,box.width-24,box.height-12));
            GUILayout.Label("FIRST FLIGHT   |   "+flight.Profile.Name,style);
            GUILayout.Label("1. "+stage,style);
            GUILayout.Label("2. "+(flight.ParkingBrake?"Release parking brake  ·  "+park:"Parking brake released"),style);
            GUILayout.Label("3. "+(flight.Profile.Hover?"Collective up / down":"Throttle up / down")+"  ·  "+power,style);
            GUILayout.Label("Pitch  ·  "+pitch+(mouse?"  or mouse up / down":""),style);
            GUILayout.Label("Roll  ·  "+roll+(mouse?"  or mouse left / right":""),style);
            GUILayout.Label("Yaw  ·  "+yaw,style);
            GUILayout.Label(flight.HoverHold?"Autohover holds altitude. Use collective to adjust it.":flight.Profile.Hover?"Hold collective up to climb. Release to descend.":"Build speed, then pitch up gently to take off.",style);
            GUILayout.Label(keys.Name(KeyCode.F8)+"  Dismiss   ·   Reopen in the FlightX menu",style);
            GUILayout.EndArea();
        }

        bool aviationHud=true;
        void OnGUI()
        {
            if(!assetsReady)return;
            SoftFx.Draw();
            if(flight==null){
                if(!hideSelection)selector?.Draw();
                if(!hideSelection&&showGarage&&selectedF35&&!RoomScope.Garage&&!Kino.UI.IsVisible){
                    var rect=new Rect(20,20,Mathf.Min(385,Screen.width-40),91);
                    GUI.Box(rect,"");
                    GUI.Label(new Rect(32,25,rect.width-24,25),(selector?.Profile.Name??"Aircraft")+" selected • waiting to spawn");
                    GUI.Label(new Rect(32,51,rect.width-24,53),status,new GUIStyle(GUI.skin.label){wordWrap=true,fontSize=13});
                }
                return;
            }
            if(flight.Paused||flight.FreeCamera||flight.PlayerList||Kino.UI.IsVisible)return;
            if(flightMenu){DrawFlightMenu();return;}
            if(crashTime<0&&Event.current.type==EventType.Repaint&&InputAllowed())flightCursor.Capture();
            if(crashTime<0)vision.Draw(flight.EdgeDim);
            if(crashTime>=0){
                float fade=FlightTuning.CrashFade(crashTime);
                var old=GUI.color;GUI.color=new Color(0,0,0,fade);
                GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),Texture2D.whiteTexture);GUI.color=old;
                return;
            }
            if(aviationHud&&(flight.View=="COCKPIT"||flight.View=="FIRST PERSON"||flight.View=="NOSE VIEW"))FlightHud.Draw(flight,combat);
            pointer.Draw();
            if(firstGuide){DrawFirstFlight();combat?.DrawTarget();course.Draw(flight);return;}
            if(!showPanel){combat?.DrawTarget();course.Draw(flight);return;}
            float height=Mathf.Min(Screen.height-40,showHelp?638:335);
            GUI.Box(new Rect(20,20,Mathf.Min(480,Screen.width-40),height),"");
            var text=new GUIStyle(GUI.skin.label){fontSize=Mathf.Clamp((int)(height/(showHelp?31f:18f)),10,15)};
            GUILayout.BeginArea(new Rect(32,27,Mathf.Min(455,Screen.width-64),height-12));
            GUILayout.Label("FLIGHTX 1.8.24   |   "+flight.View,text);
            GUILayout.Label(flight.Profile.Name+(flight.Profile.Rotor&&flight.Profile.Armed&&combat!=null?"   "+combat.Selector:""),text);
            GUILayout.Label("Engine "+flight.Engine.Mode+"   RPM "+(flight.Engine.Rpm*100f).ToString("0")+"%",text);
            if(flight.Engine.Mode==EngineSpool.State.Starting)
                GUILayout.Label("Starting "+(flight.Engine.StartupProgress*100f).ToString("0")+"%",text);
            GUILayout.Label((flight.Profile.Hover?"Collective ":"Throttle ")+(flight.PowerCommand*100f).ToString("0")+"%  "+(flight.Warp?"WARP ACTIVE":flight.HoverHold?"HOVER HOLD":flight.Burner?"AFTERBURNER":armedAfterburner&&flight.Profile.Burner?"AB ARMED":flight.Profile.Prop?"PROP":flight.Profile.Hover?"HOVER":"DRY")+"   "+flight.Speed.ToString("0")+" km/h",text);
            GUILayout.Label("GEAR "+(flight.Profile.FixedGear?"FIXED":flight.GearDown?"DOWN":"UP")+"  PARK "+(flight.ParkingBrake?"SET":"OFF")+"  "+(flight.Grounded?"GROUND":"AIR"),text);
            GUILayout.BeginHorizontal();
            GUILayout.Label("AGL "+(flight.Altitude<0?"—":flight.Altitude.ToString("0")+" m")+"  AoA "+flight.AngleOfAttack.ToString("0")+"°   ",text,GUILayout.ExpandWidth(false));
            GUILayout.Label(FlightTuning.FormatG(flight.NormalG),FlightHud.LoadStyle(text,flight.NormalG));
            GUILayout.EndHorizontal();
            GUILayout.Label(flight.Crashed?"AIRCRAFT DISABLED — "+keys.Name(KeyCode.R)+" to reset":"Integrity "+(flight.Health*100f).ToString("0")+"%"+(flight.Airbrake?"  AIRBRAKE":"")+(flight.Pushing?"  PUSHBACK":""),text);
            if(flight.Online){GUILayout.Label((sync!=null&&sync.Active?"SYNCED FLIGHT":"LOCAL ONLINE FLIGHT")+" • peers "+(sync?.PeerCount??0)+" • aircraft "+(sync?.AircraftCount??0),text);GUILayout.Label(flight.NativeMirrorActive?"CAR POSITION MIRROR ON":"CAR POSITION MIRROR OFF",text);}
            if(flight.Profile.Ufo)GUILayout.Label(tractor?.Guide??"TRACTOR STANDBY",text);
            if(combat!=null&&(flight.Profile.Countermeasures||flight.Profile.Ufo)){
                GUILayout.Label(combat.Ready?combat.Loadout:"COMBAT OFF / AIRCRAFT DISABLED",text);
                if(combat.Ready&&flight.Profile.Armed)GUILayout.Label(combat.TargetLabel+(combat.Flaring?"  FLARING":""),combat.TargetLabel.EndsWith("LOCKED")?new GUIStyle(text){normal={textColor=new Color(.3f,1f,.38f)}}:text);
                if(combat.Incoming)GUILayout.Label(flight.Profile.Ufo?"MISSILE INCOMING — SHIELD":"MISSILE INCOMING — FLARES",new GUIStyle(text){normal={textColor=new Color(1,.38f,.14f)}});
                else if(!string.IsNullOrEmpty(combat.Message))GUILayout.Label(combat.Message,text);
            }
            if(showHelp&&controllerGuide){
                GUILayout.Label("CONTROLLER",text);
                GUILayout.Label(pad.Button(8)+" Engine  •  "+pad.Button(1)+" Park",text);
                GUILayout.Label((pad.Layout==0?pad.AxisName(4)+"/"+pad.AxisName(5):pad.AxisName(3))+(flight.Profile.Hover?" Collective • ":" Throttle • ")+pad.Button(3)+(flight.Profile.Hover?" Autohover":" AB"),text);
                GUILayout.Label(pad.AxisName(2)+" Yaw • "+pad.AxisName(1)+" Pitch • "+pad.AxisName(0)+" Roll",text);
                GUILayout.Label(pad.Button(0)+" Brake • "+pad.Button(2)+" Gear • "+pad.Button(6)+" Camera",text);
                GUILayout.Label("Hold "+pad.Button(4)+" + RS Look"+(pad.Layout==0?"":" • "+(pad.Layout==1?pad.AxisName(5):pad.Button(14))+" Zoom • "+pad.Button(pad.Layout==1?5:11)+" Lights"),text);
                if(flight.Profile.Rotor&&flight.Profile.Armed){
                    GUILayout.Label(pad.Button(9)+"+"+pad.Button(0)+" Find • "+pad.Button(9)+" Lock • "+pad.Button(10)+"+"+pad.Button(4)+" Mode",text);
                    GUILayout.Label(pad.AxisName(4)+" "+combat?.Weapon+" • "+pad.Button(5)+" Swap • "+combat?.Mode,text);
                }else if(flight.Profile.Armed)GUILayout.Label(pad.Button(9)+" Target • "+pad.Button(10)+" Missile • "+(pad.Layout==0?pad.Button(11):pad.AxisName(4))+" Gun",text);
                if(flight.Profile.Ufo)GUILayout.Label(pad.Button(9)+" Release • "+pad.Button(10)+" Beam • "+pad.Button(5)+" Warp",text);
                if(flight.Profile.Ufo)GUILayout.Label(pad.AxisName(4)+" Lasers • "+pad.AxisName(5)+" Shield",text);
                if(flight.Profile.Bomber)GUILayout.Label(pad.Button(9)+" Bomb bay • "+pad.Button(10)+" Bomb release",text);
                if(flight.Profile.Countermeasures)GUILayout.Label((pad.Layout==2?pad.AxisName(5):pad.Button(12))+" Flares (hold)",text);
                GUILayout.Label((pad.Layout>=2?keys.Name(KeyCode.R):pad.Button(7))+" Reset • "+pad.Button(13)+" Flight mode",text);
                GUILayout.Label(pad.Button(15)+" Course ("+keys.Name(KeyCode.F6)+" / menu)",text);
            }else if(showHelp){
                GUILayout.Label("KEYBOARD / MOUSE • "+keys.Name(KeyCode.Mouse2)+" Center"+(pad.Freelook?" • FREELOOK ON":""),text);
                string K(KeyCode code)=>keys.Name(code);
                GUILayout.Label($"{K(KeyCode.I)} Engine • {K(KeyCode.P)} Park • {K(KeyCode.W)}/{K(KeyCode.S)} "+(flight.Profile.Hover?"Collective":"Throttle"),text);
                string up=K(invertKeyboard?KeyCode.DownArrow:KeyCode.UpArrow),down=K(invertKeyboard?KeyCode.UpArrow:KeyCode.DownArrow);
                GUILayout.Label(up+"/"+down+" Pitch • "+K(KeyCode.LeftArrow)+"/"+K(KeyCode.RightArrow)+" Roll",text);
                GUILayout.Label($"{K(KeyCode.Q)}/{K(KeyCode.E)} Yaw • {K(KeyCode.Space)} Brake • {K(KeyCode.LeftShift)} "+(flight.Profile.Ufo?"Warp":flight.Profile.Rotor?"Hover hold":"AB"),text);
                GUILayout.Label($"{K(KeyCode.G)} Gear • {K(KeyCode.B)} Pushback • {K(KeyCode.V)} Camera",text);
                GUILayout.Label($"{K(KeyCode.R)} Reset • {K(KeyCode.F10)} Restore • {K(KeyCode.F8)} Guide",text);
                if(flight.Profile.Armed)GUILayout.Label($"{K(KeyCode.K)} Target • {K(KeyCode.L)} Missile • {K(KeyCode.J)} Gun • {K(KeyCode.N)} Flares",text);
                if(flight.Profile.Ufo)GUILayout.Label($"{K(KeyCode.J)} Lasers • {K(KeyCode.N)} Shield",text);
                if(flight.Profile.Ufo)GUILayout.Label($"{K(KeyCode.H)} Autohover • {K(KeyCode.K)} Target • {K(KeyCode.L)} Tractor • {K(KeyCode.F5)} Release",text);
                if(flight.Profile.Bomber)GUILayout.Label($"{K(KeyCode.K)} Bay • {K(KeyCode.L)} Release • {K(KeyCode.N)} Flares",text);
                if(flight.Profile.Armed)GUILayout.Label(K(KeyCode.F7)+" Solo practice",text);
                if(pad.Layout==1)GUILayout.Label(K(KeyCode.Z)+" Mouse "+(mouseAim?"on":"off")+" • "+K(KeyCode.C)+" Freelook • "+K(KeyCode.Mouse1)+" Zoom • Wheel throttle",text);
                if(ModernHeli||pad.Layout==3)GUILayout.Label("Mouse pitch / roll • "+K(KeyCode.Z)+" "+(MouseCyclicEnabled?"on":"off"),text);
                GUILayout.Label(K(KeyCode.F6)+" Flight menu"+(pad.Layout==0?" • RMB toggle freelook":pad.Layout>=2?" • "+K(KeyCode.C)+" Freelook • "+K(KeyCode.Mouse1)+" Zoom":""),text);
            }else GUILayout.Label(keys.Name(KeyCode.F8)+" Guide • "+keys.Name(KeyCode.F6)+" Flight menu • "+keys.Name(KeyCode.R)+" Reset • "+keys.Name(KeyCode.F10)+" Restore",text);
            GUILayout.EndArea();combat?.DrawTarget();course.Draw(flight);
        }
    }
}
