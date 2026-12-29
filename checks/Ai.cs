using System;
using System.Diagnostics;
using System.IO;

internal class AiChecks {
    const int Y=1280*720;
    static void Check(bool ok,string what){ if(!ok) throw new Exception(what); }
    static byte[] Sample(){
        byte[] f=new byte[Frames.Size];
        var r=new Random(617);
        for(int i=0;i<Y;i++)
            f[i]=(byte)Math.Round(100+32*Math.Tanh((i%1280-640.0)/4)+r.Next(-7,8));
        for(int i=Y;i<f.Length;i++) f[i]=(byte)(i%2==0?107:152);
        return f;
    }
    static void Main(string[] args){
        var sample=Sample();
        var before=(byte[])sample.Clone();
        var detail=new Detail();
        detail.Apply(before);
        using(var off=new Ai(false)){
            var result=(byte[])sample.Clone();
            off.Apply(result);
            Check(!off.Active,"CPU fallback");
            for(int i=0;i<result.Length;i++) Check(result[i]==before[i],"fallback mismatch");
        }
        Check(!Ai.OverBudget(29,900) && !Ai.OverBudget(30,240),"premature fallback");
        Check(Ai.OverBudget(30,750),"slow GPU");
        if(args.Length==0){ Console.WriteLine("AI fallback PASS");return; }
        using(var ai=new Ai(true)){
            Check(ai.Active,"OpenCL AMD "+ai.Status);
            Console.WriteLine(ai.Device);
            var f=(byte[])sample.Clone();
            ai.Apply(f);
            Check(ai.Active,"gpu execution");
            long raw=0,filtered=0,contrast=0;
            for(int i=0;i<Y;i++){
                if(i%1280<600){
                    raw+=(sample[i]-68)*(sample[i]-68);
                    filtered+=(f[i]-68)*(f[i]-68);
                }
                if(i%1280==637) contrast+=f[i+6]-f[i];
                Check(f[i]>=16 && f[i]<=235,"range");
            }
            Console.WriteLine("noise power {0:F3} edge {1:F1}",(double)filtered/raw,contrast/720.0);
            Check(filtered*2<raw && contrast>720*43,"restoration");
            for(int i=Y;i<f.Length;i++) Check(f[i]==sample[i],"UV");
            for(int i=0;i<Y;i++) f[i]=102;
            ai.Apply(f);
            for(int i=0;i<Y;i++) Check(Math.Abs(f[i]-102)<=1,"flat or previous frame");
            var clock=Stopwatch.StartNew();
            for(int k=0;k<90;k++){
                Buffer.BlockCopy(sample,0,f,0,Y); ai.Apply(f);
            }
            Check(ai.Active,"GPU fell back");
            Console.WriteLine("AMD PASS {0:F2} ms/frame",clock.Elapsed.TotalMilliseconds/90);
        }
    }
}
