using DriftFlight.CarX;
using KSL.API;
using UnityEngine;

static class BindingTests {
    public static void Run(Action<bool,string> check){
        NewControls(check);
        HelicopterControls(check);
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
    static void HelicopterControls(Action<bool,string> check){
        foreach(var (name,count,left,right,ls,rs) in new[]{
            ("Xbox Controller",15,14,12,9,10),("Xbox Controller",14,13,11,8,9),("DualSense",18,17,15,10,11)}){
            Kino.Prefs.Clear();Kino.UI.IsVisible=false;
            var d=new Device{name=name,button=new bool[count]};
            string prefix="fx185.2."+(name=="DualSense"?"ps.":"pad.")+"button_";
            void OldDefaults(){
                Kino.Prefs.Set(prefix+6,left);Kino.Prefs.Set(prefix+8,right);
                Kino.Prefs.Set(prefix+9,ls);Kino.Prefs.Set(prefix+14,rs);
            }
            PadInput Make(){
                var p=new PadInput();p.SelectLayout(2);p.TestDevice(d);return p;
            }
            OldDefaults();Kino.Prefs.Set(prefix+5,-1);
            var pad=Make();
            check(pad.TestSlot(false,5)==-1&&pad.TestSlot(false,14)==4,"Upgrade saved helicopter defaults without changing custom weapon swap "+name);
            pad=Make();
            foreach(var (button,action) in new[]{(left,9),(right,6),(ls,7),(rs,8)}){
                d.button[button]=true;d.axis[1]=.8f;pad.Poll(true);
                check(Enumerable.Range(0,16).Where(i=>pad.Take(i)).SequenceEqual(new[]{action})&&pad.Throttle>.6f&&!pad.Fire,"Helicopter single action "+action+" on "+name+" "+count);
                pad.Poll(true);check(!pad.Take(action),"No repeat on held helicopter button "+button);
                d.button[button]=false;pad.Poll(true);check(!pad.Take(action)&&!pad.Take(14),"No duplicate on release "+button);
            }
            foreach(int first in new[]{4,5}){
                d.button[first]=true;pad.Poll(true);
                d.button[9-first]=true;pad.Poll(true);
                check(pad.ModePressed&&!pad.Freelook&&!pad.Take(14),"Bumpers select firing mode "+name+" "+first);
                d.button[first]=false;pad.Poll(true);
                check(!pad.Take(14)&&!pad.Freelook,"No extra zoom or freelook on first release");
                d.button[9-first]=false;pad.Poll(true);
                check(!pad.Take(14),"No extra zoom on second release");
            }
            d.button[4]=true;pad.Poll(true);pad.Poll(false);d.button[4]=false;pad.Poll(true);
            check(!pad.Take(14),"Opening menu cancels pending zoom");
            Kino.Prefs.Clear();OldDefaults();Kino.Prefs.Set(prefix+8,-1);pad=Make();
            check(pad.TestSlot(false,8)==-1&&pad.TestSlot(false,9)==ls&&pad.TestSlot(false,7)==-1,"Custom lock remains unique and cleared engine stays clear "+name);
            Kino.UI.IsVisible=true;Kino.UI.Next="Restore matching controller defaults";pad.Draw(new FlightKeys());
            check(pad.TestSlot(false,8)==rs&&pad.TestSlot(false,7)==ls&&pad.TestSlot(false,6)==right&&pad.TestSlot(false,9)==left,"Restore helicopter defaults "+name);
            Kino.UI.IsVisible=false;
        }
        Kino.Prefs.Clear();
    }
    static void NewControls(Action<bool,string> check){
        Kino.Prefs.Clear();Kino.UI.IsVisible=false;
        foreach(bool sony in new[]{false,true}){
            var d=new Device{name=sony?"DualSense":"Xbox Controller"};
            var p=new PadInput();p.SelectLayout(1);p.TestDevice(d);
            int up=sony?14:11,left=sony?17:14,stick=sony?10:9,rb=5;
            d.button[left]=true;p.Poll(true,true);
            check(p.Take(9)&&!p.Take(10),"D-pad left locks once "+d.name);
            p.Poll(true,true);check(!p.Take(9),"No second lock from held D-pad "+d.name);
            d.button[left]=false;d.button[stick]=true;d.axis[1]=.9f;p.Poll(true,true);
            check(p.Take(10)&&p.Throttle>.7f&&!p.Fire,"Stick click cycles without firing or stealing throttle "+d.name);
            d.button[stick]=false;d.button[3]=true;p.Poll(true,true);
            check(p.TakePlaneBoost()&&!p.TakePlaneSwap()&&!p.Fire,"Face button toggles afterburner only "+d.name);
            d.button[3]=false;d.button[up]=true;p.Poll(true,true);
            check(p.TakePlaneSwap()&&!p.PlaneLightsPressed&&!p.TakePlaneBoost(),"D-pad Up switches weapons only "+d.name);
            d.button[up]=false;p.Poll(true,true);
            d.button[rb]=d.button[up]=true;p.Poll(true,true);
            check(p.PlaneLightsPressed&&!p.TakePlaneSwap()&&!p.BumperLook,"Lights chord cannot switch weapons "+d.name);
            p.Poll(true,true);check(!p.PlaneLightsPressed,"Held chord toggles lights once "+d.name);
            Array.Clear(d.button);p.Poll(true,false);d.button[up]=true;p.Poll(true,false);
            check(p.Take(5)&&!p.PlaneLightsPressed,"Other planes retain lights "+d.name);
            p.Poll(false,true);check(!p.Take(5)&&!p.Fire,"Inactive controller suppressed "+d.name);
        }
        var k=new FlightKeys();
        int cycle=0,laser=0,primary=0;
        k.Bind(KeyCode.J,()=>primary++,"Fire",ActionType.Hold);
        k.Bind(KeyCode.K,()=>{},"Lock",ActionType.Pressed);
        k.Bind(KeyCode.L,()=>{},"Swap",ActionType.Pressed);
        k.RegisterLayouts();
        k.Bind(KeyCode.T,()=>cycle++,"Next lock target",ActionType.Pressed);
        k.Bind(KeyCode.Mouse0,()=>laser++,"Twin lasers (alternate)",ActionType.Hold);
        k.RegisterLayouts();
        k.SelectLayout(1);Input.key=KeyCode.T;k.Tick(true);Input.key=KeyCode.Mouse0;k.Tick(true);
        check(cycle==1&&primary==1&&laser==0&&k.Name(KeyCode.K)=="X"&&k.Name(KeyCode.L)=="Space","Fighter lock, cycle, select, fire");
        k.SelectLayout(3);k.Tick(true);Input.key=KeyCode.J;k.Tick(true);Input.key=KeyCode.T;k.Tick(true);
        check(cycle==1&&laser==1&&primary==2,"UFO fires with mouse or J, without plane targeting");
        k.SelectLayout(4);Input.key=KeyCode.T;k.Tick(true);Input.key=KeyCode.Mouse0;k.Tick(true);
        check(cycle==1&&laser==1&&primary==3,"Helicopter controls isolated from new actions");
        Input.key=KeyCode.None;
    }
    static string[] Rows(Action draw){
        Kino.UI.Rows=new();draw();
        var rows=Kino.UI.Rows.ToArray();Kino.UI.Rows=null;return rows;
    }
    static void Keyboard(Action<bool,string> check,int layout){
        var pad=new PadInput();
        var calls=new List<KeyCode>();
        var holds=new[]{KeyCode.Mouse0,KeyCode.DownArrow,KeyCode.UpArrow,KeyCode.B,KeyCode.J,KeyCode.N,
            KeyCode.RightArrow,KeyCode.LeftArrow,KeyCode.E,KeyCode.Q,KeyCode.W,KeyCode.S,KeyCode.Space,KeyCode.Mouse1};
        var presses=new[]{KeyCode.T,KeyCode.F10,KeyCode.I,KeyCode.P,KeyCode.G,KeyCode.R,KeyCode.V,KeyCode.F8,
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
        check(rows.Length==new[]{27,30,28,31,29}[layout]&&rows.All(s=>!s.Contains("[Unbound]")),"Unique keyboard preset "+layout);
        check(Kino.Input.ids.Count==90,"KSL has distinct plane, helicopter and UFO entries "+layout);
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
        int[] buttonSlots=Enumerable.Range(0,16).Where(i=>layout==0?i!=5&&i!=14:layout==1?i!=11&&i!=14:layout==2?i!=12:i!=7&&i!=12).ToArray();
        check(rows.Length==axisSlots.Length+buttonSlots.Length,"Editable controller slots "+name+" layout "+layout);
        for(int n=0;n<rows.Length;n++){
            bool axis=n<axisSlots.Length;
            int slot=axis?axisSlots[n]:buttonSlots[n-axisSlots.Length];
            void Set(bool on){device.axis[6]=axis&&on?1:0;device.button[18]=!axis&&on;}
            bool Active(){
                if(axis)return slot switch{0=>pad.Roll>.9,1=>pad.Pitch<-.9,2=>pad.Yaw>.9,3=>pad.Throttle>.9,
                    4=>layout==0?pad.Throttle>.9:pad.Fire,_=>layout==0?pad.Throttle<-.9:layout==1?pad.Zoom:pad.FlareHeld};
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
                check(!Active(),"Controller former input inactive "+name+" "+layout+" "+rows[n]);
                Array.Clear(device.axis);Array.Clear(device.button);pad.Poll(true);
            }
        }
    }
}
