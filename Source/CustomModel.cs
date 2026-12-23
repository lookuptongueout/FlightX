using System;
using System.IO;
using System.Globalization;
using System.Collections.Generic;

namespace DriftFlight.CarX {
    // Read only bounded geometry and the matching config. Never follow mtllib,
    // material texture paths, scripts or network references inside an OBJ.
    internal sealed class CustomModel {
        public string Stem;
        public AircraftProfile Profile;
        public float Scale;
        public readonly List<float[]> Points=new List<float[]>(),UV=new List<float[]>();
        public readonly List<(int pos,int uv)> Faces=new List<(int,int)>();
        public byte[] Texture;
        static void Check(string path,int limit){
            var info=new FileInfo(path);
            if(!info.Exists||info.Length>limit||(info.Attributes&FileAttributes.ReparsePoint)!=0)throw new InvalidDataException("Invalid file or size");
        }
        static float Number(string s,float min,float max){
            if(!float.TryParse(s,NumberStyles.Float,CultureInfo.InvariantCulture,out float v)||!(v>=min&&v<=max))throw new InvalidDataException("Number outside supported range");
            return v;
        }
        static int Index(string s,int n){
            if(!int.TryParse(s,out int i)||i==0||i>n||i< -n)throw new InvalidDataException("Bad OBJ index");
            return i>0?i-1:n+i;
        }
        (int,int) Vertex(string token){
            var pair=token.Split('/');
            return (Index(pair[0],Points.Count),pair.Length>1&&pair[1]!=""?Index(pair[1],UV.Count):-1);
        }
        public static CustomModel Load(string ini){
            Check(ini,4096);
            var map=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
            foreach(var line in File.ReadLines(ini)){
                var s=line.Trim();if(s==""||s.StartsWith("#"))continue;
                int eq=s.IndexOf('=');
                if(eq<1)throw new InvalidDataException("Expected key=value");
                map.Add(s.Substring(0,eq).Trim(),s.Substring(eq+1).Trim());
            }
            string Get(string key,string fallback)=>map.TryGetValue(key,out var value)?value:fallback;
            string type=Get("type","").ToLowerInvariant(),weapons=Get("weapons","none").ToLowerInvariant();
            if(type!="plane"&&type!="helicopter")throw new InvalidDataException("Use type=plane or helicopter");
            bool heli=type=="helicopter";
            string key=Get("template",heli?(weapons=="armed"?"ah1s":"mh6"):weapons=="armed"?"f16":weapons=="bombs"?"b2":"c172");
            var p=Array.Find(FleetCatalog.All,a=>a.Key==key&&a.Id!=0&&!a.Ufo&&a.Rotor==heli);
            if(p==null||weapons!=(p.Armed?"armed":p.Bomber?"bombs":"none"))throw new InvalidDataException("Check template, type and weapons");
            string stem=Path.GetFileNameWithoutExtension(ini);
            string name=Get("name",stem);
            if(name.Length<1||name.Length>32||name.IndexOfAny(new[]{'<','>','\t'})>=0)throw new InvalidDataException("Check name");
            float Factor(string option)=>Number(Get(option,"1"),.75f,1.25f);
            var m=new CustomModel{Stem=stem,Scale=Factor("size"),
                Profile=new AircraftProfile(p.Id,p.Key,name,"Custom aircraft",p.Dimension,p.Thrust*Factor("thrust"),
                    p.Turn*Factor("turn"),p.Dry,p.Boost,p.Lift,p.Burner,p.FixedGear,p.Propulsion,p.Armed)};
            string obj=Path.ChangeExtension(ini,".obj");
            Check(obj,8*1024*1024);
            foreach(var line in File.ReadLines(obj)){
                if(line.Length>4096)throw new InvalidDataException("OBJ line too long");
                var a=line.Split('#')[0].Split((char[])null,StringSplitOptions.RemoveEmptyEntries);
                if(a.Length==0)continue;
                if(a[0]=="v"||a[0]=="vt"){
                    int n=a[0]=="v"?3:2;
                    var values=new float[n];if(a.Length<=n)throw new InvalidDataException("Incomplete OBJ vertex");
                    for(int i=0;i<n;i++)values[i]=Number(a[1+i],-100000,100000);
                    var list=n==3?m.Points:m.UV;
                    if(list.Count>=100000)throw new InvalidDataException("Too many vertices");
                    list.Add(values);
                }else if(a[0]=="f"){
                    if(a.Length<4||a.Length>65)throw new InvalidDataException("Triangulate faces");
                    var first=m.Vertex(a[1]);var prev=m.Vertex(a[2]);
                    for(int i=3;i<a.Length;i++){
                        var next=m.Vertex(a[i]);
                        if(m.Faces.Count>=300000)throw new InvalidDataException("Over 100000 triangles");
                        m.Faces.Add(first);m.Faces.Add(prev);m.Faces.Add(next);prev=next;
                    }
                }
            }
            if(m.Faces.Count==0)throw new InvalidDataException("Missing OBJ faces");
            string png=Path.ChangeExtension(ini,".png");
            if(File.Exists(png)){
                Check(png,8*1024*1024);
                byte[] b=File.ReadAllBytes(png);
                if(b.Length<33||BitConverter.ToString(b,0,8)!="89-50-4E-47-0D-0A-1A-0A"||
                   System.Text.Encoding.ASCII.GetString(b,12,4)!="IHDR")throw new InvalidDataException("Invalid PNG");
                for(int i=16;i<=20;i+=4){
                    int size=b[i+2]*256+b[i+3];
                    if(b[i]!=0||b[i+1]!=0||size==0||size>2048)throw new InvalidDataException("PNG exceeds 2048");
                }
                m.Texture=b;
            }
            return m;
        }
    }
}
