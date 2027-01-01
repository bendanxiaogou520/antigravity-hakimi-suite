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
            int OpenPropertyStore(int stgmAccess, out IntPtr ppProperties);
            int GetId([MarshalAs(UnmanagedType.LPWStr)] out string ppstrId);
        }

        [ComImport, Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IAudioMeterInformation
        {
            int GetPeakValue(out float pfPeak);
        }

        static void SafeRelease(object comObj)
        {
            if (comObj != null)
            {
                try { Marshal.ReleaseComObject(comObj); } catch { }
            }
        }

        static string TryGetDefaultEndpointId(IMMDeviceEnumerator enumerator)
        {
            if (enumerator == null) return null;
            IMMDevice device = null;
            try
            {
                if (enumerator.GetDefaultAudioEndpoint(0, 1, out device) != 0 || device == null) return null;
                string id;
                if (device.GetId(out id) != 0) return null;
                return id;
            }
            catch
            {
                return null;
            }
            finally
            {
                SafeRelease(device);
            }
        }

        static IAudioMeterInformation TryAcquireMeter(IMMDeviceEnumerator enumerator, out string endpointId)
        {
            endpointId = null;
            if (enumerator == null) return null;
            IMMDevice device = null;
            try
            {
                if (enumerator.GetDefaultAudioEndpoint(0, 1, out device) != 0 || device == null) return null;
                string id;
                if (device.GetId(out id) == 0) endpointId = id;
                Guid iid = new Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064");
                object obj;
                if (device.Activate(ref iid, 1, IntPtr.Zero, out obj) != 0 || obj == null) return null;
                return obj as IAudioMeterInformation;
            }
            catch
            {
                return null;
            }
            finally
            {
                SafeRelease(device);
            }
        }

        [STAThread]
        static void Main()
        {
            IMMDeviceEnumerator enumerator = null;
            IAudioMeterInformation meter = null;
            string currentEndpointId = null;
            try
            {
                try { enumerator = (IMMDeviceEnumerator)(new MMDeviceEnumerator()); } catch { enumerator = null; }
                meter = TryAcquireMeter(enumerator, out currentEndpointId);
                int retryTicks = 0;
                int deviceCheckTicks = 0;
                while (true)
                {
                    float peak = 0f;
                    try
                    {
                        if (enumerator == null)
                        {
                            if (++retryTicks >= 50)
                            {
                                retryTicks = 0;
                                try { enumerator = (IMMDeviceEnumerator)(new MMDeviceEnumerator()); } catch { enumerator = null; }
                                if (enumerator != null) meter = TryAcquireMeter(enumerator, out currentEndpointId);
                            }
                        }
                        else if (meter == null)
                        {
                            if (++retryTicks >= 50)
                            {
                                retryTicks = 0;
                                meter = TryAcquireMeter(enumerator, out currentEndpointId);
                            }
                        }
                        else
                        {
                            // Periodically check default audio endpoint switch (e.g. Bluetooth / headset plug-unplug / wake)
                            if (++deviceCheckTicks >= 60)
                            {
                                deviceCheckTicks = 0;
                                string latestId = TryGetDefaultEndpointId(enumerator);
                                if (!string.IsNullOrEmpty(latestId) && !string.Equals(latestId, currentEndpointId, StringComparison.Ordinal))
                                {
                                    SafeRelease(meter);
                                    meter = TryAcquireMeter(enumerator, out currentEndpointId);
                                }
                            }
                            if (meter != null && meter.GetPeakValue(out peak) != 0)
                            {
                                SafeRelease(meter);
                                meter = null;
                                currentEndpointId = null;
                            }
                        }
                    }
                    catch
                    {
                        SafeRelease(meter);
                        meter = null;
                        currentEndpointId = null;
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
            finally
            {
                SafeRelease(meter);
                SafeRelease(enumerator);
            }
        }
    }
}
