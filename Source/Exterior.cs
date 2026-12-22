using System;
using System.Collections.Generic;
using UnityEngine;
using Object=UnityEngine.Object;

namespace DriftFlight.CarX {
    internal sealed class Exterior:IDisposable {
        readonly CarXBinding link;
        readonly Breakaway debris;
        readonly Transform root;
        readonly List<Material> materials=new List<Material>();
        readonly List<Transform> streak=new List<Transform>();
        readonly Transform port,starboard,white,beacon,left,right,landing,strobe;
        readonly Vector3 firePoint;
        readonly Bounds hull;
        Transform warpField;
        Light spot;
        public int Sections{get;private set;}
        Material Paint(Color c,bool lit=false){
            var shader=Shader.Find(lit?"HDRP/Lit":"HDRP/Unlit");
            if(!shader||!shader.isSupported)shader=Shader.Find("Standard");
            var mat=new Material(shader);materials.Add(mat);
            VaporFx.SetTint(mat,c);
            if(lit&&mat.HasProperty("_EmissiveColor"))mat.SetColor("_EmissiveColor",Color.black);
            if(mat.HasProperty("_Smoothness"))mat.SetFloat("_Smoothness",.04f);
            return mat;
        }
        static Transform Node(string name,Transform parent){
            var t=new GameObject(name).transform;t.SetParent(parent,false);return t;
        }
        static Transform Shape(Transform parent,Material material,Vector3 position,Vector3 size){
            var go=GameObject.CreatePrimitive(PrimitiveType.Sphere);
            var col=go.GetComponent<Collider>();if(col){col.enabled=false;Object.Destroy(col);}
            go.GetComponent<Renderer>().sharedMaterial=material;
            var t=go.transform;t.SetParent(parent,false);t.localPosition=position;t.localScale=size;return t;
        }
        public Exterior(CarXBinding source){
            link=source;debris=new Breakaway(link);hull=link.VisualBounds;
            root=Node("DriftFlight_Exterior",link.Body.transform);
            var b=hull;var c=b.center;var e=b.extents;
            var seat=CrewStation.For(link.Profile.Key);
            var red=Paint(new Color(6,.045f,.015f));var green=Paint(new Color(.03f,5,.61f));
            var clear=Paint(new Color(5,5.4f,6));var strip=Paint(new Color(.28f,1.8f,1.21f));
            var tip=new Vector3(e.x*.986f,seat?.TipY??c.y,seat?.TipZ??c.z);
            if(link.Profile.Rotor){
                float span=link.Profile.Key=="ah1s"?2.12f:link.Profile.Key=="mh6"?1.18f:link.Profile.Key=="ah6"?1.68f:3.49f;
                tip.x=span;tip.z=.2f;
            }
            // Anchor strobes and formation strips to real skin vertices rather than the centre of the bounding box.
            var bulb=Vector3.one*Mathf.Clamp(e.x*.015f,.084f,.145f);
            port=Shape(root,red,new Vector3(-tip.x,tip.y,tip.z),bulb);
            starboard=Shape(root,green,tip,bulb);
            Vector3 tail=new Vector3(0,c.y,b.min.z+.08f);
            if(link.Profile.Rotor)tail=new Vector3(0,link.Profile.Key=="mi24"?2.28f:link.Profile.Dimension<9?1.6f:2.27f,
                link.Profile.Key=="mi24"?-11.18f:link.Profile.Key=="ka52"?-8.54f:link.Profile.Dimension<9?-5.24f:-8.45f);
            white=Shape(root,clear,Surface(tail),bulb);
            var top=link.Profile.Rotor?tail+Vector3.up*.08f:new Vector3(0,c.y+e.y*.57f,c.z);
            top=Surface(top);
            beacon=Shape(root,red,top,bulb*1.4f);
            strobe=Shape(root,clear,top+Vector3.up*.05f,bulb*1.8f);
            float width=link.Profile.Rotor?.68f:Mathf.Min(.9f,e.x*.16f);
            var band=new Vector3(.039f,.044f,Mathf.Min(1,e.z*.19f));
            right=Shape(root,strip,Surface(new Vector3(width,c.y,c.z-e.z*.37f)),band);
            left=Shape(root,strip,Surface(new Vector3(-width,c.y,c.z-e.z*.37f)),band);
            var nose=link.FleetGeometry==null?new Vector3(0,-.83f,3.68f):link.FleetGeometry.Wheels[0]+Vector3.up*.35f;
            landing=Shape(root,clear,nose,bulb*1.3f);
            var mount=Node("Landing beam",landing);mount.localRotation=Quaternion.Euler(12,0,0);
            spot=mount.gameObject.AddComponent<Light>();spot.type=LightType.Spot;spot.range=93;spot.spotAngle=37;
            spot.color=new Color(1,.96f,.86f);spot.intensity=3400;spot.shadows=LightShadows.None;
            var ports=link.FleetGeometry?.Nozzles;
            firePoint=link.Profile.Rotor?new Vector3(0,.93f,-2):link.AircraftId==0?new Vector3(0,-.16f,-6.2f):
                ports!=null&&ports.Length>0?ports[0]:new Vector3(-e.x*.35f,c.y,c.z);
        }
        Vector3 Surface(Vector3 target){
            var best=target;float min=float.PositiveInfinity;
            void Check(MeshFilter filter){
                if(!filter||!filter.sharedMesh)return;
                var matrix=link.Body.transform.worldToLocalMatrix*filter.transform.localToWorldMatrix;
                var local=matrix.inverse.MultiplyPoint3x4(target);
                if(filter.sharedMesh.bounds.SqrDistance(local)>min)return;
                foreach(var v in filter.sharedMesh.vertices){
                    float d=(v-local).sqrMagnitude;
                    if(d<min){min=d;best=matrix.MultiplyPoint3x4(v);}
                }
            }
            if(link.FleetVisual!=null)foreach(var filter in link.FleetVisual.Hull)Check(filter);
            else Check(link.Aircraft.GetComponent<MeshFilter>());
            return best;
        }
        static void Active(Transform t,bool on){if(t&&t.gameObject.activeSelf!=on)t.gameObject.SetActive(on);}
        EngineFire plume;
        void Burn(bool burning,bool smoke){
            if(!smoke){plume?.Dispose();plume=null;return;}
            if(plume==null)plume=new EngineFire(root,firePoint);
            plume.Tick(burning);
        }
        void Warp(bool active){
            if(!active){Active(warpField,false);return;}
            if(!warpField){
                warpField=Node("Warp",root);var cyan=Paint(new Color(.37f,2.8f,4));var violet=Paint(new Color(1.32f,.69f,4));
                for(int i=0;i<38;i++)streak.Add(Shape(warpField,i%3==0?violet:cyan,Vector3.zero,Vector3.one));
            }
            Active(warpField,true);
            var v=link.Body.velocity;
            if(v.sqrMagnitude>4)warpField.rotation=Quaternion.LookRotation(v,Mathf.Abs(v.normalized.y)>.95f?link.Body.transform.forward:Vector3.up);
            float f=Mathf.InverseLerp(60,400,v.magnitude);
            for(int i=0;i<streak.Count;i++){
                float a=i*2.4f,r=6+i%7,age=Mathf.Repeat(i*.618f+Time.time*(1.8f+.11f*(i%7)),1);
                streak[i].localPosition=new Vector3(r*Mathf.Cos(a),r*Mathf.Sin(a),14-40*age);
                streak[i].localScale=new Vector3(.027f,.027f,1+f*7)*Mathf.Sin(age*Mathf.PI);
            }
        }
        public void Tick(int damage,int lights,bool warp,bool visible){
            int next=damage&14;
            if((Sections&~next)!=0){debris.Dispose();Sections=0;}
            for(int bit=2;bit<=8;bit*=2)if((next&bit)!=0&&(Sections&bit)==0){
                Sections|=bit;debris.Separate(bit,link.Body.velocity);
            }
            debris.Tick();Active(root,visible);if(!visible)return;
            bool nav=(lights&1)!=0,anti=(lights&2)!=0,formation=(lights&8)!=0;
            Active(port,nav&&(damage&2)==0);Active(starboard,nav&&(damage&4)==0);Active(white,nav&&(damage&8)==0);
            float p=Mathf.Repeat(Time.time,1.26f);
            Active(beacon,anti&&p<.29f);Active(strobe,anti&&(p>.59f&&p<.666f||p>.78f&&p<.846f));
            Active(left,formation);Active(right,formation);Active(landing,(lights&4)!=0);
            Burn((damage&1)!=0,(damage&17)!=0);Warp(warp);
        }
        public void Dispose(){
            plume?.Dispose();debris.Dispose();if(root)Object.Destroy(root.gameObject);
            foreach(var m in materials)if(m)Object.Destroy(m);materials.Clear();
        }
    }
}
