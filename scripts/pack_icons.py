from pathlib import Path
import struct
import sys


def read_png(directory: Path, size: int) -> bytes:
    path = directory / f"icon-{size}.png"
    if not path.is_file():
        raise FileNotFoundError(path)
    return path.read_bytes()


def write_ico(directory: Path, target: Path) -> None:
    sizes = [16, 32, 48, 64, 128, 256]
    images = [read_png(directory, size) for size in sizes]
    header_size = 6 + 16 * len(images)
    offset = header_size
    entries = []
    for size, image in zip(sizes, images):
        width = 0 if size == 256 else size
        height = 0 if size == 256 else size
        entries.append(
            struct.pack("<BBBBHHII", width, height, 0, 0, 1, 32, len(image), offset)
        )
        offset += len(image)
    target.write_bytes(struct.pack("<HHH", 0, 1, len(images)) + b"".join(entries) + b"".join(images))


def write_icns(directory: Path, target: Path) -> None:
    chunks = [
        ("icp4", read_png(directory, 16)),
        ("icp5", read_png(directory, 32)),
        ("icp6", read_png(directory, 64)),
        ("ic07", read_png(directory, 128)),
        ("ic08", read_png(directory, 256)),
        ("ic09", read_png(directory, 512)),
        ("ic10", read_png(directory, 1024)),
        ("ic11", read_png(directory, 32)),
        ("ic12", read_png(directory, 64)),
        ("ic13", read_png(directory, 256)),
        ("ic14", read_png(directory, 512)),
    ]
    payload = b"".join(kind.encode("ascii") + struct.pack(">I", len(data) + 8) + data for kind, data in chunks)
    target.write_bytes(b"icns" + struct.pack(">I", len(payload) + 8) + payload)


def main() -> None:
    source = Path(sys.argv[1]).resolve()
    assets = Path(sys.argv[2]).resolve()
    write_ico(source, assets / "soundbridge.ico")
    write_icns(source, assets / "SoundBridge.icns")


if __name__ == "__main__":
    main()
