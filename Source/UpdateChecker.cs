using System;
using KSL.API;
using UnityEngine;
using UnityEngine.Networking;

namespace DriftFlight.CarX {
    internal sealed class UpdateChecker {
        const string Endpoint="https://api.github.com/repos/lookuptongueout/FlightX/releases/latest";
        const string Page="https://github.com/lookuptongueout/FlightX/releases/";
        enum Step { Pack, RepairZip, Metadata, Upgrade }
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
        Func<bool> ready;
        Action<AssetPack> mount;
        Action<string> log;
        Version target;
        Asset file;
        Step step;
        bool restart,inFlight,failed;
        int layoutRetries;
        float retryLayout;
        public void FinishLayout(){
            if(install==null||install.InPlace)return;
            try{
                install.FinishLayout();warning="";retryLayout=0;
            }catch(Exception ex){
                warning=ex is InvalidOperationException?"Multiple KSMs. Keep one FlightX module in mods/FlightX.":
                    "FlightX folder setup failed ("+ex.GetType().Name+").";
                log?.Invoke(warning);
                retryLayout=++layoutRetries<4?Time.realtimeSinceStartup+10:0;
            }
        }
        float nextPoll,nextManual;
        string status="",warning="";
        public bool Busy=>request!=null;
        public void Load(ReleaseInstall installer,Func<bool> havePack,Action<AssetPack> activate,Action<string> report){
            install=installer;ready=havePack;mount=activate;log=report;
        }
        static string Download(Version v,string name)=>Page+"download/v"+v+"/"+name;
        void Get(Step phase,string url){
            step=phase;
            request=UnityWebRequest.Get(url);
            bool metadata=step==Step.Metadata;
            request.timeout=metadata?15:180;
            request.redirectLimit=metadata?0:8;
            if(metadata)request.SetRequestHeader("Accept","application/vnd.github+json");
            request.SendWebRequest();
        }
        void Begin(){
            if(Busy||restart||inFlight||Time.realtimeSinceStartup<nextManual)return;
            nextManual=Time.realtimeSinceStartup+30;
            failed=false;file=null;
            try{
                if(!ready()){
                    // Mod DB can deliver just the KSM. Fetch only this version's
                    // installer and mount only the data pinned by the signed KSM.
                    Get(Step.RepairZip,Download(ReleaseRules.Current,ReleaseInstall.ZipName(ReleaseRules.Current)));
                    status="Downloading aircraft pack…";
                }else{
                    Get(Step.Metadata,Endpoint);
                    status="Checking GitHub…";
                }
            }catch(Exception ex){Fail(ex.GetType().Name);}
        }
        public void Retry(){
            if(Busy||restart||inFlight||ready==null||ready())return;
            nextManual=0;Begin();
        }
        void Fail(string reason){
            string details=step+" failed ("+reason+")";
            log?.Invoke(details);
            Close();
            // This previously published pack is byte-identical. Never use it
            // after a data change, even if a future ZIP download fails.
            if(step==Step.RepairZip&&!ready()&&string.Equals(AssetPackIdentity.Sha256,
               "76a2dda10dcae69022128a25c0a44ac0d6ead30e962e46c585e14389f37728ad",StringComparison.Ordinal)){
                try{
                    Get(Step.Pack,Download(new Version(1,8,11),"FlightX.v1.8.11.assets"));
                    status="Trying verified backup data…";
                    return;
                }catch(Exception ex){
                    details="Pack failed ("+ex.GetType().Name+")";
                    log?.Invoke(details);
                }
            }
            status=details+". Retry or use the release ZIP.";
            failed=true;
            nextPoll=Time.realtimeSinceStartup+300;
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
            if(target==null||release.tag_name!="v"+target)throw new FormatException();
            if(target<=ReleaseRules.Current){
                status="Up to date";nextPoll=Time.realtimeSinceStartup+86400;return;
            }
            if(install==null||!install.InPlace){Fail("install path unavailable");return;}
            file=Array.Find(release.assets,a=>a!=null&&a.name==ReleaseInstall.ZipName(target));
            if(file==null||file.size<=0||file.size>ReleaseInstall.Limit||file.state!="uploaded"||
               file.digest==null||file.digest.Length!=71||!file.digest.StartsWith("sha256:",StringComparison.Ordinal))throw new FormatException();
            Get(Step.Upgrade,Download(target,file.name));
        }
        void Repair(byte[] bytes){
            var pack=step==Step.Pack?new AssetPack(bytes):ReleaseInstall.ReadRepairZip(bytes);
            // Keep flying even if the Steam folder is read-only.
            mount(pack);
            try{
                if(install==null)throw new InvalidOperationException();
                install.SavePack(pack);
                FinishLayout();
            }catch(Exception ex){
                warning="Aircraft loaded for this session. Save failed ("+ex.GetType().Name+").";
                log?.Invoke(warning);
            }
            status="Aircraft pack verified";
            nextPoll=Math.Max(nextManual,Time.realtimeSinceStartup+30);
        }
        public void Tick(bool flying){
            inFlight=flying;
            if(inFlight||restart||ready==null)return;
            if(retryLayout>0&&Time.realtimeSinceStartup>=retryLayout)FinishLayout();
            if(!Busy){
                if(Time.realtimeSinceStartup>=nextPoll)Begin();
                return;
            }
            try{
                int cap=step==Step.Metadata?524288:step==Step.Pack?AssetPackIdentity.ByteCount:
                    step==Step.Upgrade?file.size:ReleaseInstall.Limit;
                if(request.isDone&&(request.result!=UnityWebRequest.Result.Success||request.responseCode!=200)){
                    Fail(request.responseCode>0?"HTTP "+request.responseCode:request.result.ToString());return;
                }
                if(request.downloadedBytes>(ulong)cap){Fail("oversized response");return;}
                if(step==Step.Pack||step==Step.Upgrade)
                    status=(step==Step.Pack?"Downloading aircraft pack":"Downloading FlightX "+target)+" • "+(100*request.downloadedBytes/(ulong)cap)+"%";
                if(!request.isDone)return;
                if(step==Step.Metadata){Metadata();return;}
                var bytes=request.downloadHandler.data;Close();
                if(bytes==null||bytes.Length>cap){Fail("invalid response");return;}
                if(step!=Step.Upgrade){Repair(bytes);return;}
                if(bytes.Length!=file.size){Fail("incomplete ZIP");return;}
                restart=install.Install(bytes,file.digest,target);
                if(restart)status="FlightX "+target+" installed. Restart CarX.";
            }catch(Exception ex){Fail(ex.GetType().Name);}
        }
        public void Draw(){
            if(!inFlight&&!restart&&!Busy&&ready!=null&&ready()&&Time.realtimeSinceStartup>=nextManual&&Kino.UI.Button("Check for updates"))Begin();
            if(status!="")Kino.UI.Label(status);
            if(warning!="")Kino.UI.Label(warning);
            if(failed&&Kino.UI.Button("View release"))Application.OpenURL(Page+"latest");
        }
    }
}
