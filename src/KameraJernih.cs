using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace KameraJernih
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            bool created;
            using (Mutex mutex = new Mutex(true, "KameraJernihTray", out created))
            {
                if (!created) return;
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new TrayContext());
            }
        }
    }

    public class TrayContext : ApplicationContext
    {
        private NotifyIcon _icon;
        private ContextMenuStrip _menu;
        private System.Windows.Forms.Timer _timer;
        private Form _invoker;
        private string _profile;
        private bool _busy;
        private string _appDir;
        private string _camctl;
        private string _readme;
        private ToolStripMenuItem _header;
        private Dictionary<string, ToolStripMenuItem> _profileItems = new Dictionary<string, ToolStripMenuItem>();

        private static readonly string[] ProfileNames = { "natural", "balanced", "smooth", "clean", "maxclean", "default" };
        private static readonly string[] ProfileLabels = {
            "Natural 7.5 fps (default)",
            "Balanced 15 fps",
            "Smooth 30 fps",
            "Clean 3.6 fps",
            "Max Clean 1.6 fps",
            "Default pabrik kamera"
        };

        public TrayContext()
        {
            _appDir = Path.GetDirectoryName(Application.ExecutablePath);
            _camctl = Path.Combine(_appDir, "camctl.exe");
            _readme = Path.Combine(_appDir, "README.md");

            _invoker = new Form();
            _invoker.ShowInTaskbar = false;
            _invoker.FormBorderStyle = FormBorderStyle.None;
            _invoker.StartPosition = FormStartPosition.Manual;
            _invoker.Location = new Point(-32000, -32000);
            _invoker.Size = new Size(1, 1);
            _invoker.Show();

            _profile = LoadProfile();
            if (Array.IndexOf(ProfileNames, _profile) < 0) _profile = "natural";

            _menu = new ContextMenuStrip();
            _header = new ToolStripMenuItem("Kamera Jernih");
            _header.Enabled = false;
            _menu.Items.Add(_header);
            _menu.Items.Add(new ToolStripSeparator());

            ToolStripMenuItem profilesMenu = new ToolStripMenuItem("Profil kamera");
            for (int i = 0; i < ProfileNames.Length; i++)
            {
                string name = ProfileNames[i];
                ToolStripMenuItem item = new ToolStripMenuItem(ProfileLabels[i]);
                item.Click += delegate { SetProfile(name); };
                _profileItems[name] = item;
                profilesMenu.DropDownItems.Add(item);
            }
            _menu.Items.Add(profilesMenu);

            ToolStripMenuItem applyItem = new ToolStripMenuItem("Terapkan sekarang");
            applyItem.Click += delegate { RunCamctl("apply " + _profile, true); };
            _menu.Items.Add(applyItem);

            ToolStripMenuItem resetItem = new ToolStripMenuItem("Reset ke default kamera");
            resetItem.Click += delegate { SetProfile("default"); };
            _menu.Items.Add(resetItem);

            _menu.Items.Add(new ToolStripSeparator());

            ToolStripMenuItem readmeItem = new ToolStripMenuItem("Buka README");
            readmeItem.Click += delegate
            {
                try { if (File.Exists(_readme)) Process.Start(_readme); } catch { }
            };
            _menu.Items.Add(readmeItem);

            ToolStripMenuItem exitItem = new ToolStripMenuItem("Keluar");
            exitItem.Click += delegate { ExitApp(); };
            _menu.Items.Add(exitItem);

            _icon = new NotifyIcon();
            _icon.Icon = CreateCameraIcon();
            _icon.Text = "Kamera Jernih";
            _icon.ContextMenuStrip = _menu;
            _icon.Visible = true;
            _icon.DoubleClick += delegate { RunCamctl("apply " + _profile, true); };

            UpdateChecks();

            _timer = new System.Windows.Forms.Timer();
            _timer.Interval = 10000;
            _timer.Tick += delegate { RunCamctl("ensure " + _profile, false); };
            _timer.Start();

            RunCamctl("apply " + _profile, false);
            ShowBalloon("Kamera Jernih aktif", "Profil: " + _profile + ". Klik kanan ikon tray untuk ganti profil.");
        }

        private static string LoadProfile()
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
            try
            {
                string file = Path.Combine(Path.GetDirectoryName(Application.ExecutablePath), "profile.txt");
                if (File.Exists(file))
                {
                    string p = File.ReadAllText(file).Trim();
                    if (p.Length > 0) return p;
                }
            }
            catch { }
            return "natural";
        }

        private static void SaveProfile(string p)
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.CreateSubKey(@"Software\KameraJernih"))
                {
                    k.SetValue("Profile", p);
                }
            }
            catch { }
            try
            {
                string file = Path.Combine(Path.GetDirectoryName(Application.ExecutablePath), "profile.txt");
                File.WriteAllText(file, p);
            }
            catch { }
        }

        private void UpdateChecks()
        {
            foreach (KeyValuePair<string, ToolStripMenuItem> kv in _profileItems)
                kv.Value.Checked = string.Equals(kv.Key, _profile, StringComparison.OrdinalIgnoreCase);
            _header.Text = "Kamera Jernih - " + _profile;
        }

        private void SetProfile(string p)
        {
            _profile = p;
            SaveProfile(p);
            UpdateChecks();
            RunCamctl("apply " + p, true);
        }

        private void ShowBalloon(string title, string text)
        {
            try
            {
                _invoker.BeginInvoke((Action)delegate
                {
                    try { _icon.ShowBalloonTip(3000, title, text, ToolTipIcon.Info); } catch { }
                });
            }
            catch { }
        }

        private void RunCamctl(string args, bool showBalloon)
        {
            if (_busy) return;
            if (!File.Exists(_camctl))
            {
                if (showBalloon) ShowBalloon("Kamera Jernih", "camctl.exe tidak ditemukan di " + _appDir);
                return;
            }
            _busy = true;
            ThreadPool.QueueUserWorkItem(delegate
            {
                int code = -1;
                string err = "";
                try
                {
                    ProcessStartInfo psi = new ProcessStartInfo(_camctl, args);
                    psi.CreateNoWindow = true;
                    psi.UseShellExecute = false;
                    psi.RedirectStandardOutput = true;
                    psi.RedirectStandardError = true;
                    psi.WorkingDirectory = _appDir;
                    using (Process p = Process.Start(psi))
                    {
                        string output = p.StandardOutput.ReadToEnd();
                        err = p.StandardError.ReadToEnd();
                        if (!p.WaitForExit(15000))
                        {
                            try { p.Kill(); } catch { }
                            code = -1;
                        }
                        else code = p.ExitCode;
                    }
                }
                catch (Exception ex) { err = ex.Message; }
                finally { _busy = false; }
                if (showBalloon)
                {
                    if (code == 0) ShowBalloon("Kamera Jernih", "Profil diterapkan: " + _profile);
                    else ShowBalloon("Kamera Jernih", "Gagal menerapkan profil. Kamera tidak ditemukan atau sedang dipakai.");
                }
            });
        }

        private void ExitApp()
        {
            try { _timer.Stop(); } catch { }
            try { _icon.Visible = false; _icon.Dispose(); } catch { }
            try { _invoker.Close(); _invoker.Dispose(); } catch { }
            ExitThread();
        }

        private static Icon CreateCameraIcon()
        {
            Bitmap bmp = new Bitmap(32, 32);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);
                using (GraphicsPath body = RoundedRect(new Rectangle(3, 9, 26, 17), 4))
                using (SolidBrush bodyBrush = new SolidBrush(Color.FromArgb(38, 52, 74)))
                    g.FillPath(bodyBrush, body);
                using (SolidBrush bump = new SolidBrush(Color.FromArgb(38, 52, 74)))
                    g.FillRectangle(bump, 11, 6, 10, 5);
                using (SolidBrush lensOuter = new SolidBrush(Color.FromArgb(37, 99, 235)))
                    g.FillEllipse(lensOuter, 10, 12, 12, 12);
                using (SolidBrush lensInner = new SolidBrush(Color.FromArgb(147, 197, 253)))
                    g.FillEllipse(lensInner, 13, 15, 6, 6);
                using (SolidBrush dot = new SolidBrush(Color.FromArgb(248, 113, 113)))
                    g.FillEllipse(dot, 24, 11, 3, 3);
            }
            IntPtr h = bmp.GetHicon();
            return Icon.FromHandle(h);
        }

        private static GraphicsPath RoundedRect(Rectangle bounds, int radius)
        {
            int d = radius * 2;
            GraphicsPath path = new GraphicsPath();
            path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
            path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
            path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
            path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }
}
