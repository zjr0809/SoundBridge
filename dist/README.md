# Release assets

生成后的发布文件不应作为 Git 源文件提交。请把以下文件上传到 GitHub Releases：

- `SoundBridge-Windows-Sender-1.5-win-x64.zip`
- `SoundBridge-Mac-Receiver-1.5-arm64.zip`
- `SHA256SUMS.txt`

`scripts/build_windows.ps1` 和 `scripts/build_macos.sh` 会把发布文件写入本目录。
