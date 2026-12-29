using System;
using System.IO;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;
using System.Threading.Tasks;

internal sealed class PanelHD : Form {
    readonly Label status=new Label();
    Process session;
    bool closing;
    string FileAt(string file){ return Path.Combine(AppDomain.CurrentDomain.BaseDirectory,file); }
    Button Add(string key,string caption,int x,int y,EventHandler click) {
        var b=new Button{Name=key,Text=caption,Location=new Point(x,y),Size=new Size(214,44),FlatStyle=FlatStyle.Flat,BackColor=Color.White};
        b.FlatAppearance.BorderColor=Color.LightSteelBlue;
        b.Click+=click;
        Controls.Add(b);
        return b;
    }
    internal PanelHD(){
        Text="Kamera Jernih HD";
        Font=new Font("Segoe UI",10);
        BackColor=Color.FromArgb(244,248,251);
        ForeColor=Color.FromArgb(23,46,67);
        ClientSize=new Size(494,306);
        FormBorderStyle=FormBorderStyle.FixedSingle;
        MaximizeBox=false;
        StartPosition=FormStartPosition.CenterScreen;
        Controls.Add(new Label{Text=Text,Font=new Font("Segoe UI",18,FontStyle.Bold),Bounds=new Rectangle(22,16,440,40)});
        Controls.Add(new Label{Text="Setelah Mulai, pilih Kamera Jernih HD di aplikasi video.",Bounds=new Rectangle(26,65,445,30)});
        status.Bounds=new Rectangle(26,98,442,58);
        status.Text="Berhenti";
        Controls.Add(status);
        var start=Add("start","Mulai",26,160,Begin);
        start.BackColor=Color.Teal;
        start.ForeColor=Color.White;
        Add("stop","Stop",254,160,delegate{Stop();});
        Add("setup","Pasang komponen",26,235,delegate{Register("install");});
        Add("remove","Lepas komponen",254,235,delegate{Register("remove");});
        ActiveSession(false);
        FormClosing+=delegate(object sender,FormClosingEventArgs e){
            if(session==null) return;
            closing=true; e.Cancel=true; Stop();
        };
    }
    internal void ActiveSession(bool active) {
        foreach(string key in new[]{"start","setup","remove"}) Controls[key].Enabled=!active;
        Controls["stop"].Enabled=active;
    }
    void Register(string action){
        try {
            using(var p=Process.Start(new ProcessStartInfo(FileAt("KJRegister.exe"),action){Verb="runas",UseShellExecute=true})){
                p.WaitForExit();
                status.Text=p.ExitCode!=0 ? "Perubahan komponen gagal." : action=="install" ? "Komponen terpasang." : "Komponen dilepas.";
            }
        } catch(Exception ex){status.Text=ex.Message;}
    }
    async void Begin(object sender,EventArgs e){
        ActiveSession(true);
        status.Text="Memulai kamera...";
        try {
            session=Process.Start(new ProcessStartInfo(FileAt("KJSession.exe")){
                CreateNoWindow=true,UseShellExecute=false,RedirectStandardInput=true,RedirectStandardOutput=true});
            string line;
            while((line=await session.StandardOutput.ReadLineAsync())!=null)
                status.Text=line;
            await Task.Run(()=>session.WaitForExit());
            if(session.ExitCode!=0 && !status.Text.StartsWith("Gagal")) status.Text="Sesi terputus. Periksa V1.";
        } catch(Exception ex){status.Text=ex.Message;}
        finally {
            if(session!=null) session.Dispose();
            session=null;
            ActiveSession(false);
            if(closing) Close();
        }
    }
    void Stop(){
        Controls["stop"].Enabled=false;
        status.Text="Menutup kamera dan memulihkan V1...";
        try { session.StandardInput.Close(); } catch(IOException) {}
    }
    [STAThread] static void Main(){
        Application.EnableVisualStyles();
        Application.Run(new PanelHD());
    }
}
