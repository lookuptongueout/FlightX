using System;
using System.Collections;
using System.Collections.Generic;
using KSL.API;
using UnityEngine;
namespace DriftFlight.CarX {
    internal sealed partial class PadInput {
        bool sony,xbox;
        public int Layout{get;private set;}
        public void SelectLayout(int layout){
            if(Layout==layout)return;
            Cancel();CenterLook();feedback="";Layout=layout;
            Array.Clear(values,0,values.Length);Array.Clear(pressed,0,pressed.Length);
            Array.Clear(held,0,held.Length);
            combo=modeHeld=zoomTap=false;
            if(device!=null)Profile();
        }
        string Prefix=>Layout!=0?"fx185."+Layout+(sony?".ps.":".pad."):sony?"fx18.ps.":"v08_";
        bool Editable(bool axis,int i){
            if(axis)return Layout!=0||i!=3; // Classic power uses the triggers, leaving LS vertical free.
            return Layout==0?i!=5&&i!=14:Layout==1?i!=11&&i!=14:Layout==2?i!=12:i!=7&&i!=12;
        }
        // A controller can change its raw order between connection modes.
        // Restore by reported physical name before falling back to a numeric slot.
        void StoreSlot(bool axis,int action,int index){
            if(!Editable(axis,action))return;
            string key=Prefix+(axis?"axis_":"button_")+action;
            Kino.Prefs.Set(key,index);
            var names=axis?sticks:labels;
            if(sony)Kino.Prefs.Set(key+".name",index>=0&&index<names.Length?names[index]??"":"");
        }
        int LoadSlot(bool axis,int action,int fallback){
            string key=Prefix+(axis?"axis_":"button_")+action;
            int index=Kino.Prefs.Get(key,fallback);
            if(!sony||index<0)return index;
            string name=Kino.Prefs.Get(key+".name","");
            if(string.IsNullOrEmpty(name))return index;
            int found=Array.FindIndex(axis?sticks:labels,n=>!string.IsNullOrEmpty(n)&&Normalize(n)==Normalize(name));
            return found>=0?found:fallback;
        }
        string[] labels={},sticks={};
        int record=-1;
        bool axisMode,ready;
        string feedback="";
        static string DeviceName(object j)=>(Get(j,"name")+" "+Get(j,"hardwareName")+" "+Get(j,"hardwareIdentifier")).ToLowerInvariant();
        static bool IsSony(object j){
            var n=DeviceName(j);return n.Contains("dualsense")||n.Contains("dualshock")||n.Contains("playstation")||n.Contains("wireless controller")&&!n.Contains("xbox");
        }
        static string Normalize(string s)=>s.ToLowerInvariant().Replace(" ","").Replace("-","").Replace("_","").Replace("button","").Replace("axis","");
        string[] Names(bool axis){
            var a=new string[axis?axisCount:buttonCount];
            var list=Get(device,axis?"AxisElementIdentifiers":"ButtonElementIdentifiers") as IEnumerable;
            int i=0;
            if(list!=null)foreach(var element in list){
                if(i>=a.Length)break;
                var n=(Get(element,"name")??"").ToString();
                a[i++]=int.TryParse(Normalize(n),out _)?"":n;
            }
            return a;
        }
        string Display(int id,bool axis){
            if(id<0)return "Unassigned";
            var a=axis?sticks:labels;
            if(device==null||id>=a.Length)return "Unavailable";
            if(!string.IsNullOrWhiteSpace(a[id]))return a[id].Replace("Left Stick","LS").Replace("Right Stick","RS");
            return (axis?"Axis ":"Button ")+(id+1);
        }
        void Profile(bool reset=false){
            sony=IsSony(device);
            xbox=DeviceName(device).Contains("xbox")||DeviceName(device).Contains("xinput");
            labels=Names(false);sticks=Names(true);
            if(sony||xbox){
                var fallback=sony?new[]{"Square","Cross","Circle","Triangle","L1","R1","L2","R2","Create","Options","L3","R3","PS","Touchpad","D-pad Up","D-pad Right","D-pad Down","D-pad Left"}:
                    (buttonCount>=15?new[]{"A","B","X","Y","LB","RB","View","Menu","Guide","LS click","RS click","D-pad Up","D-pad Right","D-pad Down","D-pad Left"}:
                    new[]{"A","B","X","Y","LB","RB","View","Menu","LS click","RS click","D-pad Up","D-pad Right","D-pad Down","D-pad Left"});
                var analog=sony?new[]{"Left Stick X","Left Stick Y","Right Stick X","L2","R2","Right Stick Y"}:new[]{"Left Stick X","Left Stick Y","Right Stick X","Right Stick Y","LT","RT"};
                foreach(var pair in new[]{(labels,fallback),(sticks,analog)})
                    for(int i=0;i<Math.Min(pair.Item1.Length,pair.Item2.Length);i++)
                        if(string.IsNullOrWhiteSpace(pair.Item1[i]))pair.Item1[i]=pair.Item2[i];
            }
            int Find(string[] set,string variants,int fallback){
                foreach(var name in variants.Split('|')){
                    int n=Array.FindIndex(set,v=>!string.IsNullOrEmpty(v)&&Normalize(v)==Normalize(name));
                    if(n>=0)return n;
                }
                return fallback<set.Length?fallback:-1;
            }
            string[] analogNames={"Right Stick X|Right Stick Horizontal","Right Stick Y|Right Stick Vertical","Left Stick X|Left Stick Horizontal","Left Stick Y|Left Stick Vertical","R2|Right Trigger|RT","L2|Left Trigger|LT"};
            int[] standard={2,3,0,1,5,4};
            int[] defaults=new int[axes.Length];
            for(int i=0;i<axes.Length;i++){
                defaults[i]=sony||xbox?Find(sticks,analogNames[i],standard[i]):standard[i];
                axes[i]=!Editable(true,i)?-1:reset?defaults[i]:LoadSlot(true,i,defaults[i]);
            }
            lookHorizontal=defaults[0];lookVertical=defaults[1];
            // 1.8.5 saved the whole pad on any change, including deadzone changes. Only migrate an exact old default stick quartet.
            if(Layout==1&&!Kino.Prefs.Get(Prefix+"rightCyclic",false)){
                bool old=true;
                for(int i=0;i<4;i++)old&=axes[i]==defaults[i^2]&&axes[i]>=0;
                if(old)for(int i=0;i<4;i++){axes[i]=defaults[i];StoreSlot(true,i,axes[i]);}
                Kino.Prefs.Set(Prefix+"rightCyclic",true);
            }
            int[] raw={0,1,2,3,5,-1,12,13,10,14,9,4,11,6,-1,-1};
            // Shared positional defaults. Resolve the current controller's actual Rewired order.
            string[] desired={"Cross|A|X","Circle|B","Square|X","Triangle|Y","R1|RB|Right Bumper|Right Shoulder","","D-pad Right","D-pad Down","R3|RS click|Right Stick|Right Stick Press|Right Stick Click","D-pad Left|Hat Left|POV Left","L3|LS click|Left Stick|Left Stick Press|Left Stick Click","L1|LB|Left Bumper|Left Shoulder","D-pad Up","Create|Share|Create Share|View|Back","","Options|Menu|Start"};
            if(Layout==1){
                desired[5]=desired[12];desired[12]=desired[11];desired[11]="";
                raw[5]=11;raw[12]=4;
            }else if(Layout==2){
                // Reset has no helicopter pad binding. Use its slot for next target.
                desired[6]+="|Hat Right|POV Right";
                desired[7]=desired[10];desired[10]=desired[14]=desired[11];
                desired[11]=desired[12];desired[12]="";
                desired[5]=desired[3];desired[3]="D-pad Down";
                raw=new[]{0,1,2,13,5,3,12,9,10,14,4,11,-1,6,4,7};
            }else if(Layout==3){
                desired[14]=desired[8];desired[8]=desired[6];desired[6]=desired[9];
                desired[9]=desired[10];desired[10]=desired[11];desired[11]=desired[12];
                desired[5]=desired[3];desired[3]=desired[7];desired[7]=desired[12]="";
                raw=new[]{0,1,2,13,5,3,14,-1,12,9,4,11,-1,6,10,7};
            }
            bool updateHeli=Layout==2&&!reset&&!Kino.Prefs.Get(Prefix+"heli1832",false);
            int[] heliDefaults=updateHeli?new int[buttons.Length]:null;
            bool migrate=Layout==0&&sony&&!Kino.Prefs.Get("fx181.ps.layout",false);
            for(int i=0;i<buttons.Length;i++){
                if(!Editable(false,i)){buttons[i]=-1;continue;}
                int def=Layout>0&&desired[i]==""?-1:sony||xbox?Find(labels,desired[i],sony?-1:raw[i]):raw[i];
                if(updateHeli)heliDefaults[i]=def;
                int prior=reset?def:LoadSlot(false,i,def);
                if(migrate&&!reset){
                    int old=i==6?Find(labels,"D-pad Up",-1):i==12?Find(labels,"D-pad Right",-1):i==8?Find(labels,desired[10],-1):i==10?Find(labels,desired[8],-1):-2;
                    if(prior==old)prior=def;
                }
                buttons[i]=prior;
            }
            if(updateHeli){
                // Older versions saved every button even on a sensitivity change.
                // Move only the original camera/engine/lock/zoom combination.
                bool old=buttons[6]==heliDefaults[9]&&buttons[8]==heliDefaults[6]&&
                    buttons[9]==heliDefaults[7]&&buttons[14]==heliDefaults[8];
                if(old){
                    foreach(int i in new[]{6,8,9,14})buttons[i]=heliDefaults[i];
                    for(int i=0;i<buttons.Length;i++)
                        if(i!=10&&i!=14&&buttons[i]==buttons[14])buttons[14]=-1;
                    foreach(int i in new[]{6,8,9,14})StoreSlot(false,i,buttons[i]);
                }
                // A custom layout may already use the stick click. Never give
                // one press two actions or silently move a custom binding.
                for(int i=0;i<buttons.Length;i++)
                    if(i!=7&&buttons[i]==buttons[7])buttons[7]=-1;
                if(buttons[7]!=heliDefaults[7])StoreSlot(false,7,buttons[7]);
            }
            if(Layout==2&&(updateHeli||reset))Kino.Prefs.Set(Prefix+"heli1832",true);
            if(reset||migrate){Save();if(Layout==0&&sony)Kino.Prefs.Set("fx181.ps.layout",true);}
        }
        public void Cancel(){record=-1;ready=false;}
        string ActionName(bool axis,int i){
            if(Layout==0)return (axis?axisNames:buttonNames)[i];
            if(axis&&Layout==3&&i>=4)return i==4?"Twin lasers":"Barrier shield";
            if(axis)return i==0?"Roll":i==1?"Pitch":i==2?"Yaw":i==3?(Layout==1?"Throttle":"Collective"):i==4?"Fire":Layout==1?"Sight zoom":"Flares";
            if(Layout==1){
                if(i==3)return "Switch gun / missile (other planes: boost)";
                if(i==5)return "Afterburner (+ freelook: lights) / other planes: lights";
                if(i==9)return "Lock / clear target or toggle bomb bay";
                if(i==10)return "Next target or release bombs";
            }
            if(Layout==2&&i==7)return "Next lock target";
            if(Layout==2&&i==9)return "Lock / clear target (+ brake: find)";
            if(Layout>=2&&i==11)return "Lights";
            if(Layout>=2){
                if(i==3)return "Autohover";
                if(i==5)return Layout==3?"Warp":"Swap weapon";
                if(i==10)return Layout==3?"Beam":"Firing mode (+ freelook)";
                if(i==14)return "Sight zoom";
            }
            return buttonNames[i];
        }
        void Record(){
            if(record<0)return;
            if(Input.GetKeyDown(KeyCode.Escape)){Cancel();return;}
            int candidate=-1;
            if(axisMode){
                for(int i=0;i<axisCount;i++)if(Mathf.Abs(ReadAxis(i)-neutral[i])>.52f){candidate=i;break;}
            }else for(int i=0;i<buttonCount;i++)if(ReadButton(i)){candidate=i;break;}
            if(candidate<0){ready=true;return;}
            if(!ready)return;
            var slots=axisMode?axes:buttons;
            int other=Array.IndexOf(slots,candidate);
            bool sharedZoomMode=Layout==2&&!axisMode&&((other==10&&record==14)||(other==14&&record==10));
            if(other>=0&&other!=record&&!sharedZoomMode&&!(axisMode&&other>=4&&record>=4)){
                feedback="Already used by "+ActionName(axisMode,other)+". Clear that binding first.";
                ready=false;return;
            }
            slots[record]=candidate;Save();feedback="Saved "+Display(candidate,axisMode);Cancel();
        }
        void DrawBindings(FlightKeys keys){
            if(Kino.UI.Button("Restore matching controller defaults")){Cancel();Profile(true);feedback="Controller defaults restored";}
            if(record>=0){
                Kino.UI.Label(ActionName(axisMode,record)+" — "+(axisMode?"Move a stick or trigger":"Press a button")+" · Esc to cancel");
                if(Kino.UI.Button("Clear this binding")){(axisMode?axes:buttons)[record]=-1;Save();Cancel();}
                if(Kino.UI.Button("Cancel"))Cancel();
            }
            if(feedback.Length>0)Kino.UI.Label(feedback);
            void Row(bool axis,int i){
                string label=ActionName(axis,i)+"   ["+(axis?AxisName(i):Button(i))+"]   Rebind";
                if(Kino.UI.Button(label)){keys.Cancel();record=i;axisMode=axis;ready=false;feedback="";}
            }
            for(int i=0;i<axes.Length;i++)if(Editable(true,i))Row(true,i);
            for(int i=0;i<buttons.Length;i++)if(Editable(false,i))Row(false,i);
        }
    }
}
