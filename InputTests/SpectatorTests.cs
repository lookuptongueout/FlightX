using DriftFlight.CarX;
using UnityEngine;

internal static class SpectatorTests {
    public static void Run(Action<bool,string> check) {
        check(!DriftFlight.SyncRules.DriverContact(-1,-1,0,0,0)&&
            !DriftFlight.SyncRules.DriverContact(int.MaxValue,int.MaxValue,0,0,0),"Unknown driver never makes solid contact");
        check(!DriftFlight.SyncRules.DriverContact(12,14,.05f,0,0),"A nearby FlightX driver cannot make another car solid");
        check(!DriftFlight.SyncRules.DriverContact(12,12,.41f,0,0),"Stale ground-car announcement loses collision eligibility");
        check(!DriftFlight.SyncRules.DriverContact(12,12,.1f,50,10),"Reject a reused car ID at a different location");
        check(DriftFlight.SyncRules.DriverContact(12,12,.1f,4,10),"Matching FlightX driver accounts for motion during sync");
        check(DriftFlight.SyncRules.Pose(true,1f,0),"Ordinary mirror pose matching remains enabled");
        var view=new SpectatorView();
        var local=new Component { isLocalPlayer=true };
        void Step(bool online=true) => view.Refresh(online,local,SpectatorView.Target());
        RoomScope.target=local;
        Input.key=KeyCode.Tab;
        Step();
        check(view.PlayerList&&!view.Watching,"Tab releases the mouse without changing the local view");
        Input.key=KeyCode.None;
        RoomScope.stats.isActive=true;
        Step();
        check(view.PlayerList,"Player list keeps the cursor after Tab release");
        RoomScope.stats.isActive=false;
        RoomScope.watch.isActive=true;
        RoomScope.target=null;
        Step();
        check(!view.PlayerList&&view.Watching,"Keep native camera while a watched car loads");
        RoomScope.watch.isActive=false;
        RoomScope.target=new Component();
        Step();
        check(view.Watching,"Remote target keeps camera when the watch overlay closes");
        Step(false);
        check(!view.Watching&&!view.PlayerList,"Stale target cannot take over solo flight");
        RoomScope.target=local;
        Step();
        check(!view.Watching&&!view.PlayerList,"Return to local flight when native spectating ends");
    }
}

namespace DriftFlight.CarX {
    static partial class RoomScope {
        public class Stats : Component {}
        public class Watch : Component {}
        public static Stats stats=new Stats();
        public static Watch watch=new Watch();
        public static Component target;
        public static object StaticGet(string name,string property)=>
            name=="CameraSwitch"&&property=="instance"?typeof(RoomScope):null;
        public static object Get(object o,string name)=>
            o is Type&&name=="targetRaceCar"?target:
            o is Component car&&name=="isLocalPlayer"?car.isLocalPlayer:null;
        public static bool Flag(object o,string name)=>o is Component c&&name=="isActive"&&c.isActive;
    }
}

namespace UnityEngine {
    public enum FindObjectsInactive { Include }
    public enum FindObjectsSortMode { None }
    public class Object {
        public static implicit operator bool(Object obj)=>obj!=null;
        public static Object[] FindObjectsByType(Type type,FindObjectsInactive inactive,FindObjectsSortMode mode)
            =>new Object[]{RoomScope.stats,RoomScope.watch}.Where(type.IsInstanceOfType).ToArray();
    }
    public class Component : Object {
        public Component gameObject=>this;
        public bool activeInHierarchy=true, isLocalPlayer, isActive;
    }
}
