using System;
using System.Collections.Generic;
using UnityEngine;
using UObject=UnityEngine.Object;
namespace DriftFlight.CarX
{
    internal sealed class VaporFx : IDisposable
    {
        public static void SetTint(Material m,Color color){foreach(string key in new[]{"_UnlitColor","_BaseColor","_Color","_EmissiveColor"})if(m.HasProperty(key))m.SetColor(key,color);}
        public static Material GlowMaterial(Color color,bool transparent)
        {
            // Prefer the actual render pipeline shader; never fall back to an opaque
            // unlit material for particles. HDRP may strip transparent variants.
            var shader=Shader.Find("HDRP/Unlit");
            if(!shader||!shader.isSupported)shader=Shader.Find("Sprites/Default");
            if(!shader||!shader.isSupported||!transparent&&shader.name=="Sprites/Default")shader=transparent?null:Shader.Find("Unlit/Color");
            if(!shader||!shader.isSupported)return null;
            Material template=null;
            if(transparent&&shader.name=="HDRP/Unlit"){
                // Reuse the game's established transparent HDRP keyword/pass setup
                // if a compatible loaded material exists.
                foreach(var candidate in Resources.FindObjectsOfTypeAll<Material>()){
                    if(!candidate||candidate.shader!=shader||!candidate.HasProperty("_SurfaceType")||candidate.GetFloat("_SurfaceType")<.5f)continue;
                    if(!candidate.HasProperty("_UnlitColorMap")||candidate.renderQueue<2900)continue;
                    template=candidate;break;
                }
            }
            var m=template?new Material(template):new Material(shader);
            SetTint(m,color);
            if(transparent){
                if(shader.name=="HDRP/Unlit"){
                    if(!m.HasProperty("_SurfaceType")||!m.HasProperty("_UnlitColorMap")||!m.HasProperty("_SrcBlend")||!m.HasProperty("_DstBlend")){UObject.Destroy(m);return null;}
                    m.SetFloat("_SurfaceType",1);
                    if(m.HasProperty("_RenderQueueType"))m.SetFloat("_RenderQueueType",4);
                    if(m.HasProperty("_BlendMode"))m.SetFloat("_BlendMode",0);
                    bool validated=template!=null;
                    foreach(var a in AppDomain.CurrentDomain.GetAssemblies())try{
                        var t=a.GetType("UnityEngine.Rendering.HighDefinition.HDMaterial",false);
                        var validate=t?.GetMethod("ValidateMaterial",new[]{typeof(Material)});
                        if(validate!=null){var result=validate.Invoke(null,new object[]{m});validated=!(result is bool ok)||ok;if(validated)break;}
                    }catch{}
                    // Set blend/depth state after validation, which can overwrite it.
                    m.SetInt("_SrcBlend",1); // HDRP alpha mode outputs premultiplied RGB
                    m.SetInt("_DstBlend",10);
                    if(m.HasProperty("_AlphaSrcBlend"))m.SetInt("_AlphaSrcBlend",1);
                    if(m.HasProperty("_AlphaDstBlend"))m.SetInt("_AlphaDstBlend",10);
                    if(m.HasProperty("_ZWrite"))m.SetInt("_ZWrite",0);
                    if(m.HasProperty("_TransparentZWrite"))m.SetInt("_TransparentZWrite",0);
                    if(m.HasProperty("_TransparentCullMode"))m.SetInt("_TransparentCullMode",0);
                    if(m.HasProperty("_CullMode"))m.SetInt("_CullMode",0);
                    if(m.HasProperty("_AlphaCutoffEnable"))m.SetFloat("_AlphaCutoffEnable",0);
                    if(m.HasProperty("_DoubleSidedEnable"))m.SetFloat("_DoubleSidedEnable",1);
                    m.SetShaderPassEnabled("TransparentDepthPrepass",false);
                    m.SetShaderPassEnabled("TransparentDepthPostpass",false);
                    m.SetShaderPassEnabled("DepthOnly",false);
                    m.SetShaderPassEnabled("MotionVectors",false);
                    m.DisableKeyword("_ALPHATEST_ON");m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");m.EnableKeyword("_BLENDMODE_ALPHA");
                    m.DisableKeyword("_BLENDMODE_ADD");m.DisableKeyword("_BLENDMODE_PRE_MULTIPLY");
                    m.renderQueue=3000;
                    if(!validated){ // fail closed: the fallback must not display a flat solid card
                        UObject.Destroy(m);
                        var fallback=Shader.Find("Sprites/Default");
                        if(!fallback||!fallback.isSupported)return null;
                        m=new Material(fallback);SetTint(m,color);
                    }
                }else if(shader.name!="Sprites/Default"){UObject.Destroy(m);return null;}
                m.SetOverrideTag("RenderType","Transparent");m.renderQueue=3000;
            }
            return m;
        }
        sealed class Path {
            public Transform tip;
            public bool wide;
            public readonly List<(Vector3 p,float time,float amount)> points=new List<(Vector3,float,float)>();
        }
        readonly List<Path> trails=new List<Path>();
        float intensity;
        public void Build(CarXBinding link){
            SoftFx.Draws.Add(Paint);
            var b=link.VisualBounds;
            var seat=CrewStation.For(link.Profile.Key);if(seat==null)return;
            foreach(float side in new[]{-1f,1f}){
                var tip=new Vector3(b.center.x+side*b.extents.x*.972f,seat.TipY,seat.TipZ);
                Add(tip,false);
                Add(new Vector3(b.center.x+side*b.extents.x*.30f,seat.TipY+.22f,Mathf.Lerp(seat.TipZ,seat.Z,.42f)),true);
                void Add(Vector3 pos,bool wide){
                    var go=new GameObject(wide?"Wing condensation":"Wingtip vortex");
                    go.transform.SetParent(link.Body.transform,false);go.transform.localPosition=pos;
                    if(!wide&&link.FleetVisual!=null){
                        float best=1f;Transform anchor=null;
                        foreach(var m in link.FleetVisual.Motions)if(m.Track.Channel==3){
                            var mesh=m.Transform.GetComponentInChildren<MeshRenderer>();
                            if(!mesh)continue;
                            float gap=mesh.bounds.SqrDistance(go.transform.position);
                            if(gap<best){best=gap;anchor=m.Transform;}
                        }
                        if(anchor)go.transform.SetParent(anchor,true);
                    }
                    trails.Add(new Path{tip=go.transform,wide=wide});
                }
            }
        }
        public void Set(bool on,float strength){
            intensity=Mathf.MoveTowards(intensity,on?Mathf.Clamp01(strength):0,Time.deltaTime*4);
            foreach(var path in trails){
                if(!path.tip)continue;
                var pts=path.points;float now=Time.time;
                float life=path.wide?.09f:.58f;
                while(pts.Count>0&&now-pts[0].time>life)pts.RemoveAt(0);
                if(intensity<.05f)continue;
                var p=path.tip.position;
                if(pts.Count>0){
                    float gap=(pts[pts.Count-1].p-p).magnitude;
                    if(gap>10)pts.Clear();else if(gap<.22f)continue;
                }
                if(pts.Count>=44)pts.RemoveAt(0);
                pts.Add((p,now,intensity));
            }
        }
        void Paint(){
            foreach(var path in trails){
                var pts=path.points;
                if(!path.tip||pts.Count==0||!SoftFx.Visible(path.tip.position))continue;
                float life=path.wide?.09f:.58f;
                for(int i=pts.Count-1;i>=0;i--){
                    var sample=pts[i];
                    float u=Mathf.Clamp01((Time.time-sample.time)/life);
                    float fade=(1-u)*sample.amount;
                    var end=i==pts.Count-1?sample.p:pts[i+1].p;
                    float d=path.wide?2.35f+.5f*u:.25f+.61f*u;
                    int steps=Mathf.Clamp(Mathf.CeilToInt((end-sample.p).magnitude/(d*.32f)),1,13);
                    for(int k=0;k<steps;k++){
                        var pos=Vector3.Lerp(sample.p,end,k/(float)steps);
                        SoftFx.Puff(pos,d,new Color(.86f,.93f,1,fade*(path.wide?.13f:.40f)),path.wide?1:0);
                    }
                }
            }
        }
        public void Clear(){intensity=0;foreach(var t in trails)t.points.Clear();}
        public void Dispose(){
            SoftFx.Draws.Remove(Paint);
            foreach(var t in trails)if(t.tip)UObject.Destroy(t.tip.gameObject);
            trails.Clear();
        }
    }
}
