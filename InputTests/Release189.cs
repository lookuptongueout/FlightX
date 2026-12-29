using DriftFlight.CarX;
using System.IO.Compression;
using System.Security.Cryptography;
using UnityEngine;
using UnityEngine.Networking;
using KSL.API;

static class Release189 {
    static string Hash(byte[] data)=>"sha256:"+Convert.ToHexString(SHA256.HashData(data)).ToLowerInvariant();
    static byte[] Archive(string v,byte[] data,bool bad=false){
        using var buf=new MemoryStream();
        using(var z=new ZipArchive(buf,ZipArchiveMode.Create,true)){
            void Put(string name,byte[] b){using var s=z.CreateEntry(name,CompressionLevel.NoCompression).Open();s.Write(b);}
            Put("FlightX.CarX.v1.8.8.ksm",new byte[]{4,5,6});
            Put("FlightX.v"+v+".assets",data);
            if(bad)Put("../escape",data);
        }
        return buf.ToArray();
    }
    static void Offer(UpdateChecker c,string version,byte[] archive){
        var req=UnityWebRequest.Last;
        req.text=System.Text.Json.JsonSerializer.Serialize(new{tag_name="v"+version,assets=new[]{
            new{name="FlightX_v"+version+"_Install.zip",state="uploaded",size=archive.Length,digest=Hash(archive)}
        }});
        req.isDone=true;c.Tick(false);
        req=UnityWebRequest.Last;req.data=archive;req.isDone=true;c.Tick(false);c.Draw();
    }
    public static void Updates(Action<bool,string> check){
        var dir=Directory.CreateTempSubdirectory("FlightX-tests-");
        try{
            string ini=Path.Combine(dir.FullName,"prototype.ini");
            string obj=Path.ChangeExtension(ini,".obj");
            File.WriteAllText(ini,"type=plane\nweapons=bombs\nturn=0.8");
            File.WriteAllText(obj,"v 0 0 0\nv 1 0 0\nv 1 1 0\nv 0 1 0\nvt 1 0\nf -4/1 -3/1 -2/1 -1/1");
            var model=CustomModel.Load(ini);
            check(model.Profile.Bomber&&model.Faces.Count==6&&model.Faces[5].uv==0,"Custom bomber, UVs, negative indices and quad triangulation");
            File.WriteAllText(ini,"type=helicopter\nweapons=armed\ntemplate=ka52");
            check(CustomModel.Load(ini).Profile.Rotor,"Custom armed rotorcraft");
            bool Invalid(){try{CustomModel.Load(ini);return false;}catch(InvalidDataException){return true;}}
            File.AppendAllText(ini,"\nturn=NaN");check(Invalid(),"Reject nonfinite handling");
            File.WriteAllText(ini,"type=plane\ntemplate=mh6");check(Invalid(),"Reject mixed flight rules");
            File.WriteAllText(ini,"type=plane");
            File.AppendAllText(obj,"\nf 1 2 100");check(Invalid(),"Reject invalid face reference");
            string v=ReleaseRules.Current.ToString();
            string module=Path.Combine(dir.FullName,"FlightX.CarX.v1.8.8.ksm");
            string folder=Path.Combine(dir.FullName,"FlightX");
            string pack=Path.Combine(folder,AssetPackIdentity.FileName);
            string loose=module;
            File.WriteAllText(module,"original");
            var disk=new ReleaseInstall(dir.FullName,module);
            bool ready=false;
            var diagnostics=new List<string>();
            var checker=new UpdateChecker();
            checker.Load(disk,()=>ready,p=>ready=p.Count==AssetPackIdentity.EntryCount,diagnostics.Add);
            checker.Tick(true);check(UnityWebRequest.Last==null,"No checks in flight");
            checker.Tick(false);var req=UnityWebRequest.Last;
            string direct="https://github.com/lookuptongueout/FlightX/releases/download/v"+v+"/"+ReleaseInstall.ZipName(ReleaseRules.Current);
            string backup="https://github.com/lookuptongueout/FlightX/releases/download/v1.8.11/FlightX.v1.8.11.assets";
            check(req.url==direct&&req.redirectLimit>0,"KSM-only startup requests the exact pack without an API lookup");
            req.responseCode=403;req.isDone=true;checker.Tick(false);
            check(req.disposed&&!checker.Busy&&UnityWebRequest.Last.url!=backup,"Never request stale 1.8.11 assets for a new fleet");
            checker.Retry();req=UnityWebRequest.Last;
            req.responseCode=502;req.isDone=true;checker.Tick(false);checker.Draw();
            check(!checker.Busy&&Kino.UI.LastLabel.Contains("HTTP 502")&&diagnostics[0].Contains("HTTP 403"),"Report failing stage and HTTP response");
            checker.Retry();req=UnityWebRequest.Last;
            check(req.url==direct&&checker.Busy,"Manual retry makes a new request immediately");
            var bytes=File.ReadAllBytes(AssetPackIdentity.FileName);
            req.data=Archive(v,bytes);req.isDone=true;checker.Tick(false);
            module=Path.Combine(folder,ReleaseInstall.ModuleName);
            check(ready&&new AssetPack(pack).Count==AssetPackIdentity.EntryCount&&File.ReadAllText(module)=="original","Restore valid assets and preserve KSM bytes");
            check(!File.Exists(loose)&&disk.InPlace&&Directory.GetFiles(folder).Length==2,"Mod DB loose KSM and downloaded data finish together in mods/FlightX");
            var again=new ReleaseInstall(dir.FullName,module);
            again.FinishLayout();
            check(again.InPlace&&!Directory.Exists(Path.Combine(folder,"FlightX")),"Second startup never creates FlightX/FlightX");
            File.Delete(pack);ready=false;
            checker.Retry();req=UnityWebRequest.Last;
            var tampered=(byte[])bytes.Clone();tampered[10]^=1;req.data=Archive(v,tampered);req.isDone=true;checker.Tick(false);
            check(!ready&&!File.Exists(pack)&&req.disposed,"Decline corrupt ZIP data before saving or mounting");
            req=UnityWebRequest.Last;
            checker.Retry();req=UnityWebRequest.Last;req.data=Archive(v,bytes);req.isDone=true;checker.Tick(false);
            check(ready&&new AssetPack(pack).Count==AssetPackIdentity.EntryCount&&File.ReadAllText(module)=="original","Retry with a valid archive without installing any code");
            var session=new UpdateChecker();
            bool mounted=false;
            session.Load(null,()=>mounted,p=>mounted=p.Count==AssetPackIdentity.EntryCount,diagnostics.Add);
            session.Tick(false);req=UnityWebRequest.Last;
            req.data=Archive(v,bytes);req.isDone=true;session.Tick(false);session.Draw();
            check(mounted&&Kino.UI.LastLabel.Contains("this session"),"Allow play even if installation storage is unavailable");
            File.Move(pack,Path.Combine(dir.FullName,"FlightX.v1.8.8.assets"));
            File.WriteAllText(pack,"damaged");
            check(disk.ReusePrevious()&&new AssetPack(pack).Count==AssetPackIdentity.EntryCount,"Recover corrupt pack offline from byte-identical old data");
            string mods=Directory.CreateDirectory(Path.Combine(dir.FullName,"other","mods")).FullName;
            string outer=Directory.CreateDirectory(Path.Combine(mods,"FlightX")).FullName;
            string nested=Directory.CreateDirectory(Path.Combine(outer,"FlightX")).FullName;
            string original=Path.Combine(outer,"FlightX.CarX.v1.8.8.ksm");
            string old=Path.Combine(nested,"FlightX.CarX.v1.8.9.ksm");
            File.WriteAllText(original,"hotfix");
            File.WriteAllText(old,"old module");
            File.Copy(pack,Path.Combine(nested,"FlightX.v1.8.9.assets"));
            var repair=new ReleaseInstall(mods,original);
            check(repair.ReusePrevious()&&new AssetPack(Path.Combine(outer,AssetPackIdentity.FileName)).Count==AssetPackIdentity.EntryCount,"Recover known nested data for a KSM-only upgrade");
            check(File.ReadAllText(original)=="hotfix"&&File.ReadAllText(old)=="old module","Never load or copy nested code");
            var data=new byte[]{70,76,88,65,49,1,0,0,0,1,2,3};
            bool Reject(byte[] b,string digest,Version version){
                try{disk.Install(b,digest,version);return false;}catch(InvalidDataException){return true;}
            }
            var flat=Directory.CreateDirectory(Path.Combine(dir.FullName,"fresh","mods")).FullName;
            string raw=Path.Combine(flat,ReleaseInstall.ModuleName);
            File.WriteAllText(raw,"current");
            File.Copy(pack,Path.Combine(flat,AssetPackIdentity.FileName));
            var staged=new ReleaseInstall(flat,raw);
            check(staged.ReusePrevious()&&new AssetPack(staged.AssetPath).Count==AssetPackIdentity.EntryCount,"Normalize KSL extraction of a flat ZIP");
            var conflict=Path.Combine(flat,"FlightX",ReleaseInstall.ModuleName);
            File.WriteAllText(conflict,"other");
            try{staged.FinishLayout();check(false,"Expected conflicting KSM refusal");}
            catch(InvalidOperationException){check(File.ReadAllText(conflict)=="other"&&File.ReadAllText(raw)=="current","Do not overwrite a different KSM");}
            File.Delete(conflict);
            staged.FinishLayout();
            check(staged.InPlace&&Directory.GetFiles(flat).Length==0&&Directory.GetFiles(Path.GetDirectoryName(conflict)).Length==2,"Move both flat files and leave a single active KSM");
            check(Path.GetFileName(module)=="FlightX.CarX.v"+v+".ksm","Normalize old transport filename to the running version");
            var alias=Path.Combine(folder,ReleaseInstall.TransportName);
            File.Move(module,alias);
            var inside=new ReleaseInstall(dir.FullName,alias);
            inside.FinishLayout();
            check(inside.InPlace&&File.Exists(module)&&!File.Exists(alias),"Rename KSL extraction inside an existing FlightX folder");
            File.Copy(module,loose);
            var dupe=new ReleaseInstall(dir.FullName,loose);
            dupe.FinishLayout();
            check(dupe.InPlace&&Directory.GetFiles(folder,"*.ksm").Length==1&&!File.Exists(loose),"Consolidate a duplicate copy without two active modules");
            var isolated=Directory.CreateDirectory(Path.Combine(dir.FullName,"migration","mods")).FullName;
            var home=Directory.CreateDirectory(Path.Combine(isolated,"FlightX")).FullName;
            var backups=Path.Combine(dir.FullName,"migration","FlightX-backups");
            var active=Path.Combine(home,ReleaseInstall.ModuleName);
            File.Copy(module,active);
            var currentPack=Path.Combine(home,AssetPackIdentity.FileName);
            File.Copy(pack,currentPack);
            var obsolete=Path.Combine(home,"FlightX.v1.8.12.assets");
            var fixture=Environment.GetEnvironmentVariable("FLIGHTX_PREVIOUS_PACK");
            bool known=File.Exists(fixture);
            File.Copy(known?fixture:pack,obsolete);
            var oldKsm=Path.Combine(home,"FlightX.CarX.v1.8.3.ksm");
            File.WriteAllText(oldKsm,"unverified");
            var oldPack=Path.Combine(home,"FlightX.v1.8.3.assets");
            File.WriteAllText(oldPack,"changed");
            var custom=Path.Combine(Directory.CreateDirectory(Path.Combine(isolated,"FlightXAircraft")).FullName,"prototype.obj");
            File.WriteAllText(custom,"custom");
            var cleanup=new ReleaseInstall(isolated,active);
            try{cleanup.FinishLayout();check(false,"Expected conflict");}
            catch(InvalidOperationException){check(File.ReadAllText(oldKsm)=="unverified"&&File.Exists(obsolete)&&!Directory.Exists(backups),"An unknown KSM prevents partial cleanup");}
            File.Delete(oldKsm);
            File.Copy(active,Path.Combine(isolated,ReleaseInstall.TransportName));
            File.Copy(active,oldKsm);
            File.WriteAllText(currentPack,"incomplete");
            try{cleanup.FinishLayout();check(false,"Expected no cleanup without a verified pack");}
            catch(IOException){check(File.Exists(oldKsm)&&File.Exists(obsolete)&&!Directory.Exists(backups),"Missing or damaged data defers cleanup");}
            File.Copy(pack,currentPack,true);
            var monitor=new UpdateChecker();
            monitor.Load(cleanup,()=>true,p=>{},diagnostics.Add);
            monitor.FinishLayout();
            check(File.Exists(active)&&!File.Exists(oldKsm)&&File.Exists(obsolete)!=known&&!File.Exists(Path.Combine(isolated,ReleaseInstall.TransportName)),"Already versioned KSM still clears multiple verified leftovers across both locations");
            check(File.ReadAllText(custom)=="custom"&&File.ReadAllText(oldPack)=="changed","Keep custom models and unknown asset data");
            check(Directory.GetFiles(backups,"*",SearchOption.AllDirectories).Length==(known?3:2),"Backup is outside KSL discovery and contains all retired files");
            monitor.FinishLayout();
            check(Directory.GetDirectories(backups).Length==1&&File.Exists(active),"Second start leaves backup untouched");
            check(ReleaseHistory.KnownModule("sha256:eac4e64d658a74bfcb7a1e1a800d427a8972835662627282075384c88d85095c")&&
                ReleaseHistory.Matches("FlightX.v1.8.3.assets","sha256:041b27f3f8a4205962c868e1fc37ab5c565cc03921c3350278d319a0e3d573ba"),"Recognize both original 1.8.3 files");
            var newer=new Version(ReleaseRules.Current.Major,ReleaseRules.Current.Minor,ReleaseRules.Current.Build+1);
            var zip=Archive(newer.ToString(),data);
            var bad=Archive(newer.ToString(),data,true);
            check(Reject(zip,"wrong",newer)&&Reject(bad,Hash(bad),newer),"Reject wrong archive digest and unexpected paths");
            bad=Archive(v,data);
            check(Reject(bad,Hash(bad),ReleaseRules.Current)&&new FileInfo(pack).Length==AssetPackIdentity.ByteCount,"Refuse mismatched pack even with valid ZIP digest");
            File.WriteAllText(original,"changed concurrently");
            try{repair.Install(zip,Hash(zip),newer);check(false,"Expected changed module refusal");}
            catch(IOException){check(File.ReadAllText(original)=="changed concurrently","Preserve concurrent KSL changes");}
            Time.realtimeSinceStartup+=31;checker.Tick(false);
            check(UnityWebRequest.Last.url.EndsWith("/latest"),"Check latest after repair");
            Offer(checker,newer.ToString(),zip);
            check(File.ReadAllBytes(module).SequenceEqual(new byte[]{4,5,6})&&Directory.GetFiles(folder,"*.ksm").Length==1&&File.ReadAllBytes(pack.Replace(v,newer.ToString())).SequenceEqual(data)&&File.Exists(pack),"Update the exact KSM path KSL reopens and retain current session pack");
            check(Kino.UI.LastLabel.Contains("Restart"),"KSM upgrade requests restart");
            File.WriteAllBytes(Path.Combine(flat,"FlightX",ReleaseInstall.TransportName),new byte[]{4,5,6});
            check(staged.Install(zip,Hash(zip),newer)&&!File.Exists(conflict)&&Directory.GetFiles(Path.GetDirectoryName(conflict),"*.ksm").Length==1,"KSL already unpacked the confirmed update, keep a single active module");
        }finally{dir.Delete(true);}
    }
}
