using System;
using System.IO;
using System.Collections.Generic;
using System.IO.Compression;
using System.Security.Cryptography;

namespace DriftFlight.CarX {
    // Accept only the two expected files from the project's official release.
    // The running module stays in memory. KSL loads and validates code on restart.
    internal sealed class ReleaseInstall {
        public const int Limit=128*1024*1024;
        readonly string root,directory,original;
        string module;
        public string AssetPath=>Path.Combine(directory,AssetPackIdentity.FileName);
        string ModulePath=>Path.Combine(directory,ModuleName);
        public bool InPlace=>module!=null&&Same(module,ModulePath);
        public static string ZipName(Version v)=>"FlightX_v"+v+"_Install.zip";
        // Existing KSL installations extract over this path before our code runs.
        // Only the transport uses this alias. The installed name follows KSLMeta.
        public const string TransportName="FlightX.CarX.v1.8.8.ksm";
        public static string ModuleName=>Module(ReleaseRules.Current);
        static string Module(Version v)=>"FlightX.CarX.v"+v+".ksm";
        static string Pack(Version v)=>"FlightX.v"+v+".assets";
        static bool ModuleFile(string name){
            if(Same(name,"FlightX.CarX.v1.8.ksm")||Same(name,"FlightX.ksm")||Same(name,"FlightX.CarX.ksm"))return true;
            const string prefix="FlightX.CarX.v";
            if(!name.StartsWith(prefix,StringComparison.OrdinalIgnoreCase)||!name.EndsWith(".ksm",StringComparison.OrdinalIgnoreCase)||name.Length<=prefix.Length+4)return false;
            var version=ReleaseRules.Parse(name.Substring(prefix.Length,name.Length-prefix.Length-4));
            return version!=null&&Same(name,Module(version))&&version<=ReleaseRules.Current;
        }
        public ReleaseInstall(string mods,string location){
            root=Path.GetFullPath(mods).TrimEnd(Path.DirectorySeparatorChar,Path.AltDirectorySeparatorChar);
            if(Same(Path.GetFileName(root),"FlightX"))root=Path.GetDirectoryName(root);
            directory=Path.Combine(root,"FlightX");
            string path=string.IsNullOrEmpty(location)?null:Path.GetFullPath(location);
            if(File.Exists(path)){
                string parent=Path.GetDirectoryName(path);
                if((Same(parent,root)||Same(parent,directory))&&ModuleFile(Path.GetFileName(path)))module=path;
            }else{
                // A missing Location is safe only when there is one unambiguous candidate.
                foreach(string dir in new[]{root,directory}){
                    if(!Directory.Exists(dir)||(File.GetAttributes(dir)&FileAttributes.ReparsePoint)!=0)continue;
                    foreach(string name in new[]{ModuleName,TransportName,"FlightX.ksm","FlightX.CarX.ksm"}){
                        string candidate=Path.Combine(dir,name);
                        if(!File.Exists(candidate))continue;
                        if(module!=null){module=null;return;}
                        module=candidate;
                    }
                }
            }
            if(module!=null)original=Fingerprint(module);
        }
        void PrepareDirectory(){
            Directory.CreateDirectory(directory);
            if((File.GetAttributes(directory)&FileAttributes.ReparsePoint)!=0)throw new IOException();
        }
        // Keep the scan bounded to KSL's two installation locations and the
        // legacy nested FlightX directory. Never recurse through custom content.
        IEnumerable<string> CandidatesForBackup(){
            foreach(string dir in new[]{directory,root,Path.Combine(directory,"FlightX")}){
                if(!Directory.Exists(dir)||(File.GetAttributes(dir)&FileAttributes.ReparsePoint)!=0)continue;
                foreach(string path in Directory.EnumerateFiles(dir,"FlightX*")){
                    if(Same(path,module)||Same(path,AssetPath))continue;
                    string name=Path.GetFileName(path);
                    bool code=ModuleFile(name);
                    if(!code&&!ReleaseHistory.KnownName(name))continue;
                    if((File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0){
                        if(code&&Same(dir,directory))throw new IOException();
                        continue;
                    }
                    string hash=Fingerprint(path);
                    // Previous updates used the 1.8.8 transport alias or replaced
                    // an older module in place. Its signed bytes identify it.
                    if(code){
                        if(hash==original||ReleaseHistory.KnownModule(hash))yield return path;
                        else if(Same(dir,directory)||Same(dir,root))
                            throw new InvalidOperationException("Conflicting module");
                    }else if(ReleaseHistory.Matches(name,hash))yield return path;
                }
            }
        }
        string BackupFolder(){
            string parent=Same(Path.GetFileName(root),"mods")?Path.GetDirectoryName(root):root;
            string backups=Path.Combine(parent,"FlightX-backups");
            Directory.CreateDirectory(backups);
            if((File.GetAttributes(backups)&FileAttributes.ReparsePoint)!=0)throw new IOException();
            string folder=Path.Combine(backups,Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            return folder;
        }
        public void FinishLayout(){
            PrepareDirectory();
            if(module==null||ReleaseHistory.KnownModule(original)||Fingerprint(module)!=original||
               Fingerprint(AssetPath)!="sha256:"+AssetPackIdentity.Sha256)throw new IOException();
            // Preflight all conflicts before moving anything. A rollback never
            // overwrites a file that KSL or a player added while we were working.
            var pending=new List<string>(CandidatesForBackup());
            var moved=new Stack<KeyValuePair<string,string>>();
            string backup=pending.Count==0?null:BackupFolder();
            try{
                foreach(string path in pending){
                    string target=Path.Combine(backup,moved.Count+"-"+Path.GetFileName(path));
                    File.Move(path,target);
                    moved.Push(new KeyValuePair<string,string>(path,target));
                    string hash=Fingerprint(target);
                    if(ModuleFile(Path.GetFileName(path))?hash!=original&&!ReleaseHistory.KnownModule(hash):
                       !ReleaseHistory.Matches(Path.GetFileName(path),hash))throw new IOException();
                }
                if(Fingerprint(module)!=original)throw new IOException();
                if(!InPlace)File.Move(module,ModulePath);
                module=ModulePath;
            }catch{
                foreach(var item in moved){
                    try{if(!File.Exists(item.Key))File.Move(item.Value,item.Key);}
                    catch(IOException){}catch(UnauthorizedAccessException){}
                }
                throw;
            }
        }
        static bool Same(string a,string b)=>string.Equals(a,b,StringComparison.OrdinalIgnoreCase);
        static string Digest(Stream stream){
            using(var sha=SHA256.Create())return "sha256:"+BitConverter.ToString(sha.ComputeHash(stream)).Replace("-","").ToLowerInvariant();
        }
        static string Fingerprint(string file){
            if((File.GetAttributes(file)&FileAttributes.ReparsePoint)!=0)throw new IOException();
            using(var input=File.OpenRead(file))return Digest(input);
        }
        static string Stage(ZipArchiveEntry entry,string path,int max){
            if(entry==null||entry.Length<1||entry.Length>max||entry.CompressedLength!=entry.Length)throw new InvalidDataException();
            using(var src=entry.Open())
            using(var dest=new FileStream(path,FileMode.CreateNew,FileAccess.ReadWrite,FileShare.None)){
                var buffer=new byte[65536];
                int n;
                while((n=src.Read(buffer,0,buffer.Length))>0){
                    if(dest.Length+n>entry.Length)throw new InvalidDataException();
                    dest.Write(buffer,0,n);
                }
                if(dest.Length!=entry.Length)throw new InvalidDataException();
                dest.Position=0;return Digest(dest);
            }
        }
        static void Commit(string tmp,string path){
            if(!File.Exists(path)){File.Move(tmp,path);return;}
            if((File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0)throw new IOException();
            File.Replace(tmp,path,null);
        }
        System.Collections.Generic.IEnumerable<string> Candidates(){
            // A failed 1.8.8 -> 1.8.9 KSL update left a second FlightX
            // folder. Reuse only identical data, never load its nested code.
            string nested=Path.Combine(directory,"FlightX");
            if(Directory.Exists(nested)&&(File.GetAttributes(nested)&FileAttributes.ReparsePoint)==0){
                string old=Path.Combine(nested,"FlightX.v1.8.9.assets");
                if(File.Exists(old))yield return old;
            }
            foreach(string dir in new[]{directory,root})
                foreach(string file in Directory.EnumerateFiles(dir,"FlightX.v*.assets"))yield return file;
        }
        public bool ReusePrevious(){
            // Model data is often identical across code-only releases.
            PrepareDirectory();
            string dest=AssetPath;
            string loose=Path.Combine(root,AssetPackIdentity.FileName);
            if(File.Exists(loose)&&new FileInfo(loose).Length==AssetPackIdentity.ByteCount&&
                Fingerprint(loose)=="sha256:"+AssetPackIdentity.Sha256){
                Commit(loose,dest);
                return true;
            }
            string tmp=dest+"."+Guid.NewGuid().ToString("N")+".part";
            int count=0;
            foreach(string file in Candidates()){
                if(Same(file,dest)||(File.GetAttributes(file)&FileAttributes.ReparsePoint)!=0||new FileInfo(file).Length!=AssetPackIdentity.ByteCount)continue;
                if(++count>5)break;
                if(Fingerprint(file)!="sha256:"+AssetPackIdentity.Sha256)continue;
                try{
                    File.Copy(file,tmp);
                    if(Fingerprint(tmp)!="sha256:"+AssetPackIdentity.Sha256)throw new InvalidDataException();
                    Commit(tmp,dest);return true;
                }finally{try{File.Delete(tmp);}catch{}}
            }
            return false;
        }
        // Repair never stages executable code. Only the data that passes the
        // running module's compiled identity and record checks can be mounted.
        public static AssetPack ReadRepairZip(byte[] bytes){
            if(bytes==null||bytes.Length>Limit)throw new InvalidDataException();
            using(var stream=new MemoryStream(bytes,false))
            using(var zip=new ZipArchive(stream,ZipArchiveMode.Read)){
                var data=zip.GetEntry(AssetPackIdentity.FileName);
                if(zip.Entries.Count!=2||zip.GetEntry(TransportName)==null||data==null||
                   data.Length!=AssetPackIdentity.ByteCount||data.CompressedLength!=data.Length)
                    throw new InvalidDataException("Unexpected FlightX installer");
                using(var source=data.Open())
                using(var reader=new BinaryReader(source))
                    return new AssetPack(reader.ReadBytes(AssetPackIdentity.ByteCount));
            }
        }
        public void SavePack(AssetPack verified){
            PrepareDirectory();
            string dest=AssetPath;
            string tmp=dest+"."+Guid.NewGuid().ToString("N")+".part";
            try{
                using(var output=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None))
                    verified.WriteTo(output);
                if(Fingerprint(tmp)!="sha256:"+AssetPackIdentity.Sha256)throw new InvalidDataException();
                Commit(tmp,dest);
            }finally{try{File.Delete(tmp);}catch{}}
        }
        public bool Install(byte[] bytes,string digest,Version v){
            if(bytes==null||bytes.Length>Limit||v<ReleaseRules.Current)throw new InvalidDataException();
            bool upgrade=v>ReleaseRules.Current;
            using(var input=new MemoryStream(bytes,false)){
                if(Digest(input)!=digest)throw new InvalidDataException();
                input.Position=0;
                using(var zip=new ZipArchive(input,ZipArchiveMode.Read)){
                    var data=zip.GetEntry(Pack(v));
                    var code=zip.GetEntry(TransportName);
                    if(zip.Entries.Count!=2||data==null||code==null)throw new InvalidDataException();
                    PrepareDirectory();
                    string temp=Path.Combine(directory,"FlightX-"+Guid.NewGuid().ToString("N"));
                    string pack=Path.Combine(directory,Pack(v));
                    try{
                        string hash=Stage(data,temp+".data",Limit);
                        if(!upgrade&&hash!="sha256:"+AssetPackIdentity.Sha256)throw new InvalidDataException();
                        if(upgrade){
                            if(!InPlace||Fingerprint(module)!=original)throw new IOException();
                            using(var dataFile=File.OpenRead(temp+".data"))
                            using(var reader=new BinaryReader(dataFile)){
                                if(new string(reader.ReadChars(5))!="FLXA1"||reader.ReadInt32()<1)throw new InvalidDataException();
                            }
                            string incoming=Stage(code,temp+".module",8*1024*1024);
                            // KSL may already have unpacked the same release beside us.
                            string alias=Path.Combine(directory,TransportName);
                            if(File.Exists(alias)&&Fingerprint(alias)!=incoming)throw new InvalidOperationException("Conflicting module");
                        }
                        if(!File.Exists(pack)||Fingerprint(pack)!=hash)Commit(temp+".data",pack);
                        if(upgrade){
                            if(Fingerprint(module)!=original)throw new IOException();
                            // Preserve the old module until the matching data has landed.
                            string alias=Path.Combine(directory,TransportName);
                            if(File.Exists(alias)){
                                if(Fingerprint(alias)!=Fingerprint(temp+".module"))throw new IOException();
                                File.Move(module,Path.Combine(BackupFolder(),Path.GetFileName(module)));
                            }else{
                                // Next boot normalizes the filename to the new running version.
                                File.Replace(temp+".module",module,null);
                            }
                        }
                        return upgrade;
                    }finally{
                        foreach(string suffix in new[]{".data",".module"})try{File.Delete(temp+suffix);}catch{}
                    }
                }
            }
        }
    }
}
