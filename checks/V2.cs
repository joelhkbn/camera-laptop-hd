using System;
using System.IO;
class CheckV2 {
    static int count;
    static void Check(bool ok) { if(!ok) throw new Exception("Gagal " + count); count++; }
    static void Main() {
        Check(Frames.Size == 1382400);
        var f = new Frames();
        var dst = new byte[Frames.Size];
        Check(!f.CopyNew(dst,0,0));
        Check(!f.Publish(new byte[4],1));
        var src = new byte[Frames.Size];
        src[0]=73; src[Frames.Size-1]=180;
        Check(f.Publish(src,10));
        src[0]=2;
        Check(f.CopyNew(dst,0,100));
        Check(dst[0]==73 && dst[Frames.Size-1]==180);
        Check(!f.CopyNew(dst,1,100));
        Check(!f.CopyNew(dst,0,800));
        f.Close();
        Check(!f.CopyNew(dst,0,101));
        Check(!f.Publish(src,102));
        Check(!Frames.Read(new MemoryStream(new byte[9]),dst));
        Check(Frames.Read(new MemoryStream(src),dst));
        Check(Frames.Target(new[]{"USB Camera"})==null);
        string id=@"@device_pnp_\\?\usb#vid_0c45&pid_6366&mi_00#mock";
        Check(Frames.Target(new[]{id})==id);
        Check(Frames.Target(new[]{id,id+"2"})==null);
        Check(Frames.Target(new[]{id.Replace("6366","63660")})==null);
        Check(CamCtl.Program.HD.Exposure==-4);
        Check(CamCtl.Program.CanStart(false,"balanced",id));
        Check(!CamCtl.Program.CanStart(true,"balanced",id));
        Check(!CamCtl.Program.CanStart(false,"unknown",id));
        Check(!CamCtl.Program.CanStart(false,"balanced",null));
        Check(!CamCtl.Program.CanStart(false,"balanced","USB Camera"));
        Check(Frames.NextDue(0,1000000)==1000000);
        Check(Frames.NextDue(1000000,1010000)==1033333);
        Check(Frames.NextDue(1000000,1120000)==1120000);
        Console.WriteLine("PASS "+count);
    }
}


