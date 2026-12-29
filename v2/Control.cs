using System;
namespace CamCtl {
    public static partial class Program {
        internal static readonly Profile HD=new Profile("hd","HD", -5,13,32,40,162,128,0,2,1,true,4600);
        internal static bool CanStart(bool busy,string profile,string path) {
            return !busy && !String.IsNullOrEmpty(profile) && GetProfile(profile)!=null &&
                Frames.Target(new[]{path})!=null;
        }
        internal static int Control(string[] args) {
            var d=FindCamera();
            if(d==null) return 2;
            string id="@device_pnp_"+d.DevicePath;
            if(Frames.Target(new[]{id})==null) return 2;
            if(args.Length==0) {
                if(Adaptive.Busy()) return 3;
                var old=Array.Find(Profiles,p=>MatchesProfile(d,p));
                if(old==null) return 4;
                if(!CanStart(false,old.Name,id)) return 2;
                Console.WriteLine(old.Name);
                Console.WriteLine(id);
                return 0;
            }
            if(args.Length!=2 || id!=args[1]) return 2;
            var chosen=args[0]=="hd" ? HD : GetProfile(args[0]);
            if(chosen==null) return 4;
            if(Adaptive.Busy() || !CanWrite(d)) return 3;
            return ApplyProfile(d,chosen,true) ? 0 : 5;
        }
    }
    static class HDControl {
        static int Main(string[] args) {
            try { return Program.Control(args); }
            catch { return 6; }
        }
    }
}
