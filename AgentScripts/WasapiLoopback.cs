using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;

public static class WasapiLoopback
{
    public static int Main(string[] args)
    {
        string path = args.Length > 0 ? args[0] : "loopback.wav";
        int seconds = args.Length > 1 ? int.Parse(args[1]) : 20;
        var enumerator = (IMMDeviceEnumerator)new MMDeviceEnumerator();
        IMMDevice device;
        enumerator.GetDefaultAudioEndpoint(0, 1, out device);
        object obj;
        Guid iid = typeof(IAudioClient).GUID;
        device.Activate(ref iid, 23, IntPtr.Zero, out obj);
        var client = (IAudioClient)obj;
        IntPtr formatPtr;
        client.GetMixFormat(out formatPtr);
        var format = (WAVEFORMATEX)Marshal.PtrToStructure(formatPtr, typeof(WAVEFORMATEX));
        int formatBytes = 18 + format.cbSize;
        var formatRaw = new byte[formatBytes];
        Marshal.Copy(formatPtr, formatRaw, 0, formatBytes);
        client.Initialize(0, 0x00020000, 10000000, 0, formatPtr, IntPtr.Zero);
        Guid capId = typeof(IAudioCaptureClient).GUID;
        object capObj;
        client.GetService(ref capId, out capObj);
        var capture = (IAudioCaptureClient)capObj;
        client.Start();
        using (var fs = File.Create(path))
        using (var bw = new BinaryWriter(fs))
        {
            WriteHeader(bw, formatRaw, 0);
            int dataBytes = 0;
            var end = DateTime.UtcNow.AddSeconds(seconds);
            while (DateTime.UtcNow < end)
            {
                int packet;
                capture.GetNextPacketSize(out packet);
                if (packet == 0)
                {
                    Thread.Sleep(5);
                    continue;
                }
                IntPtr data;
                int frames;
                int flags;
                capture.GetBuffer(out data, out frames, out flags, IntPtr.Zero, IntPtr.Zero);
                int bytes = frames * format.nBlockAlign;
                var buf = new byte[bytes];
                if ((flags & 2) == 0)
                    Marshal.Copy(data, buf, 0, bytes);
                bw.Write(buf);
                dataBytes += bytes;
                capture.ReleaseBuffer(frames);
            }
            client.Stop();
            fs.Position = 0;
            WriteHeader(bw, formatRaw, dataBytes);
        }
        return 0;
    }

    static void WriteHeader(BinaryWriter bw, byte[] formatRaw, int dataBytes)
    {
        bw.Write(new char[] { 'R', 'I', 'F', 'F' });
        bw.Write(4 + 8 + formatRaw.Length + 8 + dataBytes);
        bw.Write(new char[] { 'W', 'A', 'V', 'E' });
        bw.Write(new char[] { 'f', 'm', 't', ' ' });
        bw.Write(formatRaw.Length);
        bw.Write(formatRaw);
        bw.Write(new char[] { 'd', 'a', 't', 'a' });
        bw.Write(dataBytes);
    }

    [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
    class MMDeviceEnumerator { }

    [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMMDeviceEnumerator
    {
        int NotImpl1();
        [PreserveSig] int GetDefaultAudioEndpoint(int dataFlow, int role, out IMMDevice ppDevice);
    }

    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMMDevice
    {
        [PreserveSig] int Activate(ref Guid iid, int dwClsCtx, IntPtr pActivationParams, [MarshalAs(UnmanagedType.IUnknown)] out object ppInterface);
    }

    [ComImport, Guid("1CB9AD4C-DBFA-4c32-B178-C2F568A703B2"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAudioClient
    {
        [PreserveSig] int Initialize(int shareMode, int streamFlags, long hnsBufferDuration, long hnsPeriodicity, IntPtr pFormat, IntPtr audioSessionGuid);
        [PreserveSig] int GetBufferSize(out uint bufferSize);
        [PreserveSig] int GetStreamLatency(out long latency);
        [PreserveSig] int GetCurrentPadding(out uint padding);
        [PreserveSig] int IsFormatSupported(int shareMode, IntPtr pFormat, out IntPtr closest);
        [PreserveSig] int GetMixFormat(out IntPtr ppDeviceFormat);
        [PreserveSig] int GetDevicePeriod(out long defaultPeriod, out long minimumPeriod);
        [PreserveSig] int Start();
        [PreserveSig] int Stop();
        [PreserveSig] int Reset();
        [PreserveSig] int SetEventHandle(IntPtr eventHandle);
        [PreserveSig] int GetService(ref Guid riid, [MarshalAs(UnmanagedType.IUnknown)] out object ppv);
    }

    [ComImport, Guid("C8ADBD64-E71E-48a0-A4DE-185C395CD317"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAudioCaptureClient
    {
        [PreserveSig] int GetBuffer(out IntPtr data, out int frames, out int flags, IntPtr devicePosition, IntPtr qpcPosition);
        [PreserveSig] int ReleaseBuffer(int frames);
        [PreserveSig] int GetNextPacketSize(out int frames);
    }

    [StructLayout(LayoutKind.Sequential)]
    struct WAVEFORMATEX
    {
        public short wFormatTag;
        public short nChannels;
        public int nSamplesPerSec;
        public int nAvgBytesPerSec;
        public short nBlockAlign;
        public short wBitsPerSample;
        public short cbSize;
    }
}
