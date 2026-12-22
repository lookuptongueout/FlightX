using System;
using KSL.API;
using UnityEngine;
using UnityEngine.Networking;

namespace DriftFlight.CarX {
    internal sealed class UpdateChecker {
        const string Endpoint="https://api.github.com/repos/lookuptongueout/FlightX/releases/latest";
        const string Page="https://github.com/lookuptongueout/FlightX/releases/latest";
        const string Pref="fx186.updates.";
        [Serializable] sealed class Release {
            public string tag_name="";
            public bool draft=false,prerelease=false;
        }
        UnityWebRequest request;
        bool daily=true,available;
        long last;
        float nextPoll,nextManual;
        string status="";
        public void Load(){
            try{
                daily=Kino.Prefs.Get(Pref+"daily",true);
                long.TryParse(Kino.Prefs.Get(Pref+"time","0"),out last);
                string cache=Kino.Prefs.Get(Pref+"version","");
                if(cache!="")Show(cache);
            }catch{}
        }
        void Show(string tag){
            var version=ReleaseRules.Parse(tag);
            if(version==null)throw new FormatException();
            available=version>ReleaseRules.Current;
            status=available?"FlightX "+version+" available":"Up to date";
        }
        void Begin(){
            if(request!=null||Time.realtimeSinceStartup<nextManual)return;
            nextManual=Time.realtimeSinceStartup+30;
            last=DateTime.UtcNow.Ticks;
            try{
                Kino.Prefs.Set(Pref+"time",last.ToString());
                Kino.Prefs.Set(Pref+"version","");
                request=UnityWebRequest.Get(Endpoint);
                request.timeout=10;request.redirectLimit=0;
                request.SetRequestHeader("Accept","application/vnd.github+json");
                request.SetRequestHeader("User-Agent","FlightX-Update-Checker");
                request.SendWebRequest();
                status="Checking GitHub…";available=false;
            }catch{Fail();}
        }
        void Fail(){
            status="Could not check GitHub. Try again later.";
            available=false;Close();
        }
        public void Close(){
            if(request==null)return;
            var old=request;request=null;
            try{if(!old.isDone)old.Abort();old.Dispose();}catch{}
        }
        public void Tick(bool inFlight){
            if(request==null){
                if(inFlight||!daily||Time.realtimeSinceStartup<nextPoll)return;
                nextPoll=Time.realtimeSinceStartup+60;
                if(ReleaseRules.Due(last,DateTime.UtcNow.Ticks))Begin();
                return;
            }
            try{
                if(request.downloadedBytes>524288){Fail();return;}
                if(!request.isDone)return;
                if(request.result!=UnityWebRequest.Result.Success||request.responseCode!=200){Fail();return;}
                var release=JsonUtility.FromJson<Release>(request.downloadHandler.text);
                if(release==null||release.draft||release.prerelease){Fail();return;}
                Show(release.tag_name);
                Kino.Prefs.Set(Pref+"version",release.tag_name);
                Close();
            }catch{Fail();}
        }
        public void Draw(){
            if(Kino.UI.Toggle("Check GitHub daily",ref daily)){
                Kino.Prefs.Set(Pref+"daily",daily);nextPoll=0;
                if(!daily&&request!=null){Close();status="";}
            }
            if(request==null&&Time.realtimeSinceStartup>=nextManual&&Kino.UI.Button("Check for updates"))Begin();
            if(status!="")Kino.UI.Label(status);
            if(available&&Kino.UI.Button("View release"))Application.OpenURL(Page);
        }
    }
}
