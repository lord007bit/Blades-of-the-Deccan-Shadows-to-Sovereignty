#!/usr/bin/env python3
"""Fetch lean Tier 1 assets and record their provenance.

This script is intended for GitHub Actions runners with outbound network access.
It does not run during the local Wave 1A scaffold validation.
"""

from __future__ import annotations

import argparse
import json
from pathlib import Path, PurePosixPath
import shutil
import sys
import tempfile
from urllib.error import URLError
from urllib.parse import urlparse
from urllib.request import Request, urlopen
import zipfile

from asset_provenance import record_asset


USER_AGENT = "BladesOfTheDeccanAssetTool/1.0"
NOTO_RELEASE = "NotoSansDevanagari-v2.007"
NOTO_ZIP_URL = (
    "https://github.com/notofonts/devanagari/releases/download/"
    f"{NOTO_RELEASE}/{NOTO_RELEASE}.zip"
)
NOTO_OFL_URL = (
    "https://raw.githubusercontent.com/notofonts/devanagari/"
    f"{NOTO_RELEASE}/OFL.txt"
)
NOTO_FONT_MEMBER = "NotoSansDevanagari/full/ttf/NotoSansDevanagari-Regular.ttf"


def download(url: str, destination: Path) -> None:
    destination.parent.mkdir(parents=True, exist_ok=True)
    request = Request(url, headers={"User-Agent": USER_AGENT})
    try:
        with urlopen(request, timeout=120) as response, destination.open("wb") as stream:
            shutil.copyfileobj(response, stream)
    except URLError as exc:
        raise RuntimeError(f"Unable to download {url}: {exc}") from exc


def fetch_json(url: str) -> dict:
    request = Request(url, headers={"User-Agent": USER_AGENT, "Accept": "application/json"})
    with urlopen(request, timeout=60) as response:
        return json.load(response)


def _copy_zip_member(archive: zipfile.ZipFile, name: str, output: Path) -> None:
    output.parent.mkdir(parents=True, exist_ok=True)
    with archive.open(name) as source, output.open("wb") as destination:
        shutil.copyfileobj(source, destination)


def _asset_output(repo_root: Path, value: str) -> Path:
    relative = PurePosixPath(value)
    if relative.is_absolute() or ".." in relative.parts or not relative.parts or relative.parts[0] != "assets":
        raise ValueError(f"Output must be a repository-relative path under assets/: {value}")
    return repo_root.joinpath(*relative.parts)


def fetch_devanagari_font(repo_root: Path, output_value: str, license_value: str) -> None:
    output = _asset_output(repo_root, output_value)
    license_output = _asset_output(repo_root, license_value)
    with tempfile.TemporaryDirectory(prefix="blades-noto-") as temporary:
        temporary_path = Path(temporary)
        archive_path = temporary_path / "noto.zip"
        download(NOTO_ZIP_URL, archive_path)
        with zipfile.ZipFile(archive_path) as archive:
            font_members = [
                info for info in archive.infolist() if info.filename == NOTO_FONT_MEMBER
            ]
            if len(font_members) != 1:
                ttf_members = [
                    info.filename
                    for info in archive.infolist()
                    if info.filename.lower().endswith(".ttf")
                ]
                raise RuntimeError(
                    f"The pinned Noto release did not contain exactly one {NOTO_FONT_MEMBER}; "
                    "refusing an unversioned fallback. "
                    f"TTF members: {', '.join(ttf_members) or 'none'}"
                )
            _copy_zip_member(archive, font_members[0].filename, output)
            ofl_members = [
                info
                for info in archive.infolist()
                if PurePosixPath(info.filename).name == "OFL.txt"
            ]
            if ofl_members:
                _copy_zip_member(archive, ofl_members[0].filename, license_output)
            else:
                download(NOTO_OFL_URL, license_output)

    record_asset(
        repo_root,
        output_value,
        source=NOTO_ZIP_URL,
        license_name="OFL-1.1",
        approval="autonomous Tier 1 font fetch",
        notes=f"Noto Sans Devanagari regular from {NOTO_RELEASE}",
    )
    record_asset(
        repo_root,
        license_value,
        source=NOTO_OFL_URL,
        license_name="OFL-1.1",
        approval="autonomous Tier 1 font fetch",
        notes="Upstream SIL Open Font License text",
    )


def _select_polyhaven_url(
    metadata: dict,
    *,
    asset_id: str,
    kind: str,
    resolution: str,
    map_name: str | None,
    format_name: str | None,
) -> tuple[str, str]:
    selected_format = format_name or ("hdr" if kind == "hdri" else "jpg")
    try:
        if kind == "hdri":
            container = metadata["hdri"]
        else:
            if not map_name:
                raise ValueError("--map is required for a Poly Haven texture")
            container = metadata[map_name]
        resolution_data = container[resolution]
        format_data = resolution_data[selected_format]
        url = format_data["url"]
    except (KeyError, TypeError) as exc:
        raise RuntimeError(
            f"Poly Haven asset {asset_id} does not expose {kind}/{resolution}/"
            f"{selected_format}; inspect its files API response"
        ) from exc
    if not isinstance(url, str) or not url.startswith("https://"):
        raise RuntimeError(f"Poly Haven returned an invalid URL for {asset_id}")
    return url, selected_format


def fetch_polyhaven(
    repo_root: Path,
    *,
    asset_id: str,
    kind: str,
    resolution: str,
    map_name: str | None,
    format_name: str | None,
    output_value: str,
) -> None:
    metadata = fetch_json(f"https://api.polyhaven.com/files/{asset_id}")
    url, selected_format = _select_polyhaven_url(
        metadata,
        asset_id=asset_id,
        kind=kind,
        resolution=resolution,
        map_name=map_name,
        format_name=format_name,
    )
    output = _asset_output(repo_root, output_value)
    if not output.suffix:
        output = output.with_suffix(Path(urlparse(url).path).suffix)
        output_value = output.relative_to(repo_root).as_posix()
    download(url, output)
    record_asset(
        repo_root,
        output_value,
        source=f"https://polyhaven.com/a/{asset_id}",
        license_name="CC0",
        approval="autonomous Tier 1 CC0 fetch",
        notes=f"{asset_id} {kind} {resolution} {selected_format}",
    )


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--repo-root", type=Path, default=Path.cwd())
    subparsers = parser.add_subparsers(dest="command", required=True)

    font = subparsers.add_parser("devanagari-font", help="Fetch the pinned OFL Noto font")
    font.add_argument("--output", default="assets/fonts/NotoSansDevanagari-Regular.ttf")
    font.add_argument("--license-output", default="assets/fonts/OFL.txt")

    polyhaven = subparsers.add_parser("polyhaven", help="Fetch one lean CC0 Poly Haven map")
    polyhaven.add_argument("--asset-id", required=True)
    polyhaven.add_argument("--kind", choices=("hdri", "texture"), default="hdri")
    polyhaven.add_argument("--resolution", choices=("1k", "2k"), default="1k")
    polyhaven.add_argument("--map", dest="map_name")
    polyhaven.add_argument("--format", dest="format_name")
    polyhaven.add_argument("--output", required=True)

    args = parser.parse_args()
    root = args.repo_root.resolve()
    try:
        if args.command == "devanagari-font":
            fetch_devanagari_font(root, args.output, args.license_output)
        else:
            fetch_polyhaven(
                root,
                asset_id=args.asset_id,
                kind=args.kind,
                resolution=args.resolution,
                map_name=args.map_name,
                format_name=args.format_name,
                output_value=args.output,
            )
    except Exception as exc:
        print(f"::error::{exc}", file=sys.stderr)
        raise
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
