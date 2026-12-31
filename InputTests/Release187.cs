using System.Reflection;
using DriftFlight.CarX;
using KSL.API;
using UnityEngine;
using HarmonyLib;

static class Release187 {
    public static void Run(Action<bool,string> check){
        var keys=new FlightKeys();
        var actions=new List<KeyCode>();
        var preset=new Dictionary<KeyCode,KeyCode>{
            [KeyCode.W]=KeyCode.W,[KeyCode.S]=KeyCode.S,[KeyCode.Q]=KeyCode.A,[KeyCode.E]=KeyCode.D,
            [KeyCode.UpArrow]=KeyCode.LeftShift,[KeyCode.DownArrow]=KeyCode.Space,
            [KeyCode.LeftArrow]=KeyCode.Q,[KeyCode.RightArrow]=KeyCode.E,
            [KeyCode.LeftShift]=KeyCode.H,[KeyCode.Space]=KeyCode.LeftControl,
            [KeyCode.C]=KeyCode.LeftAlt,[KeyCode.Mouse1]=KeyCode.Mouse1,[KeyCode.J]=KeyCode.Mouse0,
            [KeyCode.K]=KeyCode.T,[KeyCode.L]=KeyCode.X,[KeyCode.N]=KeyCode.C,[KeyCode.Z]=KeyCode.Z
        };
        foreach(var k in preset.Keys)keys.Bind(k,()=>actions.Add(k),k.ToString(),ActionType.Pressed);
        keys.SelectLayout(4);
        foreach(var pair in preset){
            actions.Clear();Input.key=pair.Value;keys.Tick(false);
            check(actions.Count==0&&keys.Held(pair.Key),"Helicopter binding and menu guard "+pair.Value);
            keys.Tick(true);
            check(actions.SequenceEqual(new[]{pair.Key}),"Single helicopter action on "+pair.Value);
        }
        Input.key=KeyCode.None;
        keys.SelectLayout(2);check(keys.Name(KeyCode.J)=="J","Classic helicopter preset retained");
        keys.SelectLayout(1);check(keys.Name(KeyCode.K)=="X","Plane target remains X");
        keys.SelectLayout(4);check(keys.Name(KeyCode.K)=="T","Helicopter target restored");
        keys.SelectLayout(3);
        actions.Clear();Input.key=KeyCode.Z;keys.Tick(false);
        check(actions.Count==0,"UFO mouse toggle respects blocked input");
        keys.Tick(true);
        check(actions.SequenceEqual(new[]{KeyCode.Z}),"Z toggles UFO mouse steering");
        Input.key=KeyCode.None;
        check(MouseCyclic.Enabled(3,true,false,true)&&!MouseCyclic.Enabled(3,false,true,false),"UFO mouse preference independent of helicopter bindings");
        check(MouseCyclic.Enabled(2,false,true,false)&&!MouseCyclic.Enabled(2,true,true,true)&&!MouseCyclic.Enabled(2,false,false,true),"Helicopter steering preferences retained");
        check(!MouseCyclic.Enabled(1,false,true,true)&&!MouseCyclic.Enabled(0,false,true,true),"Planes do not use cyclic");
        keys.SelectLayout(4);
        var cyclic=new MouseCyclic();
        float pitch=0,roll=0;
        cyclic.Add(1,1,1);cyclic.Apply(.02f,ref pitch,ref roll);
        check(pitch<0&&roll>0,"Forward and right mouse cyclic");
        pitch=1;roll=0;cyclic.Apply(.02f,ref pitch,ref roll);
        check(pitch==1&&roll>0,"Manual override on one axis");
        pitch=roll=0;cyclic.Apply(.02f,ref pitch,ref roll);
        check(pitch==0,"Manual override discards outstanding motion");
        cyclic.Add(-100,-100,1);pitch=roll=0;cyclic.Apply(.02f,ref pitch,ref roll);
        check(pitch==1&&roll==-1,"Limit large mouse travel");
        cyclic.Clear();pitch=roll=0;cyclic.Apply(.02f,ref pitch,ref roll);
        check(pitch==0&&roll==0,"No queued motion after switching or freelook");
        float Total(float dt){
            cyclic.Clear();cyclic.Add(2,0,1);float sum=0;
            for(int i=0;i<50;i++){float p=0,r=0;cyclic.Apply(dt,ref p,ref r);sum+=r*dt;}
            return sum;
        }
        check(Math.Abs(Total(.01f)-Total(.02f))<.00002f,"Equivalent cyclic travel at 50 and 100 Hz");
        bool active=false;
        RaceInput.Start(()=>active);
        check(Harmony.Prefix!=null&&Harmony.Postfix!=null,"Found HUD race methods");
        bool Mouse()=>(bool)Harmony.Prefix.Invoke(null,null);
        bool Wheel(bool result){
            object[] a={result};Harmony.Postfix.Invoke(null,a);return (bool)a[0];
        }
        check(Mouse()&&Wheel(true)&&!Wheel(false),"Driving retains native wheel and cursor");
        active=true;
        check(!Mouse()&&!Wheel(true)&&!Wheel(false),"Flight suppresses native cursor timer and wheel");
        active=false;check(Mouse()&&Wheel(true),"Menu handoff restores both handlers");
        RaceInput.Stop();check(Harmony.Prefix==null&&Harmony.Postfix==null,"Unload removes race patches");
    }
}

// Small registration double. The live client supplies Harmony and HUD.UIRaceModeContext.
namespace DriftFlight.CarX {
    static partial class RoomScope {
        public static Type GameType(string name)=>name=="HUD.UIRaceModeContext"?typeof(Context):
            name=="HUD.UIRaceStatsContext"?typeof(Stats):name=="HUD.UIWatchPlayerContext"?typeof(Watch):null;
        class Context {bool CanProcessRadialMenu()=>true;void MouseUpdate(){}}
    }
}
namespace HarmonyLib {
    record HarmonyMethod(MethodInfo Info);
    class Harmony {
        public static MethodInfo Prefix,Postfix;
        public Harmony(string id){}
        public void Patch(MethodInfo target,HarmonyMethod prefix=null,HarmonyMethod postfix=null){
            if(target.Name=="MouseUpdate")Prefix=prefix.Info;
            if(target.Name=="CanProcessRadialMenu")Postfix=postfix.Info;
            if(target.Name=="Button"){Prefix=prefix.Info;Postfix=postfix.Info;}
        }
        public void UnpatchSelf(){Prefix=Postfix=null;}
    }
}
