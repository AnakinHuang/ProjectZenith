"""Project Zenith publication checks. These inspect files, not a running game."""
import hashlib
import json
import re
import struct
import xml.etree.ElementTree as ET
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
REPOSITORY = "https://github.com/AnakinHuang/ProjectZenith"
COLLECTION = "3850056975"
SIBLINGS = {
    "MovementSpeedLimiter": ("movement_speed_limiter", "3849511589"),
    "LiveModConfig": ("live_mod_config", "3850561384"),
    "OpacityTransparencyController": ("opacity_transparency_controller", "3850014669"),
    "SummonBuffManager": ("summon_buff_manager", "3854022157"),
    "EquipmentVanitySwitch": ("equipment_vanity_switch", "3854015368"),
}


def check(condition, message):
    if not condition:
        raise ValueError(message)


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def read(name):
    value = (ROOT / name).read_text(encoding="utf-8")
    check(not value.startswith("\ufeff"), f"Unexpected BOM in {name}")
    return value


def dimensions(path):
    with path.open("rb") as image:
        header = image.read(24)
    check(header[:8] == b"\x89PNG\r\n\x1a\n", f"Invalid PNG header in {path}")
    return struct.unpack(">II", header[16:24])


def bbcode(value):
    stack = []
    for end, key in re.findall(r"\[(/?)([\w*]+)(?:=[^\]]+)?\]", value):
        if end:
            check(stack and stack.pop() == key, f"Unexpected [/{key}]")
        elif key == "*":
            check(stack and stack[-1] == "list", "List item outside list")
        else:
            stack.append(key)
    check(not stack, f"Unclosed tags {stack}")
    check(len(value.replace("\n", "\r\n").encode("utf-8")) < 8000, "Workshop copy exceeds series budget")


def links():
    count = 0
    for doc in [*ROOT.glob("*.md"), *(ROOT / "docs").rglob("*.md")]:
        value = read(doc)
        refs = re.findall(r'\]\(([^)]+)\)|(?:src|srcset|href)="([^"]+)"', value)
        for md, html in refs:
            ref = md or html
            if ref.startswith(REPOSITORY + "/blob/main/"):
                ref = ref.split("/blob/main/", 1)[1]
                parent = ROOT
            elif ref.startswith(("https://", "http://")):
                continue
            else:
                parent = doc.parent
            rel, _, anchor = ref.partition("#")
            target = (parent / rel).resolve() if rel else doc
            check(ROOT in target.parents and target.is_file(), f"Broken link in {doc.name}: {ref}")
            if anchor:
                check(f'id="{anchor}"' in read(target), f"Missing anchor {ref}")
            count += 1
    return count


def publication(version):
    md, workshop = read("README.md"), read("description_workshop.txt")
    check(f"version-v{version}-" in md, "Version badge")
    check(re.findall(r"(?m)^\[h1\](.*?)\[/h1\]$", workshop) == [
        "Project Zenith", "🇨🇳 天顶计划"], "Workshop titles")
    bbcode(workshop)
    for local in re.findall(re.escape(REPOSITORY) + r"/blob/main/([^\]]+)\]", workshop):
        check((ROOT / local).is_file(), f"Missing Workshop target {local}")
    positions = []
    for name, (slug, workshop_id) in SIBLINGS.items():
        row = next((item for item in re.findall(r"<li>.*?</li>", md, re.S)
                    if f'docs/assets/{slug}/icon/small.png' in item), None)
        check(row and 'width="30" height="30"' in row, f"Sibling icon {name}")
        positions.append(md.index(row))
        for token in ["github.com/AnakinHuang/" + name, "?id=" + workshop_id]:
            check(token in row and token in workshop, f"Missing link {token}")
    check(positions == sorted(positions), "Collection order")
    check(all("?id=" + COLLECTION in s for s in (md, workshop)), "Collection links")
    notes = read("RELEASE_NOTES.md")
    changelog = read("CHANGELOG.md")
    plain = read("docs/releases/changelog.txt")
    check(f"## {version} - " in changelog and plain.startswith(f"v{version} - ")
          and f" v{version} - " in notes.splitlines()[0], "Release titles")
    front = notes.split("## 🛠️ Stability")[0]
    bullets = [re.findall(r"(?m)^- .+$", s) for s in (front, changelog, plain)]
    en, _, zh = front.partition("## 🇨🇳 中文更新日志")
    check(en.count("\n- ") == zh.count("\n- ") > 0, "English and Chinese bullet counts")
    check(bullets[0] == bullets[1] == bullets[2], "Release notes and both changelogs differ")
    for t in [md, workshop, changelog, plain, notes]:
        check(not any(c in t for c in "—–→←·×‘’“”"), "Use series typography")
        check(not re.search(r"Fargo\s*灵魂|\d+\s*刻|\bTBD\b|\bTODO\b", t), "Review terminology")
    print(f"PASS {links()} local references, five siblings, bilingual release and Workshop text")


def artwork(version):
    assets = ROOT / "docs/assets"
    manifest = json.loads(read("docs/assets/manifest.json"))
    actual = {p.relative_to(assets).as_posix(): digest(p)
              for p in assets.rglob("*") if p.suffix in {".png", ".svg", ".gif"}}
    check(actual == manifest, "Artwork manifest drift")
    brand = assets / "project_zenith"
    for path, side in [("icon.png", 80), ("icon_workshop.png", 512)]:
        alt = "icon.png" if side == 80 else "icon/workshop.png"
        check(digest(ROOT / path) == digest(brand / alt), f"{path} mismatch")
        check(dimensions(ROOT / path) == (side, side), f"{path} size")
    for p in assets.glob("*/icon/small.png"):
        check(dimensions(p) == (30, 30), f"Series icon {p.name}")
    for p in assets.rglob("*.svg"):
        check(ET.parse(p).getroot().tag.endswith("svg"), f"Invalid SVG {p}")
    gallery = json.loads(read("docs/screenshots/manifest.json"))
    check(gallery["version"] == version, "Gallery version")
    plates = gallery["plates"]
    check(len({item["sha256"] for item in plates}) == 6, "Expected six distinct plates")
    for item in plates:
        path = ROOT / "docs/screenshots" / item["path"]
        check(dimensions(path) == (1920, 1080) and digest(path) == item["sha256"], str(path))
        check(item["kind"] in {"artwork", "draw-replay"}, "Media provenance")
    print(f"PASS {len(actual)} artwork files, {len(plates)} plates, {len(gallery['captures'])} captures")
