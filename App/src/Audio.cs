/**
    * @author Group DH Team
    * @see https://group-dh.com
    * @since 11/12/2026
**/

using System;
using System.IO;
using System.Management;
using System.Media;
using System.Runtime.InteropServices;
using System.Text;

namespace DHKeyboard
{
    static class Audio
    {
        [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
        class MMDeviceEnumerator { }

        [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IMMDeviceEnumerator
        {
            [PreserveSig] int EnumAudioEndpoints(int flow, int mask, out IntPtr devices);
            [PreserveSig] int GetDefaultAudioEndpoint(int flow, int role, out IMMDevice device);
        }

        [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IMMDevice
        {
            [PreserveSig] int Activate(ref Guid iid, int context, IntPtr parameters, [MarshalAs(UnmanagedType.IUnknown)] out object result);
        }

        [ComImport, Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IAudioEndpointVolume
        {
            [PreserveSig] int RegisterControlChangeNotify(IntPtr notify);
            [PreserveSig] int UnregisterControlChangeNotify(IntPtr notify);
            [PreserveSig] int GetChannelCount(out uint count);
            [PreserveSig] int SetMasterVolumeLevel(float level, ref Guid context);
            [PreserveSig] int SetMasterVolumeLevelScalar(float level, ref Guid context);
            [PreserveSig] int GetMasterVolumeLevel(out float level);
            [PreserveSig] int GetMasterVolumeLevelScalar(out float level);
            [PreserveSig] int SetChannelVolumeLevel(uint channel, float level, ref Guid context);
            [PreserveSig] int SetChannelVolumeLevelScalar(uint channel, float level, ref Guid context);
            [PreserveSig] int GetChannelVolumeLevel(uint channel, out float level);
            [PreserveSig] int GetChannelVolumeLevelScalar(uint channel, out float level);
            [PreserveSig] int SetMute([MarshalAs(UnmanagedType.Bool)] bool mute, ref Guid context);
            [PreserveSig] int GetMute([MarshalAs(UnmanagedType.Bool)] out bool mute);
        }

        static IMMDeviceEnumerator enumerator;

        static IAudioEndpointVolume Endpoint(int flow, int role)
        {
            try
            {
                if (enumerator == null) enumerator = (IMMDeviceEnumerator)new MMDeviceEnumerator();
                IMMDevice device;
                if (enumerator.GetDefaultAudioEndpoint(flow, role, out device) != 0 || device == null) return null;
                try
                {
                    var iid = typeof(IAudioEndpointVolume).GUID;
                    object result;
                    if (device.Activate(ref iid, 23, IntPtr.Zero, out result) != 0) return null;
                    return result as IAudioEndpointVolume;
                }
                finally { Marshal.ReleaseComObject(device); }
            }
            catch { return null; }
        }

        public static bool Muted(bool microphone)
        {
            var endpoint = Endpoint(microphone ? 1 : 0, 0);
            if (endpoint == null) return false;
            try
            {
                bool muted;
                return endpoint.GetMute(out muted) == 0 && muted;
            }
            catch { return false; }
            finally { Marshal.ReleaseComObject(endpoint); }
        }

        public static void ToggleMicrophone()
        {
            bool mute = !Muted(true);
            foreach (int role in new[] { 0, 2 })
            {
                var endpoint = Endpoint(1, role);
                if (endpoint == null) continue;
                try
                {
                    var context = Guid.Empty;
                    endpoint.SetMute(mute, ref context);
                }
                catch { }
                finally { Marshal.ReleaseComObject(endpoint); }
            }
        }
    }

    static class Brightness
    {
        static readonly object Gate = new object();

        public static void Step(int delta)
        {
            System.Threading.ThreadPool.QueueUserWorkItem(state =>
            {
                lock (Gate)
                {
                    try
                    {
                        int current = -1;
                        using (var search = new ManagementObjectSearcher("root\\WMI", "SELECT CurrentBrightness FROM WmiMonitorBrightness WHERE Active=TRUE"))
                            foreach (ManagementObject item in search.Get())
                            {
                                current = Convert.ToInt32(item["CurrentBrightness"]);
                                break;
                            }
                        if (current < 0) return;
                        byte target = (byte)Math.Max(0, Math.Min(100, current + delta));
                        using (var search = new ManagementObjectSearcher("root\\WMI", "SELECT * FROM WmiMonitorBrightnessMethods WHERE Active=TRUE"))
                            foreach (ManagementObject item in search.Get())
                            {
                                item.InvokeMethod("WmiSetBrightness", new object[] { (uint)1, target });
                                break;
                            }
                    }
                    catch { }
                }
            });
        }
    }

    static class KeySound
    {
        static SoundPlayer player;

        public static void Play()
        {
            if (!Settings.Sound) return;
            try
            {
                if (player == null) player = Make();
                player.Play();
            }
            catch { }
        }

        static SoundPlayer Make()
        {
            const int rate = 44100;
            int count = rate * 24 / 1000;
            var stream = new MemoryStream();
            var w = new BinaryWriter(stream);
            w.Write(Encoding.ASCII.GetBytes("RIFF"));
            w.Write(36 + count * 2);
            w.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
            w.Write(16);
            w.Write((short)1);
            w.Write((short)1);
            w.Write(rate);
            w.Write(rate * 2);
            w.Write((short)2);
            w.Write((short)16);
            w.Write(Encoding.ASCII.GetBytes("data"));
            w.Write(count * 2);
            var random = new Random(7);
            for (int i = 0; i < count; i++)
            {
                double t = i / (double)rate;
                double tap = (random.NextDouble() * 2 - 1) * Math.Exp(-t * 900) * 0.6;
                double body = Math.Sin(2 * Math.PI * 1650 * t) * Math.Exp(-t * 320) * 0.5;
                w.Write((short)((tap + body) * 7000));
            }
            w.Flush();
            stream.Position = 0;
            var made = new SoundPlayer(stream);
            made.Load();
            return made;
        }
    }
}