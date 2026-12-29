using System;
using System.Threading;
class Pattern {
 static void Main(){
  var f=new Frames(); f.Start();
  var x=new byte[Frames.Size];
  for(int i=1280*720;i<x.Length;i++) x[i]=128;
  for(int n=0;n<900 && !System.IO.File.Exists("stop.signal");n++){
   for(int i=0;i<1280*720;i++) x[i]=(byte)(40+n%180);
   f.Publish(x,f.Now);
   Thread.Sleep((int)Math.Max(0,(n+1)*1000/30-f.Now));
  }
  f.Close(); Console.WriteLine("sent="+f.Sent);
 }
}
