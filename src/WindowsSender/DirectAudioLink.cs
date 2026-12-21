using System.Net;
using System.Net.Sockets;
using SoundBridge.Audio;

namespace SoundBridge;

internal enum LinkState
{
    Idle,
    Waiting,
    Connected,
    Streaming,
    Error,
}

internal sealed class DirectAudioLink : IDisposable
{
    private readonly object _gate = new();
    private readonly PcmRing _ring = new(LinkProtocol.SampleRate / 10);
    private CancellationTokenSource? _cts;
    private UdpClient? _udp;
    private LoopbackCapture? _capture;
    private AudioPacketPump? _pump;
    private Task? _runTask;
    private long _lastAckTicks;
    private long _startedTicks;
    private bool _audioStarted;
    private volatile bool _captureHealthy;

    public LinkState State { get; private set; } = LinkState.Idle;
    public string Detail { get; private set; } = "";
    public string Remote { get; private set; } = "";
    public PumpStats? Stats => _pump?.Stats;
    public int TargetFillMs => _pump?.TargetFillMs ?? 0;
    public string OutputDevice => _capture?.DeviceName ?? "";
    public event Action? Changed;

    public void Start(string address, int port)
    {
        Stop();
        if (!IPAddress.TryParse(address.Trim(), out var remote) || remote.AddressFamily != AddressFamily.InterNetwork)
            throw new ArgumentException("请输入 Mac 接收端显示的 IPv4 地址，例如 10.20.30.81。");
        if (port is < 1024 or > 65535)
            throw new ArgumentException("端口必须在 1024-65535 之间。");

        Remote = $"{remote}:{port}";
        var udp = new UdpClient(AddressFamily.InterNetwork);
        udp.Client.SendBufferSize = 512 * 1024;
        udp.Client.ReceiveBufferSize = 256 * 1024;
        udp.Connect(new IPEndPoint(remote, port));

        lock (_gate)
        {
            _udp = udp;
            _cts = new CancellationTokenSource();
            _startedTicks = Environment.TickCount64;
            _lastAckTicks = 0;
            _audioStarted = false;
            _captureHealthy = false;
            State = LinkState.Waiting;
            Detail = $"正在等待 {Remote} 的 Mac 接收端应答…";
            _runTask = Task.Run(() => RunAsync(_cts.Token));
        }
        Changed?.Invoke();
    }

    private async Task RunAsync(CancellationToken token)
    {
        var receive = ReceiveLoop(token);
        var hello = HelloLoop(token);
        await Task.WhenAll(receive, hello).ConfigureAwait(false);
    }

    private async Task HelloLoop(CancellationToken token)
    {
        long sequence = Random.Shared.Next(1, int.MaxValue);
        while (!token.IsCancellationRequested)
        {
            try
            {
                var packet = LinkProtocol.MakePacket(LinkProtocol.TypeHello, sequence++, ReadOnlySpan<byte>.Empty);
                lock (_gate)
                {
                    _udp?.Send(packet);
                }

                var now = Environment.TickCount64;
                if (_lastAckTicks == 0)
                {
                    if (now - _startedTicks > 4000 && State == LinkState.Waiting)
                    {
                        State = LinkState.Error;
                        Detail = "没有收到 Mac 应答。请检查 IP、Mac 防火墙，以及校园网是否禁止设备互访。";
                        Changed?.Invoke();
                    }
                }
                else if (now - _lastAckTicks > 3500 && State is LinkState.Streaming or LinkState.Connected)
                {
                    State = LinkState.Waiting;
                    Detail = "连接暂时中断，正在等待 Mac 应答…";
                    Changed?.Invoke();
                }
            }
            catch (Exception ex) when (!token.IsCancellationRequested)
            {
                State = LinkState.Error;
                Detail = $"网络发送失败：{ex.Message}";
                Changed?.Invoke();
            }
            await Task.Delay(500, token).ConfigureAwait(false);
        }
    }

    private async Task ReceiveLoop(CancellationToken token)
    {
        while (!token.IsCancellationRequested)
        {
            try
            {
                UdpClient udp;
                lock (_gate)
                {
                    if (_udp is null)
                        return;
                    udp = _udp;
                }
                var result = await udp.ReceiveAsync(token).ConfigureAwait(false);
                if (!LinkProtocol.IsAck(result.Buffer, out _))
                    continue;
                _lastAckTicks = Environment.TickCount64;
                if (!_audioStarted)
                {
                    lock (_gate)
                    {
                        if (_audioStarted)
                            continue;
                        _audioStarted = true;
                        StartAudioPipeline();
                    }
                }
                else if (_captureHealthy)
                {
                    State = LinkState.Streaming;
                    Detail = "直连正常，正在发送 Windows 系统声音";
                    Changed?.Invoke();
                }
            }
            catch (OperationCanceledException)
            {
                return;
            }
            catch (ObjectDisposedException)
            {
                return;
            }
            catch (Exception ex)
            {
                if (!token.IsCancellationRequested)
                {
                    State = LinkState.Error;
                    Detail = $"网络接收失败：{ex.Message}";
                    Changed?.Invoke();
                }
            }
        }
    }

    private void StartAudioPipeline()
    {
        _ring.Clear();
        _captureHealthy = true;
        _capture = new LoopbackCapture(_ring);
        _capture.Problem += message =>
        {
            _captureHealthy = false;
            State = LinkState.Error;
            Detail = "无法采集 Windows 默认输出声音：" + message;
            Changed?.Invoke();
        };
        _capture.Recovered += () =>
        {
            _captureHealthy = true;
            if (_lastAckTicks > 0)
            {
                State = LinkState.Streaming;
                Detail = "Windows 输出设备已恢复，继续发送系统声音";
                Changed?.Invoke();
            }
        };
        _pump = new AudioPacketPump(_ring, SendAudio);
        _pump.Failed += ex =>
        {
            State = LinkState.Error;
            Detail = $"音频发送线程失败：{ex.Message}";
            Changed?.Invoke();
        };
        _capture.Start();
        _pump.Start();
        State = LinkState.Connected;
        Detail = "Mac 已应答，正在启动系统声音采集…";
        Changed?.Invoke();
    }

    private void SendAudio(byte[] pcm, long sequence)
    {
        var packet = LinkProtocol.MakePacket(LinkProtocol.TypeAudio, sequence, pcm);
        lock (_gate)
        {
            _udp?.Send(packet);
        }
        if (State == LinkState.Connected)
        {
            State = LinkState.Streaming;
            Detail = "直连正常，正在发送 Windows 系统声音";
            Changed?.Invoke();
        }
    }

    public void Stop()
    {
        CancellationTokenSource? cts;
        UdpClient? udp;
        lock (_gate)
        {
            cts = _cts;
            udp = _udp;
            _cts = null;
            _udp = null;
        }

        try
        {
            if (udp is not null)
            {
                var stop = LinkProtocol.MakePacket(LinkProtocol.TypeStop, 0, ReadOnlySpan<byte>.Empty);
                udp.Send(stop);
                udp.Send(stop);
            }
        }
        catch
        {
        }
        cts?.Cancel();
        try { _runTask?.Wait(1000); } catch { }
        _pump?.Dispose();
        _capture?.Dispose();
        _pump = null;
        _capture = null;
        udp?.Dispose();
        cts?.Dispose();
        _runTask = null;
        _ring.Clear();
        _audioStarted = false;
        _captureHealthy = false;
        if (State != LinkState.Idle)
        {
            State = LinkState.Idle;
            Detail = "";
            Changed?.Invoke();
        }
    }

    public void Dispose() => Stop();
}
