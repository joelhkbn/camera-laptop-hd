using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using Microsoft.Win32;
using System.Windows.Forms;

static class Register {
    const string Key=@"SOFTWARE\Classes\CLSID\{8BD55803-225A-4BD8-88D3-2AE1BA011881}";
    static int Main(string[] args) {
        try {
            string root=Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            string dir=Path.Combine(root,"KameraJernihHD");
            string path=Path.Combine(dir,"KJSource.dll");
            if(args.Length==1 && args[0]=="setup") { int rc=Main(new[]{"install"}); return rc==0 ? Main(new[]{"pause"}) : rc; }
            if(args.Length!=1 || (args[0]!="install" && args[0]!="remove" && args[0]!="pause")) {
                MessageBox.Show("Pilih Pasang atau Lepas dari aplikasi Kamera Jernih HD.");
                return 1;
            }
            if(args[0]=="pause") {
                foreach(var p in Process.GetProcessesByName("KameraJernih")) {
                    if(p.SessionId==Process.GetCurrentProcess().SessionId &&
                       String.Equals(p.MainModule.FileName,Path.Combine(root,@"KameraJernih\KameraJernih.exe"),StringComparison.OrdinalIgnoreCase)) {
                        p.Kill();
                        if(!p.WaitForExit(3000)) return 3;
                    }
                }
                return 0;
            }
            if(Directory.Exists(dir) && (File.GetAttributes(dir)&FileAttributes.ReparsePoint)!=0) return 4;
            using(var key=Registry.LocalMachine.OpenSubKey(Key+@"\InprocServer32")) {
                if(key!=null && !String.Equals(key.GetValue(null) as string,path,StringComparison.OrdinalIgnoreCase)) return 5;
            }
            if(args[0]=="remove") {
                Registry.LocalMachine.DeleteSubKeyTree(Key,false);
                if(File.Exists(path)) File.Delete(path);
                if(Directory.Exists(dir) && Directory.GetFileSystemEntries(dir).Length==0) Directory.Delete(dir);
                return 0;
            }
            Directory.CreateDirectory(dir);
            string stage=Path.Combine(dir,Guid.NewGuid().ToString("N")+".tmp");
            using(var input=Assembly.GetExecutingAssembly().GetManifestResourceStream("KJSource.dll"))
            using(var output=new FileStream(stage,FileMode.CreateNew,FileAccess.Write)) input.CopyTo(output);
            if(File.Exists(path)) File.Replace(stage,path,null); else File.Move(stage,path);
            using(var key=Registry.LocalMachine.CreateSubKey(Key+@"\InprocServer32")) {
                key.SetValue("",path);
                key.SetValue("ThreadingModel","Both");
            }
            return 0;
        } catch(Exception ex) { Console.Error.WriteLine(ex.Message); return 2; }
    }
}

