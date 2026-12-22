using System;
using System.Collections.Generic;
using KSL.API;
using UnityEngine;
namespace DriftFlight.CarX {
    internal sealed class FlightKeys {
        sealed class Binding {
            public KeyCode Original,Key;
            public int Id;
            public string Label;
            public Action Action;
            public bool Hold;
        }
        readonly List<Binding> entries=new List<Binding>();
        Binding recording;
        string note="";
        int frame;
        static readonly KeyCode[] codes=(KeyCode[])Enum.GetValues(typeof(KeyCode));
        public bool Recording=>recording!=null;
        public void Cancel(){recording=null;}
        public void Bind(KeyCode key,Action action,string label,ActionType type){
            var entry=new Binding{Original=key,Key=key,Action=action,Label=label.Replace("FlightX: ",""),Hold=type==ActionType.Hold};
            try{entry.Key=(KeyCode)Kino.Prefs.Get("fx18.key."+key,(int)key);}catch{}
            entries.Add(entry);
            // Keep Kino's original bindings live until specifically overridden.
            entry.Id=Kino.Input.Bind(key,()=>{if(entry.Key==key&&!Recording)action();},label,type);
        }
        static string Label(KeyCode key)=>key==KeyCode.LeftShift?"Shift":key.ToString().Replace("Arrow","").Replace("Alpha","");
        public static string LiveName(int id,string fallback){
            try{
                var bind=Kino.Input.GetBind(id);
                var chord=bind.Keys;
                if(chord!=null)return chord.Length==0?"Unbound":string.Join("+",Array.ConvertAll(chord,Label));
            }catch{}
            return fallback;
        }
        public string Name(KeyCode original){
            var entry=entries.Find(b=>b.Original==original);
            var key=entry==null?original:entry.Key;
            return entry!=null&&entry.Key==original?LiveName(entry.Id,Label(key)):Label(key);
        }
        public void Tick(bool allowed){
            if(!Kino.UI.IsVisible)Cancel();
            if(Recording&&Time.frameCount>frame){
                if(Input.GetKeyDown(KeyCode.Escape)){Cancel();return;}
                if(!Input.anyKeyDown)return;
                foreach(var key in codes){
                    if(key==KeyCode.None||key>=KeyCode.Mouse0||!Input.GetKeyDown(key))continue;
                    if(key==KeyCode.F9||key==KeyCode.LeftControl){note="Ctrl+F9 is reserved for flight mode";return;}
                    var conflict=entries.Find(b=>b!=recording&&Name(b.Original)==Label(key));
                    if(conflict!=null){note="Already used by "+conflict.Label+". Choose another key.";return;}
                    try{Kino.Prefs.Set("fx18.key."+recording.Original,(int)key);recording.Key=key;note=recording.Label+" saved";}
                    catch{note="Could not save key";}
                    Cancel();return;
                }
            }
            if(!allowed||Recording)return;
            foreach(var b in entries)if(b.Key!=b.Original&&(b.Hold?Input.GetKey(b.Key):Input.GetKeyDown(b.Key)))b.Action();
        }
        public void Draw(PadInput pad){
            Kino.UI.Label("Keyboard  •  FlightX rebinds take priority over Kino defaults");
            if(Recording)Kino.UI.Label(recording.Label+" — Press a key · Esc to cancel");
            if(note.Length>0)Kino.UI.Label(note);
            foreach(var b in entries)if(Kino.UI.Button(b.Label+"   ["+Name(b.Original)+"]   Rebind")){
                pad.Cancel();recording=b;note="";frame=Time.frameCount;
            }
            if(Kino.UI.Button("Restore keyboard defaults")){
                Cancel();foreach(var b in entries){b.Key=b.Original;Kino.Prefs.Set("fx18.key."+b.Original,(int)b.Key);}note="Keyboard defaults restored";
            }
        }
    }
}
