using KSL.API;
using UnityEngine;

namespace DriftFlight.CarX
{
    public sealed partial class DriftFlightMod
    {
        int editFamily;
        bool classicHeli,invertKeyboard;
        float keyboardSensitivity=1f,aimSensitivity=1f,mouseLookSensitivity=2f,padLookSensitivity=2f;

        int SetInputLayout(){
            if(!Kino.UI.IsVisible)editFamily=0;
            int layout=editFamily==0?AircraftFamily:editFamily;
            if(layout!=pad.Layout)ClearKeys();
            pad.SelectLayout(layout);
            keys.SelectLayout(layout==2&&!classicHeli?4:layout);
            return layout;
        }

        void SelectEditor(int family){
            keys.Cancel();
            pad.Cancel();
            editFamily=family;
            SetInputLayout();
        }

        enum SettingsTab { General, Controls, Visuals, About, Audio, Updater }
        SettingsTab tab;
        bool soundsEnabled=true;

        // KSL has already drawn its stock header when OnUIDraw runs. Replace
        // just this context after repaint so Back returns to the mod list.
        void OpenSettings(){
            if(Event.current.type!=EventType.Repaint)return;
            Kino.UI.PopContext();
            Kino.UI.PushContext(DrawSettings,CloseSettings,"FlightX "+ReleaseRules.Current);
        }

        void CloseSettings(){
            SelectEditor(0);
            tab=SettingsTab.General;
        }

        void DrawSettings(){
            var next=tab;
            void Tab(string title,Group group,SettingsTab target){
                if(Kino.UI.Button(title,group,tab==target))next=target;
            }
            Kino.UI.BeginHorizontal();
            Tab("General",Group.HLeft,SettingsTab.General);
            Tab("Controls",Group.HMiddle,SettingsTab.Controls);
            Tab("Visuals",Group.HRight,SettingsTab.Visuals);
            Kino.UI.EndHorizontal();
            Kino.UI.BeginHorizontal();
            Tab("About",Group.HLeft,SettingsTab.About);
            Tab("Audio",Group.HMiddle,SettingsTab.Audio);
            Tab("Updater",Group.HRight,SettingsTab.Updater);
            Kino.UI.EndHorizontal();
            if(next!=tab){
                SelectEditor(0);
                tab=next;
            }
            switch(tab){
                case SettingsTab.General: DrawGeneral();break;
                case SettingsTab.Controls: DrawControls();break;
                case SettingsTab.Visuals: DrawVisuals();break;
                case SettingsTab.About:
                    Kino.UI.Label("FlightX "+ReleaseRules.Current+" — standalone aircraft for CarX");
                    Kino.UI.Label("By DriftFlight");
                    Kino.UI.Hyperlink("FlightX on GitHub","https://github.com/lookuptongueout/FlightX");
                    break;
                case SettingsTab.Audio: DrawAudio();break;
                case SettingsTab.Updater:
                    Kino.UI.Label("Installed version: FlightX "+ReleaseRules.Current);
                    updates.Draw();
                    break;
            }
        }

        static bool DrawGarageToggle(ref bool visible){
            if(!Kino.UI.Toggle("Show Aircraft in Garage",ref visible))return false;
            Kino.Prefs.Set("fx184_showGarage",visible);
            return true;
        }

        void DrawAudio(){
            Kino.UI.GroupLabel("Audio Settings");
            if(Kino.UI.Toggle("Sound effects",ref soundsEnabled)){
                Kino.Prefs.Set("v12_sound",soundsEnabled);
                FmodJetAudio.SetEnabled(soundsEnabled);
            }
            FlightAudioMix.Draw();
            Kino.UI.Label("Optional WAV overrides: "+FmodJetAudio.OverrideFolder);
        }

        void DrawVisuals(){
            if(Kino.UI.Toggle("Clear propellers and removable canopy frames",ref clearCockpit))Kino.Prefs.Set("v11_clearCockpit",clearCockpit);
            if(Kino.UI.Slider(ref speedFov,0f,20f,"FlightX speed FOV +"+speedFov.ToString("0")+"° (0 = off)"))Kino.Prefs.Set("fx181_speedFov",speedFov);
            if(Kino.UI.Slider(ref cockpitFov,75,105,"Cockpit FOV "+cockpitFov.ToString("0")+"°"))Kino.Prefs.Set("v11_cockpitFov",cockpitFov);
            ApplyCockpitSettings();
        }

        void DrawControls(){
            if(Kino.UI.Toggle("Invert keyboard pitch",ref invertKeyboard))Kino.Prefs.Set("v05_kb_invert",invertKeyboard);
            if(Kino.UI.Slider(ref keyboardSensitivity,FlightTuning.SensitivityMin,FlightTuning.SensitivityMax,"Keyboard sensitivity "+keyboardSensitivity.ToString("0.00")))Kino.Prefs.Set("v05_kb_sensitivity",keyboardSensitivity);
            if(Kino.UI.Slider(ref aimSensitivity,.15f,3f,"Mouse aim sensitivity "+aimSensitivity.ToString("0.00")))Kino.Prefs.Set("fx186.mouseAim",aimSensitivity);
            if(Kino.UI.Slider(ref mouseLookSensitivity,FlightTuning.LookMin,FlightTuning.LookMax,"Mouse freelook sensitivity "+mouseLookSensitivity.ToString("0.00")))Kino.Prefs.Set("v13_mouseLook",mouseLookSensitivity);
            if(Kino.UI.Slider(ref padLookSensitivity,FlightTuning.LookMin,FlightTuning.LookMax,"Controller freelook sensitivity "+padLookSensitivity.ToString("0.00")))Kino.Prefs.Set("v13_padLook",padLookSensitivity);
            ApplyCockpitSettings();

            DrawInputGroup(1,"Plane controls");
            DrawInputGroup(2,"Helicopter controls");
            DrawInputGroup(3,"UFO controls");
        }

        void DrawInputGroup(int family,string title){
            if(Kino.UI.Button(title+(editFamily==family?"  [-]":"  [+]")))
                SelectEditor(editFamily==family?0:family);
            if(editFamily!=family)return;

            if(family==2&&Kino.UI.Toggle("Use 1.8.6 helicopter keyboard bindings",ref classicHeli)){
                Kino.Prefs.Set("fx187.classicHeli",classicHeli);
                ClearKeys();
                SelectEditor(family);
            }
            keys.Draw(pad);
            pad.Draw(keys);
        }
    }
}
