using System;
using System.IO;
using System.Collections.Generic;
namespace DriftFlight.CarX {
    internal sealed class PilotData {
        internal sealed class Panel {
            public string Name;
            public int Skin;
            public float[] Points;
            public bool Head=>!(Name.StartsWith("Pilot-")||Name.StartsWith("Boot-"));
            public bool Used(bool period)=>period?Name!="Flight shell"&&Name!="Sun visor":Name!="Lens"&&Name!="Frame"&&Name!="Strap";
        }
        internal readonly List<Panel> Parts=new List<Panel>();
        internal readonly byte[][] Fabric=new byte[3][];
        // Original 512x512, 3 channel, RLE SGI files from the pilot model.
        static byte[] Rgb(byte[] data){
            int Read(int p)=>data[p]*16777216+data[p+1]*65536+data[p+2]*256+data[p+3];
            if(Read(0)!=0x01da0101||Read(6)!=0x02000200||data[11]!=3)throw new InvalidDataException("Pilot texture format");
            byte[] rgb=new byte[512*512*3];
            for(int ch=0;ch<3;ch++)for(int y=0;y<512;y++){
                int offset=Read(512+(ch*512+y)*4),x=0;
                while(true){
                    int tag=data[offset++],len=tag&127;if(len==0)break;
                    if(x+len>512)throw new InvalidDataException("Pilot texture line");
                    bool literal=(tag&128)!=0;
                    for(int k=0;k<len;k++)rgb[3*(y*512+x++)+ch]=data[offset+(literal?k:0)];
                    offset+=literal?len:1;
                }
                if(x!=512)throw new InvalidDataException("Pilot texture truncated");
            }
            return rgb;
        }
        internal PilotData(Stream source){
            using(var r=new BinaryReader(source)){
                if(r.ReadInt32()!=0x31505846)throw new InvalidDataException("Pilot format");
                for(int i=0;i<3;i++)Fabric[i]=Rgb(r.ReadBytes(r.ReadInt32()));
                int count=r.ReadInt32();if(count<20||count>40)throw new InvalidDataException("Pilot parts");
                for(int i=0;i<count;i++){
                    var p=new Panel{Name=r.ReadString(),Skin=r.ReadSByte()};
                    int n=r.ReadInt32();if(n<3||n>65535||n%3!=0)throw new InvalidDataException("Pilot geometry");
                    p.Points=new float[n*5];
                    for(int j=0;j<p.Points.Length;j++)p.Points[j]=r.ReadSingle();
                    Parts.Add(p);
                }
            }
        }
    }
}
