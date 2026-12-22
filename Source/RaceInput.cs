using System;
using System.Reflection;
using HarmonyLib;

namespace DriftFlight.CarX {
    // The two Freeride contexts share this base implementation. Keep normal
    // CarX action bindings and unrelated game menus intact.
    internal static class RaceInput {
        const string Id="flightx.freeride.controls";
        static Harmony patches;
        static Func<bool> flying;
        static bool OwnsInput(){
            try{return flying!=null&&flying();}catch{return false;}
        }
        static bool MousePrefix()=>!OwnsInput();
        static void WheelPostfix(ref bool __result){
            if(__result&&OwnsInput())__result=false;
        }
        public static void Start(Func<bool> active){
            if(patches!=null)return;
            var context=RoomScope.GameType("HUD.UIRaceModeContext");
            const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
            var wheel=context?.GetMethod("CanProcessRadialMenu",flags,null,Type.EmptyTypes,null);
            var mouse=context?.GetMethod("MouseUpdate",flags,null,Type.EmptyTypes,null);
            if(wheel?.ReturnType!=typeof(bool)||mouse?.ReturnType!=typeof(void))
                throw new MissingMethodException("CarX race input methods changed");
            patches=new Harmony(Id);
            try{
                const BindingFlags hooks=BindingFlags.NonPublic|BindingFlags.Static;
                patches.Patch(wheel,postfix:new HarmonyMethod(typeof(RaceInput).GetMethod(nameof(WheelPostfix),hooks)));
                patches.Patch(mouse,prefix:new HarmonyMethod(typeof(RaceInput).GetMethod(nameof(MousePrefix),hooks)));
                flying=active;
            }catch{Stop();throw;}
        }
        public static void Stop(){
            flying=null;
            if(patches==null)return;
            patches.UnpatchSelf();patches=null;
        }
    }
}
