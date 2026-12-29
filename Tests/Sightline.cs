using System.Numerics;
using System.IO.Compression;
using DriftFlight;
using DriftFlight.CarX;
internal static class Sightline {
    internal static int Check(string file,CrewStation station,bool imported=false){
        using var gz=new GZipStream(File.OpenRead(file),CompressionMode.Decompress);
        using var r=new BinaryReader(gz);
        bool packed=new string(r.ReadChars(4))=="FLX8";
        r.ReadBytes(100);r.ReadBytes(r.ReadInt32()*16);
        int tex=r.ReadInt32();for(int t=0;t<tex;t++){r.ReadBytes(r.ReadInt32());r.ReadBytes(r.ReadInt32());}
        int parts=r.ReadInt32();
        Vector3 eye=new(station.X,station.Y,station.Z);
        List<Vector3> rays=new();
        // A modeled windscreen frame may legitimately cross the outer field of view.
        if(imported && (Path.GetFileName(file)=="mi28.flx" || Path.GetFileName(file)=="kc135.flx" || Path.GetFileName(file)=="c130j.flx")){
            for(int x=-2;x<=2;x++)for(int y=-1;y<=1;y++)rays.Add(new Vector3(x*.045f,y*.05f,1));
        }else if(imported)rays.Add(Vector3.UnitZ);
        else for(int i=-4;i<=4;i++)for(int j=-1;j<=2;j++)rays.Add(new Vector3(i*.10f,j*.06f,1));
        for(int p=0;p<parts;p++){
            string name=System.Text.Encoding.UTF8.GetString(r.ReadBytes(r.ReadInt32()));int role=r.ReadInt32();r.ReadBytes(20);
            var pivot=new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
            r.ReadBytes(12);if(r.ReadInt32()!=0)r.ReadBytes(25*28);
            int n=r.ReadInt32();var v=PackedAsset.ReadVertices(r,n,packed);
            if(role==5||role==6||role==7||name.StartsWith("outer20_",StringComparison.Ordinal))continue;
            Vector3 Point(int i)=>(new Vector3(BitConverter.ToSingle(v,i*32),BitConverter.ToSingle(v,i*32+4),BitConverter.ToSingle(v,i*32+8))+pivot-eye)/station.Scale;
            for(int i=0;i<n;i+=3){
                var a=Point(i);var b=Point(i+1);var c=Point(i+2);
                var lo=Vector3.Min(a,Vector3.Min(b,c));var hi=Vector3.Max(a,Vector3.Max(b,c));
                if(hi.Z<=0||lo.X>.41f*hi.Z||hi.X<-.41f*hi.Z||hi.Y<-.06f*hi.Z||lo.Y>.12f*hi.Z)continue;
                if(!imported&&role==0&&CrewStation.Cut(lo.X,lo.Y,lo.Z,hi.X,hi.Y,hi.Z))continue;
                var ab=b-a;var ac=c-a;var q=Vector3.Cross(-a,ab);
                for(int j=rays.Count-1;j>=0;j--){
                    var h=Vector3.Cross(rays[j],ac);var det=Vector3.Dot(ab,h);
                    if(Math.Abs(det)<1e-8f)continue;
                    float u=Vector3.Dot(-a,h)/det,w=Vector3.Dot(rays[j],q)/det;
                    if(u>=0&&w>=0&&u+w<=1&&Vector3.Dot(ac,q)/det>.025f){Console.WriteLine($"Blocked {Path.GetFileName(file)} role {role} ray {rays[j]} z {Vector3.Dot(ac,q)/det}");rays.RemoveAt(j);}
                }
            }
        }
        return rays.Count;
    }
}
