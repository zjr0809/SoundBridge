from pathlib import Path
import argparse
import hashlib
import os
import urllib.request


JRE_URL = (
    "https://github.com/adoptium/temurin21-binaries/releases/download/"
    "jdk-21.0.13.1%2B2/"
    "OpenJDK21U-jre_aarch64_mac_hotspot_21.0.13.1_2.tar.gz"
)
JRE_SHA256 = "848feb1906c7de79de4f8391636042193fbd46eff86e26299506c4656f62c260"


def sha256(path: Path) -> str:
    digest = hashlib.sha256()
    with path.open("rb") as source:
        while chunk := source.read(1024 * 1024):
            digest.update(chunk)
    return digest.hexdigest()


def main() -> None:
    parser = argparse.ArgumentParser(description="Download and verify the Apple Silicon JRE")
    parser.add_argument(
        "--output",
        type=Path,
        default=Path(__file__).resolve().parents[1]
        / "packaging"
        / "macos"
        / "SoundBridge Receiver.app"
        / "Contents"
        / "Resources"
        / "runtime-macos-arm64.tar.gz",
    )
    args = parser.parse_args()
    output = args.output.resolve()

    if output.is_file() and sha256(output) == JRE_SHA256:
        print(f"JRE already verified: {output}")
        return

    output.parent.mkdir(parents=True, exist_ok=True)
    temporary = output.with_suffix(output.suffix + ".download")
    request = urllib.request.Request(JRE_URL, headers={"User-Agent": "SoundBridge-Builder/1.5"})
    print(f"Downloading Apple Silicon JRE 21 to {output}")
    with urllib.request.urlopen(request, timeout=60) as response, temporary.open("wb") as target:
        while chunk := response.read(1024 * 1024):
            target.write(chunk)

    actual = sha256(temporary)
    if actual != JRE_SHA256:
        temporary.unlink(missing_ok=True)
        raise SystemExit(f"JRE checksum mismatch: {actual}")
    os.replace(temporary, output)
    print(f"JRE SHA-256 verified: {JRE_SHA256}")


if __name__ == "__main__":
    main()
