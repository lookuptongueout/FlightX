using System;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;

namespace DriftFlight.CarX {
    // Accept only the two expected files from the project's official release.
    // The running module stays in memory. KSL loads and validates code on restart.
    internal sealed class ReleaseInstall {
        public const int Limit=128*1024*1024;
        readonly string directory,module,original;
        public static string ZipName(Version v)=>"FlightX_v"+v+"_Install.zip";
        // KSL unpacks next to the installed KSM and reopens that exact path.
        // Keep this historic filename fixed. KSLMeta carries the real version.
        public const string ModuleName="FlightX.CarX.v1.8.8.ksm";
        static string Pack(Version v)=>"FlightX.v"+v+".assets";
        public ReleaseInstall(string mods,string location){
            string root=Path.GetFullPath(mods).TrimEnd(Path.DirectorySeparatorChar);
            string folder=Path.Combine(root,"FlightX");
            string path=string.IsNullOrEmpty(location)?folder:Path.GetFullPath(location);
            string dir=Directory.Exists(path)?path:Path.GetDirectoryName(path);
            dir=dir.TrimEnd(Path.DirectorySeparatorChar);
            if(!Same(dir,root)&&!Same(dir,folder))dir=folder;
            if(!File.Exists(Path.Combine(dir,ModuleName))&&!File.Exists(path)
                &&File.Exists(Path.Combine(root,ModuleName)))dir=root;
            directory=dir;
            string known=Path.Combine(dir,ModuleName);
            if(File.Exists(path)&&Same(Path.GetDirectoryName(path),dir)&&
                (Same(Path.GetFileName(path),"FlightX.ksm")||Same(Path.GetFileName(path),"FlightX.CarX.ksm")||Same(path,known)))module=path;
            else if(!File.Exists(path)&&File.Exists(known))module=known;
            if(module!=null)original=Fingerprint(module);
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
            foreach(string file in Directory.EnumerateFiles(directory,"FlightX.v*.assets"))yield return file;
        }
        public bool ReusePrevious(){
            // Model data is often identical across code-only releases.
            if(!Directory.Exists(directory)||(File.GetAttributes(directory)&FileAttributes.ReparsePoint)!=0)return false;
            string dest=Path.Combine(directory,AssetPackIdentity.FileName);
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
        public bool Install(byte[] bytes,string digest,Version v){
            if(bytes==null||bytes.Length>Limit||v<ReleaseRules.Current)throw new InvalidDataException();
            bool upgrade=v>ReleaseRules.Current;
            using(var input=new MemoryStream(bytes,false)){
                if(Digest(input)!=digest)throw new InvalidDataException();
                input.Position=0;
                using(var zip=new ZipArchive(input,ZipArchiveMode.Read)){
                    var data=zip.GetEntry(Pack(v));
                    var code=zip.GetEntry(ModuleName);
                    if(zip.Entries.Count!=2||data==null||code==null)throw new InvalidDataException();
                    Directory.CreateDirectory(directory);
                    if((File.GetAttributes(directory)&FileAttributes.ReparsePoint)!=0)throw new IOException();
                    string temp=Path.Combine(directory,"FlightX-"+Guid.NewGuid().ToString("N"));
                    string pack=Path.Combine(directory,Pack(v));
                    try{
                        string hash=Stage(data,temp+".data",Limit);
                        if(!upgrade&&hash!="sha256:"+AssetPackIdentity.Sha256)throw new InvalidDataException();
                        if(upgrade){
                            if(module==null||Fingerprint(module)!=original)throw new IOException();
                            using(var dataFile=File.OpenRead(temp+".data"))
                            using(var reader=new BinaryReader(dataFile)){
                                if(new string(reader.ReadChars(5))!="FLXA1"||reader.ReadInt32()<1)throw new InvalidDataException();
                            }
                            Stage(code,temp+".module",8*1024*1024);
                        }
                        if(!File.Exists(pack)||Fingerprint(pack)!=hash)Commit(temp+".data",pack);
                        if(upgrade){
                            if(Fingerprint(module)!=original)throw new IOException();
                            // Preserve the old module until the matching data has landed.
                            File.Replace(temp+".module",module,null);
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
