using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Threading;

namespace CamCtl
{
    [ComImport, Guid("29840822-5B84-11D0-BD3B-00A0C911CE86"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface ICreateDevEnum
    {
        [PreserveSig] int CreateClassEnumerator([In] ref Guid clsidDeviceClass, out IEnumMoniker ppEnumMoniker, int dwFlags);
    }

    [ComImport, Guid("55272A00-42CB-11CE-8135-00AA004BB851"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IPropertyBag
    {
        [PreserveSig] int Read([MarshalAs(UnmanagedType.LPWStr)] string pszPropName, [In, Out, MarshalAs(UnmanagedType.Struct)] ref object pVar, IntPtr pErrorLog);
        [PreserveSig] int Write([MarshalAs(UnmanagedType.LPWStr)] string pszPropName, [In, MarshalAs(UnmanagedType.Struct)] ref object pVar);
    }

    [ComImport, Guid("56a86895-0ad4-11ce-b03a-0020af0ba770"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IBaseFilter
    {
        [PreserveSig] int GetClassID(out Guid pClassID);
        [PreserveSig] int Stop();
        [PreserveSig] int Pause();
        [PreserveSig] int Run(long tStart);
        [PreserveSig] int GetState(int dwMilliSecsTimeout, out int filtState);
        [PreserveSig] int SetSyncSource(IntPtr pClock);
        [PreserveSig] int GetSyncSource(out IntPtr pClock);
        [PreserveSig] int EnumPins(out IEnumPins ppEnum);
        [PreserveSig] int FindPin([MarshalAs(UnmanagedType.LPWStr)] string Id, out IPin ppPin);
        [PreserveSig] int QueryFilterInfo(IntPtr pInfo);
        [PreserveSig] int JoinFilterGraph(IntPtr pGraph, [MarshalAs(UnmanagedType.LPWStr)] string pName);
        [PreserveSig] int QueryVendorInfo(out IntPtr pVendorInfo);
    }

    [ComImport, Guid("56a86892-0ad4-11ce-b03a-0020af0ba770"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IEnumPins
    {
        [PreserveSig] int Next(int cPins, [Out, MarshalAs(UnmanagedType.LPArray, SizeParamIndex = 0)] IPin[] ppPins, out int pcFetched);
        [PreserveSig] int Skip(int cPins);
        [PreserveSig] int Reset();
        [PreserveSig] int Clone(out IEnumPins ppEnum);
    }

    [ComImport, Guid("56a86891-0ad4-11ce-b03a-0020af0ba770"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IPin
    {
        [PreserveSig] int Connect(IPin pReceivePin, IntPtr pmt);
        [PreserveSig] int ReceiveConnection(IPin pConnector, IntPtr pmt);
        [PreserveSig] int Disconnect();
        [PreserveSig] int ConnectedTo(out IPin ppPin);
        [PreserveSig] int ConnectionMediaType(IntPtr pmt);
        [PreserveSig] int QueryPinInfo(IntPtr pInfo);
        [PreserveSig] int QueryDirection(out int pPinDir);
        [PreserveSig] int QueryId(out IntPtr Id);
        [PreserveSig] int QueryAccept(IntPtr pmt);
        [PreserveSig] int EnumMediaTypes(out IntPtr ppEnum);
        [PreserveSig] int QueryInternalConnections(IntPtr apPin, ref int nPin);
        [PreserveSig] int EndOfStream();
        [PreserveSig] int BeginFlush();
        [PreserveSig] int EndFlush();
        [PreserveSig] int NewSegment(long tStart, long tStop, double dRate);
    }

    [ComImport, Guid("56a868a9-0ad4-11ce-b03a-0020af0ba770"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IGraphBuilder
    {
        [PreserveSig] int AddFilter(IBaseFilter pFilter, [MarshalAs(UnmanagedType.LPWStr)] string pName);
        [PreserveSig] int RemoveFilter(IBaseFilter pFilter);
        [PreserveSig] int EnumFilters(out IntPtr ppEnum);
        [PreserveSig] int FindFilterByName([MarshalAs(UnmanagedType.LPWStr)] string pName, out IBaseFilter ppFilter);
        [PreserveSig] int ConnectDirect(IPin ppinOut, IPin ppinIn, IntPtr pmt);
        [PreserveSig] int Reconnect(IPin ppinOut);
        [PreserveSig] int Disconnect(IPin ppin);
        [PreserveSig] int SetDefaultSyncSource();
        [PreserveSig] int Connect(IPin ppinOut, IPin ppinIn);
        [PreserveSig] int Render(IPin ppinOut);
        [PreserveSig] int RenderFile([MarshalAs(UnmanagedType.LPWStr)] string lpcwstrFile);
        [PreserveSig] int AddSourceFilter([MarshalAs(UnmanagedType.LPWStr)] string lpcwstrFileName, [MarshalAs(UnmanagedType.LPWStr)] string lpcwstrFilterName, out IBaseFilter ppFilter);
        [PreserveSig] int SetLogFile(IntPtr hFile);
        [PreserveSig] int Abort();
        [PreserveSig] int ShouldOperationContinue();
    }

    [ComImport, Guid("56a868b1-0ad4-11ce-b03a-0020af0ba770"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IMediaControl
    {
        [PreserveSig] int GetTypeInfoCount(out int pctinfo);
        [PreserveSig] int GetTypeInfo(int iTInfo, int lcid, out IntPtr ppTInfo);
        [PreserveSig] int GetIDsOfNames(ref Guid riid, IntPtr rgszNames, int cNames, int lcid, IntPtr rgDispId);
        [PreserveSig] int Invoke(int dispIdMember, ref Guid riid, int lcid, int wFlags, IntPtr pDispParams, IntPtr pVarResult, IntPtr pExcepInfo, IntPtr puArgErr);
        [PreserveSig] int Run();
        [PreserveSig] int Pause();
        [PreserveSig] int Stop();
        [PreserveSig] int GetState(int msTimeout, out int pfs);
        [PreserveSig] int GetGraph(out IGraphBuilder pGraph);
        [PreserveSig] int SetCooperativeLevel(IntPtr hwnd, int dwFlags);
        [PreserveSig] int RenderFile([MarshalAs(UnmanagedType.LPWStr)] string strFilename);
        [PreserveSig] int AddSourceFilter([MarshalAs(UnmanagedType.LPWStr)] string strFilename, out object ppUnk);
        [PreserveSig] int get_FilterCollection(out object ppUnk);
        [PreserveSig] int get_RegFilterCollection(out object ppUnk);
        [PreserveSig] int StopWhenReady();
    }

    [ComImport, Guid("C6E13360-30AC-11d0-A18C-00A0C9118956"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IAMVideoProcAmp
    {
        [PreserveSig] int GetRange(int Property, out int pMin, out int pMax, out int pSteppingDelta, out int pDefault, out int pCapsFlags);
        [PreserveSig] int Set(int Property, int lValue, int Flags);
        [PreserveSig] int Get(int Property, out int lValue, out int Flags);
    }

    [ComImport, Guid("C6E13370-30AC-11d0-A18C-00A0C9118956"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IAMCameraControl
    {
        [PreserveSig] int GetRange(int Property, out int pMin, out int pMax, out int pSteppingDelta, out int pDefault, out int pCapsFlags);
        [PreserveSig] int Set(int Property, int lValue, int Flags);
        [PreserveSig] int Get(int Property, out int lValue, out int Flags);
    }

    public class Device
    {
        public string Name;
        public string DevicePath;
        internal IMoniker Moniker;
        public IBaseFilter Filter;
        public IAMVideoProcAmp ProcAmp;
        public IAMCameraControl CamCtrl;
    }

    public class Profile
    {
        public string Name;
        public string Description;
        public int Exposure;
        public int Gain;
        public int Brightness;
        public int Contrast;
        public int Gamma;
        public int Saturation;
        public int Hue;
        public int Sharpness;
        public int Backlight;
        public bool WhiteBalanceAuto;
        public int WhiteBalance;

        public Profile(string name, string desc, int exposure, int gain, int brightness, int contrast, int gamma, int saturation, int hue, int sharpness, int backlight, bool wbAuto, int wb)
        {
            Name = name; Description = desc; Exposure = exposure; Gain = gain; Brightness = brightness;
            Contrast = contrast; Gamma = gamma; Saturation = saturation; Hue = hue; Sharpness = sharpness;
            Backlight = backlight; WhiteBalanceAuto = wbAuto; WhiteBalance = wb;
        }
    }

    public static partial class Program
    {
        static readonly string[] ProcNames = { "Brightness", "Contrast", "Hue", "Saturation", "Sharpness", "Gamma", "ColorEnable", "WhiteBalance", "BacklightCompensation", "Gain" };
        static readonly string[] CamNames = { "Pan", "Tilt", "Roll", "Zoom", "Exposure", "Iris", "Focus" };

        // VideoProcAmp property indices
        const int P_BRIGHTNESS = 0, P_CONTRAST = 1, P_HUE = 2, P_SATURATION = 3, P_SHARPNESS = 4, P_GAMMA = 5, P_WHITEBALANCE = 7, P_BACKLIGHT = 8, P_GAIN = 9;
        // CameraControl property indices
        const int C_EXPOSURE = 4;

        static readonly Profile[] Profiles = new Profile[]
        {
            new Profile("natural",  "Natural 7.5 fps - warna paling natural, gerakan cukup", -3, 0, 48, 40, 120, 128, 0, 3, 1, true, 4600),
            new Profile("balanced", "Balanced 15 fps - lebih halus, sedikit lebih pucat", -4, 20, 32, 40, 150, 128, 0, 3, 1, true, 4600),
            new Profile("smooth",   "Smooth 30 fps - paling halus, warna paling pucat (butuh cahaya)", -5, 40, 32, 44, 180, 128, 0, 3, 1, true, 4600),
            new Profile("clean",    "Clean 3.6 fps - lebih terang & bersih, gerakan tersendat", -2, 0, 16, 36, 110, 128, 0, 3, 1, true, 4600),
            new Profile("maxclean", "Max Clean 1.6 fps - paling terang & bersih, hampir still", -1, 0, 0, 32, 100, 128, 0, 3, 1, true, 4600),
            new Profile("default",  "Driver default - setelan pabrik kamera", -6, 0, 0, 32, 100, 50, 0, 3, 1, true, 4600),
        };

        static Device[] Enumerate()
        {
            Guid cat = new Guid("860BB310-5D01-11D0-BD3B-00A0C911CE86");
            Type t = Type.GetTypeFromCLSID(new Guid("62BE5D10-60EB-11d0-BD3B-00A0C911CE86"));
            ICreateDevEnum devEnum = (ICreateDevEnum)Activator.CreateInstance(t);
            IEnumMoniker en;
            int hr = devEnum.CreateClassEnumerator(ref cat, out en, 0);
            if (hr != 0 || en == null) return new Device[0];
            List<Device> list = new List<Device>();
            IMoniker[] m = new IMoniker[1];
            while (en.Next(1, m, IntPtr.Zero) == 0)
            {
                Device d = new Device();
                try
                {
                    IPropertyBag bag = (IPropertyBag)m[0];
                    object o = null;
                    bag.Read("FriendlyName", ref o, IntPtr.Zero);
                    d.Name = o as string;
                    o = null;
                    bag.Read("DevicePath", ref o, IntPtr.Zero);
                    d.DevicePath = o as string;
                }
                catch { }
                d.Moniker = m[0];
                list.Add(d);
            }
            return list.ToArray();
        }

        static Device Bind(Device d)
        {
            try
            {
                Guid iid = typeof(IBaseFilter).GUID;
                object fo;
                d.Moniker.BindToObject(null, null, ref iid, out fo);
                IBaseFilter f = (IBaseFilter)fo;
                d.Filter = f;
                d.ProcAmp = f as IAMVideoProcAmp;
                d.CamCtrl = f as IAMCameraControl;
            }
            catch { }
            return d;
        }

        static Device FindCamera()
        {
            Device[] devs = Enumerate();
            int index = Adaptive.Select(Array.ConvertAll(devs, d => d.DevicePath));
            return index < 0 ? null : Bind(devs[index]);
        }

        static Profile GetProfile(string name)
        {
            if (string.IsNullOrEmpty(name)) name = "natural";
            foreach (Profile p in Profiles)
                if (string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase)) return p;
            return null;
        }

        static string FlagName(int f)
        {
            if (f == 1) return "Auto";
            if (f == 2) return "Manual";
            if (f == 0) return "None";
            return f.ToString();
        }

        static void Dump(Device d)
        {
            Console.WriteLine("DEVICE: " + d.Name);
            if (d.DevicePath != null) Console.WriteLine("  Path: " + d.DevicePath);
            if (d.ProcAmp != null)
            {
                Console.WriteLine("  [VideoProcAmp]");
                for (int i = 0; i < ProcNames.Length; i++)
                {
                    int min, max, step, def, caps, val, flags;
                    int hr = d.ProcAmp.GetRange(i, out min, out max, out step, out def, out caps);
                    if (hr != 0) continue;
                    hr = d.ProcAmp.Get(i, out val, out flags);
                    Console.WriteLine(string.Format("    {0,-22} val={1,-6} flags={2,-6} min={3,-6} max={4,-6} step={5,-4} default={6,-6} caps={7}",
                        ProcNames[i], hr == 0 ? val.ToString() : "ERR", hr == 0 ? FlagName(flags) : "ERR", min, max, step, def, caps));
                }
            }
            if (d.CamCtrl != null)
            {
                Console.WriteLine("  [CameraControl]");
                for (int i = 0; i < CamNames.Length; i++)
                {
                    int min, max, step, def, caps, val, flags;
                    int hr = d.CamCtrl.GetRange(i, out min, out max, out step, out def, out caps);
                    if (hr != 0) continue;
                    hr = d.CamCtrl.Get(i, out val, out flags);
                    Console.WriteLine(string.Format("    {0,-22} val={1,-6} flags={2,-6} min={3,-6} max={4,-6} step={5,-4} default={6,-6} caps={7}",
                        CamNames[i], hr == 0 ? val.ToString() : "ERR", hr == 0 ? FlagName(flags) : "ERR", min, max, step, def, caps));
                }
            }
        }

        static bool Warmup(Device d)
        {
            return Warmup(d, false);
        }

        static bool Warmup(Device d, bool verbose)
        {
            try
            {
                if (d.Filter == null) { if (verbose) Console.WriteLine("warmup: no filter"); return false; }
                Guid clsidGraph = new Guid("E436EBB3-524F-11CE-9F53-0020AF0BA770");
                object graphObj = Activator.CreateInstance(Type.GetTypeFromCLSID(clsidGraph));
                IGraphBuilder graph = (IGraphBuilder)graphObj;
                IMediaControl mc = (IMediaControl)graphObj;
                int hr = graph.AddFilter(d.Filter, "Camera");
                if (verbose) Console.WriteLine("warmup: AddFilter(camera) hr=0x" + hr.ToString("X8"));
                if (hr != 0) return false;
                Guid clsidNull = new Guid("C1F400A4-3F08-11D3-9F0B-006008039E37");
                object nullObj = Activator.CreateInstance(Type.GetTypeFromCLSID(clsidNull));
                IBaseFilter nullRenderer = (IBaseFilter)nullObj;
                hr = graph.AddFilter(nullRenderer, "Null");
                if (verbose) Console.WriteLine("warmup: AddFilter(null) hr=0x" + hr.ToString("X8"));
                if (hr != 0) return false;

                IEnumPins nullPins;
                hr = nullRenderer.EnumPins(out nullPins);
                if (verbose) Console.WriteLine("warmup: null EnumPins hr=0x" + hr.ToString("X8"));
                if (hr != 0) return false;
                IPin[] pins = new IPin[1];
                int fetched;
                IPin nullIn = null;
                while (nullPins.Next(1, pins, out fetched) == 0 && fetched == 1)
                {
                    int dir;
                    pins[0].QueryDirection(out dir);
                    if (verbose) Console.WriteLine("warmup: null pin dir=" + dir);
                    if (dir == 0) { nullIn = pins[0]; break; }
                }
                if (nullIn == null) { if (verbose) Console.WriteLine("warmup: no null input pin"); return false; }

                IEnumPins camPins;
                hr = d.Filter.EnumPins(out camPins);
                if (verbose) Console.WriteLine("warmup: cam EnumPins hr=0x" + hr.ToString("X8"));
                if (hr != 0) return false;
                bool connected = false;
                while (camPins.Next(1, pins, out fetched) == 0 && fetched == 1)
                {
                    int dir;
                    pins[0].QueryDirection(out dir);
                    if (verbose) Console.WriteLine("warmup: cam pin dir=" + dir);
                    if (dir != 1) continue;
                    hr = graph.Connect(pins[0], nullIn);
                    if (verbose) Console.WriteLine("warmup: Connect hr=0x" + hr.ToString("X8"));
                    if (hr == 0) { connected = true; break; }
                }
                if (!connected) { if (verbose) Console.WriteLine("warmup: no connection"); return false; }
                hr = mc.Run();
                if (verbose) Console.WriteLine("warmup: Run hr=0x" + hr.ToString("X8"));
                if (hr != 0 && hr != 1) return false;
                Thread.Sleep(350);
                mc.Stop();
                graph.RemoveFilter(d.Filter);
                if (verbose) Console.WriteLine("warmup: stopped");
                return true;
            }
            catch (Exception ex)
            {
                if (verbose) Console.WriteLine("warmup: exception " + ex.Message);
                return false;
            }
        }

        static bool CanWrite(Device target)
        {
            if (Warmup(target)) return true;
            Console.WriteLine("Kamera sibuk atau stream tidak dapat dibuka.");
            return false;
        }

        static bool ApplyProfile(Device d, Profile p, bool warmup)
        {
            if (d.ProcAmp == null || d.CamCtrl == null) return false;
            int hr = 0;
            hr |= d.ProcAmp.Set(P_BRIGHTNESS, p.Brightness, 2);
            hr |= d.ProcAmp.Set(P_CONTRAST, p.Contrast, 2);
            hr |= d.ProcAmp.Set(P_HUE, p.Hue, 2);
            hr |= d.ProcAmp.Set(P_SATURATION, p.Saturation, 2);
            hr |= d.ProcAmp.Set(P_SHARPNESS, p.Sharpness, 2);
            hr |= d.ProcAmp.Set(P_GAMMA, p.Gamma, 2);
            if (p.WhiteBalanceAuto) hr |= d.ProcAmp.Set(P_WHITEBALANCE, 4600, 1);
            else hr |= d.ProcAmp.Set(P_WHITEBALANCE, p.WhiteBalance, 2);
            hr |= d.ProcAmp.Set(P_BACKLIGHT, p.Backlight, 2);
            hr |= d.ProcAmp.Set(P_GAIN, p.Gain, 2);
            hr |= d.CamCtrl.Set(C_EXPOSURE, p.Exposure, 2);
            if (hr == 0 && warmup && !Warmup(d)) return false;
            return hr == 0 && MatchesProfile(d, p);
        }

        static bool MatchesProfile(Device d, Profile p)
        {
            if (d.ProcAmp == null || d.CamCtrl == null) return false;
            int v, f;
            if (d.ProcAmp.Get(P_BRIGHTNESS, out v, out f) != 0 || v != p.Brightness) return false;
            if (d.ProcAmp.Get(P_CONTRAST, out v, out f) != 0 || v != p.Contrast) return false;
            if (d.ProcAmp.Get(P_HUE, out v, out f) != 0 || v != p.Hue) return false;
            if (d.ProcAmp.Get(P_SATURATION, out v, out f) != 0 || v != p.Saturation) return false;
            if (d.ProcAmp.Get(P_SHARPNESS, out v, out f) != 0 || v != p.Sharpness) return false;
            if (d.ProcAmp.Get(P_GAMMA, out v, out f) != 0 || v != p.Gamma) return false;
            if (d.ProcAmp.Get(P_BACKLIGHT, out v, out f) != 0 || v != p.Backlight) return false;
            if (d.ProcAmp.Get(P_GAIN, out v, out f) != 0 || v != p.Gain) return false;
            if (d.ProcAmp.Get(P_WHITEBALANCE, out v, out f) != 0) return false;
            if (p.WhiteBalanceAuto) { if (f != 1) return false; }
            else { if (f != 2 || v != p.WhiteBalance) return false; }
            if (d.CamCtrl.Get(C_EXPOSURE, out v, out f) != 0 || v != p.Exposure) return false;
            return true;
        }

        static void PrintProfiles()
        {
            Console.WriteLine("auto       Otomatis - ukur sekali, Balanced atau Smooth");
            foreach (Profile p in Profiles)
                Console.WriteLine(string.Format("{0,-10} {1}", p.Name, p.Description));
        }

        static void PrintStatus(Device d, Profile active)
        {
            Dump(d);
            if (active != null)
                Console.WriteLine("MATCH " + active.Name + ": " + (MatchesProfile(d, active) ? "yes" : "no"));
        }

        public static int Main(string[] args)
        {
            if (args.Length == 0 || args[0] == "list")
            {
                Device[] devs = Enumerate();
                foreach (Device d in devs) Dump(Bind(d));
                return 0;
            }
            string cmd = args[0].ToLower();
            if (cmd == "profiles")
            {
                PrintProfiles();
                return 0;
            }
            if (cmd == "help" || cmd == "--help" || cmd == "-h")
            {
                Console.WriteLine("camctl - kontrol UVC kamera USB Camera (VID_0C45&PID_6366)");
                Console.WriteLine("  auto                     ukur sekali dan terapkan Balanced atau Smooth");
                Console.WriteLine("  list                     tampilkan semua kamera & kontrol");
                Console.WriteLine("  profiles                 daftar profil");
                Console.WriteLine("  apply [profil]           terapkan profil (default: natural) + warm-up");
                Console.WriteLine("  ensure [profil]          terapkan hanya jika belum sesuai profil");
                Console.WriteLine("  reset                    kembalikan ke default pabrik + warm-up");
                Console.WriteLine("  status [profil]          tampilkan nilai sekarang");
                Console.WriteLine("  watch [profil] [detik]   loop ensure tiap N detik");
                Console.WriteLine("  set <proc|cam> <prop> <val> [auto|manual]");
                return 0;
            }

            if (cmd != "status" && Adaptive.Busy())
            {
                Console.WriteLine("Kamera sibuk atau akses tidak dapat dipastikan. Tutup aplikasi kamera.");
                return 3;
            }
            Device target = FindCamera();
            if (target == null)
            {
                Console.WriteLine("Kamera target tidak ditemukan atau ada lebih dari satu perangkat yang cocok.");
                return 1;
            }

            if (cmd == "auto")
            {
                try
                {
                    int y = Adaptive.Measure(target);
                    string name = ProfileMode.Choose(y);
                    if (name == null) throw new InvalidOperationException();
                    Profile selected = GetProfile(name);
                    if (!MatchesProfile(target, selected) && !ApplyProfile(target, selected, true))
                    {
                        Console.WriteLine("Gagal menerapkan atau memverifikasi profil " + name);
                        return 2;
                    }
                    Console.WriteLine("OK " + name + " Y=" + y);
                    return 0;
                }
                catch (Exception ex)
                {
                    Console.WriteLine("Kamera sibuk atau pengukuran gagal (0x" + ex.HResult.ToString("X8") + ").");
                    return 3;
                }
            }
            if (cmd == "warmup")
            {
                bool ok = Warmup(target, true);
                Console.WriteLine("warmup=" + ok);
                return ok ? 0 : 2;
            }
            if (cmd == "status")
            {
                Profile p = GetProfile(args.Length > 1 ? args[1] : "natural");
                PrintStatus(target, p);
                return 0;
            }
            if ((cmd == "reset" || cmd == "set") && !CanWrite(target)) return 3;
            if (cmd == "apply" || cmd == "ensure")
            {
                string pname = args.Length > 1 ? args[1] : "natural";
                Profile p = GetProfile(pname);
                if (p == null) { Console.WriteLine("Profil tidak dikenal: " + pname); return 2; }
                if (cmd == "ensure" && MatchesProfile(target, p))
                {
                    Console.WriteLine("OK " + p.Name + " (sudah sesuai)");
                    return 0;
                }
                if (!CanWrite(target)) return 3;
                bool ok = ApplyProfile(target, p, true);
                Console.WriteLine((ok ? "OK " : "PARTIAL ") + p.Name);
                return ok ? 0 : 2;
            }
            if (cmd == "reset")
            {
                Profile p = GetProfile("default");
                bool ok = ApplyProfile(target, p, true);
                Console.WriteLine((ok ? "OK " : "PARTIAL ") + "default");
                return ok ? 0 : 2;
            }
            if (cmd == "watch")
            {
                string pname = args.Length > 1 ? args[1] : "natural";
                int interval = 10;
                if (args.Length > 2) int.TryParse(args[2], out interval);
                if (interval < 2) interval = 2;
                Profile p = GetProfile(pname);
                if (p == null) { Console.WriteLine("Profil tidak dikenal: " + pname); return 2; }
                while (true)
                {
                    try
                    {
                        Device d = FindCamera();
                        if (d != null && !Adaptive.Busy() && !MatchesProfile(d, p) && CanWrite(d)) ApplyProfile(d, p, true);
                    }
                    catch { }
                    Thread.Sleep(interval * 1000);
                }
            }
            if (cmd == "set")
            {
                if (args.Length < 4) { Console.WriteLine("usage: set <proc|cam> <prop> <val> [auto|manual]"); return 2; }
                string kind = args[1].ToLower();
                string prop = args[2];
                int value = int.Parse(args[3]);
                int flags = 2;
                if (args.Length > 4 && args[4].ToLower() == "auto") flags = 1;
                if (kind == "proc")
                {
                    int idx = -1;
                    for (int i = 0; i < ProcNames.Length; i++)
                        if (string.Equals(ProcNames[i], prop, StringComparison.OrdinalIgnoreCase)) { idx = i; break; }
                    if (idx < 0) { Console.WriteLine("Unknown proc prop"); return 2; }
                    int hr = target.ProcAmp.Set(idx, value, flags);
                    Console.WriteLine("ProcAmp " + prop + " <- " + value + " " + FlagName(flags) + " hr=" + hr);
                }
                else
                {
                    int idx = -1;
                    for (int i = 0; i < CamNames.Length; i++)
                        if (string.Equals(CamNames[i], prop, StringComparison.OrdinalIgnoreCase)) { idx = i; break; }
                    if (idx < 0) { Console.WriteLine("Unknown cam prop"); return 2; }
                    int hr = target.CamCtrl.Set(idx, value, flags);
                    Console.WriteLine("CamCtrl " + prop + " <- " + value + " " + FlagName(flags) + " hr=" + hr);
                }
                return 0;
            }
            Console.WriteLine("Perintah tidak dikenal. Jalankan: camctl help");
            return 2;
        }
    }
}
