using System;
using System.Runtime.InteropServices;
using System.Threading;

namespace AudioMeterHelper
{
    static class Program
    {
        [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
        class MMDeviceEnumerator { }

        [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IMMDeviceEnumerator
        {
            int EnumAudioEndpoints(int dataFlow, int dwStateMask, out IntPtr ppDevices);
            int GetDefaultAudioEndpoint(int dataFlow, int role, out IMMDevice ppEndpoint);
        }

        [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IMMDevice
        {
            int Activate(ref Guid iid, int dwClsCtx, IntPtr pActivationParams, [MarshalAs(UnmanagedType.IUnknown)] out object ppInterface);
        }

        [ComImport, Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IAudioMeterInformation
        {
            int GetPeakValue(out float pfPeak);
        }

        static IAudioMeterInformation TryAcquireMeter()
        {
            try
            {
                var enumerator = (IMMDeviceEnumerator)(new MMDeviceEnumerator());
                IMMDevice device;
                if (enumerator.GetDefaultAudioEndpoint(0, 1, out device) != 0 || device == null) return null;
                Guid iid = new Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064");
                object obj;
                if (device.Activate(ref iid, 1, IntPtr.Zero, out obj) != 0 || obj == null) return null;
                return obj as IAudioMeterInformation;
            }
            catch
            {
                return null;
            }
        }

        [STAThread]
        static void Main()
        {
            IAudioMeterInformation meter = TryAcquireMeter();
            int retryTicks = 0;
            while (true)
            {
                float peak = 0f;
                try
                {
                    if (meter == null)
                    {
                        if (++retryTicks >= 50) { retryTicks = 0; meter = TryAcquireMeter(); }
                    }
                    else if (meter.GetPeakValue(out peak) != 0)
                    {
                        meter = null;
                    }
                }
                catch
                {
                    meter = null;
                }
                try
                {
                    Console.WriteLine(peak.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture));
                    Console.Out.Flush();
                }
                catch
                {
                    break;
                }
                Thread.Sleep(40);
            }
        }
    }
}
