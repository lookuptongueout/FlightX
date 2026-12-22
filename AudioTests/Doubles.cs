// Exercise the production FMOD reflection path without launching Unity or playing audio.
namespace FMODUnity {
    public static class RuntimeManager {
        public static Core CoreSystem {get;}=new Core();
    }
    [Flags] public enum Mode { LOOP_NORMAL=1,LOOP_OFF=2,_2D=4 }
    public struct Group {}
    public class Core {
        public readonly List<Channel> Channels=new();
        public int createSound(string path,Mode mode,out string sound){
            sound=Path.GetFileNameWithoutExtension(path);
            return 0;
        }
        public int playSound(string sound,Group group,bool paused,out Channel channel){
            channel=new Channel(sound);
            Channels.Add(channel);
            return 0;
        }
    }
    public class Channel(string name) {
        public readonly string Name=name;
        public float Volume;
        public bool Playing=true;
        public int setPaused(bool paused)=>0;
        public int setPitch(float pitch)=>0;
        public int setPan(float pan)=>0;
        public int setVolume(float level){Volume=level;return 0;}
        public int isPlaying(out bool playing){playing=Playing;return 0;}
        public int stop(){Playing=false;return 0;}
    }
}
namespace UnityEngine {
    static class Application {
        public static string persistentDataPath=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N"));
        public static string temporaryCachePath=>persistentDataPath;
    }
    static class Debug { public static void LogWarning(string message)=>throw new Exception(message); }
    static class Time { public const float time=5,deltaTime=.05f,unscaledDeltaTime=5; }
    static class Mathf {
        public static float Clamp(float v,float a,float b)=>Math.Clamp(v,a,b);
        public static float Clamp01(float v)=>Clamp(v,0,1);
        public static float Lerp(float a,float b,float t)=>a+(b-a)*Clamp01(t);
        public static float InverseLerp(float a,float b,float v)=>Clamp01((v-a)/(b-a));
        public static float SmoothStep(float a,float b,float t)=>Lerp(a,b,t*t*(3-2*t));
        public static float Exp(float v)=>MathF.Exp(v);
        public static float Abs(float v)=>MathF.Abs(v);
        public static float Max(float a,float b)=>Math.Max(a,b);
        public static float Min(float a,float b)=>Math.Min(a,b);
    }
}
namespace DriftFlight.CarX {
    static class PackedAsset {
        public static Stream Open(System.Reflection.Assembly assembly,string name)=>throw new Exception(name);
    }
}
namespace KSL.API {
    static class Kino {
        public static class Prefs {
            public static readonly Dictionary<string,float> Saved=new();
            public static float Get(string key,float fallback)=>Saved.GetValueOrDefault(key,fallback);
            public static void Set(string key,float value)=>Saved[key]=value;
        }
        public static class UI {
            public static readonly Dictionary<string,float> Edits=new();
            public static bool Reset;
            public static bool Slider(ref float value,float low,float high,string label){
                if(low!=0||high!=100||!label.EndsWith("%"))throw new Exception(label);
                return Edits.Remove(label[..label.LastIndexOf(' ')],out value);
            }
            public static bool Button(string label)=>Reset&&label=="Reset audio levels";
        }
    }
}
