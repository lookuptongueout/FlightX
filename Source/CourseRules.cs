using System;

namespace DriftFlight
{
    // Pure game-course generation and scoring: used by the live Unity presentation and offline tests.
    public static class CourseRules
    {
        public const int GateCount=50;
        public const float Clearance=4.5f,SpacingFactor=.65f;
        // Four weaving lanes connected by progressively banked switchbacks.
        // A compact footprint, rather than 50 gates in a line or a simple orbit.
        // Headings reflect actual travel between gate centres, in degrees.
        static readonly float[] layoutHeadings={
           0,-30,-43,-12,35,48,16,-29,12,
           49,91,132,164,
           196,222,190,149,136,175,209,221,171,
           132,91,51,18,
           -18,-42,-9,33,46,12,-30,-46,-4,
           42,84,128,161,
           199,224,193,150,133,173,212,219,180,151
        };
        static readonly float[] oldLengths={.78f,.85f,.88f,.89f,.93f,.82f,.9f,.92f,.82f,.92f,.86f};
        static readonly float[] elevations={
           0,16,32,49,27,9,25,46,62,48,30,15,28,
           46,65,45,24,11,32,56,76,52,32,16,34,
           54,72,49,30,8,26,51,69,84,60,39,24,43,
           63,80,60,38,17,34,57,85,66,46,65,48
        };
        static readonly float[] widths={22,18,16,15,18,15,17,16,18,16,15};
        public static string Name(int variant)=>new[]{"Canyon Weave • 50","Climb and Dive • 50","Technical Switchbacks • 50"}[Math.Abs(variant%3)];
        public struct Point {public float X,Z,Height,Radius,HalfHeight,Bank;}
        static float Heading(int leg,int variant){
            if(variant==1)return layoutHeadings[leg]*-1;
            // Third route has a slightly offset heading at each leg, so not just a mirror.
            if(variant==2)return layoutHeadings[leg]+(float)(8*Math.Sin(leg*.63));
            return layoutHeadings[leg];
        }
        public static Point Layout(int index,float radius,float lead,int variant=0)
        {
            if(index<0||index>=GateCount)throw new ArgumentOutOfRangeException(nameof(index));
            variant=Math.Abs(variant%3);
            float x=0,z=lead;
            for(int i=0;i<index;i++){
                double rad=Heading(i,variant)*Math.PI/180;
                float length=radius*oldLengths[(i+variant*3)%oldLengths.Length]*SpacingFactor;
                x+=length*(float)Math.Sin(rad);z+=length*(float)Math.Cos(rad);
            }
            float turn=index==0||index==GateCount-1?0:Heading(index,variant)-Heading(index-1,variant);
            float bank=Math.Max(-48,Math.Min(48,-turn*.88f));
            float size=Math.Max(.79f,Math.Min(1f,radius/112f));
            float altitude=variant==1?(index==0?0:elevations[index]+(float)(7*Math.Sin(index*.57))):variant==2?(index==0?0:elevations[index]+(float)(6*Math.Sin(index*.91))):elevations[index];
            return new Point {X=x,Z=z,Height=altitude*Math.Max(.72f,radius/120f),
                Radius=(index==0||index==GateCount-1?22f:widths[index%widths.Length])*size,
                HalfHeight=(index==0||index==GateCount-1?16f:Math.Abs(bank)>30?10.5f:13.8f)*size,Bank=bank};
        }
        // Gate inner aperture is exactly the visual ellipse. Centre crossings
        // are accepted in either direction, with order enforced by CourseRun.
        // A clipped wing can cost time, but never invalidates a centre pass.
        public static Pass CrossEllipse(float ax,float ay,float az,float bx,float by,float bz,float width,float height,out float fraction){
            fraction=0;float dz=bz-az;
            if(Math.Abs(dz)<1e-7f||!((az<=0&&bz>=0)||(az>=0&&bz<=0)))return Pass.None;
            fraction=Math.Max(0,Math.Min(1,-az/dz));
            float x=ax+(bx-ax)*fraction,y=ay+(by-ay)*fraction;
            if(FitsEllipse(x,y,width+.25f,height+.25f))return Pass.Clear;
            if(FitsEllipse(x,y,width+2f,height+2f))return Pass.Frame;
            if(FitsEllipse(x,y,width+8f,height+8f))return Pass.Miss;
            return Pass.None;
        }
        public static bool FitsEllipse(float x,float y,float width,float height) =>
            x*x/(width*width)+y*y/(height*height)<=1f;
        public static bool BankAligned(float rightX,float rightY,float toleranceDegrees){
            float a=(float)(Math.Atan2(Math.Abs(rightY),Math.Abs(rightX))*180/Math.PI);
            return a<=toleranceDegrees;
        }
        public enum Pass {None, Clear, Frame, Miss, WrongWay, ClearWithClip}

        // Swept segment in gate-local coordinates: ring is in the XY plane and
        // +Z is the required direction. No speed-dependent tunnelling or proxy colliders.
        public static Pass Cross(float ax,float ay,float az,float bx,float by,float bz,
                                 float radius,out float fraction)
        {
            fraction=0;
            if(!((az<0&&bz>=0)||(az>0&&bz<=0)))return Pass.None;
            float delta=bz-az;if(Math.Abs(delta)<1e-6f)return Pass.None;
            fraction=-az/delta;
            float x=ax+(bx-ax)*fraction,y=ay+(by-ay)*fraction;
            float r2=x*x+y*y;
            if(r2>(radius+10f)*(radius+10f))return Pass.None; // unrelated traversal
            if(delta<0)return Pass.WrongWay;
            float clear=Math.Max(1,radius-Clearance);
            if(r2<=clear*clear)return Pass.Clear;
            float outer=radius+Clearance+radius*.045f;
            return r2<=outer*outer?Pass.Frame:Pass.Miss;
        }
    }

    public sealed class CourseRun
    {
        public int Next{get;private set;}
        public int Preview=>Next+1<CourseRules.GateCount?Next+1:-1;
        public int Clips{get;private set;}
        public int Misses{get;private set;}
        public float Elapsed{get;private set;}
        public float Best{get;private set;}=-1;
        public float Penalty=>Clips*3f;
        public float Score=>Elapsed+Penalty;
        public bool Started=>Next>0;
        public bool Finished=>Next>=CourseRules.GateCount;
        public void Restart(){Next=Clips=Misses=0;Elapsed=0;}
        public void Tick(float dt){if(Started&&!Finished&&dt>0)Elapsed+=dt;}
        public bool Crossing(int index,CourseRules.Pass pass,float dt,float fraction){
            if(Finished||index!=Next)return false;
            if(pass==CourseRules.Pass.Frame){Clips++;return false;}
            if(pass==CourseRules.Pass.Miss||pass==CourseRules.Pass.WrongWay){Misses++;return false;}
            if(pass!=CourseRules.Pass.Clear&&pass!=CourseRules.Pass.ClearWithClip)return false;
            if(pass==CourseRules.Pass.ClearWithClip)Clips++;
            float tail=Math.Max(0,dt)*(1-Math.Max(0,Math.Min(1,fraction)));
            if(Next==0)Elapsed=tail;
            Next++;
            if(Finished){Elapsed=Math.Max(0,Elapsed-tail);if(Best<0||Score<Best)Best=Score;}
            return true;
        }
    }
}
