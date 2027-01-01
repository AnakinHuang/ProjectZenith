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
    for doc in [*ROOT.glob("*.md"), *(ROOT / "docs").rglob("*.md"), ROOT / "docs/Project_Zenith.html"]:
        value = read(doc)
        if doc.suffix == ".md":
            for line in value.splitlines():
                parts = line.split("**")
                check(len(parts) % 2 and all(t and t == t.strip() for t in parts[1::2]),
                      f"Broken bold markup in {doc.name}: {line[:48]}")
        if doc.suffix == ".html":
            value = re.sub(r'data:image/[^;]+;base64,[a-zA-Z0-9+/=]+', '', value)
        refs = re.findall(r'\]\(([^)]+)\)|(?:src|srcset|href)="([^"]+)"', value)
        for md, html in refs:
            ref = md or html
            if ref.startswith(REPOSITORY + "/raw/refs/heads/main/"):
                ref = ref.split("/raw/refs/heads/main/", 1)[1]
                parent = ROOT
            elif ref.startswith(REPOSITORY + "/blob/main/"):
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
    check(f"Source version v{version}](docs/badges/version.svg)" in md and f"v{version}" in read("docs/badges/version.svg"), "Version badge")
    check("](docs/collection.md)" in md, "Series guide")
    header = md.partition('<a id="english">')[0]
    # The same 30 px artwork is shown at 2x in the header and 1x in the series list.
    check('title/light.svg" width="364" alt="Project Zenith 天顶计划"' in header,
          "Native double-size series title")
    for theme in ("dark", "light"):
        for kind, width, height in (("title", 182, 30), ("slogan", 334, 28)):
            path = f"docs/assets/project_zenith/{kind}/{theme}.svg"
            svg = ET.parse(ROOT / path).getroot()
            check(path in header and svg.get("width") == str(width) and svg.get("height") == str(height),
                  f"Series header dimensions for {path}")
            if kind == "title":
                check(len(svg.findall("./{*}defs/{*}g")) == 4 and "prefers-reduced-motion" in read(path),
                      f"Series lettering and reduced motion for {path}")
    for icon, still, side in (("icon", "icon.png", 80), ("icon/workshop", "icon_workshop.png", 360)):
        src = f"docs/assets/project_zenith/{icon}.gif"
        tag = re.search(r'<img\b[^>]*src="' + re.escape(src) + r'"[^>]*>', header)
        check(tag and f'width="{side}"' in tag[0]
              and ('height="80"' in tag[0] if side == 80 else 'height=' not in tag[0])
              and f'media="(prefers-reduced-motion: reduce)" srcset="{still}"' in header,
              "Animated header with reduced-motion fallback: " + icon)
    check(re.findall(r"(?m)^\[h1\](.*?)\[/h1\]$", workshop) == [
        "Project Zenith", "🇨🇳 天顶计划"], "Workshop titles")
    bbcode(workshop)
    hub = f"[url={REPOSITORY}]GitHub - Guides & Feedback / 指南与反馈[/url]"
    check(workshop.count(hub) == 1 and "Project Links / 项目链接" not in workshop and
          all(re.search(r"\]\(" + re.escape(rel) + r"(?:#[\w-]+)?\)", md)
              for rel in ("docs/artwork.md", "docs/compatibility.md",
              "docs/showcase.md", "docs/guide.md", "docs/actions.md")) and REPOSITORY + "/issues" in md,
          "Workshop project link leads to guides, gameplay, gallery and feedback")

    forms = ["Solar", "Vortex", "Nebula", "Stardust", "Empyrean"]
    names = ["日耀", "星璇", "星云", "星尘", "皇天"]
    showcase = read("docs/showcase.md")
    check(re.findall(r"(?m)^### (\w+) / (\w+) &nbsp;", showcase) == list(zip(forms, names)),
          "Class order in the campaign gallery")
    check("](docs/showcase.md#paths)" in md and 'id="paths"' in showcase and
          "assets/project_zenith/campaign/" not in md and
          re.findall(r'campaign/(\d+)_\w+\.gif"', showcase) == [f"{n:02}" for n in range(1, 8)],
          "Keep all seven paintings in the dedicated gallery")
    check(all(f"](#{anchor})" in header for anchor in
              ("english", "simplified-chinese", "screenshots", "installation"))
          and "](docs/screenshots/README.md)" in md, "Language, gameplay, stills and installation shortcuts")
    check(len([row for row in header.splitlines() if row.startswith("[")]) == 2,
          "Keep the two series navigation rows")
    local = re.findall(r'\]\((docs/[^)]+)\)', md)
    check(len(local) == len(set(local)), "Repeated documentation link on the homepage")
    check(re.findall(r"(?m)^\[\*\]\[b\](\w+) / ", workshop) == forms + names,
          "Class order in Workshop description")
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
    plain = read("changelog.txt")
    check(plain == read("docs/releases/changelog.txt"), "Workshop change notes and archive differ")
    props = dict(line.split(" = ", 1) for line in read("build.txt").splitlines() if " = " in line)
    name = re.sub(r"\[c/[0-9a-fA-F]{6}:([^\]]*)\]", r"\1", props["displayName"])
    check(name == "Project Zenith 天顶计划", "Workshop display name")
    credit = "[quote=tModLoader ProjectZenith]\nDeveloped By " + props["author"] + "[/quote]"
    check(len((workshop + credit).replace("\n", "\r\n").encode()) < 8000, "Description plus credits")
    check(len(plain.encode()) < 8000, "Change notes size")
    check(f"## {version} - " in changelog and plain.startswith(f"v{version} - ")
          and f" v{version} - " in notes.splitlines()[0], "Release titles")
    front = notes.split("## 🛠️ Stability")[0]
    current = re.split(r"(?m)^## \d+\.\d+\.\d+ - ", changelog)
    check(len(current) > 2 and changelog.split("## ", 1)[1].startswith(version + " - "),
          "Newest release first, followed by the original release")
    bullets = [re.findall(r"(?m)^- .+$", s) for s in (front, current[1], plain)]
    original = read("docs/releases/v1.0.0.txt")
    check(re.findall(r"(?m)^- .+$", original) == re.findall(r"(?m)^- .+$", current[-1]),
          "Launch notes differ from archived changelog")
    check(all("https://steamcommunity.com/sharedfiles/filedetails/?id=3860534726" in s
              for s in (md, notes, read("description.txt"), read("docs/collection.md"))),
          "Published Workshop item and collection links")
    en, _, zh = front.partition("## 🇨🇳 中文更新日志")
    check(en.count("\n- ") == zh.count("\n- ") > 0, "English and Chinese bullet counts")
    check(bullets[0] == bullets[1] == bullets[2], "Release notes and both changelogs differ")
    check(plain == read(f"docs/releases/v{version}.txt") and notes == read(f"docs/releases/v{version}.md"),
          "Release archives must match the bilingual copy")
    for t in [md, workshop, changelog, plain, notes]:
        # Keep the author's punctuation in the bilingual film title.
        t = t.replace("The Third Knock · Before the Draw / 第三下 · 拔剑之前", "")
        check(not any(c in t for c in "—–→←·×‘’“”"), "Use series typography")
        check(not re.search(r"Fargo\s*灵魂|\d+\s*刻|\bTBD\b|\bTODO\b", t), "Review terminology")
    for locale, names in [
        ("zh-Hans", ("暗黑收割", "万花筒", "晨星")),
        ("en-US", ("Dark Harvest", "Kaleidoscope", "Morning Star"))
    ]:
        page = read(f"Localization/{locale}.hjson").partition("StardustInfo:")[2].partition("TravelInfo:")[0]
        for body in [page, showcase, read("description.txt"), workshop, original, read("docs/guide.md")]:
            check(all(name in body for name in names), f"Missing Stardust whip in {locale}")
        check(sorted(re.findall(r"\{\d+\}", page)) == ["{%d}" % i for i in range(7)],
              f"Stardust placeholders in {locale}")
        locale_text = read(f"Localization/{locale}.hjson")
        nebula = locale_text.partition("NebulaInfo:")[2].partition("StardustInfo:")[0]
        check(sorted(map(int, re.findall(r"\{(\d+)\}", nebula))) == list(range(18)), f"Nebula fields in {locale}")
        check("1-2 / 3 / 4" in nebula and "0-2 / 3 / 4" not in locale_text,
              f"Twin Streams minimum stack in {locale}")
        for entry in ["ReduceEffects", "DisableEffects", "FollowOTC", "FollowEVS", "PrismCrit", "PrismSize", "CrimsonBottles", "CrimsonDelay", "AzureBottles", "AzureDelay",
                      "DragonPower", "ZenithMirage", "ZenithRune", "ZenithPact", "ZenithScroll"]:
            check(locale_text.count(entry + ": {") == 1, f"Missing or duplicate {entry} in {locale}")
        check(locale_text.count("ZenithDragon.DisplayName:") == 1, f"Dragon name in {locale}")
    print(f"PASS {links()} local references, five siblings, bilingual release and Workshop text")


def verify_trailers(brand):
    screens = ROOT / "docs/screenshots"
    index = "docs/screenshots/v2.json"
    current = json.loads(read(index))
    version = dict(s.split(" = ", 1) for s in read("build.txt").splitlines() if " = " in s)["version"]
    details = json.loads(read(f"docs/releases/v{version}.json"))
    # The combat footage predates the final helmet and pauldron fix.
    source_version = details["trailerFromVersion"]
    origin = json.loads(read(f"docs/releases/v{source_version}.json"))
    check(current["version"] == origin["version"] == source_version and
          details["trailerSourceSHA256"] == next(
              item["sha256"] for item in current["captureBuilds"] if item["role"] == "combat pickups") and
          details["trailerSourceSHA256"] == "2df5c1acc3246269abd6c74ebfb993fb77d924bf468846e63ed5a07b89ee035d" and
          details["trailerManifest"] == index and details["trailerManifestSHA256"] == digest(ROOT / index)
          and details["trailerEdit"] == current["edit"], "Capture provenance")
    check("v" + source_version + "</div>" in read("docs/Project_Zenith.html"), "Interactive edition footer")
    urls = current["trailers"]
    check(set(urls) == set(current["covers"]) == set(current["titles"]) == {"en", "zh"} and
          re.fullmatch(r"https://youtu\.be/[\w-]{11}", urls["en"]) and
          re.fullmatch(r"https://www\.bilibili\.com/video/BV[A-Za-z0-9]{10}/", urls["zh"]),
          "Bilingual trailer URLs")
    pages = ("README.md", "RELEASE_NOTES.md", "docs/actions.md", "docs/screenshots/README.md",
             "docs/screenshots/v2.md", "docs/collection.md", "docs/Project_Zenith.html",
             "docs/showcase.md", "docs/assets/README.md", "docs/releases/README.md")
    for page in pages:
        for link in urls.values():
            check(read(page).count(link) == 1, f"Expected one {source_version} trailer link for {link} in {page}")
    check(current["fps"] == 60 and current["frames"] == 10219 and
          set(current["films"]) == {"en", "zh"} and
          len({f["audioSHA256"] for f in current["films"].values()}) == 1 and
          all(f["frames"] == current["frames"] and f["fps"] == "60/1" for f in current["films"].values()),
          "Bilingual picture and sound timeline")
    sheet = read("docs/screenshots/v2.md")
    times = [c["at"] for c in current["chapters"]]
    check(len(times) == 10 and times[0] == "00:00" and times == sorted(set(times)) and
          all("| {at} | {en} / {zh} |".format(**c) in sheet for c in current["chapters"]), "Trailer chapters")
    for lang, cover in current["covers"].items():
        check(dimensions(screens / cover["path"]) == (1920, 1080) and
              digest(screens / cover["path"]) == cover["sha256"] and
              f'href="{urls[lang]}"><img src="{cover["path"]}"' in sheet, "Trailer cover " + lang)
    stills = current["captures"]
    check([s["featureEra"] for s in stills] == ["v1.4"] * 4 + ["v2"] * 4 and
          len({s["sha256"] for s in stills}) == 8, "Eight equipment and trial captures")
    for item in stills:
        p = screens / item["path"]
        check(item["kind"] == "gameplay" and dimensions(p) == tuple(item["cropXYWH"][2:]) and
              digest(p) == item["sha256"] and p.stat().st_size == item["bytes"] and
              f'src="{item["path"]}"' in read("docs/screenshots/README.md"), "Still " + p.name)
    archive = json.loads(read("docs/screenshots/third_knock.json"))
    check(archive["version"] == "2.0.1" and archive["trailers"]["en"] != urls["en"] and
          archive["trailers"]["en"] in read("docs/screenshots/third_knock.md"), "Film archive")
    for edition, folder, page in [(archive, "v2", "third_knock.md"), (current, "v210", "v2.md")]:
        clips = edition["clips"]
        check(len(clips) == len({c["clip"] for c in clips}) == 16, "Expected 16 replay clips per edition")
        gallery = read("docs/screenshots/" + page)
        for clip in clips:
            stem = clip["clip"]
            check(set(clip["files"]) == {stem + tail for tail in (".gif", ".webp", "_play.webp")},
                  "Missing replay media " + stem)
            for name, meta in clip["files"].items():
                path = brand / folder / name
                check(path.stat().st_size == meta["bytes"] and digest(path) == meta["sha256"]
                      and (not name.endswith(".gif") or meta["bytes"] < 1_000_000)
                      and f"project_zenith/{folder}/{name}" in gallery, "Web replay " + name)
    print("PASS two trailers, 10 chapters, eight gameplay shots, 16 current and 16 archived clips")


def artwork(version):
    assets = ROOT / "docs/assets"
    manifest = json.loads(read("docs/assets/manifest.json"))
    actual = {p.relative_to(assets).as_posix(): digest(p)
              for p in assets.rglob("*") if p.suffix in {".png", ".svg", ".gif", ".webp", ".jpg"}}
    check(actual == manifest, "Artwork manifest drift")
    for rel, stem in (("README.md", "docs/assets/collection/background"),
                      ("docs/collection.md", "assets/collection/background"),
                      ("docs/assets/README.md", "collection/cover")):
        picture = (f'<picture><source media="(prefers-reduced-motion: reduce)" srcset="{stem}.png">'
                   f'<img src="{stem}.gif"')
        check(read(rel).count(picture) == 1, "Collection motion and still in " + rel)
    for stem, size in (("collection/cover", (512, 512)), ("collection/background", (1920, 1008)),
                       ("project_zenith/icon/body", (80, 80))):
        gif = (assets / (stem + ".gif")).read_bytes()
        check(gif[:6] == b"GIF89a" and struct.unpack("<HH", gif[6:10]) == size and
              dimensions(assets / (stem + ".png")) == size and b"NETSCAPE2.0" in gif,
              "Matching GIF and PNG for " + stem)
    brand = assets / "project_zenith"
    for path, side in [("icon_small.png", 30), ("icon.png", 80), ("icon_workshop.png", 512)]:
        alt = {30: "icon/small.png", 80: "icon.png", 512: "icon/workshop.png"}[side]
        check(digest(ROOT / path) == digest(brand / alt), f"{path} mismatch")
        check(dimensions(ROOT / path) == (side, side), f"{path} size")
    for name, side in [("icon.gif", 80), ("icon/small.gif", 30), ("icon/workshop.gif", 512)]:
        with (brand / name).open("rb") as motion:
            header = motion.read(10)
        check(header[:6] == b"GIF89a" and struct.unpack("<HH", header[6:]) == (side, side),
              f"Animated artwork {name}")
    check('src="docs/assets/project_zenith/icon.gif"' in read("README.md") and
          'srcset="icon.png"' in read("README.md"), "README portrait and reduced-motion option")
    for p in assets.glob("*/icon/small.png"):
        check(dimensions(p) == (30, 30), f"Series icon {p.name}")
    for p in assets.rglob("*.svg"):
        check(ET.parse(p).getroot().tag.endswith("svg"), f"Invalid SVG {p}")
    gallery = json.loads(read("docs/screenshots/manifest.json"))
    check(gallery["version"] == gallery["mediaFromVersion"] == version, "Gameplay version")
    trailer = gallery["trailer"]
    video = trailer["url"]
    check(re.fullmatch(r"https://youtu\.be/[\w-]{11}", video), "Invalid trailer URL")
    for page in ("README.md", "RELEASE_NOTES.md", "docs/actions.md", "docs/showcase.md",
                 "docs/screenshots/README.md", "docs/Project_Zenith.html", "docs/collection.md",
                 "docs/assets/README.md"):
        check(read(page).count(video) == 1, f"Expected one current trailer in {page}")
    thumb = (ROOT / "docs/screenshots" / trailer["thumbnail"]).resolve()
    check(thumb == brand / "trailer.jpg" and thumb.read_bytes().startswith(b"\xff\xd8\xff") and
          f"](assets/project_zenith/trailer.jpg)]({video})" in read("docs/actions.md"),
          "The approved trailer thumbnail must link to the video")
    # The v1 archive, the first v2 film and the current trailer are distinct editions.
    verify_trailers(brand)
    plates = gallery["plates"]
    check(len({item["sha256"] for item in plates}) == 6, "Expected six distinct plates")
    for item in plates:
        path = ROOT / "docs/screenshots" / item["path"]
        check(dimensions(path) == (1920, 1080) and digest(path) == item["sha256"], str(path))
        check(item["kind"] in {"artwork", "draw-replay"}, "Media provenance")
    campaign = gallery["campaign"]
    check(len(campaign) == 7, "Six paintings and a comparison")
    actions = gallery["actions"]
    check(len(actions) == 8, "Expected eight action replays")
    ids = [item["id"] for item in actions]
    check(ids == [
        "01_thorium", "02_zenith", "03_flight", "04_solar",
        "05_vortex", "06_nebula", "07_stardust", "08_empyrean"
    ], "Action sequence")
    update = gallery["updateTrailer"]
    check(update["version"] == version and update["url"] != video and
          re.fullmatch(r"https://youtu\.be/[\w-]{11}", update["url"]), "Update trailer")
    for page in ("README.md", "RELEASE_NOTES.md", "docs/actions.md",
                 "docs/screenshots/README.md", "docs/releases/README.md"):
        check(read(page).count(update["url"]) == 1, f"Expected one update trailer in {page}")

    # The homepage pairs the new Thorium clip with the eight v1.2 previews.
    # Action replays and the still gallery remain the full current set.
    home = gallery["homepage"]
    archived = ["01_ward", *ids[1:]]
    check(home["feature"] == ids[0] and home["archive"] == archived,
          "Featured class and original eight previews")
    shots = read("README.md").partition('<a id="screenshots"></a>')[2]
    previews = [ids[0], *("v1_2/" + slug for slug in archived)]
    check("## 📸 Screenshots / 游戏截图" in shots and
          re.findall(r'src="docs/assets/project_zenith/gameplay/([\w/]+)\.gif"', shots) == previews,
          "Borderless README gallery order")
    legacy = f"{REPOSITORY}/blob/{home['archiveCommit']}/docs/actions.md#clip-"
    check(re.fullmatch(r"[0-9a-f]{40}", home["archiveCommit"]) and
          all(shots.count(f"({legacy}{n:02})") == 1 for n in range(1, 9))
          and shots.count("(docs/actions.md#clip-01)") == 1, "Versioned replay links")
    check(re.findall(r'src="assets/project_zenith/actions/(\w+)\.gif"', read("docs/actions.md")) == ids,
          "Action page order")
    check(re.findall(r'src="../assets/project_zenith/gameplay/(\w+)_still\.webp"',
                     read("docs/screenshots/README.md")) == ids, "Still gallery order")
    for page, folder, suffix, names in (("README.md", "gameplay", "_still", previews),
                                       ("docs/actions.md", "actions", "", ids)):
        pictures = re.findall(r"<picture>(.*?)</picture>", read(page))
        for name in names:
            stem = f"assets/project_zenith/{folder}/{name}"
            playback = stem + (".webp" if folder == "gameplay" else "_play.webp")
            check(any("prefers-reduced-motion: reduce" in pic and stem + suffix + ".webp" in pic and
                      playback in pic and stem + ".gif" in pic for pic in pictures),
                  f"Missing motion or reduced-motion file for {name} in {page}")
    captures = gallery["captures"]
    check(gallery["selected"] == [item["preview"]["motion"] for item in actions]
          and gallery["order"] == [item["path"] for item in captures], "Screenshot index and order")
    check(len(captures) == len(actions) == len(set(gallery["selected"])) == len(set(gallery["order"])),
          "One unique thumbnail and capture per action")
    check(len(captures) == len(actions), "Expected a still from each gameplay clip")
    for item, capture in zip(actions, captures):
        check(item["kind"] == capture["kind"] == "gameplay" and item["frames"] % 2 == 0 and
              item["frames"] >= 2 and item["slow_ms"] == item["normal_ms"] * 2,
              "Action replay and half-speed pass " + item["id"])
        check(item["motion"] == "../assets/project_zenith/actions/" + item["id"] + ".gif",
              "Action replay location")
        directory = ROOT / "docs/screenshots"
        stem = item["motion"][:-4]
        check(item["still"] == capture["path"] == stem + ".webp" and
              digest(directory / item["still"]) == capture["sha256"], "Gameplay still " + item["id"])
        check(item["playback"] == stem + "_play.webp", "Playback location")
        clean = "../assets/project_zenith/gameplay/" + item["id"]
        preview = item["preview"]
        check(preview == {"motion": clean + ".gif", "playback": clean + ".webp",
                          "still": clean + "_still.webp"}, "Borderless files " + item["id"])
        with (directory / preview["motion"]).open("rb") as stream:
            check(struct.unpack("<HH", stream.read(10)[6:10]) == (512, 200),
                  "Borderless GIF dimensions " + item["id"])
        for key in ("playback", "still"):
            with (directory / preview[key]).open("rb") as stream:
                head = stream.read(64)
            check(head[:4] == b"RIFF" and head[8:12] == b"WEBP" and
                  (b"ANIM" in head) == (key == "playback"), "Borderless " + key + " " + item["id"])
        playback = (directory / item["playback"]).read_bytes()
        check(len(playback) == item["playback_bytes"] and playback[:4] == b"RIFF" and
              playback[8:12] == b"WEBP" and b"ANIM" in playback[:64], "Animated WebP " + item["id"])
        with (directory / item["motion"]).open("rb") as stream:
            check(struct.unpack("<HH", stream.read(10)[6:10]) == (item["width"], item["height"]),
                  "GIF dimensions " + item["id"])
    for item in campaign + actions:
        directory = ROOT / "docs/screenshots"
        gif = (directory / item["motion"]).read_bytes()
        check(gif.startswith(b"GIF89a") and gif.endswith(b";") and b"NETSCAPE2.0" in gif,
              "Expected looping GIF " + item["id"])
        check(len(gif) == item["bytes"] < 1_000_000, "Motion preview size " + item["id"])
        check((directory / item["still"]).is_file(), "Missing still " + item["id"])
    print(f"PASS {len(campaign)} campaign loops, {len(actions)} action replays and their stills")
    print(f"PASS {len(actual)} artwork files, {len(plates)} plates, {len(gallery['captures'])} captures")
