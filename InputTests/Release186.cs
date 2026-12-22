using DriftFlight;
using DriftFlight.CarX;
using KSL.API;
using UnityEngine;
using UnityEngine.Networking;

static class Release186 {
    public static void Run(Action<bool,string> check){
        check(FlightTuning.VisionStep(0,4,5)==0&&FlightTuning.VisionStep(0,-9,5)==0,"Clear at four G and during negative G");
        float peak=0;
        for(int i=0;i<50;i++)peak=FlightTuning.VisionStep(peak,8,.02f);
        check(peak>.7f&&peak<.75f&&FlightTuning.VisionStep(peak,30,10)<=.75f,"High G gradual onset and hard opacity limit");
        check(FlightTuning.VisionStep(0,6,4)>.37f&&FlightTuning.VisionStep(0,6,4)<.38f,"Half strength at six G");
        check(FlightTuning.VisionStep(peak,1,1)<.01f,"Recover peripheral vision");
        check(FlightTuning.PeripheralMask(.35f,0)==0&&FlightTuning.PeripheralMask(0,0)==0&&FlightTuning.PeripheralMask(1,-1)==1,"Clear center and full corner mask");
        var cursor=new FlightCursor();
        Cursor.visible=true;Cursor.lockState=CursorLockMode.Confined;
        check(cursor.Capture()&&!cursor.Capture()&&!Cursor.visible&&Cursor.lockState==CursorLockMode.Locked,"Hide and capture cursor once");
        cursor.Release();check(Cursor.visible&&Cursor.lockState==CursorLockMode.Confined,"Restore cursor");
        cursor.Capture();Cursor.lockState=CursorLockMode.None;cursor.Release();
        check(Cursor.lockState==CursorLockMode.None,"Respect lock change by menu");
        var mouse=new MousePilot();var flight=new FlightSession();
        var t=flight.FlightBody.transform;
        mouse.Move(t,90/1.4f,0,1);
        check(Vector3.Angle(mouse.Heading,Vector3.right)<.1,"Aim ninety degrees off nose");
        var view=mouse.Chase(t.rotation,.016f);
        check(Vector3.Angle(view*Vector3.forward,mouse.Heading)<=20.3,"Keep wide command within camera view");
        for(int i=0;i<60;i++)view=mouse.Chase(t.rotation,.016f);
        check(Vector3.Angle(view*Vector3.forward,Vector3.right)<.15,"Camera follows circle with stationary aircraft");
        mouse.RecordView(view,75);mouse.Move(t,90/1.4f,0,1);
        float pitch=0,roll=0,yaw=0;mouse.Apply(flight,ref pitch,ref roll,ref yaw);
        check(Vector3.Angle(mouse.Heading,Vector3.forward)>179&&yaw>0&&yaw<.5&&roll>.9,"Bank into an astern command with limited yaw");
        mouse.Reset();mouse.RecordView(Quaternion.AngleAxis(90,Vector3.forward),75);
        mouse.Move(t,30/1.4f,0,1);
        check(mouse.Heading.y>.49f,"Mouse right follows banked screen right");
        mouse.Reset();mouse.Move(t,0,110/1.4f,1);
        for(int i=0;i<90;i++)view=mouse.Chase(t.rotation,.016f);
        check(Vector3.Angle(view*Vector3.forward,mouse.Heading)<.1&&mouse.Heading.z<0,"Pitch through vertical");
        mouse.Clear();
        for(int i=0;i<100;i++)view=mouse.Chase(t.rotation,.016f);
        check(Quaternion.Angle(view,t.rotation)<.3,"Ease back to aircraft after mouse override");
        foreach(float angle in new[]{0f,165f,180f,195f}){
            t.rotation=Quaternion.AngleAxis(angle,Vector3.forward);
            foreach(var (x,y) in new[]{(1,0),(-1,0),(0,1),(0,-1)}){
                mouse.Reset();mouse.LevelChase=true;
                var level=mouse.Chase(t.rotation,.016f);
                mouse.RecordView(level,75);
                mouse.Move(t,x*6,y*6,1);
                pitch=roll=yaw=0;
                mouse.Apply(flight,ref pitch,ref roll,ref yaw);
                var intended=level*new Vector3(x,y,0);
                var steering=t.right*yaw+t.up*pitch;
                check(Vector3.Dot(level*Vector3.up,Vector3.up)>.99f&&Vector3.Dot(steering,intended)>.1f&&Vector3.Dot(mouse.Heading,intended)>.1f,"Screen and steering agree at roll "+angle+" input "+x+","+y);
                if(angle==180&&y!=0)check(Math.Abs(roll)<.01,"Inverted vertical command avoids forced roll");
            }
        }
        check(FlightTuning.MouseGain(1,42)<.74f&&FlightTuning.MouseGain(1,75)==1.4f,"Scale mouse gain for sight zoom");
        check(ReleaseRules.Parse("v1.8.10")>ReleaseRules.Current&&ReleaseRules.Parse("1.8.5")<ReleaseRules.Current,"Compare versions numerically");
        check(ReleaseRules.Parse("v1.8.8-beta")==null&&ReleaseRules.Parse("http://other")==null&&ReleaseRules.Parse(null)==null,"Reject unknown release tags");
        long now=DateTime.UtcNow.Ticks;
        check(!ReleaseRules.Due(now-1,now)&&ReleaseRules.Due(now-TimeSpan.TicksPerDay,now),"Daily check interval");
        var checker=new UpdateChecker();checker.Load();checker.Tick(true);
        check(UnityWebRequest.Last==null,"Defer automatic requests in flight");
        checker.Tick(false);var req=UnityWebRequest.Last;
        check(req!=null&&req.timeout==10&&req.redirectLimit==0,"Automatic check enabled with timeout");
        req.downloadHandler.text="{\"tag_name\":\"v1.8.10\"}";req.isDone=true;
        checker.Tick(false);checker.Draw();
        check(Kino.UI.LastLabel=="FlightX 1.8.10 available"&&req.disposed,"Offer newer release");
        checker=new UpdateChecker();checker.Load();checker.Tick(false);checker.Draw();
        check(UnityWebRequest.Last==req&&Kino.UI.LastLabel=="FlightX 1.8.10 available","Persist latest result across restarts");
        Kino.UI.Next="Check for updates";checker.Draw();req=UnityWebRequest.Last;
        req.responseCode=403;req.isDone=true;checker.Tick(false);checker.Draw();
        check(req.disposed&&Kino.UI.LastLabel.StartsWith("Could not check"),"Handle HTTP failure");
        Time.realtimeSinceStartup+=31;Kino.UI.Next="Check for updates";checker.Draw();req=UnityWebRequest.Last;
        req.downloadHandler.text="{\"tag_name\":\"v1.8.8\"}";req.isDone=true;checker.Tick(false);checker.Draw();
        check(Kino.UI.LastLabel=="Up to date","Latest version label");
        Kino.Prefs.Set("fx186.updates.daily",false);Kino.Prefs.Set("fx186.updates.time","0");
        checker=new UpdateChecker();checker.Load();checker.Tick(false);
        check(UnityWebRequest.Last==req,"Disabled daily checks do not access network");
    }
}

namespace UnityEngine {
    public enum CursorLockMode { None,Confined,Locked }
    public static class Cursor { public static bool visible;public static CursorLockMode lockState; }
    public static class Application { public static void OpenURL(string url)=>throw new Exception("Unexpected browser launch"); }
    public static class JsonUtility {
        public static T FromJson<T>(string data)=>System.Text.Json.JsonSerializer.Deserialize<T>(data,new System.Text.Json.JsonSerializerOptions{IncludeFields=true});
    }
}
namespace UnityEngine.Networking {
    public class UnityWebRequest {
        public static UnityWebRequest Last;
        public static UnityWebRequest Get(string url)=>Last=new UnityWebRequest();
        public int timeout,redirectLimit,responseCode=200;
        public string text;
        public UnityWebRequest downloadHandler=>this;
        public bool isDone,disposed;
        public ulong downloadedBytes;
        public enum Result { Success }
        public Result result;
        public void SetRequestHeader(string name,string value){}
        public void SendWebRequest(){}
        public void Abort(){}
        public void Dispose(){disposed=true;}
    }
}
