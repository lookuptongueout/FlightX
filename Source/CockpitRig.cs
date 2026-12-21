using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UObject=UnityEngine.Object;
namespace DriftFlight.CarX {
    internal sealed class CockpitRig {
        readonly List<UObject> resources;
        Mesh cabin,stick,throttle,frame;
        Material metal,switchBase;
        static readonly Vector3 StickPivot=new Vector3(.304f,.244f,4.854f),ThrottlePivot=new Vector3(-.391f,.271f,4.887f);
        public CockpitRig(List<UObject> list){resources=list;}
        Mesh Read(BinaryReader r,string name,Vector3 p){
            int count=r.ReadInt32();if(count<3||count>65535||count%3!=0)throw new InvalidDataException("Cockpit geometry "+name);
            var mesh=new Mesh{name=name};resources.Add(mesh);
            var v=new Vector3[count];var n=new Vector3[count];var uv=new Vector2[count];var ix=new int[count];
            for(int i=0;i<count;i++){v[i]=new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle())-p;n[i]=new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());uv[i]=new Vector2(r.ReadSingle(),r.ReadSingle());ix[i]=i;}
            mesh.vertices=v;mesh.normals=n;mesh.uv=uv;mesh.triangles=ix;mesh.RecalculateBounds();mesh.RecalculateTangents();return mesh;
        }
        Material Mat(Material skin,Color c){
            var m=new Material(skin.shader);resources.Add(m);
            foreach(var k in new[]{"_BaseColor","_Color","_UnlitColor"})if(m.HasProperty(k))m.SetColor(k,c);
            if(m.HasProperty("_Smoothness"))m.SetFloat("_Smoothness",.45f);return m;
        }
        public void Load(Material skin){
            using(var stream=PackedAsset.Open(typeof(CockpitRig).Assembly,"DriftFlight.CockpitRig.bin"))
            using(var r=new BinaryReader(stream??throw new InvalidDataException("Cockpit control rig unavailable"))){
                if(new string(r.ReadChars(4))!="DFCB")throw new InvalidDataException("Cockpit rig format");
                cabin=Read(r,"Fixed cockpit",Vector3.zero);stick=Read(r,"Original sidestick",StickPivot);throttle=Read(r,"Original throttle",ThrottlePivot);frame=Read(r,"Original windshield frame",Vector3.zero);
                if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException("Cockpit rig trailing data");
            }
            metal=Mat(skin,new Color(.26f,.27f,.28f));switchBase=Mat(skin,new Color(.10f,.11f,.12f));
        }
        static Transform Child(Transform root,string name,Mesh mesh,Material mat,Vector3 p){
            var o=new GameObject(name);o.transform.SetParent(root,false);o.transform.localPosition=p;
            o.AddComponent<MeshFilter>().sharedMesh=mesh;o.AddComponent<MeshRenderer>().sharedMaterial=mat;return o.transform;
        }
        static Transform Primitive(Transform root,string name,PrimitiveType type,Vector3 p,Vector3 size,Material m){
            var o=GameObject.CreatePrimitive(type);o.name=name;
            var col=o.GetComponent<Collider>();if(col){col.enabled=false;UObject.Destroy(col);}
            o.transform.SetParent(root,false);o.transform.localPosition=p;o.transform.localScale=size;
            o.GetComponent<Renderer>().sharedMaterial=m;return o.transform;
        }
        public void Build(CarXBinding l,Material skin){
            var root=l.Body.transform;
            Child(root,"F-35 fixed cockpit",cabin,skin,Vector3.zero);
            l.CockpitFrame=Child(root,"F-35 windshield arch and overhead spine",frame,skin,Vector3.zero);
            var s=Child(root,"F-35 sidestick hinge",stick,skin,StickPivot);
            var t=Child(root,"F-35 throttle slider",throttle,skin,ThrottlePivot);
            var toggle=new GameObject("Engine switch hinge").transform;toggle.SetParent(root,false);
            toggle.localPosition=new Vector3(.382f,.288f,4.82f);
            Primitive(root,"Engine switch housing",PrimitiveType.Cube,new Vector3(.382f,.284f,4.82f),new Vector3(.035f,.012f,.035f),switchBase);
            Primitive(toggle,"Switch toggle lever",PrimitiveType.Capsule,new Vector3(0,.019f,0),new Vector3(.012f,.027f,.012f),metal);
            toggle.localRotation=Quaternion.Euler(-27,0,0);
            var pedalL=Primitive(root,"Left rudder pedal",PrimitiveType.Cube,new Vector3(-.135f,.14f,5.19f),new Vector3(.115f,.13f,.025f),switchBase);
            var pedalR=Primitive(root,"Right rudder pedal",PrimitiveType.Cube,new Vector3(.135f,.14f,5.19f),new Vector3(.115f,.13f,.025f),switchBase);
            pedalL.localRotation=pedalR.localRotation=Quaternion.Euler(18,0,0);
            l.Controls=new CockpitControls(s,t,toggle,ThrottlePivot,pedalL,pedalR);
        }
    }
    internal sealed class CockpitControls {
        public readonly Transform Stick,Throttle,Switch,PedalL,PedalR;
        public Vector3 LeftPedal=>PedalL.position+PedalL.up*.025f-PedalL.forward*.045f;
        public Vector3 RightPedal=>PedalR.position+PedalR.up*.025f-PedalR.forward*.045f;
        readonly Vector3 throttleHome;
        readonly Vector3 stickGrip=new Vector3(0,.088f,.034f), throttleGrip=new Vector3(0,.065f,0);
        EngineSpool.State lastMode=EngineSpool.State.Off;
        float actionTime=1,stickP,stickR,throttleValue,flip=-27,pedalValue;
        bool desiredOn;
        public float SwitchReach{get;private set;}
        public Vector3 RightGrip=>Stick.TransformPoint(stickGrip);
        public Vector3 LeftGrip=>Throttle.TransformPoint(throttleGrip);
        public Vector3 SwitchGrip=>Switch.TransformPoint(new Vector3(0,.038f,0));
        public CockpitControls(Transform s,Transform t,Transform sw,Vector3 home,Transform left,Transform right){Stick=s;Throttle=t;Switch=sw;throttleHome=home;PedalL=left;PedalR=right;}
        public void Update(EngineSpool engine,float pitch,float roll,float yaw)=>UpdateVisual(engine.Mode,engine.Throttle,pitch,roll,yaw);
        public void UpdateVisual(EngineSpool.State mode,float throttle,float pitch,float roll,float yaw){
            float dt=Time.deltaTime;
            bool on=mode==EngineSpool.State.Starting||mode==EngineSpool.State.Ready;
            if(lastMode!=mode&&(mode==EngineSpool.State.Starting||mode==EngineSpool.State.Stopping||mode==EngineSpool.State.Off&&desiredOn||mode==EngineSpool.State.Ready&&!desiredOn)){
                actionTime=0;desiredOn=on;
            }
            lastMode=mode;
            actionTime=Mathf.Min(1,actionTime+dt/.78f);
            SwitchReach=Mathf.SmoothStep(0,1,Mathf.Min(actionTime/.34f,(1-actionTime)/.36f));
            if(actionTime>=.34f)flip=Mathf.MoveTowards(flip,desiredOn?27:-27,dt*310f);
            Switch.localRotation=Quaternion.Euler(flip,0,0);
            stickP=Mathf.MoveTowards(stickP,pitch,dt*9);stickR=Mathf.MoveTowards(stickR,roll,dt*9);
            Stick.localRotation=Quaternion.Euler(-stickP*12,0,-stickR*12);
            throttleValue=Mathf.MoveTowards(throttleValue,throttle,dt*4f);
            Throttle.localPosition=throttleHome+Vector3.forward*((throttleValue-.1f)*.095f);
            pedalValue=Mathf.MoveTowards(pedalValue,yaw,dt*8f);
            PedalL.localPosition=new Vector3(-.135f,.14f,5.19f-pedalValue*.105f);
            PedalR.localPosition=new Vector3(.135f,.14f,5.19f+pedalValue*.105f);
            PedalL.localRotation=Quaternion.Euler(18-pedalValue*13f,0,0);
            PedalR.localRotation=Quaternion.Euler(18+pedalValue*13f,0,0);
        }
    }
}
