using System;
using System.Collections.Generic;
using KSL.API;
using UnityEngine;
namespace DriftFlight.CarX {
    internal sealed class FlightKeys {
        sealed class Binding {
            public KeyCode Original,Key;
            public readonly int?[] Ids=new int?[5];
            public string Label;
            public Action Action;
            public bool Hold,Local;
            public KeyCode Effective;
            public KeyCode[] Chord;
            public bool Active(bool held){
                if(Chord==null)
                    return Effective!=KeyCode.None&&(held?Input.GetKey(Effective):Input.GetKeyDown(Effective));
                bool down=false;
                foreach(var key in Chord){
                    if(key==KeyCode.None||!Input.GetKey(key))return false;
                    down|=Input.GetKeyDown(key);
                }
                return held||down;
            }
        }
        readonly List<Binding> entries=new List<Binding>();
        readonly Dictionary<KeyCode,Binding> owners=new Dictionary<KeyCode,Binding>();
        Binding recording;
        string note="";
        Binding conflictFallback;
        int frame,layout;
        bool menuWasVisible;
        float nextRefresh;
        string Prefix=>layout==4?"fx187.heli.key.":layout==0?"fx18.key.":"fx185.key."+layout+".";
        static int Standard(int mode)=>mode==0?1:mode==2?4:mode;
        KeyCode Default(KeyCode original)=>Default(layout,original);
        static KeyCode Default(int layout,KeyCode original){
            if(layout==0&&original==KeyCode.C)return KeyCode.Mouse1;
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
        string Caption(Binding b)=>Caption(layout,b);
        static string Caption(int layout,Binding b){
            if(layout==1&&b.Original==KeyCode.J)return "Fire selected weapon";
            if(layout==1&&b.Original==KeyCode.L)return "Switch gun / missile or release bombs";
            if(layout==1&&b.Original==KeyCode.K)return "Lock / clear target or toggle bomb bay";
            if(b.Original==KeyCode.L)return layout==3?"Tractor beam":layout==0?"Launch missile / release bomb":"Launch missile";
            if(b.Original==KeyCode.K)return layout==3?"Target / release capture":layout==0?"Target / bomb bay":"Toggle nearest target";
            if((layout==2||layout==4)&&b.Original==KeyCode.J)return "Fire unguided rockets";
            if(layout==4){
                if(b.Original==KeyCode.Z)return "Toggle mouse cyclic";
                if(b.Original==KeyCode.UpArrow)return "Cyclic forward";
                if(b.Original==KeyCode.DownArrow)return "Cyclic back";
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
        bool Visible(Binding b)=>Visible(layout,b);
        static bool Visible(int layout,Binding b)=>b.Original==KeyCode.T?layout==1:b.Original==KeyCode.Mouse0?layout==3:
            b.Original==KeyCode.H?layout==3:b.Original==KeyCode.Z?layout==1||layout==3||layout==4:
            b.Original!=KeyCode.Mouse1||layout!=0;
        void Load(Binding b){
            var preset=Default(b.Original);
            string pref=Preference(b);
            b.Key=preset;b.Local=false;
            try{
                var saved=(KeyCode)Kino.Prefs.Get(pref,(int)preset);
                if(!ValidKey(saved))return;
                b.Key=saved;
                // Older versions wrote the preset itself when restoring defaults.
                b.Local=b.Key!=preset||Kino.Prefs.Get(pref+".explicit",false);
            }catch{}
        }
        // Classic freelook was previously hardcoded and had no editable slot.
        string Preference(Binding b)=>Prefix+(layout==0&&b.Original==KeyCode.C?"freelook":b.Original.ToString());
        static bool ValidKey(KeyCode key)=>key!=KeyCode.None&&key<=KeyCode.Mouse6&&Array.IndexOf(codes,key)>=0;
        static KeyCode[] LiveKeys(int id){
            try{
                var keys=Kino.Input.GetBind(id)?.Keys;
                if(keys==null||keys.Length==0)return null;
                foreach(var key in keys)if(!ValidKey(key))return null;
                return keys;
            }catch{return null;}
        }
        // Each family has its own KSL records. Empty slots and unchanged
        // registrations preserve the selected standard or classic preset.
        void Resolve(){
            conflictFallback=null;
            int group=Standard(layout);
            foreach(var b in entries){
                b.Effective=KeyCode.None;b.Chord=null;
                if(!Visible(b))continue;
                b.Effective=b.Key;
                var id=b.Ids[group];
                var keys=id.HasValue&&!b.Local?LiveKeys(id.Value):null;
                if(keys==null)continue;
                if(keys.Length>1)b.Chord=keys;
                else if(keys[0]!=Default(group,b.Original))b.Effective=keys[0];
            }
            // Allow complete swaps, but never leave another control without a key.
            // Each conflict rolls one override back to its unique layout default.
            bool retry;
            do{
                retry=false;
                owners.Clear();
                foreach(var b in entries){
                    if(b.Chord!=null||b.Effective==KeyCode.None)continue;
                    if(owners.TryGetValue(b.Effective,out var prior)){
                        bool preferCurrent=b.Effective==Default(b.Original)||
                            (prior.Effective!=Default(prior.Original)&&b.Local&&!prior.Local);
                        var rejected=preferCurrent?prior:b;
                        if(rejected.Effective==Default(rejected.Original))
                            throw new InvalidOperationException("Duplicate FlightX preset key "+rejected.Effective);
                        rejected.Effective=Default(rejected.Original);
                        conflictFallback=rejected;
                        retry=true;
                        break;
                    }
                    owners.Add(b.Effective,b);
                }
            }while(retry);
        }
        public void SelectLayout(int next){
            if(next==layout)return;
            Cancel();layout=next;note="";
            foreach(var b in entries)Load(b);
            Resolve();
        }
        public bool Held(KeyCode original){
            var binding=entries.Find(b=>b.Original==original);
            return binding!=null&&binding.Active(true);
        }
        static readonly KeyCode[] codes=(KeyCode[])Enum.GetValues(typeof(KeyCode));
        public bool Recording=>recording!=null;
        public void Cancel(){recording=null;}
        public void Bind(KeyCode key,Action action,string label,ActionType type){
            var entry=new Binding{Original=key,Key=key,Action=action,Label=label.Replace("FlightX: ",""),Hold=type==ActionType.Hold};
            Load(entry);
            entries.Add(entry);
            Resolve();
        }
        public void RegisterLayouts(){
            foreach(int group in new[]{1,4,3}){
                string family=group==1?"Plane":group==4?"Helicopter":"UFO";
                foreach(var b in entries){
                    if(!Visible(group,b)||b.Ids[group].HasValue)continue;
                    // KSL stores edits. Only Tick dispatches the active layout,
                    // even if the same physical key occurs in all three groups.
                    string label="FlightX: "+family+" | "+Caption(group,b);
                    try{
                        b.Ids[group]=Kino.Input.Bind(Default(group,b.Original),()=>{},label,b.Hold?ActionType.Hold:ActionType.Pressed);
                    }catch{
                        // KSL may reject a duplicate key. FlightX can still rebind it.
                        b.Ids[group]=null;
                    }
                }
            }
            Resolve();
        }
        static string Label(KeyCode key)=>key==KeyCode.None?"Unbound":key==KeyCode.Mouse2?"MMB":key==KeyCode.Mouse0?"LMB":key==KeyCode.Mouse1?"RMB":key==KeyCode.LeftControl?"Ctrl":key==KeyCode.LeftAlt?"Alt":key==KeyCode.LeftShift?"Shift":key.ToString().Replace("Arrow","").Replace("Alpha","");
        public static string LiveName(int id,string fallback){
            var chord=LiveKeys(id);
            return chord==null?fallback:string.Join("+",Array.ConvertAll(chord,Label));
        }
        public string Name(KeyCode original){
            var entry=entries.Find(b=>b.Original==original);
            if(entry==null)return Label(original);
            return entry.Chord!=null?string.Join("+",Array.ConvertAll(entry.Chord,Label)):Label(entry.Effective);
        }
        public void Tick(bool allowed,bool menu=false){
            // Refresh when leaving settings or starting an input. Don't fetch
            // every KSL record on every physics/render frame during a hold.
            bool visible=Kino.UI.IsVisible;
            if(menuWasVisible||Input.anyKeyDown||Time.unscaledTime>=nextRefresh){
                Resolve();nextRefresh=Time.unscaledTime+1f;
            }
            menuWasVisible=visible;
            if(!visible)Cancel();
            if(Recording&&Time.frameCount>frame){
                if(Input.GetKeyDown(KeyCode.Escape)){Cancel();return;}
                if(!Input.anyKeyDown)return;
                foreach(var key in codes){
                    if(key==KeyCode.None||key>KeyCode.Mouse6||!Input.GetKeyDown(key))continue;
                    if(key==KeyCode.F9||layout==0&&key==KeyCode.LeftControl){note="Ctrl+F9 is reserved for flight mode";return;}
                    if(owners.TryGetValue(key,out var conflict)&&conflict!=recording){
                        note="Already used by "+Caption(conflict)+". Choose another key.";return;
                    }
                    try{
                        Save(recording,key,true);Resolve();note=Caption(recording)+" saved";
                    }
                    catch{note="Could not save key";}
                    Cancel();return;
                }
            }
            if((!allowed&&!menu)||Recording)return;
            foreach(var b in entries){
                if(menu&&b.Original!=KeyCode.F6)continue;
                if(b.Active(b.Hold))b.Action();
            }
        }
        void Save(Binding b,KeyCode key,bool local){
            string pref=Preference(b);
            Kino.Prefs.Set(pref,(int)key);Kino.Prefs.Set(pref+".explicit",local);
            b.Key=key;b.Local=local;
        }
        public void Draw(PadInput pad){
            Resolve();
            Kino.UI.Label("Keyboard and mouse  •  FlightX rebinds override KSL for this layout");
            if(conflictFallback!=null)Kino.UI.Label(Caption(conflictFallback)+" uses its standard key because the saved key is taken.");
            if(Recording){
                Kino.UI.Label(Caption(recording)+" — Press a key · Esc to cancel");
                if(recording.Local&&Kino.UI.Button("Reset this action to KSL or layout default")){
                    Save(recording,Default(recording.Original),false);
                    Cancel();Resolve();note="Action reset";
                }
            }
            if(note.Length>0)Kino.UI.Label(note);
            foreach(var b in entries)if(Visible(b)&&Kino.UI.Button(Caption(b)+"   ["+Name(b.Original)+"]   Rebind")){
                pad.Cancel();recording=b;note="";frame=Time.frameCount;
            }
            if(Kino.UI.Button("Restore keyboard defaults (keep KSL bindings)")){
                Cancel();foreach(var b in entries)Save(b,Default(b.Original),false);
                Resolve();note="Layout reset. Saved KSL bindings still apply.";
            }
        }
    }
}
