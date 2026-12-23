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
            string pack=Path.Combine(dir.FullName,AssetPackIdentity.FileName);
            File.WriteAllText(module,"original");
            var disk=new ReleaseInstall(dir.FullName,module);
            bool ready=false;
            var checker=new UpdateChecker();
            checker.Load(disk,()=>ready,()=>ready=new AssetPack(pack).Count==78);
            checker.Tick(true);check(UnityWebRequest.Last==null,"No checks in flight");
            checker.Tick(false);var req=UnityWebRequest.Last;
            check(req.url.EndsWith("tags/v"+v)&&req.redirectLimit==0,"Fetch pinned version for KSM-only startup");
            req.responseCode=403;req.isDone=true;checker.Tick(false);checker.Draw();
            check(req.disposed&&Kino.UI.LastLabel.Contains("failed"),"HTTP failure is recoverable");
            Time.realtimeSinceStartup+=31;Kino.UI.Next="Check for updates";checker.Draw();
            Offer(checker,v,Archive(v,File.ReadAllBytes(AssetPackIdentity.FileName)));
            check(ready&&File.ReadAllText(module)=="original","Recover exact pack without touching running KSM");
            File.Move(pack,Path.Combine(dir.FullName,"FlightX.v1.8.8.assets"));
            File.WriteAllText(pack,"damaged");
            check(disk.ReusePrevious()&&new AssetPack(pack).Count==78,"Recover corrupt pack offline from byte-identical old data");
            string outer=Directory.CreateDirectory(Path.Combine(dir.FullName,"FlightX")).FullName;
            string nested=Directory.CreateDirectory(Path.Combine(outer,"FlightX")).FullName;
            string original=Path.Combine(outer,"FlightX.CarX.v1.8.8.ksm");
            string old=Path.Combine(nested,"FlightX.CarX.v1.8.9.ksm");
            File.WriteAllText(original,"hotfix");
            File.WriteAllText(old,"old module");
            File.Copy(pack,Path.Combine(nested,"FlightX.v1.8.9.assets"));
            var repair=new ReleaseInstall(dir.FullName,original);
            check(repair.ReusePrevious()&&new AssetPack(Path.Combine(outer,AssetPackIdentity.FileName)).Count==78,"Recover known nested data for a KSM-only upgrade");
            check(File.ReadAllText(original)=="hotfix"&&File.ReadAllText(old)=="old module","Never load or copy nested code");
            var data=new byte[]{70,76,88,65,49,1,0,0,0,1,2,3};
            bool Reject(byte[] b,string digest,Version version){
                try{disk.Install(b,digest,version);return false;}catch(InvalidDataException){return true;}
            }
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
            check(File.ReadAllBytes(module).SequenceEqual(new byte[]{4,5,6})&&Directory.GetFiles(dir.FullName,"*.ksm").Length==1&&File.ReadAllBytes(pack.Replace(v,newer.ToString())).SequenceEqual(data)&&File.Exists(pack),"Update the exact KSM path KSL reopens and retain current session pack");
            check(Kino.UI.LastLabel.Contains("Restart"),"KSM upgrade requests restart");
        }finally{dir.Delete(true);}
    }
}
