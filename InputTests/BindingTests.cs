using DriftFlight.CarX;
using KSL.API;
using UnityEngine;

static class BindingTests {
    public static void Run(Action<bool,string> check){
        foreach(int layout in new[]{1,3,4,2,0})StandardLayout(check,layout);
        foreach(int layout in new[]{1,2,3,4,0}){
            Kino.Prefs.Clear();
            Kino.UI.IsVisible=false;
            var keys=new FlightKeys();
            int engine=0,power=0,menu=0;
            keys.Bind(KeyCode.I,()=>engine++,"Engine",ActionType.Pressed);
            keys.Bind(KeyCode.W,()=>power++,"Power",ActionType.Hold);
            keys.Bind(KeyCode.F6,()=>menu++,"Menu",ActionType.Pressed);
            keys.RegisterLayouts();
            keys.SelectLayout(layout);
            void Map(KeyCode id,params KeyCode[] chord){
                string action=id==KeyCode.I?"Engine":id==KeyCode.W?(layout>=2?"Collective up":"Power"):"Menu";
                Kino.Input.Row(layout,action).Keys=chord;
            }
            void Press(KeyCode key,KeyCode? native=null,bool inMenu=false){
                Input.key=key;
                if(native.HasValue)Kino.Input.bound[native.Value]();
                keys.Tick(!inMenu,inMenu);
            }
            Map(KeyCode.I,KeyCode.T);
            Press(KeyCode.T,KeyCode.I);
            check(engine==1&&keys.Name(KeyCode.I)=="T","Saved KSL engine key fires once on layout "+layout);
            keys.SelectLayout(layout<=1?4:1);
            check(keys.Name(KeyCode.I)=="I","KSL edits isolated from other aircraft "+layout);
            keys.SelectLayout(layout);
            Press(KeyCode.I);
            check(engine==1,"Former engine key is inactive "+layout);
            Map(KeyCode.W,KeyCode.G);
            Press(KeyCode.G,KeyCode.W);Press(KeyCode.G,KeyCode.W);
            check(power==2&&keys.Held(KeyCode.W),"Throttle or collective hold uses remap "+layout);
            Press(layout==1?KeyCode.LeftShift:KeyCode.W);
            check(power==2&&!keys.Held(KeyCode.W),"Throttle or collective default released "+layout);
            Map(KeyCode.I,KeyCode.LeftShift,KeyCode.I);
            Press(KeyCode.I);
            check(engine==1&&keys.Name(KeyCode.I)=="Shift+I","Partial chord blocked "+layout);
            Input.modifier=KeyCode.LeftShift;Press(KeyCode.I,KeyCode.I);Input.modifier=KeyCode.None;
            check(engine==2,"Complete chord fires once "+layout);
            Map(KeyCode.I);Press(KeyCode.I);
            check(engine==3&&keys.Name(KeyCode.I)=="I","Cleared KSL key restores standard action "+layout);
            Map(KeyCode.F6,KeyCode.X);Press(KeyCode.X,KeyCode.F6);Press(KeyCode.X,KeyCode.F6,true);Press(KeyCode.F6,null,true);
            check(menu==2,"Menu opens and closes only on the remap "+layout);
        }
        Input.key=KeyCode.None;
        foreach(int layout in new[]{0,1,2,3,4})Keyboard(check,layout);
        foreach(string device in new[]{"Xbox Controller","DualSense","Generic joystick"})
            for(int layout=0;layout<4;layout++)Controller(check,layout,device);
    }
    static void StandardLayout(Action<bool,string> check,int layout){
        Kino.Prefs.Clear();Kino.UI.IsVisible=false;
        var keys=new FlightKeys();
        var fired=new List<KeyCode>();
        var defaults=new Dictionary<KeyCode,KeyCode>{
            [KeyCode.I]=KeyCode.I,[KeyCode.P]=KeyCode.P,[KeyCode.F6]=KeyCode.F6,[KeyCode.B]=KeyCode.B,
            [KeyCode.W]=layout==1?KeyCode.LeftShift:KeyCode.W,
            [KeyCode.S]=layout==1?KeyCode.LeftControl:KeyCode.S,
            [KeyCode.UpArrow]=layout==1?KeyCode.W:layout==4?KeyCode.LeftShift:KeyCode.UpArrow,
            [KeyCode.DownArrow]=layout==1?KeyCode.S:layout==4?KeyCode.Space:KeyCode.DownArrow,
            [KeyCode.LeftArrow]=layout==1?KeyCode.A:layout==4?KeyCode.Q:KeyCode.LeftArrow,
            [KeyCode.RightArrow]=layout==1?KeyCode.D:layout==4?KeyCode.E:KeyCode.RightArrow,
            [KeyCode.LeftShift]=layout==1||layout==4?KeyCode.H:KeyCode.LeftShift
        };
        foreach(var code in defaults.Keys)
            keys.Bind(code,()=>fired.Add(code),code.ToString(),code==KeyCode.I?ActionType.Pressed:ActionType.Hold);
        keys.RegisterLayouts();
        keys.SelectLayout(layout);
        foreach(var missing in new[]{Array.Empty<KeyCode>(),new[]{KeyCode.None},null}){
            foreach(var slot in Kino.Input.current.Values)slot.Keys=missing;
            foreach(var pair in defaults){
                fired.Clear();Input.key=pair.Value;keys.Tick(true);
                check(keys.Name(pair.Key)!="Unbound"&&keys.Held(pair.Key)&&fired.SequenceEqual(new[]{pair.Key}),
                    $"Preset works with missing KSL fields on layout {layout}, {pair.Key} via {pair.Value}");
            }
        }
        Input.key=KeyCode.None;
    }
    static string[] Rows(Action draw){
        Kino.UI.Rows=new();draw();
        var rows=Kino.UI.Rows.ToArray();Kino.UI.Rows=null;return rows;
    }
    static void Keyboard(Action<bool,string> check,int layout){
        var pad=new PadInput();
        var calls=new List<KeyCode>();
        var holds=new[]{KeyCode.DownArrow,KeyCode.UpArrow,KeyCode.B,KeyCode.J,KeyCode.N,
            KeyCode.RightArrow,KeyCode.LeftArrow,KeyCode.E,KeyCode.Q,KeyCode.W,KeyCode.S,KeyCode.Space,KeyCode.Mouse1};
        var presses=new[]{KeyCode.F10,KeyCode.I,KeyCode.P,KeyCode.G,KeyCode.R,KeyCode.V,KeyCode.F8,
            KeyCode.K,KeyCode.F5,KeyCode.L,KeyCode.F6,KeyCode.F7,KeyCode.LeftShift,KeyCode.H,KeyCode.Z,KeyCode.C,KeyCode.Mouse2};
        FlightKeys Make(){
            var k=new FlightKeys();
            foreach(var code in holds.Concat(presses))
                k.Bind(code,()=>calls.Add(code),code.ToString(),holds.Contains(code)?ActionType.Hold:ActionType.Pressed);
            Kino.Input.current.Clear();Kino.Input.ids.Clear();
            k.RegisterLayouts();
            k.SelectLayout(layout);return k;
        }
        Kino.Prefs.Clear();Kino.UI.IsVisible=true;
        var keys=Make();
        var rows=Rows(()=>keys.Draw(pad));
        check(rows.Length==new[]{27,29,28,30,29}[layout]&&rows.All(s=>!s.Contains("[Unbound]")),"Unique keyboard preset "+layout);
        check(Kino.Input.ids.Count==88,"KSL has distinct plane, helicopter and UFO entries "+layout);
        foreach(var slot in Kino.Input.current.Values)slot.Keys=Array.Empty<KeyCode>();
        check(Rows(()=>keys.Draw(pad)).SequenceEqual(rows),"All visible defaults survive empty KSL records "+layout);
        Kino.UI.IsVisible=false;
        foreach(var key in Enum.GetValues<KeyCode>()){
            calls.Clear();Input.key=key;keys.Tick(true);
            check(calls.Count<=1,"At most one standard action per physical key "+layout+" "+key);
        }
        calls.Clear();
        foreach(var key in Enum.GetValues<KeyCode>()){Input.key=key;keys.Tick(true);}
        check(calls.Distinct().Count()==rows.Length,"All visible defaults fire with empty KSL records "+layout);
        Input.key=KeyCode.None;
        foreach(var row in rows){
            Kino.Prefs.Clear();keys=Make();calls.Clear();Kino.UI.IsVisible=true;
            Kino.UI.Next=row;keys.Draw(pad);Time.frameCount++;Input.key=KeyCode.U;keys.Tick(false);
            keys=Make();Kino.UI.IsVisible=false;keys.Tick(true);
            check(calls.Count==1&&keys.Name(calls[0])=="U"&&keys.Held(calls[0]),"Rebound and reloaded "+layout+" "+row);
            var action=calls[0];
            if(Kino.Input.bound.TryGetValue(action,out var native))native();
            foreach(var old in Enum.GetValues<KeyCode>()){
                if(old==KeyCode.U)continue;
                Input.key=old;keys.Tick(true);
            }
            check(calls.Count(c=>c==action)==1,"Only replacement activates "+action+" layout "+layout);
            Input.key=KeyCode.None;
        }
        Kino.Prefs.Clear();keys=Make();
        Kino.Input.Row(layout,"I").Keys=new[]{KeyCode.W};
        keys.Tick(true);
        check(keys.Name(KeyCode.I)=="I"&&keys.Name(layout==1?KeyCode.UpArrow:KeyCode.W)=="W","Conflicting KSL edit leaves both defaults usable "+layout);
        Kino.Input.Row(layout,"I").Keys=new[]{KeyCode.U};
        Kino.UI.IsVisible=true;Kino.UI.Next="I   [";keys.Draw(pad);
        Time.frameCount++;Input.key=KeyCode.I;keys.Tick(false);
        keys.SelectLayout(layout<=1?4:1);
        check(keys.Name(KeyCode.I)=="I","Other aircraft retain the standard engine key "+layout);
        keys.SelectLayout(layout);calls.Clear();keys.Tick(true);
        check(keys.Name(KeyCode.I)=="I"&&calls.SequenceEqual(new[]{KeyCode.I}),"Explicit preset choice wins over KSL "+layout);
        Kino.UI.Next="I   [";keys.Draw(pad);Kino.UI.Next="Reset this action";keys.Draw(pad);
        check(!keys.Recording&&keys.Name(KeyCode.I)=="U","Single reset restores KSL "+layout);
        Kino.UI.Next="I   [";keys.Draw(pad);Time.frameCount++;Input.key=KeyCode.Mouse4;keys.Tick(false);
        check(keys.Name(KeyCode.I)=="Mouse4","Extra mouse buttons rebind "+layout);
        Kino.UI.Next="Restore keyboard defaults";keys.Draw(pad);
        check(keys.Name(KeyCode.I)=="U","Reset resumes saved KSL mapping "+layout);
        Input.key=KeyCode.None;
    }
    static void Controller(Action<bool,string> check,int layout,string name){
        var device=new Device{name=name,axis=new float[7],button=new bool[19]};
        var keys=new FlightKeys();
        PadInput Make(){
            var p=new PadInput();p.SelectLayout(layout);p.TestDevice(device);return p;
        }
        Kino.Prefs.Clear();Kino.UI.IsVisible=true;
        var pad=Make();
        var rows=Rows(()=>pad.Draw(keys));
        int[] axisSlots=layout==0?new[]{0,1,2,4,5}:new[]{0,1,2,3,4,5};
        int[] buttonSlots=Enumerable.Range(0,16).Where(i=>layout==0?i!=5&&i!=14:layout==1?i!=11&&i!=14:i!=7&&i!=12).ToArray();
        check(rows.Length==axisSlots.Length+buttonSlots.Length,"Editable controller slots "+name+" layout "+layout);
        for(int n=0;n<rows.Length;n++){
            bool axis=n<axisSlots.Length;
            int slot=axis?axisSlots[n]:buttonSlots[n-axisSlots.Length];
            void Set(bool on){device.axis[6]=axis&&on?1:0;device.button[18]=!axis&&on;}
            bool Active(){
                if(axis)return slot switch{0=>pad.Roll>.9,1=>pad.Pitch<-.9,2=>pad.Yaw>.9,3=>pad.Throttle>.9,
                    4=>layout==0?pad.Throttle>.9:pad.Fire,_=>layout==0?pad.Throttle<-.9:layout==1?pad.Zoom:pad.FlareHeld};
                if(slot==9&&layout==2){Set(false);pad.Poll(true);}
                return slot switch{0=>pad.Brake,4=>pad.BumperLook,11 when layout==0=>pad.Gun,12=>pad.FlareHeld,_=>pad.Take(slot)};
            }
            Kino.Prefs.Clear();Kino.UI.IsVisible=true;pad=Make();Kino.UI.Next=rows[n];
            int old=pad.TestSlot(axis,slot);
            pad.Draw(keys);pad.Poll(false);Set(true);pad.Poll(false);Set(false);
            pad=Make();Kino.UI.IsVisible=false;Set(true);pad.Poll(true);
            check(Active(),"Controller remap after reconnect "+name+" "+layout+" "+rows[n]);
            Set(false);pad.Poll(true);
            check(!Active(),"Controller release "+name+" "+layout+" "+rows[n]);
            if(old>=0){
                if(axis)device.axis[old]=1;else device.button[old]=true;
                pad.Poll(true);
                if(!axis&&slot==9&&layout==2)device.button[old]=false;
                check(!Active(),"Controller former input inactive "+name+" "+layout+" "+rows[n]);
                Array.Clear(device.axis);Array.Clear(device.button);pad.Poll(true);
            }
        }
    }
}
