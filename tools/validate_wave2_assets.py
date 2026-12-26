#!/usr/bin/env python3
"""Validate the lean Wave 2B GLB payloads and their required scene nodes."""

from __future__ import annotations

import argparse
import json
from pathlib import Path
import struct


MAX_BYTES = 10 * 1024**2
EXPECTED = {
    "assets/blockout/wave2_weapons.glb": {
        "Talwar_Dhaal",
        "Dandpatta",
        "Firangi",
        "Khanda",
        "WeaponSocket_talwar_dhaal",
        "WeaponSocket_dandpatta",
        "WeaponSocket_firangi",
        "WeaponSocket_khanda",
    },
    "assets/blockout/wave2_courtyard_props.glb": {
        "Wave2CourtyardProps",
        "WeaponRack",
        "PlayerSpawn",
        "EnemySpawn1",
        "EnemySpawn2",
        "EnemySpawn3",
        "WeaponSocket",
    },
}


def read_glb(path: Path) -> tuple[bytes, dict]:
    data = path.read_bytes()
    if len(data) < 20 or data[:4] != b"glTF":
        raise ValueError(f"Not a glTF binary: {path}")
    _magic, version, declared_length = struct.unpack_from("<4sII", data, 0)
    if version != 2 or declared_length != len(data):
        raise ValueError(f"Invalid glTF 2.0 header or length: {path}")
    json_length, json_type = struct.unpack_from("<II", data, 12)
    if json_type != 0x4E4F534A or 20 + json_length > len(data):
        raise ValueError(f"Invalid glTF JSON chunk: {path}")
    document = json.loads(data[20 : 20 + json_length])
    return data, document


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--repo-root", type=Path, default=Path.cwd())
    args = parser.parse_args()
    root = args.repo_root.resolve()
    for relative, required_nodes in EXPECTED.items():
        path = root / relative
        if not path.is_file():
            raise SystemExit(f"Missing Wave 2B asset: {relative}")
        data, document = read_glb(path)
        if len(data) > MAX_BYTES:
            raise SystemExit(f"Asset exceeds 10 MB: {relative} ({len(data)} bytes)")
        names = {node.get("name", "") for node in document.get("nodes", [])}
        missing = required_nodes - names
        if missing:
            raise SystemExit(f"Missing required nodes in {relative}: {sorted(missing)}")
        print(f"Validated {relative}: {len(data)} bytes, {len(names)} nodes")
    print("Wave 2B GLB validation passed.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
