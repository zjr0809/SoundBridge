SoundBridge Sender 1.5（Windows 11 x64，兼容 Windows 10）
============================================

用途
----
把 Windows 当前默认播放设备的全部声音，直接通过局域网 UDP 发送到
同一网络下的 Mac。不要依赖 AirPlay、Bonjour 或 iTunes。

使用步骤
--------
1. 先把 SoundBridge-Mac-Receiver-1.5-arm64.zip 拷到 Mac，按 Mac 包里的说明启动。
2. Mac 软件会显示一个 IPv4 地址，例如 192.168.1.87。
3. 双击 SoundBridgeSender.exe。
4. 输入 Mac 显示的 IPv4 地址，端口保持 47832，点击“连接”。
5. 状态变为“正在发送到 Mac”后，在 Windows 上播放音乐或视频。

后台运行
--------
点击窗口右上角的“×”只会隐藏窗口，采集和发送继续在后台运行。
双击 Windows 通知区域里的 SoundBridge 图标恢复窗口；右键图标选择
“退出（停止音频）”才会真正停止并退出。

音质和延迟
----------
48 kHz / 16-bit / Stereo PCM，无有损压缩，约 1.54 Mbps。
Windows 每 5 ms 发送一个音频包，避免超过网络 MTU 而被 IP 分片。
发送缓冲会根据网络状态自动在约 15–40 ms 之间调整；Mac 保留约
25 ms 预缓冲和 40 ms 声卡缓冲。正常局域网预期延迟约 45–90 ms。

连不上时
--------
- Windows 显示“没有收到 Mac 应答”：
  确认 Mac 接收端正在运行、IP 地址填写正确、端口都是 47832。
- 检查 Mac 防火墙，允许 java 或 SoundBridge 接收传入连接。
- 校园网如果禁止同一 Wi-Fi 内设备互发 UDP，直连也无法工作。
  此时可改用手机热点，让 Windows 和 Mac 同时连接热点，再重试。
- 本软件只处理局域网音频，不上传录音，不需要互联网。

本程序未做商业数字签名，Windows SmartScreen 提示时选择
“更多信息” -> “仍要运行”。
