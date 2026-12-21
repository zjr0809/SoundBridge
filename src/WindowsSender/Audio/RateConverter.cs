using NAudio.Wave;
using NAudio.Wave.SampleProviders;

namespace SoundBridge.Audio;

internal sealed class RateConverter
{
    private const int OutputSampleRate = LinkProtocol.SampleRate;
    private const int ChunkOutFrames = 256;
    private const int LookaheadFrames = 256;

    private readonly PcmRing _ring;
    private readonly BufferedWaveProvider? _staging;
    private readonly WdlResamplingSampleProvider? _resampler;
    private readonly int _needBytes;
    private readonly float[] _chunk = new float[ChunkOutFrames * 2];

    public RateConverter(int sourceRate, PcmRing ring)
    {
        _ring = ring;
        if (sourceRate == OutputSampleRate)
            return;

        _staging = new BufferedWaveProvider(WaveFormat.CreateIeeeFloatWaveFormat(sourceRate, 2))
        {
            ReadFully = false,
            DiscardOnBufferOverflow = true,
            BufferDuration = TimeSpan.FromSeconds(1),
        };
        _resampler = new WdlResamplingSampleProvider(_staging.ToSampleProvider(), OutputSampleRate);
        _needBytes = (int)Math.Ceiling(
            ChunkOutFrames * (double)sourceRate / OutputSampleRate + LookaheadFrames) * 2 * sizeof(float);
    }

    public void Push(float[] stereo)
    {
        if (_staging is null)
        {
            _ring.Write(stereo);
            return;
        }

        var bytes = new byte[stereo.Length * sizeof(float)];
        Buffer.BlockCopy(stereo, 0, bytes, 0, bytes.Length);
        _staging.AddSamples(bytes, 0, bytes.Length);
        while (_staging.BufferedBytes >= _needBytes)
        {
            var read = _resampler!.Read(_chunk, 0, _chunk.Length);
            if (read == 0)
                break;
            _ring.Write(_chunk.AsSpan(0, read));
        }
    }

    public void DropPending() => _staging?.ClearBuffer();
}
