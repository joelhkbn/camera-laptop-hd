using System;
using System.IO;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Threading.Tasks;

internal sealed class PanelHD : Form {
    static readonly Color Ink=Color.FromArgb(14,19,25), Card=Color.FromArgb(26,34,43),
        Mint=Color.FromArgb(99,238,193), White=Color.FromArgb(240,245,248),
        Muted=Color.FromArgb(164,181,197), Line=Color.FromArgb(50,64,76),
        Coral=Color.FromArgb(255,138,128);
    readonly Label state,rate,message;
    Process session;
    bool closing;
    string FileAt(string file){ return Path.Combine(AppDomain.CurrentDomain.BaseDirectory,file); }

    static GraphicsPath Round(Rectangle r,int d) {
        var path=new GraphicsPath();
        path.AddArc(r.Left,r.Top,d,d,180,90);
        path.AddArc(r.Right-d,r.Top,d,d,270,90);
        path.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);
        path.AddArc(r.Left,r.Bottom-d,d,d,90,90);
        path.CloseFigure();
        return path;
    }
    sealed class ActionButton : Button {
        bool hover;
        protected override void OnMouseEnter(EventArgs e){ base.OnMouseEnter(e); hover=true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e){ base.OnMouseLeave(e); hover=false; Invalidate(); }
        protected override void OnPaint(PaintEventArgs e){
            var g=e.Graphics;
            g.SmoothingMode=SmoothingMode.AntiAlias;
            bool main=Name=="start" || Name=="stop";
            Color fill=Enabled && main ? (Name=="start"?Mint:Coral) : Card;
            Color text=Enabled ? (main?Ink:White) : Color.FromArgb(132,147,163);
            if(hover && Enabled) fill=ControlPaint.Light(fill,.16f);
            g.Clear(Ink);
            using(var path=Round(new Rectangle(1,1,Width-3,Height-3),20))
            using(var brush=new SolidBrush(fill))
            using(var pen=new Pen(Focused && ShowFocusCues ? White : main?fill:Line,2)){
                g.FillPath(brush,path);
                g.DrawPath(pen,path);
            }
            var rect=ClientRectangle;
            if(main){
                int x=(Width-TextRenderer.MeasureText(Text,Font).Width)/2-12,y=Height/2;
                using(var brush=new SolidBrush(text)){
                    if(Name=="start") g.FillPolygon(brush,new[]{new Point(x,y-8),new Point(x+13,y),new Point(x,y+8)});
                    else g.FillRectangle(brush,x,y-6,12,12);
                }
                rect.Offset(11,0);
            }
            TextRenderer.DrawText(g,Text,Font,rect,text,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);
        }
    }
    Label Caption(string key,string text,int x,int y,int width,int height,float size,Color color,bool card=false){
        var label=new Label{Name=key,Text=text,Bounds=new Rectangle(x,y,width,height),
            TextAlign=ContentAlignment.MiddleLeft,ForeColor=color,BackColor=card?Card:Ink,
            Font=new Font(size>=11?"Segoe UI Semibold":"Segoe UI",size)};
        Controls.Add(label);
        return label;
    }
    void Add(string key,string caption,int x,int y,EventHandler click) {
        bool primary=key=="start" || key=="stop";
        var b=new ActionButton{Name=key,Text=caption,Location=new Point(x,y),Size=new Size(237,primary?54:42),
            FlatStyle=FlatStyle.Flat,Cursor=Cursors.Hand,Font=new Font("Segoe UI Semibold",primary?12:10)};
        b.Click+=click;
        Controls.Add(b);
    }
    internal PanelHD(){
        Text="Kamera Jernih HD";
        ShowIcon=false;
        Font=new Font("Segoe UI",10);
        BackColor=Ink;
        ForeColor=White;
        DoubleBuffered=true;
        ClientSize=new Size(540,407);
        FormBorderStyle=FormBorderStyle.FixedSingle;
        MaximizeBox=false;
        StartPosition=FormStartPosition.CenterScreen;
        Caption("title",Text,78,19,310,42,16,White);
        Caption("mode","V2 Natural",392,24,121,32,11,Mint).TextAlign=ContentAlignment.MiddleRight;
        Caption("statusTitle","STATUS KAMERA",48,91,210,21,9,Muted,true);
        state=Caption("state","",47,111,269,49,23,White,true);
        Caption("resolution","1280 × 720",48,158,236,23,10,Muted,true);
        Caption("rateTitle","LAJU FRAME",346,91,142,21,9,Muted,true);
        rate=Caption("rate","--",344,111,144,49,23,Mint,true);
        Caption("units","fps",346,158,138,23,10,Muted,true);
        message=Caption("message","",26,201,490,49,10,Muted);
        ShowStatus("Berhenti");
        Add("start","Mulai",26,252,Begin);
        Add("stop","Stop",277,252,delegate{Stop();});
        Caption("components","KOMPONEN WINDOWS",26,319,300,23,9,Muted);
        Add("setup","Pasang komponen",26,345,delegate{Register("install");});
        Add("remove","Lepas komponen",277,345,delegate{Register("remove");});
        ActiveSession(false);
        FormClosing+=delegate(object sender,FormClosingEventArgs e){
            if(session==null) return;
            closing=true; e.Cancel=true; Stop();
        };
    }
    protected override void OnPaint(PaintEventArgs e){
        base.OnPaint(e);
        var g=e.Graphics;
        g.SmoothingMode=SmoothingMode.AntiAlias;
        using(var card=Round(new Rectangle(26,74,488,124),32))
        using(var badge=Round(new Rectangle(26,19,42,42),24))
        using(var lens=Round(new Rectangle(35,32,24,17),7))
        using(var dark=new SolidBrush(Card))
        using(var green=new SolidBrush(Mint))
        using(var pen=new Pen(Ink,2))
        using(var line=new Pen(Line)){
            g.FillPath(dark,card);
            g.DrawLine(line,321,94,321,177);
            g.FillPath(green,badge);
            g.DrawPath(pen,lens);
            g.DrawEllipse(pen,43,36,8,8);
            g.DrawLine(pen,42,29,52,29);
        }
    }
    internal void ShowStatus(string line){
        string[] parts=line.Split('|');
        string key=parts[0].Trim();
        bool live=key=="Aktif",failed=key=="Gagal";
        state.Text=live || failed || key=="Berhenti" || key=="Memulai" || key=="Menutup" ? key : "Berhenti";
        state.ForeColor=live?Mint:failed?Coral:White;
        rate.Text=live && parts.Length>=4 && parts[3].Trim().EndsWith(" fps")
            ? parts[3].Trim().Split(' ')[0] : "--";
        message.ForeColor=failed?Coral:Muted;
        if(live) message.Text=parts.Length>=5?parts[4].Trim():"Pilih Kamera Jernih HD di aplikasi video.";
        else if(failed && parts.Length>1) message.Text=parts[1].Trim()=="Access is denied"
            ?"Akses ditolak. Jika tray V1 dijalankan sebagai administrator, keluar lalu buka kembali seperti biasa.":parts[1].Trim();
        else if(key=="Berhenti") message.Text="Klik Mulai, lalu pilih Kamera Jernih HD di aplikasi video.";
        else if(key=="Memulai") message.Text="Menyiapkan kamera dan memeriksa profil V1...";
        else if(key=="Menutup") message.Text="Memulihkan profil dan tray V1...";
        else message.Text=line;
    }
    internal void ActiveSession(bool active) {
        foreach(string key in new[]{"start","setup","remove"}) Controls[key].Enabled=!active;
        Controls["stop"].Enabled=active;
    }
    void Register(string action){
        try {
            using(var p=Process.Start(new ProcessStartInfo(FileAt("KJRegister.exe"),action){Verb="runas",UseShellExecute=true})){
                p.WaitForExit();
                ShowStatus(p.ExitCode!=0 ? "Perubahan komponen gagal." : action=="install" ? "Komponen terpasang." : "Komponen dilepas.");
            }
        } catch(Exception ex){ShowStatus("Gagal | "+ex.Message);}
    }
    async void Begin(object sender,EventArgs e){
        ActiveSession(true);
        ShowStatus("Memulai");
        try {
            session=Process.Start(new ProcessStartInfo(FileAt("KJSession.exe")){
                CreateNoWindow=true,UseShellExecute=false,RedirectStandardInput=true,RedirectStandardOutput=true});
            string line;
            while((line=await session.StandardOutput.ReadLineAsync())!=null)
                if(Controls["stop"].Enabled || !line.StartsWith("Aktif")) ShowStatus(line);
            await Task.Run(()=>session.WaitForExit());
            if(session.ExitCode!=0 && state.Text!="Gagal") ShowStatus("Gagal | Sesi terputus. Periksa V1.");
        } catch(Exception ex){ShowStatus("Gagal | "+ex.Message);}
        finally {
            if(session!=null) session.Dispose();
            session=null;
            ActiveSession(false);
            if(closing) Close();
        }
    }
    void Stop(){
        Controls["stop"].Enabled=false;
        ShowStatus("Menutup");
        try { session.StandardInput.Close(); } catch(IOException) {}
    }
    [STAThread] static void Main(){
        Application.EnableVisualStyles();
        Application.Run(new PanelHD());
    }
}
