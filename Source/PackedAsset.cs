using System;
using System.IO;
using System.IO.Compression;
using System.Reflection;

namespace DriftFlight.CarX {
    // Lossless storage of data assets only. No assembly/code compression.
    internal static class PackedAsset {
        internal static AssetPack Sidecar {get;set;}
        internal static Stream Raw(Assembly assembly,string name) {
            return assembly.GetManifestResourceStream(name)??Sidecar?.Open(name);
        }
        internal static Stream Open(Assembly assembly,string name) {
            var zipped=Raw(assembly,name+".gz");
            if(zipped==null)return Raw(assembly,name);
            using(zipped)
            using(var gzip=new GZipStream(zipped,CompressionMode.Decompress)) {
                var output=new MemoryStream();
                try { gzip.CopyTo(output); output.Position=0; return output; }
                catch { output.Dispose(); throw; }
            }
        }
        internal static byte[] ReadExactly(BinaryReader reader,int length) {
            var bytes=reader.ReadBytes(length);
            if(bytes.Length!=length)throw new EndOfStreamException("Incomplete aircraft asset");
            return bytes;
        }
        // Reads the exact same 32-byte position/normal/UV records as FLX7,
        // restoring duplicate vertices in their original order and precision.
        internal static byte[] ReadVertices(BinaryReader reader,int count,bool indexed) {
            if(count<1||count>65535||count%3!=0)throw new InvalidDataException("Fleet vertex count");
            if(!indexed)return ReadExactly(reader,count*32);
            int unique=reader.ReadInt32();
            if(unique<1||unique>count)throw new InvalidDataException("Fleet vertex dictionary");
            var dictionary=ReadExactly(reader,unique*32);
            var vertices=new byte[count*32];
            for(int j=0;j<count;j++){
                int index=reader.ReadUInt16();
                if(index>=unique)throw new InvalidDataException("Fleet vertex index");
                Buffer.BlockCopy(dictionary,index*32,vertices,j*32,32);
            }
            return vertices;
        }
    }
}
