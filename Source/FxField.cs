using System;
namespace DriftFlight {
    // CPU-generated RGBA textures shared by the in-game renderer and the offline proof.
    public static class FxField {
        static float Clip(float x)=>Math.Max(0,Math.Min(1,x));
        static float Mix(float a,float b,float t)=>a+(b-a)*t;
        static float Hash(int x,int y){
            unchecked{
                uint k=(uint)(x*1597334677+y*381201);
                k=(k^(k>>16))*2246822519u;
                return (k^(k>>13))/4294967295f;
            }
        }
        static float Noise(float a,float b){
            int x=(int)Math.Floor(a),y=(int)Math.Floor(b);float u=a-x,v=b-y;
            u=u*u*(3-2*u);v=v*v*(3-2*v);
            return Mix(Mix(Hash(x,y),Hash(x+1,y),u),Mix(Hash(x,y+1),Hash(x+1,y+1),u),v);
        }
        static float Fog(float x,float y)=>.45f*Noise(x,y)+.27f*Noise(x*2.13f,y*2.13f)+
            .16f*Noise(x*4.25f,y*4.25f)+.08f*Noise(x*8.7f,y*8.7f)+.04f*Noise(x*17,y*17);
        static float Gauss(float d)=>(float)Math.Exp(-d*d);
        public static void Sample(int kind,float x,float y,out float r,out float g,out float b,out float a){
            float h=2*y-1;
            if(kind==0){
                // The plume begins at x=0. Shock cells contract then spread down the jet.
                float f=Fog(x*23,h*4);
                float width=.87f-.28f*x+.095f*(f-.5f);
                float d=Math.Abs(h+(f-.5f)*.18f*x)/width;
                float cell=Math.Abs((float)Math.Sin((x*5.55f+x*x*.72f+.12f*(f-.5f))*Math.PI));
                float hot=Gauss(d*(2.9f+cell*2.6f))*(.48f+.45f*Gauss(cell*2))+
                    Gauss((d-cell*.38f)*6)*.28f*(1-x);
                hot=hot*(.57f+f*.7f)*(1-x*.75f);
                float core=Gauss(d*2.5f)*Gauss(x*5);
                float warm=Clip(hot+core*.85f);
                r=Clip(.31f+.92f*warm+f*.18f);g=Clip(.23f+.50f*warm+core*.34f+f*.15f);
                b=Clip(1-warm*.62f+core*.24f);
                a=Clip((.57f+warm*.51f)*Gauss(d*1.62f)*(1-x*x)*(.72f+.54f*f)*Clip((1-d)*5));
                return;
            }
            float u=x*2-1;
            float rad=(float)Math.Sqrt(u*u+h*h);
            float warp=Fog(u*3+12,h*3+7);
            float noise=Fog(u*6+warp*3,h*6+warp*2+31);
            float density=Clip((.81f-rad+(warp-.48f)*.65f+(noise-.5f)*.58f)*6)*Clip((1-rad)*9);
            float light=Clip(.84f+noise*.84f+warp*.36f-rad*.69f);
            if(kind==1){
                float heat=Clip(1.27f-rad*1.15f+(noise-.49f)*1.88f+(warp-.48f)*.8f);
                r=Clip(.19f+heat*1.87f);g=Clip(.1f+heat*heat*.94f);b=Clip(.062f+.13f*heat+.62f*heat*heat*heat*heat);
                a=density*(.74f+.26f*heat);
            }else{
                float value=Clip(.55f+(noise-.5f)*.85f+(warp-.5f)*.61f+h*.21f-rad*.21f);
                r=value;g=value*.94f;b=value*.9f;a=density*light*.64f;
            }
        }
    }
}
