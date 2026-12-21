# SoundBridge v1.5.0

SoundBridge 是一个从 Windows 11 向 Apple Silicon Mac 直接发送系统声音的开源小工具。它使用局域网 UDP 直连，不依赖 AirPlay、Bonjour、iTunes 或虚拟声卡。

> **这是一个编程新手作品，难免存在 bug，请多包涵。**  
> 遇到问题欢迎提交 Issue，并尽量附上 Windows/macOS 版本、网络环境和复现步骤。

## 本版亮点

- Windows 11 x64 自包含发送端，无需安装 .NET。
- Apple Silicon Mac 接收端，包内自带 ARM64 Java 21。
- 48 kHz / 16-bit / Stereo PCM，约 1.54 Mbps，无有损编码。
- 5 ms 音频包，避免常见网络 MTU 下的 IP 分片。
- Windows 自适应发送缓冲约 15–40 ms。
- 关闭窗口后进入后台：Windows 隐藏到通知区域，Mac 隐藏到菜单栏，音频不断开。
- 新 Logo、Windows ICO 和 macOS ICNS 图标。
- 无遥测、无账户、无 API Key，不向互联网上传音频。

## 下载

- `SoundBridge-Windows-Sender-1.5-win-x64.zip`：Windows 11 发送端。
- `SoundBridge-Mac-Receiver-1.5-arm64.zip`：M1/M2/M3/M4 Mac 接收端。
- `SHA256SUMS.txt`：发布文件校验值。

## 首次使用

1. 先启动 Mac 接收端并允许防火墙连接，记下窗口显示的 IPv4 地址。
2. 启动 Windows 发送端，输入 Mac 地址，端口保持 `47832`。
3. 点击“连接”，然后播放任意系统声音。
4. 点击窗口关闭按钮会把程序隐藏到托盘/菜单栏，音频继续运行；只有“退出”才会停止。

## 已知限制

- 校园网或其他局域网如果开启客户端隔离，设备间 UDP 直连会被阻断。
- 当前 Mac 包仅支持 Apple Silicon。
- 协议尚未加密，只适合可信局域网。
- 项目由编程新手维护，兼容性和异常恢复仍在持续改进。

完整说明和源码见项目主页。
