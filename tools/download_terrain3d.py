#!/usr/bin/env python3
"""Download and verify the pinned Terrain3D binary release for CI smoke tests."""

from __future__ import annotations

import argparse
import hashlib
from pathlib import Path
from urllib.request import urlopen
import zipfile


URL = "https://github.com/TokisanGames/Terrain3D/releases/download/v1.1.0-stable/Terrain3D_v1.1.0-stable.zip"
SHA256 = "51b78bc758f5759cbc8eaaab14e5cf4e8661717e265fdd760f5abf945f15b243"


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--output", type=Path, required=True)
    args = parser.parse_args()
    output = args.output.resolve()
    output.mkdir(parents=True, exist_ok=True)
    archive = output.parent / "terrain3d-1.1.0.zip"
    with urlopen(URL, timeout=180) as response, archive.open("wb") as stream:
        while chunk := response.read(1024 * 1024):
            stream.write(chunk)
    actual = hashlib.sha256(archive.read_bytes()).hexdigest()
    if actual != SHA256:
        raise SystemExit(f"Terrain3D checksum mismatch: expected {SHA256}, got {actual}")
    with zipfile.ZipFile(archive) as bundle:
        bundle.extractall(output)
    print(f"Verified Terrain3D archive: {archive.stat().st_size} bytes, SHA-256 {actual}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
