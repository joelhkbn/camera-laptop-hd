using System;
class NeutralChecks {
    static byte[] Sample(byte y,byte u,byte v){
        var x=new byte[Frames.Size];
        for(int i=0;i<921600;i++) x[i]=y;
        for(int i=921600;i<x.Length;i+=2){x[i]=u; x[i+1]=v;}
        return x;
    }
    static void CheckNoRedPatch() {
        const int uv=1280*720;
        // Dinding terang yang sedikit hangat tidak boleh berubah menjadi bercak merah.
        var wall=Sample(142,127,134);
        new Neutral().Apply(wall);
        if(wall[0]!=142) throw new Exception("luma changed");
        if(wall[uv+1]>136) throw new Exception("red patch "+wall[uv+1]);
    }
    static void CheckWarmth() {
        const int uv=1280*720;
        // Midtone kulit tetap mendapat kehangatan lembut tanpa menggeser dinding terang.
        var skin=Sample(90,127,130);
        new Neutral().Apply(skin);
        if(skin[uv+1]<131 || skin[uv+1]>138 || skin[uv]>127) throw new Exception("midtone warmth "+skin[uv]+"/"+skin[uv+1]);
    }
    static void Main(){
        CheckNoRedPatch();
        CheckWarmth();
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
