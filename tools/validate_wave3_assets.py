#!/usr/bin/env python3
"""Validate Wave 3A GLB structure, LODs, colliders, and binary size caps."""

from __future__ import annotations

import argparse
import json
from pathlib import Path
import struct
import sys


MAX_BYTES = 10 * 1024**2
MODULES = {
    "Gomukhi_Gate": "gomukhi_gate",
    "Tatbandi_Wall": "tatbandi_wall",
    "Charya_Battlement": "charya_battlement",
    "Buruj_Tower": "buruj_tower",
    "Chor_Darwaja_Postern": "chor_darwaja_postern",
    "Toffkhaana_Vault": "toffkhaana_vault",
    "Basalt_Cave_Tunnel": "basalt_cave_tunnel",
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
    return data, json.loads(data[20 : 20 + json_length])


def require(condition: bool, message: str) -> None:
    if not condition:
        raise ValueError(message)


def validate_fort(root: Path) -> None:
    relative = "assets/blockout/wave3_fort_kit.glb"
    path = root / relative
    require(path.is_file(), f"Missing Wave 3A asset: {relative}")
    data, document = read_glb(path)
    require(len(data) <= MAX_BYTES, f"Asset exceeds 10 MB: {relative}")
    nodes = {node.get("name", ""): node for node in document.get("nodes", [])}
    for name, module_id in MODULES.items():
        require(name in nodes, f"Missing fort module {name} in {relative}")
        extras = nodes[name].get("extras", {})
        require(extras.get("module_id") == module_id, f"Wrong module_id for {name}")
        require(extras.get("grid_size_m") == 2.0, f"Wrong grid metadata for {name}")
        require(extras.get("collider_type") == "convex", f"Missing convex metadata for {name}")
        for lod in range(3):
            require(f"{name}_LOD{lod}" in nodes, f"Missing LOD{lod} for {name}")
        collider_name = f"{name}_Collider_Convex_LOD0"
        require(collider_name in nodes, f"Missing convex collider for {name}")
        require(
            nodes[collider_name].get("extras", {}).get("collision_shape") == "convex",
            f"Wrong collider metadata for {name}",
        )
    print(f"Validated {relative}: {len(data)} bytes, {len(MODULES)} modules with LODs/colliders")


def validate_props(root: Path) -> None:
    relative = "assets/blockout/wave3_stealth_props.glb"
    path = root / relative
    require(path.is_file(), f"Missing Wave 3A asset: {relative}")
    data, document = read_glb(path)
    require(len(data) <= MAX_BYTES, f"Asset exceeds 10 MB: {relative}")
    names = {node.get("name", "") for node in document.get("nodes", [])}
    required = {"Wagh_Nakh", "Mashal", "WaghNakhSocket", "MashalSocket", "MashalFlame"}
    require(not (required - names), f"Missing stealth prop nodes: {sorted(required - names)}")
    print(f"Validated {relative}: {len(data)} bytes, Wagh Nakh/mashal sockets")


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--repo-root", type=Path, default=Path.cwd())
    args = parser.parse_args()
    root = args.repo_root.resolve()
    try:
        validate_fort(root)
        validate_props(root)
    except (OSError, ValueError, json.JSONDecodeError) as error:
        print(f"::error::{error}", file=sys.stderr)
        return 1
    print("Wave 3A GLB validation passed.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
