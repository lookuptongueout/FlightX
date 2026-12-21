using System;
using System.Reflection;
using UnityEngine;
namespace DriftFlight.CarX {
    internal static class NativeNameTags {
        static MethodInfo refresh;static bool searched,failed;
        public static void Refresh(){
            if(failed)return;
            try{
                var ui=RoomScope.StaticGet("GUICommonNickNames","instance");
                if(!CarXBinding.Alive(ui))return;
                if(!searched){refresh=ui.GetType().GetMethod("CustomUpdate",BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic,null,Type.EmptyTypes,null);searched=true;}
                refresh?.Invoke(ui,null);
            }catch(Exception ex){failed=true;Debug.LogWarning("[FlightX] Name tag native refresh could not run: "+CarXBinding.Root(ex));}
        }
    }
}
