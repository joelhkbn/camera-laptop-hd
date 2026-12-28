using System;
using CamCtl;
using System.Windows.Forms;
using System.Threading;
using System.Reflection;
class Checks {
    static int tests;
    static void Eq(object expected, object actual) {
        tests++;
        if (!object.Equals(expected, actual)) throw new Exception("Case " + tests + ": expected " + expected + ", got " + actual);
    }
    [STAThread]
    static void Main() {
        string path = @"\\?\usb#vid_0c45&pid_6366&mi_00#fake";
        Eq(-1, Adaptive.Select(new string[0]));
        Eq(-1, Adaptive.Select(new[]{null, "USB Camera", path.Replace("6366","63660"), path.Replace("00#", "01#")}));
        Eq(1, Adaptive.Select(new[]{"USB Camera", path.ToUpperInvariant()}));
        Eq(-1, Adaptive.Select(new[]{path, path+"2"}));
        Eq(null, ProfileMode.Choose(-1));
        Eq(null, ProfileMode.Choose(256));
        for (int y=0; y<256; y++) Eq(y<125 ? "balanced":"smooth",ProfileMode.Choose(y));
        Eq(0, Adaptive.Luma(new byte[4],1,1));
        Eq(255, Adaptive.Luma(new byte[]{255,255,255,0},1,1));
        Eq(-1, Adaptive.Luma(new byte[3],1,1));
        Eq("auto", ProfileMode.Install(null));
        Eq("balanced", ProfileMode.Install("balanced"));
        Eq(null, ProfileMode.Background("auto",true));
        Eq(null, ProfileMode.Background("auto:smooth",false));
        Eq(null, ProfileMode.Background("auto:balanced",true));
        Eq("ensure natural", ProfileMode.Background("natural",false));
        Eq("apply natural", ProfileMode.Background("natural",true));
        Eq(null, ProfileMode.Result("auto",1,"OK smooth"));
        Eq(null, ProfileMode.Result("auto",0,"OK clean"));
        Eq("auto:smooth", ProfileMode.Result("auto",0,"OK smooth Y=150"));
        Eq(null, ProfileMode.Result("balanced",2,"PARTIAL balanced"));
        Eq("balanced", ProfileMode.Result("balanced",0,"OK balanced"));
        Eq("auto",ProfileMode.Upgrade(false,"natural",null));
        Eq("balanced",ProfileMode.Upgrade(true,"balanced",null));
        Eq("auto:smooth",ProfileMode.Upgrade(true,"auto:smooth","auto"));
        Eq("auto", ProfileMode.Upgrade(true,"balanced","auto"));
        Eq("natural", ProfileMode.Upgrade(false,null,"natural"));
        Eq(127, Adaptive.Luma(new byte[]{0,0,0,255,255,255,255,0},2,1));
        Eq(-1, Adaptive.Luma(null,int.MaxValue,1));
        Eq(null, ProfileMode.Result("auto",0,"OK smooth"));
        Eq(null, ProfileMode.Result("auto",0,"OK smooth Y=4"));
        Eq(null, ProfileMode.Result("auto",0,"OK balanced Y=-1"));
        Eq(null, ProfileMode.Result("auto",0,"OK smooth Y=400"));
        Eq("auto", ProfileMode.AfterInstall("auto","smooth",3,"Kamera sibuk"));
        Eq("balanced", ProfileMode.AfterInstall("balanced","natural",2,"PARTIAL natural"));
        Eq("natural", ProfileMode.AfterInstall("balanced","natural",0,"OK natural"));
        Eq("auto", ProfileMode.AfterInstall("balanced","auto",0,""));
        string msg;
        Eq(-1,ProfileMode.Run(Environment.GetEnvironmentVariable("ComSpec"),"/d /c ping -n 4 127.0.0.1",out msg,100));
        TrayChecks();
        Console.WriteLine("PASS " + tests);
    }

    static T Field<T>(object obj, string name) {
        return (T)obj.GetType().GetField(name,BindingFlags.Instance|BindingFlags.NonPublic).GetValue(obj);
    }

    static void WaitForTray(KameraJernih.TrayContext tray) {
        var clock = System.Diagnostics.Stopwatch.StartNew();
        while (Field<bool>(tray,"_busy") && clock.ElapsedMilliseconds<3000) {
            Application.DoEvents();
            Thread.Sleep(5);
        }
        Eq(false,Field<bool>(tray,"_busy"));
    }

    static void TrayChecks() {
        string saved = null, command = null;
        int calls=0;
        using(var tray = new KameraJernih.TrayContext("auto", p => saved=p,
            delegate(string args,out string text) {
                command=args;
                calls++;
                text=calls==1 ? "OK smooth Y=151" : calls==2 ? "Kamera sibuk" : "OK natural";
                return calls==2 ? 3 : 0;
            })) {
            try {
                Eq(0,calls);
                Eq(false,Field<System.Windows.Forms.Timer>(tray,"_timer").Enabled);
                var measure=Field<ToolStripMenuItem>(tray,"_measure");
                measure.PerformClick();
                WaitForTray(tray);
                Eq("auto",command);
                Eq("auto:smooth",saved);
                measure.PerformClick();
                WaitForTray(tray);
                Eq(2,calls);
                Eq("auto:smooth",saved);
                var menu=Field<ContextMenuStrip>(tray,"_menu");
                ((ToolStripMenuItem)menu.Items[2]).DropDownItems[1].PerformClick();
                WaitForTray(tray);
                Eq("apply natural",command);
                Eq("natural",saved);
                Eq(true,Field<System.Windows.Forms.Timer>(tray,"_timer").Enabled);
            } finally { tray.ExitThread(); }
        }
    }
}
