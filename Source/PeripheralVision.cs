using UnityEngine;
namespace DriftFlight.CarX {
    internal sealed class PeripheralVision {
        Texture2D mask;
        public void Draw(float dim){
            if(dim<.002f||Event.current.type!=EventType.Repaint)return;
            if(!mask){
                const int size=256;
                var pixels=new Color32[size*size];
                for(int y=0;y<size;y++)for(int x=0;x<size;x++){
                    float opacity=FlightTuning.PeripheralMask((x+.5f)*2/size-1,(y+.5f)*2/size-1);
                    pixels[y*size+x]=new Color32(0,0,0,(byte)(opacity*255+.5f));
                }
                mask=new Texture2D(size,size,TextureFormat.RGBA32,false);
                mask.wrapMode=TextureWrapMode.Clamp;mask.filterMode=FilterMode.Bilinear;
                mask.SetPixels32(pixels);mask.Apply(false,true);
            }
            var old=GUI.color;
            try{
                GUI.color=new Color(1,1,1,Mathf.Min(.75f,dim));
                GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),mask);
            }finally{GUI.color=old;}
        }
        public void Dispose(){if(mask)Object.Destroy(mask);mask=null;}
    }
}
