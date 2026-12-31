using System;
using System.Collections.Generic;
using UnityEngine;
using UObject=UnityEngine.Object;
namespace DriftFlight.CarX {
    internal sealed class CombatFx:IDisposable {
        Mesh orb,body,streak;
        Material casing,hot,smoke,trail,cloud,amber,dust;
        Mesh wave;
        const int MaxParticles=360;
        readonly List<UObject> resources=new List<UObject>();
        readonly List<GameObject> active=new List<GameObject>();
        readonly FmodJetAudio audio=new FmodJetAudio();
        bool audioFailed;
        public bool EffectsReady{get;private set;}
        public void Init(){
            if(EffectsReady)return;
            orb=ShapedFx.Disk();resources.Add(orb);streak=ShapedFx.Axial(new[]{-.85f,-.36f,0f,.2f},new[]{0f,.035f,.045f,0f},12);resources.Add(streak);
            // Small smooth fictional projectile casing; no game collider.
            body=new Mesh();resources.Add(body);
            var v=new List<Vector3>();var tris=new List<int>();const int n=12;
            for(int i=0;i<n;i++){float a=i*2*Mathf.PI/n;v.Add(new Vector3(Mathf.Cos(a)*.09f,Mathf.Sin(a)*.09f,-.44f));v.Add(new Vector3(Mathf.Cos(a)*.09f,Mathf.Sin(a)*.09f,.38f));}
            v.Add(new Vector3(0,0,.6f));v.Add(new Vector3(0,0,-.5f));
            for(int i=0;i<n;i++){int a=i*2,b=((i+1)%n)*2;tris.AddRange(new[]{a,b,a+1,b,b+1,a+1,a+1,b+1,n*2,b,a,n*2+1});}
            body.SetVertices(v);body.SetTriangles(tris,0);body.RecalculateNormals();body.RecalculateBounds();
            casing=Make(new Color(.52f,.54f,.55f,1),false,null);
            hot=Make(Color.white,true,"fire");smoke=Make(Color.white,true,"smoke");
            
            trail=Make(new Color(.63f,.65f,.67f,.45f),true,"smoke");
            cloud=Make(Color.white,true,"cloud");
            amber=Make(new Color(2.5f,1.5f,.55f,.98f),true,null);
            dust=Make(Color.white,true,"smoke");
            wave=ShapedFx.Axial(new[]{-.02f,0,.036f,.07f},new[]{.75f,.94f,1f,1.02f},64,.028f);resources.Add(wave);
            EffectsReady=true;
        }
        Material Make(Color c,bool transparent,string tex){
            var m=VaporFx.GlowMaterial(c,transparent);if(!m)return null;resources.Add(m);
            if(tex!=null){var t=EffectTextures.Create(tex);resources.Add(t);ShapedFx.BindGradient(m,t);}return m;
        }
        GameObject MeshObject(string name,Material m,Mesh mesh,Vector3 p,Vector3 scale){
            var o=new GameObject(name);o.transform.position=p;o.transform.localScale=scale;
            if(m){o.AddComponent<MeshFilter>().sharedMesh=mesh;o.AddComponent<MeshRenderer>().sharedMaterial=m;}return o;
        }
        GameObject Sprite(string name,Vector3 p,Material m,float from,float to,float time,Color tint,Vector3 velocity){
            if(active.Count>=MaxParticles)return null;
            var o=MeshObject(name,m,orb,p,Vector3.one*from);var fx=o.AddComponent<EffectSprite>();fx.StartSize=from;fx.EndSize=to;fx.Duration=time;fx.Tint=tint;fx.Velocity=velocity;
            active.Add(o);return o;
        }
        public GameObject Projectile(byte kind,Vector3 pos,Vector3 direction){
            if(CombatEvent.Explosive(kind))kind=CombatEvent.Missile;
            Init();var o=new GameObject("DriftFlight_Projectile");o.transform.position=pos;
            if(direction.sqrMagnitude>.01f)o.transform.rotation=Quaternion.LookRotation(direction);
            if(kind==CombatEvent.Missile){
                var shape=MeshObject("Casing",casing,body,pos,Vector3.one);shape.transform.SetParent(o.transform,false);shape.transform.localPosition=Vector3.zero;
            }
            if(kind==CombatEvent.Flare){
                // Actual tapered incandescent mesh. Its glow and short-lived trail
                // share the same world position, independent of the camera.
                var ember=MeshObject("Flare ember",amber,streak,pos,new Vector3(1.35f,1.35f,1.65f));
                ember.transform.SetParent(o.transform,false);ember.transform.localPosition=Vector3.zero;
                var trailFx=o.AddComponent<FlareWake>();
                trailFx.Side=Vector3.Dot(direction,Vector3.right)>=0?1:-1;
                return o;
            }
            var core=MeshObject("Hot core",kind==CombatEvent.Gun?amber:hot,kind==CombatEvent.Gun?streak:orb,pos,Vector3.one*(kind==CombatEvent.Missile?.29f:kind==CombatEvent.Gun?1f:.18f));
            core.transform.SetParent(o.transform,false);core.transform.localPosition=kind==CombatEvent.Missile?Vector3.back*.5f:Vector3.zero;
            var sprite=core.AddComponent<EffectSprite>();sprite.AutoDestroy=false;sprite.Billboard=kind!=CombatEvent.Gun;sprite.Tint=kind==CombatEvent.Gun?new Color(1,.93f,.72f,1):Color.white;
            if(kind==CombatEvent.Gun){
                active.RemoveAll(a=>!a);
                core.transform.localScale=new Vector3(.72f,.72f,3.6f);
                sprite.Tint=new Color(3f,1.65f,.47f,.95f);
                Sprite("Muzzle bloom",pos,hot,.92f,1.76f,.086f,new Color(3.1f,2.2f,1.05f,.95f),direction*4);
                Sprite("Muzzle gases",pos,smoke,.17f,1.3f,.33f,new Color(.78f,.76f,.68f,.54f),direction*3+Vector3.up*.8f);
            }
            if(kind==CombatEvent.Missile||kind==CombatEvent.Flare){
                var smokeTrail=o.AddComponent<ShapedProjectileTrail>();smokeTrail.Mesh=orb;smokeTrail.Material=trail;smokeTrail.Flare=kind==CombatEvent.Flare;
            }
            return o;
        }
        public GameObject BombProjectile(Vector3 pos,Vector3 direction){
            Init();var o=MeshObject("FlightX game bomb",casing,body,pos,new Vector3(2.0f,2.0f,1.30f));o.transform.rotation=Quaternion.LookRotation(direction);return o;
        }
        public GameObject Burst(Vector3 pos,bool large){
            Init();active.RemoveAll(o=>!o);
            var o=new GameObject("DriftFlight_Impact");o.transform.position=pos;
            if(active.Count<160){
                Sprite("Flash",pos,hot,large?1.2f:.10f,large?2.4f:.30f,large?.18f:.10f,new Color(1,.92f,.68f),Vector3.zero);
                if(large)for(int i=0;i<9;i++)Sprite("Fireball",pos+UnityEngine.Random.insideUnitSphere*.7f,hot,.45f,1.4f,.45f,new Color(1,.41f,.08f),UnityEngine.Random.insideUnitSphere*4);
                if(large)for(int i=0;i<7;i++)Sprite("Impact smoke",pos+UnityEngine.Random.insideUnitSphere*.7f,smoke,.65f,3.6f,1.8f,new Color(.42f,.38f,.33f,1),UnityEngine.Random.insideUnitSphere*2+Vector3.up*1.5f);
            }
            for(int j=0;j<(large?8:4);j++){
                Vector3 scatter=UnityEngine.Random.onUnitSphere;scatter.y=Mathf.Abs(scatter.y);
                Sprite("Hot fragments",pos,hot,large?.42f:.20f,.04f,.32f,new Color(3f,1.8f,.55f),scatter*(large?18f:9f));
            }
            if(large)for(int j=0;j<5;j++){
                Vector3 rise=UnityEngine.Random.insideUnitSphere*3+Vector3.up*3;
                Sprite("Rolling flame",pos+rise*.2f,cloud,1.6f,4.8f,.91f,new Color(2.4f,.97f,.42f,.96f),rise);
            }else Sprite("Strike dust",pos,smoke,.2f,1.55f,.6f,new Color(.87f,.72f,.52f),Vector3.up*1.6f);
            PlayNamed(large?"impact":"gun",pos,large?.70f:.12f);return o;
        }
        public void BombBlast(Vector3 pos,Vector3 normal){
            Init();active.RemoveAll(o=>!o);
            PlayNamed("impact",pos,1f);
            // Keep a flash, wave and smoke for later hits in a 12-bomb sequence.
            if(active.Count>MaxParticles-6)return;
            var waveObject=MeshObject("Expanding dust front",dust,wave,pos+normal*.35f,Vector3.one);
            waveObject.transform.rotation=Quaternion.FromToRotation(Vector3.forward,normal);
            active.Add(waveObject);
            var effect=waveObject.AddComponent<EffectSprite>();
            effect.Billboard=false;effect.StartSize=1;effect.EndSize=56;effect.Duration=2.25f;
            effect.Tint=new Color(1.15f,.88f,.65f,.91f);effect.Expanding=true;
            Sprite("Blast light",pos+normal*3,hot,24,58,.44f,new Color(3.5f,2.4f,1.25f),normal*7);
            int lobes=active.Count<215?7:3;
            Sprite("Crown flame",pos+normal*3,cloud,8,32,1.85f,Color.white,Vector3.up*12);
            Sprite("Crown soot",pos+normal*4,smoke,9,41,6.7f,Color.white,Vector3.up*8);
            for(int i=0;i<lobes;i++){
                float angle=i*6.28318f/lobes+UnityEngine.Random.value*.23f;
                Vector3 outwards=waveObject.transform.rotation*new Vector3(Mathf.Cos(angle),Mathf.Sin(angle),0);
                Vector3 seed=pos+normal*(2+UnityEngine.Random.value*5)+outwards*UnityEngine.Random.Range(1f,8f);
                var roll=outwards*UnityEngine.Random.Range(2f,6f)+Vector3.up*UnityEngine.Random.Range(4f,11f);
                Sprite("Bomb flame",seed,cloud,9,26,1.6f+UnityEngine.Random.value*.65f,new Color(3.4f,1.35f,.48f,1),roll);
                Sprite("Rising soot",seed+normal*UnityEngine.Random.Range(1.5f,5f),smoke,7,UnityEngine.Random.Range(26f,37f),5.8f,Color.white,roll*UnityEngine.Random.Range(.73f,1.15f));
                Sprite("Ground surge",pos+outwards*4,smoke,4,19,2.4f,new Color(.9f,.78f,.63f,1),outwards*18+normal*1.2f);
            }
        }
        public void Crash(Vector3 pos){
            Init();active.RemoveAll(o=>!o);
            Sprite("Crash flash",pos,hot,2f,5f,.24f,new Color(1,.90f,.66f),Vector3.up*1.5f);
            for(int i=0;i<22;i++){var d=UnityEngine.Random.insideUnitSphere*3;Sprite("Crash fireball",pos+d,hot,1.1f,4.1f,.65f+UnityEngine.Random.value*.33f,new Color(1,.39f+UnityEngine.Random.value*.2f,.07f),d*2+Vector3.up);}

            for(int i=0;i<18;i++){
                var offset=UnityEngine.Random.insideUnitSphere*2.6f;
                Sprite("Crash smoke",pos+offset,smoke,1.5f,7.5f,3.6f,new Color(.27f,.25f,.23f,1),offset*1.4f+Vector3.up*2);
            }
            for(int i=0;i<16;i++)Sprite("Sparks",pos,hot,.13f,.035f,.7f,new Color(1,.83f,.30f,.95f),UnityEngine.Random.onUnitSphere*14f);
            PlayNamed("crash",pos,1f);
        }
        public void Play(byte kind,Vector3 pos,float volume){
            PlayNamed(kind==5?"lock":kind==4?"impact":kind==CombatEvent.Missile?"missile":kind==CombatEvent.Flare?"flare":"gun",pos,volume);
        }
        public void Lock(bool active){if(audioFailed)return;try{audio.SetLock(active);}catch{audioFailed=true;}}
        public void PlayNamed(string name,Vector3 pos,float volume){
            if(audioFailed||!FmodJetAudio.Enabled)return;
            try{var cam=Camera.main;float distance=cam?Vector3.Distance(cam.transform.position,pos):0;
                audio.Play(name,name=="warning"?volume:volume/(1+distance*distance/5500f),name=="gun"?UnityEngine.Random.Range(.94f,1.07f):1);
            }catch(Exception e){audioFailed=true;Debug.LogWarning("[DriftFlight] FMOD weapon audio: "+CarXBinding.Root(e));}
        }
        public void Clear(){Lock(false);foreach(var o in active)if(o){o.SetActive(false);UObject.Destroy(o);}active.Clear();}
        public void Dispose(){Clear();audio.Dispose();foreach(var o in resources)if(o)UObject.Destroy(o);resources.Clear();EffectsReady=false;}
    }
}
