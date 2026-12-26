#!/usr/bin/env python3
"""Measure and register the Wave 5A Blender War Hub GLB bakes."""

from __future__ import annotations

import argparse
import hashlib
import json
from pathlib import Path, PurePosixPath
import struct
import sys

from asset_provenance import record_asset


MAX_BYTES = 10 * 1024**2
SOURCE = "Headless Blender 4.5.0 recipe: tools/blender_wave5a.py"
LICENSE = "Self-authored"
APPROVAL = "autonomous Tier 2 procedural bake"
ASSETS = (
    ("assets/blockout/wave5a_rajgad_war_camp.glb", "Rajgad_Foothills_War_Camp", "War Camp hub"),
    ("assets/blockout/wave5a_war_table.glb", "Wave5A_War_Table", "War Table station"),
    ("assets/blockout/wave5a_armory.glb", "Wave5A_Armory", "Armory station"),
    ("assets/blockout/wave5a_barracks.glb", "Wave5A_Barracks", "Barracks station"),
    ("assets/blockout/wave5a_camp_environment.glb", "Wave5A_Camp_Environment", "Camp Environment station"),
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


def root_node(document: dict, root_name: str) -> dict:
    for node in document.get("nodes", []):
        if node.get("name") == root_name:
            return node
    raise ValueError(f"Missing glTF root node: {root_name}")


def root_triangles(document: dict, root_name: str) -> int:
    for index, node in enumerate(document.get("nodes", [])):
        if node.get("name") == root_name:
            return node_triangles(document, index)
    raise ValueError(f"Missing glTF root node: {root_name}")


def digest(path: Path) -> str:
    return hashlib.sha256(path.read_bytes()).hexdigest()


def dimensions_text(values: list) -> str:
    if len(values) != 3 or any(not isinstance(value, (int, float)) or value <= 0 for value in values):
        raise ValueError(f"Invalid embedded dimensions: {values}")
    return " × ".join(f"{float(value):.6f}" for value in values)


def measure(root: Path, require: bool) -> list[dict]:
    missing = [PurePosixPath(path) for path, _root, _role in ASSETS if not (root / path).is_file()]
    if missing and not require:
        if len(missing) != len(ASSETS):
            raise ValueError(f"Incomplete Wave 5A bake; missing: {missing}")
        print("Wave 5A bakes are not present; run the manual Blender workflow to create them.")
        return []
    if missing:
        raise ValueError(f"Incomplete Wave 5A bake; missing: {missing}")

    records = []
    for relative_name, root_name, role in ASSETS:
        relative = PurePosixPath(relative_name)
        path = root / relative
        size = path.stat().st_size
        if size == 0 or size > MAX_BYTES:
            raise ValueError(f"Wave 5A binary is empty or exceeds 10 MB: {relative} ({size} bytes)")
        document = glb_document(path)
        node = root_node(document, root_name)
        extras = node.get("extras", {})
        dimensions = extras.get("dimensions_m")
        if not isinstance(dimensions, list):
            raise ValueError(f"{relative}: embedded dimensions_m metadata is missing")
        record = {
            "path": relative.as_posix(),
            "role": role,
            "root": root_name,
            "bytes": size,
            "sha256": digest(path),
            "triangles": root_triangles(document, root_name),
            "dimensions": dimensions_text(dimensions),
            "reused": extras.get("reused_assets", ""),
        }
        if record["triangles"] <= 0:
            raise ValueError(f"{relative}: triangle count must be positive")
        records.append(record)
    return records


def write_registers(root: Path, records: list[dict]) -> None:
    for record in records:
        reuse = f"; reuses {record['reused']}" if record["reused"] else ""
        notes = (
            f"{record['triangles']} triangles; dimensions {record['dimensions']} m (Blender X/Y/Z); "
            f"{record['bytes']} bytes; sha256:{record['sha256']}{reuse}"
        )
        record_asset(
            root,
            record["path"],
            source=SOURCE,
            license_name=LICENSE,
            approval=APPROVAL,
            notes=notes,
        )
    lines = [
        "# Wave 5A Blender War Hub Bakes",
        "",
        "Manual workflow: `.github/workflows/wave5a-blender-bakes.yml` (Blender 4.5.0 LTS).",
        "All geometry is original self-authored low-poly blockout geometry. Verified Wave 2/4 GLBs are reused where present and recorded below.",
        "Triangle counts are measured from exported glTF primitives; dimensions are embedded Blender X/Y/Z metres; byte sizes and SHA-256 hashes are measured from the final binaries.",
        "",
        "| Asset | Role | Triangles | Dimensions (m) | Bytes | SHA-256 | Reuse / provenance |",
        "| --- | --- | ---: | --- | ---: | --- | --- |",
    ]
    for record in records:
        reuse = record["reused"] or "original procedural geometry"
        lines.append(
            f"| `{record['path']}` | {record['role']} | {record['triangles']} | {record['dimensions']} | {record['bytes']} | `{record['sha256']}` | {reuse}; {SOURCE} |"
        )
    lines.extend(
        (
            "",
            "Every binary is at most 10 MiB. The hub has four named interactive station markers; the War Table includes miniature Sahyadri terrain and fort markers; Armory and Barracks optionally reuse verified Wave 2/4 assets.",
            "",
        )
    )
    (root / "docs/assets/WAVE5A_BAKES.md").write_text("\n".join(lines), encoding="utf-8")
    write_license_register(root, records)


def write_license_register(root: Path, records: list[dict]) -> None:
    path = root / "docs/assets/LICENSES.md"
    existing = path.read_text(encoding="utf-8")
    marker = "## Wave 5A Blender War Hub assets"
    if marker in existing:
        existing = existing.split(marker, 1)[0].rstrip()
    lines = [
        existing,
        "",
        marker,
        "",
        "| License | Asset path | Triangles | Dimensions (m) | Bytes | SHA-256 | Provenance |",
        "| --- | --- | ---: | --- | ---: | --- | --- |",
    ]
    for record in records:
        lines.append(
            f"| {LICENSE} | `{record['path']}` | {record['triangles']} | {record['dimensions']} | {record['bytes']} | `{record['sha256']}` | {SOURCE}; {APPROVAL} |"
        )
    path.write_text("\n".join(lines) + "\n", encoding="utf-8")


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--repo-root", type=Path, default=Path.cwd())
    parser.add_argument("--require", action="store_true", help="Require every GLB and write registers")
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
            print(f"Validated {record['path']}: {record['triangles']} triangles; {record['dimensions']} m; {record['bytes']} bytes; sha256:{record['sha256']}")
    except (OSError, ValueError, KeyError, IndexError, json.JSONDecodeError) as error:
        print(f"::error::{error}", file=sys.stderr)
        return 1
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
