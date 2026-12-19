Import("env")

from pathlib import Path

def merge_firmware(source, target, env):
    build_dir = Path(env.subst("$BUILD_DIR"))

    images = [
        (0x1000, build_dir / "bootloader.bin"),
        (0x8000, build_dir / "partitions.bin"),
        (0x10000, build_dir / "firmware.bin")
    ]

    for offset, path in env.get("FLASH_EXTRA_IMAGES", []):
        address = int(offset, 0) if isinstance(offset, str) else int(offset)

        if address not in [item[0] for item in images]:
            images.append(
                (address, Path(env.subst(path)))
            )

    flash = bytearray(b"\xff" * (4 * 1024 * 1024))

    for offset, path in images:
        data = path.read_bytes()

        if offset + len(data) > len(flash):
            raise RuntimeError("Image exceeds flash capacity")

        flash[offset:offset + len(data)] = data

        print(f"Added {path.name} at {hex(offset)}")

    output = build_dir / "firmware.merged.bin"
    output.write_bytes(flash)

    print(f"Merged firmware created: {output}")

env.AddPostAction(
    "$BUILD_DIR/${PROGNAME}.bin",
    merge_firmware
)