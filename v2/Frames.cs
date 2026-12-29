using System;
using System.IO;
using System.IO.Pipes;
using System.Diagnostics;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Threading;

internal sealed class Frames {
    internal const int Size = 1280*720*3/2;
    readonly byte[] latest = new byte[Size];
    readonly Stopwatch clock=Stopwatch.StartNew();
    long id, stamp;
    volatile bool closed;
    NamedPipeServerStream server;
    internal long Count { get { lock(latest) return id; } }
    internal long Now { get { return clock.ElapsedMilliseconds; } }
    internal long Sent;

    internal static string Target(string[] names) {
        string result=null;
        foreach(string path in names) {
            if(path==null || !path.StartsWith(@"@device_pnp_\\?\usb#vid_0c45&pid_6366&mi_00#",StringComparison.OrdinalIgnoreCase)) continue;
            if(result!=null || path.IndexOf('"')>=0) return null;
            result=path;
        }
        return result;
    }

    internal static bool Read(Stream source, byte[] dst) {
        for(int pos=0;pos<Size;) {
            int read=source.Read(dst,pos,Size-pos);
            if(read==0) return false;
            pos+=read;
        }
        return true;
    }

    internal bool Publish(byte[] src,long time) {
        lock(latest) {
            if(closed || src.Length!=Size) return false;
            Buffer.BlockCopy(src,0,latest,0,Size);
            stamp=time;
            id++;
            Monitor.PulseAll(latest);
            return true;
        }
    }
    internal bool CopyNew(byte[] dst,long last,long time) {
        lock(latest) {
            if(closed || last>=id || time-stamp>400) return false;
            Buffer.BlockCopy(latest,0,dst,0,Size);
            return true;
        }
    }

    internal void Close() {
        lock(latest) {
            closed=true;
            Array.Clear(latest,0,Size);
            Monitor.PulseAll(latest);
        }
        if(server!=null) server.Dispose();
    }
    internal void Start() {
        var security=new PipeSecurity();
        security.SetAccessRuleProtection(true,false);
        security.AddAccessRule(new PipeAccessRule(WindowsIdentity.GetCurrent().User,PipeAccessRights.FullControl,AccessControlType.Allow));
        foreach(var sid in new[]{WellKnownSidType.LocalServiceSid,WellKnownSidType.LocalSystemSid,WellKnownSidType.NetworkServiceSid})
            security.AddAccessRule(new PipeAccessRule(new SecurityIdentifier(sid,null),PipeAccessRights.Read,AccessControlType.Allow));
        server=new NamedPipeServerStream("KameraJernihHD.8bd55803",PipeDirection.Out,1,PipeTransmissionMode.Byte,PipeOptions.Asynchronous,0,65536,security);
        new Thread(Serve){IsBackground=true}.Start();
    }
    internal static long NextDue(long last,long nowUs) {
        return last==0 || nowUs-last>67000 ? nowUs : last+33333;
    }
    [System.Runtime.InteropServices.DllImport("kernel32.dll")]
    static extern Microsoft.Win32.SafeHandles.SafeWaitHandle CreateWaitableTimerEx(
        IntPtr attributes,IntPtr name,uint flags,uint access);
    [System.Runtime.InteropServices.DllImport("kernel32.dll")]
    static extern bool SetWaitableTimer(Microsoft.Win32.SafeHandles.SafeWaitHandle timer,
        ref long due,int period,IntPtr callback,IntPtr data,bool resume);
    long Microseconds { get { return clock.Elapsed.Ticks/10; } }
    void Serve() {
        using(var timer=new EventWaitHandle(false,EventResetMode.AutoReset)) {
            var handle=CreateWaitableTimerEx(IntPtr.Zero,IntPtr.Zero,2,0x100002);
            if(!handle.IsInvalid) timer.SafeWaitHandle=handle;
            Serve(timer,handle);
        }
    }
    void Serve(EventWaitHandle timer,Microsoft.Win32.SafeHandles.SafeWaitHandle handle) {
        byte[] dst=new byte[Size];
        while(!closed) {
            try {
                server.WaitForConnection();
                long last=0,due=0;
                while(!closed) {
                    lock(latest) {
                        if(!CopyNew(dst,last,Now)) { Monitor.Wait(latest,100); continue; }
                        last=id;
                    }
                    due=NextDue(due,Microseconds);
                    long wait=(Microseconds-due)*10;
                    if(wait<0 && !handle.IsInvalid && SetWaitableTimer(handle,ref wait,0,IntPtr.Zero,IntPtr.Zero,false))
                        timer.WaitOne(50);
                    if(closed) break;
                    server.Write(dst,0,Size);
                    Interlocked.Increment(ref Sent);
                }
            }
            catch(IOException) { }
            catch(InvalidOperationException) { if(closed) return; }
            finally {
                try { if(!closed) server.Disconnect(); }
                catch(IOException) { }
                catch(InvalidOperationException) { }
            }
        }
    }
}


