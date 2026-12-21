using System;
namespace DriftFlight {
    // Cockpit artwork in eye-relative panel coordinates. The same raster is used in the offline preview.
    internal sealed class PanelFace {
        public const int W=768,H=240;
        public readonly byte[] Data=new byte[W*H*4];
        const int black=0x0c1115,white=0xe7ebdd,green=0x94fac1,brass=0xffb358;
        readonly string key;
        readonly int engines;
        public readonly bool Yoke,Side,Wide,Analog;
        public static bool HasYoke(string k)=>k=="c172"||k=="c208"||k=="c130j"||k=="kc135"||k=="an12"||k=="il76"||k=="il78"||k=="tu95"||k=="tu22";
        public PanelFace(string k){
            key=k;
            Side=k=="f16"||k=="f22";
            Yoke=HasYoke(k);
            Wide=Yoke||k=="tu160"||k=="b1"||k=="b2";
            engines=k=="c172"||k=="c208"||k=="spitfire"||k=="f16"?1:Wide&&k!="tu22"?4:2;
            Analog=k=="spitfire"||k=="c172"||k=="an12"||k=="il76"||k=="il78"||k=="tu95"||k=="tu22"||k=="su25"||k=="su27"||k=="mig29"||k=="tu160";
        }
        void Dot(int x,int y,int rgb){
            if((uint)x>=W||(uint)y>=H)return;
            int i=(x+(H-1-y)*W)*4;
            Data[i]=(byte)(rgb>>16);Data[i+1]=(byte)(rgb>>8);Data[i+2]=(byte)rgb;Data[i+3]=255;
        }
        void Rect(int x,int y,int w,int h,int rgb){
            for(int j=0;j<h;j++)for(int i=0;i<w;i++)Dot(x+i,y+j,rgb);
        }
        void Disc(int x,int y,int r,int rgb){
            for(int j=-r;j<=r;j++){
                int w=(int)Math.Sqrt(r*r-j*j);Rect(x-w,y+j,w*2+1,1,rgb);
            }
        }
        void Radial(int x,int y,int a,int b,float degrees,int rgb,int width=1){
            double t=degrees*Math.PI/180,s=Math.Sin(t),c=-Math.Cos(t);
            for(int i=a;i<=b;i++)Rect(x+(int)(i*s)-width/2,y+(int)(i*c)-width/2,width,width,rgb);
        }
        static readonly int[] font={31599,11415,29671,29647,23497,31183,31215,29257,31727,31695};
        void Digits(int x,int y,float value,int color,int size=2){
            int v=Math.Min(999,Math.Max(0,(int)Math.Round(value)));
            for(int k=1;k>=-1;k--){
                int f=font[v%10];v/=10;
                for(int i=0;i<15;i++)if((f&(1<<(14-i)))!=0)
                    Rect(x+(k*4+i%3-1)*size,y+(i/3-2)*size,size,size,color);
            }
        }
        void Dial(int x,int y,int r,float value,float max,int ink=white){
            Disc(x,y,r,0x657173);Disc(x,y,r-2,0x151a1e);Disc(x,y,r-6,black);
            for(int i=0;i<=40;i++)Radial(x,y,r-(i%5==0?15:10),r-7,i*7-140,i>=37?brass:ink,2);
            if(Analog){
                for(int j=0;j<5;j++){
                    double t=(j*65-130)*Math.PI/180;
                    int v=(int)(j*max/4);
                    Digits(x+(int)((r-21)*Math.Sin(t)),y-(int)((r-21)*Math.Cos(t)),v,ink,1);
                }
            }else Digits(x,y+r/2,value,ink,r<39?1:2);
            Radial(x,y,-7,r-12,280*Math.Min(1,value/max)-140,white,3);Disc(x,y,5,0x626763);
        }
        void Horizon(int x,int y,int r,float pitch,float roll){
            Disc(x,y,r+5,black);
            double s=Math.Sin(roll*Math.PI/180),c=Math.Cos(roll*Math.PI/180);
            for(int j=-r;j<=r;j++)for(int i=-r;i<=r;i++){
                if(i*i+j*j>r*r)continue;
                double dy=j*c-i*s-pitch*r/45,dx=i*c+j*s;
                int rgb=dy<0?0x306491:0x835435;
                if(Math.Abs(dy)<1.5||(Math.Abs(dx)<r*.24&&Math.Abs(Math.IEEERemainder(dy,r*.22))<1))rgb=white;
                Dot(x+i,y+j,rgb);
            }
            for(int i=-6;i<=6;i++)Radial(x,y,r-7,r,i*10,white,2);
            Rect(x-r/2,y-2,r/3,4,brass);Rect(x+r/6,y-2,r/3,4,brass);Disc(x,y,3,brass);
        }
        void Mfd(int x,int y,int w,int h){
            Rect(x,y,w,h,0x111519);Rect(x+3,y+3,w-6,h-6,0x303438);Rect(x+13,y+13,w-26,h-26,0x061616);
            for(int i=1;i<=5;i++){
                int a=x+w*i/6,b=y+h*i/6;
                Rect(a-5,y+4,10,6,0x81878a);Rect(a-5,y+h-10,10,6,0x81878a);
                Rect(x+4,b-5,6,10,0x81878a);Rect(x+w-10,b-5,6,10,0x81878a);
            }
        }
        public void Draw(float speed,float rpm,float pitch,float roll,float heading,float throttle,float climb){
            bool east=key.StartsWith("su")||key.StartsWith("tu")||key.StartsWith("il")||key=="an12"||key=="mig29";
            int plate=east&&Analog?0x336268:key=="c172"?0x716d5b:key=="spitfire"?0x324234:0x333a41;
            float knots=speed/1.852f,limit=key=="c172"?175:key=="c208"?225:600;
            Rect(0,0,W,H,plate);
            for(int x=8;x<W;x+=94)for(int y=7;y<H;y+=225){Disc(x,y,4,black);Rect(x-2,y,5,1,0x879399);}
            if(Analog){
                int mid=key=="c172"||Wide?239:384;
                Dial(mid-112,63,53,knots,limit);Horizon(mid,64,49,pitch,roll);
                Dial(mid+112,63,53,heading,360);Dial(mid-112,177,52,throttle*100,100);
                Dial(mid,177,52,heading,360,green);Dial(mid+112,177,52,Math.Abs(climb),50);
                int offset=Wide?474:606;
                for(int i=0;i<engines;i++)Dial(offset+i%2*90,63+i/2*105,42,rpm*100,100);
                if(!Wide){Dial(62,75,46,rpm*100,100);Dial(146,153,42,throttle*100,100);}
                if(engines<=2){
                    if(key=="spitfire"||key=="su25"||key=="mig29"){
                        Dial(offset,164,41,Math.Abs(climb),50);
                        for(int i=0;i<4;i++){Disc(offset+69,117+24*i,9,black);Disc(offset+69,119+24*i,5,i==0?brass:white);}
                    }else{Mfd(offset-42,127,165,92);Digits(offset+40,173,heading,green,4);}
                }
                if(Wide){for(int i=0;i<9;i++){
                    Rect(633,26+i*21,109,16,black);
                    if(key=="c172"){Disc(647,34+i*21,6,white);Disc(728,34+i*21,6,white);Rect(664,31+i*21,44,6,brass);}
                    else Rect(641,31+i*21,(int)(83*rpm),5,i%3==2?brass:green);
                }}
            }else if(key=="f16"){
                Mfd(36,21,210,198);Mfd(522,21,210,198);
                Horizon(141,120,64,pitch,roll);
                Digits(141,43,heading,green);Digits(66,121,knots,white);
                Dial(318,76,54,knots,limit);Dial(445,76,54,rpm*100,100);
                for(int j=0;j<3;j++)for(int i=0;i<6;i++){
                    Rect(287+33*i,145+24*j,26,19,black);Rect(296+33*i,151+24*j,8,4,white);
                }
                for(int j=0;j<36;j++)Radial(627,120,j%3==0?60:65,70,j*10-heading,green,2);
                Digits(627,120,heading,white,4);Radial(627,120,26,57,0,brass,2);
            }else{
                int middle=Wide?166:384;
                bool mixed=key=="f15"||key=="a10"||key=="f16"||key=="kc135";
                Mfd(middle-124,10,248,220);
                Horizon(middle,120,70,pitch,roll);
                Digits(middle,35,heading,green);Digits(middle-91,118,knots,white);Digits(middle+90,118,rpm*100,green);
                for(int j=0;j<14;j++){Rect(middle-97,51+j*10,j%2==0?10:6,2,green);Rect(middle+91,51+j*10,6,2,green);}
                int x=Wide?302:38;
                Mfd(x,10,207,220);
                for(int i=0;i<engines;i++){
                    int xx=x+103+(i*2+1-engines)*19;
                    Rect(xx-9,45,18,115,0x233831);Rect(xx-7,160-(int)(rpm*115),14,(int)(rpm*115),green);
                    Digits(xx,179,rpm*100,white);
                }
                Rect(x+29,198,(int)(145*throttle),4,brass);
                x=Wide?519:525;
                if(key=="b2"||key=="su57"){
                    Mfd(x,10,207,107);Mfd(x,123,207,107);
                    for(int j=0;j<5;j++){Rect(x+23,32+j*13,153,2,0x24443e);Rect(x+23,32+j*13,6+(int)(135*(j==0?throttle:rpm)),3,green);}
                    Digits(x+102,176,heading,green,4);
                    for(int i=-3;i<=3;i++)Rect(x+102+20*i,144,2,i==0?10:6,white);
                }else if(mixed){Dial(x+55,66,51,knots,limit);Dial(x+160,66,51,rpm*100,100);Dial(x+55,175,49,heading,360);Horizon(x+158,174,44,pitch,roll);}
                else{
                    Mfd(x,10,207,220);
                    for(int i=0;i<36;i++)Radial(x+103,120,i%3==0?61:70,76,i*10-heading,green,2);
                    Radial(x+103,120,25,63,0,brass,3);Digits(x+103,120,heading,white,4);
                }
            }
        }
    }
}
