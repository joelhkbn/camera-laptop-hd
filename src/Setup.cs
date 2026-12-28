using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace KameraJernihSetup
{
    static class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            bool uninstallRun = false;
            bool uninstall = false;
            bool installSilent = false;
            bool uninstallSilent = false;
            string installProfile = "natural";
            string logPath = null;
            if (args != null)
            {
                for (int i = 0; i < args.Length; i++)
                {
                    string a = args[i];
                    if (string.Equals(a, "/uninstall-run", StringComparison.OrdinalIgnoreCase)) uninstallRun = true;
                    if (string.Equals(a, "/uninstall", StringComparison.OrdinalIgnoreCase)) uninstall = true;
                    if (string.Equals(a, "/uninstall-silent", StringComparison.OrdinalIgnoreCase)) uninstallSilent = true;
                    if (string.Equals(a, "/install", StringComparison.OrdinalIgnoreCase))
                    {
                        installSilent = true;
                        if (i + 1 < args.Length && !args[i + 1].StartsWith("/")) installProfile = args[i + 1];
                        if (i + 2 < args.Length && !args[i + 2].StartsWith("/")) logPath = args[i + 2];
                    }
                }
            }
            if (uninstallRun)
            {
                Installer.UninstallCore(true);
                return;
            }
            if (uninstallSilent)
            {
                Installer.UninstallCore(false);
                return;
            }
            if (installSilent)
            {
                string lp = logPath != null ? logPath : Path.Combine(Path.GetTempPath(), "KameraJernih-Install.log");
                Action<string> log = delegate(string s)
                {
                    try { File.AppendAllText(lp, "[" + DateTime.Now.ToString("HH:mm:ss") + "] " + s + "\r\n"); } catch { }
                };
                try { Installer.Install(installProfile, log); }
                catch (Exception ex) { log("ERROR: " + ex.Message); Environment.ExitCode = 1; }
                return;
            }
            if (uninstall)
            {
                DialogResult r = MessageBox.Show("Uninstall Kamera Jernih?\n\nSetelan kamera akan dikembalikan ke default pabrik.", "Kamera Jernih", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (r != DialogResult.Yes) return;
                Installer.UninstallFromCurrentLocation();
                return;
            }
            Application.Run(new SetupForm());
        }
    }

    public static class Installer
    {
        public static readonly string InstallDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "KameraJernih");
        public static readonly string CamctlPath = Path.Combine(InstallDir, "camctl.exe");
        public static readonly string TrayPath = Path.Combine(InstallDir, "KameraJernih.exe");
        public static readonly string ReadmePath = Path.Combine(InstallDir, "README.md");
        public static readonly string SetupCopyPath = Path.Combine(InstallDir, "KameraJernih-Setup.exe");
        public static readonly string ProfileFilePath = Path.Combine(InstallDir, "profile.txt");
        public static readonly string CameraBaseKey = @"SYSTEM\CurrentControlSet\Enum\USB\VID_0C45&PID_6366&MI_00";

        public static bool IsInstalled()
        {
            return File.Exists(TrayPath) && File.Exists(CamctlPath);
        }

        public static bool CameraPresent()
        {
            try
            {
                using (RegistryKey k = Registry.LocalMachine.OpenSubKey(CameraBaseKey))
                {
                    if (k == null) return false;
                    foreach (string sub in k.GetSubKeyNames())
                    {
                        using (RegistryKey dk = Registry.LocalMachine.OpenSubKey(CameraBaseKey + "\\" + sub + "\\Device Parameters"))
                        {
                            if (dk != null) return true;
                        }
                    }
                }
            }
            catch { }
            return false;
        }

        public static bool SetCacheUVCControl(bool enable)
        {
            try
            {
                using (RegistryKey k = Registry.LocalMachine.OpenSubKey(CameraBaseKey))
                {
                    if (k == null) return false;
                    foreach (string sub in k.GetSubKeyNames())
                    {
                        using (RegistryKey dk = Registry.LocalMachine.OpenSubKey(CameraBaseKey + "\\" + sub + "\\Device Parameters", true))
                        {
                            if (dk == null) continue;
                            if (enable) dk.SetValue("CacheUVCControl", 1, RegistryValueKind.DWord);
                            else { try { dk.DeleteValue("CacheUVCControl", false); } catch { } }
                            return true;
                        }
                    }
                }
            }
            catch { }
            return false;
        }

        public static string GetProfile()
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(@"Software\KameraJernih"))
                {
                    if (k != null)
                    {
                        object v = k.GetValue("Profile");
                        if (v is string) return (string)v;
                    }
                }
            }
            catch { }
            try { if (File.Exists(ProfileFilePath)) return File.ReadAllText(ProfileFilePath).Trim(); } catch { }
            return "natural";
        }

        public static void SaveProfile(string profile)
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.CreateSubKey(@"Software\KameraJernih"))
                {
                    k.SetValue("Profile", profile);
                }
            }
            catch { }
            try { File.WriteAllText(ProfileFilePath, profile); } catch { }
        }

        public static void KillTray()
        {
            try
            {
                foreach (Process p in Process.GetProcessesByName("KameraJernih"))
                {
                    try { p.Kill(); p.WaitForExit(2000); } catch { }
                }
            }
            catch { }
        }

        public static int RunProcess(string exe, string args, out string output)
        {
            output = "";
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo(exe, args);
                psi.CreateNoWindow = true;
                psi.UseShellExecute = false;
                psi.RedirectStandardOutput = true;
                psi.RedirectStandardError = true;
                psi.WorkingDirectory = Path.GetDirectoryName(exe);
                using (Process p = Process.Start(psi))
                {
                    string o = p.StandardOutput.ReadToEnd();
                    string e = p.StandardError.ReadToEnd();
                    if (!p.WaitForExit(15000))
                    {
                        try { p.Kill(); } catch { }
                        output = o + e + " (timeout)";
                        return -1;
                    }
                    output = (o + e).Trim();
                    return p.ExitCode;
                }
            }
            catch (Exception ex)
            {
                output = ex.Message;
                return -1;
            }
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

        public static void Install(string profile, Action<string> log)
        {
            log("Install ke: " + InstallDir);
            KillTray();
            Directory.CreateDirectory(InstallDir);
            ExtractResource("camctl.exe", CamctlPath);
            ExtractResource("KameraJernih.exe", TrayPath);
            ExtractResource("README.md", ReadmePath);
            log("File aplikasi disalin.");

            string self = Application.ExecutablePath;
            if (!string.Equals(self, SetupCopyPath, StringComparison.OrdinalIgnoreCase))
            {
                try { File.Copy(self, SetupCopyPath, true); log("Installer disalin untuk uninstall."); }
                catch (Exception ex) { log("Catatan: gagal menyalin installer: " + ex.Message); }
            }

            if (CameraPresent())
            {
                bool ok = SetCacheUVCControl(true);
                log(ok ? "CacheUVCControl=1 diset di registry kamera." : "Gagal set CacheUVCControl.");
            }
            else
            {
                log("Kamera VID_0C45&PID_6366 belum terdeteksi. Jalankan installer lagi setelah kamera muncul.");
            }

            SaveProfile(profile);
            log("Profil default: " + profile);

            string output;
            int code = RunProcess(CamctlPath, "apply " + profile, out output);
            log("camctl apply " + profile + " -> exit " + code + (output.Length > 0 ? " | " + output : ""));

            try
            {
                string startup = Environment.GetFolderPath(Environment.SpecialFolder.Startup);
                CreateShortcut(Path.Combine(startup, "KameraJernih.lnk"), TrayPath, "", InstallDir, "Kamera Jernih auto-apply");
                log("Startup shortcut dibuat.");
            }
            catch (Exception ex) { log("Gagal buat Startup shortcut: " + ex.Message); }

            try
            {
                string programs = Environment.GetFolderPath(Environment.SpecialFolder.CommonStartMenu) + "\\Programs";
                string folder = Path.Combine(programs, "Kamera Jernih");
                Directory.CreateDirectory(folder);
                CreateShortcut(Path.Combine(folder, "Kamera Jernih.lnk"), TrayPath, "", InstallDir, "Kamera Jernih");
                CreateShortcut(Path.Combine(folder, "README.lnk"), ReadmePath, "", InstallDir, "README Kamera Jernih");
                CreateShortcut(Path.Combine(folder, "Uninstall Kamera Jernih.lnk"), SetupCopyPath, "/uninstall", InstallDir, "Uninstall Kamera Jernih");
                log("Start Menu shortcut dibuat.");
            }
            catch (Exception ex) { log("Gagal buat Start Menu shortcut: " + ex.Message); }

            try
            {
                using (RegistryKey k = Registry.LocalMachine.CreateSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\KameraJernih"))
                {
                    k.SetValue("DisplayName", "Kamera Jernih");
                    k.SetValue("DisplayVersion", "1.0.0");
                    k.SetValue("Publisher", "Kamera Jernih");
                    k.SetValue("InstallLocation", InstallDir);
                    k.SetValue("DisplayIcon", TrayPath);
                    k.SetValue("UninstallString", "\"" + SetupCopyPath + "\" /uninstall");
                    k.SetValue("NoModify", 1, RegistryValueKind.DWord);
                    k.SetValue("NoRepair", 1, RegistryValueKind.DWord);
                }
                log("Entri Uninstall dibuat.");
            }
            catch (Exception ex) { log("Gagal buat entri Uninstall: " + ex.Message); }

            try
            {
                ProcessStartInfo psi = new ProcessStartInfo(TrayPath);
                psi.WorkingDirectory = InstallDir;
                psi.UseShellExecute = false;
                Process.Start(psi);
                log("Tray app dijalankan.");
            }
            catch (Exception ex) { log("Gagal menjalankan tray app: " + ex.Message); }

            log("SELESAI. Kamera Jernih terpasang.");
        }

        public static bool UninstallFromCurrentLocation()
        {
            string self = Application.ExecutablePath;
            if (self.StartsWith(InstallDir, StringComparison.OrdinalIgnoreCase))
            {
                try
                {
                    string temp = Path.Combine(Path.GetTempPath(), "KameraJernih-Uninstall.exe");
                    File.Copy(self, temp, true);
                    ProcessStartInfo psi = new ProcessStartInfo(temp, "/uninstall-run");
                    psi.UseShellExecute = false;
                    Process.Start(psi);
                    return true;
                }
                catch { }
            }
            UninstallCore(false);
            MessageBox.Show("Kamera Jernih berhasil di-uninstall.", "Kamera Jernih", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return false;
        }

        public static void UninstallCore(bool fromTemp)
        {
            KillTray();
            try
            {
                if (File.Exists(CamctlPath))
                {
                    string output;
                    RunProcess(CamctlPath, "reset", out output);
                }
            }
            catch { }
            SetCacheUVCControl(false);
            try
            {
                string startup = Environment.GetFolderPath(Environment.SpecialFolder.Startup);
                string lnk = Path.Combine(startup, "KameraJernih.lnk");
                if (File.Exists(lnk)) File.Delete(lnk);
            }
            catch { }
            try
            {
                string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonStartMenu), "Programs\\Kamera Jernih");
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
            catch { }
            try { Registry.LocalMachine.DeleteSubKeyTree(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\KameraJernih", false); } catch { }
            try { Registry.CurrentUser.DeleteSubKeyTree(@"Software\KameraJernih", false); } catch { }
            try
            {
                if (Directory.Exists(InstallDir))
                {
                    foreach (string f in Directory.GetFiles(InstallDir))
                    {
                        try { File.Delete(f); } catch { }
                    }
                    try { Directory.Delete(InstallDir, true); } catch { }
                }
            }
            catch { }
            if (fromTemp)
            {
                try
                {
                    string self = Application.ExecutablePath;
                    ProcessStartInfo psi = new ProcessStartInfo("cmd.exe", "/c timeout /t 2 >nul & del \"" + self + "\"");
                    psi.CreateNoWindow = true;
                    psi.UseShellExecute = false;
                    Process.Start(psi);
                }
                catch { }
            }
        }
    }

    public class SetupForm : Form
    {
        private Label _statusLabel;
        private Label _cameraLabel;
        private ComboBox _profileCombo;
        private Button _installButton;
        private Button _uninstallButton;
        private Button _closeButton;
        private TextBox _logBox;

        private static readonly string[] ProfileNames = { "natural", "balanced", "smooth", "clean", "maxclean", "default" };
        private static readonly string[] ProfileLabels = {
            "Natural 7.5 fps (default)",
            "Balanced 15 fps",
            "Smooth 30 fps",
            "Clean 3.6 fps",
            "Max Clean 1.6 fps",
            "Default pabrik kamera"
        };

        public SetupForm()
        {
            Text = "Kamera Jernih Setup";
            ClientSize = new Size(520, 420);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Segoe UI", 9F);

            Label title = new Label();
            title.Text = "Kamera Jernih - Perbaikan Kamera Laptop";
            title.Font = new Font("Segoe UI", 13F, FontStyle.Bold);
            title.Location = new Point(16, 12);
            title.Size = new Size(480, 28);
            Controls.Add(title);

            Label sub = new Label();
            sub.Text = "USB Camera VID_0C45&PID_6366 - UVC tuning + auto-apply (tanpa OBS)";
            sub.ForeColor = Color.DimGray;
            sub.Location = new Point(16, 42);
            sub.Size = new Size(480, 18);
            Controls.Add(sub);

            _statusLabel = new Label();
            _statusLabel.Location = new Point(16, 70);
            _statusLabel.Size = new Size(480, 20);
            Controls.Add(_statusLabel);

            _cameraLabel = new Label();
            _cameraLabel.Location = new Point(16, 92);
            _cameraLabel.Size = new Size(480, 20);
            Controls.Add(_cameraLabel);

            Label pl = new Label();
            pl.Text = "Profil default:";
            pl.Location = new Point(16, 124);
            pl.Size = new Size(90, 20);
            Controls.Add(pl);

            _profileCombo = new ComboBox();
            _profileCombo.DropDownStyle = ComboBoxStyle.DropDownList;
            _profileCombo.Location = new Point(110, 120);
            _profileCombo.Size = new Size(240, 24);
            for (int i = 0; i < ProfileLabels.Length; i++) _profileCombo.Items.Add(ProfileLabels[i]);
            Controls.Add(_profileCombo);

            _installButton = new Button();
            _installButton.Text = "Install / Perbaiki";
            _installButton.Location = new Point(16, 158);
            _installButton.Size = new Size(150, 32);
            _installButton.Click += delegate { DoInstall(); };
            Controls.Add(_installButton);

            _uninstallButton = new Button();
            _uninstallButton.Text = "Uninstall";
            _uninstallButton.Location = new Point(176, 158);
            _uninstallButton.Size = new Size(110, 32);
            _uninstallButton.Click += delegate { DoUninstall(); };
            Controls.Add(_uninstallButton);

            _closeButton = new Button();
            _closeButton.Text = "Tutup";
            _closeButton.Location = new Point(296, 158);
            _closeButton.Size = new Size(90, 32);
            _closeButton.Click += delegate { Close(); };
            Controls.Add(_closeButton);

            _logBox = new TextBox();
            _logBox.Multiline = true;
            _logBox.ReadOnly = true;
            _logBox.ScrollBars = ScrollBars.Vertical;
            _logBox.Location = new Point(16, 202);
            _logBox.Size = new Size(488, 202);
            _logBox.Font = new Font("Consolas", 8.5F);
            Controls.Add(_logBox);

            Load += delegate { RefreshStatus(); };
        }

        private void RefreshStatus()
        {
            bool installed = Installer.IsInstalled();
            bool camera = Installer.CameraPresent();
            _statusLabel.Text = "Status: " + (installed ? "TERPASANG" : "BELUM TERPASANG");
            _statusLabel.ForeColor = installed ? Color.ForestGreen : Color.Firebrick;
            _cameraLabel.Text = "Kamera: " + (camera ? "terdeteksi (VID_0C45&PID_6366)" : "belum terdeteksi");
            _cameraLabel.ForeColor = camera ? Color.ForestGreen : Color.DarkOrange;
            string p = Installer.GetProfile();
            int idx = Array.IndexOf(ProfileNames, p);
            _profileCombo.SelectedIndex = idx >= 0 ? idx : 0;
        }

        private void Log(string msg)
        {
            _logBox.AppendText("[" + DateTime.Now.ToString("HH:mm:ss") + "] " + msg + "\r\n");
            Application.DoEvents();
        }

        private void DoInstall()
        {
            int idx = _profileCombo.SelectedIndex;
            if (idx < 0) idx = 0;
            string profile = ProfileNames[idx];
            _installButton.Enabled = false;
            _uninstallButton.Enabled = false;
            _closeButton.Enabled = false;
            try
            {
                Installer.Install(profile, Log);
            }
            catch (Exception ex)
            {
                Log("ERROR: " + ex.Message);
            }
            _installButton.Enabled = true;
            _uninstallButton.Enabled = true;
            _closeButton.Enabled = true;
            RefreshStatus();
        }

        private void DoUninstall()
        {
            DialogResult r = MessageBox.Show("Uninstall Kamera Jernih?\n\nSetelan kamera akan dikembalikan ke default pabrik.", "Kamera Jernih", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (r != DialogResult.Yes) return;
            _installButton.Enabled = false;
            _uninstallButton.Enabled = false;
            _closeButton.Enabled = false;
            try
            {
                bool temp = Installer.UninstallFromCurrentLocation();
                if (temp)
                {
                    Close();
                    return;
                }
            }
            catch (Exception ex)
            {
                Log("ERROR: " + ex.Message);
            }
            _installButton.Enabled = true;
            _uninstallButton.Enabled = true;
            _closeButton.Enabled = true;
            RefreshStatus();
        }
    }
}
