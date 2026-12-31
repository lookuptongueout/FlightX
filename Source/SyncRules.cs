using System;
namespace DriftFlight {
    public static class SyncRules {
        // Never infer mod participation from a nearby car or a matching pose alone.
        public static bool DriverContact(int nativeId,int reportedId,float age,float gap,float speed)=>
            nativeId>=0&&nativeId!=int.MaxValue&&nativeId==reportedId&&age>=0&&age<.4f&&
            gap>=0&&gap<=3f+Math.Min(100f,Math.Max(0f,speed))*(age+.15f);
        public static bool Pose(bool id,float gap,float angle)=>gap>=0&&angle>=0&&gap<=(id?12:2.2f)&&angle<=(id?85:24);
        public static bool Spectating(bool online,bool watchPanel,bool remoteTarget)=>
            online&&(watchPanel||remoteTarget);
        public static bool SpectatorAnchor(bool watching,bool crashed,float age,float gap,float speed)=>
            watching&&!crashed&&age>=0&&age<.5f&&gap<=16f+speed*.56f;
        public static float FieldOfView(float baseline,float kph,float range){
            float u=Math.Min(1,Math.Max(0,(kph-45)/265f));
            return Math.Min(115,baseline+range*u*u*(3-2*u));
        }
        public static float PassRadius(bool warp)=>warp?200f:112f;
        public static float PassStrength(float kph,float closest,float approach,bool warp=false){
            float radius=PassRadius(warp);
            if(kph<155||closest>=radius||closest<0||approach<16)return 0;
            return Math.Min(1,(kph-130)/150f)*(1-closest/radius);
        }
        public static float FollowCorrection(float error)=>Math.Max(-38,Math.Min(38,error*9));
    }
}
