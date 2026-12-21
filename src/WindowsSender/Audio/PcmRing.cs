namespace SoundBridge.Audio;

internal sealed class PcmRing
{
    private const int Channels = 2;
    private readonly float[] _buffer;
    private readonly object _gate = new();
    private int _head;
    private int _count;

    public PcmRing(int capacityFrames)
    {
        _buffer = new float[capacityFrames * Channels];
    }

    public int Capacity => _buffer.Length / Channels;
    public long FramesOverwritten { get; private set; }
    public int FramesAvailable { get { lock (_gate) return _count; } }

    public void Write(ReadOnlySpan<float> interleaved)
    {
        lock (_gate)
        {
            var frames = interleaved.Length / Channels;
            if (frames > Capacity)
            {
                interleaved = interleaved[((frames - Capacity) * Channels)..];
                frames = Capacity;
            }
            var overflow = _count + frames - Capacity;
            if (overflow > 0)
            {
                _head = (_head + overflow) % Capacity;
                _count -= overflow;
                FramesOverwritten += overflow;
            }
            var tail = (_head + _count) % Capacity;
            var firstFrames = Math.Min(frames, Capacity - tail);
            interleaved[..(firstFrames * Channels)].CopyTo(_buffer.AsSpan(tail * Channels));
            interleaved[(firstFrames * Channels)..].CopyTo(_buffer);
            _count += frames;
        }
    }

    public int Read(Span<float> destination)
    {
        lock (_gate)
        {
            var frames = Math.Min(destination.Length / Channels, _count);
            var firstFrames = Math.Min(frames, Capacity - _head);
            _buffer.AsSpan(_head * Channels, firstFrames * Channels).CopyTo(destination);
            _buffer.AsSpan(0, (frames - firstFrames) * Channels).CopyTo(destination[(firstFrames * Channels)..]);
            _head = (_head + frames) % Capacity;
            _count -= frames;
            return frames;
        }
    }

    public void Clear()
    {
        lock (_gate)
        {
            _head = 0;
            _count = 0;
        }
    }
}
