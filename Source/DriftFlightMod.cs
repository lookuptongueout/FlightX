using System;
using System.IO;
using System.Reflection;
using KSL.API;
using UnityEngine;

namespace DriftFlight.CarX
{
    [DefaultExecutionOrder(10000)]
    [KSLMeta("FlightX", "1.8.4", "DriftFlight")]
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
        Texture2D icon;
        public override Texture2D GetIcon(){if(!icon)icon=Kino.Utils.LoadEmbeddedTexture(Assembly.GetExecutingAssembly(),"DriftFlight.Logo.png");return icon;}
        bool clearCockpit=true;float cockpitFov=93f,speedFov=12f;
        int toggleId;
        string FlightKey=>FlightKeys.LiveName(toggleId,"Ctrl+F9");
        bool showGarage,showPanel=true;
        bool showPad,showHelp=true,invertKeyboard,armedAfterburner;
        GarageSelector selector;
        bool selectedF35 { get=>selector!=null&&selector.Selected;set{if(selector!=null)selector.Set(value);} }
        float nextAutoSpawn,nextNativeIgnore;
        float keyboardSensitivity=1f,mouseLookSensitivity=2f,padLookSensitivity=2f;
        bool controllerGuide;float keyboardActivity=-100;float crashTime=-1;bool crashReset;

        bool TryAssets(){
            try{
                // KSL exposes the loaded mod file location and the mods directory.
                // Only the matching, checksum-verified data pack is accepted.
                string beside=null, location=Location;
                if(!string.IsNullOrEmpty(location)){
                    var dir=Directory.Exists(location)?location:Path.GetDirectoryName(location);
                    if(!string.IsNullOrEmpty(dir))beside=Path.Combine(dir,AssetPackIdentity.FileName);
                }
                string mods=Kino.Paths.Mods;
                string fallback=Path.Combine(mods,"FlightX",AssetPackIdentity.FileName);
                string flat=Path.Combine(mods,AssetPackIdentity.FileName);
                string path=beside!=null&&File.Exists(beside)?beside:File.Exists(fallback)?fallback:File.Exists(flat)?flat:beside??fallback;
                PackedAsset.Sidecar=new AssetPack(path);assetsReady=true;
                Say("FlightX 1.8.4 ready • Aircraft asset pack verified.");return true;
            }catch(Exception e){
                PackedAsset.Sidecar=null;assetsReady=false;
                Say("FlightX asset pack unavailable: "+CarXBinding.Root(e)+" Put "+AssetPackIdentity.FileName+" next to the FlightX .ksm, then reload assets.");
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
            TryAssets();
            ClearKeys();
            pad.Load();
            FlightAudioMix.Load();
            try{
                showGarage=Kino.Prefs.Get("fx184_showGarage",false);
                showPanel=Kino.Prefs.Get("fx184_showPanel",true);
            }catch{}
            selector=new GarageSelector(aircraftAssets){Visible=showGarage};
            sync=new FlightSync(aircraftAssets);combat=new ArcadeCombat(sync,aircraftAssets);tractor=new UfoAbduction(sync,keys,pad);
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
            keys.Bind(KeyCode.R,()=>WhenFlight(()=>{armedAfterburner=false;flight.Reset();}),"FlightX: Reset aircraft",ActionType.Pressed);
            keys.Bind(KeyCode.V,()=>WhenFlight(()=>flight.CycleView()),"FlightX: Camera",ActionType.Pressed);
            keys.Bind(KeyCode.F8,()=>WhenFlight(()=>showHelp=!showHelp),"FlightX: Toggle controls guide",ActionType.Pressed);
            BindHold(KeyCode.B,Push,"Ground pushback / hold for UFO pitch and roll");
            BindHold(KeyCode.J,GunHold,"Fire gun (hold)");
            keys.Bind(KeyCode.K,()=>{if(InputAllowed()){keyboardActivity=Time.unscaledTime;controllerGuide=false;TargetAction();}},"FlightX: Toggle nearest target / bay / release capture",ActionType.Pressed);
            keys.Bind(KeyCode.F5,()=>{if(InputAllowed())tractor?.Escape();},"FlightX: Escape tractor beam",ActionType.Pressed);
            keys.Bind(KeyCode.L,()=>WhenFlight(SecondaryAction),"FlightX: Missile / bomb / UFO tractor beam",ActionType.Pressed);
            BindHold(KeyCode.N,FlareHold,"Deploy flares (hold)");
            keys.Bind(KeyCode.F6,()=>WhenFlight(()=>Say(course.Toggle(flight))),"FlightX: Summon/remove air course",ActionType.Pressed);
            keys.Bind(KeyCode.F7,()=>WhenFlight(()=>combat?.SpawnPractice()),"FlightX: Solo practice target",ActionType.Pressed);
            BindHold(KeyCode.RightArrow,RollRight,"Roll right / ground steer"); BindHold(KeyCode.LeftArrow,RollLeft,"Roll left / ground steer");
            BindHold(KeyCode.E,YawRight,"Yaw right"); BindHold(KeyCode.Q,YawLeft,"Yaw left");
            BindHold(KeyCode.W,ThrottleUp,"Increase throttle"); BindHold(KeyCode.S,ThrottleDown,"Decrease throttle");
            BindHold(KeyCode.Space,Brake,"Wheel brakes"); keys.Bind(KeyCode.LeftShift,()=>WhenFlight(ToggleBoost),"FlightX: Afterburner toggle",ActionType.Pressed);
            if(assetsReady)Say("FlightX v1.8.4 loaded. Choose an aircraft in FlightX or press "+FlightKey+" in Freeride.");
        }

        void BindHold(KeyCode key,int index,string label)
        {
            keys.Bind(key,()=>{if(flight!=null && InputAllowed()){heldAt[index]=Time.unscaledTime;keyboardActivity=Time.unscaledTime;controllerGuide=false;}},"FlightX: "+label,ActionType.Hold);
        }
        bool Held(int i){return flight!=null && InputAllowed() && Time.unscaledTime-heldAt[i]<.10f;}
        float Axis(int a,int b){return (Held(a)?1f:0f)-(Held(b)?1f:0f);}
        void ClearKeys(){for(int i=0;i<heldAt.Length;i++)heldAt[i]=float.NegativeInfinity;}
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
        void ToggleBoost(){armedAfterburner=!armedAfterburner;}
        bool InputAllowed()=>assetsReady&&!Kino.UI.IsVisible&&!RoomScope.Paused&&(flight==null||!flight.Paused)&&!InputFocus.Typing;
        public override void OnUIDraw()
        {
            Kino.UI.Label("FlightX 1.8.4 — standalone aircraft");
            if(!assetsReady){
                Kino.UI.Label(status);
                if(Kino.UI.Button("Retry aircraft asset pack"))TryAssets();
                return;
            }
            if(Kino.UI.Toggle("Show in garage",ref showGarage)){
                Kino.Prefs.Set("fx184_showGarage",showGarage);
                if(selector!=null)selector.Visible=showGarage;
            }
            if(Kino.UI.Toggle("Show flight panel",ref showPanel))Kino.Prefs.Set("fx184_showPanel",showPanel);
            if(Kino.UI.Toggle("Aviation HUD in first person",ref aviationHud))Kino.Prefs.Set("v16_aviationHud",aviationHud);
            Kino.UI.Label(status);
            if(Kino.UI.Toggle("Sound effects",ref soundsEnabled)){Kino.Prefs.Set("v12_sound",soundsEnabled);FmodJetAudio.SetEnabled(soundsEnabled);}
            if(Kino.UI.Button(showAudio?"Hide audio settings":"Audio settings"))showAudio=!showAudio;
            if(showAudio)FlightAudioMix.Draw();
            if(Kino.UI.Toggle("Invert keyboard pitch",ref invertKeyboard))Kino.Prefs.Set("v05_kb_invert",invertKeyboard);
            if(Kino.UI.Slider(ref keyboardSensitivity,FlightTuning.SensitivityMin,FlightTuning.SensitivityMax,"Keyboard sensitivity "+keyboardSensitivity.ToString("0.00")))Kino.Prefs.Set("v05_kb_sensitivity",keyboardSensitivity);
            if(Kino.UI.Toggle("Clear first-person frames and propellers",ref clearCockpit))Kino.Prefs.Set("v11_clearCockpit",clearCockpit);
            if(Kino.UI.Slider(ref speedFov,0f,20f,"FlightX speed FOV +"+speedFov.ToString("0")+"° (0 = off)"))Kino.Prefs.Set("fx181_speedFov",speedFov);
            if(Kino.UI.Slider(ref cockpitFov,75,105,"Cockpit FOV "+cockpitFov.ToString("0")+"°"))Kino.Prefs.Set("v11_cockpitFov",cockpitFov);
            if(Kino.UI.Slider(ref mouseLookSensitivity,FlightTuning.LookMin,FlightTuning.LookMax,"Mouse freelook sensitivity "+mouseLookSensitivity.ToString("0.00")))Kino.Prefs.Set("v13_mouseLook",mouseLookSensitivity);
            if(Kino.UI.Slider(ref padLookSensitivity,FlightTuning.LookMin,FlightTuning.LookMax,"Controller freelook sensitivity "+padLookSensitivity.ToString("0.00")))Kino.Prefs.Set("v13_padLook",padLookSensitivity);
            flight?.ConfigureCockpit(clearCockpit,cockpitFov,mouseLookSensitivity,padLookSensitivity,speedFov);
            if(Kino.UI.Button(showPad?"Hide input settings":"Input settings"))showPad=!showPad;
            if(showPad){pad.Draw(keys);keys.Draw(pad);}else{pad.Cancel();keys.Cancel();}
            if(flight!=null){
                LightSwitch("Navigation lights",1);LightSwitch("Anti-collision lights",2);
                LightSwitch("Landing lights",4);LightSwitch("Formation lights",8);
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
                link.MirrorEnabled=nativeMirror;candidate=new FlightSession(link);candidate.ConfigureCockpit(clearCockpit,cockpitFov,mouseLookSensitivity,padLookSensitivity,speedFov);candidate.Start();
                ClearKeys();
                flight=candidate;armedAfterburner=false;crashTime=-1;crashReset=false;combat?.Attach(flight);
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
            if(!assetsReady)return;
            if(sync==null){sync=new FlightSync(aircraftAssets);combat=new ArcadeCombat(sync,aircraftAssets);tractor=new UfoAbduction(sync,keys,pad);}
            if(selector==null)selector=new GarageSelector(aircraftAssets){Visible=showGarage};
            if(flight==null)selector.Tick();else selector.Clear();
            sync.LocalVapor=flight!=null&&flight.Vapor;
            sync.LocalFlaring=combat!=null&&combat.Flaring;
            try{sync.Tick(flight);tractor?.Tick(flight);}catch(Exception e){Say("Sync error: "+CarXBinding.Root(e));}
            if(flight!=null && !flight.Valid){Stop("Flight scope changed. Returned to parked car.");return;}
            bool courseWasBuilding=course.Building;course.TickBuild(flight);if(courseWasBuilding&&!course.Building)Say(course.Status);
            bool allowed=InputAllowed();
            keys.Tick(allowed);
            pad.Poll(allowed);
            if(pad.Activity&&Time.unscaledTime-keyboardActivity>.18f)controllerGuide=true;
            if(flight!=null){
                if(flight.Crashed&&crashTime<0){
                    crashTime=0;crashReset=false;armedAfterburner=false;ClearKeys();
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
            if(pad.Take(1))flight.ToggleParking();
            if(pad.Take(2))Say(flight.ToggleGear());
            if(pad.Take(6))flight.CycleView();
            if(pad.Take(7)){armedAfterburner=false;flight.Reset();}
            if(pad.Take(8))flight.ToggleEngine();
            if(pad.Take(3))ToggleBoost();
            if(pad.Take(15))Say(course.Toggle(flight));
            flight.SetLook(pad.Freelook?pad.LookX:0,pad.Freelook?pad.LookY:0,pad.Freelook);
            InputFocus.Mouse(out float mx,out float my,out float zoom,out bool looking);
            if(looking||Mathf.Abs(zoom)>.01f){controllerGuide=false;keyboardActivity=Time.unscaledTime;}
            flight.SetMouseLook(mx,my,zoom,looking);
            try{
                if(pad.Take(9))TargetAction();
                if(pad.Take(10))SecondaryAction();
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
                float sensitivity=Mathf.Abs(kp)+Mathf.Abs(kr)+Mathf.Abs(ky)>.01f?keyboardSensitivity:controllerGuide?pad.Sensitivity:keyboardSensitivity;
                flight.Step(Time.fixedDeltaTime,
                    Mix(kp*keyboardSensitivity*(invertKeyboard?-1:1),allowed?pad.Pitch:0),
                    Mix(kr*keyboardSensitivity,allowed?pad.Roll:0),
                    Mix(ky*keyboardSensitivity,allowed?pad.Yaw:0),
                    Mix(Axis(ThrottleUp,ThrottleDown),allowed?pad.Throttle:0),
                    Held(Brake)||(allowed&&pad.Brake),armedAfterburner,Held(Push)||(allowed&&flight.Profile.Ufo&&pad.Gun),sensitivity);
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
            sync?.RefreshHiddenCars();
            if(flight==null){sync?.FlyPast(Camera.main);return;}
            try{flight.UpdateVisuals();NativeNameTags.Refresh();sync?.FlyPast(Camera.main);}
            catch(Exception e){Stop("Gear visual error; original vehicle restored: "+CarXBinding.Root(e));}
        }

        void Stop(string reason,bool keepParkedPosition=false)
        {
            armedAfterburner=false;crashTime=-1;crashReset=false;course.Clear();tractor?.Escape();
            if(flight==null){Say(reason);return;}
            FlightSession old=flight;flight=null;ClearKeys();
            combat?.Detach();sync?.LeaveFlight();old.Restore(Say,false);Say(reason);
        }
        void Cleanup(){SoftFx.Clear();course.Dispose();if(flight!=null)Stop("Mod stopped; returned to parked car.");tractor?.Dispose();tractor=null;combat?.Dispose();combat=null;sync?.Dispose();sync=null;selector?.Dispose();selector=null;aircraftAssets.Dispose();MilitaryPilot.Clear();}
        void OnDisable(){Cleanup();}
        void OnDestroy(){Cleanup();}
        void Say(string message){if(status==message)return;status=message;try{Kino.Log.Info("[FlightX] "+message);}catch{Debug.Log("[FlightX] "+message);}}

        bool aviationHud=true;
        void OnGUI()
        {
            if(!assetsReady)return;
            SoftFx.Draw();
            if(flight==null){
                tractor?.Draw();selector?.Draw();
                if(showGarage&&selectedF35&&!RoomScope.Garage&&!Kino.UI.IsVisible){
                    var rect=new Rect(20,20,Mathf.Min(385,Screen.width-40),91);
                    GUI.Box(rect,"");
                    GUI.Label(new Rect(32,25,rect.width-24,25),(selector?.Profile.Name??"Aircraft")+" selected • waiting to spawn");
                    GUI.Label(new Rect(32,51,rect.width-24,53),status,new GUIStyle(GUI.skin.label){wordWrap=true,fontSize=13});
                }
                return;
            }
            if(flight.Paused || Kino.UI.IsVisible)return;
            tractor?.Draw();
            if(crashTime>=0){
                float fade=FlightTuning.CrashFade(crashTime);
                var old=GUI.color;GUI.color=new Color(0,0,0,fade);
                GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),Texture2D.whiteTexture);GUI.color=old;
                return;
            }
            if(aviationHud&&(flight.View=="COCKPIT"||flight.View=="FIRST PERSON"||flight.View=="NOSE VIEW"))FlightHud.Draw(flight);
            if(!showPanel){combat?.DrawTarget();course.Draw(flight);return;}
            float height=Mathf.Min(Screen.height-40,showHelp?588:335);
            GUI.Box(new Rect(20,20,Mathf.Min(480,Screen.width-40),height),"");
            var text=new GUIStyle(GUI.skin.label){fontSize=Mathf.Clamp((int)(height/(showHelp?31f:18f)),10,15)};
            GUILayout.BeginArea(new Rect(32,27,Mathf.Min(455,Screen.width-64),height-12));
            GUILayout.Label("FLIGHTX 1.8.4   |   "+flight.View,text);
            GUILayout.Label(flight.Profile.Name,text);
            GUILayout.Label("Engine "+flight.Engine.Mode+"   RPM "+(flight.Engine.Rpm*100f).ToString("0")+"%",text);
            if(flight.Engine.Mode==EngineSpool.State.Starting)
                GUILayout.Label("Starting "+(flight.Engine.StartupProgress*100f).ToString("0")+"%",text);
            GUILayout.Label("Throttle "+(flight.Engine.Throttle*100f).ToString("0")+"%  "+(flight.Warp?"WARP ACTIVE":flight.HoverHold?"HOVER HOLD":flight.Burner?"AFTERBURNER":armedAfterburner&&flight.Profile.Burner?"AB ARMED":flight.Profile.Prop?"PROP":flight.Profile.Hover?"HOVER":"DRY")+"   "+flight.Speed.ToString("0")+" km/h",text);
            GUILayout.Label("GEAR "+(flight.Profile.FixedGear?"FIXED":flight.GearDown?"DOWN":"UP")+"  PARK "+(flight.ParkingBrake?"SET":"OFF")+"  "+(flight.Grounded?"GROUND":"AIR"),text);
            GUILayout.BeginHorizontal();
            GUILayout.Label("AGL "+(flight.Altitude<0?"—":flight.Altitude.ToString("0")+" m")+"  AoA "+flight.AngleOfAttack.ToString("0")+"°   ",text,GUILayout.ExpandWidth(false));
            GUILayout.Label(FlightTuning.FormatG(flight.NormalG),FlightHud.LoadStyle(text,flight.NormalG));
            GUILayout.EndHorizontal();
            GUILayout.Label(flight.Crashed?"AIRCRAFT DISABLED — "+keys.Name(KeyCode.R)+" to reset":"Integrity "+(flight.Health*100f).ToString("0")+"%"+(flight.Airbrake?"  AIRBRAKE":"")+(flight.Pushing?"  PUSHBACK":""),text);
            if(flight.Online){GUILayout.Label((sync!=null&&sync.Active?"SYNCED FLIGHT":"LOCAL ONLINE FLIGHT")+" • peers "+(sync?.PeerCount??0)+" • aircraft "+(sync?.AircraftCount??0),text);GUILayout.Label(flight.NativeMirrorActive?"CAR POSITION MIRROR ON":"CAR POSITION MIRROR OFF",text);}
            if(flight.Profile.Ufo)GUILayout.Label(tractor?.Guide??"TRACTOR STANDBY",text);
            if(combat!=null&&flight.Profile.Countermeasures){
                GUILayout.Label(combat.Ready?combat.Loadout:"COMBAT OFF / AIRCRAFT DISABLED",text);
                if(combat.Ready&&flight.Profile.Armed)GUILayout.Label(combat.TargetLabel+(combat.Flaring?"  FLARING":""),combat.TargetLabel.EndsWith("LOCKED")?new GUIStyle(text){normal={textColor=new Color(.3f,1f,.38f)}}:text);
                if(combat.Incoming)GUILayout.Label("MISSILE INCOMING — FLARES",new GUIStyle(text){normal={textColor=new Color(1,.38f,.14f)}});
                else if(!string.IsNullOrEmpty(combat.Message))GUILayout.Label(combat.Message,text);
            }
            if(showHelp&&controllerGuide){
                GUILayout.Label("CONTROLLER",text);
                GUILayout.Label(pad.Button(8)+" Engine  •  "+pad.Button(1)+" Park",text);
                GUILayout.Label(pad.AxisName(4)+"/"+pad.AxisName(5)+(flight.Profile.Hover?" Climb / dive  •  ":" Throttle  •  ")+pad.Button(3)+(flight.Profile.Ufo?" Warp":flight.Profile.Rotor?" Hover hold":" AB"),text);
                GUILayout.Label(pad.AxisName(2)+" Yaw  •  "+pad.AxisName(1)+(flight.Profile.Ufo?" Travel  •  ":" Pitch  •  ")+pad.AxisName(0)+(flight.Profile.Ufo?" Strafe":" Roll"),text);
                GUILayout.Label(pad.Button(0)+" Brake  •  "+pad.Button(2)+" Gear  •  "+pad.Button(6)+" Camera",text);
                GUILayout.Label(pad.Button(4)+" Freelook + roll/pitch axes",text);
                if(flight.Profile.Armed)GUILayout.Label(pad.Button(9)+" Target  •  "+pad.Button(10)+" Missile  •  "+pad.Button(11)+" Gun",text);
                if(flight.Profile.Ufo)GUILayout.Label(pad.Button(11)+" + travel axes to roll / pitch",text);
                if(flight.Profile.Ufo)GUILayout.Label(pad.Button(9)+" Select / release • "+pad.Button(10)+" tractor beam",text);
                if(flight.Profile.Bomber)GUILayout.Label(pad.Button(9)+" Bomb bay  •  "+pad.Button(10)+" Bomb release",text);
                if(flight.Profile.Countermeasures)GUILayout.Label(pad.Button(12)+" Flares (hold)",text);
                GUILayout.Label(pad.Button(7)+" Reset  •  "+pad.Button(13)+" Flight mode",text);
                GUILayout.Label(pad.Button(15)+" Course ("+keys.Name(KeyCode.F6)+" / menu)",text);
            }else if(showHelp){
                GUILayout.Label("KEYBOARD / MOUSE",text);
                string K(KeyCode code)=>keys.Name(code);
                GUILayout.Label($"{K(KeyCode.I)} Engine • {K(KeyCode.P)} Park • {K(KeyCode.W)}/{K(KeyCode.S)} "+(flight.Profile.Rotor?"Collective":flight.Profile.Ufo?"Climb / descend":"Throttle"),text);
                string up=K(invertKeyboard?KeyCode.DownArrow:KeyCode.UpArrow),down=K(invertKeyboard?KeyCode.UpArrow:KeyCode.DownArrow);
                GUILayout.Label(up+"/"+down+(flight.Profile.Ufo?" Forward / back • ":" Pitch • ")+K(KeyCode.LeftArrow)+"/"+K(KeyCode.RightArrow)+(flight.Profile.Ufo?" Strafe":" Roll"),text);
                GUILayout.Label($"{K(KeyCode.Q)}/{K(KeyCode.E)} Yaw • {K(KeyCode.Space)} Brake • {K(KeyCode.LeftShift)} "+(flight.Profile.Ufo?"Warp":flight.Profile.Rotor?"Hover hold":"AB"),text);
                GUILayout.Label($"{K(KeyCode.G)} Gear • {K(KeyCode.B)} {(flight.Profile.Ufo?" + travel axes to roll / pitch":"Pushback")} • {K(KeyCode.V)} Camera",text);
                GUILayout.Label($"{K(KeyCode.R)} Reset • {K(KeyCode.F10)} Restore • {K(KeyCode.F8)} Guide",text);
                if(flight.Profile.Armed)GUILayout.Label($"{K(KeyCode.K)} Target • {K(KeyCode.L)} Missile • {K(KeyCode.J)} Gun • {K(KeyCode.N)} Flares",text);
                if(flight.Profile.Ufo)GUILayout.Label($"{K(KeyCode.K)} Target • {K(KeyCode.L)} Tractor • {K(KeyCode.F5)} Release",text);
                if(flight.Profile.Bomber)GUILayout.Label($"{K(KeyCode.K)} Bay • {K(KeyCode.L)} Release • {K(KeyCode.N)} Flares",text);
                if(flight.Profile.Armed)GUILayout.Label(K(KeyCode.F7)+" Solo practice",text);
                GUILayout.Label(K(KeyCode.F6)+" Air course • RMB + mouse freelook",text);
            }else GUILayout.Label(keys.Name(KeyCode.F8)+" Guide • "+keys.Name(KeyCode.F6)+" Course • "+keys.Name(KeyCode.R)+" Reset • "+keys.Name(KeyCode.F10)+" Restore",text);
            GUILayout.EndArea();combat?.DrawTarget();course.Draw(flight);
        }
    }
}
