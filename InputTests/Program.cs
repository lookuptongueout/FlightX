// Offline behavioral tests with synthetic Rewired descriptors and a small UI test double.
using DriftFlight.CarX;
using KSL.API;
using UnityEngine;
void Check(bool ok,string label){if(!ok)throw new Exception(label);Console.WriteLine("PASS: "+label);}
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
Kino.UI.Next="Landing gear";keys.Draw(pad);Time.frameCount++;Input.key=KeyCode.I;keys.Tick(false);
Check(keys.Recording&&keys.Name(KeyCode.G)=="G","Keyboard conflict keeps capture open");
Input.key=KeyCode.Escape;keys.Tick(false);Check(!keys.Recording,"Escape cancels capture");
Kino.UI.Next="Landing gear";keys.Draw(pad);Time.frameCount++;Input.key=KeyCode.T;keys.Tick(false);
Check(keys.Name(KeyCode.G)=="T"&&fired==0,"Rebind while menu is open does not actuate gear");
Kino.UI.IsVisible=false;keys.Tick(true);Check(fired==1,"Rebound key invokes assigned action");
Kino.Input.bound[KeyCode.G]();Check(fired==1,"Original binding is inactive after reassignment");
var reloaded=new FlightKeys();reloaded.Bind(KeyCode.G,()=>{},"Gear",ActionType.Pressed);
Check(reloaded.Name(KeyCode.G)=="T","Keyboard binding survives reload");
Kino.Input.current[(int)KeyCode.I].Keys=new[]{KeyCode.LeftShift,KeyCode.I};
Check(keys.Name(KeyCode.I)=="Shift+I","Live Kino combination is shown on guide");
Kino.Input.current[(int)KeyCode.G].Keys=new[]{KeyCode.LeftShift,KeyCode.G};
Check(keys.Name(KeyCode.G)=="T","Guide displays active FlightX override");
Kino.Input.current[(int)KeyCode.I].Keys=Array.Empty<KeyCode>();
Check(keys.Name(KeyCode.I)=="Unbound","Cleared Kino binding reflected immediately");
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
    public void TestDevice(Device d){
        device=d;Enabled=true;buttonCount=d.button.Length;axisCount=d.axis.Length;
        getAxis=typeof(Device).GetMethod("GetAxis");getButton=typeof(Device).GetMethod("GetButton");
        Profile();Recenter();
    }
 }
}
namespace UnityEngine {
 public enum KeyCode {None,G,T,I,Escape,F9,LeftControl,LeftShift,Mouse0}
 public static class Mathf {public static float Abs(float v)=>Math.Abs(v);public static float Clamp(float v,float a,float b)=>Math.Clamp(v,a,b);public static float Clamp01(float v)=>Math.Clamp(v,0,1);}
 public static class Time{public static float unscaledTime=1;public static int frameCount;}
 public static class Input{public static KeyCode key;public static bool anyKeyDown=>key!=KeyCode.None;public static bool GetKeyDown(KeyCode k)=>key==k;public static bool GetKey(KeyCode k)=>key==k;}
}
namespace KSL.API {
 public enum ActionType{Pressed,Hold}
 public static class Kino{
  public static class Prefs{
   static readonly Dictionary<string,object> data=new();
   public static T Get<T>(string key,T fallback)=>data.TryGetValue(key,out var v)?(T)v:fallback;
   public static void Set<T>(string key,T value)=>data[key]=value;
  }
  public static class Input{public static Dictionary<KeyCode,Action> bound=new();public class BindInfo{public KeyCode[] Keys;}
  public static readonly Dictionary<int,BindInfo> current=new();
  public static BindInfo GetBind(int id)=>current[id];
  public static int Bind(KeyCode key,Action a,string label,ActionType t){bound[key]=a;current[(int)key]=new(){Keys=new[]{key}};return (int)key;}}
  public static class UI{
   public static bool IsVisible;public static string Next;
   public static bool Button(string label){if(Next!=null&&label.StartsWith(Next)){Next=null;return true;}return false;}
   public static bool Toggle(string s,ref bool b)=>false;
   public static bool Slider(ref float f,float min,float max,string label)=>false;
   public static void Label(string label){}
  }
 }
}
