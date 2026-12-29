using System;
using System.Collections.Generic;
using UnityEngine;
using UObject=UnityEngine.Object;
namespace DriftFlight.CarX {
    // Separate proportional wheel/strut assemblies for imported aircraft without a unified gear rig.
    // F-35 still uses its original detailed articulated model.
    internal sealed class FleetGear : IDisposable {
        readonly CarXBinding link;
        readonly List<GameObject> roots=new List<GameObject>();readonly List<Material> materials=new List<Material>();
        readonly List<Vector3> homes=new List<Vector3>();readonly List<int> units=new List<int>();
        Material rubber,metal,hub;
        public FleetGear(CarXBinding binding){link=binding;}
        Material Mat(Color c){var shader=Shader.Find("HDRP/Lit");if(!shader)shader=Shader.Find("Standard");var m=new Material(shader);materials.Add(m);foreach(var k in new[]{"_BaseColor","_Color"})if(m.HasProperty(k))m.SetColor(k,c);return m;}
        GameObject Primitive(string name,PrimitiveType type,Transform parent,Vector3 p,Quaternion r,Vector3 s,Material m){
            var o=GameObject.CreatePrimitive(type);o.name="DriftFlight "+name;o.transform.SetParent(parent,false);o.transform.localPosition=p;o.transform.localRotation=r;o.transform.localScale=s;
            foreach(var c in o.GetComponents<Collider>()){c.enabled=false;UObject.Destroy(c);}o.GetComponent<Renderer>().sharedMaterial=m;return o;
        }
        public void Build(){
            // The original fixed-gear light aircraft meshes already contain their gear.
            // Imported fixed supports and the Spitfire tailwheel are part of their airframes.
            if(link.Profile.Imported && (link.Profile.FixedGear || link.FleetVisual.Gear.Count>0))return;
            if(link.Profile.Rotor&&link.Profile.FixedGear||link.Profile.Key=="c172"||link.Profile.Key=="c208")return;
            rubber=Mat(new Color(.055f,.06f,.065f));metal=Mat(new Color(.44f,.47f,.49f));hub=Mat(new Color(.23f,.25f,.27f));
            var m=link.FleetGeometry;bool heavy=link.Profile.Dimension>=25;
            for(int i=0;i<3;i++){
                if(link.FleetVisual.Gear.Exists(p=>p.Unit==i))continue;
                var wheel=m.Wheels[i];float r=m.Radius[i],travel=Mathf.Max(r*2.35f,.45f);
                var top=wheel+Vector3.up*travel;var root=new GameObject("DriftFlight fleet gear "+i);root.transform.SetParent(link.Body.transform,false);root.transform.localPosition=top;roots.Add(root);homes.Add(top);units.Add(i);
                Primitive("oleo",PrimitiveType.Cylinder,root.transform,Vector3.down*travel*.49f,Quaternion.identity,new Vector3(r*.34f,travel*.49f,r*.34f),metal);
                Primitive("piston",PrimitiveType.Cylinder,root.transform,Vector3.down*travel*.75f,Quaternion.identity,new Vector3(r*.21f,travel*.27f,r*.21f),hub);
                if(link.Profile.Ufo){
                    Primitive("anti-grav landing pad",PrimitiveType.Cylinder,root.transform,new Vector3(0,-travel,0),Quaternion.identity,new Vector3(r*2.8f,r*.40f,r*2.8f),hub);
                    Primitive("pad lower plate",PrimitiveType.Cylinder,root.transform,new Vector3(0,-travel-r*.40f,0),Quaternion.identity,new Vector3(r*2.15f,r*.56f,r*2.15f),metal);
                    continue;
                }
                int bogies=heavy&&i>0?2:1;
                for(int a=0;a<bogies;a++){
                    float z=(a-(bogies-1)*.5f)*r*2.15f;
                    foreach(float side in heavy?new[]{-.43f,.43f}:new[]{0f}){
                        var at=new Vector3(side*r,-travel,z);
                        Primitive("tyre",PrimitiveType.Cylinder,root.transform,at,Quaternion.Euler(0,0,90),new Vector3(r*2,r*.37f,r*2),rubber);
                        Primitive("wheel hub",PrimitiveType.Cylinder,root.transform,at,Quaternion.Euler(0,0,90),new Vector3(r*1.02f,r*.40f,r*1.02f),hub);
                    }
                }
                if(link.Profile.Ufo){root.transform.localRotation=Quaternion.identity;}
            }
            Update(1);
        }
        public void Update(float progress){
            float fold=link.Profile.FixedGear?0:GearAnimation.Fold(progress);
            foreach(var m in link.FleetVisual.Motions)if(m.Track.Channel==1)m.Apply(progress);
            foreach(var p in link.FleetVisual.Gear)if(p.Transform){
                if(p.Authored){p.Transform.gameObject.SetActive(link.Profile.FixedGear||progress>.015f);continue;}
                float f=link.Profile.Key=="spitfire"&&p.Unit==0?0:fold;
                p.Transform.gameObject.SetActive(link.Profile.FixedGear||f<.88f);
                p.Transform.localRotation=Quaternion.AngleAxis(92f*f,p.Axis);
                p.Transform.localPosition=p.Home+Vector3.up*(link.FleetGeometry.Radius[p.Unit]*.5f*GearAnimation.StowSlide(f));
            }
            foreach(var p in link.FleetVisual.Doors)if(p.Transform){
                if(p.Authored)continue;
                p.Transform.localRotation=Quaternion.AngleAxis(83f*GearAnimation.Doors(progress),p.Axis);
            }
            for(int i=0;i<roots.Count;i++){
                var root=roots[i];if(!root)continue;int unit=units[i];
                // Hinged retraction, with a short final stow translation. Generic bays
                // are not the individually measured F35 rig, so hide only at the closed endpoint.
                bool visible=link.Profile.FixedGear||fold<.985f;root.SetActive(visible);
                root.transform.localPosition=homes[i]+Vector3.up*(link.FleetGeometry.Radius[unit]*.5f*GearAnimation.StowSlide(fold));
                root.transform.localRotation=Quaternion.AngleAxis(92f*fold,unit==0?Vector3.right:Vector3.forward*(unit==1?1:-1));
            }
        }
        public void Dispose(){foreach(var o in roots)if(o)UObject.Destroy(o);foreach(var m in materials)if(m)UObject.Destroy(m);roots.Clear();materials.Clear();}
    }
}
