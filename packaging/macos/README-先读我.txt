SoundBridge Receiver 1.5（Apple Silicon / M1）
================================================

这个压缩包是给 MacBook 用的，Windows 电脑不能用。

一、从 U 盘拷到 Mac
--------------------
请先把整个压缩包拷到 Mac，再用 macOS 自带的“归档实用工具”双击解压。
解压后会看到“SoundBridge Receiver.app”。不要单独把 app 里的文件拖出来。

二、第一次启动
--------------
1. 因为软件没有 Apple 商业签名，第一次请右键点击
   “SoundBridge Receiver.app” -> 打开 -> 再点“打开”。
2. 首次启动会把自带 Java 运行环境解压到：
   ~/Library/Application Support/SoundBridgeReceiver
   因此可能需要等待 5-15 秒，属于正常现象。
3. macOS 询问“是否允许传入网络连接”时，选择“允许”。

如果 macOS 提示“Apple 无法验证”且没有“打开”按钮，打开“终端”，执行：

  xattr -dr com.apple.quarantine "/你的解压目录/SoundBridge Receiver.app"
  open "/你的解压目录/SoundBridge Receiver.app"

如果双击 app 完全没反应，请右键点击同一文件夹中的
“诊断并启动.command” -> 打开。它会在终端里显示启动过程和具体错误，
并自动修复隔离属性、执行权限和内置运行环境。

三、连接 Windows
----------------
1. Mac 软件打开后会显示本机 IPv4 地址，例如 192.168.1.87。
2. 在 Windows 上打开 SoundBridge Sender。
3. 输入 Mac 显示的 IPv4 地址，端口保持 47832。
4. 点击“连接”。状态显示“正在发送到 Mac”后，在 Windows 上播放音乐或视频。

后台运行
--------
点击 Mac 窗口左上角的红色关闭按钮后，窗口会隐藏到菜单栏，接收和播放继续。
点击菜单栏中的 SoundBridge 图标可恢复窗口；在图标菜单中选择“退出”才会真正
停止音频并退出程序。

四、校园网
----------
本软件不再依赖 AirPlay 或 Bonjour，可以绕过只屏蔽 mDNS 的校园网。
但是，如果学校禁止同一 Wi-Fi 内设备互相发送 UDP 数据，软件仍然无法连接，
此时 Windows 端会显示“没有收到 Mac 应答”。这种情况只能换手机热点、独立
路由器，或使用 U 盘/网线等其他连接方式。

五、防火墙
----------
Mac：系统设置 -> 网络 -> 防火墙 -> 选项，允许“SoundBridge”或 java 接收传入连接。
Windows：首次运行时如果防火墙询问，允许“专用网络”即可。

六、音质和延迟
--------------
48 kHz / 16-bit / 双声道 PCM，无有损压缩，约 1.54 Mbps。
Windows 每 5 ms 发送一个音频包，避免超过网络 MTU 而被 IP 分片。
Windows 发送缓冲会根据网络状态在约 15–40 ms 之间自动调整；Mac 端保留
约 25 ms 预缓冲和 40 ms 声卡缓冲。正常局域网预期延迟约 45–90 ms。
实际端到端延迟还取决于 Wi-Fi 路由和两台电脑的音频设备。

七、卸载
--------
退出程序，把 app 移到废纸篓，并删除：
  ~/Library/Application Support/SoundBridgeReceiver

本软件不是 Apple 官方软件，与 Apple Inc. 无隶属关系。
