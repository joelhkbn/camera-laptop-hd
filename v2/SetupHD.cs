using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace KameraJernihHDSetup
{
    static class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            bool install = false, uninstall = false, uninstallRun = false, noLaunch = false;
            string extract = null, logPath = null;
            if (args != null)
            {
                for (int i = 0; i < args.Length; i++)
                {
                    string a = args[i];
                    if (string.Equals(a, "/install", StringComparison.OrdinalIgnoreCase)) install = true;
                    if (string.Equals(a, "/uninstall", StringComparison.OrdinalIgnoreCase)) uninstall = true;
                    if (string.Equals(a, "/uninstall-run", StringComparison.OrdinalIgnoreCase)) uninstallRun = true;
                    if (string.Equals(a, "/nolaunch", StringComparison.OrdinalIgnoreCase)) noLaunch = true;
                    if (string.Equals(a, "/extract", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length) extract = args[++i];
                    if (string.Equals(a, "/log", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length) logPath = args[++i];
                }
            }
            if (extract != null)
            {
                try { Installer.ExtractAll(extract); Console.WriteLine("OK"); Environment.ExitCode = 0; }
                catch (Exception ex) { Console.Error.WriteLine(ex.Message); Environment.ExitCode = 1; }
                return;
            }
            if (uninstallRun)
            {
                try { Installer.UninstallCore(); Environment.ExitCode = 0; }
                catch { Environment.ExitCode = 1; }
                return;
            }
            if (uninstall)
            {
                try { Installer.Uninstall(); Environment.ExitCode = 0; }
                catch { Environment.ExitCode = 1; }
                return;
            }
            if (install)
            {
                string lp = logPath != null ? logPath : Path.Combine(Path.GetTempPath(), "KameraJernihHD-Install.log");
                Action<string> log = delegate(string s)
                {
                    try { File.AppendAllText(lp, "[" + DateTime.Now.ToString("HH:mm:ss") + "] " + s + "\r\n"); } catch { }
                };
                try { Installer.Install(log, !noLaunch); Environment.ExitCode = 0; }
                catch (Exception ex) { log("ERROR: " + ex.Message); Environment.ExitCode = 1; }
                return;
            }
            Application.Run(new SetupForm());
        }
    }

    public static class Installer
    {
        public static readonly string InstallDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "KameraJernihHD");
        public static readonly string PanelPath = Path.Combine(InstallDir, "KameraJernihHD.exe");
        public static readonly string SetupCopyPath = Path.Combine(InstallDir, "KameraJernihHD-Setup.exe");
        public static readonly string UninstallKey = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\KameraJernihHD";
        public static readonly string StartMenuDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonPrograms), "Kamera Jernih HD");
        public static readonly string StartMenuLink = Path.Combine(StartMenuDir, "Kamera Jernih HD.lnk");
        static readonly string[] Files = {
            "KameraJernihHD.exe", "KJSession.exe", "KJControl.exe", "KJRegister.exe", "KJHost.exe",
            "README.md", "LICENSE-VCamSample.txt", "LICENSE-WIL.txt"
        };

        public static bool IsInstalled() { return File.Exists(PanelPath); }

        public static void ExtractAll(string dir)
        {
            Directory.CreateDirectory(dir);
            foreach (string file in Files) ExtractResource(file, Path.Combine(dir, file));
        }

        public static void ExtractResource(string name, string dest)
        {
            using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
            {
                if (s == null) throw new Exception("Resource tidak ditemukan: " + name);
                using (FileStream fs = new FileStream(dest, FileMode.Create, FileAccess.Write))
                {
                    byte[] buf = new byte[8192];
                    int n;
                    while ((n = s.Read(buf, 0, buf.Length)) > 0) fs.Write(buf, 0, n);
                }
            }
        }

        public static void KillV2()
        {
            foreach (string name in new[] { "KameraJernihHD", "KJSession", "KJHost" })
            {
                try
                {
                    foreach (Process p in Process.GetProcessesByName(name))
                    {
                        try { p.Kill(); p.WaitForExit(2000); } catch { }
                    }
                }
                catch { }
            }
        }

        public static int RunRegister(string args)
        {
            string exe = Path.Combine(InstallDir, "KJRegister.exe");
            if (!File.Exists(exe)) return 2;
            using (Process p = Process.Start(new ProcessStartInfo(exe, args) {
                UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = InstallDir
            }))
            {
                if (!p.WaitForExit(15000)) { try { p.Kill(); } catch { } return 3; }
                return p.ExitCode;
            }
        }

        public static void CreateShortcut(string lnkPath, string target, string args, string workingDir, string description)
        {
            Type shellType = Type.GetTypeFromProgID("WScript.Shell");
            object shell = Activator.CreateInstance(shellType);
            object shortcut = shellType.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { lnkPath });
            Type scType = shortcut.GetType();
            scType.InvokeMember("TargetPath", BindingFlags.SetProperty, null, shortcut, new object[] { target });
            scType.InvokeMember("Arguments", BindingFlags.SetProperty, null, shortcut, new object[] { args });
            scType.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, shortcut, new object[] { workingDir });
            scType.InvokeMember("Description", BindingFlags.SetProperty, null, shortcut, new object[] { description });
            scType.InvokeMember("Save", BindingFlags.InvokeMethod, null, shortcut, null);
        }

        public static void Install(Action<string> log, bool launch)
        {
            log("Install ke: " + InstallDir);
            KillV2();
            Directory.CreateDirectory(InstallDir);
            foreach (string file in Files)
            {
                ExtractResource(file, Path.Combine(InstallDir, file));
                log("Disalin: " + file);
            }
            string self = Application.ExecutablePath;
            if (!string.Equals(self, SetupCopyPath, StringComparison.OrdinalIgnoreCase))
            {
                try { File.Copy(self, SetupCopyPath, true); log("Installer disalin untuk uninstall."); }
                catch (Exception ex) { log("Catatan: gagal menyalin installer: " + ex.Message); }
            }
            int rc = RunRegister("install");
            log("KJRegister install -> exit " + rc);
            if (rc != 0) throw new Exception("Registrasi komponen gagal (kode " + rc + ").");
            Directory.CreateDirectory(StartMenuDir);
            CreateShortcut(StartMenuLink, PanelPath, "", InstallDir, "Kamera Jernih HD");
            log("Shortcut Start Menu dibuat.");
            using (RegistryKey k = Registry.LocalMachine.CreateSubKey(UninstallKey))
            {
                k.SetValue("DisplayName", "Kamera Jernih HD");
                k.SetValue("DisplayVersion", "2.0.0");
                k.SetValue("Publisher", "Kamera Jernih");
                k.SetValue("InstallLocation", InstallDir);
                k.SetValue("DisplayIcon", PanelPath);
                k.SetValue("UninstallString", "\"" + SetupCopyPath + "\" /uninstall");
                k.SetValue("NoModify", 1, RegistryValueKind.DWord);
                k.SetValue("NoRepair", 1, RegistryValueKind.DWord);
            }
            log("Entri Uninstall dibuat.");
            if (launch)
            {
                try
                {
                    Process.Start(new ProcessStartInfo(PanelPath) { UseShellExecute = true, WorkingDirectory = InstallDir });
                    log("KameraJernihHD dijalankan.");
                }
                catch (Exception ex) { log("Catatan: gagal menjalankan panel: " + ex.Message); }
            }
        }

        public static void Uninstall()
        {
            string self = Application.ExecutablePath;
            if (string.Equals(self, SetupCopyPath, StringComparison.OrdinalIgnoreCase))
            {
                string temp = Path.Combine(Path.GetTempPath(), "KameraJernihHD-Uninstall.exe");
                try { File.Copy(self, temp, true); } catch { }
                Process.Start(new ProcessStartInfo(temp, "/uninstall-run") { UseShellExecute = true });
                return;
            }
            UninstallCore();
        }

        public static void UninstallCore()
        {
            KillV2();
            try { RunRegister("remove"); } catch { }
            try { if (Directory.Exists(StartMenuDir)) Directory.Delete(StartMenuDir, true); } catch { }
            try { Registry.LocalMachine.DeleteSubKeyTree(UninstallKey, false); } catch { }
            for (int i = 0; i < 10; i++)
            {
                try { if (Directory.Exists(InstallDir)) Directory.Delete(InstallDir, true); break; }
                catch { Thread.Sleep(300); }
            }
        }
    }

    public sealed class SetupForm : Form
    {
        readonly Label status = new Label();
        readonly Button install = new Button();
        readonly Button uninstall = new Button();
        readonly Button close = new Button();

        public SetupForm()
        {
            Text = "Kamera Jernih HD";
            Font = new Font("Segoe UI", 10);
            BackColor = Color.FromArgb(244, 248, 251);
            ForeColor = Color.FromArgb(23, 46, 67);
            ClientSize = new Size(460, 250);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            Controls.Add(new Label { Text = "Kamera Jernih HD", Font = new Font("Segoe UI", 18, FontStyle.Bold), Bounds = new Rectangle(22, 16, 420, 40) });
            Controls.Add(new Label { Text = "Kamera virtual 720p 30 fps untuk Windows 11.", Bounds = new Rectangle(26, 62, 410, 26) });
            status.Bounds = new Rectangle(26, 96, 410, 44);
            status.Text = Installer.IsInstalled() ? "Sudah terpasang." : "Belum terpasang.";
            Controls.Add(status);
            install.Text = "Pasang";
            install.Bounds = new Rectangle(26, 160, 130, 40);
            install.FlatStyle = FlatStyle.Flat;
            install.BackColor = Color.Teal;
            install.ForeColor = Color.White;
            uninstall.Text = "Uninstall";
            uninstall.Bounds = new Rectangle(166, 160, 130, 40);
            uninstall.FlatStyle = FlatStyle.Flat;
            uninstall.BackColor = Color.White;
            close.Text = "Tutup";
            close.Bounds = new Rectangle(306, 160, 128, 40);
            close.FlatStyle = FlatStyle.Flat;
            close.BackColor = Color.White;
            install.Click += delegate { Run(true); };
            uninstall.Click += delegate { Run(false); };
            close.Click += delegate { Close(); };
            Controls.Add(install);
            Controls.Add(uninstall);
            Controls.Add(close);
        }

        void Run(bool doInstall)
        {
            install.Enabled = uninstall.Enabled = false;
            status.Text = doInstall ? "Memasang..." : "Menguninstall...";
            Application.DoEvents();
            try
            {
                if (doInstall)
                {
                    Installer.Install(delegate(string s) { status.Text = s; Application.DoEvents(); }, true);
                }
                else
                {
                    DialogResult r = MessageBox.Show("Uninstall Kamera Jernih HD?\n\nKomponen V2 dilepas. V1 tetap terpasang.", "Kamera Jernih HD", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                    if (r != DialogResult.Yes) { status.Text = "Dibatalkan."; return; }
                    Installer.Uninstall();
                    status.Text = "Uninstall selesai.";
                }
            }
            catch (Exception ex) { status.Text = "Gagal: " + ex.Message; }
            finally { install.Enabled = uninstall.Enabled = true; }
        }
    }
}
