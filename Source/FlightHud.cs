using UnityEngine;
namespace DriftFlight.CarX {
    // Original, unobtrusive vector flight display. Distances and rates are game units.
    internal static class FlightHud {
        internal static void Line(Vector2 a,Vector2 b,float width,Color color){
            var old=GUI.matrix;var oldColor=GUI.color;var d=b-a;
            GUI.color=color;GUIUtility.RotateAroundPivot(Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg,a);
            GUI.DrawTexture(new Rect(a.x,a.y-width*.5f,d.magnitude,width),Texture2D.whiteTexture);
            GUI.matrix=old;GUI.color=oldColor;
        }
        internal static void Sight(Vector3 nose,Vector3 hit){
            float scale=Mathf.Clamp(Screen.height/1080f,.75f,1.6f);
            Vector2 center=new Vector2(nose.x,Screen.height-nose.y),aim=new Vector2(hit.x,Screen.height-hit.y);
            for(int pass=0;pass<2;pass++){
                float w=(pass==0?3.7f:1.8f)*scale;
                var shadow=new Color(0,0,0,.67f);
                if(nose.z>0)for(int i=0;i<4;i++){
                    Vector2 d=i==0?Vector2.left:i==1?Vector2.right:i==2?Vector2.up:Vector2.down;
                    Line(center+d*6*scale,center+d*14*scale,w,pass==0?shadow:new Color(.48f,1,.68f));
                }
                if(hit.z<=0)continue;
                var amber=pass==0?shadow:new Color(1,.75f,.23f);
                Vector2 prev=aim+Vector2.right*7*scale;
                for(int i=1;i<=24;i++){
                    float a=i*Mathf.PI/12;
                    var next=aim+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*7*scale;
                    Line(prev,next,w,amber);prev=next;
                }
                Line(aim-Vector2.right*scale,aim+Vector2.right*scale,w,amber);
            }
        }
        public static GUIStyle LoadStyle(GUIStyle source,float load){
            if(!FlightTuning.WarnG(load))return source;
            var style=new GUIStyle(source);
            style.normal.textColor=FlightTuning.ExcessiveG(load)?new Color(1,.14f,.09f):new Color(1,.72f,.12f);
            return style;
        }
        static void Box(Rect r,Color c){
            Line(new Vector2(r.x,r.y),new Vector2(r.xMax,r.y),1.4f,c);Line(new Vector2(r.x,r.yMax),new Vector2(r.xMax,r.yMax),1.4f,c);
            Line(new Vector2(r.x,r.y),new Vector2(r.x,r.yMax),1.4f,c);Line(new Vector2(r.xMax,r.y),new Vector2(r.xMax,r.yMax),1.4f,c);
        }
        static void Stores(AircraftProfile profile,ArcadeCombat combat,Rect altitude,float scale,GUIStyle style){
            if(!(profile.Countermeasures||profile.Ufo)||combat==null||!combat.Ready)return;
            float y=altitude.yMax+6*scale;
            var digits=new GUIStyle(style){alignment=TextAnchor.MiddleRight};
            var normal=style.normal.textColor;
            void Row(string label,int count,int capacity){
                int alert=WeaponReadout.Alert(count,capacity);
                var shade=alert==2?new Color(1,.16f,.09f):alert==1?new Color(1,.74f,.12f):normal;
                var left=new Rect(altitude.x,y,55*scale,23*scale);
                var right=new Rect(altitude.xMax-50*scale,y,50*scale,23*scale);
                string number=count.ToString();
                style.normal.textColor=digits.normal.textColor=new Color(0,0,0,.65f);
                left.y+=scale;right.y+=scale;
                GUI.Label(left,label,style);GUI.Label(right,number,digits);
                left.y-=scale;right.y-=scale;
                style.normal.textColor=digits.normal.textColor=shade;
                GUI.Label(left,label,style);GUI.Label(right,number,digits);
                y+=22*scale;
            }
            if(profile.Bomber)Row("BMB",combat.Bombs,WeaponReadout.BombsMax);
            else if(profile.Armed){
                if(profile.Rotor)Row("RKT",combat.Rockets,ArcadeInventory.RocketsMax);
                else Row("GUN",combat.Guns,ArcadeInventory.GunMax);
                Row("MSL",combat.Missiles,ArcadeInventory.MissilesMax);
            }
            if(profile.Ufo){
                Row("LSR",combat.Guns,ArcadeInventory.GunMax);
                Row("SHD",combat.Flares,ArcadeInventory.FlaresMax);
            }else Row("FLR",combat.Flares,ArcadeInventory.FlaresMax);
            style.normal.textColor=normal;
            if(profile.Armed){
                var mode=new GUIStyle(style){fontSize=Mathf.RoundToInt(14*scale)};
                GUI.Label(new Rect(altitude.x,y+2*scale,204*scale,22*scale),combat.Selector,mode);
            }
        }
        public static void Draw(FlightSession f,ArcadeCombat combat){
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
            GUI.Label(new Rect(left.x,left.yMax+3*scale,105*scale,25*scale),
                FlightTuning.FormatG(f.NormalG),LoadStyle(style,f.NormalG));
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
            Stores(f.Profile,combat,right,scale,style);
            if(!f.Profile.Armed){
                Line(center+new Vector2(-15*scale,0),center+new Vector2(-4*scale,0),2,c);Line(center+new Vector2(4*scale,0),center+new Vector2(15*scale,0),2,c);
                Line(center+new Vector2(0,-13*scale),center+new Vector2(0,-4*scale),2,c);
            }
            GUI.Label(new Rect(center.x-125*scale,center.y+135*scale,250*scale,30*scale),f.Engine.Ready?(f.Burner?"AB": (f.Profile.Hover?"COL ":"THR ")+(f.PowerCommand*100f).ToString("0")+"%")+"   "+(f.GearDown?"GEAR DN":"GEAR UP"):"ENGINE "+f.Engine.Mode.ToString().ToUpperInvariant(),style);
        }
    }
}
