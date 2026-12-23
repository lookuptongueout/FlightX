using System;
using KSL.API;
using UnityEngine;
using UnityEngine.Networking;

namespace DriftFlight.CarX {
    internal sealed class UpdateChecker {
        const string Endpoint="https://api.github.com/repos/lookuptongueout/FlightX/releases/";
        const string Page="https://github.com/lookuptongueout/FlightX/releases/";
        [Serializable] sealed class Asset {
            public string name="",state="",digest="";
            public int size=0;
        }
        [Serializable] sealed class Release {
            public string tag_name="";
            public bool draft=false,prerelease=false;
            public Asset[] assets=null;
        }
        UnityWebRequest request;
        ReleaseInstall install;
        Func<bool> ready,reload;
        Version target;
        Asset file;
        bool restart,pinned,inFlight;
        float nextPoll,nextManual;
        string status="";
        public void Load(ReleaseInstall installer,Func<bool> havePack,Func<bool> retry){
            install=installer;ready=havePack;reload=retry;
        }
        void Get(string url,bool archive){
            request=UnityWebRequest.Get(url);
            request.timeout=archive?180:12;request.redirectLimit=archive?4:0;
            request.SetRequestHeader("Accept",archive?"application/octet-stream":"application/vnd.github+json");
            request.SetRequestHeader("User-Agent","FlightX-Update-Checker");
            request.SendWebRequest();
        }
        void Begin(){
            if(request!=null||restart||inFlight||Time.realtimeSinceStartup<nextManual)return;
            nextManual=Time.realtimeSinceStartup+30;
            try{
                file=null;pinned=!ready();
                Get(Endpoint+(pinned?"tags/v"+ReleaseRules.Current:"latest"),false);
                status=pinned?"Looking for the matching aircraft pack…":"Checking GitHub…";
            }catch{Fail();}
        }
        void Fail(){
            status="FlightX update failed. Retry or use the release ZIP.";
            nextPoll=Time.realtimeSinceStartup+300;
            Close();
        }
        public void Close(){
            if(request==null)return;
            var old=request;request=null;
            try{if(!old.isDone)old.Abort();old.Dispose();}catch{}
        }
        void Metadata(){
            var release=JsonUtility.FromJson<Release>(request.downloadHandler.text);
            Close();
            if(release==null||release.draft||release.prerelease)throw new FormatException();
            target=ReleaseRules.Parse(release.tag_name);
            if(target==null||release.tag_name!="v"+target||pinned&&target!=ReleaseRules.Current)throw new FormatException();
            if(target<=ReleaseRules.Current&&ready()){
                status="Up to date";nextPoll=Time.realtimeSinceStartup+86400;return;
            }
            if(target<ReleaseRules.Current||install==null)throw new FormatException();
            file=Array.Find(release.assets,a=>a!=null&&a.name==ReleaseInstall.ZipName(target));
            if(file==null||file.size<=0||file.size>ReleaseInstall.Limit||file.state!="uploaded"||
                file.digest==null||file.digest.Length!=71||!file.digest.StartsWith("sha256:",StringComparison.Ordinal))throw new FormatException();
            Get(Page+"download/v"+target+"/"+file.name,true);
        }
        public void Tick(bool flying){
            inFlight=flying;
            if(inFlight||restart||ready==null)return;
            if(request==null){
                if(Time.realtimeSinceStartup>=nextPoll)Begin();
                return;
            }
            try{
                if(request.downloadedBytes>(ulong)(file==null?524288:file.size)){Fail();return;}
                if(file!=null)status="Downloading FlightX "+target+" • "+(100*request.downloadedBytes/(ulong)file.size)+"%";
                if(!request.isDone)return;
                if(request.result!=UnityWebRequest.Result.Success||request.responseCode!=200){Fail();return;}
                if(file==null){Metadata();return;}
                var bytes=request.downloadHandler.data;Close();
                if(bytes==null||bytes.Length!=file.size)throw new FormatException();
                restart=install.Install(bytes,file.digest,target);
                if(restart)status="FlightX "+target+" installed. Restart CarX.";
                else if(ready()||reload()){
                    status="Aircraft pack restored";
                    nextPoll=nextManual;
                }else Fail();
            }catch{Fail();}
        }
        public void Draw(){
            if(!inFlight&&!restart&&request==null&&Time.realtimeSinceStartup>=nextManual&&Kino.UI.Button("Check for updates"))Begin();
            if(status!="")Kino.UI.Label(status);
            if(status.Contains("failed")&&Kino.UI.Button("View release"))Application.OpenURL(Page+"latest");
        }
    }
}
