using System.Diagnostics;

namespace SoundBridge.Audio;

internal sealed class PumpStats
{
    public long Packets;
    public long SilencePackets;
    public long Underruns;
    public long FramesDropped;
    public long FramesRepeated;
    public long Stalls;
    public double MaxLateMs;
}

internal sealed class AudioPacketPump : IDisposable
{
    private const int Frames = LinkProtocol.FramesPerPacket;
    private const int InitialTargetMs = 20;
    private const int MinimumTargetMs = 15;
    private const int MaximumTargetMs = 40;
    private const int AdaptationStepMs = 5;
    private const int StablePacketsBeforeReduction = 2_000; // 10 seconds at 200 packets/s
    private const int DeadbandMs = 10;

    private readonly PcmRing _ring;
    private readonly Action<byte[], long> _send;
    private readonly Thread _thread;
    private readonly byte[] _silence = new byte[Frames * 4];
    private long _sequence = Random.Shared.NextInt64(1, int.MaxValue);
    private volatile bool _stop;

    public AudioPacketPump(PcmRing ring, Action<byte[], long> send)
    {
        _ring = ring;
        _send = send;
        _thread = new Thread(Run)
        {
            IsBackground = true,
            Name = "SoundBridge.Pump",
            Priority = ThreadPriority.Highest,
        };
    }

    public PumpStats Stats { get; } = new();
    public int TargetFillMs { get; private set; } = InitialTargetMs;
    public event Action<Exception>? Failed;

    public void Start() => _thread.Start();

    private void Run()
    {
        var floats = new float[(Frames + 1) * 2];
        var pcm = new byte[Frames * 4];
        var filling = true;
        var targetFillMs = InitialTargetMs;
        var stablePackets = 0;
        var stopwatch = Stopwatch.StartNew();
        var ticksPerPacket = Stopwatch.Frequency * Frames / (double)LinkProtocol.SampleRate;
        long packetNumber = 0;
        double baseTicks = 0;

        while (!_stop)
        {
            var deadline = baseTicks + packetNumber * ticksPerPacket;
            var remainingMs = (deadline - stopwatch.ElapsedTicks) * 1000.0 / Stopwatch.Frequency;
            if (remainingMs > 2)
                Thread.Sleep((int)remainingMs - 1);
            while (stopwatch.ElapsedTicks < deadline && !_stop)
                Thread.SpinWait(30);

            var lateMs = (stopwatch.ElapsedTicks - deadline) * 1000.0 / Stopwatch.Frequency;
            Stats.MaxLateMs = Math.Max(Stats.MaxLateMs, lateMs);
            if (lateMs > 100)
            {
                Stats.Stalls++;
                baseTicks = stopwatch.ElapsedTicks;
                packetNumber = 0;
            }
            packetNumber++;

            var fill = _ring.FramesAvailable;
            var targetFillFrames = LinkProtocol.SampleRate * targetFillMs / 1000;
            if (filling && fill >= targetFillFrames)
                filling = false;
            if (!filling && fill < Frames)
            {
                filling = true;
                targetFillMs = Math.Min(MaximumTargetMs, targetFillMs + AdaptationStepMs);
                TargetFillMs = targetFillMs;
                stablePackets = 0;
                Stats.Underruns++;
            }
            else if (!filling)
            {
                stablePackets++;
                if (stablePackets >= StablePacketsBeforeReduction
                    && targetFillMs > MinimumTargetMs)
                {
                    targetFillMs = Math.Max(MinimumTargetMs, targetFillMs - AdaptationStepMs);
                    TargetFillMs = targetFillMs;
                    stablePackets = 0;
                }
            }

            byte[] packet;
            if (filling)
            {
                packet = _silence;
                Stats.SilencePackets++;
            }
            else
            {
                var deadbandFrames = LinkProtocol.SampleRate * DeadbandMs / 1000;
                var adjustment = fill > targetFillFrames + deadbandFrames ? 1
                    : fill < targetFillFrames - deadbandFrames ? -1
                    : 0;
                var wantedFrames = adjustment > 0 ? Frames + 1 : adjustment < 0 ? Frames - 1 : Frames;
                var got = _ring.Read(floats.AsSpan(0, wantedFrames * 2));
                if (adjustment > 0 && got == Frames + 1)
                {
                    got = Frames;
                    Stats.FramesDropped++;
                }
                else if (adjustment < 0 && got == Frames - 1)
                {
                    Stats.FramesRepeated++;
                }

                if (got <= 0)
                {
                    filling = true;
                    packet = _silence;
                }
                else
                {
                    for (var frame = got; frame < Frames; frame++)
                    {
                        floats[frame * 2] = floats[(got - 1) * 2];
                        floats[frame * 2 + 1] = floats[(got - 1) * 2 + 1];
                    }
                    ToPcm16(floats, pcm);
                    packet = pcm;
                }
            }

            try
            {
                _send(packet, _sequence++);
            }
            catch (Exception ex)
            {
                Failed?.Invoke(ex);
                return;
            }
            Stats.Packets++;
        }
    }

    private static void ToPcm16(float[] source, byte[] destination)
    {
        for (var sample = 0; sample < Frames * 2; sample++)
        {
            var value = (short)Math.Clamp(MathF.Round(source[sample] * 32767f), -32768f, 32767f);
            var offset = sample * 2;
            destination[offset] = (byte)value;
            destination[offset + 1] = (byte)(value >> 8);
        }
    }

    public void Dispose()
    {
        _stop = true;
        if (_thread.IsAlive)
            _thread.Join(1500);
    }
}
