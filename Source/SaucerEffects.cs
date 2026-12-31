using System;
using System.Collections.Generic;
using UnityEngine;

namespace DriftFlight.CarX {
    // World-space samples use the same transparent pass as exhaust and flares.
    internal sealed class SaucerEffects : IDisposable {
        struct Pulse {
            public Rigidbody Source;
            public Vector3 From,Right,End;
            public float Start;
            public bool Hit;
        }
        struct Field {
            public float Until,Impact;
            public Vector3 Normal;
        }
        readonly List<Pulse> rays=new List<Pulse>();
        readonly Dictionary<Rigidbody,Field> fields=new Dictionary<Rigidbody,Field>();
        readonly List<Rigidbody> expired=new List<Rigidbody>();
        public SaucerEffects(){SoftFx.Draws.Add(Draw);}
        public void Clear(){rays.Clear();fields.Clear();}
        public void Dispose(){SoftFx.Draws.Remove(Draw);Clear();}
        public void Beam(Rigidbody source,Vector3 from,Vector3 right,Vector3 end,bool hit){
            var beam=new Pulse{Source=source,From=source.transform.InverseTransformPoint(from),Right=right,End=end,Start=Time.time,Hit=hit};
            for(int i=0;i<rays.Count;i++)if(rays[i].Source==source){rays[i]=beam;return;}
            if(rays.Count<72)rays.Add(beam);
        }
        public void Shield(Rigidbody body,float seconds){
            if(!body)return;
            if(!fields.TryGetValue(body,out var field))field.Impact=-5;
            field.Until=Time.time+seconds;fields[body]=field;
        }
        public void Ripple(Rigidbody body,Vector3 point){
            if(!body||!fields.TryGetValue(body,out var f))return;
            f.Normal=(point-body.position).normalized;
            if(f.Normal.sqrMagnitude<.01f)f.Normal=Vector3.up;
            f.Impact=Time.time;fields[body]=f;
        }
        void Draw(){
            var camera=SoftFx.Cam;
            for(int i=rays.Count-1;i>=0;i--){
                var p=rays[i];float age=Time.time-p.Start;
                if(!p.Source||age>.17f){rays.RemoveAt(i);continue;}
                p.From=p.Source.transform.TransformPoint(p.From);p.Right=p.Source.transform.right;
                float alpha=Mathf.Clamp01((.17f-age)/.045f);
                if(!SoftFx.Visible(p.From,1))continue;
                for(int side=-1;side<=1;side+=2){
                    var a=camera.WorldToScreenPoint(p.From+p.Right*(side*1.85f));
                    var b=camera.WorldToScreenPoint(p.End);
                    if(a.z<.2f||b.z<.2f)continue;
                    var start=new Vector2(a.x,Screen.height-a.y);
                    var end=new Vector2(b.x,Screen.height-b.y);
                    float size=Mathf.Clamp(Screen.height*.07f/a.z,1,6);
                    GUI.color=Color.white;
                    FlightHud.Line(start,end,4*size,new Color(.2f,.35f,1,.19f*alpha));
                    FlightHud.Line(start,end,1.8f*size,new Color(0,1,1,.66f*alpha));
                    FlightHud.Line(start,end,size,new Color(.87f,1,1,alpha));
                }
                if(p.Hit&&SoftFx.Visible(p.End,.5f)){
                    SoftFx.Puff(p.End,3+age*16,new Color(.65f,.17f,1,alpha));
                    SoftFx.Puff(p.End,1.3f,new Color(.86f,1,1,alpha));
                }
            }
            expired.Clear();
            foreach(var item in fields){
                var body=item.Key;var field=item.Value;
                if(!body||field.Until<=Time.time){expired.Add(body);continue;}
                var pos=body.transform.position;
                var sight=pos-camera.transform.position;
                if(sight.sqrMagnitude<40||!SoftFx.Visible(pos,6))continue;
                float alpha=Mathf.Clamp01((field.Until-Time.time)*5);
                var plane=Quaternion.LookRotation(sight);
                SoftFx.Puff(pos,15,new Color(.27f,.35f,1,.23f*alpha));
                SoftFx.Ring(pos,plane,6.1f,new Color(.2f,.67f,1,.58f*alpha),88);
                SoftFx.Ring(pos,plane,6.22f,new Color(.51f,.21f,1,.45f*alpha),68);
                for(int j=0;j<3;j++){
                    float a=Time.time*2.2f+j*2.0944f;
                    SoftFx.Ring(pos+Vector3.up*(6.1f*Mathf.Sin(a)),Quaternion.Euler(90,0,0),
                        6.1f*Mathf.Abs(Mathf.Cos(a)),new Color(.4f,.42f,1,.20f*alpha),44);
                }
                float arc=(Time.time-field.Impact)*5;
                if(arc>=0&&arc<1.6f)SoftFx.Ring(pos+field.Normal*(6.1f*Mathf.Cos(arc)),
                    Quaternion.LookRotation(field.Normal),6.1f*Mathf.Sin(arc),new Color(.55f,.95f,1,1-arc/1.6f),60);
            }
            foreach(var b in expired)fields.Remove(b);
        }
    }
}
