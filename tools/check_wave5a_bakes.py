#!/usr/bin/env python3
"""Validate Wave 5A bakes, provenance registers, size caps, and repository use."""

from __future__ import annotations

import argparse
import hashlib
import json
from pathlib import Path, PurePosixPath
import struct
import sys


MAX_BYTES = 10 * 1024**2
MAX_REPOSITORY_BYTES = 2 * 1024**3
ASSETS = (
    ("assets/blockout/wave5a_rajgad_war_camp.glb", "Rajgad_Foothills_War_Camp", "War Camp hub"),
    ("assets/blockout/wave5a_war_table.glb", "Wave5A_War_Table", "War Table station"),
    ("assets/blockout/wave5a_armory.glb", "Wave5A_Armory", "Armory station"),
    ("assets/blockout/wave5a_barracks.glb", "Wave5A_Barracks", "Barracks station"),
    ("assets/blockout/wave5a_camp_environment.glb", "Wave5A_Camp_Environment", "Camp Environment station"),
)


def json_document(data: bytes) -> dict:
    if len(data) < 20 or data[:4] != b"glTF":
        raise ValueError("Invalid glTF binary header")
    version, declared_length = struct.unpack_from("<II", data, 4)
    if version != 2 or declared_length != len(data):
        raise ValueError("Invalid glTF 2.0 header")
    json_length, json_type = struct.unpack_from("<II", data, 12)
    if json_type != 0x4E4F534A or 20 + json_length > len(data):
        raise ValueError("Invalid glTF JSON chunk")
    return json.loads(data[20 : 20 + json_length])


def triangles(document: dict, node_index: int, visited: set[int] | None = None) -> int:
    visited = set() if visited is None else visited
    if node_index in visited:
        raise ValueError("Cycle in glTF node hierarchy")
    visited.add(node_index)
    node = document["nodes"][node_index]
    total = 0
    if "mesh" in node:
        for primitive in document["meshes"][node["mesh"]].get("primitives", []):
            if "indices" in primitive:
                count = document["accessors"][primitive["indices"]]["count"]
            else:
                count = document["accessors"][primitive["attributes"]["POSITION"]]["count"]
            if count % 3:
                raise ValueError("Non-triangle primitive")
            total += count // 3
    for child in node.get("children", []):
        total += triangles(document, child, visited.copy())
    return total


def validate(root: Path, tracked: list[str]) -> list[str]:
    errors: list[str] = []
    paths = [root / relative for relative, _root, _role in ASSETS]
    missing = [path.relative_to(root).as_posix() for path in paths if not path.is_file()]
    if missing:
        return [f"Missing Wave 5A GLB: {name}" for name in missing]

    for (relative, root_name, _role), path in zip(ASSETS, paths):
        data = path.read_bytes()
        name = path.relative_to(root).as_posix()
        if not data or len(data) > MAX_BYTES:
            errors.append(f"{name}: size {len(data)} exceeds 10 MiB or is empty")
            continue
        try:
            document = json_document(data)
            matching = [index for index, node in enumerate(document["nodes"]) if node.get("name") == root_name]
            if len(matching) != 1:
                errors.append(f"{name}: expected one root named {root_name}")
                continue
            count = triangles(document, matching[0])
            dimensions = document["nodes"][matching[0]].get("extras", {}).get("dimensions_m")
            if count <= 0 or not isinstance(dimensions, list) or len(dimensions) != 3:
                errors.append(f"{name}: invalid measured triangle/dimension metadata")
        except (ValueError, KeyError, IndexError, json.JSONDecodeError) as error:
            errors.append(f"{name}: {error}")
            continue

        manifest = (root / "docs/assets/ASSET_MANIFEST.md").read_text(encoding="utf-8")
        licenses = (root / "docs/assets/LICENSES.md").read_text(encoding="utf-8")
        bakes = (root / "docs/assets/WAVE5A_BAKES.md").read_text(encoding="utf-8")
        digest = hashlib.sha256(data).hexdigest()
        for register, label in ((manifest, "manifest"), (licenses, "licenses"), (bakes, "bake register")):
            if name not in register or digest not in register:
                errors.append(f"{name}: digest/path absent from {label}")

    for name in tracked:
        path = root / name
        if path.is_file() and path.stat().st_size > MAX_REPOSITORY_BYTES:
            errors.append(f"Repository cap exceeded: {name}")
    return errors


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--repo-root", type=Path, default=Path.cwd())
    parser.add_argument("--tracked", nargs="*", default=[])
    args = parser.parse_args()
    root = args.repo_root.resolve()
    errors = validate(root, args.tracked)
    if errors:
        for error in errors:
            print(f"::error::{error}", file=sys.stderr)
        return 1
    print("Wave 5A bake/provenance validation passed.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
