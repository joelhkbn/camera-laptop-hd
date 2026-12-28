using System;
using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.Win32;

namespace CamCtl
{
    internal static class Adaptive
    {
        internal static bool Busy()
        {
            try
            {
                using (var root = Registry.CurrentUser.OpenSubKey(
                    @"Software\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\webcam"))
                    return InUse(root);
            }
            catch { return true; }
        }

        static bool InUse(RegistryKey key)
        {
            if (key == null) return false;
            long start = Convert.ToInt64(key.GetValue("LastUsedTimeStart", 0L));
            long stop = Convert.ToInt64(key.GetValue("LastUsedTimeStop", 0L));
            if (start > stop) return true;
            foreach (string name in key.GetSubKeyNames())
                using (var child = key.OpenSubKey(name))
                    if (InUse(child)) return true;
            return false;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct MediaType
        {
            public Guid Major, Sub;
            public int Fixed, Temporal, Size;
            public Guid Format;
            public IntPtr Unknown;
            public int Bytes;
            public IntPtr Data;
        }

        [ComImport, Guid("6B652FFF-11FE-4FCE-92AD-0266B5D7C78F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface ISampleGrabber
        {
            void SetOneShot(int once);
            void SetMediaType(ref MediaType type);
            void GetConnectedMediaType(out MediaType type);
            void SetBufferSamples(int buffer);
            void GetCurrentBuffer(ref int size, IntPtr data);
        }

        static IPin Pin(IBaseFilter filter, int direction)
        {
            IEnumPins pins;
            Marshal.ThrowExceptionForHR(filter.EnumPins(out pins));
            var item = new IPin[1];
            int count, dir;
            while (pins.Next(1, item, out count) == 0)
                if (item[0].QueryDirection(out dir) == 0 && dir == direction) return item[0];
            throw new InvalidOperationException("Pin video tidak ditemukan.");
        }

        static IBaseFilter Add(IGraphBuilder graph, string id, string name)
        {
            var filter = (IBaseFilter)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid(id)));
            Marshal.ThrowExceptionForHR(graph.AddFilter(filter, name));
            return filter;
        }

        internal static int Measure(Device device)
        {
            var graph = (IGraphBuilder)Activator.CreateInstance(Type.GetTypeFromCLSID(
                new Guid("E436EBB3-524F-11CE-9F53-0020AF0BA770")));
            var control = (IMediaControl)graph;
            var format = new MediaType();
            IntPtr buffer = IntPtr.Zero;
            try
            {
                Marshal.ThrowExceptionForHR(graph.AddFilter(device.Filter, "Camera"));
                var sample = Add(graph, "C1F400A0-3F08-11D3-9F0B-006008039E37", "RGB");
                var sink = Add(graph, "C1F400A4-3F08-11D3-9F0B-006008039E37", "Null");
                var grab = (ISampleGrabber)sample;
                var rgb = new MediaType {
                    Major = new Guid("73646976-0000-0010-8000-00AA00389B71"),
                    Sub = new Guid("E436EB7D-524F-11CE-9F53-0020AF0BA770"),
                    Format = new Guid("05589F80-C356-11CE-BF01-00AA0055595A")
                };
                grab.SetMediaType(ref rgb);
                grab.SetBufferSamples(1);
                Marshal.ThrowExceptionForHR(graph.Connect(Pin(device.Filter,1), Pin(sample,0)));
                Marshal.ThrowExceptionForHR(graph.Connect(Pin(sample,1), Pin(sink,0)));
                grab.GetConnectedMediaType(out format);
                if (format.Format != rgb.Format || format.Sub != rgb.Sub || format.Bytes < 88 || format.Data == IntPtr.Zero) return -1;
                // VIDEOINFOHEADER.bmiHeader starts at byte 48.
                int width = Marshal.ReadInt32(format.Data,52);
                int height = Math.Abs(Marshal.ReadInt32(format.Data,56));
                Marshal.ThrowExceptionForHR(control.Run());
                Thread.Sleep(1000);
                int size = 0;
                grab.GetCurrentBuffer(ref size, IntPtr.Zero);
                if (size < 1 || size > 16777216) return -1;
                buffer = Marshal.AllocCoTaskMem(size);
                var frame = new byte[size];
                grab.GetCurrentBuffer(ref size, buffer);
                if (size != frame.Length) return -1;
                Marshal.Copy(buffer,frame,0,size);
                return Luma(frame,width,height);
            }
            finally
            {
                control.Stop();
                graph.RemoveFilter(device.Filter);
                Marshal.FreeCoTaskMem(buffer);
                Marshal.FreeCoTaskMem(format.Data);
                if (format.Unknown != IntPtr.Zero) Marshal.Release(format.Unknown);
                Marshal.ReleaseComObject(graph);
            }
        }

        internal static int Select(string[] paths)
        {
            int result = -1;
            for (int i=0; i<paths.Length; i++)
            {
                if (paths[i] == null || !paths[i].StartsWith(@"\\?\usb#vid_0c45&pid_6366&mi_00#", StringComparison.OrdinalIgnoreCase)) continue;
                if (result >= 0) return -1;
                result = i;
            }
            return result;
        }

        internal static int Luma(byte[] pixels, int width, int height)
        {
            if (pixels == null || width < 1 || height < 1 || width > 4096 || height > 4096) return -1;
            int stride = (3*width + 3) & ~3;
            if (stride * height != pixels.Length) return -1;
            long total = 0;
            for (int y=0; y<height; y++)
                for (int x=0, i=y*stride; x<width; x++,i+=3)
                    total += 29*pixels[i] + 150*pixels[i+1] + 77*pixels[i+2];
            return (int)(total / (256L * width * height));
        }
    }
}
