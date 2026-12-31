#if NET472
extern alias CarXGame;
using CarXGame::SyncMultiplayer;
using PlayerCarState=CarXGame::PlayerCarState;
#else
using SyncMultiplayer;
#endif

namespace DriftFlight.CarX
{
    // CarX maps a suspended local driver to its noncolliding pause group
    // on other clients. The ordinary car position sampler stays running.
    internal sealed class SuspendedDriver
    {
        NetworkGame game;
        NetworkPlayer player;
        NetGamePlayerStateSystem states;
        bool added;
        public bool Ensure(object car){
            var current=NetworkController.InstanceGame;
            var local=current?.LocalPlayer;
            if(local==null||!local.IsLocal||car==null||!ReferenceEquals(local.userCar,car))return false;
            if(!ReferenceEquals(current,game)||!ReferenceEquals(local,player)||states==null){
                game=current;player=local;added=false;
                states=current.systems?.Get<NetGamePlayerStateSystem>();
                if(states==null)return false;
            }
            // CarX can clear this bit when its own menu closes. Only a
            // transition needs a player-state update.
            if(states.PlayerInPause(local))return true;
            added=true;
            states.AddStateForLocalPlayer(PlayerCarState.Pause);
            return states.PlayerInPause(local);
        }
        public void Release(bool menuOpen){
            try{
                if(added&&!menuOpen&&ReferenceEquals(NetworkController.InstanceGame,game)&&
                    ReferenceEquals(game.LocalPlayer,player)&&player.IsLocal&&states.PlayerInPause(player))
                    states.RemoveStateForLocalPlayer(PlayerCarState.Pause);
            }finally{
                added=false;game=null;player=null;states=null;
            }
        }
    }
}
