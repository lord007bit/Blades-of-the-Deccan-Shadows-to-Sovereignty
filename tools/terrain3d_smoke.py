#!/usr/bin/env python3
"""Prepare and verify an isolated Terrain3D 1.1 Godot smoke project."""

from __future__ import annotations

import argparse
from pathlib import Path
import shutil


PROJECT = """config_version=5

[application]
config/name=\"Terrain3D Godot 4.8 Smoke\"
run/main_scene=\"res://Terrain3DSmoke.tscn\"
config/features=PackedStringArray(\"4.8\")

[editor_plugins]
enabled=PackedStringArray(\"res://addons/terrain_3d/plugin.cfg\")

[rendering]
renderer/rendering_method=\"gl_compatibility\"
"""

SCENE = """[gd_scene format=3]

[node name=\"Terrain3DSmoke\" type=\"Node3D\"]

[node name=\"Terrain3D\" type=\"Terrain3D\" parent=\".\"]
data_directory = \"res://demo/data\"
"""

EXPORT_PRESET = """[preset.0]
name=\"Windows Desktop\"
platform=\"Windows Desktop\"
runnable=true
export_filter=\"all_resources\"
include_filter=\"addons/terrain_3d/**,demo/data/**\"
exclude_filter=\"**/*.gd,demo/src/**,demo/components/**,demo/csharp/**\"
export_path=\"Terrain3DSmoke.exe\"

[preset.0.options]
binary_format/embed_pck=false
binary_format/architecture=\"x86_64\"
dotnet/include_scripts_content=false
"""


def find_addon(root: Path) -> Path:
    for candidate in root.rglob("terrain_3d"):
        if candidate.is_dir() and (candidate / "plugin.cfg").is_file() and (candidate / "terrain.gdextension").is_file():
            return candidate
    raise ValueError(f"Terrain3D addon was not found under {root}")


def find_demo(root: Path) -> Path:
    for candidate in root.rglob("Demo.tscn"):
        if candidate.is_file():
            return candidate.parent
    raise ValueError(f"Terrain3D demo was not found under {root}")


def prepare(release_root: Path, output: Path) -> None:
    addon = find_addon(release_root)
    demo = find_demo(release_root)
    if output.exists():
        shutil.rmtree(output)
    (output / "addons").mkdir(parents=True)
    shutil.copytree(addon, output / "addons" / "terrain_3d")
    shutil.copytree(demo, output / "demo")
    (output / "project.godot").write_text(PROJECT, encoding="utf-8")
    (output / "Terrain3DSmoke.tscn").write_text(SCENE, encoding="utf-8")
    (output / "export_presets.cfg").write_text(EXPORT_PRESET, encoding="utf-8")
    print(f"Prepared isolated Terrain3D smoke project at {output}")


def stage_game(release_root: Path, output: Path) -> None:
    """Stage runtime files without editor scenes or scripts in the game project."""
    addon = find_addon(release_root)
    if output.exists():
        shutil.rmtree(output)
    output.parent.mkdir(parents=True, exist_ok=True)
    shutil.copytree(
        addon,
        output,
        ignore=shutil.ignore_patterns(
            "*.gd",
            "*.gd.uid",
            "*.cs",
            "*.cs.uid",
            "*.csproj",
            "*.sln",
            "brushes",
            "csharp",
            "extras",
            "menu",
            "src",
            "tools",
            "utils",
        ),
    )
    print(f"Staged Terrain3D runtime addon at {output} (zero editor scripts or scenes)")


def verify(export_dir: Path) -> None:
    files = [path for path in export_dir.rglob("*") if path.is_file()]
    gd_files = [path for path in files if path.suffix == ".gd"]
    if gd_files:
        raise ValueError(f"GDScript entered the smoke export: {gd_files}")
    if not any(path.suffix == ".exe" for path in files):
        raise ValueError("Windows smoke export has no executable")
    if not any(path.suffix == ".pck" for path in files):
        raise ValueError("Windows smoke export has no PCK")

    pck_data = b"".join(path.read_bytes() for path in files if path.suffix == ".pck")
    names = {path.name for path in files}
    has_extension = "terrain.gdextension" in names or b"terrain.gdextension" in pck_data
    has_windows_native = any(name.endswith(".dll") and "terrain.windows.release.x86_64" in name for name in names)
    has_windows_native = has_windows_native or b"libterrain.windows.release.x86_64.dll" in pck_data
    if not has_extension or not has_windows_native:
        raise ValueError("Terrain3D GDExtension or Windows native DLL was not packaged")
    print(f"Verified {len(files)} exported files: zero .gd, GDExtension and Windows native DLL packaged")


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    subparsers = parser.add_subparsers(dest="command", required=True)
    prepare_parser = subparsers.add_parser("prepare")
    prepare_parser.add_argument("--release-root", type=Path, required=True)
    prepare_parser.add_argument("--output", type=Path, required=True)
    verify_parser = subparsers.add_parser("verify")
    verify_parser.add_argument("--export-dir", type=Path, required=True)
    stage_parser = subparsers.add_parser("stage-game")
    stage_parser.add_argument("--release-root", type=Path, required=True)
    stage_parser.add_argument("--output", type=Path, required=True)
    args = parser.parse_args()
    try:
        if args.command == "prepare":
            prepare(args.release_root.resolve(), args.output.resolve())
        elif args.command == "stage-game":
            stage_game(args.release_root.resolve(), args.output.resolve())
        else:
            verify(args.export_dir.resolve())
    except (OSError, ValueError) as error:
        print(f"::error::{error}")
        return 1
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
