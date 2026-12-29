using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using P=System.IntPtr;

[assembly:DefaultDllImportSearchPaths(DllImportSearchPath.System32)]

// Satu instans per Sesi V2. Tidak ada ketergantungan Python saat aplikasi berjalan.
internal sealed class Ai : IDisposable {
    const int Luma=1280*720;
    readonly Detail detail=new Detail();
    readonly byte[] result=new byte[Luma];
    readonly Stopwatch time=new Stopwatch();
    int count;
    OpenCl gpu;
    internal bool Active { get { return gpu!=null; } }
    internal string Device {get; private set;}
    internal volatile string Status="V2 Detail";

    internal Ai(bool enable) {
        if(!enable) return;
        try {
            gpu=new OpenCl();
            Device=gpu.Start();
            // Kompilasi dan pemanasan tidak masuk pengukuran waktu per frame.
            var warm=new byte[Luma];
            for(int i=0;i<Luma;i++) warm[i]=96;
            gpu.Process(warm,result);
            for(int i=0;i<Luma;i++) if(Math.Abs(result[i]-96)>1)
                throw new InvalidOperationException("Validasi GPU");
            Status="AI AMD";
        } catch(Exception ex) { Fallback(ex.Message); }
    }
    internal static bool OverBudget(int frames,long ms) { return frames>=30 && ms>frames*18L; }
    internal void Apply(byte[] frame) {
        if(frame==null || frame.Length!=Frames.Size) throw new ArgumentException("NV12");
        detail.Apply(frame);
        if(Active){
            try {
                time.Start();
                gpu.Process(frame,result);
                time.Stop();
                if(OverBudget(++count,time.ElapsedMilliseconds)) Fallback("GPU lambat");
                else {
                    if(count>=30){count=0;time.Reset();}
                    Buffer.BlockCopy(result,0,frame,0,Luma);
                }
            } catch(Exception ex){Fallback(ex.Message);}
        }
    }
    void Fallback(string reason) {
        Dispose();
        Status="V2 Detail";
        Device=reason;
    }
    public void Dispose(){
        var old=gpu;
        gpu=null;
        if(old!=null) old.Dispose();
    }

    sealed class OpenCl : IDisposable {
        const string Lib="OpenCL.dll";
        const uint Vendor=0x1001, Name=0x102b, BuildLog=0x1183;
        const ulong Gpu=4, ReadWrite=1, WriteOnly=2, ReadOnly=4;
        static readonly P Zero=P.Zero;
        readonly P[] size={(P)640,(P)360};
        P context,queue,program,pool,restore,input,low,weights,output;

        static void Check(int error) {
            if(error!=0) throw new InvalidOperationException("OpenCL "+error);
        }
        static byte[] Info(P device,uint key){
            var value=new byte[512];
            Check(clGetDeviceInfo(device,key,(P)value.Length,value,Zero));
            return value;
        }
        static P FindDevice(){
            uint n;
            Check(clGetPlatformIDs(0,null,out n));
            var ids=new P[n];
            Check(clGetPlatformIDs(n,ids,out n));
            foreach(P platform in ids){
                uint m;
                if(clGetDeviceIDs(platform,Gpu,0,null,out m)!=0 || m==0) continue;
                var devices=new P[m];
                Check(clGetDeviceIDs(platform,Gpu,m,devices,out m));
                foreach(P d in devices) if(BitConverter.ToUInt32(Info(d,Vendor),0)==0x1002) return d;
            }
            throw new InvalidOperationException("GPU AMD tidak tersedia");
        }
        static byte[] Resource(string name){
            using(var s=typeof(Ai).Assembly.GetManifestResourceStream(name)){
                if(s==null) throw new InvalidDataException(name);
                using(var reader=new BinaryReader(s)) return reader.ReadBytes((int)s.Length);
            }
        }
        P BufferOf(ulong access,int bytes){
            int error;
            P mem=clCreateBuffer(context,access,(P)bytes,Zero,out error);
            Check(error);
            return mem;
        }
        static void Bind(P kernel,params P[] args){
            for(uint i=0;i<args.Length;i++) Check(clSetKernelArg(kernel,i,(P)P.Size,ref args[i]));
        }
        internal string Start(){
            P dev=FindDevice();
            int err;
            context=clCreateContext(Zero,1,ref dev,Zero,Zero,out err);Check(err);
            queue=clCreateCommandQueue(context,dev,0,out err);Check(err);
            P src=Marshal.StringToHGlobalAnsi(Encoding.UTF8.GetString(Resource("luma.cl")));
            try { program=clCreateProgramWithSource(context,1,ref src,Zero,out err);Check(err); }
            finally { Marshal.FreeHGlobal(src); }
            err=clBuildProgram(program,1,ref dev,"-cl-std=CL1.2",Zero,Zero);
            if(err!=0){
                var log=new byte[4096];
                clGetProgramBuildInfo(program,dev,BuildLog,(P)log.Length,log,Zero);
                throw new InvalidOperationException("OpenCL "+err+" "+Encoding.UTF8.GetString(log).TrimEnd('\0'));
            }
            pool=clCreateKernel(program,"pool",out err);Check(err);
            restore=clCreateKernel(program,"restore",out err);Check(err);
            var model=Resource("luma.bin");
            if(model.Length!=2492*4) throw new InvalidDataException("Bobot model");
            input=BufferOf(ReadOnly,Luma);
            low=BufferOf(ReadWrite,Luma/4*sizeof(float));
            output=BufferOf(WriteOnly,Luma);
            weights=BufferOf(ReadOnly,model.Length);
            Check(clEnqueueWriteBuffer(queue,weights,1,Zero,(P)model.Length,model,0,Zero,Zero));
            Bind(pool,input,low);
            Bind(restore,input,low,weights,output);
            return Encoding.UTF8.GetString(Info(dev,Name)).TrimEnd('\0');
        }
        internal void Process(byte[] src,byte[] dst){
            Check(clEnqueueWriteBuffer(queue,input,1,Zero,(P)Luma,src,0,Zero,Zero));
            Check(clEnqueueNDRangeKernel(queue,pool,2,Zero,size,Zero,0,Zero,Zero));
            Check(clEnqueueNDRangeKernel(queue,restore,2,Zero,size,Zero,0,Zero,Zero));
            Check(clEnqueueReadBuffer(queue,output,1,Zero,(P)Luma,dst,0,Zero,Zero));
        }
        public void Dispose(){
            if(restore!=Zero) clReleaseKernel(restore);
            if(pool!=Zero) clReleaseKernel(pool);
            foreach(var mem in new[]{output,weights,low,input}) if(mem!=Zero) clReleaseMemObject(mem);
            if(program!=Zero) clReleaseProgram(program);
            if(queue!=Zero) clReleaseCommandQueue(queue);
            if(context!=Zero) clReleaseContext(context);
        }
        [DllImport(Lib)] static extern int clGetPlatformIDs(uint n,[Out] P[] platforms,out uint found);
        [DllImport(Lib)] static extern int clGetDeviceIDs(P platform,ulong type,uint n,[Out] P[] devices,out uint found);
        [DllImport(Lib)] static extern int clGetDeviceInfo(P d,uint key,P len,[Out] byte[] data,P used);
        [DllImport(Lib)] static extern P clCreateContext(P properties,uint n,ref P device,P notify,P data,out int error);
        [DllImport(Lib)] static extern P clCreateCommandQueue(P ctx,P device,ulong flags,out int error);
        [DllImport(Lib)] static extern P clCreateProgramWithSource(P ctx,uint n,ref P text,P lengths,out int error);
        [DllImport(Lib)] static extern int clBuildProgram(P prog,uint n,ref P device,string options,P notify,P data);
        [DllImport(Lib)] static extern int clGetProgramBuildInfo(P prog,P dev,uint key,P len,[Out] byte[] data,P used);
        [DllImport(Lib)] static extern P clCreateKernel(P prog,string name,out int error);
        [DllImport(Lib)] static extern P clCreateBuffer(P ctx,ulong flags,P len,P host,out int error);
        [DllImport(Lib)] static extern int clSetKernelArg(P kernel,uint i,P len,ref P arg);
        [DllImport(Lib)] static extern int clEnqueueWriteBuffer(P queue,P mem,uint wait,P offset,P len,[In] byte[] data,uint n,P list,P evt);
        [DllImport(Lib)] static extern int clEnqueueReadBuffer(P queue,P mem,uint wait,P offset,P len,[Out] byte[] data,uint n,P list,P evt);
        [DllImport(Lib)] static extern int clEnqueueNDRangeKernel(P queue,P kernel,uint dim,P offset,P[] globalSize,P localSize,uint n,P list,P evt);
        [DllImport(Lib)] static extern int clReleaseMemObject(P mem);
        [DllImport(Lib)] static extern int clReleaseKernel(P kernel);
        [DllImport(Lib)] static extern int clReleaseProgram(P program);
        [DllImport(Lib)] static extern int clReleaseCommandQueue(P queue);
        [DllImport(Lib)] static extern int clReleaseContext(P context);
    }
}
