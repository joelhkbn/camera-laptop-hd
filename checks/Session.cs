using System;
using System.IO;
using System.Diagnostics;
using System.Globalization;
using System.Threading;
class SessionChecks {
 static byte[] ProcessFrame(byte[] src,bool enhance=true){
    var frames=new Frames();
    var dst=new byte[Frames.Size];
    using(var ai=new Ai(false)) {
        if(Session.Pump(new MemoryStream(src),frames,ai,enhance)!=1 || !frames.CopyNew(dst,0,frames.Now))
            throw new Exception("frame missing");
    }
    return dst;
 }
 static void CheckDetail(){
    const int width=1280, height=720, chroma=width*height;
    var src=new byte[Frames.Size];
    var noise=new Random(17);
    for(int y=0;y<height;y++) for(int x=0;x<width;x++){
        int value=100+Math.Max(-24,Math.Min(24,(x-640)*3));
        if(x<400) value+=noise.Next(-7,8);
        src[y*width+x]=(byte)value;
    }
    for(int i=chroma;i<src.Length;i+=2){src[i]=110;src[i+1]=123;}
    var dst=ProcessFrame(src);
    int mid=360*width+640;
    if(dst[mid+4]-dst[mid-4]<30) throw new Exception("soft edge");
    long before=0,after=0;
    for(int i=0;i<chroma;i++){
        if(i%width<380){
            before+=(src[i]-76)*(src[i]-76);
            after+=(dst[i]-76)*(dst[i]-76);
        } else if(i%width>430 && (dst[i]<71 || dst[i]>129)) throw new Exception("halo");
    }
    if(after*2>before) throw new Exception("flat noise");
    var neutral=(byte[])src.Clone();
    new Neutral().Apply(neutral);
    for(int i=chroma;i<src.Length;i++) if(neutral[i]!=dst[i]) throw new Exception("UV changed");
    for(int i=0;i<chroma;i++) src[i]=(byte)(i/width<360 ? 16:235);
    dst=ProcessFrame(src);
    for(int i=0;i<chroma;i++) if(dst[i]!=src[i]) throw new Exception("hard edge");
    // Siluet gelap di depan dinding terang, dengan transisi optik yang lembut.
    for(int y=0;y<height;y++){
        int value=(int)Math.Round(117+69*Math.Tanh((y-360)/6.0));
        for(int x=0;x<width;x++) src[y*width+x]=(byte)value;
    }
    dst=ProcessFrame(src);
    for(int y=0;y<height;y++){
        int value=dst[y*width+640];
        if(value<46 || value>188) throw new Exception("silhouette halo "+value);
    }
    // Garis sempit berkontras rendah di kedua arah, termasuk pusat di antara dua blok.
    for(int y=0;y<height;y++) for(int x=0;x<width;x++){
        int d=Math.Min(Math.Abs(x-640),Math.Abs(y-362));
        src[y*width+x]=(byte)Math.Round(100-22*Math.Exp(-d*d/32.0));
    }
    dst=ProcessFrame(src);
    if(dst[40*width+640]>73 || dst[362*width+40]>73)
        throw new Exception("fine line "+dst[40*width+640]+"/"+dst[362*width+40]);
    for(int pos=640;pos<644;pos++){
        for(int i=0;i<chroma;i++) src[i]=(byte)(i%width<pos ? 76:124);
        dst=ProcessFrame(src);
        for(int i=0;i<chroma;i++) if(Math.Abs(dst[i]-src[i])>2)
            throw new Exception("step halo "+dst[i]+" at "+pos);
    }
    for(int i=0;i<chroma;i++) src[i]=(byte)(i/width<360 ? 24:226);
    dst=ProcessFrame(src);
    for(int i=0;i<chroma;i++) if(Math.Abs(dst[i]-src[i])>2)
        throw new Exception("luma endpoints");
    // Gradasi berulang tidak boleh tersapu penghalusan.
    for(int i=0;i<chroma;i++){
        int x=i%width;
        src[i]=(byte)Math.Round(105+12*Math.Sin((x-640)*Math.PI/8));
    }
    dst=ProcessFrame(src);
    if(dst[mid+4]-dst[mid-4]<30) throw new Exception("fine contrast "+(dst[mid+4]-dst[mid-4]));
    for(int i=0;i<chroma;i++)
        src[i]=(byte)Math.Round(105+12*Math.Sin((i%width-640)*Math.PI/4));
    dst=ProcessFrame(src);
    if(dst[mid+2]-dst[mid-2]<24) throw new Exception("texture loss "+(dst[mid+2]-dst[mid-2]));
 }
 static void CheckLuma(){
    string args="-nostdin -loglevel error -f lavfi -i nullsrc=s=128x72,geq=lum=94:cb=128:cr=128 "+
        "-vf \""+Session.Filter+",format=yuv420p,signalstats,metadata=print:file=-\" -frames:v 1 -f null -";
    using(var p=Process.Start(new ProcessStartInfo("ffmpeg.exe",args){
        CreateNoWindow=true,UseShellExecute=false,RedirectStandardOutput=true
    })){
        if(!p.WaitForExit(10000)){p.Kill();throw new Exception("ffmpeg timeout");}
        var lines=p.StandardOutput.ReadToEnd().Split('\n');
        var line=Array.Find(lines,s=>s.StartsWith("lavfi.signalstats.YAVG="));
        double y;
        if(p.ExitCode!=0 || line==null ||
           !Double.TryParse(line.Split('=')[1],NumberStyles.Float,CultureInfo.InvariantCulture,out y) ||
           !(y>=155 && y<=164))
            throw new Exception("light gray output "+line);
        var low=Array.Find(lines,s=>s.StartsWith("lavfi.signalstats.YMIN="));
        int min;
        if(low==null || !Int32.TryParse(low.Split('=')[1],out min) || min<y-5)
            throw new Exception("dark speckle "+low);
    }
 }
 static void CheckChroma(){
    // Dua frame dengan batas warna yang berbalik. Pola bintik hanya di sisi kiri.
    const int width=128,height=72,uv=width*height;
    string args="-nostdin -loglevel error -f lavfi -i \"nullsrc=s=128x72,format=yuv420p,"+
        "geq=lum='80+50*gte(X,32)':cb=128:cr='if(lt(X,32),128+8*sin(X*1.57)+30*N,175-40*N)'\" "+
        "-vf \""+Session.Filter+"\" -frames:v 2 -threads:v 1 -f rawvideo pipe:1";
    using(var p=Process.Start(new ProcessStartInfo("ffmpeg.exe",args){
        CreateNoWindow=true,UseShellExecute=false,RedirectStandardOutput=true
    })){
        var reader=new BinaryReader(p.StandardOutput.BaseStream);
        for(int n=0;n<2;n++){
            var frame=reader.ReadBytes(uv*3/2);
            if(frame.Length!=uv*3/2) throw new Exception("chroma frame missing");
            int low=255,high=0;
            for(int x=8;x<48;x+=2){
                int red=frame[uv+16*width+x+1];
                low=Math.Min(low,red); high=Math.Max(high,red);
            }
            if(high-low>24) throw new Exception("chroma speckles "+(high-low));
            if(frame[33]-frame[30]<25) throw new Exception("luma edge");
            int expected=n==0?170:135;
            if(Math.Abs(frame[uv+16*width+75]-expected)>3) throw new Exception("color bleed");
        }
        if(!p.WaitForExit(5000) || p.ExitCode!=0) throw new Exception("chroma filter");
    }
 }
 static void CheckColorMotion(){
    var filter=new Detail();
    const int uv=1280*720;
    for(int n=0;n<10;n++){
        var frame=new byte[Frames.Size];
        for(int i=0;i<uv;i++) frame[i]=100;
        for(int i=uv;i<frame.Length;i+=2){
            frame[i]=(byte)(n==9?105:126);
            frame[i+1]=(byte)(n==9?143:140+(n%2==0?3:-3));
        }
        filter.ApplyMotion(frame);
        if(n>=5 && n<9 && Math.Abs(frame[uv+1]-140)>1)
            throw new Exception("color flicker "+frame[uv+1]);
        if(n==9 && (frame[uv]!=105 || frame[uv+1]!=143))
            throw new Exception("color trail");
    }
 }
 static void CheckMotion(){
    const int w=1280,h=720,uv=w*h;
    var sequence=new Detail();
    var rnd=new Random(42);
    long spatial=0,temporal=0;
    for(int n=0;n<16;n++){
        var f=new byte[Frames.Size];
        for(int i=uv;i<f.Length;i++) f[i]=128;
        // Grain berukuran 8x8 dan garis diam selebar empat piksel.
        for(int y=0;y<h;y+=8) for(int x=0;x<w;x+=8){
            int noise=rnd.Next(-8,9);
            for(int j=0;j<8;j++) for(int k=0;k<8;k++)
                f[(y+j)*w+x+k]=(byte)((x+k>=640 && x+k<644?60:100)+noise);
        }
        byte[] single=(byte[])f.Clone();
        new Detail().ApplyMotion(single);
        sequence.ApplyMotion(f);
        if(n<8) continue;
        for(int i=0;i<uv;i+=19){
            if(i%w>=500) continue;
            spatial+=(single[i]-100)*(single[i]-100);
            temporal+=(f[i]-100)*(f[i]-100);
        }
        if(f[360*w+600]-f[360*w+642]<24) throw new Exception("lost still detail");
    }
    if(temporal*2>=spatial) throw new Exception("static grain "+temporal+" / "+spatial);
    // Bandingkan dengan frame tanpa riwayat, termasuk area yang baru ditinggalkan.
    // Mulai dari latar bersih agar sisa grain tidak dihitung sebagai jejak garis.
    foreach(int slope in new[]{0,1}) foreach(int contrast in new[]{40,16,10}){
      sequence=new Detail();
      foreach(int x in new[]{640,641,642,646,672,721,625,628}){
        var f=new byte[Frames.Size];
        for(int i=0;i<uv;i++){
            int dx=i%w-x-slope*(i/w-360);
            f[i]=(byte)(dx>=0 && dx<4?100-contrast:100);
        }
        for(int i=uv;i<f.Length;i++) f[i]=128;
        var single=(byte[])f.Clone();
        new Detail().ApplyMotion(single);
        sequence.ApplyMotion(f);
        int strength=f[360*w+x-16]-f[360*w+x+2];
        if(strength*4<contrast*3) throw new Exception("fine line "+strength+" / "+contrast+" slope "+slope);
        for(int i=360*w+590;i<360*w+760;i++)
            if(Math.Abs(f[i]-single[i])>2) throw new Exception("motion trail "+x+" at "+(i%w)+" contrast "+contrast);
      }
    }
    var cut=new byte[Frames.Size];
    for(int i=0;i<uv;i++) cut[i]=186;
    sequence.ApplyMotion(cut);
    for(int i=0;i<uv;i++) if(cut[i]!=186) throw new Exception("cut");
 }
 static void Main(){
    CheckColorMotion();
    CheckMotion();
    CheckChroma();
    if(Session.Filter.Contains("atadenoise") || Session.Filter.Contains("gblur"))
        throw new Exception("temporal filter");
    CheckDetail();
    CheckLuma();
    var f=new Frames();
    var data=new byte[Frames.Size*2+15];
    data[1]=12; data[Frames.Size+1]=19;
    using(var ai=new Ai(false)) {
        if(Session.Pump(new MemoryStream(data),f,ai,false)!=2 || f.Count!=2) throw new Exception("partial");
        var dst=new byte[Frames.Size];
        if(!f.CopyNew(dst,0,f.Now)||dst[1]!=19) throw new Exception("latest");
        f.Close();
        if(Session.Pump(new MemoryStream(data),f,ai,false)!=0) throw new Exception("closed");
    }
    var flat=new byte[Frames.Size];
    for(int i=0;i<1280*720;i++) flat[i]=100;
    for(int i=1280*720;i<flat.Length;i+=2){flat[i]=128;flat[i+1]=128;}
    var plain=ProcessFrame(flat,false);
    for(int i=0;i<1280*720;i++) if(plain[i]!=100) throw new Exception("neutral-only luma");
    if(Session.Message(2)==Session.Message(3)) throw new Exception("identity vs busy");
    if(Session.CaptureArgs("other")!=null) throw new Exception("target");
    var args=Session.CaptureArgs(@"@device_pnp_\\?\usb#vid_0c45&pid_6366&mi_00#mock");
    foreach(var s in new[]{"-framerate 30","-video_size 1280x720","-fps_mode passthrough","format=nv12","pipe:1"})
        if(!args.Contains(s)) throw new Exception(s);
    foreach(int code in new[]{2,3,4}) if(Session.RequiresRestore(code)) throw new Exception("no write");
    foreach(int code in new[]{0,5,6}) if(!Session.RequiresRestore(code)) throw new Exception("changed");
    Console.WriteLine("Session PASS");
 }

}

