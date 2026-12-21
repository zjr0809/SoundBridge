<p align="center">
  <img src="assets/social-preview.png" width="100%" alt="SoundBridge - Windows 11 to Apple Silicon Mac low-latency audio">
</p>

<h1 align="center">SoundBridge</h1>

<p align="center">把 Windows 系统声音低延迟、无损地发送到同一局域网中的 Apple Silicon Mac。</p>

> [!IMPORTANT]
> **这是一个编程新手作品，难免存在 bug，请多包涵。**  
> 如果你遇到连接失败、爆音、系统兼容或界面问题，欢迎提交 Issue，并附上系统版本和复现步骤。我会持续学习和改进。

SoundBridge 是一个不依赖 AirPlay、Bonjour、iTunes 或虚拟声卡的实时音频项目。Windows
端通过 WASAPI Loopback 采集默认扬声器声音，Mac 端通过 Java Sound/CoreAudio 播放。

> 当前发布包未做 Apple/Windows 商业代码签名。macOS 首次启动请右键应用并选择“打开”。

## 功能

- Windows 11 x64 自包含发送端，无需安装 .NET。
- Apple Silicon（M1/M2/M3/M4）Mac 接收端，包内自带 ARM64 Java 21 运行环境。
- 48 kHz、16-bit、双声道 PCM；约 1.54 Mbps，无有损编码。
- 5 ms 音频包，低于常见 1500 字节 MTU，避免 IP 分片。
- Windows 自适应发送缓冲：约 15–40 ms。
- Mac 端 25 ms 预缓冲、按序号重排、短时丢包跳过和断线重新同步。
- 关闭窗口后进入后台：Windows 驻留通知区域，Mac 驻留菜单栏，音频不断开。
- 不访问互联网、不包含遥测，也不需要任何 API Key。

## 工作方式

```text
Windows 默认扬声器
        │ WASAPI Loopback
        ▼
WASAPI 浮动点数 PCM
        │ 重采样与 16-bit 量化
        ▼
48 kHz / 16-bit / Stereo
        │ 自适应 PcmRing
        ▼
5 ms UDP 音频包 ───── 局域网 ─────> Mac DatagramSocket
                                           │
                                           ▼
                                     序号抖动缓冲
                                           │
                                           ▼
                                   CoreAudio / 扬声器
```

连接采用 `HELLO → ACK → AUDIO → STOP` 四个包类型。详细字段见
[docs/protocol.md](docs/protocol.md)，架构见 [docs/architecture.md](docs/architecture.md)。

## 下载和使用

### 1. Mac 接收端

1. 解压 `SoundBridge-Mac-Receiver-1.5-arm64.zip`。
2. 右键 `SoundBridge Receiver.app`，选择“打开”。
3. 如果双击没有反应，右键 `诊断并启动.command` 并选择“打开”。
4. 允许 macOS 防火墙中的传入连接。
5. 记录窗口显示的局域网 IPv4 地址，端口为 `47832`。

### 2. Windows 发送端

1. 解压 `SoundBridge-Windows-Sender-1.5-win-x64.zip`。
2. 运行 `SoundBridgeSender.exe`。
3. 输入 Mac 显示的 IPv4 地址，端口保持 `47832`。
4. 点击“连接”；状态显示“正在发送到 Mac”后播放任意声音。

点击窗口关闭按钮不会停止音频：Windows 会隐藏到通知区域，Mac 会隐藏到菜单栏。
双击托盘/菜单栏图标恢复窗口；右键菜单中的“退出”才会停止音频并结束进程。

> 如果提示“没有收到 Mac 应答”，通常是两台设备不在同一可互访网段，或校园网
> 开启了客户端隔离。把两台电脑同时连接到手机热点可快速排除校园网策略。

## 延迟和音质

| 项目 | 设计值 |
|---|---:|
| 采样格式 | 48 kHz / 16-bit / Stereo PCM |
| 码率 | 约 1.54 Mbps |
| 音频包 | 5 ms |
| Windows 自适应缓冲 | 约 15–40 ms |
| Mac 预缓冲 | 25 ms |
| Mac 声卡缓冲 | 最大约 40 ms |
| 理想理论下限 | 约 40–50 ms |
| 普通局域网预期 | 约 45–90 ms |

实际延迟取决于 Wi-Fi 路由、访问点负载、Windows 驱动和 Mac 输出设备。该项目没有
使用 PTP，因此这里给出的是设计范围，而不是硬实时保证。

## 稳定性设计

- 发送线程使用绝对截止时间，不累积 `Sleep` 误差。
- 网络干净时降低缓冲；出现欠载时逐步提高缓冲。
- 重采样前后使用环形缓冲区，隔离 WASAPI 的突发交付。
- 默认输出设备切换后自动重建采集会话。
- Windows 重连使用新的 UDP 端口时，Mac 自动清空旧序号。
- 缺少一个包时最多等待 14 ms，之后跳到下一个可用包，避免整条流卡住。

## 隐私

- 没有账户、登录、遥测、分析 SDK 或广告。
- 不上传录音，不请求麦克风权限。
- 不使用任何 API Key、Token 或 GitHub Secret。
- 设置和日志只保存在本机用户目录。

详细说明见 [docs/privacy.md](docs/privacy.md)。

## 从源码构建

### Windows

要求：.NET 8 SDK、Windows 10/11。

```powershell
./scripts/build_windows.ps1
```

### macOS 源码

要求：JDK 21、Python 3、Apple Silicon Mac 或可交叉打包的构建机。

```sh
./scripts/build_macos.sh
```

构建脚本会下载 Eclipse Temurin JRE 21，校验 SHA-256，编译 Java 接收端并生成
带 Unix 执行权限的 macOS zip。

## 项目结构

```text
assets/                   Logo 与 Windows/macOS 图标
docs/                     架构、协议、隐私和故障排查
packaging/macos/          .app 模板与启动/诊断脚本
packaging/windows/        发布版说明和第三方声明
scripts/                  下载、构建、打包、图标生成
src/WindowsSender/        C# / .NET 8 WASAPI 发送端
src/MacReceiver/          Java 21 Swing/CoreAudio 接收端
.github/workflows/        无密钥的公开 CI 构建
```

## 已知限制

- Mac 包只支持 Apple Silicon，不支持 Intel Mac。
- 协议没有加密和身份验证，只应在可信局域网使用。
- 网络层必须允许两台设备直接交换 UDP 数据。
- 没有丢包重传和前向纠错；这是实时低延迟场景的取舍。
- 不是 24-bit Hi-Res 链路。

## 第三方组件

- NAudio 2.2.1（MIT）
- Eclipse Temurin JRE 21（GPLv2 with Classpath Exception）

各发布包附带完整第三方声明。

## License

项目代码使用 [MIT License](LICENSE)。第三方组件仍遵循各自许可证。

## Contributors

项目创建者与贡献者名单见 [CONTRIBUTORS.md](CONTRIBUTORS.md)。
