using System;
using System.Reflection;
using UnityEngine;
namespace DriftFlight.CarX {
    internal static class InputFocus {
        static readonly Type chat=RoomScope.GameType("Chat.Overlay.UI.InputField.ChatInputFieldElement");
        static readonly Type events=Type.GetType("UnityEngine.EventSystems.EventSystem, UnityEngine.UI",false);
        static readonly Type input=Type.GetType("UnityEngine.Input, UnityEngine.InputLegacyModule",false);
        static readonly MethodInfo axis=input?.GetMethod("GetAxisRaw",new[]{typeof(string)}),mouse=input?.GetMethod("GetMouseButton",new[]{typeof(int)});
        static Component[] chatFields=Array.Empty<Component>();
        static float nextScan;
        static bool selected;
        static int lastFrame=-1;
        public static bool Typing {
            get {
                if(lastFrame==Time.frameCount)return selected;
                lastFrame=Time.frameCount;selected=false;
                try{
                    if(Time.unscaledTime>=nextScan){nextScan=Time.unscaledTime+.5f;
                        if(chat!=null)chatFields=Array.ConvertAll(UnityEngine.Object.FindObjectsByType(chat,FindObjectsSortMode.None),x=>x as Component);
                    }
                    foreach(var c in chatFields)if(c&&c.gameObject.activeInHierarchy&&c.GetType().GetMethod("IsSelected",BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic)?.Invoke(c,null) is bool b&&b){selected=true;return true;}
                    var es=events?.GetProperty("current")?.GetValue(null,null);
                    var go=es?.GetType().GetProperty("currentSelectedGameObject")?.GetValue(es,null) as GameObject;
                    if(go)foreach(var c in go.GetComponentsInParent<Component>(true)){
                        if(!c)continue;string n=c.GetType().Name;
                        if(n.Contains("InputField")&&(!(c.GetType().GetProperty("isFocused")?.GetValue(c,null) is bool focus)||focus)){selected=true;return true;}
                    }
                }catch{}
                return selected;
            }
        }
        public static void Mouse(out float x,out float y,out float zoom,out bool looking){
            x=y=zoom=0;looking=false;
            try{
                looking=mouse?.Invoke(null,new object[]{1}) is bool held&&held;
                if(axis!=null){
                    x=(float)axis.Invoke(null,new object[]{"Mouse X"});y=(float)axis.Invoke(null,new object[]{"Mouse Y"});
                }
                if(axis!=null)zoom=(float)axis.Invoke(null,new object[]{"Mouse ScrollWheel"});
            }catch{}
        }
    }
}
