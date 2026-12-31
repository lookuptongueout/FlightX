using System;
using System.Collections.Generic;
using KSL.API;
using UnityEngine;
namespace DriftFlight.CarX
{
    internal sealed class FlightSync : IDisposable
    {
        readonly AircraftAsset assets;
        readonly ulong id=(BitConverter.ToUInt64(Guid.NewGuid().ToByteArray(),0)&0x3FFFFFFFFFFFFFFFUL)|1;
        int packet,combatPacket,tractorPacket;
        bool tractorAllocated,tractorRegistered;
        uint tractorSequence;float nextTractorSend;
        bool fastTractor,fastFlight;
        readonly Queue<byte[]> tractorInbox=new Queue<byte[]>();
        readonly Dictionary<ulong,TractorPeer> tractorPeers=new Dictionary<ulong,TractorPeer>();
        public bool TractorReady=>Active&&tractorRegistered;
        public sealed class TractorPeer{
            public UfoState State;public float Last;
        }

        bool combatRegistered,combatAllocated;
        uint combatSequence;
        byte[] repeatMissile,repeatBomb;
        float bombRetry;
        float repeatAt,repeatUntil;
        readonly Queue<byte[]> combatInbox=new Queue<byte[]>();

        public bool LocalFlaring,LocalVapor;
        public Action<CombatEvent> OnCombat;
        public ulong LocalId=>id;
        public ulong SessionKey=>Active?channel:0;
        public bool CombatReady=>Active&&combatRegistered;
        bool registered,disposed;
        volatile bool accepting;
        readonly object inboxLock=new object();
        readonly Queue<byte[]> inbox=new Queue<byte[]>();
        readonly Dictionary<ulong,Peer> peers=new Dictionary<ulong,Peer>();
        float nextCheck,nextSend,nextIgnore;
        uint sequence;
        int sent,received;
        string transport="No packets yet";
        ulong channel;
        public RoomScope Scope{get;private set;}
        public bool Enabled=true;
        public string Code="";
        public string Status{get;private set;}="Aircraft sync off";
        public int PeerCount=>peers.Count;
        public int AircraftCount {get{int n=0;foreach(var p in peers.Values)if(p.Link!=null)n++;return n;}}
        public bool Active=>!disposed&&Enabled&&registered&&Scope!=null&&Scope.SameContext&&channel!=0&&Provider;
        bool Provider{get{try{return Kino.Sync.IsAvailable;}catch{return false;}}}
        public FlightSync(AircraftAsset a){assets=a;}
        public void Draw(){
            bool old=Enabled;string oldCode=Code;Kino.UI.Toggle("Enable aircraft sync (optional)",ref Enabled);
            Kino.UI.Input(ref Code,32,"Optional shared flight group code");
            if(old!=Enabled||oldCode!=Code){Clear();nextCheck=0;}
            Kino.UI.Label(Status+" | peers "+PeerCount+" | aircraft "+AircraftCount);
            Kino.UI.Label("Packets accepted by provider: "+sent+" | valid packets received: "+received+" | "+transport);
            Kino.UI.Label(CombatReady?"Sync includes combat and tractor beams":"Combat unavailable until peer sync is ready");
            Kino.UI.Label("Same room and optional code; requires KSL sync provider. Impulses/damage are mod-peer only.");
        }
        void Register(){
            if(!Provider)return;
            if(!registered){
                if(Kino.Sync.TryRegisterPacket("flightx.aircraft.v182",out packet)&&Kino.Sync.SetCallback(packet,Receive)){registered=true;Status="KSL sync registered";}
                else Status="KSL packet registration failed";
            }
            if(registered&&!tractorRegistered){
                if(!tractorAllocated)tractorAllocated=Kino.Sync.TryRegisterPacket("flightx.ufo.tractor.v1",out tractorPacket);
                if(tractorAllocated)tractorRegistered=Kino.Sync.SetCallback(tractorPacket,ReceiveTractor);
            }
            if(registered&&!combatRegistered){
                if(!combatAllocated)combatAllocated=Kino.Sync.TryRegisterPacket("driftflight.combat.v10",out combatPacket);
                if(combatAllocated)combatRegistered=Kino.Sync.SetCallback(combatPacket,ReceiveCombat);
            }
        }
        void Receive(IPacket p){
            // Callbacks may arrive off the Unity main thread. Copy only bounded payloads.
            if(!accepting||p==null||p.Id!=packet)return;
            try{byte[] data=p.Data;if(data==null||data.Length!=FlightPacket.Size)return;
                lock(inboxLock){if(inbox.Count<128)inbox.Enqueue((byte[])data.Clone());}
            }catch{}
        }
        void ReceiveCombat(IPacket p){
            if(!accepting||p==null||p.Id!=combatPacket)return;
            try{byte[] data=p.Data;if(data==null||data.Length!=CombatEvent.Size)return;
                lock(inboxLock){if(combatInbox.Count<96)combatInbox.Enqueue((byte[])data.Clone());}
            }catch{}
        }
        void ReceiveTractor(IPacket p){
            if(!accepting||p==null||p.Id!=tractorPacket)return;
            try{var data=p.Data;if(data==null||data.Length!=UfoState.Size)return;
                lock(inboxLock){if(tractorInbox.Count<96)tractorInbox.Enqueue((byte[])data.Clone());}
            }catch{}
        }
        readonly List<ulong> expired=new List<ulong>();
        void DrainTractor(){
            for(int i=0;i<48;i++){
                byte[] data;lock(inboxLock){if(tractorInbox.Count==0)break;data=tractorInbox.Dequeue();}
                if(!TractorReady||!UfoState.TryDecode(data,out var e)||e.Channel!=channel||e.Sender==id||!peers.ContainsKey(e.Sender))continue;
                if(!tractorPeers.TryGetValue(e.Sender,out var t)){
                    if(tractorPeers.Count>=32)continue;t=new TractorPeer();tractorPeers.Add(e.Sender,t);
                }
                if(t.State!=null&&!FlightPacket.Newer(e.Sequence,t.State.Sequence))continue;
                t.State=e;t.Last=Time.unscaledTime;
            }
            expired.Clear();
            foreach(var p in tractorPeers)if(Time.unscaledTime-p.Value.Last>1.2f||!peers.ContainsKey(p.Key))expired.Add(p.Key);
            foreach(var key in expired)tractorPeers.Remove(key);
        }
        ulong localCaptor,localPassenger;
        Vector3 localCargo;
        public void SendTractor(UfoState state){
            localCaptor=state.Captor;localPassenger=state.Target;localCargo=new Vector3(state.X,state.Y,state.Z);
            if(!TractorReady)return;
            bool fast=(state.Flags&(UfoState.Captured|UfoState.Beam|UfoState.NativeCar))!=0;
            if(!TractorRules.SendDue(Time.unscaledTime,fast,.22f,ref fastTractor,ref nextTractorSend))return;
            try{state.Channel=channel;state.Sender=id;state.Sequence=++tractorSequence;var bytes=state.Encode();
                if(UfoState.TryDecode(bytes,out _))Kino.Sync.SendToAll(Kino.Sync.CreatePacket(tractorPacket,bytes));
            }catch{}
        }
        // A car advertises its own world position. The owner still verifies the UFO,
        // line of sight, consent and local body before applying any movement.
        public bool TryTractor(ulong who,out UfoState state,out Vector3 position,out bool isUfo){
            state=null;position=Vector3.zero;isUfo=false;
            if(!TractorReady||!tractorPeers.TryGetValue(who,out var e)||Time.unscaledTime-e.Last>.85f||!peers.TryGetValue(who,out var p))return false;
            state=e.State;if(state==null)return false;
            if((state.Flags&UfoState.NativeCar)!=0){
                position=new Vector3(state.X,state.Y,state.Z);return true;
            }
            if(!p.TractorAircraft(out var body,out isUfo))return false;
            position=body.position;return true;
        }
        public void TractorIds(List<ulong> result){result.Clear();if(TractorReady)foreach(var k in tractorPeers.Keys)result.Add(k);}
        public Vector3 PeerAnchor(ulong who,Vector3 fallback)=>peers.TryGetValue(who,out var p)?p.Expected:fallback;
        public Vector3 PeerVelocity(ulong who)=>peers.TryGetValue(who,out var p)?p.Velocity:Vector3.zero;
        public bool HasAircraft(int nativeId){
            if(nativeId<0)return false;
            foreach(var p in peers.Values)if(p.Mirrors(nativeId))return true;
            return false;
        }
        public bool SyncedDriver(int nativeId,Rigidbody body){
            if(!body||nativeId<0||nativeId==int.MaxValue||tractorPeers.Count==0||!TractorReady||HiddenMirror(body))return false;
            // Only the existing, room-scoped FlightX ground-car announcement
            // qualifies. Unknown, stale, flying and carried peers are non-solid.
            foreach(var pair in tractorPeers){
                var state=pair.Value.State;
                if(state==null||state.NativeId!=nativeId||(state.Flags&(UfoState.NativeCar|UfoState.Captured))!=UfoState.NativeCar||
                    !peers.TryGetValue(pair.Key,out var driver)||driver.Link!=null)continue;
                float gap=Vector3.Distance(body.worldCenterOfMass,new Vector3(state.X,state.Y,state.Z));
                if(SyncRules.DriverContact(nativeId,state.NativeId,Time.unscaledTime-pair.Value.Last,gap,body.linearVelocity.magnitude))return true;
            }
            return false;
        }
        public bool HiddenMirror(Rigidbody body){
            if(!body)return false;
            foreach(var p in peers.Values)if(p.Hides(body))return true;
            return false;
        }
        public void FlyPast(Camera cam){foreach(var p in peers.Values)p.FlyPast(cam);}
        public void RefreshHiddenCars(Component watching){
            foreach(var p in peers.Values){p.HideAgain();p.AlignSpectator(watching);}
        }
        public bool TryPeerUfo(ulong who,out Rigidbody body){
            body=null;return peers.TryGetValue(who,out var p)&&p.TractorAircraft(out body,out bool isUfo)&&isUfo;
        }
        public bool SendCombat(byte kind,ulong target,Vector3 origin,Vector3 direction){
            if(!Active||!combatRegistered||kind!=CombatEvent.Bomb&&!CombatReady)return false;
            try{
                var p=new CombatEvent{Kind=kind,Channel=channel,Sender=id,Target=target,Sequence=++combatSequence};
                p.V[0]=origin.x;p.V[1]=origin.y;p.V[2]=origin.z;
                var d=kind==CombatEvent.Bomb?direction:direction.normalized;p.V[3]=d.x;p.V[4]=d.y;p.V[5]=d.z;
                var data=p.Encode();if(!CombatEvent.TryDecode(data,out _))return false;
                bool sentOk=Kino.Sync.SendToAll(Kino.Sync.CreatePacket(combatPacket,data));
                if(sentOk&&kind==CombatEvent.Bomb){repeatBomb=data;bombRetry=Time.unscaledTime+.083f;}
                if(sentOk&&CombatEvent.Guided(kind)){
                    repeatMissile=data;repeatAt=Time.unscaledTime+.095f;repeatUntil=Time.unscaledTime+.26f;
                }
                return sentOk;
            }catch(Exception e){transport="Combat send: "+CarXBinding.Root(e);return false;}
        }
        public struct TargetInfo {
            public ulong Id;
            public Vector3 Position,Velocity;
            public Rigidbody Body;
            public bool Flaring,Eligible,Cosmetic,Disc;
            public string Name=>Cosmetic?"CAR (COSMETIC)":"PILOT "+(Id&0xffff).ToString("X4");
        }
        public bool TryTarget(ulong who,out TargetInfo result){
            result=new TargetInfo();if(!CombatReady||!peers.TryGetValue(who,out Peer p)||!p.CanFight)return false;
            result=p.Info(who);return true;
        }
        public void AddTargets(List<TargetInfo> results){
            if(!CombatReady)return;
            foreach(var p in peers)if(p.Value.CanFight)results.Add(p.Value.Info(p.Key));
        }
        void DrainCombat(){
            for(int i=0;i<48;i++){
                byte[] data;lock(inboxLock){if(combatInbox.Count==0)break;data=combatInbox.Dequeue();}
                if(!Active||!CombatEvent.TryDecode(data,out var e)||e.Kind!=CombatEvent.Bomb&&!CombatReady||e.Channel!=channel||e.Sender==id||
                    !peers.TryGetValue(e.Sender,out var peer)||!peer.AcceptCombat(e))continue;
                // Spectators can see launches even if the target has not streamed
                // in yet. Only locally resolved hits against synced aircraft count.
                try{OnCombat?.Invoke(e);}catch(Exception ex){transport="Combat event: "+CarXBinding.Root(ex);}
            }
        }
        void Clear(){
            repeatBomb=null;repeatMissile=null;accepting=false;foreach(var p in peers.Values)p.Dispose();peers.Clear();
            lock(inboxLock){inbox.Clear();combatInbox.Clear();tractorInbox.Clear();}tractorPeers.Clear();
            nextTractorSend=nextSend=0;fastTractor=fastFlight=false;
            localCaptor=localPassenger=0;localCargo=Vector3.zero;
            Scope=null;channel=0;sent=received=0;transport="No packets yet";
        }
        void PollRoom(){
            if(!Enabled){Clear();Status="Aircraft sync off";return;}

            RoomScope current=RoomScope.Discover();
            if(!current.Valid||!current.Online){
                if(Scope!=null&&Scope.SameContext&&Provider){Status="Aircraft sync retained during room UI";return;}
                Clear();Status=current.Reason.Length>0?current.Reason:"Join online Freeride";return;
            }
            if(string.IsNullOrEmpty(current.RoomIdentity)){Clear();Status="Room identity unavailable — local flight only";return;}
            if(!Provider){Clear();Status="KSL synchronization provider unavailable";return;}
            Register();if(!registered){Clear();return;}
            ulong key=FlightPacket.ChannelFor(current.RoomIdentity,Code);
            if(Scope==null||Scope.RoomIdentity!=current.RoomIdentity||key!=channel){Clear();Scope=current;channel=key;}
            accepting=true;Status="Aircraft sync ready";
        }
        public void Tick(FlightSession flight)
        {
            if(disposed)return;
            if(Time.unscaledTime>=nextCheck){nextCheck=Time.unscaledTime+.65f;try{PollRoom();}catch(Exception e){Clear();Status="Sync check: "+CarXBinding.Root(e);}}
            if(!Active){if(Scope!=null)Clear();return;}
            for(int i=0;i<48;i++){
                byte[] data;
                lock(inboxLock){if(inbox.Count==0)break;data=inbox.Dequeue();}
                FlightPacket p;
                if(!FlightPacket.TryDecode(data,out p)||p.Channel!=channel||p.Sender==id)continue;
                received++;
                if(!peers.TryGetValue(p.Sender,out Peer peer)){
                    if(peers.Count>=24)continue;
                    peer=new Peer(assets);peers.Add(p.Sender,peer);
                }
                try{peer.Accept(p);}catch(Exception ex){peer.Dispose();Status="Remote aircraft: "+CarXBinding.Root(ex);}
            }
            DrainCombat();DrainTractor();
            if(repeatBomb!=null&&Time.unscaledTime>=bombRetry){
                if(flight!=null&&!flight.Crashed&&Time.unscaledTime-bombRetry<.16f)
                    try{Kino.Sync.SendToAll(Kino.Sync.CreatePacket(combatPacket,repeatBomb));}catch{}
                repeatBomb=null;
            }
            if(repeatMissile!=null){
                if(!CombatReady||flight==null||flight.Crashed||Time.unscaledTime>repeatUntil)repeatMissile=null;
                else if(Time.unscaledTime>=repeatAt){
                    repeatAt=Time.unscaledTime+.095f;
                    try{Kino.Sync.SendToAll(Kino.Sync.CreatePacket(combatPacket,repeatMissile));}catch{}
                }
            }
            expired.Clear();
            foreach(var pair in peers)if(Time.unscaledTime-pair.Value.Last>3.5f)expired.Add(pair.Key);
            foreach(ulong key in expired){peers[key].Dispose();peers.Remove(key);}
            bool airborne=flight!=null&&flight.Online;
            bool fast=airborne&&(flight.Profile.Ufo||flight.BeingCarried||flight.Speed>180);
            if(TractorRules.SendDue(Time.unscaledTime,fast,airborne?1f/12f:.5f,ref fastFlight,ref nextSend))
                Send(airborne?flight:null);
            bool flying=flight!=null&&flight.Online&&!flight.Crashed&&Scope.CollisionsAllowed;
            bool refresh=Time.unscaledTime>=nextIgnore;
            if(refresh)nextIgnore=Time.unscaledTime+.7f;
            UnityEngine.Object[] carScan=null;
            foreach(var pair in peers){
                bool linked=localCaptor==pair.Key||localPassenger==pair.Key&&tractorPeers.TryGetValue(pair.Key,out var occupant)&&occupant.State.Captor==id;
                pair.Value.Tick(flying&&!linked,refresh,ref carScan);
                bool beam=tractorPeers.TryGetValue(pair.Key,out var t)&&Time.unscaledTime-t.Last<.85f&&(t.State.Flags&UfoState.Beam)!=0;
                bool carrying=beam&&t.State.Target!=0&&
                    (t.State.Target==id?localCaptor==pair.Key:
                    tractorPeers.TryGetValue(t.State.Target,out var passenger)&&passenger.State.Captor==pair.Key);
                Vector3? aim=null;
                if(carrying){
                    if(t.State.Target==id)aim=flight!=null&&flight.FlightBody?flight.FlightBody.worldCenterOfMass:localCargo;
                    else if(TryTractor(t.State.Target,out _,out var pos,out _))aim=pos;
                }
                pair.Value.SetBeam(beam,carrying,aim);
            }
        }
        void Send(FlightSession f){
            if(!Active)return;
            try{
                var p=new FlightPacket{Channel=channel,Sender=id,Sequence=++sequence};
                if(f!=null&&f.FlightBody){
                    var b=f.FlightBody;var pos=b.position;var q=b.rotation;var vel=b.velocity;
                    p.AircraftId=(ushort)f.AircraftId;p.Damage=(byte)f.Damage;p.Lights=(byte)f.Lights;p.Warp=f.Warp;
                    p.Flags=(byte)(FlightPacket.Flying|(f.Burner?FlightPacket.Burner:0)|(f.Crashed?FlightPacket.Crashed:0)|(CombatReady&&!f.Crashed?FlightPacket.Combat:0)|(CombatReady&&(f.Profile.Countermeasures||f.Profile.Ufo)&&LocalFlaring&&!f.Crashed?FlightPacket.Flaring:0)|(LocalVapor?FlightPacket.Vapor:0));
                    if(f.NativeMirrorActive){p.Flags|=FlightPacket.NativeMirror;p.NativeId=f.NativeId<0?int.MaxValue:f.NativeId;}
                    p.V[0]=pos.x;p.V[1]=pos.y;p.V[2]=pos.z;p.V[3]=q.x;p.V[4]=q.y;p.V[5]=q.z;p.V[6]=q.w;
                    p.V[7]=vel.x;p.V[8]=vel.y;p.V[9]=vel.z;p.V[10]=f.Engine.Rpm;p.V[11]=f.GearProgress;
                    p.V[12]=f.PitchCommand;p.V[13]=f.RollCommand;p.V[14]=f.YawCommand;p.V[15]=f.Health;p.V[16]=f.Speed;p.V[17]=f.Lever;p.V[18]=(int)f.Engine.Mode;p.V[19]=f.Airbrake?1:0;
                }
                if(Kino.Sync.SendToAll(Kino.Sync.CreatePacket(packet,p.Encode()))){sent++;transport="Send accepted";}else transport="Send failed";
            }catch(Exception e){transport="Sync send: "+CarXBinding.Root(e);}
        }
        public void LeaveFlight(){repeatBomb=null;repeatMissile=null;LocalFlaring=false;LocalVapor=false;if(Active)Send(null);nextSend=0;foreach(var p in peers.Values)p.DisableCollisions();}
        readonly PeerContacts contacts=new PeerContacts();
        public void FixedStep(float dt,FlightSession flight){
            if(!Active)return;
            bool check=Scope.CollisionsAllowed&&!RoomScope.Paused&&localCaptor==0;
            var local=check?contacts.Local(flight):null;
            foreach(var pair in peers){
                var p=pair.Value;
                bool passenger=localPassenger==pair.Key&&tractorPeers.TryGetValue(pair.Key,out var rider)&&rider.State.Captor==id;
                if(local&&!passenger&&p.Solid)contacts.Sweep(local,flight,p.Link.Body,p.Velocity,dt);
                if(local&&!passenger&&p.FinalContact(out var approach,out var start,out var duration))
                    contacts.Sweep(local,flight,p.Link.Body,approach,duration,start);
                p.Move(dt);
            }
        }
        public void Dispose(){if(disposed)return;LeaveFlight();disposed=true;Clear();}
        sealed class Peer : IDisposable
        {
            readonly AircraftAsset assets;
            public CarXBinding Link;
            OriginalGearAsset gear;
            FlightPresentation fx;
            FlightPacket packet;
            uint seq;bool seen,colliding;
            readonly CombatHistory history=new CombatHistory();
            CombatFx crashFx;bool wasCrashed;
            float lastBomb=-100,lastGun=-100,lastRocket=-100,lastMissile=-100,lastFlare=-100,flareUntil;
            readonly Dictionary<Renderer,bool> nativeHidden=new Dictionary<Renderer,bool>();
            Rigidbody nativeMatch;int matchCount;float nextMatch,matchUntil;
            public void FlyPast(Camera cam){if(packet!=null&&Time.unscaledTime-Last<.6f)fx?.FlyPast(cam,packet.V[16]);}
            public Vector3 Expected=>target+velocity*Mathf.Clamp(Time.unscaledTime-Last,0,.15f);
            public Vector3 Velocity=>velocity;
            public bool Hides(Rigidbody body)=>nativeMatch==body&&nativeHidden.Count>0;
            public bool Mirrors(int nativeId)=>Link!=null&&Link.Body&&packet!=null&&
                (packet.Flags&FlightPacket.NativeMirror)!=0&&packet.NativeId==nativeId&&Time.unscaledTime-Last<.7f;
            Transform spectatorVisual;
            public void AlignSpectator(Component watching){
                if(Link==null||!Link.Body||packet==null)return;
                bool matched=watching&&watching==Link.PilotSource&&nativeMatch&&nativeHidden.Count>0&&Time.unscaledTime<matchUntil;
                if(!matched||!SyncRules.SpectatorAnchor(matched,wasCrashed,Time.unscaledTime-Last,
                    Vector3.Distance(nativeMatch.transform.position,Expected),velocity.magnitude)){
                    if(spectatorVisual){spectatorVisual.localPosition=Vector3.zero;spectatorVisual.localRotation=Quaternion.identity;}
                    return;
                }
                // CarX follows its own network transform. Offset the visible model only,
                // leaving the physics proxies and network trajectory on their own clock.
                var root=Link.Body.transform;
                if(!spectatorVisual){
                    spectatorVisual=new GameObject("FlightX spectator visuals").transform;
                    spectatorVisual.SetParent(root,false);
                    for(int i=root.childCount-1;i>=0;i--){
                        var part=root.GetChild(i);
                        if(part!=spectatorVisual&&!part.GetComponentInChildren<Collider>(true)&&!part.GetComponentInChildren<Rigidbody>(true))
                            part.SetParent(spectatorVisual,false);
                    }
                }
                spectatorVisual.position=nativeMatch.transform.position;
            }
            public void HideAgain(){
                foreach(var item in nativeHidden)if(item.Key)item.Key.forceRenderingOff=true;
            }
            readonly List<Renderer> renderers=new List<Renderer>();
            void HideRoot(Component root){
                if(!root)return;
                root.GetComponentsInChildren<Renderer>(true,renderers);
                foreach(var r in renderers){
                    if(!r||r.transform.IsChildOf(Link.Body.transform))continue;
                    if(!nativeHidden.ContainsKey(r))nativeHidden.Add(r,r.forceRenderingOff);
                    r.forceRenderingOff=true;
                }
                renderers.Clear();
            }
            void RestoreNativeVisual(){
                foreach(var item in nativeHidden)if(item.Key)item.Key.forceRenderingOff=item.Value;
                if(Link!=null)Link.PilotSource=null;
                nativeHidden.Clear();nativeMatch=null;matchCount=0;matchUntil=0;
            }
            void MatchNativeVisual(ref UnityEngine.Object[] carScan){
                if(packet==null||(packet.Flags&FlightPacket.NativeMirror)==0||Time.unscaledTime-Last>.7f){RestoreNativeVisual();return;}
                if(Time.unscaledTime<nextMatch){HideAgain();return;}
                nextMatch=Time.unscaledTime+(nativeHidden.Count==0?.055f:.12f);
                var type=RoomScope.GameType("RaceCar");if(type==null)return;
                Rigidbody match=null;Component matchedCar=null;
                float best=float.MaxValue,second=float.MaxValue;bool exact=false;
                // All peers due for a mirror check share one scan of this frame.
                if(carScan==null)carScan=UnityEngine.Object.FindObjectsByType(type,FindObjectsSortMode.None);
                foreach(var o in carScan){
                    if(!(o is Component car)||RoomScope.Flag(car,"isLocalPlayer"))continue;
                    var player=RoomScope.Get(car,"networkPlayer");
                    if(player==null&&!RoomScope.Flag(car,"isNetworkCar"))continue;
                    if(RoomScope.Flag(player,"IsLocal")||RoomScope.Flag(car,"isGhost"))continue;
                    int carId=RoomScope.NetworkId(car);
                    bool same=packet.NativeId!=int.MaxValue&&packet.NativeId==carId;
                    var b=RoomScope.Get(car,"getRigidbody") as Rigidbody??car.GetComponentInParent<Rigidbody>();
                    if(!b)continue;
                    // The KSL packet is not identity-authenticated. Require the
                    // native car's independently replicated pose to agree with it.
                    // Only local renderers are hidden, never game state/colliders.
                    var offset=b.position-Expected;
                    // Compare to the swept track to allow different interpolation delays.
                    float lag=Mathf.Clamp(Vector3.Dot(offset,velocity)/Mathf.Max(1f,velocity.sqrMagnitude),-.46f,.42f);
                    float residual=(offset-lag*velocity).magnitude;
                    float angle=Quaternion.Angle(b.rotation,rotation);
                    // An identifier may not exist on the locally owned RaceCar. Require a
                    // unique, tightly aligned mirror for several scans in that case.
                    if(!SyncRules.Pose(same,residual,angle))continue;
                    float score=residual+.012f*angle+(same?0:20);
                    if(score>=best){second=Mathf.Min(second,score);continue;}
                    second=best;best=score;match=b;matchedCar=car;exact=same;
                }
                if(!match||second-best<.85f){
                    if(nativeMatch&&Time.unscaledTime<matchUntil&&Vector3.Distance(nativeMatch.position,Expected)<16+velocity.magnitude*.56f)HideAgain();
                    else RestoreNativeVisual();
                    return;
                }
                if(match!=nativeMatch){RestoreNativeVisual();nativeMatch=match;}
                if(++matchCount<(exact?1:3))return;
                matchUntil=Time.unscaledTime+(exact?.65f:.32f);
                Link.PilotSource=matchedCar;
                var model=RoomScope.Get(matchedCar,"carModel");
                var visual=model as Component??(model as GameObject)?.transform;
                // Discard destroyed parts after a model or livery change.
                foreach(var pair in nativeHidden)if(!pair.Key)renderers.Add(pair.Key);
                foreach(var dead in renderers)nativeHidden.Remove(dead);
                renderers.Clear();
                HideRoot(matchedCar);
                if(!match.transform.IsChildOf(matchedCar.transform))HideRoot(match);
                if(visual&&!visual.transform.IsChildOf(matchedCar.transform)&&!visual.transform.IsChildOf(match.transform))HideRoot(visual);
            }
            public float Last{get;private set;}
            Vector3 target,velocity;
            Quaternion rotation;
            public Peer(AircraftAsset a){assets=a;}
            public bool TractorAircraft(out Rigidbody body,out bool ufo){
                body=null;ufo=false;if(Link==null||!Link.Body||packet==null||Time.unscaledTime-Last>.9f||(packet.Flags&FlightPacket.Crashed)!=0)return false;
                body=Link.Body;ufo=Link.Profile.Ufo;return true;
            }
            public void SetBeam(bool active,bool carrying,Vector3? passenger){if(Link!=null&&Link.Body&&Link.Profile.Ufo)UfoBeamFx.Set(Link.Body,active,TractorRules.Range,carrying,passenger);}
            Vector3 lastApproach,finalStart;
            float lastInterval,finalTime;
            public bool FinalContact(out Vector3 approach,out Vector3 start,out float duration){
                approach=lastApproach;start=finalStart;duration=lastInterval;lastInterval=0;
                return duration>0&&Link?.Body&&Time.unscaledTime-finalTime<.16f;
            }
            public bool Solid=>Link?.Body&&packet!=null&&Time.unscaledTime-Last<.4f&&(packet.Flags&FlightPacket.Crashed)==0;
            public bool CanFight=>Link?.Body&&packet!=null&&Time.unscaledTime-Last<.9f&&(packet.Flags&FlightPacket.Combat)!=0&&(packet.Flags&FlightPacket.Crashed)==0;
            public TargetInfo Info(ulong who)=>new TargetInfo{Id=who,Body=Link.Body,Position=Link.Body.position,Velocity=velocity,Eligible=CanFight,Disc=Link.Profile.Ufo,Flaring=(packet.Flags&FlightPacket.Flaring)!=0||Time.unscaledTime<flareUntil};
            public bool AcceptCombat(CombatEvent e){
                if(!history.Fresh(e.Kind,e.Sequence)||Link==null||!Link.Body)return false;
                if(e.Kind==CombatEvent.Bomb){
                    if(!Link.Profile.Bomber||Time.unscaledTime-Last>.85f||(packet.Flags&FlightPacket.Crashed)!=0)return false;
                    if((new Vector3(e.V[3],e.V[4],e.V[5])-velocity).sqrMagnitude>35*35)return false;
                }else if(!CanFight||!ArcadeRules.ValidWeapon(e.Kind,Link.Profile))return false;
                float now=Time.unscaledTime;
                var origin=new Vector3(e.V[0],e.V[1],e.V[2]);
                var offset=origin-target;
                float delay=Mathf.Clamp(Vector3.Dot(offset,velocity)/Mathf.Max(1,velocity.sqrMagnitude),-.30f,.25f);
                if((offset-velocity*delay).magnitude>45f)return false;
                if(e.Kind==CombatEvent.Bomb){if(now-lastBomb<.085f)return false;lastBomb=now;}
                else if(e.Kind==CombatEvent.Gun){if(now-lastGun<.036f)return false;lastGun=now;}
                else if(e.Kind==CombatEvent.Rocket){if(now-lastRocket<.09f)return false;lastRocket=now;}
                else if(CombatEvent.Guided(e.Kind)){if(now-lastMissile<.75f)return false;lastMissile=now;}
                else if(e.Kind==CombatEvent.Flare){if(now-lastFlare<.09f)return false;lastFlare=now;flareUntil=now+(Link.Profile.Ufo?ArcadeCombat.ShieldDuration:ArcadeRules.FlareSeconds);}
                history.Commit(e.Kind,e.Sequence);return true;
            }
            public void Accept(FlightPacket p){
                if(seen&&!FlightPacket.Newer(p.Sequence,seq))return;
                // A crash can stop the sender before the interpolated body catches up.
                // Check its last short, continuous approach once against local geometry.
                if(Solid&&p.AircraftId==packet.AircraftId&&(p.Flags&(FlightPacket.Crashed|FlightPacket.Flying))==(FlightPacket.Crashed|FlightPacket.Flying)){
                    var delta=new Vector3(p.V[0],p.V[1],p.V[2])-target;
                    float duration=Vector3.Dot(delta,velocity)/Mathf.Max(1,velocity.sqrMagnitude);
                    if(duration>0&&duration<=.16f&&(delta-duration*velocity).magnitude<1.5f){
                        lastApproach=velocity;finalStart=target;lastInterval=duration;finalTime=Time.unscaledTime;
                    }
                }else if((p.Flags&FlightPacket.Crashed)==0)lastInterval=0;
                Last=Time.unscaledTime;seen=true;seq=p.Sequence;packet=p;
                if((p.Flags&FlightPacket.Flying)==0){RemoveModel();return;}
                target=new Vector3(p.V[0],p.V[1],p.V[2]);rotation=new Quaternion(p.V[3],p.V[4],p.V[5],p.V[6]).normalized;
                velocity=new Vector3(p.V[7],p.V[8],p.V[9]);
                if(Link!=null&&Link.AircraftId!=p.AircraftId)RemoveModel();
                if(Link==null){
                    Link=assets.Create(target,rotation,true,p.AircraftId);
                    gear=new OriginalGearAsset();gear.Build(Link);gear.Update(p.V[11]);
                    fx=new FlightPresentation(Link);fx.StartRemote();
                }
            }
            public void DisableCollisions(){if(Link?.Body){Link.Body.detectCollisions=false;colliding=false;}}
            public void Tick(bool localFlying,bool refresh,ref UnityEngine.Object[] carScan){
                if(Link==null||!Link.Body||packet==null){RestoreNativeVisual();return;}
                MatchNativeVisual(ref carScan);
                bool crashed=(packet.Flags&FlightPacket.Crashed)!=0;
                if(crashed!=wasCrashed){
                    wasCrashed=crashed;fx.ShowAircraft(!crashed);
                    if(crashed)try{if(crashFx==null)crashFx=new CombatFx();crashFx.Crash(Link.Body.position);}catch{}
                }
                bool desired=localFlying&&!crashed&&Time.unscaledTime-Last<.7f;
                if(desired!=colliding){Link.Body.detectCollisions=desired;colliding=desired;refresh=true;}
                if(colliding&&refresh)Link.IgnoreNativeCars();
                try{fx.Systems(packet.Damage,packet.Lights,packet.Warp);gear.Update(packet.V[11]);fx.UpdateRemote(packet.V[10],packet.V[16],(packet.Flags&FlightPacket.Burner)!=0,packet.V[12],packet.V[13],packet.V[14],(packet.Flags&FlightPacket.Vapor)!=0,packet.V[11],packet.V[17],(int)packet.V[18],packet.V[19]>0.5f,packet.Warp);}catch{}
            }
            public void Move(float dt){
                if(Link==null||!Link.Body||packet==null)return;
                var b=Link.Body;
                Vector3 expected=Expected;
                float t=1-Mathf.Exp(-(packet.Warp?36f:14f)*dt);
                if(Vector3.Distance(b.position,expected)>Mathf.Max(32f,velocity.magnitude*.22f)){
                    // Reset/teleport snaps without a high-energy swept collider.
                    DisableCollisions();fx?.ResetVapor();b.position=expected;b.rotation=rotation;
                }else{
                    // Smooth packet error without introducing a speed-dependent trailing distance.
                    var predicted=b.position+(Time.unscaledTime-Last<.15f?velocity*dt:Vector3.zero);
                    b.MovePosition(Vector3.Lerp(predicted,expected,t));b.MoveRotation(Quaternion.Slerp(b.rotation,rotation,t));
                }
            }
            void RemoveModel(){spectatorVisual=null;lastInterval=0;RestoreNativeVisual();crashFx?.Dispose();crashFx=null;wasCrashed=false;if(Link==null)return;try{fx?.Restore();}catch{}try{gear?.Restore();}catch{}Link.DestroyAircraft();Link=null;gear=null;fx=null;colliding=false;}
            public void Dispose(){RemoveModel();}
        }
    }
}
