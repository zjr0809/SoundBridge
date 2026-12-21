#!/bin/sh
set -u

BASE="$(cd "$(dirname "$0")" && pwd)"
APP="$BASE/SoundBridge Receiver.app"
RESOURCES="$APP/Contents/Resources"
SUPPORT="$HOME/Library/Application Support/SoundBridgeReceiver"
RUNTIME_ROOT="$SUPPORT/runtime"
RUNTIME_ARCHIVE="$RESOURCES/runtime-macos-arm64.tar.gz"
JAVA="$RUNTIME_ROOT/jdk-21.0.13.1+2-jre/Contents/Home/bin/java"
JAR="$RESOURCES/SoundBridgeReceiver.jar"
LOG="$HOME/Library/Logs/SoundBridgeReceiver.log"

echo "SoundBridge Receiver 诊断启动"
echo "----------------------------------------"
echo "macOS：$(/usr/bin/sw_vers -productVersion)"
echo "CPU 架构：$(/usr/bin/uname -m)"
echo "程序位置：$APP"
echo

if [ ! -d "$APP" ]; then
    echo "错误：没有在当前文件夹中找到 SoundBridge Receiver.app"
    echo "请把本文件和 SoundBridge Receiver.app 放在同一个文件夹内。"
    echo
    printf "按回车键关闭..."
    read -r _
    exit 1
fi

echo "正在移除隔离属性..."
/usr/bin/xattr -dr com.apple.quarantine "$APP" 2>/dev/null || true

echo "正在修复启动权限..."
/bin/chmod +x "$APP/Contents/MacOS/SoundBridge"
/bin/chmod +x "$BASE/诊断并启动.command" 2>/dev/null || true

if [ ! -f "$JAR" ] || [ ! -f "$RUNTIME_ARCHIVE" ]; then
    echo "错误：app 内缺少 jar 或运行环境文件，请重新解压完整压缩包。"
    echo
    printf "按回车键关闭..."
    read -r _
    exit 1
fi

echo "正在检查内置运行环境..."
/bin/mkdir -p "$RUNTIME_ROOT"
LEGACY_RUNTIME="$SUPPORT/jdk-21.0.13.1+2-jre"
if [ -d "$LEGACY_RUNTIME" ] && [ ! -d "$RUNTIME_ROOT/jdk-21.0.13.1+2-jre" ]; then
    echo "发现旧版解压目录，正在移动到正确位置..."
    /bin/mv "$LEGACY_RUNTIME" "$RUNTIME_ROOT/"
fi
if [ ! -x "$JAVA" ]; then
    echo "首次运行，正在解压 Apple Silicon Java 运行环境，请稍候..."
    if ! /usr/bin/tar -xzf "$RUNTIME_ARCHIVE" -C "$RUNTIME_ROOT"; then
        echo "错误：运行环境解压失败。请检查磁盘空间后重新解压压缩包。"
        echo
        printf "按回车键关闭..."
        read -r _
        exit 1
    fi
fi

echo "正在修复运行环境权限..."
/bin/chmod -R u+rwX "$SUPPORT/runtime" 2>/dev/null || true
/bin/chmod u+x "$JAVA" 2>/dev/null || true

if [ ! -x "$JAVA" ]; then
    echo "错误：内置 Java 无法执行。"
    echo "文件：$JAVA"
    echo
    printf "按回车键关闭..."
    read -r _
    exit 1
fi

echo "Java 版本：$("$JAVA" -version 2>&1 | /usr/bin/head -n 1)"

/bin/mkdir -p "$HOME/Library/Logs"
echo "运行环境正常，正在打开接收窗口..."
echo "日志：$LOG"
echo

"$JAVA" \
    -Xms32m \
    -Xmx128m \
    -Dapple.awt.application.name="SoundBridge Receiver" \
    -Dapple.awt.application.appearance=system \
    -jar "$JAR" 2>&1 | /usr/bin/tee -a "$LOG"

STATUS=$?
echo
echo "接收端已退出，状态码：$STATUS"
echo "如果窗口没有出现，请把上面的输出截图发给开发者。"
printf "按回车键关闭..."
read -r _
