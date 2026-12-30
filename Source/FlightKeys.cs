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
        int frame,layout;
        string Prefix=>layout==4?"fx187.heli.key.":layout==0?"fx18.key.":"fx185.key."+layout+".";
        KeyCode Default(KeyCode original){
            if(layout==4)switch(original){
                case KeyCode.UpArrow:return KeyCode.LeftShift;
                case KeyCode.DownArrow:return KeyCode.Space;
                case KeyCode.LeftArrow:return KeyCode.Q;
                case KeyCode.RightArrow:return KeyCode.E;
                case KeyCode.Q:return KeyCode.A;
                case KeyCode.E:return KeyCode.D;
                case KeyCode.LeftShift:return KeyCode.H;
                case KeyCode.Space:return KeyCode.LeftControl;
                case KeyCode.C:return KeyCode.LeftAlt;
                case KeyCode.N:return KeyCode.C;
                case KeyCode.J:return KeyCode.Mouse0;
                case KeyCode.K:return KeyCode.T;
                case KeyCode.L:return KeyCode.X;
            }
            if(layout==1)switch(original){
                case KeyCode.UpArrow:return KeyCode.W;
                case KeyCode.DownArrow:return KeyCode.S;
                case KeyCode.LeftArrow:return KeyCode.A;
                case KeyCode.RightArrow:return KeyCode.D;
                case KeyCode.W:return KeyCode.LeftShift;
                case KeyCode.S:return KeyCode.LeftControl;
                case KeyCode.LeftShift:return KeyCode.H;
                case KeyCode.J:return KeyCode.Mouse0;
                case KeyCode.K:return KeyCode.X;
                case KeyCode.L:return KeyCode.Space;
                case KeyCode.Space:return KeyCode.LeftAlt;
            }
            return original;
        }
        string Caption(Binding b){
            if(layout==4){
                if(b.Original==KeyCode.Z)return "Toggle mouse cyclic";
                if(b.Original==KeyCode.UpArrow)return "Cyclic forward";
                if(b.Original==KeyCode.DownArrow)return "Cyclic back";
                if(b.Original==KeyCode.K)return "Toggle nearest target";
                if(b.Original==KeyCode.L)return "Launch missile";
            }
            if(layout==3&&b.Original==KeyCode.Z)return "Toggle mouse pitch and roll";
            if(layout==3&&b.Original==KeyCode.J)return "Twin lasers";
            if(layout==3&&b.Original==KeyCode.N)return "Barrier shield";
            if(layout>=2){
                if(b.Original==KeyCode.W)return "Collective up";
                if(b.Original==KeyCode.S)return "Collective down";
                if(b.Original==KeyCode.LeftShift)return layout==3?"Warp":"Autohover";
            }
            return b.Label;
        }
        bool Visible(Binding b)=>b.Original==KeyCode.H?layout==3:b.Original==KeyCode.Z?layout==1||layout==3||layout==4:b.Original==KeyCode.C?layout!=0:
            b.Original!=KeyCode.Mouse1||layout!=0;
        public void SelectLayout(int next){
            if(next==layout)return;
            Cancel();layout=next;note="";
            foreach(var b in entries)b.Key=(KeyCode)Kino.Prefs.Get(Prefix+b.Original,(int)Default(b.Original));
            if(layout==3){
                // Previously Z was available for custom UFO bindings.
                var steering=entries.Find(b=>b.Original==KeyCode.Z);
                if(steering!=null&&entries.Exists(b=>b!=steering&&Visible(b)&&b.Key==steering.Key))steering.Key=KeyCode.None;
                var hold=entries.Find(b=>b.Original==KeyCode.H);
                if(hold!=null&&entries.Exists(b=>b!=hold&&Visible(b)&&b.Key==hold.Key))hold.Key=KeyCode.None;
            }
        }
        public bool Held(KeyCode original){
            var binding=entries.Find(b=>b.Original==original);
            return binding!=null&&Input.GetKey(binding.Key);
        }
        static readonly KeyCode[] codes=(KeyCode[])Enum.GetValues(typeof(KeyCode));
        public bool Recording=>recording!=null;
        public void Cancel(){recording=null;}
        public void Bind(KeyCode key,Action action,string label,ActionType type){
            var entry=new Binding{Original=key,Key=key,Action=action,Label=label.Replace("FlightX: ",""),Hold=type==ActionType.Hold};
            try{entry.Key=(KeyCode)Kino.Prefs.Get("fx18.key."+key,(int)key);}catch{}
            entries.Add(entry);
            if(key==KeyCode.H||key==KeyCode.Mouse1||key==KeyCode.Mouse2||key==KeyCode.C||key==KeyCode.Z)return;
            // Keep Kino's original bindings live until specifically overridden.
            entry.Id=Kino.Input.Bind(key,()=>{if(layout==0&&Visible(entry)&&entry.Key==key&&!Recording)action();},label,type);
        }
        static string Label(KeyCode key)=>key==KeyCode.None?"Unbound":key==KeyCode.Mouse2?"MMB":key==KeyCode.Mouse0?"LMB":key==KeyCode.Mouse1?"RMB":key==KeyCode.LeftControl?"Ctrl":key==KeyCode.LeftAlt?"Alt":key==KeyCode.LeftShift?"Shift":key.ToString().Replace("Arrow","").Replace("Alpha","");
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
            return layout==0&&original!=KeyCode.Mouse2&&entry!=null&&entry.Key==original?LiveName(entry.Id,Label(key)):Label(key);
        }
        public void Tick(bool allowed,bool menu=false){
            if(!Kino.UI.IsVisible)Cancel();
            if(Recording&&Time.frameCount>frame){
                if(Input.GetKeyDown(KeyCode.Escape)){Cancel();return;}
                if(!Input.anyKeyDown)return;
                foreach(var key in codes){
                    if(key==KeyCode.None||key>KeyCode.Mouse2||!Input.GetKeyDown(key))continue;
                    if(key==KeyCode.F9||layout==0&&key==KeyCode.LeftControl){note="Ctrl+F9 is reserved for flight mode";return;}
                    var conflict=entries.Find(b=>Visible(b)&&b!=recording&&Name(b.Original)==Label(key));
                    if(conflict!=null){note="Already used by "+conflict.Label+". Choose another key.";return;}
                    try{Kino.Prefs.Set(Prefix+recording.Original,(int)key);recording.Key=key;note=recording.Label+" saved";}
                    catch{note="Could not save key";}
                    Cancel();return;
                }
            }
            if(menu){
                foreach(var b in entries)if(b.Original==KeyCode.F6&&b.Key!=KeyCode.None&&(layout!=0||b.Key!=b.Original)&&Input.GetKeyDown(b.Key))b.Action();
                return;
            }
            if(!allowed||Recording)return;
            foreach(var b in entries)if(Visible(b)&&b.Key!=KeyCode.None&&(layout!=0||b.Original==KeyCode.Mouse2||b.Key!=b.Original)&&(b.Hold?Input.GetKey(b.Key):Input.GetKeyDown(b.Key)))b.Action();
        }
        public void Draw(PadInput pad){
            Kino.UI.Label(layout==0?"Keyboard  •  FlightX rebinds take priority over Kino defaults":"Keyboard and mouse");
            if(Recording)Kino.UI.Label(recording.Label+" — Press a key · Esc to cancel");
            if(note.Length>0)Kino.UI.Label(note);
            foreach(var b in entries)if(Visible(b)&&Kino.UI.Button(Caption(b)+"   ["+Name(b.Original)+"]   Rebind")){
                pad.Cancel();recording=b;note="";frame=Time.frameCount;
            }
            if(Kino.UI.Button("Restore keyboard defaults")){
                Cancel();foreach(var b in entries){b.Key=Default(b.Original);Kino.Prefs.Set(Prefix+b.Original,(int)b.Key);}note="Keyboard defaults restored";
            }
        }
    }
}
