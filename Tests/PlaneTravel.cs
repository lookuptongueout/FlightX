using DriftFlight;
using System.Numerics;

// Measure actual mesh travel about the exported local axis. A non-zero angle
// with the hinge detached from the skin is not sufficient.
internal sealed class PlaneTravel {
    readonly AircraftProfile plane;
    readonly bool[] response = new bool[6];

    public PlaneTravel(AircraftProfile profile) { plane = profile; }

    public void Sample(int kind, int side, Vector3 axis, byte[] data) {
        if (kind is not (1 or 3 or 4 or 11 or 13 or 14 or 15)) return;
        if (Math.Abs(axis.Length()-1) > .01f) throw new Exception("Invalid hinge on "+plane.Key);
        float Angle(float p,float r,float y) => PlaneControls.Deflection(plane,kind,side,p,r,y,0,0,false);
        if (Angle(0,0,0)!=0) throw new Exception("Uncommanded surface on "+plane.Key);
        for (int index=0; index<6; index++) {
            int sign=index%2==0 ? -1 : 1;
            int control=index/2;
            float angle=control==0 ? Angle(sign,0,0) : control==1 ? Angle(0,sign,0) : Angle(0,0,sign);
            if (angle==0) continue;
            var rotation=Quaternion.CreateFromAxisAngle(axis,angle*MathF.PI/180);
            for (int i=0;i<data.Length;i+=32) {
                var v=new Vector3(BitConverter.ToSingle(data,i),BitConverter.ToSingle(data,i+4),BitConverter.ToSingle(data,i+8));
                var delta=Vector3.Transform(v,rotation)-v;
                float travel=control==0 ? sign*delta.Y : control==1 ? sign*side*delta.Y :
                    kind==3 ? sign*delta.X : side==sign ? (kind==13 ? delta.Y : -delta.Y) : 0;
                if (travel>.025f) { response[index]=true; break; }
            }
        }
    }
    public bool Complete => response.All(x=>x);
}
