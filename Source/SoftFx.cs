using System;
using System.Collections.Generic;
using UnityEngine;
namespace DriftFlight.CarX {
    // Project world-space samples using the active view. Unity's alpha-blended GUI
    // path does not depend on transparent HDRP material variants surviving stripping.
    internal static class SoftFx {
        internal static readonly List<Action> Draws=new List<Action>();
        internal static Camera Cam;
        static Texture2D falloff,mist,fire,plume,soot;
        static Texture2D Texture(int type){
            int w=type==0?512:192,h=type==0?96:192;
            var map=new Texture2D(w,h,TextureFormat.RGBA32,false);
            var pixels=new Color[w*h];
            for(int y=0;y<h;y++)for(int x=0;x<w;x++){
                FxField.Sample(type,x/(w-1f),y/(h-1f),out float r,out float g,out float b,out float a);
                pixels[y*w+x]=new Color(r,g,b,a);
            }
            map.SetPixels(pixels);map.wrapMode=TextureWrapMode.Clamp;map.Apply(false,true);return map;
        }
        public static void Jet(Vector3 p,Vector3 tail,float radius,float alpha){
            var a=Cam.WorldToScreenPoint(p);var b=Cam.WorldToScreenPoint(tail);
            if(a.z<.2f||b.z<.2f)return;
            var delta=new Vector2(b.x-a.x,a.y-b.y);
            float width=radius*2.68f*focal/a.z;
            if(delta.magnitude<width*.52f)return;
            var pivot=new Vector2(a.x,Screen.height-a.y);
            var original=GUI.matrix;
            try{
                GUIUtility.RotateAroundPivot(Mathf.Atan2(delta.y,delta.x)*Mathf.Rad2Deg,pivot);
                GUI.color=new Color(1,1,1,alpha);
                GUI.DrawTexture(new Rect(pivot.x,pivot.y-width*.5f,delta.magnitude,width),plume,ScaleMode.StretchToFill,true);
            }finally{GUI.matrix=original;}
        }
        static float focal;
        static int budget;
        public static void Draw(){
            if(Event.current.type!=EventType.Repaint||Draws.Count==0)return;
            Cam=Camera.main;if(!Cam)return;
            if(!falloff){falloff=EffectTextures.Create("soft");mist=EffectTextures.Create("smoke");fire=Texture(1);plume=Texture(0);soot=Texture(2);}
            focal=.5f*Screen.height/Mathf.Tan(Cam.fieldOfView*.5f*Mathf.Deg2Rad);
            var saved=GUI.color;
            budget=2600;
            try{for(int i=0;i<Draws.Count&&budget>0;i++)Draws[i]();}
            finally{GUI.color=saved;Cam=null;}
        }
        public static void Clear(){
            Draws.Clear();
            foreach(var t in new[]{falloff,mist,fire,plume,soot})if(t)UnityEngine.Object.Destroy(t);
            falloff=mist=fire=soot=plume=null;
        }
        public static bool Visible(Vector3 point,float margin=0){
            var d=point-Cam.transform.position;
            if(d.sqrMagnitude>1200*1200||Vector3.Dot(d,Cam.transform.forward)<0)return false;
            if(Physics.Raycast(Cam.transform.position,d.normalized,out RaycastHit hit,d.magnitude-margin,~0,QueryTriggerInteraction.Ignore)&&!hit.rigidbody)return false;
            return true;
        }
        public static void Puff(Vector3 p,float diameter,Color col,int type=0,bool flip=false){
            if(budget==0||col.a<.003f)return;
            var v=Cam.WorldToScreenPoint(p);if(v.z<.25f)return;
            float size=Mathf.Clamp(focal*diameter/v.z,.9f,Screen.height*1.6f);
            float x=v.x-size*.5f,y=Screen.height-v.y-size*.5f;
            if(x>Screen.width||x+size<0||y>Screen.height||y+size<0)return;
            GUI.color=col;budget--;
            var tex=type==1?mist:type==2?fire:type==3?soot:falloff;
            GUI.DrawTextureWithTexCoords(new Rect(x,y,size,size),tex,flip?new Rect(1,0,-1,1):new Rect(0,0,1,1),true);
        }
        public static void Ring(Vector3 center,Quaternion rot,float radius,Color color,int count){
            for(int i=0;i<count;i++){
                float a=i*6.2831853f/count;
                Puff(center+rot*new Vector3(Mathf.Cos(a),Mathf.Sin(a),0)*radius,15f*radius/count,color);
            }
        }
    }
}
