using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;
namespace DriftFlight.CarX {
    // Owns only mod-created FMOD sound handles. All channels use CoreSystem, including
    // weapons, avoiding Unity AudioSource's inconsistent playback in this game.
    internal sealed class FmodJetAudio:IDisposable {
        object core;MethodInfo create,play;
        readonly Dictionary<string,object> sounds=new Dictionary<string,object>();
        // Store the unscaled level so repeated slider changes never compound,
        // and a channel can be brought back up from zero mid-sound.
        sealed class Voice {
            internal readonly object Channel;
            readonly AudioBus bus;
            internal float Level { get; private set; }
            internal Voice(object channel,AudioBus bus,float level) {
                Channel=channel;
                this.bus=bus;
                SetLevel(level);
            }
            internal void SetLevel(float level) {
                Level=level;
                Set(Channel,"setVolume",Enabled?FlightAudioMix.Apply(bus,level):0f);
            }
            internal void Refresh() {
                try{SetLevel(Level);}catch{} // FMOD can reclaim a channel between frames.
            }
        }
        readonly Dictionary<string,Voice> loops=new Dictionary<string,Voice>();
        readonly List<Voice> oneShots=new List<Voice>();
        readonly List<string> temporary=new List<string>();
        Voice transition,lockChannel;int previousState=-1;
        static readonly HashSet<FmodJetAudio> instances=new HashSet<FmodJetAudio>();
        public static bool Enabled{get;private set;}=true;
        readonly AudioBus engineBus;
        public static void RefreshMix(){
            foreach(var audio in instances){
                foreach(var loop in audio.loops.Values)loop.Refresh();
                audio.transition?.Refresh();
                audio.lockChannel?.Refresh();
                foreach(var shot in audio.oneShots)if(Playing(shot))shot.Refresh();
            }
        }
        readonly string propulsion;
        public FmodJetAudio(string propulsion="jet",bool remote=false){
            this.propulsion=propulsion;
            engineBus=remote?AudioBus.OtherEngines:AudioBus.OwnEngine;
            instances.Add(this);
        }
        public static void SetEnabled(bool enabled){
            Enabled=enabled;
            if(!enabled)foreach(var a in instances){
                Stop(a.transition);a.transition=null;foreach(var c in a.oneShots)Stop(c);a.oneShots.Clear();a.SetLock(false);
                a.pass=null;
                foreach(var loop in a.loops.Values)try{loop.SetLevel(0);}catch{}
            }
        }
        public void SetLock(bool active){
            active&=Enabled;
            if(!active){Stop(lockChannel);lockChannel=null;return;}
            if(lockChannel==null||!Playing(lockChannel))lockChannel=Begin("lock",true,.19f,1f);
        }
        public static string OverrideFolder=>Path.Combine(Application.persistentDataPath,"DriftFlight","Audio");
        static Type Find(string n){foreach(var a in AppDomain.CurrentDomain.GetAssemblies()){var t=a.GetType(n,false);if(t!=null)return t;}return null;}
        static void Confirm(object result,string step){if(result==null||Convert.ToInt32(result)!=0)throw new InvalidOperationException("FMOD "+step+": "+result);}
        void Init(){
            if(core!=null)return;
            core=Find("FMODUnity.RuntimeManager")?.GetProperty("CoreSystem",BindingFlags.Static|BindingFlags.Public)?.GetValue(null,null);
            if(core==null)throw new InvalidOperationException("FMOD CoreSystem unavailable");
            foreach(var m in core.GetType().GetMethods()){
                var p=m.GetParameters();
                if(m.Name=="createSound"&&p.Length==3&&p[0].ParameterType==typeof(string)&&p[2].IsOut)create=m;
                if(m.Name=="playSound"&&p.Length==4&&p[2].ParameterType==typeof(bool)&&p[3].IsOut)play=m;
            }
            if(create==null||play==null)throw new MissingMethodException("FMOD playback API");
        }
        object Load(string name,bool loop){
            Init();instances.Add(this);if(sounds.TryGetValue(name,out object sound))return sound;
            string file=Path.Combine(OverrideFolder,name+".wav");
            if(!File.Exists(file)){
                file=Path.Combine(Application.temporaryCachePath,"driftflight-"+name+"-"+Guid.NewGuid().ToString("N")+".wav");
                Directory.CreateDirectory(Path.GetDirectoryName(file));
                if(name=="pass"||name=="prop_pass"){
                    using(var stream=File.Create(file))FlybySound.Write(stream,name=="prop_pass");
                }else using(var stream=PackedAsset.Open(Assembly.GetExecutingAssembly(),"DriftFlight.Audio."+name+".wav"))
                using(var w=File.Create(file)){if(stream==null)throw new FileNotFoundException(name);stream.CopyTo(w);}
                temporary.Add(file);
            }
            Type mode=create.GetParameters()[1].ParameterType;
            long flags=Convert.ToInt64(Enum.Parse(mode,loop?"LOOP_NORMAL":"LOOP_OFF"))|Convert.ToInt64(Enum.Parse(mode,"_2D"));
            object[] a={file,Enum.ToObject(mode,flags),null};
            Confirm(create.Invoke(core,a),"createSound("+name+")");sounds[name]=a[2];return a[2];
        }
        static void Set(object channel,string n,object v){if(channel!=null)Confirm(channel.GetType().GetMethod(n,new[]{v.GetType()})?.Invoke(channel,new[]{v}),n);}
        AudioBus Route(string name){
            switch(name){
                case "wind":return AudioBus.Wind;
                case "pass":case "prop_pass":return AudioBus.Flybys;
                case "lock":case "warning":return AudioBus.Warnings;
                case "gun":case "impact":case "crash":case "missile":case "flare":return AudioBus.Weapons;
                default:return engineBus;
            }
        }
        Voice Begin(string name,bool loop,float volume,float pitch){
            var s=Load(name,loop);
            var group=Activator.CreateInstance(play.GetParameters()[1].ParameterType);
            object[] a={s,group,true,null};Confirm(play.Invoke(core,a),"playSound("+name+")");
            var c=a[3];
            var voice=new Voice(c,Route(name),volume);
            Set(c,"setPitch",pitch);Set(c,"setPaused",false);return voice;
        }
        public void Start(){
            foreach(string name in propulsion=="rotor"?new[]{"rotor","idle","wind"}:propulsion=="prop"?new[]{"prop","wind"}:propulsion=="ufo"?new[]{"wind"}:new[]{"idle","roar","burner","wind"})loops[name]=Begin(name,true,0,1);
            if(propulsion=="jet"){Load("start",false);Load("stop",false);}
        }
        public void Update(float rpm,float speed,bool burner,bool paused,bool cockpit,int state,float distance=0){
            float att=paused||!Enabled?0:1f/(1f+distance*distance/1200f);
            if(previousState!=state){
                Stop(transition);transition=null;previousState=state;
                if(propulsion=="jet"&&Enabled&&(state==1||state==3))transition=Begin(state==1?"start":"stop",false,att*.55f,1);
            }
            if(transition!=null&&Playing(transition)){transition.SetLevel(att*(cockpit?.48f:.65f));Set(transition.Channel,"setPaused",paused);}
            float running=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.004f,.28f,rpm));
            float power=Mathf.InverseLerp(.28f,1,rpm);
            float interior=cockpit?.65f:1f;
            Layer("rotor",att*running*(.46f+.22f*power)*interior,.36f+.58f*running+.08f*power);
            Layer("prop",att*running*(.22f+.25f*power)*interior,.56f+.68f*rpm);
            Layer("idle",att*running*(state==1?.30f:1f)*(.11f*(1-power)+.025f)*interior,.76f+.24f*Mathf.Clamp01(rpm/.28f)+.08f*power);
            Layer("roar",att*running*(.025f+.34f*power)*interior,.85f+.18f*rpm);
            Layer("burner",att*running*(burner?.34f:0)*interior,.85f+.18f*rpm);
            Layer("wind",att*Mathf.Clamp01((speed-36f)/250f)*(cockpit?.22f:.34f),.7f+Mathf.Clamp01(speed/350f)*.55f);
        }
        void Layer(string name,float volume,float pitch){if(loops.TryGetValue(name,out var ch)){
            float value=Enabled?Mathf.Lerp(ch.Level,Mathf.Clamp01(volume),1-Mathf.Exp(-Time.unscaledDeltaTime*5f)):0;
            ch.SetLevel(value);Set(ch.Channel,"setPitch",pitch);
        }}
        static bool Playing(Voice voice){try{var c=voice.Channel;object[] a={false};return Convert.ToInt32(c.GetType().GetMethod("isPlaying")?.Invoke(c,a))==0&&a[0] is bool b&&b;}catch{return false;}}
        Voice pass;
        float lastRange=-1,closest,approach,passCooldown;
        public bool PassPlaying=>pass!=null&&Playing(pass);
        public void Pass(float distance,float speed,float pan,bool warp=false){
            if(!Enabled||Time.deltaTime<=0){lastRange=-1;return;}
            if(PassPlaying){
                try{Set(pass.Channel,"setPan",Mathf.Clamp(pan,-.95f,.95f));}catch{}
            }
            float previous=lastRange;lastRange=distance;
            if(previous<0||distance>SyncRules.PassRadius(warp)+40f||Mathf.Abs(distance-previous)>24f+(warp?Time.deltaTime*475f:0f)){approach=0;closest=distance;return;}
            float closing=(previous-distance)/Time.deltaTime;
            if(closing>0){approach=Mathf.Max(approach,closing);closest=Mathf.Min(closest,distance);}
            if(closing>=-1||approach<=0)return;
            float amount=SyncRules.PassStrength(speed,closest,approach,warp);
            approach=0;closest=distance;
            if(amount<=0||Time.time<passCooldown)return;
            passCooldown=Time.time+2.4f;
            try{
                oneShots.RemoveAll(c=>!Playing(c));
                pass=Begin(propulsion=="prop"||propulsion=="rotor"?"prop_pass":"pass",false,.15f+.83f*amount,(warp?1.23f:.94f)+amount*.14f);
                oneShots.Add(pass);
            }catch(Exception ex){Debug.LogWarning("[FlightX] Flyby sound: "+ex.Message);}
        }
        public void Play(string name,float volume,float pitch=1){
            if(!Enabled)return;oneShots.RemoveAll(c=>!Playing(c));if(oneShots.Count>=32)return;
            oneShots.Add(Begin(name,false,Mathf.Clamp01(volume),pitch));
        }
        static void Stop(Voice voice){try{var c=voice?.Channel;c?.GetType().GetMethod("stop",Type.EmptyTypes)?.Invoke(c,null);}catch{}}
        public void Dispose(){
            SetLock(false);instances.Remove(this);Stop(transition);transition=null;previousState=-1;foreach(var ch in loops.Values)Stop(ch);foreach(var ch in oneShots)Stop(ch);
            foreach(var s in sounds.Values)try{s?.GetType().GetMethod("release",Type.EmptyTypes)?.Invoke(s,null);}catch{}
            foreach(var f in temporary)try{File.Delete(f);}catch{}
            loops.Clear();sounds.Clear();oneShots.Clear();temporary.Clear();core=null;
        }
    }
}
