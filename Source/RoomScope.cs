using System;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;
using UObject=UnityEngine.Object;
namespace DriftFlight.CarX
{
    internal sealed class RoomScope
    {
        public object State,Room,Client;
        public bool Online;
        // Verified in the supplied game assembly: Disabled=0, Classic=1, Dynamic=2.
        public bool CollisionsAllowed{
            get{if(!Online)return true;try{
                var val=Get(Get(Client,"RoomOptions"),"CollisionType");
                return val is int n&&FlightTuning.RoomCollisionMode(n);
            }catch{return false;}}
        }
        public string RoomName="",RoomIdentity="",Reason="";
        // Compare the scene itself. Unity versions differ on the type returned by Scene.handle.
        readonly Scene scene=SceneManager.GetActiveScene();
        static BindingFlags Public=BindingFlags.Public|BindingFlags.Instance|BindingFlags.Static;
        internal static Type GameType(string n)=>Type.GetType(n+", Assembly-CSharp",false);
        internal static int NetworkId(object car){
            object value=Get(Get(car,"networkPlayer"),"NetworkID");
            if(value==null)return -1;
            try{int id=Convert.ToInt32(value);return id>=0?id:-1;}catch{return -1;}
        }
        internal static object Get(object o,string n){
            if(o==null)return null;
            var t=o.GetType();return t.GetProperty(n,Public)?.GetValue(o,null)??t.GetField(n,Public)?.GetValue(o);
        }
        static string Identity(object client,object room){
            if(client==null||room==null)return "";
            string name=Get(room,"Name")?.ToString()??"",id=Get(room,"Id")?.ToString()??"";
            if(string.IsNullOrEmpty(name)&&string.IsNullOrEmpty(id))return "";
            return (Get(client,"Host")?.ToString()??"")+":"+(Get(client,"Port")?.ToString()??"")+"|"+id+"|"+name;
        }
        internal static object StaticGet(string type,string prop)=>GameType(type)?.GetProperty(prop,Public)?.GetValue(null,null);
        internal static bool Flag(object o,string n)=>Get(o,n) is bool v&&v;
        internal static bool Paused=>Time.timeScale==0 || Flag(StaticGet("GameManager","instance"),"gamePaused");
        static float garageCheck=-1;static bool garageUi;
        internal static bool Garage{
            get{try{
                if(StaticGet("GameManager","isInGarage") is bool v&&v)return true;
                if(Time.unscaledTime<garageCheck)return garageUi;garageCheck=Time.unscaledTime+.4f;garageUi=false;
                // Some game UI transitions don't update the static garage flag immediately.
                foreach(string name in new[]{"UIGarageContext","UICarSelectorContext"}){
                    var t=GameType(name);if(t==null)continue;
                    foreach(var o in UObject.FindObjectsByType(t,FindObjectsSortMode.None))
                        if(o is Component c&&c.gameObject.activeInHierarchy&&Flag(c,"isActive"))return garageUi=true;
                }
            }catch{}return false;}
        }
        public static RoomScope Discover()
        {
            var s=new RoomScope();
            try{
                if(Garage){s.Reason="Enter Freeride first.";return s;}
                foreach(string name in new[]{"FreerideRaceModeState","SyncNetFreerideRaceModeState"}){
                    Type t=GameType(name);if(t==null)continue;
                    foreach(var o in UObject.FindObjectsByType(t,FindObjectsSortMode.None)){
                        if(o.GetType()!=t||!Flag(o,"isCurrent"))continue;
                        if(name=="FreerideRaceModeState"){
                            if(!string.Equals(Get(o,"raceMode")?.ToString(),"Freeride",StringComparison.Ordinal))continue;
                            s.State=o;return s;
                        }
                        s.Online=true;
                        // Read only verified game client reference and public room metadata.
                        // Do not access passwords, modify room options, or send raw game packets.
                        var field=t.GetField("m_sfxClient",BindingFlags.Instance|BindingFlags.NonPublic);
                        s.Client=field?.GetValue(o);
                        s.Room=Get(s.Client,"CurrentRoom")??Get(Get(s.Client,"RoomOptions"),"Room");
                        
                        s.RoomName=Get(s.Room,"Name")?.ToString()??"";s.RoomIdentity=Identity(s.Client,s.Room);
                        
                        s.State=o;return s;
                    }
                }
                s.Reason="Only solo or online Freeride are supported.";
            }catch(Exception ex){s.Reason="Mode check: "+CarXBinding.Root(ex);}
            return s;
        }
        public bool SameContext {
            get{try{return CarXBinding.Alive(State)&&!Garage&&SceneManager.GetActiveScene()==scene&&(!Online||Room==null||RoomIdentity==Identity(Client,Get(Client,"CurrentRoom")??Get(Get(Client,"RoomOptions"),"Room")));}catch{return false;}}
        }
        public bool Valid
        {
            get{try{
                if(!CarXBinding.Alive(State)||Garage||SceneManager.GetActiveScene()!=scene)return false;
                if(!Flag(State,"isCurrent")&&!Paused)return false;
                if(!Online)return string.Equals(Get(State,"raceMode")?.ToString(),"Freeride",StringComparison.Ordinal);
                return Room==null || RoomIdentity==Identity(Client,Get(Client,"CurrentRoom")??Get(Get(Client,"RoomOptions"),"Room"));
            }catch{return false;}}
        }
    }
}
