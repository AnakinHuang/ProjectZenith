"""Verify the source checkout, publication materials and optional tested package."""
import argparse
import hashlib
import json
import re
import sys
from pathlib import Path

sys.dont_write_bytecode = True
from publication_contract import ROOT, artwork, check, digest, publication, read
from tmod_audit import audit


def source_files():
    files = [ROOT / name for name in (
        "ProjectZenith.csproj", "build.txt", "description.txt", "icon.png", "ZenithMod.cs",
        "icon_small.png", "icon_workshop.png", "LICENSE", "changelog.txt"
    )]
    for folder in ("Art", "Buffs", "Common", "Items", "Localization", "Projectiles", "Keepsakes", "Music", "Relics", "Remnant", "Sounds"):
        files.extend(p for p in (ROOT / folder).rglob("*")
                     if p.is_file() and p.name not in {".DS_Store", "Thumbs.db"})
    return {p.relative_to(ROOT).as_posix(): digest(p) for p in files}


def signature(files):
    by_path = "".join(f"{files[k]}  {k}\n" for k in sorted(files))
    return hashlib.sha256(by_path.encode("utf-8")).hexdigest()


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--tmod", type=Path, help="Check the accepted package without rebuilding it")
    parser.add_argument("--check-publish-source", action="store_true",
                        help="Also check the Workshop files at the path in the package")
    args = parser.parse_args()
    if args.check_publish_source and not args.tmod:
        parser.error("--check-publish-source requires --tmod")
    props = dict(line.split(" = ", 1) for line in read("build.txt").splitlines() if " = " in line)
    version = props["version"]
    check(props["side"] == "Both", "Client/server installation")
    sections = re.findall(r'\[Header\("(\w+)"\)\]', read("Common/Reforging/ReforgeSettings.cs"))
    check(sections[:3] == ["ArmorReforge", "MiscReforge", "Goblin"], "Armor and misc. reforging precede reforge rules")
    for lang in ("en-US", "zh-Hans"):
        config = read(f"Localization/{lang}.hjson").split("ReforgeSettings: {", 1)[1]
        titles = config.split("Headers: {", 1)[1].split("}", 1)[0]
        check(re.findall(r"(?m)^\s*(\w+):", titles) == sections, f"{lang} reforging section order")
    # Keep the release manifest pinned to our own files. Detect upstream
    # capabilities at runtime without binding to a particular build.
    rush = read("Common/RushIntegration.cs")
    logic = "\n".join(line for line in rush.splitlines() if "Logger." not in line)
    check("ManageDashes" in logic and "Enum.TryParse" in logic and
          not any(key in logic for key in (".Version", "ModuleVersionId", ".MetadataToken")),
          "Use the loaded dash API and enum names, independently of release metadata")
    release = json.loads(read(f"docs/releases/v{version}.json"))
    check(release["version"] == version, "Version mismatch")
    files = source_files()
    check(len(files) == release["source_files"] and signature(files) == release["source_sha256"],
          "Source or game resources differ from the accepted build inputs")
    print(f"PASS ProjectZenith v{version}, {len(files)} source and resource files")
    publication(version)
    # Hotfixes may keep an earlier gameplay reel. Verify it against the
    # exact source release, including its gallery footer and media manifest.
    media_version = release.get("mediaFromVersion", version)
    if media_version != version:
        origin = json.loads(read(f"docs/releases/v{media_version}.json"))
        check(origin["version"] == media_version, "Unknown source for recorded gameplay")
    artwork(media_version)
    if args.tmod:
        audit(args.tmod, release, props, args.check_publish_source)
        check(args.tmod.stat().st_size == release["bytes"] and digest(args.tmod) == release["sha256"],
              "This is not the accepted binary")
        print(f"PASS {release['filename']} SHA-256 {release['sha256']}")
    else:
        print("SKIP binary verification (supply --tmod)")
    print("Static checks only. Run in-game validation separately.")


if __name__ == "__main__":
    try:
        main()
    except (ValueError, KeyError, OSError) as exc:
        sys.exit(f"FAIL {exc}")
