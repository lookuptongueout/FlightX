using System;
using System.IO;
namespace DriftFlight {
    // Short, original mono PCM pass. Swept engine harmonics, filtered air and a receding tail.
    public static class FlybySound {
        public static void Write(Stream stream,bool propeller){
            const int rate=32000,frames=67200;
            using(var w=new BinaryWriter(stream,System.Text.Encoding.ASCII,true)){
                w.Write(0x46464952);w.Write(36+frames*2);w.Write(0x45564157);
                w.Write(0x20746d66);w.Write(16);w.Write((short)1);w.Write((short)1);
                w.Write(rate);w.Write(rate*2);w.Write((short)2);w.Write((short)16);
                w.Write(0x61746164);w.Write(frames*2);
                var noise=new Random(181);double rumble=0,broad=0,phase=0,bass=0;
                for(int i=0;i<frames;i++){
                    double t=i/(double)rate, x=t-.43;
                    double shift=1-.25*Math.Tanh(x*11);
                    phase+=Math.PI*2*(propeller?76:133)*shift/rate;
                    double white=noise.NextDouble()*2-1;
                    rumble+=.045*(white-rumble);bass+=.009*(rumble-bass);
                    broad+=(.35-.18*Math.Tanh(x*4))*(white-broad);
                    double envelope=Math.Exp(x<0?x*9:-x*2.25)*Math.Min(1,t*18)*Math.Min(1,(2.1-t)*10);
                    double fan=propeller?.25*Math.Sin(phase)+.11*Math.Sin(phase*2):.07*Math.Sin(phase*4.13)+.04*Math.Sin(phase*7.93);
                    double sound=(rumble*2.1+bass*3+broad*.5+fan)*envelope;
                    w.Write((short)(Math.Tanh(sound*1.65)*30000));
                }
            }
        }
    }
}
