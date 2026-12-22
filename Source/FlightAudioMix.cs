using System;
using KSL.API;

namespace DriftFlight.CarX {
    internal enum AudioBus { Master, OwnEngine, OtherEngines, Flybys, Weapons, Wind, Warnings }

    // Percentages are local to this player. Only FlightX channel handles use these gains.
    internal static class FlightAudioMix {
        sealed class Fader {
            internal readonly string Key, Label;
            internal readonly float Default;
            internal float Percent;
            internal Fader(AudioBus bus, string label, int initial) {
                Key="fx183_volume_"+bus;
                Label=label;
                Percent=Default=initial;
            }
            internal float Sanitize(float value) {
                if(float.IsNaN(value)||float.IsInfinity(value))return Default;
                return (float)Math.Round(Math.Max(0,Math.Min(100,value)));
            }
        }
        static readonly Fader[] faders={
            new Fader(AudioBus.Master,"Master FlightX volume",100),
            new Fader(AudioBus.OwnEngine,"Your engine",80),
            new Fader(AudioBus.OtherEngines,"Other players' engines",100),
            new Fader(AudioBus.Flybys,"Flybys",100),
            new Fader(AudioBus.Weapons,"Weapons and explosions",85),
            new Fader(AudioBus.Wind,"Wind and aerodynamic effects",65),
            new Fader(AudioBus.Warnings,"Cockpit warnings",80)
        };
        public static float Apply(AudioBus bus,float volume) {
            float master=faders[(int)AudioBus.Master].Percent*.01f;
            return volume*master*(bus==AudioBus.Master?1f:faders[(int)bus].Percent*.01f);
        }
        public static void Load() {
            foreach(var f in faders) {
                try{f.Percent=f.Sanitize(Kino.Prefs.Get(f.Key,f.Default));}
                catch{f.Percent=f.Default;}
            }
            FmodJetAudio.RefreshMix();
        }
        static bool Save(Fader f,float value) {
            float percent=f.Sanitize(value);
            if(percent==f.Percent)return false;
            f.Percent=percent;
            try{Kino.Prefs.Set(f.Key,percent);}
            catch{UnityEngine.Debug.LogWarning("[FlightX] Could not save "+f.Label);}
            return true;
        }
        public static void Draw() {
            bool changed=false;
            foreach(var f in faders) {
                float percent=f.Percent;
                if(Kino.UI.Slider(ref percent,0f,100f,f.Label+" "+f.Percent.ToString("0")+"%"))
                    changed|=Save(f,percent);
            }
            if(Kino.UI.Button("Reset audio levels"))
                foreach(var f in faders)changed|=Save(f,f.Default);
            if(changed)FmodJetAudio.RefreshMix();
        }
    }
}
