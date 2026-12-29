using System;
class NeutralChecks {
    static byte[] Sample(byte y,byte u,byte v){
        var x=new byte[Frames.Size];
        for(int i=0;i<921600;i++) x[i]=y;
        for(int i=921600;i<x.Length;i+=2){x[i]=u; x[i+1]=v;}
        return x;
    }
    static void CheckRecovery() {
        const int uv=1280*720;
        var frame=Sample(180,121,133);
        byte[,] patches={
            {90,127,133}, {80,127,142}, {35,127,133},
            {85,128,128}, {90,85,182}, {90,143,116}
        };
        for(int p=0;p<patches.GetLength(0);p++) {
            int x=p*2;
            frame[x]=frame[x+1]=frame[1280+x]=frame[1281+x]=patches[p,0];
            frame[uv+x]=patches[p,1];
            frame[uv+x+1]=patches[p,2];
        }
        new Neutral().Apply(frame);
        if(frame[uv]<115 || frame[uv]>122 || frame[uv+1]<138 || frame[uv+1]>145)
            throw new Exception("purple midtones");
        if(frame[uv+2]<114 || frame[uv+2]>126 || frame[uv+3]<163 || frame[uv+3]>182)
            throw new Exception("muted red");
        for(int p=0;p<patches.GetLength(0);p++) {
            if(frame[2*p]!=patches[p,0]) throw new Exception("luma changed");
            if(p>=2 && (frame[uv+2*p]!=patches[p,1] || frame[uv+2*p+1]!=patches[p,2]))
                throw new Exception("unrelated color changed "+p);
        }
        if(frame[uv+12]!=128 || frame[uv+13]!=128) throw new Exception("highlight");
        var noHighlight=Sample(90,127,133);
        new Neutral().Apply(noHighlight);
        if(noHighlight[uv]!=frame[uv] || noHighlight[uv+1]!=frame[uv+1])
            throw new Exception("midtones depend on background");
    }
    static void Main(){
        CheckRecovery();
        const int uv=1280*720;
        var ramp=Sample(90,127,128);
        for(int v=128;v<=190;v++) ramp[uv+2*v+1]=(byte)v;
        new Neutral().Apply(ramp);
        for(int v=129;v<=190;v++){
            int i=uv+2*v+1;
            int step=ramp[i]-ramp[i-2];
            if(step<0 || step>4) throw new Exception("red ramp "+v);
            if(v>=134 && v<=136 && step>2) throw new Exception("red speckles "+v);
            if(v>=184 && (ramp[i]!=v || ramp[i-1]!=127)) throw new Exception("strong red");
        }
        var c=new Neutral();
        var x=Sample(180,121,133);
        c.Apply(x);
        if(x[0]!=180 || x[921600]!=128 || x[921601]!=128) throw new Exception("yellow cast");
        var dark=Sample(35,121,133);
        c.Apply(dark);
        if(dark[921600]!=121 || dark[921601]!=133) throw new Exception("shadow");
        var red=Sample(180,85,182);
        new Neutral().Apply(red);
        if(red[921600]!=85 || red[921601]!=182) throw new Exception("colored scene");
        var white=Sample(170,128,128);
        new Neutral().Apply(white);
        if(white[921600]!=128 || white[921601]!=128) throw new Exception("neutral");
        c.Apply(white);
        if(white[921600]<132 || white[921600]>135) throw new Exception("abrupt change");
        Console.WriteLine("Neutral PASS");
    }
}
