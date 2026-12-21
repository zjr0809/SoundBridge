using System.Runtime.InteropServices;
using NAudio.CoreAudioApi;
using NAudio.Wave;

namespace SoundBridge.Audio;

internal sealed class LoopbackCapture : IDisposable
{
    [DllImport("avrt.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr AvSetMmThreadCharacteristicsW(string task, ref int index);
    [DllImport("avrt.dll")]
    private static extern bool AvRevertMmThreadCharacteristics(IntPtr handle);

    private readonly PcmRing _ring;
    private readonly Thread _thread;
    private volatile bool _stop;

    public LoopbackCapture(PcmRing ring)
    {
        _ring = ring;
        _thread = new Thread(Run)
        {
            IsBackground = true,
            Name = "SoundBridge.Capture",
            Priority = ThreadPriority.Highest,
        };
    }

    public long FramesCaptured;
    public string DeviceName { get; private set; } = "";
    public event Action<string>? Problem;
    public event Action? Recovered;

    public void Start() => _thread.Start();

    private void Run()
    {
        var index = 0;
        var mmcss = AvSetMmThreadCharacteristicsW("Pro Audio", ref index);
        while (!_stop)
        {
            try
            {
                Session();
            }
            catch (Exception ex) when (!_stop)
            {
                Problem?.Invoke(ex.Message);
                Thread.Sleep(500);
            }
        }
        if (mmcss != IntPtr.Zero)
            AvRevertMmThreadCharacteristics(mmcss);
    }

    private void Session()
    {
        using var enumerator = new MMDeviceEnumerator();
        using var device = enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);
        DeviceName = device.FriendlyName;
        var client = device.AudioClient;
        var format = client.MixFormat;
        var standard = format is WaveFormatExtensible extensible ? extensible.ToStandardWaveFormat() : format;
        client.Initialize(
            AudioClientShareMode.Shared,
            AudioClientStreamFlags.Loopback,
            2_000_000,
            0,
            format,
            Guid.Empty);
        var capture = client.AudioCaptureClient;
        client.Start();
        Recovered?.Invoke();

        var converter = new RateConverter(format.SampleRate, _ring);
        var lastData = Environment.TickCount64;
        var lastDeviceCheck = Environment.TickCount64;
        try
        {
            while (!_stop)
            {
                var gotData = false;
                while (capture.GetNextPacketSize() > 0)
                {
                    var pointer = capture.GetBuffer(out var frames, out var flags);
                    if (frames > 0)
                    {
                        var stereo = new float[frames * 2];
                        if ((flags & AudioClientBufferFlags.Silent) == 0)
                            Decode(
                                pointer,
                                frames,
                                format.Channels,
                                standard.Encoding,
                                standard.BitsPerSample,
                                stereo);
                        FramesCaptured += frames;
                        converter.Push(stereo);
                        gotData = true;
                    }
                    capture.ReleaseBuffer(frames);
                }

                var now = Environment.TickCount64;
                if (gotData)
                    lastData = now;
                else if (now - lastData > 50)
                    converter.DropPending();

                if (now - lastDeviceCheck > 1000)
                {
                    lastDeviceCheck = now;
                    using var current = enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);
                    if (current.ID != device.ID)
                        return;
                }
                Thread.Sleep(3);
            }
        }
        finally
        {
            try { client.Stop(); } catch { }
        }
    }

    private static void Decode(
        IntPtr pointer,
        int frames,
        int sourceChannels,
        WaveFormatEncoding encoding,
        int bitsPerSample,
        float[] stereo)
    {
        switch (encoding)
        {
            case WaveFormatEncoding.IeeeFloat:
            {
                var source = new float[frames * sourceChannels];
                Marshal.Copy(pointer, source, 0, source.Length);
                CopyStereo(source, frames, sourceChannels, stereo);
                break;
            }
            case WaveFormatEncoding.Pcm when sourceChannels > 0:
            {
                var stride = bitsPerSample / 8;
                if (stride is not (2 or 3 or 4))
                    throw new NotSupportedException($"不支持 {bitsPerSample}-bit PCM 输出格式");
                var bytes = new byte[frames * sourceChannels * stride];
                Marshal.Copy(pointer, bytes, 0, bytes.Length);
                for (var frame = 0; frame < frames; frame++)
                {
                    for (var channel = 0; channel < 2; channel++)
                    {
                        var sourceChannel = Math.Min(channel, sourceChannels - 1);
                        var offset = (frame * sourceChannels + sourceChannel) * stride;
                        var sample = stride switch
                        {
                            2 => BitConverter.ToInt16(bytes, offset) / 32768f,
                            3 => Decode24(bytes, offset) / 8388608f,
                            _ => BitConverter.ToInt32(bytes, offset) / 2147483648f,
                        };
                        stereo[frame * 2 + channel] = sample;
                    }
                }
                break;
            }
            default:
                throw new NotSupportedException($"不支持默认输出格式：{encoding}");
        }
    }

    private static int Decode24(byte[] bytes, int offset)
    {
        var value = bytes[offset] | (bytes[offset + 1] << 8) | (bytes[offset + 2] << 16);
        return (value & 0x800000) != 0 ? value | unchecked((int)0xFF000000) : value;
    }

    private static void CopyStereo(float[] source, int frames, int sourceChannels, float[] stereo)
    {
        for (var frame = 0; frame < frames; frame++)
        {
            stereo[frame * 2] = source[frame * sourceChannels];
            stereo[frame * 2 + 1] = source[frame * sourceChannels + Math.Min(1, sourceChannels - 1)];
        }
    }

    public void Dispose()
    {
        _stop = true;
        if (_thread.IsAlive)
            _thread.Join(2000);
    }
}
