using UnityEngine;
namespace DriftFlight.CarX {
    // Original, unobtrusive vector flight display. Distances and rates are game units.
    internal static class FlightHud {
        static void Line(Vector2 a,Vector2 b,float width,Color color){
            var old=GUI.matrix;var oldColor=GUI.color;var d=b-a;
            GUI.color=color;GUIUtility.RotateAroundPivot(Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg,a);
            GUI.DrawTexture(new Rect(a.x,a.y-width*.5f,d.magnitude,width),Texture2D.whiteTexture);
            GUI.matrix=old;GUI.color=oldColor;
        }
        static void Box(Rect r,Color c){
            Line(new Vector2(r.x,r.y),new Vector2(r.xMax,r.y),1.4f,c);Line(new Vector2(r.x,r.yMax),new Vector2(r.xMax,r.yMax),1.4f,c);
            Line(new Vector2(r.x,r.y),new Vector2(r.x,r.yMax),1.4f,c);Line(new Vector2(r.xMax,r.y),new Vector2(r.xMax,r.yMax),1.4f,c);
        }
        public static void Draw(FlightSession f){
            var cam=Camera.main;if(!cam||!f.FlightBody)return;
            float scale=Mathf.Clamp(Screen.height/1080f,.62f,1.5f);
            var c=new Color(.38f,1f,.56f,.91f);
            var style=new GUIStyle(GUI.skin.label){fontSize=Mathf.RoundToInt(17*scale),normal={textColor=c}};
            var center=new Vector2(Screen.width*.5f,Screen.height*.45f);
            var t=f.FlightBody.transform;
            float heading=Mathf.Repeat(Mathf.Atan2(t.forward.x,t.forward.z)*Mathf.Rad2Deg,360);
            var hudOrientation=cam.transform;
            float pitch=Mathf.Asin(Mathf.Clamp(hudOrientation.forward.y,-1f,1f))*Mathf.Rad2Deg;
            float roll=Vector3.SignedAngle(Vector3.ProjectOnPlane(Vector3.up,hudOrientation.forward),hudOrientation.up,hudOrientation.forward);
            float width=390*scale;
            var left=new Rect(center.x-width*.5f-60*scale,center.y-13*scale,82*scale,26*scale);
            var right=new Rect(center.x+width*.5f-22*scale,center.y-13*scale,102*scale,26*scale);
            Box(left,c);Box(right,c);
            GUI.Label(left,f.Speed.ToString("0"),style);GUI.Label(right,f.Altitude>=0?f.Altitude.ToString("0"):"---",style);
            GUI.Label(new Rect(left.x,left.y-23*scale,left.width,21*scale),"KM/H",style);GUI.Label(new Rect(right.x,right.y-23*scale,right.width,21*scale),"M AGL",style);
            var head=new Rect(center.x-37*scale,center.y-165*scale,74*scale,26*scale);Box(head,c);GUI.Label(head,heading.ToString("000")+"°",style);
            for(int step=-3;step<=3;step++){
                float x=center.x+step*42*scale;float yy=head.y-8*scale;Line(new Vector2(x,yy-7*scale),new Vector2(x,yy),1.2f,c);
            }
            // Pitch ticks rotate with the actual aircraft bank, independent of the world camera.
            var matrix=GUI.matrix;GUIUtility.RotateAroundPivot(roll,center);
            for(int i=-60;i<=60;i+=10){
                float d=(pitch-i)*5.3f*scale;if(Mathf.Abs(d)>99*scale)continue;
                float y=center.y+d;float inner=24*scale,outer=(i==0?110:75)*scale;
                Line(new Vector2(center.x-outer,y),new Vector2(center.x-inner,y),1.3f,c);
                Line(new Vector2(center.x+inner,y),new Vector2(center.x+outer,y),1.3f,c);
                if(i!=0){GUI.Label(new Rect(center.x-outer-34*scale,y-10*scale,32*scale,20*scale),i.ToString(),style);GUI.Label(new Rect(center.x+outer+2*scale,y-10*scale,32*scale,20*scale),i.ToString(),style);}
            }
            GUI.matrix=matrix;
            Line(center+new Vector2(-15*scale,0),center+new Vector2(-4*scale,0),2,c);Line(center+new Vector2(4*scale,0),center+new Vector2(15*scale,0),2,c);
            Line(center+new Vector2(0,-13*scale),center+new Vector2(0,-4*scale),2,c);
            GUI.Label(new Rect(center.x-125*scale,center.y+135*scale,250*scale,30*scale),f.Engine.Ready?(f.Burner?"AB": "THR "+(f.Engine.Throttle*100f).ToString("0")+"%")+"   "+(f.GearDown?"GEAR DN":"GEAR UP"):"ENGINE "+f.Engine.Mode.ToString().ToUpperInvariant(),style);
        }
    }
}
