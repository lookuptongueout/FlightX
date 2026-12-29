using System;
using System.Collections.Generic;
using System.Collections;
using System.Reflection;
using UnityEngine;
using UObject=UnityEngine.Object;
namespace DriftFlight.CarX {
    // Copies only the native visual driver skin and transform hierarchy, never its game
    // controller. Wait for the original suited avatar instead of substituting a
    // primitive mannequin. Drive hands from the actual moving cockpit controls.
    internal sealed class NativePilot : IPilot {
        readonly CarXBinding link;
        GameObject root;
        Transform headBone;bool cockpit;
        Vector3 eyeOffset=new Vector3(0,.16f,.20f);
        public bool Eye(out Vector3 position){position=default;if(!headBone)return false;position=headBone.position+link.Body.transform.TransformVector(eyeOffset);return true;}
        readonly List<SkinView> skins=new List<SkinView>();
        sealed class SkinView { public SkinnedMeshRenderer Renderer; public Mesh Full,FirstPerson; public bool HelmetOnly,OwnFull; }
        readonly Dictionary<Transform,Transform> copies=new Dictionary<Transform,Transform>();
        Arm left,right,leftLeg,rightLeg;
        Coroutine driverLoad;
        bool driverLoadRequested;
        bool driverSettingChanged,originalDriverSetting;
        MethodInfo enableDriver;
        float nextNativeCheck;
        public string Description{get;private set;}="";
        public NativePilot(CarXBinding l){link=l;}
        struct Arm {
            public Transform Shoulder,Elbow,Hand;
            Quaternion shoulderRest,elbowRest,handRest;
            Vector3 elbowHome,wristHome,palmLocal,knucklesLocal;
            public void Calibrate(Transform index,Transform little){
                if(!Complete||!index||!little||!index.IsChildOf(Hand)||!little.IsChildOf(Hand))return;
                palmLocal=Hand.InverseTransformPoint((index.position+little.position)*.5f);
                knucklesLocal=Hand.InverseTransformVector(index.position-little.position);
            }
            public void Grip(Transform yoke,Vector3 handle,Vector3 pole){
                if(!Complete)return;
                Vector3 contact=yoke.TransformPoint(handle);
                var forward=yoke.TransformDirection(new Vector3(-Mathf.Sign(handle.x)*.22f,.23f,1).normalized);
                var up=yoke.up;
                Vector3 palm=Hand.TransformVector(palmLocal),across=Hand.TransformVector(knucklesLocal);
                bool measured=palm.magnitude>.028f&&across.magnitude>.018f&&Vector3.Cross(palm.normalized,across.normalized).sqrMagnitude>.1f;
                float reach=measured?palm.magnitude:.078f;
                var wrist=contact-forward*reach;
                Solve(wrist,pole,yoke.rotation);
                if(measured){
                    var pose=Quaternion.LookRotation(Hand.TransformVector(palmLocal),Hand.TransformVector(knucklesLocal));
                    Hand.rotation=Quaternion.LookRotation(forward,up)*Quaternion.Inverse(pose)*Hand.rotation;
                    Hand.position+=contact-Hand.TransformPoint(palmLocal);
                }
            }
            public void SaveRest(){if(!Complete)return;elbowHome=Elbow.localPosition;wristHome=Hand.localPosition;shoulderRest=Shoulder.localRotation;elbowRest=Elbow.localRotation;handRest=Hand.localRotation;}
            public bool Complete=>Shoulder&&Elbow&&Hand;
            public void Solve(Vector3 target,Vector3 pole,Quaternion grip){
                if(!Complete)return;
                Elbow.localPosition=elbowHome;Hand.localPosition=wristHome;
                Shoulder.localRotation=shoulderRest;Elbow.localRotation=elbowRest;Hand.localRotation=handRest;
                Vector3 origin=Shoulder.position;
                float a=Vector3.Distance(origin,Elbow.position),b=Vector3.Distance(Elbow.position,Hand.position);
                if(a<.025f||b<.025f)return;
                Vector3 v=target-origin;
                // Seat proportions differ from the driving rig. Restore the bind
                // lengths above each frame and distribute any extra reach evenly.
                float stretch=Mathf.Max(1f,(v.magnitude+.001f)/(a+b));
                if(stretch>1f){
                    Elbow.localPosition=elbowHome*stretch;Hand.localPosition=wristHome*stretch;
                    a*=stretch;b*=stretch;
                }
                float length=Mathf.Clamp(v.magnitude,Mathf.Abs(a-b)+.001f,a+b-.001f);
                Vector3 d=v.sqrMagnitude<1e-6f?Shoulder.forward:v.normalized;
                Vector3 outDir=Vector3.ProjectOnPlane(pole-origin,d);
                if(outDir.sqrMagnitude<.0001f)outDir=Vector3.Cross(d,Vector3.up);
                outDir.Normalize();
                float along=(a*a-b*b+length*length)/(2*length);
                Vector3 desiredElbow=origin+d*along+outDir*Mathf.Sqrt(Mathf.Max(0,a*a-along*along));
                Quaternion q=Quaternion.FromToRotation(Elbow.position-origin,desiredElbow-origin)*Shoulder.rotation;
                Shoulder.rotation=q;
                Vector3 actualElbow=Elbow.position;
                var fore=target-actualElbow;if(fore.sqrMagnitude>.0001f)
                    Elbow.rotation=Quaternion.FromToRotation(Hand.position-actualElbow,fore)*Elbow.rotation;
                // Keep the wrist's anatomical rest attitude; the forearm carries its
                // orientation. Native avatar bone axes differ; avoid overriding them.
            }
        }
        public void Build(){
            try {
                var car=link.Car as Component;
                var flags=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
                var setting=car?.GetType().GetField("m_enableDriverModel",flags);
                enableDriver=car?.GetType().GetMethod("EnableDriverModel",new[]{typeof(bool)});
                if(setting?.GetValue(car) is bool value&&enableDriver!=null){
                    originalDriverSetting=value;
                    if(!value){enableDriver.Invoke(car,new object[]{true});driverSettingChanged=true;}
                }
            }catch{}
            try{BuildNative();Description="Native driver skin + grip IK";return;}
            catch(Exception e){DisposeNative();Description="Waiting for original suited pilot ("+CarXBinding.Root(e)+")";}
        }
        void BuildNative(){
            var car=link.Car as Component;
            if(!car)car=link.PilotSource;
            if(!car)car=RoomScope.Get(RoomScope.StaticGet("PlayerCarControl","instance"),"car") as Component;
            var anchor=link.Anchor?link.Anchor:RoomScope.Get(car,"getRigidbody") as Rigidbody;
            if(!car||!anchor)throw new InvalidOperationException("Driver unavailable");
            var flags=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
            GameObject driver=car.GetType().GetField("m_driverInstance",flags)?.GetValue(car) as GameObject;
            if(!driver){var t=car.GetType().GetField("m_driverTransform",flags)?.GetValue(car) as Transform;if(t)driver=t.gameObject;}
            if(!driver)throw new InvalidOperationException("Driver model not loaded");
            var renderers=driver.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            if(renderers.Length==0)throw new InvalidOperationException("No skinned driver");
            root=new GameObject("DriftFlight_Pilot");root.transform.SetParent(link.Body.transform,false);
            Transform src=driver.transform;CopyTree(src,root.transform);
            var copy=copies[src];copy.localPosition=Vector3.zero;
            copy.localRotation=Quaternion.Inverse(anchor.rotation)*src.rotation;copy.localScale=src.lossyScale;
            int found=0;
            foreach(var r in renderers){
                if(!r.sharedMesh||!copies.ContainsKey(r.transform))continue;
                // Seat belts belong to the donor vehicle, not the pilot. Ignore
                // explicitly named restraint renderers only; never replace the suit.
                string rendererName=r.gameObject.name.ToLowerInvariant();
                if(Restraint(rendererName)||Restraint(r.sharedMesh.name))continue;
                var bones=r.bones;bool complete=true;var remap=new Transform[bones.Length];
                for(int i=0;i<bones.Length;i++)if(!bones[i]||!copies.TryGetValue(bones[i],out remap[i])){complete=false;break;}
                if(!complete)continue;
                var clone=copies[r.transform].gameObject.AddComponent<SkinnedMeshRenderer>();
                clone.sharedMesh=r.sharedMesh;clone.sharedMaterials=r.sharedMaterials;clone.bones=remap;
                if(r.rootBone&&copies.TryGetValue(r.rootBone,out var rbone))clone.rootBone=rbone;
                clone.localBounds=r.localBounds;clone.updateWhenOffscreen=true;clone.enabled=true;
                skins.Add(new SkinView{Renderer=clone,Full=r.sharedMesh});
                var properties=new MaterialPropertyBlock();r.GetPropertyBlock(properties);clone.SetPropertyBlock(properties);
                found++;
            }
            if(found==0)throw new InvalidOperationException("Skin skeleton not contained in driver hierarchy");
            var animatorType=Type.GetType("UnityEngine.Animator, UnityEngine.AnimationModule",false);
            Component animator=animatorType==null?null:driver.GetComponentInChildren(animatorType,true);
            Transform FindBone(string b){
                if(animator){
                    try{
                        var e=Type.GetType("UnityEngine.HumanBodyBones, UnityEngine.AnimationModule",false);
                        if(e!=null&&animator.GetType().GetProperty("isHuman")?.GetValue(animator,null) is bool human&&human){
                            var m=animator.GetType().GetMethod("GetBoneTransform",new[]{e});
                            if(m?.Invoke(animator,new[]{Enum.Parse(e,b)}) is Transform srcBone&&copies.TryGetValue(srcBone,out var dest))return dest;
                        }
                    }catch{}
                }
                string lower=b.ToLowerInvariant(),term=lower.Replace("left","").Replace("right","");
                if(term=="lowerarm")term="forearm";
                foreach(var pair in copies){
                    string n=pair.Key.name.ToLowerInvariant().Replace("_","").Replace(".","");
                    bool side=lower.StartsWith("left")?(n.Contains("left")||n.EndsWith("l")):lower.StartsWith("right")?(n.Contains("right")||n.EndsWith("r")):true;
                    if(side&&(n.Contains(term)||(term=="forearm"&&n.Contains("lowerarm"))))return pair.Value;
                }
                return null;
            }
            left=new Arm{Shoulder=FindBone("LeftUpperArm"),Elbow=FindBone("LeftLowerArm"),Hand=FindBone("LeftHand")};
            right=new Arm{Shoulder=FindBone("RightUpperArm"),Elbow=FindBone("RightLowerArm"),Hand=FindBone("RightHand")};
            leftLeg=new Arm{Shoulder=FindBone("LeftUpperLeg"),Elbow=FindBone("LeftLowerLeg"),Hand=FindBone("LeftFoot")};
            rightLeg=new Arm{Shoulder=FindBone("RightUpperLeg"),Elbow=FindBone("RightLowerLeg"),Hand=FindBone("RightFoot")};
            left.Calibrate(FindBone("LeftIndexProximal"),FindBone("LeftLittleProximal"));
            right.Calibrate(FindBone("RightIndexProximal"),FindBone("RightLittleProximal"));
            var head=FindBone("Head");
            if(!left.Complete||!right.Complete||!head)throw new InvalidOperationException("Native arm/head bones unavailable");
            float width=Vector3.Distance(left.Shoulder.position,right.Shoulder.position);
            float size=Mathf.Clamp(.34f/Mathf.Max(width,.10f),.48f,1.45f);
            root.transform.localScale=Vector3.one*size;
            // Bone-name handedness is not the same as aircraft local X on all skins.
            // Sort each pair by actual shoulder/hip position to prevent crossed limbs.
            var local=link.Body.transform;
            if(local.InverseTransformPoint(left.Shoulder.position).x>local.InverseTransformPoint(right.Shoulder.position).x){var swap=left;left=right;right=swap;}
            if(leftLeg.Complete&&rightLeg.Complete&&local.InverseTransformPoint(leftLeg.Shoulder.position).x>local.InverseTransformPoint(rightLeg.Shoulder.position).x){var swap=leftLeg;leftLeg=rightLeg;rightLeg=swap;}
            left.SaveRest();right.SaveRest();leftLeg.SaveRest();rightLeg.SaveRest();
            headBone=head;
            var headLocal=link.Body.transform.InverseTransformPoint(head.position);
            // Align actual character head to the ejection seat; camera is ahead of the face.
            root.transform.localPosition+=new Vector3(0,.90f,4.48f)-headLocal;
            BuildFirstPersonMeshes();
            if(link.AircraftId!=0){
                var seat=CrewStation.For(link.Profile.Key);
                root.transform.localScale*=seat.Scale;
                eyeOffset*=seat.Scale;
                root.transform.localPosition+=new Vector3(seat.X,seat.Y,seat.Z)-eyeOffset-local.InverseTransformPoint(head.position);
            }
            SetCockpit(cockpit);
        }
        static bool Restraint(string n){
            n=(n??"").ToLowerInvariant().Replace("_","").Replace("-","").Replace(" ","");
            return n.Contains("belt")||n.Contains("strap")||n.Contains("harness")||n.Contains("restraint")||n.Contains("safetyweb")||n.Contains("safetyrig");
        }
        static bool Limb(string n){
            n=(n??"").ToLowerInvariant();
            return n.Contains("arm")||n.Contains("hand")||n.Contains("finger")||n.Contains("thumb")||n.Contains("leg")||n.Contains("foot")||n.Contains("thigh")||n.Contains("calf")||n.Contains("shin")||n.Contains("toe");
        }
        void BuildFirstPersonMeshes(){
            // Do not shrink bones: that stretched the original skinned suit and
            // restraints. Remove only head-dominant triangles in a separate
            // temporary first-person mesh, preserving original vertex weights.
            int removed=0,headRemoved=0;
            var headLocal=link.Body.transform.InverseTransformPoint(headBone.position);
            Vector3 minHead=new Vector3(float.PositiveInfinity,float.PositiveInfinity,float.PositiveInfinity),maxHead=new Vector3(float.NegativeInfinity,float.NegativeInfinity,float.NegativeInfinity);
            foreach(var skin in skins){
                Mesh baked=null;
                try{
                    var bones=skin.Renderer.bones;var mesh=skin.Full;
                    bool[] isHead=new bool[bones.Length],isBelt=new bool[bones.Length],isLimb=new bool[bones.Length];
                    for(int i=0;i<bones.Length;i++)if(bones[i]){
                        isHead[i]=bones[i]==headBone||bones[i].IsChildOf(headBone)||bones[i].name.ToLowerInvariant().Contains("neck");
                        isBelt[i]=Restraint(bones[i].name);isLimb[i]=Limb(bones[i].name);
                    }
                    if(!mesh.isReadable){
                        string n=skin.Renderer.name.ToLowerInvariant();
                        skin.HelmetOnly=n.Contains("helmet")||n=="head"||n.Contains("visor");
                        continue;
                    }
                    var weights=mesh.boneWeights;
                    if(weights==null||weights.Length!=mesh.vertexCount)continue;
                    baked=new Mesh();skin.Renderer.BakeMesh(baked);
                    var posed=baked.vertices;var body=link.Body.transform;
                    if(posed.Length==weights.Length)for(int j=0;j<posed.Length;j++)posed[j]=body.InverseTransformPoint(skin.Renderer.transform.TransformPoint(posed[j]));
                    else posed=null;
                    float Amount(int v,bool[] set){
                        var w=weights[v];
                        float Part(int i,float weight)=>i>=0&&i<set.Length&&set[i]?weight:0;
                        return Part(w.boneIndex0,w.weight0)+Part(w.boneIndex1,w.weight1)+Part(w.boneIndex2,w.weight2)+Part(w.boneIndex3,w.weight3);
                    }
                    if(posed!=null)for(int j=0;j<posed.Length;j++)if(Amount(j,isHead)>.85f){
                        minHead=Vector3.Min(minHead,posed[j]);maxHead=Vector3.Max(maxHead,posed[j]);
                    }
                    // Remove identifiable donor restraint materials or bones from
                    // both views; first-person additionally excludes head geometry.
                    Mesh full=null,first=null;var mats=skin.Renderer.sharedMaterials;
                    for(int sub=0;sub<mesh.subMeshCount;sub++){
                        var tri=mesh.GetTriangles(sub);var normal=new List<int>();var fp=new List<int>();
                        bool beltMat=sub<mats.Length&&mats[sub]&&Restraint(mats[sub].name.ToLowerInvariant());
                        for(int i=0;i+2<tri.Length;i+=3){
                            int a=tri[i],b=tri[i+1],c=tri[i+2];
                            // Also handle misnamed straps baked into a shared material:
                            // stretched non-limb torso triangles out in front of the pilot
                            // are donor harness geometry, not the moving arms or legs.
                            bool strip=false,clipHead=false;
                            if(posed!=null){
                                var A=posed[a];var B=posed[b];var C=posed[c];
                                var hi=Vector3.Max(A,Vector3.Max(B,C));var lo=Vector3.Min(A,Vector3.Min(B,C));
                                float limb=Amount(a,isLimb)+Amount(b,isLimb)+Amount(c,isLimb);
                                float head=Amount(a,isHead)+Amount(b,isHead)+Amount(c,isHead);
                                // Cockpit-relative placement limit above the lap,
                                // leaving head, hands, boots and leg triangles alone.
                                strip=limb<.38f&&head<.35f&&hi.z>headLocal.z+.28f&&hi.y>.26f&&lo.z<headLocal.z+.75f&&hi.x-lo.x<.38f;
                                clipHead=limb<.65f&&hi.y>headLocal.y-.16f&&lo.z<headLocal.z+.44f&&hi.z>headLocal.z-.38f&&lo.x<.34f&&hi.x>-.34f;
                            }
                            if(beltMat||Amount(a,isBelt)+Amount(b,isBelt)+Amount(c,isBelt)>.70f||strip){removed++;continue;}
                            normal.Add(a);normal.Add(b);normal.Add(c);
                            if(!clipHead&&Mathf.Max(Amount(a,isHead),Mathf.Max(Amount(b,isHead),Amount(c,isHead)))<.16f){fp.Add(a);fp.Add(b);fp.Add(c);}else headRemoved++;
                        }
                        if(normal.Count!=tri.Length){if(!full)full=UObject.Instantiate(mesh);full.SetTriangles(normal,sub,false);}
                        if(fp.Count!=tri.Length){if(!first)first=UObject.Instantiate(mesh);first.SetTriangles(fp,sub,false);}
                    }
                    if(full){skin.Full=full;skin.OwnFull=true;skin.Renderer.sharedMesh=full;}
                    skin.FirstPerson=first;
                }catch(Exception e){Debug.LogWarning("[FlightX] Pilot view filter: "+CarXBinding.Root(e));}
                finally{if(baked)UObject.Destroy(baked);}
            }
            if(!float.IsInfinity(minHead.y)&&maxHead.y-minHead.y>.10f&&maxHead.y-minHead.y<.6f){
                // Estimate the actual eyes from the head skin, not an unrelated airframe coordinate.
                var point=new Vector3(headLocal.x,Mathf.Lerp(minHead.y,maxHead.y,.66f),maxHead.z+.065f);
                var delta=point-headLocal;eyeOffset=new Vector3(0,Mathf.Clamp(delta.y,.11f,.24f),Mathf.Clamp(delta.z,.19f,.38f));
            }
            Debug.Log("[FlightX] Pilot restraint triangles removed: "+removed+"; first-person head triangles removed: "+headRemoved+"; eye offset: "+eyeOffset);

        }
        public void SetCockpit(bool active){
            cockpit=active;
            foreach(var skin in skins)if(skin.Renderer){
                var desired=active&&skin.FirstPerson?skin.FirstPerson:skin.Full;
                if(skin.Renderer.sharedMesh!=desired)skin.Renderer.sharedMesh=desired;
                if(skin.HelmetOnly)skin.Renderer.enabled=!active;
            }
        }
        void CopyTree(Transform src,Transform parent){
            var go=new GameObject(src.name);var t=go.transform;t.SetParent(parent,false);
            t.localPosition=src.localPosition;t.localRotation=src.localRotation;t.localScale=src.localScale;copies[src]=t;
            foreach(Transform child in src)CopyTree(child,t);
        }
        public void Update(EngineSpool engine,float pitch,float roll,float yaw,float throttle){
            if(!root&&Time.unscaledTime>=nextNativeCheck){
                nextNativeCheck=Time.unscaledTime+1f;
                try{
                    var car=link.Car as Component;
                    var model=car?.GetType().GetField("m_driverInstance",BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic)?.GetValue(car) as GameObject;
                    if(!model&&!driverLoadRequested&&car is MonoBehaviour behaviour){
                        driverLoadRequested=true;
                        var load=car.GetType().GetMethod("InstantiateAndInitDriverCoroutine",BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public,null,Type.EmptyTypes,null);
                        if(load?.Invoke(car,null) is IEnumerator flow)driverLoad=behaviour.StartCoroutine(flow);
                    }
                    BuildNative();Description="Original suited driver + grip IK";
                }catch{DisposeNative();}
            }
            if(!root)return;
            var c=link.Controls;var body=link.Body.transform;
            if(link.AircraftId!=0){
                var seat=CrewStation.For(link.Profile.Key);
                var origin=new Vector3(seat.X,seat.Y,seat.Z);
                Vector3 World(Vector3 v)=>body.TransformPoint(origin+v*seat.Scale);
                var yoke=link.FleetVisual?.Yoke;
                if(!yoke)return;
                bool caravan=link.Profile.Key=="c208";
                // Cross-section centres of the two original yoke handles.
                Vector3 Handle(float side)=>new Vector3(side*(caravan?.115f:.114f),.063f,caravan?.002f:.008f);
                left.Grip(yoke,Handle(-1),World(new Vector3(-.43f,-.42f,-.14f)));
                right.Grip(yoke,Handle(1),World(new Vector3(.43f,-.42f,-.14f)));
                // Ankle centres just above the floor, aft of the pedal faces.
                Vector3 Ankle(float side)=>body.TransformPoint(caravan
                    ?new Vector3(-.29f+side*.083f,-.733f,2.25f+side*yaw*.022f)
                    :new Vector3(-.276f+side*.062f,-.476f,2.204f+side*yaw*.021f));
                leftLeg.Solve(Ankle(-1),World(new Vector3(-.18f,-.47f,.35f)),body.rotation);
                rightLeg.Solve(Ankle(1),World(new Vector3(.18f,-.47f,.35f)),body.rotation);
                return;
            }
            if(c==null)return;
            Vector3 grip=Vector3.Lerp(c.RightGrip,c.SwitchGrip,c.SwitchReach);
            left.Solve(c.LeftGrip,body.TransformPoint(new Vector3(-.43f,.42f,4.50f)),c.Throttle.rotation);
            right.Solve(grip,body.TransformPoint(new Vector3(.43f,.42f,4.50f)),c.Stick.rotation);
            leftLeg.Solve(c.LeftPedal,body.TransformPoint(new Vector3(-.27f,.43f,4.83f)),c.PedalL.rotation);
            rightLeg.Solve(c.RightPedal,body.TransformPoint(new Vector3(.27f,.43f,4.83f)),c.PedalR.rotation);
        }
        void DisposeNative(){if(root){root.SetActive(false);UObject.Destroy(root);}root=null;headBone=null;foreach(var skin in skins){if(skin.FirstPerson)UObject.Destroy(skin.FirstPerson);if(skin.OwnFull&&skin.Full)UObject.Destroy(skin.Full);}skins.Clear();copies.Clear();left=default;right=default;leftLeg=default;rightLeg=default;}
        public void Dispose(){
            DisposeNative();
            if(driverLoad!=null&&link.Car is MonoBehaviour behaviour&&behaviour)try{behaviour.StopCoroutine(driverLoad);}catch{}
            driverLoad=null;
            if(driverSettingChanged&&CarXBinding.Alive(link.Car))try{enableDriver?.Invoke(link.Car,new object[]{originalDriverSetting});}catch{}
            driverSettingChanged=false;
        }
    }
}
