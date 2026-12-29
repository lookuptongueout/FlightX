using System;
using System.IO;
using System.Collections.Generic;
using KSL.API;
using UnityEngine;
using UObject=UnityEngine.Object;
namespace DriftFlight.CarX {
    // Garage-integrated local selector. It deliberately never writes CarX's car database,
    // unlocks, currency, profile IDs or network vehicle registries. An anchor car is a
    // game implementation detail; the F-35 is the selected user-facing vehicle.
    internal sealed class GarageSelector:IDisposable {
        readonly AircraftAsset assets;
        readonly Dictionary<Renderer,bool> hidden=new Dictionary<Renderer,bool>();
        readonly Dictionary<Light,bool> hiddenLights=new Dictionary<Light,bool>();
        CarXBinding preview;
        OriginalGearAsset gear;
        Component currentNative;
        float nextCheck;
        float fallbackFloor;
        float PreviewScale=1f;
        public float DisplayScale=Mathf.Clamp(Kino.Prefs.Get("fx1819.garageScale",.48f),.15f,1f);
        float sizeFactor;
        public void ScalePreview(){
            Kino.Prefs.Set("fx1819.garageScale",DisplayScale);
            if(!preview?.Body||Custom!=null)return;
            PreviewScale=sizeFactor*DisplayScale;
            preview.Body.transform.localScale=Vector3.one*PreviewScale;
            nextCheck=0;
        }
        public int AircraftId{get;private set;}
        public CustomAircraft Custom{get;private set;}
        public AircraftProfile Profile=>Custom?.Profile??FleetCatalog.Get(AircraftId);
        readonly List<CustomAircraft> imports=new List<CustomAircraft>();
        string importStatus="";
        void ClearImports(){
            Custom=null;
            foreach(var item in imports)item.Dispose();
            imports.Clear();
        }
        void Reload(){
            Clear();ClearImports();nextCheck=0;
            try{
                string saved=Kino.Prefs.Get("fx189.custom","");
                string path=Path.Combine(Kino.Paths.Mods,"FlightXAircraft");
                importStatus="Place OBJ and INI pairs in kino/mods/FlightXAircraft";
                if(Directory.Exists(path)){
                    if((File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0)throw new IOException();
                    int count=0,errors=0;
                    foreach(var file in Directory.EnumerateFiles(path,"*.ini")){
                        if(++count>8)break;
                        try{
                            var item=new CustomAircraft(CustomModel.Load(file));
                            imports.Add(item);
                            if(saved==item.Stem){Custom=item;AircraftId=item.Profile.Id;}
                        }catch(Exception e){
                            if(errors++==0)importStatus="Skipped "+Path.GetFileName(file)+" • "+(e is InvalidDataException?e.Message:"Check model files");
                        }
                    }
                    if(count>0&&errors==0)importStatus=imports.Count+" imported • handling overrides are solo only";
                }
                if(saved!=""&&Custom==null)Set(false);
            }catch{importStatus="Could not read FlightXAircraft";}
        }
        bool chooseOpen;Vector2 scroll;
        public bool Visible;
        public bool Selected{get;private set;}
        public string Status{get;private set;}="";
        public GarageSelector(AircraftAsset a){assets=a;try{Selected=Kino.Prefs.Get("v09_selectF35",false);AircraftId=Kino.Prefs.Get("v15_aircraftId",0);if(!FleetCatalog.Valid(AircraftId))AircraftId=0;}catch{}Reload();}
        public void Set(bool selected){
            if(Selected==selected)return;
            Selected=selected;try{Kino.Prefs.Set("v09_selectF35",selected);}catch{}
            if(!selected)Clear();else {Clear();nextCheck=0;Tick();}
        }
        public void Toggle()=>Set(!Selected);
        void Choose(int id,CustomAircraft item=null){
            if(!FleetCatalog.Valid(id))return;
            bool changed=AircraftId!=id||Custom!=item;
            AircraftId=id;Custom=item;
            try{Kino.Prefs.Set("v15_aircraftId",id);Kino.Prefs.Set("fx189.custom",item?.Stem??"");}catch{}
            if(changed){Clear();nextCheck=0;}
            if(!Selected)Set(true);else Tick();
        }
        void DrawImports(bool kino){
            if(!chooseOpen||imports.Count==0)return;
            if(kino)Kino.UI.Label("Custom aircraft");else GUILayout.Label("Custom aircraft");
            foreach(var item in imports){
                var label=(Custom==item&&Selected?"✓ ":"")+item.Profile.Name+" ("+(item.Profile.Rotor?"Helicopter":"Plane")+")";
                if(kino?Kino.UI.Button(label):GUILayout.Button(label)){
                    Choose(item.Profile.Id,item);chooseOpen=false;break;
                }
            }
        }
        public void DrawKsl(){
            if(Kino.UI.Button("Custom aircraft · Reload models"))Reload();
            Kino.UI.Label(importStatus);
            Kino.UI.Label("Aircraft: "+Profile.Name);
            if(Kino.UI.Button(chooseOpen?"Close aircraft roster":"Choose aircraft ("+(FleetCatalog.All.Length+imports.Count)+")"))chooseOpen=!chooseOpen;
            DrawImports(true);
            if(chooseOpen){string group="";foreach(var p in FleetCatalog.All){if(group!=p.Group){group=p.Group;Kino.UI.Label(group);}
                if(Kino.UI.Button((Custom==null&&AircraftId==p.Id&&Selected?"✓ ":"")+p.Name)){Choose(p.Id);chooseOpen=false;break;}}}
        }

        static Component Active(string name){
            var type=RoomScope.GameType(name);if(type==null)return null;
            foreach(var o in UObject.FindObjectsByType(type,FindObjectsSortMode.None)){
                if(o is Component c&&c.gameObject.activeInHierarchy&&RoomScope.Flag(c,"isActive"))return c;
            }
            return null;
        }
        static Component CurrentCar(Component garage){
            var view=RoomScope.Get(garage,"car3dView");
            if(view!=null&&RoomScope.Get(view,"currentCar") is Component c&&c)return c;
            var type=RoomScope.GameType("GarageCar3dViewContext");
            if(type!=null)foreach(var o in UObject.FindObjectsByType(type,FindObjectsSortMode.None)){
                var car=RoomScope.Get(o,"currentCar") as Component;if(car&&car.gameObject.activeInHierarchy)return car;
            }
            return null;
        }
        public void Tick(){
            if(!Visible||!RoomScope.Garage){Clear();return;}
            if(Time.unscaledTime<nextCheck){if(preview?.Body)Rehide();return;}
            nextCheck=Time.unscaledTime+.35f;
            try{
                var garage=Active("UIGarageContext");
                var selector=Active("UICarSelectorContext");
                if(!Selected){Clear();return;}
                var native=CurrentCar(garage);
                if(!native&&selector)native=CurrentCar(selector);
                if(!native){Status="Waiting for garage vehicle";Clear();return;}
                if(native!=currentNative||preview==null||!preview.Body||!preview.Body.gameObject.activeSelf){Clear();MakePreview(native);}
                var anchor=RoomScope.Get(native,"getRigidbody") as Rigidbody;
                var t=anchor?anchor.transform:native.transform;
                if(preview?.Body)PlaceOnFloor(t,native);
                Hide(native);
            }catch(Exception e){Clear();Status="Garage preview: "+CarXBinding.Root(e);}
        }
        void MakePreview(Component native){
            var anchor=RoomScope.Get(native,"getRigidbody") as Rigidbody;
            var t=anchor?anchor.transform:native.transform;
            // Native wheel renderers, not shadows, floor decals, or low car
            // accessories, give a stable secondary ground reference.
            fallbackFloor=t.position.y-.22f;int layer=native.gameObject.layer;
            var tireFloors=new List<float>();
            foreach(var r in native.GetComponentsInChildren<Renderer>(true)){
                if(!r||!r.enabled||!r.gameObject.activeInHierarchy||r.bounds.size.sqrMagnitude<.001f)continue;
                if(r is MeshRenderer||r is SkinnedMeshRenderer)layer=r.gameObject.layer;
                if(WheelRenderer(r.transform)&&r.bounds.size.y>.10f&&r.bounds.size.y<2f)
                    tireFloors.Add(r.bounds.min.y);
            }
            if(tireFloors.Count>0){tireFloors.Sort();fallbackFloor=tireFloors[tireFloors.Count/2];}
            currentNative=native;
            preview=assets.Create(t.position,t.rotation,true,AircraftId);
            Custom?.Apply(preview,true);
            preview.Body.detectCollisions=false;preview.Body.isKinematic=true;preview.Body.useGravity=false;preview.Body.interpolation=RigidbodyInterpolation.None;
            foreach(var c in preview.Body.GetComponentsInChildren<Collider>(true)){c.enabled=false;}
            gear=new OriginalGearAsset();gear.Build(preview);gear.Update(1f);
            // Keep a common scale across the fleet. Compensate for large aircraft
            // whose FLX bounds were shortened to fit the playable map.
            float span=Mathf.Max(preview.VisualBounds.size.z,preview.VisualBounds.size.x);
            float dimension=span;
            if(Custom==null)switch(Profile.Key){
                case "c130j":dimension=40.4f;break;
                case "kc135":dimension=41.5f;break;
                case "b2":dimension=52.4f;break;
                case "b1":dimension=44.5f;break;
                case "tu22":dimension=42.5f;break;
                case "tu95":dimension=50.1f;break;
                case "tu160":dimension=55.7f;break;
                case "il76":case "il78":dimension=50.5f;break;
                case "an12":dimension=38f;break;
                case "c208":dimension=15.9f;break;
            }
            sizeFactor=dimension/span;
            PreviewScale=Custom!=null?5.8f/span:DisplayScale*sizeFactor;
            preview.Body.transform.localScale=Vector3.one*PreviewScale;
            PlaceOnFloor(t,native);
            foreach(Transform child in preview.Body.GetComponentsInChildren<Transform>(true))child.gameObject.layer=layer;
            preview.Body.gameObject.name="FlightX "+Profile.Name+" garage preview";
            Status=Profile.Name+" selected — enter Freeride";
        }
        static bool WheelRenderer(Transform t){
            for(int i=0;t&&i<5;i++,t=t.parent){string n=t.name.ToLowerInvariant();if(n.Contains("wheel")||n.Contains("tyre")||n.Contains("tire"))return true;}
            return false;
        }
        void PlaceOnFloor(Transform nativeRoot,Component native){
            if(!preview?.Body||gear==null)return;
            var anchor=RoomScope.Get(native,"getRigidbody") as Rigidbody;
            Vector3 horizontal=Vector3.ProjectOnPlane(nativeRoot.forward,Vector3.up);
            if(horizontal.sqrMagnitude<.001f)horizontal=Vector3.forward;
            Quaternion yaw=Quaternion.LookRotation(horizontal,Vector3.up);
            // The three actual tyre bottoms define the aircraft's support plane.
            Vector3 n=gear.Contact(0),l=gear.Contact(1),r=gear.Contact(2);
            Vector3 localNormal=Vector3.Cross(n-l,r-l).normalized;
            if(localNormal.y<0)localNormal=-localNormal;
            Vector3 origin=nativeRoot.position;
            Vector3 groundNormal=Vector3.up;float sum=0;int count=0;
            var hits=new Vector3[3];var known=new bool[3];
            Physics.SyncTransforms();
            for(int i=0;i<3;i++){
                var loc=origin+yaw*(gear.Contact(i)*PreviewScale);
                float best=float.PositiveInfinity;RaycastHit closest=default;
                foreach(var h in Physics.RaycastAll(new Vector3(loc.x,origin.y+3f,loc.z),Vector3.down,8f,~0,QueryTriggerInteraction.Ignore)){
                    if(!h.collider||h.normal.y<.65f||h.transform.IsChildOf(preview.Body.transform)||h.transform.IsChildOf(native.transform)||anchor&&h.transform.IsChildOf(anchor.transform)||h.rigidbody)continue;
                    // Exclude roof/platform hits far above the native tyre floor.
                    if(h.point.y>origin.y+.35f||h.distance>=best)continue;
                    best=h.distance;closest=h;
                }
                if(!float.IsPositiveInfinity(best)){hits[i]=closest.point;known[i]=true;sum+=closest.point.y;groundNormal+=closest.normal;count++;}
            }
            float floor=count>0?sum/count:fallbackFloor;
            groundNormal=groundNormal.normalized;
            if(count==3){
                var plane=Vector3.Cross(hits[0]-hits[1],hits[2]-hits[1]).normalized;if(plane.y<0)plane=-plane;
                if(plane.y>.85f)groundNormal=plane;
            }
            Quaternion rotation=Quaternion.FromToRotation(Vector3.up,groundNormal)*yaw*Quaternion.FromToRotation(localNormal,Vector3.up);
            float rootY=float.NegativeInfinity;
            for(int i=0;i<3;i++){
                var contact=rotation*(gear.Contact(i)*PreviewScale);
                float h=known[i]?hits[i].y:floor;
                rootY=Mathf.Max(rootY,h-contact.y);
            }
            // Set rigidbody position as well as transform immediately, to avoid
            // the next kinematic update restoring its uncorrected spawn height.
            var target=new Vector3(origin.x,rootY+.012f,origin.z);
            preview.Body.transform.SetPositionAndRotation(target,rotation);
            preview.Body.position=target;preview.Body.rotation=rotation;
        }
        void Hide(Component c){
            var anchor=RoomScope.Get(c,"getRigidbody") as Rigidbody;
            foreach(var root in new Component[]{c,anchor})if(root)
                foreach(var r in root.GetComponentsInChildren<Renderer>(true))
                    if(r&&(!preview?.Body||!r.transform.IsChildOf(preview.Body.transform))&&!hidden.ContainsKey(r)){hidden[r]=r.enabled;r.enabled=false;}
            foreach(var root in new Component[]{c,anchor})if(root)
                foreach(var l in root.GetComponentsInChildren<Light>(true))
                    if(l&&!hiddenLights.ContainsKey(l)&&l.type!=LightType.Directional)hiddenLights.Add(l,l.enabled);
            Rehide();
        }
        void Rehide(){foreach(var l in hiddenLights)if(l.Key)l.Key.enabled=false;foreach(var p in hidden)if(p.Key)p.Key.enabled=false;}
        public void Draw(){
            if(!Visible)return;
            if(!RoomScope.Garage||Kino.UI.IsVisible)return;
            // Distinct mod UI, attached to the active native car-selection/garage contexts.
            float width=Mathf.Min(350f,Screen.width*.43f),x=Screen.width-width-24;
            float y=Screen.height*.13f;
            float h=chooseOpen?Mathf.Min(Screen.height-y-35,560):138;
            GUI.Box(new Rect(x,y,width,h),"");
            GUILayout.BeginArea(new Rect(x+10,y+7,width-20,h-14));
            var heading=new GUIStyle(GUI.skin.label){fontSize=17};
            GUILayout.Label("FlightX  •  Aircraft",heading);
            GUILayout.Label(Selected?Profile.Name+"  |  SELECTED":Profile.Name+"  |  Not selected");
            GUILayout.BeginHorizontal();
            if(GUILayout.Button(chooseOpen?"Close roster":"Choose aircraft"))chooseOpen=!chooseOpen;
            if(GUILayout.Button(Selected?"Restore car":"Select"))Toggle();
            GUILayout.EndHorizontal();
            if(chooseOpen){
                scroll=GUILayout.BeginScrollView(scroll);string group="";
                foreach(var p in FleetCatalog.All){if(group!=p.Group){group=p.Group;GUILayout.Label(group,heading);}
                    if(GUILayout.Button((Custom==null&&AircraftId==p.Id&&Selected?"✓ ":"")+p.Name)){Choose(p.Id);chooseOpen=false;}}
                DrawImports(false);
                GUILayout.EndScrollView();
            }else GUILayout.Label(Selected?"Enter Freeride to fly.":"Choose an aircraft, then enter Freeride.");
            GUILayout.EndArea();
        }
        public void Clear(){
            foreach(var p in hidden)if(p.Key)p.Key.enabled=p.Value;hidden.Clear();
            foreach(var l in hiddenLights)if(l.Key)l.Key.enabled=l.Value;hiddenLights.Clear();
            try{gear?.Restore();}catch{}gear=null;preview?.DestroyAircraft();preview=null;currentNative=null;
        }
        public void Dispose(){Clear();ClearImports();}
    }
}
