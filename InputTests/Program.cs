// Offline behavioral tests with synthetic Rewired descriptors and a small UI test double.
using DriftFlight.CarX;
using KSL.API;
using UnityEngine;
void Check(bool ok,string label){if(!ok)throw new Exception(label);Console.WriteLine("PASS: "+label);}
SpectatorTests.Run(Check);
SuspendedDriverTests.Run(Check);
var pad=new PadInput();var keys=new FlightKeys();
var ps=new Device{name="DualSense™ Wireless Controller"};
pad.TestDevice(ps);
Check(pad.Button(8)=="R3"&&pad.Button(10)=="L3","DualSense engine R3 and weapon L3");
Check(pad.Button(6)=="D-pad Right"&&pad.Button(12)=="D-pad Up","DualSense camera and flares directions");
Check(pad.Button(0)=="Cross"&&pad.Button(3)=="Triangle"&&pad.Button(2)=="Square","DualSense face names");
Check(pad.Button(4)=="R1"&&pad.Button(9)=="D-pad Left","DualSense shoulder and D-pad");
Check(pad.AxisName(4)=="R2"&&pad.AxisName(5)=="L2","DualSense separate triggers");
ps.axis[4]=1;pad.Poll(true);Check(pad.Throttle>.98,"Full climb on R2");ps.axis[4]=0;
ps.button[1]=true;pad.Poll(true);Check(pad.Brake,"Physical Cross brakes");ps.button[1]=false;
Kino.UI.IsVisible=true;Kino.UI.Next="Gear   [";pad.Draw(keys);pad.Poll(false);
ps.button[1]=true;pad.Poll(false);Check(pad.Button(2)=="Square","Reject conflicting controller assignment");
ps.button[1]=false;pad.Poll(false);ps.button[13]=true;pad.Poll(false);
Check(pad.Button(2)=="Touchpad","Press-to-bind records a free controller button");
ps.button[13]=false;pad.TestDevice(new Device{name="Xbox Controller"});
Check(pad.Button(8)=="RS click"&&pad.Button(10)=="LS click","Xbox engine RS and weapon LS");
Check(pad.Button(6)=="D-pad Right"&&pad.Button(12)=="D-pad Up","Xbox camera and flares directions");
Check(pad.Button(2)=="X"&&pad.Button(4)=="RB","Xbox layout isolated from PlayStation profile");
pad.TestDevice(ps);Check(pad.Button(2)=="Touchpad","PlayStation mapping persists after device switch");
var named=new Device{name="DualSense Wireless Controller",ButtonElementIdentifiers=new[]{new Element("Triangle"),new Element("Circle"),new Element("Cross"),new Element("Square")}};
pad.TestDevice(named);named.button[2]=true;pad.Poll(true);
Check(pad.Brake&&pad.Button(0)=="Cross","Reported device descriptor overrides fallback layout");
int fired=0;
keys.Bind(KeyCode.G,()=>fired++,"Landing gear",ActionType.Pressed);
keys.Bind(KeyCode.I,()=>{},"Engine",ActionType.Pressed);
keys.RegisterLayouts();
Kino.UI.Next="Landing gear";keys.Draw(pad);Time.frameCount++;Input.key=KeyCode.I;keys.Tick(false);
Check(keys.Recording&&keys.Name(KeyCode.G)=="G","Keyboard conflict keeps capture open");
Input.key=KeyCode.Escape;keys.Tick(false);Check(!keys.Recording,"Escape cancels capture");
Kino.UI.Next="Landing gear";keys.Draw(pad);Time.frameCount++;Input.key=KeyCode.T;keys.Tick(false);
Check(keys.Name(KeyCode.G)=="T"&&fired==0,"Rebind while menu is open does not actuate gear");
Kino.UI.IsVisible=false;keys.Tick(true);Check(fired==1,"Rebound key invokes assigned action");
Kino.Input.bound[KeyCode.G]();Check(fired==1,"Original binding is inactive after reassignment");
var reloaded=new FlightKeys();reloaded.Bind(KeyCode.G,()=>{},"Gear",ActionType.Pressed);
Check(reloaded.Name(KeyCode.G)=="T","Keyboard binding survives reload");
Kino.Input.Row(0,"Engine").Keys=new[]{KeyCode.LeftShift,KeyCode.I};
keys.Tick(false);
Check(keys.Name(KeyCode.I)=="Shift+I","Live Kino combination is shown on guide");
Kino.Input.Row(0,"Landing gear").Keys=new[]{KeyCode.LeftShift,KeyCode.G};
Check(keys.Name(KeyCode.G)=="T","Guide displays active FlightX override");
Kino.Input.Row(0,"Engine").Keys=Array.Empty<KeyCode>();
keys.Tick(false);
Check(keys.Name(KeyCode.I)=="I","Empty Kino entry restores the standard engine key");
var xbox=new Device{name="Xbox Controller"};
pad.TestDevice(xbox);
for(int i=0;i<4;i++)Kino.Prefs.Set("fx185.1.pad.axis_"+i,i);
pad.SelectLayout(1);
Check(pad.AxisName(0)=="RS X"&&pad.AxisName(1)=="RS Y"&&pad.AxisName(2)=="LS X"&&pad.AxisName(3)=="LS Y","Migrate saved 1.8.5 plane sticks");
Check(pad.Button(8)=="RS click"&&pad.Button(12)=="LB"&&pad.Button(9)=="D-pad Left","Plane engine, flares, target");
xbox.axis[2]=1;xbox.axis[3]=1;xbox.axis[1]=1;xbox.axis[5]=1;
pad.Poll(true);Check(pad.Roll>.95&&pad.Pitch<-.95&&pad.Throttle>.95&&pad.Yaw==0&&pad.Gun&&!pad.Zoom,"Plane RS flight, LS throttle, RT cannon");
xbox.button[5]=true;xbox.axis[0]=1;
foreach(int layout in new[]{1,2,3}){
    pad.SelectLayout(layout);pad.Poll(true);
    Check(pad.Freelook&&pad.LookX>.95&&pad.LookY>.95&&pad.Pitch==0&&pad.Roll==0,"RB and physical RS look without attitude input "+layout);
    Check(pad.Yaw>.95&&pad.Throttle>.95,"LS stays active in freelook "+layout);
}
xbox.button[5]=false;pad.Poll(true);
Check(!pad.Freelook&&pad.Roll>.95&&pad.Pitch<-.95,"Release RB instantly restores cyclic");
pad.ToggleLook();pad.Poll(true);
Check(pad.Freelook&&!pad.BumperLook&&pad.Roll>.95,"Keyboard toggle does not take over the right stick");
pad.ToggleLook();
Array.Clear(xbox.axis);pad.SelectLayout(2);
Check(pad.Button(8)=="RS click"&&pad.Button(14)=="LB"&&pad.Button(6)=="D-pad Right"&&pad.Button(3)=="D-pad Down","Independent helicopter engine, zoom, hover");
xbox.axis[0]=1;xbox.axis[1]=1;xbox.axis[3]=1;xbox.axis[4]=1;
pad.Poll(true);Check(pad.Yaw>.95&&pad.Pitch<-.95&&pad.Throttle>.95&&pad.FlareHeld&&!pad.Fire,"Helicopter pedals, cyclic, collective and left trigger");
Array.Clear(xbox.axis);xbox.button[9]=true;pad.Poll(true);Check(pad.Take(7)&&!pad.Take(9),"LS click cycles helicopter target");
xbox.button[9]=false;xbox.button[0]=xbox.button[14]=true;pad.Poll(true);Check(pad.FindPressed&&!pad.Brake&&!pad.Take(9),"A plus D-pad Left previews without braking");
xbox.button[0]=xbox.button[14]=false;pad.Poll(true);Check(!pad.Take(9),"Find consumes lock");
xbox.button[14]=true;pad.Poll(true);Check(pad.Take(9)&&!pad.Take(9),"D-pad Left locks immediately");
xbox.button[14]=false;pad.Poll(true);xbox.button[4]=true;pad.Poll(true);Check(!pad.Take(14),"Wait for zoom tap release");
xbox.button[4]=false;pad.Poll(true);Check(pad.Take(14)&&!pad.Take(14),"LB alone toggles zoom once");
xbox.button[4]=xbox.button[5]=true;pad.Poll(true);Check(pad.ModePressed&&!pad.Freelook,"LB plus RB changes mode once");
pad.Poll(true);Check(!pad.ModePressed,"Holding both bumpers does not repeat");
xbox.button[4]=false;pad.Poll(true);
Check(!pad.Freelook,"Releasing LB first cannot start freelook");
xbox.button[4]=xbox.button[5]=false;pad.Poll(true);
Check(!pad.Freelook,"Firing mode chord leaves freelook off");
xbox.button[5]=true;pad.Poll(true);xbox.button[4]=true;pad.Poll(true);
xbox.button[4]=xbox.button[5]=false;pad.Poll(true);
Check(!pad.Freelook,"Staggered bumper chord consumes toggle");
pad.SelectLayout(3);Check(pad.Button(5)=="Y"&&pad.Button(10)=="LB","Saucer warp and beam");
foreach(int layout in new[]{2,3}){
    pad.SelectLayout(layout);
    foreach(float value in new[]{1f,0f,-1f,0f}){
        xbox.axis[1]=value;
        pad.Poll(true);
        Check(Math.Abs(pad.Throttle-value)<.001f,"Collective axis and recenter "+layout+" "+value);
    }
}
pad.TestDevice(ps);pad.SelectLayout(1);
Check(pad.AxisName(0)=="RS X"&&pad.AxisName(1)=="RS Y"&&pad.AxisName(2)=="LS X"&&pad.AxisName(3)=="LS Y","DualSense right stick pitch and roll");
ps.button[5]=true;ps.axis[2]=1;ps.axis[5]=-1;pad.Poll(true);
Check(pad.Freelook&&pad.LookX>.95&&pad.LookY<-.95&&pad.Pitch==0&&pad.Roll==0,"DualSense R1 plus RS");
ps.button[5]=false;pad.Poll(true);Check(!pad.Freelook&&pad.Roll>.95,"Release R1 restores controls");Array.Clear(ps.axis);
pad.SelectLayout(2);
Kino.Prefs.Set("fx185.1.ps.axis_0",0);Kino.Prefs.Set("fx185.1.ps.axis_2",2);
Kino.Prefs.Set("fx185.1.ps.rightCyclic",false);
pad.SelectLayout(1);
Check(pad.AxisName(0)=="LS X"&&pad.AxisName(1)=="RS Y"&&pad.AxisName(2)=="RS X","Keep customized stick axes");
pad.SelectLayout(2);
Check(pad.Button(14)=="L1"&&pad.Button(9)=="D-pad Left"&&pad.Button(7)=="L3"&&pad.Button(8)=="R3"&&pad.Button(6)=="D-pad Right"&&pad.AxisName(4)=="R2","DualSense matches helicopter positions");
pad.SelectLayout(0);Check(pad.Button(2)=="Touchpad","Custom classic layout retained");
keys.Bind(KeyCode.UpArrow,()=>{},"Pitch down",ActionType.Hold);
keys.Bind(KeyCode.J,()=>{},"Fire",ActionType.Hold);
int menus=0;
keys.Bind(KeyCode.F6,()=>menus++,"Flight menu",ActionType.Pressed);
foreach(int mode in new[]{1,2,4,3}){
    keys.SelectLayout(mode);Input.key=KeyCode.F6;keys.Tick(true);keys.Tick(false,true);
    Input.key=KeyCode.T;keys.Tick(false,true);
}
Check(menus==8,"Flight menu opens and closes across all modern layouts");
int discHolds=0;
keys.Bind(KeyCode.H,()=>discHolds++,"Saucer autohover",ActionType.Pressed);
Input.key=KeyCode.H;
foreach(int mode in new[]{1,2,4,3}){keys.SelectLayout(mode);keys.Tick(true);}
Check(discHolds==1,"Dedicated saucer autohover only in saucer layout");
Input.key=KeyCode.None;
keys.Bind(KeyCode.W,()=>{},"Power",ActionType.Hold);
keys.Bind(KeyCode.S,()=>{},"Down",ActionType.Hold);
foreach(int mode in new[]{2,3,4}){
    keys.SelectLayout(mode);
    foreach(var k in new[]{KeyCode.W,KeyCode.None,KeyCode.S,KeyCode.None}){
        Input.key=k;
        float command=DriftFlight.FlightTuning.CollectiveInput(keys.Held(KeyCode.W),keys.Held(KeyCode.S),0f);
        Check(command==(k==KeyCode.W?1f:k==KeyCode.S?-1f:0f),"Collective press and immediate release "+mode+" "+k);
    }
}
keys.SelectLayout(1);Check(keys.Name(KeyCode.J)=="LMB"&&keys.Name(KeyCode.UpArrow)=="W"&&keys.Name(KeyCode.W)=="Shift","Mouse aim defaults");
keys.SelectLayout(2);Check(keys.Name(KeyCode.J)=="J"&&keys.Name(KeyCode.W)=="W","Independent keyboard defaults");
keys.SelectLayout(0);Check(keys.Name(KeyCode.G)=="T","Custom legacy keyboard retained");
int centers=0;
keys.Bind(KeyCode.Mouse2,()=>{centers++;pad.CenterLook();},"Center camera",ActionType.Pressed);
keys.Bind(KeyCode.C,pad.ToggleLook,"Freelook",ActionType.Pressed);
keys.SelectLayout(1);Input.key=KeyCode.C;keys.Tick(true);
Input.key=KeyCode.None;keys.Tick(true);Check(pad.Freelook,"C toggles freelook until next press");
Input.key=KeyCode.Mouse2;keys.Tick(true);
Check(!pad.Freelook&&centers==1&&keys.Name(KeyCode.Mouse2)=="MMB","Middle click centers and leaves freelook");
keys.SelectLayout(0);keys.Tick(true);Check(centers==2,"Center works in classic layout");
Input.key=KeyCode.None;
Release186.Run(Check);
Release187.Run(Check);
Release188.Run(Check);
BindingTests.Run(Check);
DriftFlightMod.CheckControls(Check);
class Device{
 public string name;
 public float[] axis=new float[6];public bool[] button=new bool[18];
 public float GetAxis(int i)=>axis[i];public bool GetButton(int i)=>button[i];
 public Element[] ButtonElementIdentifiers=Array.Empty<Element>();
}
record Element(string name);
namespace DriftFlight.CarX {
 internal static class CarXBinding{public static string Root(Exception e)=>e.Message;}
 internal sealed partial class PadInput {
    public int TestSlot(bool axis,int slot)=>(axis?axes:buttons)[slot];
    public void TestDevice(Device d){
        device=d;Enabled=true;buttonCount=d.button.Length;axisCount=d.axis.Length;
        getAxis=typeof(Device).GetMethod("GetAxis");getButton=typeof(Device).GetMethod("GetButton");
        Profile();Recenter();
    }
 }
}
namespace UnityEngine {
 public enum KeyCode {None,G,T,I,Escape,F6,F9,LeftControl,LeftShift,UpArrow,DownArrow,LeftArrow,RightArrow,W,S,A,D,H,J,K,L,X,Q,E,N,Space,LeftAlt,Z,C,F10,P,R,V,F8,B,F5,F7,U,Mouse0,Mouse1,Mouse2,Mouse3,Mouse4,Mouse5,Mouse6,Tab}
 public static partial class Mathf {public static float Abs(float v)=>Math.Abs(v);public static float Clamp(float v,float a,float b)=>Math.Clamp(v,a,b);public static float Clamp01(float v)=>Math.Clamp(v,0,1);}
 public static class Time{public static float realtimeSinceStartup=1,unscaledTime=1;public static int frameCount;}
 public static class Input{public static KeyCode key,modifier;public static bool anyKeyDown=>key!=KeyCode.None;public static bool GetKeyDown(KeyCode k)=>key==k;public static bool GetKey(KeyCode k)=>key==k||modifier!=KeyCode.None&&modifier==k;}
}
namespace KSL.API {
 public enum Group {Single,HLeft,HMiddle,HRight}
 public enum ActionType{Pressed,Hold}
 public static class Kino{
  public static class Prefs{
   static readonly Dictionary<string,object> data=new();
   public static void Clear()=>data.Clear();
   public static T Get<T>(string key,T fallback)=>data.TryGetValue(key,out var v)?(T)v:fallback;
   public static void Set<T>(string key,T value)=>data[key]=value;
  }
  public static class Input{public static Dictionary<KeyCode,Action> bound=new();public class BindInfo{public KeyCode[] Keys;}
  public static readonly Dictionary<int,BindInfo> current=new();
  public static BindInfo GetBind(int id)=>current[id];
  public static readonly Dictionary<string,int> ids=new();
  public static BindInfo Row(int layout,string action){
    string group=layout==3?"UFO":layout==4||layout==2?"Helicopter":"Plane";
    return current[ids["FlightX: "+group+" | "+action]];
  }
  public static int Bind(KeyCode key,Action a,string label,ActionType t){
    int id=current.Count+1;bound[key]=a;ids[label]=id;current[id]=new(){Keys=new[]{key}};return id;
  }}
  public static class UI{
   public static bool IsVisible;public static string Next,LastLabel;
   public static List<string> Rows;
   public static readonly List<string> Items=new();
   public static void BeginHorizontal(){}
   public static readonly Stack<(Action draw,Action close,string title)> Contexts=new();
   public static void PushContext(Action draw,Action close,string title)=>Contexts.Push((draw,close,title));
   public static void PopContext()=>Contexts.Pop().close?.Invoke();
   public static readonly List<int> RowEnds=new();
   public static void EndHorizontal()=>RowEnds.Add(Items.Count);
   public static void GroupLabel(string title)=>Items.Add(title);
   public static void Hyperlink(string title,string url)=>Items.Add(title);
   public static bool Button(string label,Group group=Group.Single,bool active=false){Items.Add(label);if(label.EndsWith("   Rebind"))Rows?.Add(label);if(Next!=null&&label.StartsWith(Next)){Next=null;return true;}return false;}
   public static bool Toggle(string s,ref bool b){Items.Add(s);if(Next!=s)return false;Next=null;b=!b;return true;}
   public static bool Slider(ref float f,float min,float max,string label){Items.Add(label);return false;}
   public static void Label(string label){LastLabel=label;}
  }
 }
}
