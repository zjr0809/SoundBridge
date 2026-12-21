namespace SoundBridge;

internal sealed class MainForm : Form
{
    private static readonly Color Navy = Color.FromArgb(15, 31, 48);
    private static readonly Color Green = Color.FromArgb(20, 145, 105);
    private static readonly Color Slate = Color.FromArgb(77, 92, 110);
    private static readonly Color Background = Color.FromArgb(244, 247, 250);
    private static readonly Color Border = Color.FromArgb(218, 225, 233);

    private readonly SenderSettings _settings = SenderSettings.Load();
    private readonly DirectAudioLink _link = new();
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 300 };
    private readonly TextBox _address = new();
    private readonly NumericUpDown _port = new();
    private readonly Button _connect = new();
    private readonly Label _dot = new();
    private readonly Label _status = new();
    private readonly Label _detail = new();
    private readonly Label _device = new();
    private readonly Label _stats = new();
    private readonly ContextMenuStrip _trayMenu;
    private readonly NotifyIcon _tray;
    private readonly Icon _trayIcon;
    private bool _exitRequested;
    private bool _trayHintShown;

    public MainForm()
    {
        Text = "SoundBridge Sender · Windows 到 Mac 直连";
        ClientSize = new Size(660, 540);
        MinimumSize = new Size(620, 510);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Background;
        Font = new Font("Microsoft YaHei UI", 9.5f);
        BuildUi();
        _trayIcon = LoadTrayIcon();
        _trayMenu = new ContextMenuStrip();
        _trayMenu.Items.Add("显示 SoundBridge", null, (_, _) => ShowFromTray());
        _trayMenu.Items.Add(new ToolStripSeparator());
        _trayMenu.Items.Add("退出（停止音频）", null, (_, _) => ExitApplication());
        _tray = new NotifyIcon
        {
            Icon = _trayIcon,
            Text = "SoundBridge Sender",
            ContextMenuStrip = _trayMenu,
            Visible = true,
        };
        _tray.DoubleClick += (_, _) => ShowFromTray();
        _address.Text = _settings.LastAddress;
        _port.Value = Math.Clamp(_settings.Port, (int)_port.Minimum, (int)_port.Maximum);
        _link.Changed += () => PostToUi(RefreshStatus);
        _timer.Tick += (_, _) => RefreshStatus();
        _timer.Start();
        RefreshStatus();
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (!_exitRequested
            && e.CloseReason != CloseReason.WindowsShutDown
            && e.CloseReason != CloseReason.ApplicationExitCall)
        {
            e.Cancel = true;
            Hide();
            if (!_trayHintShown)
            {
                _trayHintShown = true;
                _tray.ShowBalloonTip(
                    3000,
                    "SoundBridge 仍在后台运行",
                    "音频连接不会断开。双击托盘图标可恢复窗口，右键可选择彻底退出。",
                    ToolTipIcon.Info);
            }
            return;
        }
        base.OnFormClosing(e);
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _timer.Stop();
        _link.Dispose();
        _tray.Visible = false;
        _tray.Dispose();
        _trayMenu.Dispose();
        _trayIcon.Dispose();
        base.OnFormClosed(e);
    }

    private static Icon LoadTrayIcon()
    {
        try
        {
            return Icon.ExtractAssociatedIcon(Application.ExecutablePath)
                ?? (Icon)SystemIcons.Application.Clone();
        }
        catch
        {
            return (Icon)SystemIcons.Application.Clone();
        }
    }

    private void ShowFromTray()
    {
        if (IsDisposed)
            return;
        Show();
        WindowState = FormWindowState.Normal;
        ShowInTaskbar = true;
        Activate();
        BringToFront();
    }

    private void ExitApplication()
    {
        _exitRequested = true;
        _tray.Visible = false;
        Close();
    }

    private void BuildUi()
    {
        var content = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(26, 20, 26, 18),
            BackColor = Background,
        };
        Controls.Add(content);

        var header = new Panel { Dock = DockStyle.Top, Height = 106, BackColor = Navy };
        header.Controls.Add(new Label
        {
            Text = "SoundBridge",
            AutoSize = true,
            Location = new Point(28, 18),
            ForeColor = Color.White,
            Font = new Font("Segoe UI Semibold", 22f, FontStyle.Bold),
        });
        header.Controls.Add(new Label
        {
            Text = "Windows 声音 · 局域网 UDP 直连 · 不依赖 AirPlay 与 mDNS",
            AutoSize = true,
            Location = new Point(30, 64),
            ForeColor = Color.FromArgb(185, 201, 216),
        });
        Controls.Add(header);
        header.BringToFront();

        var connectCard = Card(new Rectangle(0, 0, 608, 172));
        connectCard.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        content.Controls.Add(connectCard);
        connectCard.Controls.Add(SectionTitle("连接 Mac 接收端", 18, 14));
        connectCard.Controls.Add(Caption("Mac 软件会显示一个局域网 IPv4 地址，把它填到下面。", 18, 42));
        connectCard.Controls.Add(new Label
        {
            Text = "Mac IPv4 地址",
            AutoSize = true,
            Location = new Point(18, 78),
            ForeColor = Slate,
        });
        _address.SetBounds(18, 101, 330, 34);
        _address.Font = new Font("Consolas", 11f);
        _address.PlaceholderText = "例如 192.168.1.87";
        connectCard.Controls.Add(_address);

        connectCard.Controls.Add(new Label
        {
            Text = "端口",
            AutoSize = true,
            Location = new Point(368, 78),
            ForeColor = Slate,
        });
        _port.SetBounds(368, 101, 104, 34);
        _port.Minimum = 1024;
        _port.Maximum = 65535;
        _port.Value = LinkProtocol.DefaultPort;
        connectCard.Controls.Add(_port);

        _connect.Text = "连接";
        _connect.SetBounds(490, 99, 100, 38);
        _connect.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _connect.FlatStyle = FlatStyle.Flat;
        _connect.FlatAppearance.BorderSize = 0;
        _connect.BackColor = Green;
        _connect.ForeColor = Color.White;
        _connect.Font = new Font("Microsoft YaHei UI", 10f, FontStyle.Bold);
        _connect.Cursor = Cursors.Hand;
        _connect.Click += (_, _) => ToggleLink();
        connectCard.Controls.Add(_connect);

        var settingsCard = Card(new Rectangle(0, 186, 608, 112));
        settingsCard.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        content.Controls.Add(settingsCard);
        settingsCard.Controls.Add(SectionTitle("音频质量", 18, 14));
        settingsCard.Controls.Add(new Label
        {
            Text = "48 kHz  ·  16-bit  ·  Stereo  ·  PCM 无有损压缩",
            Location = new Point(18, 44),
            AutoSize = true,
            ForeColor = Slate,
        });
        settingsCard.Controls.Add(new Label
        {
            Text = "约 1.54 Mbps；5 ms 音频包（避免 IP 分片），Mac 端约 25 ms 预缓冲。",
            Location = new Point(18, 70),
            AutoSize = true,
            ForeColor = Color.FromArgb(115, 127, 140),
            Font = new Font("Microsoft YaHei UI", 8.8f),
        });

        var statusCard = Card(new Rectangle(0, 312, 608, 170));
        statusCard.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        content.Controls.Add(statusCard);
        _dot.AutoSize = true;
        _dot.Font = new Font("Segoe UI Symbol", 19f, FontStyle.Bold);
        _dot.Location = new Point(14, 14);
        _dot.Text = "●";
        _dot.ForeColor = Color.FromArgb(150, 159, 170);
        statusCard.Controls.Add(_dot);

        _status.AutoSize = true;
        _status.Font = new Font("Microsoft YaHei UI", 11.5f, FontStyle.Bold);
        _status.ForeColor = Navy;
        _status.Location = new Point(44, 12);
        _status.Text = "未连接";
        statusCard.Controls.Add(_status);

        _detail.SetBounds(45, 42, 540, 42);
        _detail.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        _detail.ForeColor = Slate;
        _detail.Text = "先在 Mac 上打开接收端，然后把显示的地址填到上方。";
        statusCard.Controls.Add(_detail);

        _device.AutoSize = true;
        _device.Location = new Point(18, 94);
        _device.ForeColor = Color.FromArgb(105, 118, 132);
        _device.Text = "Windows 输出设备：等待连接";
        statusCard.Controls.Add(_device);

        _stats.AutoSize = true;
        _stats.Location = new Point(18, 120);
        _stats.ForeColor = Color.FromArgb(105, 118, 132);
        _stats.Text = "数据包 0 · 静音包 0 · 欠载 0";
        statusCard.Controls.Add(_stats);
    }

    private static Panel Card(Rectangle bounds) => new()
    {
        Bounds = bounds,
        BackColor = Color.White,
        BorderStyle = BorderStyle.FixedSingle,
    };

    private static Label SectionTitle(string text, int left, int top) => new()
    {
        Text = text,
        AutoSize = true,
        Location = new Point(left, top),
        ForeColor = Navy,
        Font = new Font("Microsoft YaHei UI", 11f, FontStyle.Bold),
    };

    private static Label Caption(string text, int left, int top) => new()
    {
        Text = text,
        AutoSize = true,
        Location = new Point(left, top),
        ForeColor = Color.FromArgb(115, 127, 140),
    };

    private void ToggleLink()
    {
        if (_link.State != LinkState.Idle)
        {
            _link.Stop();
            RefreshStatus();
            return;
        }

        try
        {
            _settings.LastAddress = _address.Text.Trim();
            _settings.Port = (int)_port.Value;
            _settings.Save();
            _link.Start(_settings.LastAddress, _settings.Port);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "SoundBridge", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        RefreshStatus();
    }

    private void RefreshStatus()
    {
        if (IsDisposed)
            return;
        (_dot.ForeColor, _status.Text, _detail.Text) = _link.State switch
        {
            LinkState.Streaming => (
                Green,
                "正在发送到 Mac",
                $"已连接 {_link.Remote} · 在 Windows 上播放任意声音"),
            LinkState.Connected => (
                Color.FromArgb(224, 154, 39),
                "已连接，正在启动声音",
                _link.Detail),
            LinkState.Waiting => (
                Color.FromArgb(224, 154, 39),
                "正在等待 Mac 应答",
                _link.Detail),
            LinkState.Error => (
                Color.FromArgb(207, 91, 78),
                "连接失败",
                _link.Detail),
            _ => (
                Color.FromArgb(150, 159, 170),
                "未连接",
                "先在 Mac 上打开接收端，然后把显示的地址填到上方。"),
        };

        var active = _link.State != LinkState.Idle;
        _connect.Text = active ? "停止" : "连接";
        _connect.BackColor = active ? Color.FromArgb(89, 103, 118) : Green;
        _address.Enabled = !active;
        _port.Enabled = !active;
        _device.Text = string.IsNullOrWhiteSpace(_link.OutputDevice)
            ? "Windows 输出设备：等待连接"
            : "Windows 输出设备：" + _link.OutputDevice;
        var stats = _link.Stats;
        _stats.Text = stats is null
            ? "数据包 0 · 静音包 0 · 欠载 0"
            : $"数据包 {stats.Packets} · 缓冲 {_link.TargetFillMs} ms · 欠载 {stats.Underruns} · 最大抖动 {stats.MaxLateMs:F1} ms";
        UpdateTrayText();
    }

    private void UpdateTrayText()
    {
        var text = string.IsNullOrWhiteSpace(_link.Remote)
            ? "SoundBridge Sender - " + _status.Text
            : "SoundBridge Sender - " + _status.Text + " - " + _link.Remote;
        _tray.Text = text.Length > 63 ? text[..63] : text;
    }

    private void PostToUi(Action action)
    {
        if (IsDisposed || Disposing)
            return;
        if (InvokeRequired)
        {
            try { BeginInvoke(action); } catch (InvalidOperationException) { }
        }
        else
        {
            action();
        }
    }
}
