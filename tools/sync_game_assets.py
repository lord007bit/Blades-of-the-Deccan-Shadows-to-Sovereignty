#!/usr/bin/env python3
"""Stage canonical repository assets into Godot's res:// asset tree.

The root assets/ directory remains the provenance/registered source of truth.
The copied files are generated, gitignored inputs for Godot import and export.
"""

from __future__ import annotations

import argparse
from pathlib import Path
import shutil


REQUIRED_ASSETS = (
    "textures/basalt/volcanic_rock_tiles_diff_2k.jpg",
    "sky/qwantani_noon_puresky_1k.hdr",
    "blockout/wave1a_blockout_smoke.glb",
    "blockout/wave2_weapons.glb",
    "blockout/wave2_courtyard_props.glb",
    "blockout/wave3_fort_kit.glb",
    "blockout/wave3_stealth_props.glb",
    "textures/basalt/volcanic_rock_tiles_nor_gl_1k.jpg",
    "sky/qwantani_night_puresky_1k.hdr",
    "fonts/NotoSansDevanagari-Regular.ttf",
    "fonts/OFL.txt",
)


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--repo-root", type=Path, default=Path.cwd())
    args = parser.parse_args()
    root = args.repo_root.resolve()
    source_root = root / "assets"
    destination_root = root / "src" / "BladesOfTheDeccan.Game" / "assets"

    for relative in REQUIRED_ASSETS:
        source = source_root.joinpath(*relative.split("/"))
        if not source.is_file() or source.stat().st_size == 0:
            raise SystemExit(f"Required runtime asset is missing or empty: {source}")
        destination = destination_root.joinpath(*relative.split("/"))
        destination.parent.mkdir(parents=True, exist_ok=True)
        shutil.copy2(source, destination)
        print(f"Staged {relative} ({source.stat().st_size} bytes)")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
