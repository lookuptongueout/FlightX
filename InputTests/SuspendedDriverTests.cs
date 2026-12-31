using DriftFlight.CarX;
using SyncMultiplayer;

[Flags] enum PlayerCarState { Other=1, Pause=2 }
namespace SyncMultiplayer {
    static class NetworkController { public static NetworkGame InstanceGame; }
    class NetworkGame {
        public NetworkPlayer LocalPlayer=new NetworkPlayer();
        public Systems systems=new Systems();
    }
    class NetworkPlayer {
        public bool IsLocal=true;
        public object userCar=new object();
    }
    class Systems {
        public NetGamePlayerStateSystem state=new NetGamePlayerStateSystem();
        public T Get<T>() where T:class=>state as T;
    }
    class NetGamePlayerStateSystem {
        public PlayerCarState flags=PlayerCarState.Other;
        public int adds,removes;
        public bool PlayerInPause(NetworkPlayer player)=>(flags&PlayerCarState.Pause)!=0;
        public void AddStateForLocalPlayer(PlayerCarState state){flags|=state;adds++;}
        public void RemoveStateForLocalPlayer(PlayerCarState state){flags&=~state;removes++;}
    }
}
static class SuspendedDriverTests {
    public static void Run(Action<bool,string> check){
        var driver=new SuspendedDriver();
        check(!driver.Ensure(new object()),"No mirror before network game exists");
        var game=NetworkController.InstanceGame=new NetworkGame();
        var player=game.LocalPlayer;
        var car=player.userCar;
        var states=game.systems.state;
        player.IsLocal=false;
        check(!driver.Ensure(car)&&states.adds==0,"Never change another driver");
        player.IsLocal=true;
        check(!driver.Ensure(new object())&&states.adds==0,"Never mirror a replacement car");
        game.systems.state=null;
        check(!driver.Ensure(car),"Keep car parked before native collision system is ready");
        game.systems.state=states;
        check(driver.Ensure(car)&&states.PlayerInPause(player),"Suspend before copying flying pose");
        for(int i=0;i<150;i++)driver.Ensure(car);
        check(states.adds==1,"No repeated native state changes");
        states.flags&=~PlayerCarState.Pause;
        check(driver.Ensure(car)&&states.adds==2,"Reacquire on menu close");
        driver.Release(false);driver.Release(false);
        check(states.flags==PlayerCarState.Other&&states.removes==1,"Restore only acquired flag once");
        states.flags|=PlayerCarState.Pause;
        driver.Ensure(car);driver.Release(false);
        check(states.removes==1&&states.PlayerInPause(player),"Preserve pre-existing pause");
        states.flags=PlayerCarState.Other;
        driver.Ensure(car);driver.Release(true);
        check(states.removes==1&&states.PlayerInPause(player),"Hand back to open native menu");
        states.flags=PlayerCarState.Other;
        driver.Ensure(car);game.LocalPlayer=new NetworkPlayer();driver.Release(false);
        check(states.removes==1,"Do not clear state on a replacement player");
        game.LocalPlayer=player;states.flags=PlayerCarState.Other;driver.Ensure(car);
        NetworkController.InstanceGame=new NetworkGame();driver.Release(false);
        check(states.removes==1&&NetworkController.InstanceGame.systems.state.removes==0,"No cross-room cleanup");
        NetworkController.InstanceGame=null;
    }
}
