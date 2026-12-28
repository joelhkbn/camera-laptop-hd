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
        private ToolStripMenuItem _header, _measure, _apply;
        private Dictionary<string, ToolStripMenuItem> _profileItems = new Dictionary<string, ToolStripMenuItem>();

        internal delegate int CameraCommand(string args, out string output);
        private readonly CameraCommand _run;
        private readonly Action<string> _save;

        public TrayContext() : this(LoadProfile(), SaveProfile, null) { }

        internal TrayContext(string initial, Action<string> save, CameraCommand run)
        {
            _save = save;
            _run = run ?? RunProcess;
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

            _profile = ProfileMode.Install(initial);

            _menu = new ContextMenuStrip();
            _header = new ToolStripMenuItem("Kamera Jernih");
            _header.Enabled = false;
            _menu.Items.Add(_header);
            _menu.Items.Add(new ToolStripSeparator());

            ToolStripMenuItem profilesMenu = new ToolStripMenuItem("Profil kamera");
            for (int i = 0; i < ProfileMode.Names.Length; i++)
            {
                string name = ProfileMode.Names[i];
                ToolStripMenuItem item = new ToolStripMenuItem(ProfileMode.Labels[i]);
                item.Click += delegate { SetProfile(name); };
                _profileItems[name] = item;
                profilesMenu.DropDownItems.Add(item);
            }
            _menu.Items.Add(profilesMenu);

            _measure = new ToolStripMenuItem("Ukur ulang");
            _measure.Click += delegate { SetProfile("auto"); };
            _menu.Items.Add(_measure);
            _apply = new ToolStripMenuItem("Terapkan sekarang");
            _apply.Click += delegate { SetProfile(_profile); };
            _menu.Items.Add(_apply);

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
            _icon.Visible = run == null;
            _icon.DoubleClick += delegate { if (!_profile.StartsWith("auto")) SetProfile(_profile); };

            UpdateChecks();

            _timer = new System.Windows.Forms.Timer();
            _timer.Interval = 10000;
            _timer.Tick += delegate { RunCamctl(ProfileMode.Background(_profile, false), null); };
            _timer.Enabled = !_profile.StartsWith("auto");

            RunCamctl(ProfileMode.Background(_profile, true), null);
            if (_profile == "auto") ShowBalloon("Otomatis", "Klik kanan ikon tray lalu pilih Ukur ulang.");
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
            return "auto";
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
            bool auto = _profile.StartsWith("auto");
            foreach (KeyValuePair<string, ToolStripMenuItem> kv in _profileItems)
                kv.Value.Checked = kv.Key == (auto ? "auto" : _profile);
            if (_timer != null) _timer.Enabled = !auto;
            _measure.Visible = auto;
            _apply.Visible = !auto;
            _header.Text = auto ? "Otomatis - " + (_profile == "auto" ? "belum diukur" : "terakhir " + _profile.Substring(5))
                                : "Kamera Jernih - " + _profile;
        }

        private void SetProfile(string p)
        {
            RunCamctl(p == "auto" ? "auto" : "apply " + p, p);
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

        private int RunProcess(string args, out string output)
        {
            return ProfileMode.Run(_camctl, args, out output);
        }

        private string _lastError;

        private void RunCamctl(string args, string request)
        {
            if (args == null) return;
            if (_busy)
            {
                if (request != null) ShowBalloon("Kamera Jernih", "Proses sebelumnya masih berjalan.");
                return;
            }
            _busy = true;
            ThreadPool.QueueUserWorkItem(delegate
            {
                string output;
                int code = _run(args, out output);
                try
                {
                    _invoker.BeginInvoke((Action)delegate
                    {
                        _busy = false;
                        string result = ProfileMode.Result(request, code, output);
                        if (code != 0 || (request != null && result == null))
                        {
                            string message = string.IsNullOrEmpty(output) || output.StartsWith("PARTIAL")
                                ? "Profil gagal diterapkan. Periksa kamera." : output;
                            if (request != null || _lastError != message) ShowBalloon("Kamera Jernih", message);
                            _lastError = message;
                            return;
                        }
                        _lastError = null;
                        if (request == null) return;
                        _profile = result;
                        _save(result);
                        UpdateChecks();
                        ShowBalloon("Profil diterapkan", _header.Text);
                    });
                }
                catch (InvalidOperationException) { } // Tray sudah ditutup.
            });
        }

        private void ExitApp() { ExitThread(); }

        protected override void ExitThreadCore()
        {
            try { _timer.Stop(); } catch { }
            try { _icon.Visible = false; _icon.Dispose(); } catch { }
            try { _invoker.Close(); _invoker.Dispose(); } catch { }
            base.ExitThreadCore();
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
