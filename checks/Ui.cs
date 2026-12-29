using System;
using System.Windows.Forms;
class UiCheck {
 [STAThread] static void Main(){
    using(var form=new PanelHD()){
        if(form.Text!="Kamera Jernih HD" || !form.Controls["start"].Enabled || form.Controls["stop"].Enabled) throw new Exception("Idle");
        form.ActiveSession(true);
        if(form.Controls["start"].Enabled || !form.Controls["stop"].Enabled || form.Controls["setup"].Enabled) throw new Exception("Active");
        form.ActiveSession(false);
        if(!form.Controls["start"].Enabled) throw new Exception("Reset");
    }
    Console.WriteLine("UI PASS");
 }
}
