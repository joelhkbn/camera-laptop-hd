using System;
using System.Diagnostics;
using System.IO;
using System.Threading;

internal sealed class Session {
    // Penghalusan spasial ringan tanpa perataan temporal agar gerakan tidak berbayang.
    // Bulatkan kroma di sekitar 128 agar abu-abu tetap netral saat saturasi dinaikkan.
    internal const string Filter="format=yuv420p,removegrain=m0=4,boxblur=lr=0:lp=0:cr=3:cp=2,"+
        "lutyuv=y='16+219*pow(max(val-16,0)/219,0.42)',"+
        "eq=saturation=1.08:contrast=1.03,unsharp=5:5:0.5:5:5:0,format=nv12";
    static readonly string Root=AppDomain.CurrentDomain.BaseDirectory;
    static readonly string Tray=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),@"KameraJernih\KameraJernih.exe");
    readonly Frames frames=new Frames();
    readonly ManualResetEvent stop=new ManualResetEvent(false);
    Process producer,host;
    volatile bool failed;

    internal static string CaptureArgs(string id) {
        if(Frames.Target(new[]{id})==null) return null;
        return "-nostdin -hide_banner -loglevel error -f dshow -rtbufsize 16M -video_size 1280x720 -framerate 30 -vcodec mjpeg -i \"video="+id+
            "\" -an -filter_threads 3 -vf \""+Filter+"\" -fps_mode passthrough -threads:v 1 -f rawvideo pipe:1";
    }
    internal static long Pump(Stream input,Frames frames,Ai ai=null,bool enhance=false) {
        var x=new byte[Frames.Size];
        long n=0;
        var neutral=new Neutral();
        var motion=enhance ? null : new Detail();
        bool own=enhance && ai==null;
        if(own) ai=new Ai(true);
        try {
            while(Frames.Read(input,x)) {
                neutral.Apply(x);
                if(enhance) ai.Apply(x);
                else motion.ApplyMotion(x);
                if(!frames.Publish(x,frames.Now)) break;
                n++;
            }
        } finally {
            if(own) ai.Dispose();
        }
        return n;
    }
    internal static string Message(int code) {
        switch(code) {
            case 2: return "Kamera target tidak ditemukan, berubah, atau ada dua perangkat yang sama.";
            case 3: return "Kamera sibuk. Tutup aplikasi kamera lain lalu coba lagi.";
            case 4: return "Pilih profil manual di V1 sebelum Mulai.";
            default:return "Kontrol kamera gagal diverifikasi.";
        }
    }
    static Process Start(string file,string args) {
        var p=Process.Start(new ProcessStartInfo(Path.Combine(Root,file),args){
            UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,
            RedirectStandardError=true,RedirectStandardInput=true });
        p.BeginErrorReadLine();
        return p;
    }
    internal static bool RequiresRestore(int code) { return code!=2 && code!=3 && code!=4; }
    sealed class ControlError : Exception {
        internal readonly int Code;
        internal ControlError(int code):base(MessageFor(code)){ Code=code; }
        static string MessageFor(int code){ return Session.Message(code); }
    }
    static string[] Control(string args) {
        using(var p=Start("KJControl.exe",args)) {
            if(!p.WaitForExit(10000)) { p.Kill(); throw new Exception("Kontrol kamera terlalu lama."); }
            if(p.ExitCode!=0) throw new ControlError(p.ExitCode);
            return p.StandardOutput.ReadToEnd().Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries);
        }
    }
    static void End(Process p,bool graceful) {
        if(p==null) return;
        using(p) {
            if(p.HasExited) return;
            if(graceful) {
                p.StandardInput.Close();
                if(p.WaitForExit(3000)) return;
            }
            if(!p.HasExited) p.Kill();
            p.WaitForExit(3000);
        }
    }
    void StreamVideo(string args,string ffmpeg) {
        frames.Start();
        producer=Start(ffmpeg,args);
        var stream=producer.StandardOutput.BaseStream;
        new Thread(delegate(){
            try { Pump(stream,frames); }
            catch(IOException) {}
            catch(ObjectDisposedException) {}
            finally { if(!stop.WaitOne(0)) { failed=true; stop.Set(); } }
        }){IsBackground=true}.Start();
        long last=0,stamp=0,seen=0,arrival=0;
        while(!stop.WaitOne(50)) {
            long n=frames.Count;
            if(n!=seen){ seen=n; arrival=frames.Now; }
            if(frames.Now-arrival>(last==0?8000:2000)) throw new Exception("Aliran kamera terhenti.");
            if(n==0) continue;
            if(host==null) {
                host=Start("KJHost.exe","");
                var result=host.StandardOutput.ReadLineAsync();
                if(!result.Wait(8000) || result.Result!="00000000") throw new Exception("Kamera virtual gagal dimulai. Periksa pemasangan V2.");
                Console.WriteLine("Aktif | V2 Natural");
                last=n; stamp=frames.Now;
            }
            if(host.HasExited) throw new Exception("Kamera virtual terputus.");
            long ms=frames.Now-stamp;
            if(ms>=1500 && n!=last) {
                Console.WriteLine("Aktif | 720p | V2 Natural | {0:F1} fps | {1} frame terkirim",1000.0*(n-last)/ms,Interlocked.Read(ref frames.Sent));
                stamp=frames.Now; last=n;
            }
        }
        if(failed) throw new Exception("Aliran FFmpeg terputus. Periksa kamera dan aksesnya.");
    }
    void Run() {
        new Thread(delegate(){ try{Console.ReadLine();} finally{stop.Set();} }){IsBackground=true}.Start();
        var ffmpeg=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),@"Microsoft\WinGet\Links\ffmpeg.exe");
        if(!File.Exists(ffmpeg)) throw new Exception("FFmpeg WinGet tidak ditemukan.");
        var state=Control("");
        if(state.Length!=2 || CaptureArgs(state[1])==null) throw new Exception(Message(2));
        string target=" \""+state[1]+"\"";
        bool paused=false,restore=false;
        try {
            if(stop.WaitOne(0)) return;
            foreach(var p in Process.GetProcessesByName("KameraJernih")) using(p) {
                if(p.SessionId!=Process.GetCurrentProcess().SessionId || !String.Equals(p.MainModule.FileName,Tray,StringComparison.OrdinalIgnoreCase)) continue;
                p.Kill();
                paused=true;
                if(!p.WaitForExit(3000)) throw new Exception("Tray V1 belum berhenti.");
            }
            if(stop.WaitOne(0)) return;
            restore=true;
            try { Control("hd"+target); }
            catch(ControlError e) { restore=RequiresRestore(e.Code); throw; }
            if(!stop.WaitOne(0)) StreamVideo(CaptureArgs(state[1]),ffmpeg);
        } finally {
            try {
                try { frames.Close(); }
                finally { try { End(producer,false); } finally { End(host,true); } }
            } finally {
                try {
                    if(restore) {
                        for(int i=0;;i++) {
                            Thread.Sleep(350);
                            try { Control(state[0]+target); break; }
                            catch(Exception ex) { if(i>=3) throw new Exception("Periksa profil V1. "+ex.Message); }
                        }
                    }
                } finally {
                    if(paused) Process.Start(new ProcessStartInfo(Tray){UseShellExecute=true,WindowStyle=ProcessWindowStyle.Hidden});
                }
            }
        }
    }
    static int Main() {
        try {
            bool owner;
            using(var mutex=new Mutex(true,"KameraJernihHD.Session",out owner)) {
                if(!owner) throw new Exception("Sesi V2 sudah aktif.");
                new Session().Run();
            }
            Console.WriteLine("Berhenti");
            return 0;
        } catch(Exception e) { Console.WriteLine("Gagal | "+e.Message); return 1; }
    }
}

// Ketajaman adaptif. Hitung kekuatan koreksi per 4x4, lalu interpolasi di resolusi asli.
internal sealed class Detail {
    const int Width=1280, Height=720, W=Width/4, H=Height/4;
    readonly int[] block=new int[W*H], near=new int[W*H], far=new int[W*H];
    readonly int[] offset=new int[W*H], blend=new int[W*H];
    static int Clamp(int v,int lo,int hi){return v<lo?lo:v>hi?hi:v;}
    static void Smooth(int[] src,int[] dst,int step){
        for(int y=0;y<H;y++){
            int a=Math.Max(0,y-step)*W,b=y*W,c=Math.Min(H-1,y+step)*W;
            for(int x=0;x<W;x++){
                int l=Math.Max(0,x-step),r=Math.Min(W-1,x+step);
                dst[b+x]=(src[a+l]+2*src[a+x]+src[a+r]+
                    2*(src[b+l]+2*src[b+x]+src[b+r])+src[c+l]+2*src[c+x]+src[c+r]+8)>>4;
            }
        }
    }
    void Measure(byte[] f){
        for(int y=0;y<H;y++) for(int x=0;x<W;x++){
            int sum=0,i=4*(y*Width+x);
            for(int row=0;row<4;row++,i+=Width)
                sum+=f[i]+f[i+1]+f[i+2]+f[i+3];
            block[y*W+x]=sum;
        }
    }
    void Analyze(byte[] f){
        Measure(f);
        Smooth(block,near,1);
        Smooth(near,far,2);
    }
    void Weights(int first,int end){
        for(int y=first;y<end;y++) for(int x=0;x<W;x++){
            int i=y*W+x;
            // Tepi yang sudah tajam tidak memerlukan penguatan.
            if((x>0 && Math.Abs(block[i]-block[i-1])>=20*16) ||
               (x<W-1 && Math.Abs(block[i]-block[i+1])>=20*16) ||
               (y>0 && Math.Abs(block[i]-block[i-W])>=20*16) ||
               (y<H-1 && Math.Abs(block[i]-block[i+W])>=20*16)){
                offset[i]=blend[i]=0;
                continue;
            }
            int left=near[x==0?i:i-1],right=near[x==W-1?i:i+1];
            int top=near[y==0?i:i-W],bottom=near[y==H-1?i:i+W];
            int edge=(Math.Abs(left-right)+Math.Abs(top-bottom)+8)>>4;
            // Bandingkan kedua sisi. Garis tipis punya dua sisi, siluet hanya satu.
            int l=near[i-Math.Min(x,2)],r=near[i+Math.Min(W-1-x,2)];
            int t=near[i-W*Math.Min(y,2)],b=near[i+W*Math.Min(H-1-y,2)];
            int valley=Math.Max(Math.Min(l,r),Math.Min(t,b))-near[i];
            int peak=near[i]-Math.Min(Math.Max(l,r),Math.Max(t,b));
            int ridge=Clamp(Math.Max(valley,peak)-48,0,160);
            int strength=Clamp((edge-4)*5+ridge/3,0,42);
            int delta=((near[i]-far[i])*strength)>>4;
            int low=Math.Min(Math.Min(l,r),Math.Min(t,b));
            int high=Math.Max(Math.Max(l,r),Math.Max(t,b));
            // Hindari garis terang atau gelap di luar rentang tepi yang terukur.
            delta=Clamp(delta,Math.Max(-192,Math.Min(0,low-block[i])-12-Math.Max(0,valley-40)),
                              Math.Min(192,Math.Max(0,high-block[i])+12+Math.Max(0,peak-40)));
            int curveX=x>0 && x<W-1 ? Math.Abs(2*block[i]-block[i-1]-block[i+1]):0;
            int curveY=y>0 && y<H-1 ? Math.Abs(2*block[i]-block[i-W]-block[i+W]):0;
            int texture=Clamp((Math.Max(curveX,curveY)-160)/8,0,32);
            int amount=Clamp(25-edge*2-ridge/4-texture,edge<32 && (ridge>32 || texture>16)?-8:0,22);
            // Luma blok dalam satuan 1/16. Bobot positif meredam bintik,
            // bobot negatif memperkuat detail kecil hingga 8/32.
            offset[i]=delta+((near[i]*amount+16)>>5);
            blend[i]=amount;
        }
    }
    void Rows(byte[] f,int first,int end,int limit=12){
        for(int y=first;y<end;y++){
            int py=Clamp(2*y-3,0,(H-1)*8-1);
            int row=(py>>3)*W,dy=py&7,k=y*Width;
            // Jarak ke pusat blok dalam setengah piksel. Dua piksel di tiap ujung.
            int lastOffset=0,lastBlend=0;
            for(int x=0;x<=W;x++){
                int i=row+Math.Min(x,W-1);
                int nextOffset=offset[i]*(8-dy)+offset[i+W]*dy;
                int nextBlend=blend[i]*(8-dy)+blend[i+W]*dy;
                if(x==0){lastOffset=nextOffset;lastBlend=nextBlend;}
                int start=x==0?5:1,stop=x==W?4:8;
                for(int dx=start;dx<stop;dx+=2,k++){
                    int value=f[k];
                    if(value<24 || value>226) continue;
                    int add=lastOffset*(8-dx)+nextOffset*dx;
                    int mix=lastBlend*(8-dx)+nextBlend*dx;
                    int correction=(2*add-mix*value+1024)>>11;
                    f[k]=(byte)Clamp(value+Clamp(correction,-limit,limit),16,235);
                }
                lastOffset=nextOffset;
                lastBlend=nextBlend;
            }
        }
    }
    internal void Apply(byte[] f){
        Analyze(f);
        System.Threading.Tasks.Parallel.For(0,4,k=>Weights(k*H/4,(k+1)*H/4));
        System.Threading.Tasks.Parallel.For(0,4,k=>Rows(f,k*Height/4,(k+1)*Height/4));
    }
    // Riwayat hanya milik satu Sesi V2.
    byte[] history,current;
    sbyte[] remainder;
    int[] previous;
    // Simpan sisa pembulatan agar pergeseran kecil tidak tertahan
    // oleh pembulatan nilai piksel pada setiap frame.
    byte Mix(int k,int value,int weight){
        int part=((history[k]-value)*32+remainder[k])*weight;
        int delta=(part+512)>>10;
        remainder[k]=(sbyte)(((part+16)>>5)-delta*32);
        return (byte)(value+delta);
    }
    // Perubahan searah yang memanjang di sepanjang garis tipis bisa hilang
    // dalam rata-rata blok, khususnya saat garis bergeser satu piksel.
    bool Along(byte[] f,int k,int step,int sign){
        return (history[k-step]-f[k-step])*sign>=6 &&
               (history[k+step]-f[k+step])*sign>=6;
    }
    void ReduceColor(byte[] f,int y){
        int row=(y/4)*W,uv=Width*Height+(y/2)*Width;
        for(int x=0;x<Width;x+=2){
            int k=uv+x;
            int change=Math.Max(Math.Abs(history[k]-f[k]),Math.Abs(history[k+1]-f[k+1]));
            int weight=Math.Min(blend[row+x/4],Clamp((10-change)*6,0,24));
            int p=y*Width+x;
            if(Math.Abs(current[p]-history[p])>12 || Math.Abs(current[p+Width+1]-history[p+Width+1])>12)
                weight=0;
            f[k]=Mix(k,f[k],weight);
            f[k+1]=Mix(k+1,f[k+1],weight);
        }
    }
    void ReduceNoise(byte[] f){
        if(history==null){
            history=new byte[Frames.Size];
            remainder=new sbyte[Frames.Size];
            current=new byte[Width*Height];
            previous=new int[W*H];
            return;
        }
        Measure(f);
        Buffer.BlockCopy(f,0,current,0,current.Length);
        for(int i=0;i<block.Length;i++) block[i]-=previous[i];
        // Selisih bertanda pada dua skala memisahkan perubahan serempak dari grain.
        Smooth(block,near,1);
        Smooth(near,far,2);
        for(int i=0;i<block.Length;i++){
            int motion=Math.Max(Math.Abs(near[i]),2*Math.Abs(far[i]));
            blend[i]=Clamp((162-motion)/3,0,26);
        }
        System.Threading.Tasks.Parallel.For(0,4,part=>{
            for(int y=part*Height/4;y<(part+1)*Height/4;y++){
                int row=(y/4)*W;
                for(int x=0,k=y*Width;x<Width;x++,k++){
                    if(f[k]<=16 || f[k]>=235 || history[k]<=16 || history[k]>=235){
                        remainder[k]=0;
                        continue;
                    }
                    int diff=history[k]-f[k];
                    if(Math.Abs(diff)>=8){
                        int sign=diff>0?1:-1;
                        bool across=x>=6 && x<Width-6, down=y>=6 && y<Height-6;
                        if((across && Along(current,k,6,sign)) ||
                           (down && Along(current,k,6*Width,sign)) ||
                           (across && down && (Along(current,k,6*(Width-1),sign) ||
                                               Along(current,k,6*(Width+1),sign)))){
                            remainder[k]=0;
                            continue;
                        }
                    }
                    // Garis rambut yang bergerak bisa lebih sempit daripada satu blok.
                    int weight=Math.Min(blend[row+x/4],Math.Max(0,(24-Math.Abs(diff))*3));
                    f[k]=Mix(k,f[k],weight);
                }
                if((y&1)==0) ReduceColor(f,y);
            }
        });
    }
    internal void ApplyMotion(byte[] f){
        ReduceNoise(f);
        Analyze(f);
        Buffer.BlockCopy(f,0,history,0,history.Length);
        Array.Copy(block,previous,block.Length);
    }
}

// NV12, one interleaved pair per 2x2 luma block.
internal sealed class Neutral {
    const int Width=1280, Height=720, Chroma=Width*Height;
    const int Stride=Width/2+1;
    readonly int[] sums=new int[Stride*(Height/2+1)];
    // Jumlah awalan di bidang V. Batasi sumbangan merah pekat dari objek tetangga.
    void MeasureRed(byte[] frame){
        for(int y=0;y<Height/2;y++){
            int sum=0, row=(y+1)*Stride;
            for(int x=0;x<Width/2;x++){
                int i=y*Width+2*x;
                int light=frame[(2*y)*Width+2*x];
                if(light>40 && light<168) sum+=Limit(frame[Chroma+i+1]-129,-5,6);
                sums[row+x+1]=sums[row+x+1-Stride]+sum;
            }
        }
    }
    int Warmth(int x,int y){
        int left=Math.Max(0,x-10),right=Math.Min(Width/2,x+11);
        int top=Math.Max(0,y-10),bottom=Math.Min(Height/2,y+11);
        int sum=sums[bottom*Stride+right]-sums[bottom*Stride+left]
               -sums[top*Stride+right]+sums[top*Stride+left];
        int area=(right-left)*(bottom-top);
        return Limit((sum*5+area/2)/area,0,20);
    }
    double u,v;
    bool initialized;
    static int Limit(int x,int min,int max) { return x<min?min:x>max?max:x; }
    // Dekat abu-abu, perubahan satu tingkat hanya boleh menambah satu tingkat merah.
    static int RedBoost(int red) {
        if(red<=136) return red-130;
        if(red<=144) return 6+(red-136)*3;
        return (184-red)*3/4;
    }
    internal void Apply(byte[] frame) {
        MeasureRed(frame);
        int su=0,sv=0,n=0;
        for(int y=0;y<Height;y+=8) for(int x=0;x<Width;x+=8) {
            int light=frame[y*Width+x], i=Chroma+y/2*Width+x;
            int du=128-frame[i],dv=128-frame[i+1];
            if(light<145 || light>210 || Math.Abs(du)>15 || Math.Abs(dv)>15) continue;
            su+=du; sv+=dv; n++;
        }
        double targetU=n>=720 ? Math.Max(-9,Math.Min(9,(double)su/n)) : 0;
        double targetV=n>=720 ? Math.Max(-7,Math.Min(7,(double)sv/n)) : 0;
        double rate=initialized?0.075:1;
        u+=(targetU-u)*rate;
        v+=(targetV-v)*rate;
        initialized=true;
        int a=(int)Math.Round(u),b=(int)Math.Round(v);
        for(int y=0,i=Chroma;y<Height;y+=2) {
            for(int x=0;x<Width;x+=2,i+=2) {
                int l=y*Width+x;
                int light=(frame[l]+frame[l+1]+frame[l+Width]+frame[l+Width+1]+2)>>2;
                int blue=frame[i],red=frame[i+1];
                int weight=Limit(light-104,0,64);
                int du=a*weight/64, dv=b*weight/64;
                // Pemulihan warna dibatasi untuk sinyal merah lemah di tingkat terang menengah.
                if(light>40 && light<168 && red>=128 && red<184 && Math.Abs(blue-127)<16) {
                    int strength=Limit(Math.Min(light-40,168-light),0,32);
                    strength=Math.Min(strength,(16-Math.Abs(blue-127))*4);
                    int warm=Warmth(x/2,y/2)*Limit(148-red,0,12)*Limit(light-56,0,32)/(12*32);
                    int shift=Math.Min(10,Math.Min(Math.Max(0,red-130)+(warm*2+1)/3,184-red));
                    du-=(shift*strength+16)/32;
                    dv+=((Math.Max(0,RedBoost(red))+warm)*strength+16)/32;
                }
                frame[i]=(byte)Limit(blue+du,0,255);
                frame[i+1]=(byte)Limit(red+dv,0,255);
            }
        }
    }
}
