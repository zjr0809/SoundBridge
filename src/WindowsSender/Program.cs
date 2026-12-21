using System.Net;
using System.Net.Sockets;

namespace SoundBridge;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        if (args.Length >= 4 && args[0] == "--selftest")
        {
            SelfTestAsync(args[1], int.Parse(args[2]), int.Parse(args[3])).GetAwaiter().GetResult();
            return;
        }
        if (args.Length >= 4 && args[0] == "--capture-test")
        {
            CaptureTest(args[1], int.Parse(args[2]), int.Parse(args[3]));
            return;
        }

        using var mutex = new Mutex(true, "SoundBridge.Sender.SingleInstance", out var first);
        if (!first)
        {
            MessageBox.Show("SoundBridge Sender 已经在运行。", "SoundBridge",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        ApplicationConfiguration.Initialize();
        Application.Run(new MainForm());
    }

    private static async Task SelfTestAsync(string target, int port, int seconds)
    {
        using var udp = new UdpClient(AddressFamily.InterNetwork);
        udp.Connect(IPAddress.Parse(target), port);
        udp.Client.ReceiveTimeout = 3000;
        var sequence = 1000L;
        var hello = LinkProtocol.MakePacket(LinkProtocol.TypeHello, sequence, ReadOnlySpan<byte>.Empty);
        udp.Send(hello);
        using var ackCts = new CancellationTokenSource(3000);
        try
        {
            var reply = await udp.ReceiveAsync(ackCts.Token);
            Console.WriteLine($"ACK {reply.Buffer.Length}");
        }
        catch (OperationCanceledException)
        {
            Console.WriteLine("NO_ACK");
            Environment.ExitCode = 2;
            return;
        }

        var phase = 0.0;
        var packet = new byte[LinkProtocol.FramesPerPacket * LinkProtocol.Channels * sizeof(short)];
        var deadline = DateTime.UtcNow;
        var packetCount = seconds * LinkProtocol.PacketsPerSecond;
        for (var packetIndex = 0; packetIndex < packetCount; packetIndex++)
        {
            for (var frame = 0; frame < LinkProtocol.FramesPerPacket; frame++)
            {
                var sample = (short)(Math.Sin(phase) * 6000.0);
                phase += 2.0 * Math.PI * 440.0 / LinkProtocol.SampleRate;
                var offset = frame * 4;
                BitConverter.TryWriteBytes(packet.AsSpan(offset, 2), sample);
                BitConverter.TryWriteBytes(packet.AsSpan(offset + 2, 2), sample);
            }
            var wire = LinkProtocol.MakePacket(LinkProtocol.TypeAudio, ++sequence, packet);
            udp.Send(wire);
            deadline = deadline.AddMilliseconds(1000.0 / LinkProtocol.PacketsPerSecond);
            var delay = deadline - DateTime.UtcNow;
            if (delay > TimeSpan.Zero)
                await Task.Delay(delay);
        }
        udp.Send(LinkProtocol.MakePacket(LinkProtocol.TypeStop, ++sequence, ReadOnlySpan<byte>.Empty));
        Console.WriteLine($"SENT {packetCount}");
    }

    private static void CaptureTest(string target, int port, int seconds)
    {
        using var link = new DirectAudioLink();
        link.Start(target, port);
        Thread.Sleep(seconds * 1000);
        var stats = link.Stats;
        Console.WriteLine(
            $"STATE {link.State} DEVICE {link.OutputDevice} "
            + (stats is null
                ? "NO_STATS"
                : $"PACKETS {stats.Packets} SILENCE {stats.SilencePackets} UNDERRUNS {stats.Underruns}"));
    }
}
