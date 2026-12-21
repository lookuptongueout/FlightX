using DriftFlight;
using static System.MathF;
using System.Numerics;
const int W=1440,H=820;
var img=new Vector3[H,W];
void Save(string name){
    using var b=new BinaryWriter(File.Create("../visual181/"+name+".bmp"));
    b.Write((short)19778);b.Write(54+W*H*3);b.Write(0);b.Write(54);b.Write(40);b.Write(W);b.Write(H);b.Write((short)1);b.Write((short)24);
    for(int j=0;j<6;j++)b.Write(0);
    for(int y=H-1;y>=0;y--)for(int x=0;x<W;x++){
        var p=Vector3.Clamp(img[y,x],Vector3.Zero,Vector3.One)*255;b.Write((byte)p.Z);b.Write((byte)p.Y);b.Write((byte)p.X);
    }
}
void Bg(bool check){
    for(int y=0;y<H;y++)for(int x=0;x<W;x++){
        int m=y%360;
        var t=new Vector3(.045f,.073f,.104f);
        if(check&&y>134&&y<770&&x%450<436&&x>=36&&x<1386&&x%450>=36){
            float k=(y-134)/640f;
            t=new Vector3(.28f,.39f,.52f)*(1-k*.65f)+new Vector3(.08f,.025f,.04f);
            if((x/32+y/32)%2==0)t*=.82f;
        }
        img[y,x]=t;
    }
}
Bg(false);
string[] keys={"f16","b2","spitfire","c130j","su27","c172"};
for(int i=0;i<keys.Length;i++){
    var d=new PanelFace(keys[i]);d.Draw(i==5?142:423,.82f,6,17,238,.78f,8);
    for(int y=0;y<194;y++)for(int x=0;x<620;x++){
        int j=4*((239-y*240/194)*768+x*768/620);
        img[119+i/2*232+y,66+i%2*688+x]=new Vector3(d.Data[j],d.Data[j+1],d.Data[j+2])/255;
    }
}
Save("panels");Bg(true);
void Draw(int kind,float cx,float cy,float w,float h,float alpha,Vector3 tint){
    for(int y=MaxInt(0,(int)(cy-h/2));y<H&&y<cy+h/2;y++)
    for(int x=MaxInt(0,(int)(cx-w/2));x<W&&x<cx+w/2;x++){
        float u=(x-cx)/w+.5f,v=.5f-(y-cy)/h;
        if(u<0||v>1)continue;
        float r=1,g=1,b=1,a=Pow(Max(0,1-4*((u-.5f)*(u-.5f)+(v-.5f)*(v-.5f))),3.7f);
        if(kind>=0)FxField.Sample(kind,u,v,out r,out g,out b,out a);
        img[y,x]=Vector3.Lerp(img[y,x],new Vector3(r,g,b)*tint,Clamp01(alpha*a));
    }
}
int MaxInt(int a,int b)=>Math.Max(a,b);
float Clamp01(float a)=>Min(1,Max(0,a));
for(int n=0;n<3;n++){
    int cx=236+450*n;
    float flame=new[]{.17f,.62f,1f}[n],r=31,length=r*flame*10.2f;
    int x0=cx-145;
    Draw(-1,x0,227,2.1f*r,2.1f*r,.22f+.49f*flame,new(1,.54f,.16f));
    if(length>r*1.39f)Draw(0,x0+length/2,227,r*10.2f*flame,r*2.68f,flame,Vector3.One);
    for(int j=0;j<42;j++){
        float t=(j+.35f)/42,pulse=Pow(.5f+.5f*Cos(32*t),4),strength=.44f*flame*(1-t*t);
        float d=r*(2.52f-1.36f*t),l=d*(.26f+.32f*pulse);
        Draw(-1,x0+length*t,227,d,d,.19f*strength,new(.4f,.35f,1));
        Draw(-1,x0+length*t,227,l,l,.55f*pulse*strength,new(1,.44f+.35f*pulse,.31f));
    }
    float age=new[]{.36f,1.12f,3.6f}[n],scale=5;
    var rng=new Random(91);
    for(int i=-1;i<7;i++){
        float z=Cos(i*6.283f/7),v=Sin(i*6.283f/7);
        float x=i<0?0:z*(1+rng.NextSingle()*7),y=i<0?3:2+rng.NextSingle()*5;
        float vx=i<0?0:z*(2+4*rng.NextSingle()),vy=i<0?12:4+7*rng.NextSingle();
        float t=age/(i<0?1.85f:1.6f+rng.NextSingle()*.65f);
        float w=scale*(i<0?8+24*t:9+17*t);
        if(t<1)Draw(1,cx+scale*(x+age*vx),493-scale*(y+age*vy),w,w,1-t*t,Vector3.Lerp(new(1.18f,1.08f,.98f),new(.51f,.25f,.13f),Clamp01(t*1.4f)));
        t=age/(i<0?6.7f:5.8f);w=scale*(i<0?9+32*t:7+(19+11*rng.NextSingle())*t);
        Draw(2,cx+scale*(x+age*vx*.85f),493-scale*(y+(i<0?1:1.5f+rng.NextSingle()*3.5f)+age*(i<0?8:vy*.85f)),w,w,Clamp01((t-.05f)*6)*(1-t*t),new(.65f,.64f,.65f));
    }
    float mix=n*.5f;
    for(int i=0;i<36;i++){
        float u=i/35f,w=9.6f+50*u,y=570+147*u;
        Draw(-1,cx,y,2.9f*w,2.9f*w,(.029f+.042f*mix)*Min(1,147/(4*w)),new(.12f,.87f,1));
        for(int k=-1;k<=1;k+=2)Draw(-1,cx+k*w,y,9.8f,9.8f,.12f,new(.24f,.95f,1));
    }
    for(int i=0;i<4;i++)for(int j=0;j<74;j++){
        float u=i==3?1:.14f+i/3f,w=9+51*u,a=j*6.283f/74;
        Draw(-1,cx+Cos(a)*w,570+147*u+Sin(a)*w*.24f,w*.225f,w*.225f,i==3?.68f:.63f*mix*Sin(u*PI),i==3?new(.27f,1,1):new(.78f,.52f,1));
    }
}
Save("effects");

Bg(false);
var data=new DriftFlight.CarX.PilotData(File.OpenRead("Source/Assets/Pilot.bin"));
float[,] depth=new float[H,W];
void Pilot(int cx,float yaw,bool period){
    float co=Cos(yaw),si=Sin(yaw);
    foreach(var part in data.Parts.Where(p=>p.Used(period))){
        var v=part.Points;
        Vector3 P(int i){
            float x=v[i],y=v[i+1],z=v[i+2]+.15f;
            return new Vector3(cx-620*(co*x+si*z),190-620*y,co*z-si*x+2);
        }
        for(int j=0;j<v.Length;j+=15){
            var a=P(j);var b=P(j+5);var c=P(j+10);var ab=b-a;var ac=c-a;
            float det=ab.X*ac.Y-ac.X*ab.Y;if(Abs(det)<.001f)continue;
            var norm=Vector3.Normalize(Vector3.Cross(new(ab.X,ab.Y,-620*ab.Z),new(ac.X,ac.Y,-620*ac.Z)));
            if(norm.Z>0)norm=-norm;
            float intensity=.49f+.66f*Max(0,Vector3.Dot(norm,new(-.4f,-.79f,-.46f)));
            int left=(int)Min(a.X,Min(b.X,c.X)),right=(int)Max(a.X,Max(b.X,c.X));
            int y0=(int)Min(a.Y,Min(b.Y,c.Y)),y1=(int)Max(a.Y,Max(b.Y,c.Y));
            for(int y=y0;y<=y1&&y<738;y++)for(int x=left;x<=right;x++){
                if(x<cx-220||x>=cx+220||y<89)continue;
                float k=((x-a.X)*ac.Y-(y-a.Y)*ac.X)/det,l=((y-a.Y)*ab.X-(x-a.X)*ab.Y)/det;
                if(k<0||l<0||k+l>1)continue;
                float z=a.Z+ab.Z*k+ac.Z*l;
                if(z<=depth[y,x])continue;
                depth[y,x]=z;
                Vector3 col=part.Name=="Flight shell"?new(.49f,.53f,.52f):part.Name=="Sun visor"?new(.035f,.072f,.095f):new(.12f,.13f,.115f);
                if(part.Skin>=0){
                    float uv(int s)=>v[j+s]*(1-k-l)+v[j+s+5]*k+v[j+s+10]*l;
                    int t=3*((((int)(uv(4)*512))&511)*512+(((int)(uv(3)*512))&511));
                    var tex=data.Fabric[part.Skin];col=new Vector3(tex[t],tex[t+1],tex[t+2])/255;
                    if(!period&&(part.Name.StartsWith("Pilot-")||part.Name=="Collar"))col*=new Vector3(.43f,.54f,.46f);
                    if(!period&&part.Name=="Mask")col*=new Vector3(.32f,.42f,.42f);
                }
                img[y,x]=intensity*col+(part.Name=="Sun visor"?new Vector3(.62f,.8f,.9f)*Pow(Max(0,Vector3.Dot(norm,new(.18f,-.35f,-.92f))),27):Vector3.Zero);
            }
        }
    }
}
Pilot(241,.7f,false);Pilot(726,-.22f,false);Pilot(1200,-.75f,true);Save("pilots");
