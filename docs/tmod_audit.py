"""Audit the decoded contents of an official ProjectZenith tML 2026.10 package."""
import io
import struct
import zlib
from pathlib import Path

from publication_contract import ROOT, check, dimensions, read, digest

PUBLISH = ("icon_workshop.png", "icon.png", "description_workshop.txt", "changelog.txt")


def take(stream, size):
    check(0 <= size <= 64 * 1024 * 1024, "Invalid entry length")
    data = stream.read(size)
    check(len(data) == size, "Truncated tmod")
    return data


def number(stream):
    return struct.unpack("<i", take(stream, 4))[0]


def string(stream):
    length = 0
    for shift in range(0, 35, 7):
        byte = take(stream, 1)[0]
        length |= (byte & 127) << shift
        if byte < 128:
            return take(stream, length).decode("utf-8")
    raise ValueError("Malformed string length")


def unpack(path, release):
    with path.open("rb") as stream:
        check(take(stream, 4) == b"TMOD", "Bad tmod header")
        check(string(stream) == release["loader"], "Different tModLoader version")
        take(stream, 276)
        size = number(stream)
        check(path.stat().st_size == size + stream.tell(), "Incorrect package length")
        check(string(stream) == "ProjectZenith" and string(stream) == release["version"],
              "Mod name or version mismatch")
        count = number(stream)
        check(0 < count < 4096, "Invalid file count")
        entries = [(string(stream), number(stream), number(stream)) for _ in range(count)]
        check(all(0 <= n <= 64 * 1024 * 1024 for _, n, _ in entries)
              and sum(n for _, n, _ in entries) < 1400 * 1024 * 1024, "Unexpected expanded size")
        result = {}
        for name, size, packed in entries:
            check(name not in result and size >= 0, "Duplicate or invalid entry " + name)
            data = take(stream, packed)
            if packed != size:
                decoder = zlib.decompressobj(-15)
                try:
                    data = decoder.decompress(data, size + 1)
                except zlib.error as exc:
                    raise ValueError("Damaged compressed entry " + name) from exc
                check(decoder.eof and not decoder.unused_data, "Invalid compressed entry " + name)
            check(len(data) == size, "Wrong size for " + name)
            # Atlas data exceeds 1 GiB in total. Validate each stream and keep
            # only the texture header and expanded size for the dimension pass.
            result[name] = (data[:12],len(data)) if name.endswith(".rawimg") else data
        check(not stream.read(1), "Unexpected trailing package data")
    return result


def audit(package, release, props, verify_publish_source=False):
    packed = unpack(package, release)
    direct = {"icon.png", "icon_small.png", "description.txt", "changelog.txt", "LICENSE"}
    raw = {"icon_workshop.rawimg": ROOT / "icon_workshop.png"}
    for folder in ("Art", "Buffs", "Common", "Items", "Localization", "Projectiles", "Keepsakes", "Music", "Relics", "Remnant", "Sounds"):
        for file in (ROOT / folder).rglob("*"):
            if not file.is_file():
                continue
            rel = file.relative_to(ROOT)
            if file.suffix == ".png":
                raw[rel.with_suffix(".rawimg").as_posix()] = file
            elif file.suffix in {".hjson", ".txt", ".bin", ".wav", ".ogg"}:
                direct.add(rel.as_posix())
    expected = direct | set(raw) | {"ProjectZenith.dll", "ProjectZenith.pdb", "Info"}
    check(expected == set(packed), "Package missing %s / unexpected %s" %
          (sorted(expected - set(packed)), sorted(set(packed) - expected)))
    for key in sorted(direct):
        check(packed[key] == (ROOT / key).read_bytes(), "Stale embedded " + key)
    check(packed["ProjectZenith.dll"].startswith(b"MZ") and packed["ProjectZenith.pdb"],
          "Missing assembly or debug symbols")
    for key, original in raw.items():
        w, h = dimensions(original)
        check(packed[key][0] == struct.pack("<III", 1, w, h)
              and packed[key][1] == 12 + w * h * 4, "Invalid raw image " + key)
    info = io.BytesIO(packed["Info"])
    values = {}
    while True:
        key = string(info)
        if not key:
            break
        if key in {"!hideCode", "!hideResources"}:
            continue
        if key == "sortAfter":
            # tML stores optional ordering as a sequence ending in an empty string.
            # It must match build.txt exactly. It does not require either mod.
            check(key not in values, "Duplicate load order")
            values[key] = list(iter(lambda: string(info), ""))
            continue
        check(key in {"author", "version", "displayName", "homepage", "description",
                      "modSource", "buildVersion"} and key not in values, "Unexpected Info key " + key)
        values[key] = string(info)
    check(not info.read(), "Trailing Info data")
    order = [name.strip() for name in props.get("sortAfter", "").split(",") if name.strip()]
    check(values.get("sortAfter", []) == order and bool(order) == ("sortAfter" in values),
          "Stale optional mod load order")
    for key in ("author", "version", "displayName", "homepage"):
        check(values[key] == props[key], "Stale metadata " + key)
    check(values["description"] == read("description.txt") and
          values["buildVersion"] == release["loader"], "Stale description or build version")
    check(values["modSource"].replace("\\", "/").endswith("/ProjectZenith"), "No source directory")
    print(f"PASS {len(packed)} entries, {len(raw)} textures, icons, notes, translations and licenses")
    if verify_publish_source:
        source = Path(values["modSource"])
        check(source.is_absolute() and source.is_dir(), "Build source unavailable on this host")
        for name in PUBLISH:
            check(digest(source / name) == digest(ROOT / name), "Wrong publish file " + name)
        print("PASS Workshop source files at recorded build location")
