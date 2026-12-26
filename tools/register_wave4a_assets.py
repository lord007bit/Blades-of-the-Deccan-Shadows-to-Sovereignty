#!/usr/bin/env python3
"""Validate and register the measured Wave 4A Blender bake outputs.

Normal CI uses --check and allows the pre-bake state. The manual Blender workflow
uses --require to produce the complete register from actual binary metadata.
"""

from __future__ import annotations

import argparse
import hashlib
import json
from pathlib import Path, PurePosixPath
import struct
import sys

from asset_provenance import record_asset


MAX_BYTES = 10 * 1024**2
VAT_CELL = 128
VAT_COLUMNS = 4
VAT_ROWS = 6
SOURCE = "Headless Blender 4.5.0 recipe: tools/blender_wave4a.py"
LICENSE = "Self-authored"
APPROVAL = "autonomous Tier 2 procedural bake"
ARCHETYPES = (
    ("mavla_swordsman", "Mavla_Swordsman"),
    ("mavla_ranged", "Mavla_Ranged"),
    ("enemy_swordsman", "Enemy_Swordsman"),
    ("enemy_spearman", "Enemy_Spearman"),
)


def glb_document(path: Path) -> dict:
    data = path.read_bytes()
    if len(data) < 20 or data[:4] != b"glTF":
        raise ValueError(f"Not a glTF binary: {path}")
    _magic, version, declared_length = struct.unpack_from("<4sII", data, 0)
    if version != 2 or declared_length != len(data):
        raise ValueError(f"Invalid glTF 2.0 header: {path}")
    json_length, json_type = struct.unpack_from("<II", data, 12)
    if json_type != 0x4E4F534A or 20 + json_length > len(data):
        raise ValueError(f"Invalid glTF JSON chunk: {path}")
    return json.loads(data[20 : 20 + json_length])


def node_triangles(document: dict, node_index: int, seen: set[int] | None = None) -> int:
    seen = set() if seen is None else seen
    if node_index in seen:
        raise ValueError("Cycle in glTF node hierarchy")
    seen.add(node_index)
    node = document["nodes"][node_index]
    total = 0
    if "mesh" in node:
        mesh = document["meshes"][node["mesh"]]
        for primitive in mesh.get("primitives", []):
            if "indices" in primitive:
                count = document["accessors"][primitive["indices"]]["count"]
            else:
                count = document["accessors"][primitive["attributes"]["POSITION"]]["count"]
            if count % 3:
                raise ValueError("glTF primitive triangle count is not divisible by three")
            total += count // 3
    for child in node.get("children", []):
        total += node_triangles(document, child, seen.copy())
    return total


def root_triangles(document: dict, root_name: str) -> int:
    for index, node in enumerate(document.get("nodes", [])):
        if node.get("name") == root_name:
            return node_triangles(document, index)
    raise ValueError(f"Missing glTF root node: {root_name}")


def png_size(path: Path) -> tuple[int, int]:
    data = path.read_bytes()
    if len(data) < 24 or data[:8] != b"\x89PNG\r\n\x1a\n":
        raise ValueError(f"Not a PNG: {path}")
    return struct.unpack(">II", data[16:24])


def digest(path: Path) -> str:
    return hashlib.sha256(path.read_bytes()).hexdigest()


def expected_files() -> list[PurePosixPath]:
    files: list[PurePosixPath] = []
    for slug, _root in ARCHETYPES:
        files.append(PurePosixPath(f"assets/blockout/wave4a_{slug}.glb"))
        files.append(PurePosixPath(f"assets/textures/vat/wave4a_{slug}_vat.png"))
    files.extend(
        (
            PurePosixPath("assets/blockout/wave4a_bhagwa_banners.glb"),
            PurePosixPath("assets/blockout/wave4a_siege_props.glb"),
            PurePosixPath("assets/textures/vat/wave4a_bhagwa_banner.png"),
        )
    )
    return files


def measure(root: Path, require: bool) -> list[dict]:
    files = expected_files()
    missing = [path for path in files if not (root / path).is_file()]
    if missing and not require:
        if len(missing) != len(files):
            raise ValueError(f"Incomplete Wave 4A bake; missing: {missing}")
        print("Wave 4A bakes are not present; run the manual Blender workflow to create them.")
        return []
    if missing:
        raise ValueError(f"Incomplete Wave 4A bake; missing: {missing}")

    records: list[dict] = []
    for relative in files:
        path = root / relative
        size = path.stat().st_size
        if size == 0 or size > MAX_BYTES:
            raise ValueError(f"Wave 4A binary is empty or exceeds 10 MB: {relative} ({size} bytes)")
        record = {
            "path": relative.as_posix(),
            "bytes": size,
            "sha256": digest(path),
            "triangles": None,
            "texture": None,
        }
        if relative.suffix == ".glb":
            document = glb_document(path)
            if relative.name.startswith("wave4a_") and any(
                relative.name == f"wave4a_{slug}.glb" for slug, _root in ARCHETYPES
            ):
                slug = relative.stem.removeprefix("wave4a_")
                root_name = dict(ARCHETYPES)[slug]
                triangles = root_triangles(document, root_name)
                if not 1500 <= triangles <= 3000:
                    raise ValueError(f"{relative}: {triangles} triangles outside 1500–3000")
                record["triangles"] = triangles
                atlas_relative = f"assets/textures/vat/wave4a_{slug}_vat.png"
                atlas_width, atlas_height = png_size(root / atlas_relative)
                record["texture"] = f"{atlas_relative} ({atlas_width}x{atlas_height})"
            else:
                record["texture"] = "procedural geometry"
        elif relative.suffix == ".png":
            width, height = png_size(path)
            expected = (
                (256, 256)
                if relative.name == "wave4a_bhagwa_banner.png"
                else (VAT_CELL * VAT_COLUMNS, VAT_CELL * VAT_ROWS)
            )
            if (width, height) != expected:
                raise ValueError(f"{relative}: expected {expected}, got {(width, height)}")
            record["texture"] = f"{width}x{height} RGBA"
        records.append(record)
    return records


def notes(record: dict) -> str:
    details = [f"{record['bytes']} bytes", f"sha256:{record['sha256']}"]
    if record["triangles"] is not None:
        details.insert(0, f"{record['triangles']} triangles; 24-frame VAT; {record['texture']}")
    else:
        details.insert(0, str(record["texture"]))
    return "; ".join(details)


def write_registers(root: Path, records: list[dict]) -> None:
    for record in records:
        record_asset(
            root,
            record["path"],
            source=SOURCE,
            license_name=LICENSE,
            approval=APPROVAL,
            notes=notes(record),
        )
    lines = [
        "# Wave 4A Blender VAT Bakes",
        "",
        "Manual workflow: `.github/workflows/wave4a-blender-bakes.yml` (Blender 4.5.0 LTS).",
        "All outputs are original self-authored procedural bakes; raw authoring inputs remain in gitignored `incoming/`.",
        "Triangle counts are measured from the exported glTF primitives; texture dimensions and hashes are measured from the binaries.",
        "",
        "| Asset | Role | Triangles | Texture | Bytes | SHA-256 | License / provenance |",
        "| --- | --- | ---: | --- | ---: | --- | --- |",
    ]
    for record in records:
        path = record["path"]
        role = "VAT archetype" if record["triangles"] is not None else "Crowd support asset"
        texture = record["texture"] or "—"
        triangles = str(record["triangles"]) if record["triangles"] is not None else "—"
        lines.append(
            f"| `{path}` | {role} | {triangles} | {texture} | {record['bytes']} | `{record['sha256']}` | {LICENSE}; {SOURCE} |"
        )
    lines.extend(
        (
            "",
            "Every binary is at most 10 MiB. The four archetypes each contain 1,500–3,000 triangles and a 24-frame, 512×768 VAT atlas (4×6 cells of 128 pixels).",
            "",
        )
    )
    (root / "docs/assets/WAVE4A_BAKES.md").write_text("\n".join(lines), encoding="utf-8")


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--repo-root", type=Path, default=Path.cwd())
    parser.add_argument("--require", action="store_true", help="Require every Wave 4A output and write registers")
    parser.add_argument("--check", action="store_true", help="Validate without writing registers")
    args = parser.parse_args()
    if args.require and args.check:
        parser.error("--require and --check are mutually exclusive")
    root = args.repo_root.resolve()
    try:
        records = measure(root, args.require)
        if args.require:
            write_registers(root, records)
        for record in records:
            print(f"Validated {record['path']}: {notes(record)}")
    except (OSError, ValueError, KeyError, IndexError, json.JSONDecodeError) as error:
        print(f"::error::{error}", file=sys.stderr)
        return 1
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
