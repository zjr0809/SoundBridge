from pathlib import Path
import argparse
import hashlib
import shutil
import zipfile


ROOT = Path(__file__).resolve().parents[1]
APP_NAME = "SoundBridge Receiver.app"
EXECUTABLES = {
    f"{APP_NAME}/Contents/MacOS/SoundBridge",
    "启动接收端.command",
    "诊断并启动.command",
}


def digest(path: Path) -> str:
    value = hashlib.sha256()
    with path.open("rb") as source:
        while chunk := source.read(1024 * 1024):
            value.update(chunk)
    return value.hexdigest()


def add_entry(archive: zipfile.ZipFile, path: Path, relative: str) -> None:
    if path.is_dir():
        info = zipfile.ZipInfo(relative.rstrip("/") + "/")
        info.create_system = 3
        info.external_attr = (0o40755 << 16) | 0x10
        info.compress_type = zipfile.ZIP_DEFLATED
        archive.writestr(info, b"")
        for child in sorted(path.iterdir(), key=lambda item: item.name.casefold()):
            add_entry(archive, child, relative.rstrip("/") + "/" + child.name)
        return

    info = zipfile.ZipInfo.from_file(path, relative)
    info.create_system = 3
    info.external_attr = (0o755 if relative in EXECUTABLES else 0o644) << 16
    info.compress_type = zipfile.ZIP_DEFLATED
    with path.open("rb") as source, archive.open(info, "w") as target:
        while chunk := source.read(1024 * 1024):
            target.write(chunk)


def main() -> None:
    parser = argparse.ArgumentParser(description="Build the Apple Silicon receiver zip")
    parser.add_argument("--jar", type=Path, default=ROOT / "build" / "SoundBridgeReceiver.jar")
    parser.add_argument(
        "--runtime",
        type=Path,
        default=ROOT
        / "packaging"
        / "macos"
        / APP_NAME
        / "Contents"
        / "Resources"
        / "runtime-macos-arm64.tar.gz",
    )
    parser.add_argument(
        "--output",
        type=Path,
        default=ROOT / "dist" / "SoundBridge-Mac-Receiver-1.5-arm64.zip",
    )
    args = parser.parse_args()
    jar = args.jar.resolve()
    runtime = args.runtime.resolve()
    if not jar.is_file():
        raise SystemExit(f"Receiver JAR not found: {jar}")
    if not runtime.is_file():
        raise SystemExit(f"macOS JRE archive not found: {runtime}")

    package_root = ROOT / "build" / "macos-package"
    if package_root.exists():
        shutil.rmtree(package_root)
    shutil.copytree(ROOT / "packaging" / "macos", package_root)

    resources = package_root / APP_NAME / "Contents" / "Resources"
    resources.mkdir(parents=True, exist_ok=True)
    shutil.copy2(jar, resources / "SoundBridgeReceiver.jar")
    shutil.copy2(runtime, resources / "runtime-macos-arm64.tar.gz")
    shutil.copy2(ROOT / "assets" / "SoundBridge.icns", resources / "SoundBridge.icns")

    for relative in EXECUTABLES:
        path = package_root / relative
        if path.is_file():
            path.chmod(path.stat().st_mode | 0o755)

    checksum_targets = [
        "SoundBridge Receiver.app/Contents/Resources/runtime-macos-arm64.tar.gz",
        "SoundBridge Receiver.app/Contents/Resources/SoundBridgeReceiver.jar",
        "SoundBridge Receiver.app/Contents/Resources/SoundBridge.icns",
        "SoundBridge Receiver.app/Contents/MacOS/SoundBridge",
    ]
    checksum_lines = []
    for relative in checksum_targets:
        checksum_lines.append(f"{digest(package_root / relative)}  {relative}")
    (package_root / "SHA256SUMS.txt").write_text("\n".join(checksum_lines) + "\n", encoding="utf-8")

    output = args.output.resolve()
    output.parent.mkdir(parents=True, exist_ok=True)
    with zipfile.ZipFile(output, "w", compression=zipfile.ZIP_DEFLATED, compresslevel=6) as archive:
        for entry in sorted(package_root.iterdir(), key=lambda item: item.name.casefold()):
            add_entry(archive, entry, entry.name)
    print(f"{output} ({output.stat().st_size} bytes)")


if __name__ == "__main__":
    main()
