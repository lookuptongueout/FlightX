using System;
using System.IO;
using System.Text;
using System.Security.Cryptography;
using System.Collections.Generic;

namespace DriftFlight.CarX {
    // A read-only data sidecar: meshes, textures and WAVs only.
    // The validated DLL contains the expected identity of the complete pack.
    internal sealed class AssetPack {
        readonly byte[] bytes;
        readonly Dictionary<string,ArraySegment<byte>> records=new Dictionary<string,ArraySegment<byte>>(StringComparer.Ordinal);
        internal AssetPack(string path):this(ReadPack(path)) {}
        static byte[] ReadPack(string path) {
            var info=new FileInfo(path);
            if(!info.Exists)throw new FileNotFoundException("FlightX aircraft assets are missing",path);
            if(info.Length!=AssetPackIdentity.ByteCount)throw new InvalidDataException("Wrong or incomplete FlightX asset pack (size mismatch).");
            return File.ReadAllBytes(path);
        }
        internal AssetPack(byte[] data) {
            if(data==null||data.Length!=AssetPackIdentity.ByteCount)throw new InvalidDataException("FlightX pack size mismatch.");
            bytes=data;
            using(var sha=SHA256.Create()) {
                string actual=BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","").ToLowerInvariant();
                if(!string.Equals(actual,AssetPackIdentity.Sha256,StringComparison.Ordinal))throw new InvalidDataException("Incorrect FlightX asset pack (checksum mismatch).");
            }
            using(var r=new BinaryReader(new MemoryStream(bytes,false),Encoding.ASCII)) {
                if(Encoding.ASCII.GetString(r.ReadBytes(5))!="FLXA1"||r.ReadInt32()!=AssetPackIdentity.EntryCount)throw new InvalidDataException("Unknown asset pack format.");
                for(int i=0;i<AssetPackIdentity.EntryCount;i++){
                    int nameLength=r.ReadInt32(),count=r.ReadInt32();
                    if(nameLength<1||nameLength>256||count<1||count>r.BaseStream.Length-r.BaseStream.Position-nameLength)
                        throw new InvalidDataException("Asset record bounds.");
                    string name=Encoding.ASCII.GetString(r.ReadBytes(nameLength));
                    if(!name.StartsWith("DriftFlight.",StringComparison.Ordinal)||name.IndexOfAny(new[]{'/', '\\'})>=0||
                        !(name.EndsWith(".flx",StringComparison.Ordinal)||name.EndsWith(".bin.gz",StringComparison.Ordinal)||
                          name.EndsWith(".wav.gz",StringComparison.Ordinal)||name.EndsWith(".jpg",StringComparison.Ordinal)||name.EndsWith(".png",StringComparison.Ordinal)))
                        throw new InvalidDataException("Invalid FlightX asset record name.");
                    int offset=(int)r.BaseStream.Position;
                    records.Add(name,new ArraySegment<byte>(bytes,offset,count));r.BaseStream.Position+=count;
                }
                if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException("Unexpected asset pack data.");
            }
        }
        internal void WriteTo(Stream destination)=>destination.Write(bytes,0,bytes.Length);
        internal int Count=>records.Count;
        internal Stream Open(string name) {
            if(!records.TryGetValue(name,out var segment))return null;
            return new MemoryStream(segment.Array,segment.Offset,segment.Count,false,false);
        }
    }
}
