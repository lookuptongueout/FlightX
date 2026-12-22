namespace DriftFlight {
    // Coordinates in converted FLX metres, not full-size airframe dimensions.
    // Tip coordinates are sampled from the outer six percent of the span.
    internal sealed class CrewStation {
        internal readonly float X,Y,Z,Scale,TipY,TipZ;
        internal readonly bool Wide;
        CrewStation(float x,float y,float z,float s,float ty,float tz,bool wide=false){
            X=x;Y=y;Z=z;Scale=s;TipY=ty;TipZ=tz;Wide=wide;
        }
        internal static bool Cut(float minX,float minY,float minZ,float maxX,float maxY,float maxZ)=>
            maxZ>-.4f&&minZ<3.6f&&maxY>-.64f&&minY<.95f&&maxX> -1.45f&&minX<1.45f;
        internal static CrewStation For(string key){
            switch(key){
                case "f35":return new CrewStation(0,1,4.58f,1,0,-2.3f);
                case "f15":return new CrewStation(0,.99f,4.76f,1,-.14f,-4.6f);
                case "a10":return new CrewStation(0,.81f,4.86f,1,-.12f,-.9f);
                case "f16":return new CrewStation(0,.43f,3.05f,.96f,-.54f,-3.3f);
                case "f22":return new CrewStation(0,.59f,5.1f,1,-.81f,-4.12f);
                case "c130j":return new CrewStation(-.34f,-.70f,7.82f,.66f,-.11f,.14f,true);
                case "kc135":return new CrewStation(-.31f,-.54f,11.57f,.6f,-.59f,-5.38f,true);
                case "b1":return new CrewStation(-.34f,.1f,10.28f,.65f,-1.24f,-10.55f,true);
                case "b2":return new CrewStation(-.29f,.58f,4.43f,.6f,.03f,-4.94f,true);
                case "su27":return new CrewStation(0,.66f,5.75f,.95f,-.40f,-4.82f);
                case "mig29":return new CrewStation(0,.54f,2.75f,1,-.43f,-4.37f);
                case "su25":return new CrewStation(0,.39f,3.53f,.92f,-.66f,-2.34f);
                case "su57":return new CrewStation(0,.23f,4.47f,.90f,-.18f,-5.55f);
                case "an12":return new CrewStation(-.33f,-.65f,8.62f,.66f,-.08f,.27f,true);
                case "il76":case "il78":return new CrewStation(-.36f,-.55f,11.22f,.56f,-.67f,-2.49f,true);
                case "tu160":return new CrewStation(-.36f,-.55f,10.46f,.54f,-1.33f,-3.86f,true);
                case "tu22":return new CrewStation(0,-.4f,7.84f,.66f,-1.9f,-9.16f);
                case "tu95":return new CrewStation(-.29f,-.44f,11.29f,.58f,-1.24f,-3.59f,true);
                case "c172":return new CrewStation(-.26f,.65f,1.91f,.96f,.82f,1.27f,true);
                case "c208":return new CrewStation(-.31f,.49f,2.23f,.76f,.77f,.81f,true);
                case "spitfire":return new CrewStation(0,.51f,.65f,.89f,-.29f,1.76f);
                case "ah1s":return new CrewStation(0,.87f,1.95f,.93f,-.25f,.2f);
                case "mi24":return new CrewStation(0,1.02f,3.14f,1,-.72f,.2f);
                case "ah6":case "mh6":return new CrewStation(-.31f,.55f,.76f,.82f,-.25f,.2f,true);
                case "ka52":return new CrewStation(-.38f,.87f,2.03f,.9f,-.28f,.2f,true);
                default:return null;
            }
        }
    }
}
