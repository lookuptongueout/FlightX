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
                case "b1":return new CrewStation(-.34f,.1f,10.28f,.65f,-1.24f,-10.55f,true);
                case "b2":return new CrewStation(-.29f,.58f,4.43f,.6f,.03f,-4.94f,true);
                case "an12":return new CrewStation(-.33f,-.65f,8.62f,.66f,-.08f,.27f,true);
                case "il76":case "il78":return new CrewStation(-.36f,-.55f,11.22f,.56f,-.67f,-2.49f,true);
                case "tu160":return new CrewStation(-.36f,-.55f,10.46f,.54f,-1.33f,-3.86f,true);
                case "falcon":return new CrewStation(0.000000f,-0.067600f,3.900000f,0.760000f,1.944648f,1.121984f);
                case "sabre":return new CrewStation(0.000000f,0.603000f,5.760000f,0.750000f,-0.642347f,-3.352190f);
                case "seraph":return new CrewStation(0.000000f,0.170000f,8.585001f,0.940000f,-0.137320f,2.616838f);
                case "banshee":return new CrewStation(0.000000f,0.100000f,5.050000f,0.940000f,-1.464378f,2.597457f);
                case "pelican":return new CrewStation(0.000000f,0.200000f,10.460546f,0.940000f,1.467936f,3.642002f);
                case "ah6":return new CrewStation(0.407000f,0.528000f,1.650000f,0.840000f,1.109319f,0.704622f,true);
                case "mh6":return new CrewStation(0.399000f,0.348000f,2.265000f,0.940000f,1.578126f,-0.392248f,true);
                case "ah64":return new CrewStation(0.000000f,-0.210040f,2.969040f,0.940000f,0.824066f,1.374579f);
                case "ah1s":return new CrewStation(0.034000f,0.156000f,3.310000f,0.790000f,1.545810f,1.704453f);
                case "ka52":return new CrewStation(-0.229100f,-0.276500f,3.081000f,0.920000f,1.320071f,0.657534f,true);
                case "mi28":return new CrewStation(0,1.395f,1.27f,1.02f,.15f,-.83f);
                case "f15":return new CrewStation(0.000000f,0.214500f,4.953000f,0.940000f,-1.208352f,-4.107687f);
                case "f16":return new CrewStation(-0.026000f,0.097000f,3.040000f,1.065000f,-0.918037f,-2.349885f);
                case "f22":return new CrewStation(0.000000f,0.140000f,5.328000f,0.940000f,-1.155145f,-3.748293f);
                case "su27":return new CrewStation(0.000000f,0.056000f,4.913000f,0.890000f,-0.980934f,-4.546567f);
                case "su57":return new CrewStation(0.000000f,0.277200f,5.563800f,0.940000f,-0.742065f,-4.302685f);
                case "a10":return new CrewStation(0.000000f,1.074000f,5.191000f,0.940000f,0.221877f,-0.355321f);
                case "mig29":return new CrewStation(0.000000f,0.731000f,3.139000f,0.940000f,-0.501945f,-4.617291f);
                case "su25":return new CrewStation(0.000000f,0.503750f,3.363500f,0.940000f,-0.524291f,-2.048867f);
                case "spitfire":return new CrewStation(0.000000f,0.319000f,0.506000f,0.850000f,-0.627263f,1.837034f);
                case "c172":return new CrewStation(-0.190000f,0.348000f,1.654000f,0.980000f,0.739521f,1.433561f,true);
                case "c208":return new CrewStation(-0.298000f,0.061000f,1.775000f,0.940000f,0.328361f,0.852634f,true);
                case "c130j":return new CrewStation(-0.360000f,-1.346000f,7.740000f,0.680000f,-0.519183f,1.037000f,true);
                case "kc135":return new CrewStation(-0.170000f,-1.465000f,11.930000f,0.680000f,-1.008539f,-4.029615f,true);
                case "tu22":return new CrewStation(-0.042000f,-0.307000f,8.060000f,0.610000f,-1.812768f,-8.517612f);
                case "tu95":return new CrewStation(-0.098000f,-0.989000f,10.550000f,0.600000f,-1.237531f,-2.437651f);
                default:return null;
            }
        }
    }
}
