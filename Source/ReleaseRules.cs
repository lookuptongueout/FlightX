using System;
namespace DriftFlight.CarX {
    internal static class ReleaseRules {
        public static readonly Version Current=new Version(1,8,12);
        public static Version Parse(string tag){
            if(string.IsNullOrEmpty(tag)||tag.Length>32)return null;
            string text=tag[0]=='v'?tag.Substring(1):tag;
            if(!Version.TryParse(text,out var v)||v.Build<0||v.Revision>=0||text!=v.ToString())return null;
            return v;
        }
        public static bool Due(long last,long now)=>last<=0||last>now||now-last>=TimeSpan.TicksPerDay;
    }
}
