#!/usr/bin/env python3
"""Validate repository documentation, asset provenance, sizes, and disk headroom.

The validator intentionally uses only the Python standard library so it can run
in the authoring container and on GitHub Actions without a package install.
"""

from __future__ import annotations

import argparse
import os
from pathlib import Path, PurePosixPath
import re
import shutil
import subprocess
import sys
from dataclasses import dataclass


REPOSITORY_CAP_BYTES = 2 * 1024**3
DEFAULT_FILE_CAP_BYTES = 10 * 1024**2
BAKED_EXR_CAP_BYTES = 32 * 1024**2
BAKED_EXR_TARGET_BYTES = 20 * 1024**2
DEFAULT_MIN_FREE_DISK_BYTES = 4 * 1024**3
WARNING_FREE_DISK_BYTES = 6 * 1024**3

PROHIBITED_SUFFIXES = {
    ".blend",
    ".blend1",
    ".fbx",
    ".psd",
    ".tif",
    ".tiff",
    ".wav",
}
ASSET_METADATA_SUFFIXES = {".gdignore", ".import", ".uid"}
PERMISSIVE_LICENSES = {
    "cc0",
    "cc0-1.0",
    "cc0 1.0",
    "mit",
    "apache-2.0",
    "apache 2.0",
    "self-authored",
    "self authored",
    "ofl-1.1",
    "ofl 1.1",
}
HUMAN_APPROVED_LICENSES = {
    "mixamo",
    "mixamo (human-approved)",
    "commercial",
    "commercial (human-approved)",
}


@dataclass(frozen=True)
class ManifestEntry:
    path: str
    source: str
    license: str
    approval: str
    notes: str


class ValidationReport:
    def __init__(self) -> None:
        self.errors: list[str] = []
        self.warnings: list[str] = []

    def error(self, message: str) -> None:
        self.errors.append(message)

    def warning(self, message: str) -> None:
        self.warnings.append(message)


def _cells(line: str) -> list[str]:
    return [cell.strip().strip("`") for cell in line.strip().strip("|").split("|")]


def _is_separator(cells: list[str]) -> bool:
    return bool(cells) and all(re.fullmatch(r":?-{3,}:?", cell) for cell in cells)


def _read_manifest(path: Path, report: ValidationReport) -> dict[str, ManifestEntry]:
    if not path.is_file():
        report.error(f"Missing manifest: {path}")
        return {}

    entries: dict[str, ManifestEntry] = {}
    for line_number, line in enumerate(path.read_text(encoding="utf-8").splitlines(), 1):
        if not line.lstrip().startswith("|"):
            continue
        cells = _cells(line)
        if len(cells) < 4 or cells[0].lower() == "path" or _is_separator(cells):
            continue
        asset_path = cells[0]
        if not asset_path.startswith("assets/"):
            continue
        if len(cells) < 5:
            report.error(f"{path}:{line_number}: manifest rows need five columns")
            continue
        if asset_path in entries:
            report.error(f"{path}:{line_number}: duplicate manifest path {asset_path}")
            continue
        entries[asset_path] = ManifestEntry(
            path=asset_path,
            source=cells[1],
            license=cells[2],
            approval=cells[3],
            notes=cells[4],
        )
    return entries


def _read_licenses(path: Path, report: ValidationReport) -> set[str]:
    if not path.is_file():
        report.error(f"Missing license register: {path}")
        return set()

    licenses: set[str] = set()
    for line in path.read_text(encoding="utf-8").splitlines():
        if not line.lstrip().startswith("|"):
            continue
        cells = _cells(line)
        if not cells or cells[0].lower() == "license" or _is_separator(cells):
            continue
        if cells[0]:
            licenses.add(cells[0])
    return licenses


def _tracked_files(root: Path, report: ValidationReport) -> list[PurePosixPath]:
    try:
        result = subprocess.run(
            ["git", "ls-files", "-z"],
            cwd=root,
            check=True,
            capture_output=True,
        )
    except (OSError, subprocess.CalledProcessError) as exc:
        report.error(f"Unable to enumerate tracked files with git ls-files: {exc}")
        return []

    return [
        PurePosixPath(os.fsdecode(item))
        for item in result.stdout.split(b"\0")
        if item
    ]


def _is_baked_exr(path: PurePosixPath) -> bool:
    return len(path.parts) >= 3 and path.parts[:2] == ("assets", "baked") and path.suffix == ".exr"


def _is_asset_metadata(path: PurePosixPath) -> bool:
    return path.suffix in ASSET_METADATA_SUFFIXES or path.name == ".gdignore"


def _validate_path(path: PurePosixPath, report: ValidationReport) -> None:
    if path.is_absolute() or ".." in path.parts or "\\" in str(path):
        report.error(f"Unsafe tracked path: {path}")
        return
    if path.parts and path.parts[0] == "incoming":
        report.error(f"Raw incoming input is tracked: {path}")
    if "raw_mixamo" in path.parts or "source_blend" in path.parts:
        report.error(f"Raw authoring directory is tracked: {path}")
    if path.suffix.lower() in PROHIBITED_SUFFIXES:
        report.error(f"Heavy/raw authoring input is tracked: {path}")


def _normalise_license(value: str) -> str:
    return " ".join(value.strip().lower().split())


def _validate_manifest(
    root: Path,
    tracked: list[PurePosixPath],
    report: ValidationReport,
) -> None:
    manifest_path = root / "docs/assets/ASSET_MANIFEST.md"
    licenses_path = root / "docs/assets/LICENSES.md"
    entries = _read_manifest(manifest_path, report)
    licenses = _read_licenses(licenses_path, report)

    asset_files = [
        path
        for path in tracked
        if path.parts and path.parts[0] == "assets" and not _is_asset_metadata(path)
    ]
    tracked_names = {path.as_posix() for path in asset_files}

    for path in asset_files:
        name = path.as_posix()
        entry = entries.get(name)
        if entry is None:
            report.error(f"Asset has no manifest entry: {name}")
            continue
        if not entry.source or not entry.license or not entry.approval:
            report.error(f"Manifest entry is incomplete: {name}")
            continue
        if entry.license not in licenses:
            report.error(f"License is absent from LICENSES.md: {name} ({entry.license})")

        normalised = _normalise_license(entry.license)
        if normalised in HUMAN_APPROVED_LICENSES:
            approval = _normalise_license(entry.approval)
            if "human-approved" not in approval and "human approved" not in approval:
                report.error(
                    f"{name}: {entry.license} requires an explicit human-approved tag"
                )
            # Human-approved Mixamo/commercial runtime assets are intentionally
            # not a hard CI failure under the approved Asset Commit Policy Override.
        elif normalised not in PERMISSIVE_LICENSES:
            report.error(f"Unsupported license for {name}: {entry.license}")

    for name in sorted(set(entries) - tracked_names):
        report.error(f"Manifest entry does not match a tracked asset: {name}")


def _validate_sizes_and_disk(
    root: Path,
    tracked: list[PurePosixPath],
    min_free_bytes: int,
    report: ValidationReport,
) -> None:
    total_bytes = 0
    for path in tracked:
        _validate_path(path, report)
        file_path = root.joinpath(*path.parts)
        try:
            size = file_path.stat().st_size
        except OSError as exc:
            report.error(f"Unable to stat tracked file {path}: {exc}")
            continue
        total_bytes += size
        if _is_baked_exr(path):
            if size > BAKED_EXR_CAP_BYTES:
                report.error(
                    f"Baked EXR exceeds 32 MB: {path} ({size / 1024**2:.2f} MiB)"
                )
            elif size > BAKED_EXR_TARGET_BYTES:
                report.warning(
                    f"Baked EXR exceeds the 20 MB target: {path} ({size / 1024**2:.2f} MiB)"
                )
        elif size > DEFAULT_FILE_CAP_BYTES:
            report.error(
                f"Tracked file exceeds 10 MB: {path} ({size / 1024**2:.2f} MiB)"
            )

    if total_bytes > REPOSITORY_CAP_BYTES:
        report.error(
            f"Tracked repository exceeds 2 GB: {total_bytes / 1024**3:.2f} GiB"
        )

    try:
        free_bytes = shutil.disk_usage(root).free
    except OSError as exc:
        report.error(f"Unable to check disk headroom: {exc}")
        return
    if free_bytes < min_free_bytes:
        report.error(
            f"Free disk headroom is below {min_free_bytes / 1024**3:.1f} GiB: "
            f"{free_bytes / 1024**3:.2f} GiB"
        )
    elif free_bytes < WARNING_FREE_DISK_BYTES:
        report.warning(
            f"Free disk headroom is below 6 GiB: {free_bytes / 1024**3:.2f} GiB"
        )


def _validate_document_layout(root: Path, report: ValidationReport) -> None:
    expected = (
        "docs/CONCEPT_AND_ARCHITECTURE_BLUEPRINT.md",
        "docs/AI_AGENT_SKILLS_MCP_AND_STACK_AUDIT.md",
    )
    for name in expected:
        if not (root / name).is_file():
            report.error(f"Missing authoritative document: {name}")
    for name in (
        "concept_and_architecture_blueprint.md",
        "ai_agent_skills_mcp_servers_engine_stack_audit.md",
    ):
        if (root / name).exists():
            report.error(f"Duplicate root document must be removed: {name}")

    attributes = root / ".gitattributes"
    if attributes.is_file() and re.search(r"\blfs\b", attributes.read_text(encoding="utf-8"), re.I):
        report.error("GitHub LFS is prohibited; remove lfs filters from .gitattributes")


def validate(root: Path, min_free_bytes: int) -> ValidationReport:
    report = ValidationReport()
    root = root.resolve()
    _validate_document_layout(root, report)
    tracked = _tracked_files(root, report)
    _validate_sizes_and_disk(root, tracked, min_free_bytes, report)
    _validate_manifest(root, tracked, report)
    return report


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument(
        "--repo-root",
        type=Path,
        default=Path.cwd(),
        help="Repository root (default: current directory)",
    )
    parser.add_argument(
        "--min-free-gb",
        type=float,
        default=4.0,
        help="Minimum free disk in GiB (default: 4)",
    )
    args = parser.parse_args()
    if args.min_free_gb < 0:
        parser.error("--min-free-gb must be non-negative")

    report = validate(args.repo_root, int(args.min_free_gb * 1024**3))
    for warning in report.warnings:
        print(f"WARNING: {warning}")
    for error in report.errors:
        print(f"ERROR: {error}", file=sys.stderr)
    if report.errors:
        print(f"Validation failed with {len(report.errors)} error(s).", file=sys.stderr)
        return 1
    print("Validation passed: docs, manifest/licenses, size caps, Git policy, and disk headroom.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
