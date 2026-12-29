using System;
using System.Windows.Forms;
class UiCheck {
 [STAThread] static void Main(){
    using(var form=new PanelHD()){
        if(form.Text!="Kamera Jernih HD" || !form.Controls["start"].Enabled || form.Controls["stop"].Enabled) throw new Exception("Idle");
        var state=form.Controls["state"];
        var rate=form.Controls["rate"];
        if(state==null || rate==null || state.Text!="Berhenti" || rate.Text!="--" ||
           state.Font.Size<18 || rate.Font.Size<18 || form.BackColor.GetBrightness()>.25f)
            throw new Exception("Panel V2");
        foreach(Control c in form.Controls)
            if(!form.ClientRectangle.Contains(c.Bounds)) throw new Exception("Clipped "+c.Name);
        form.ActiveSession(true);
        form.ShowStatus("Aktif | V2 Natural");
        if(state.Text!="Aktif" || rate.Text!="--") throw new Exception("warmup");
        form.ShowStatus("Aktif | 720p | V2 Natural | 16,0 fps | 19 frame terkirim");
        if(rate.Text!="16,0") throw new Exception("measured fps");
        form.ShowStatus("Gagal | Kamera sibuk.");
        if(state.Text!="Gagal" || rate.Text!="--" || !form.Controls["message"].Text.Contains("sibuk"))
            throw new Exception("error status");
        form.ShowStatus("Berhenti");
        if(state.Text!="Berhenti" || rate.Text!="--") throw new Exception("stale fps");
        if(form.Controls["start"].Enabled || !form.Controls["stop"].Enabled || form.Controls["setup"].Enabled) throw new Exception("Active");
        form.ActiveSession(false);
        if(!form.Controls["start"].Enabled) throw new Exception("Reset");
    }
    Console.WriteLine("UI PASS");
 }
}
