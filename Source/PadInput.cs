using System;
using System.Collections;
using System.Reflection;
using KSL.API;
using UnityEngine;
namespace DriftFlight.CarX
{
    internal sealed partial class PadInput
    {
        public bool Enabled=false, InvertPitch, InvertRoll, InvertLookY, InvertCombinedThrottle;
        public float Deadzone=.16f, Sensitivity=1;
        // Raw Rewired IDs are device dependent. All are editable in the mod panel.
        readonly string[] axisNames={"Roll (right X)","Pitch (right Y)","Yaw (left X)","Left stick vertical (spare)","Throttle up","Throttle down"};
        readonly int[] axes={2,3,0,1,5,4};
        readonly string[] buttonNames={"Brake","Parking","Gear","Afterburner toggle","Hold for freelook with RS","Unassigned","Camera","Reset","Engine","Target / release","Missile / bomb / beam","Gun (hold)","Flares","Flight mode","Unused","Summon/remove air course"};
        readonly int[] buttons={0,1,2,3,5,-1,12,13,10,14,9,4,11,6,-1,-1};
        readonly bool[] held=new bool[16],pressed=new bool[16];
        readonly float[] values=new float[6];
        object device;
        MethodInfo getAxis,getButton;
        int axisCount,buttonCount;
        float[] neutral=Array.Empty<float>();
        public string Status="No controller";
        public bool Activity{get;private set;}
        public string Button(int i)=>Display(buttons[i],false);
        public string AxisName(int i)=>Display(axes[i],true);
        float nextScan;
        int lookHorizontal=-1,lookVertical=-1;
        float lookX,lookY;
        float Relative(int index)=>index>=0&&index<neutral.Length?Mathf.Clamp(ReadAxis(index)-neutral[index],-1,1):0;
        bool LookingWith(int slot)=>BumperLook&&(axes[slot]==lookHorizontal||axes[slot]==lookVertical);
        bool combo,modeHeld,zoomTap;
        public bool FindPressed{get;private set;}
        public bool ModePressed{get;private set;}
        public bool PlaneLightsPressed{get;private set;}
        public bool TakePlaneSwap()=>Layout==1&&Take(5);
        public bool TakePlaneBoost()=>Layout==1&&Take(3);
        bool Trigger(int i)=>axes[4]==axes[5]?values[4]*(InvertCombinedThrottle?-1:1)*(i==4?1:-1)>.28f:Mathf.Abs(values[i])>.28f;
        public bool Fire=>Layout!=0&&Trigger(4);
        public bool Zoom=>Layout==1&&Trigger(5);
        bool keyboardLook,bumperLook,chordConsumed;
        public bool BumperLook=>bumperLook;
        public bool Freelook=>keyboardLook||bumperLook;
        public void ToggleLook(){keyboardLook=!keyboardLook;}
        public void CenterLook(){keyboardLook=bumperLook=chordConsumed=false;lookX=lookY=0;}
        public float Roll=>LookingWith(0)?0:DriftFlight.FlightTuning.Axis(values[0]*(InvertRoll?-1:1),Deadzone,Sensitivity);
        // Standard axis +Y means up (nose down). Calibration/inversion accommodates hardware.
        public float Pitch=>LookingWith(1)?0:DriftFlight.FlightTuning.Axis(values[1]*(InvertPitch?1:-1),Deadzone,Sensitivity);
        public float LookX=>DriftFlight.FlightTuning.Axis(lookX,Deadzone,1);
        public float LookY=>DriftFlight.FlightTuning.Axis(lookY*(InvertLookY?-1:1),Deadzone,1);
        public float Throttle=>LookingWith(3)?0:Layout!=0?DriftFlight.FlightTuning.Axis(values[3],Deadzone,1):axes[4]>=0&&axes[4]==axes[5]?DriftFlight.FlightTuning.Axis(values[4]*(InvertCombinedThrottle?-1:1),.08f,1f):Mathf.Clamp01((Mathf.Abs(values[4])-.08f)/.92f)-Mathf.Clamp01((Mathf.Abs(values[5])-.08f)/.92f);
        public float Yaw=>LookingWith(2)?0:DriftFlight.FlightTuning.Axis(values[2],Deadzone,Sensitivity);
        public bool Brake=>held[0]&&!(Layout==2&&(held[9]||combo));public bool Burner=>held[3];public bool Gun=>Layout==0?held[11]:(Layout==1||Layout==3)&&Fire;public bool FlareHeld=>Layout>=2?Trigger(5):held[12];
        public bool Take(int i){bool p=pressed[i];pressed[i]=false;return p;}
        public void Load()
        {
            try{
                Enabled=Kino.Prefs.Get("v08_pad_enabled",true);
                InvertPitch=Kino.Prefs.Get("v08_pad_pitch",false);InvertRoll=Kino.Prefs.Get("v08_pad_roll",false);InvertLookY=Kino.Prefs.Get("v08_pad_look",false);InvertCombinedThrottle=Kino.Prefs.Get("v08_pad_combined",false);
                Deadzone=Mathf.Clamp(Kino.Prefs.Get("v08_pad_deadzone",.16f),.04f,.40f);Sensitivity=DriftFlight.FlightTuning.Sensitivity(Kino.Prefs.Get("v08_pad_sensitivity",1f));
                for(int i=0;i<axes.Length;i++)axes[i]=Kino.Prefs.Get("v08_axis_"+i,axes[i]);
                for(int i=0;i<buttons.Length;i++)buttons[i]=Kino.Prefs.Get("v08_button_"+i,buttons[i]);
                if(!Kino.Prefs.Get("v12_lock_migrated",false)){if(buttons[9]==8)buttons[9]=14;Kino.Prefs.Set("v12_lock_migrated",true);Kino.Prefs.Set("v08_button_9",buttons[9]);}
                buttons[14]=-1;
            }catch{}
        }
        void Save(){try{
            Kino.Prefs.Set("v08_pad_enabled",Enabled);Kino.Prefs.Set("v08_pad_pitch",InvertPitch);Kino.Prefs.Set("v08_pad_roll",InvertRoll);Kino.Prefs.Set("v08_pad_look",InvertLookY);Kino.Prefs.Set("v08_pad_combined",InvertCombinedThrottle);
            Kino.Prefs.Set("v08_pad_deadzone",Deadzone);Kino.Prefs.Set("v08_pad_sensitivity",Sensitivity);
            for(int i=0;i<axes.Length;i++)StoreSlot(true,i,axes[i]);
            for(int i=0;i<buttons.Length;i++)StoreSlot(false,i,buttons[i]);
        }catch{}}
        static object Get(object o,string name)=>o?.GetType().GetProperty(name)?.GetValue(o,null)??o?.GetType().GetField(name)?.GetValue(o);
        void Connect()
        {
            var input=Type.GetType("Rewired.ReInput, Rewired_Core",false);
            if(input==null)return;
            object controllers=input.GetProperty("controllers",BindingFlags.Public|BindingFlags.Static)?.GetValue(null,null);
            if(controllers==null)return;
            var joysticks=Get(controllers,"Joysticks") as IEnumerable;
            object first=null;
            if(joysticks!=null)foreach(object j in joysticks){if(first==null)first=j;if(IsSony(j)){first=j;break;}}
            if(ReferenceEquals(device,first))return;
            Cancel();device=first;
            if(device==null){Status="No controller";return;}
            Type t=device.GetType();
            getAxis=t.GetMethod("GetAxis",new[]{typeof(int)});getButton=t.GetMethod("GetButton",new[]{typeof(int)});
            axisCount=Convert.ToInt32(Get(device,"axisCount")??0);
            buttonCount=Convert.ToInt32(Get(device,"buttonCount")??0);
            if(getAxis==null||getButton==null||axisCount<=0)throw new InvalidOperationException("Rewired raw input API unavailable.");
            Status=(Get(device,"name")??"Controller").ToString()+" ("+axisCount+" axes, "+buttonCount+" buttons)";
            Profile();
            Recenter();
        }
        float ReadAxis(int i)=>i>=0&&i<axisCount?(float)getAxis.Invoke(device,new object[]{i}):0;
        bool ReadButton(int i)=>i>=0&&i<buttonCount&&(bool)getButton.Invoke(device,new object[]{i});
        void Recenter(){if(device==null)return;neutral=new float[axisCount];for(int i=0;i<axisCount;i++)neutral[i]=ReadAxis(i);}
        public void Poll(bool active,bool missilePlane=false)
        {
            Activity=FindPressed=ModePressed=PlaneLightsPressed=bumperLook=false;lookX=lookY=0;
            try{
                if(Time.unscaledTime>=nextScan){nextScan=Time.unscaledTime+1f;Connect();}
                if(!Kino.UI.IsVisible)Cancel();
                if(!Enabled||device==null){combo=modeHeld=zoomTap=false;Cancel();Array.Clear(values,0,values.Length);Array.Clear(held,0,held.Length);Array.Clear(pressed,0,pressed.Length);return;}
                Record();
                for(int i=0;i<axes.Length;i++)
                {
                    values[i]=active?Relative(axes[i]):0;
                }
                for(int i=0;i<buttons.Length;i++){
                    bool b=ReadButton(buttons[i]);pressed[i]=active&&b&&!held[i];held[i]=b;}
                if(!active)CenterLook();
                if(!held[4])chordConsumed=false;
                if(missilePlane&&Layout==1&&held[4]&&pressed[5]){
                    PlaneLightsPressed=chordConsumed=true;
                    pressed[5]=false;
                }
                if(Layout==2&&active){
                    bool both=held[10]&&held[4];
                    ModePressed=both&&!modeHeld;modeHeld=both;
                    if(both)chordConsumed=true;
                    // A shared LB/L1 is zoom on release unless both bumpers
                    // were used for firing mode, in either order.
                    if(buttons[14]==buttons[10]){
                        if(pressed[14])zoomTap=true;
                        if(both)zoomTap=false;
                        pressed[14]=!held[14]&&zoomTap;
                        if(!held[14])zoomTap=false;
                    }else zoomTap=false;
                    // Lock immediately on D-pad Left. Brake + lock previews.
                    FindPressed=pressed[9]&&held[0]&&!combo;
                    if(FindPressed)combo=true;
                    if(combo)pressed[9]=false;
                    if(!held[0]&&!held[9])combo=false;
                }else combo=modeHeld=zoomTap=false;
                bumperLook=active&&held[4]&&!chordConsumed;
                if(bumperLook){lookX=Relative(lookHorizontal);lookY=Relative(lookVertical);}
                if(!active)Array.Clear(pressed,0,pressed.Length);
                if(active){foreach(bool b in pressed)Activity|=b;Activity|=Mathf.Abs(Pitch)>.15f||Mathf.Abs(Roll)>.15f||Mathf.Abs(Yaw)>.15f||Mathf.Abs(Throttle)>.15f||bumperLook||Mathf.Abs(LookX)>.15f||Mathf.Abs(LookY)>.15f||Brake||Gun||Fire||Zoom||FlareHeld||ModePressed||FindPressed;}
            }catch(Exception e){device=null;Array.Clear(values,0,values.Length);Array.Clear(held,0,held.Length);Array.Clear(pressed,0,pressed.Length);Status="Controller unavailable: "+CarXBinding.Root(e);}
        }
        public void Draw(FlightKeys keys)
        {
            bool changed=Kino.UI.Toggle("Enable controller",ref Enabled);
            changed|=Kino.UI.Toggle("Invert controller pitch",ref InvertPitch);
            changed|=Kino.UI.Toggle("Invert controller roll",ref InvertRoll);
            changed|=Kino.UI.Toggle("Invert camera Y",ref InvertLookY);
            changed|=Kino.UI.Toggle("Invert shared trigger axis",ref InvertCombinedThrottle);
            changed|=Kino.UI.Slider(ref Deadzone,.04f,.4f,"Stick deadzone "+Deadzone.ToString("0.00"));
            changed|=Kino.UI.Slider(ref Sensitivity,DriftFlight.FlightTuning.SensitivityMin,DriftFlight.FlightTuning.SensitivityMax,"Stick sensitivity "+Sensitivity.ToString("0.00"));
            Kino.UI.Label(Status);
            if(device!=null&&Kino.UI.Button("Calibrate neutral (release all controls)")){try{Recenter();}catch{}}
            if(device!=null&&Enabled)DrawBindings(keys);
            if(changed)Save();
        }
    }
}
