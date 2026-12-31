using KSL.API;
using UnityEngine;
using UI=KSL.API.Kino.UI;

namespace UnityEngine {
    static class Debug { public static void LogWarning(string message)=>throw new Exception(message); }
}
namespace DriftFlight.CarX {
    static class FmodJetAudio {
        public static bool Enabled=true;
        public static void SetEnabled(bool enabled)=>Enabled=enabled;
        public static void RefreshMix(){}
        public const string OverrideFolder="WAV";
    }
    public sealed partial class DriftFlightMod {
        readonly PadInput pad=new();
        readonly FlightKeys keys=new();
        int AircraftFamily=1;
        bool clearCockpit;
        float speedFov=12,cockpitFov=100;
        readonly UpdateChecker updates=new();
        bool showGarage;
        void DrawGeneral()=>DrawGarageToggle(ref showGarage);
        void ClearKeys(){}
        void ApplyCockpitSettings(){}

        public static void CheckControls(Action<bool,string> check){
            Kino.Prefs.Clear();UI.IsVisible=true;UI.Next=null;
            var mod=new DriftFlightMod();
            mod.keys.Bind(KeyCode.I,()=>{},"Engine",ActionType.Pressed);
            mod.keys.Bind(KeyCode.UpArrow,()=>{},"Pitch",ActionType.Hold);
            mod.keys.RegisterLayouts();
            UI.PushContext(null,null,"Mods");
            UI.PushContext(mod.OpenSettings,null,"Stock header");
            Event.current=new Event{type=EventType.Layout};UI.Contexts.Peek().draw();
            check(UI.Contexts.Peek().title=="Stock header","Layout leaves KSL context alone");
            Event.current.type=EventType.Repaint;UI.Contexts.Peek().draw();
            check(UI.Contexts.Count==2&&UI.Contexts.Peek().title=="FlightX "+ReleaseRules.Current,"Replace only FlightX header");
            void Menu(string next=null){
                UI.Items.Clear();UI.RowEnds.Clear();UI.Next=next;UI.Contexts.Peek().draw();
                check(UI.RowEnds.Take(2).SequenceEqual(new[]{3,6})&&
                    UI.Items.Take(6).SequenceEqual(new[]{"General","Controls","Visuals","About","Audio","Updater"}),"FlightX navigation order");
                UI.Items.RemoveRange(0,6);
            }
            Menu();
            check(UI.Items.SequenceEqual(new[]{"Show Aircraft in Garage"}),"General shows renamed garage toggle");
            Menu("Show Aircraft in Garage");
            check(mod.showGarage&&Kino.Prefs.Get("fx184_showGarage",false),"Garage setting keeps existing preference");
            Menu("About");check(UI.Items.Contains("FlightX on GitHub"),"About page");
            Menu("Updater");check(UI.LastLabel.Contains(ReleaseRules.Current.ToString()),"Updater includes installed version");
            Kino.Prefs.Set("fx183_volume_Master",42f);FlightAudioMix.Load();
            Menu("Audio");
            check(UI.Items.Count==10&&UI.Items[0]=="Audio Settings"&&UI.Items[1]=="Sound effects"&&
                UI.Items[2]=="Master FlightX volume 42%"&&UI.Items[9]=="Reset audio levels","Audio contains mute, seven sliders and reset");
            Menu("Sound effects");
            check(!FmodJetAudio.Enabled&&!Kino.Prefs.Get("v12_sound",true)&&Kino.Prefs.Get("fx183_volume_Master",0f)==42f,"Mute retains saved audio levels");
            Menu("Sound effects");check(FmodJetAudio.Enabled&&Kino.Prefs.Get("v12_sound",false),"Unmute persists");
            Menu("Reset audio levels");Menu();
            check(UI.Items[2]=="Master FlightX volume 65%","Audio reset works within tab");
            Menu("Visuals");
            check(UI.Items.Count==3&&UI.Items[0].StartsWith("Clear propellers")&&UI.Items[1].StartsWith("FlightX speed FOV")&&UI.Items[2].StartsWith("Cockpit FOV"),"Visuals contains the three cockpit options");
            Menu("Controls");
            var captions=new[]{"Invert keyboard pitch","Keyboard sensitivity","Mouse aim sensitivity","Mouse freelook sensitivity",
                "Controller freelook sensitivity","Plane controls","Helicopter controls","UFO controls"};
            check(UI.Items.Count==8&&captions.Select((t,i)=>UI.Items[i].StartsWith(t)).All(ok=>ok),"Five shared settings and three collapsed groups");
            for(int i=1;i<=3;i++){
                string group=captions[i+4];
                Menu(group);Menu();
                int start=UI.Items.FindIndex(s=>s.StartsWith(group));
                int end=i==3?UI.Items.Count:UI.Items.FindIndex(s=>s.StartsWith(captions[i+5]));
                int row=UI.Items.FindIndex(s=>s.StartsWith("Engine   ["));
                check(row>start&&row<end&&UI.Items.Count(s=>s.StartsWith("Engine   ["))==1&&mod.pad.Layout==i,"Bindings under "+group);
                check(UI.Items.Any(s=>s.Contains("1.8.6"))==(i==2)&&!UI.Items.Any(s=>s.Contains("1.8.4")),"Only helicopter retains its earlier preset option "+i);
                Menu("Engine   [");check(mod.keys.Recording,"Recording in "+group);
                Menu(group);check(!mod.keys.Recording&&UI.Items.Count==8,"Collapsing cancels capture "+group);
            }
            Menu("UFO controls");Menu("Engine   [");Menu("Visuals");
            check(mod.pad.Layout==1&&!mod.keys.Recording&&mod.keys.Name(KeyCode.UpArrow)=="W","Back restores standard plane bindings");
            Menu("Controls");Menu();
            check(UI.Items.Count==8,"Controls reopens after changing tabs");
            Menu("UFO controls");Menu("Engine   [");Menu("Audio");
            check(!mod.keys.Recording&&mod.pad.Layout==1,"Audio exits key capture and restores active aircraft");
            Menu("General");check(UI.Items.SequenceEqual(new[]{"Show Aircraft in Garage"}),"Return to general settings");
            Menu("Controls");Menu("Helicopter controls");Menu("Engine   [");
            UI.PopContext();
            check(UI.Contexts.Peek().title=="Mods"&&!mod.keys.Recording&&mod.pad.Layout==1,"One Back exits and cancels rebind");
            UI.PopContext();Event.current=null;
            UI.IsVisible=false;
        }
    }
}
