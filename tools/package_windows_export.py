#!/usr/bin/env python3
"""Recursively package and verify a Godot .NET Windows export.

The verifier intentionally uses only the Python standard library so it runs on
both Ubuntu and native Windows GitHub runners. It fails closed when the .NET
payload directory, managed assemblies, or native runtime files are incomplete.
"""

from __future__ import annotations

import argparse
import os
from pathlib import Path, PurePosixPath
import shutil
import sys
import zipfile


REQUIRED_PAYLOAD_FILES = (
    "BladesOfTheDeccan.Game.dll",
    "BladesOfTheDeccan.Core.dll",
    "GodotSharp.dll",
    "BladesOfTheDeccan.Game.deps.json",
    "BladesOfTheDeccan.Game.runtimeconfig.json",
    "coreclr.dll",
    "hostfxr.dll",
    "hostpolicy.dll",
    "System.Private.CoreLib.dll",
)


class ExportVerificationError(RuntimeError):
    """Raised when an export is incomplete or unsafe to package."""


def _workflow_command_text(message: str) -> str:
    """Escape a message for a GitHub Actions workflow command."""
    return message.replace("%", "%25").replace("\r", "%0D").replace("\n", "%0A")


def _relative_files(root: Path) -> set[str]:
    return {
        path.relative_to(root).as_posix()
        for path in root.rglob("*")
        if path.is_file()
    }


def _relative_directories(root: Path) -> set[str]:
    return {
        path.relative_to(root).as_posix()
        for path in root.rglob("*")
        if path.is_dir()
    }


def _payload_directories(root: Path) -> list[Path]:
    return sorted(
        (
            path
            for path in root.rglob("data_*_windows_x86_64")
            if path.is_dir()
        ),
        key=lambda path: path.as_posix(),
    )


def verify_export_tree(
    export_dir: Path,
    unzipped_dir: Path,
    require_terrain3d: bool = False,
) -> Path:
    """Verify the extracted tree and return its .NET payload directory."""
    if not export_dir.is_dir():
        raise ExportVerificationError(f"Export directory does not exist: {export_dir}")
    if not unzipped_dir.is_dir():
        raise ExportVerificationError(f"Unzipped directory does not exist: {unzipped_dir}")

    gd_files = sorted(
        path.relative_to(unzipped_dir).as_posix()
        for path in unzipped_dir.rglob("*.gd")
        if path.is_file()
    )
    if gd_files:
        raise ExportVerificationError(
            "GDScript found in the unzipped Windows export: " + ", ".join(gd_files)
        )

    if require_terrain3d:
        names = {path.name for path in unzipped_dir.rglob("*") if path.is_file()}
        pck_data = b"".join(
            path.read_bytes()
            for path in unzipped_dir.rglob("*.pck")
            if path.is_file()
        )
        has_extension = "terrain.gdextension" in names or b"terrain.gdextension" in pck_data
        has_windows_native = any(
            name.endswith(".dll") and "terrain.windows.release.x86_64" in name
            for name in names
        ) or b"libterrain.windows.release.x86_64.dll" in pck_data
        if not has_extension or not has_windows_native:
            raise ExportVerificationError(
                "Terrain3D GDExtension or Windows release native DLL was not packaged"
            )

    expected_files = _relative_files(export_dir)
    actual_files = _relative_files(unzipped_dir)
    missing_files = sorted(expected_files - actual_files)
    extra_files = sorted(actual_files - expected_files)
    if missing_files or extra_files:
        raise ExportVerificationError(
            "Archive tree differs from export; "
            f"missing={missing_files[:12]}, extra={extra_files[:12]}"
        )

    expected_directories = _relative_directories(export_dir)
    actual_directories = _relative_directories(unzipped_dir)
    if expected_directories != actual_directories:
        raise ExportVerificationError(
            "Archive directory tree differs from export; "
            f"missing={sorted(expected_directories - actual_directories)[:12]}, "
            f"extra={sorted(actual_directories - expected_directories)[:12]}"
        )

    payloads = _payload_directories(unzipped_dir)
    if len(payloads) != 1:
        raise ExportVerificationError(
            "Expected exactly one data_*_windows_x86_64 payload directory; "
            f"found {len(payloads)}. Root entries: "
            f"{sorted(path.name for path in unzipped_dir.iterdir())}"
        )

    payload = payloads[0]
    missing_payload = [
        name for name in REQUIRED_PAYLOAD_FILES if not (payload / name).is_file()
    ]
    if missing_payload:
        raise ExportVerificationError(
            f"Incomplete .NET payload in {payload.name}; missing: {missing_payload}"
        )

    root_executables = [path for path in unzipped_dir.glob("*.exe") if path.is_file()]
    root_pcks = [path for path in unzipped_dir.glob("*.pck") if path.is_file()]
    if not root_executables or not root_pcks:
        raise ExportVerificationError(
            "Windows export must contain a root .exe and .pck; "
            f"exe={len(root_executables)}, pck={len(root_pcks)}"
        )

    return payload


def _check_archive_members(archive: zipfile.ZipFile) -> None:
    for member in archive.infolist():
        path = PurePosixPath(member.filename)
        if path.is_absolute() or ".." in path.parts or "\\" in member.filename:
            raise ExportVerificationError(f"Unsafe archive member: {member.filename}")


def package_and_verify(
    export_dir: Path,
    archive: Path,
    unzipped_dir: Path,
    require_terrain3d: bool = False,
) -> Path:
    """Zip the complete export, extract it, and verify the resulting tree."""
    export_dir = export_dir.resolve()
    archive = archive.resolve()
    unzipped_dir = unzipped_dir.resolve()
    if not export_dir.is_dir():
        raise ExportVerificationError(f"Export directory does not exist: {export_dir}")
    if archive == export_dir or export_dir in archive.parents:
        raise ExportVerificationError("Archive must be outside the export directory.")
    if unzipped_dir == export_dir or export_dir in unzipped_dir.parents:
        raise ExportVerificationError("Unzipped directory must be outside the export directory.")

    archive.parent.mkdir(parents=True, exist_ok=True)
    if archive.exists():
        archive.unlink()
    if unzipped_dir.exists():
        shutil.rmtree(unzipped_dir)
    unzipped_dir.mkdir(parents=True)

    with zipfile.ZipFile(archive, "w", compression=zipfile.ZIP_DEFLATED) as output:
        for root, directories, files in os.walk(export_dir):
            root_path = Path(root)
            for directory in sorted(directories):
                directory_path = root_path / directory
                relative = directory_path.relative_to(export_dir).as_posix()
                output.writestr(relative.rstrip("/") + "/", "")
            for filename in sorted(files):
                file_path = root_path / filename
                relative = file_path.relative_to(export_dir).as_posix()
                output.write(file_path, relative)

    with zipfile.ZipFile(archive, "r") as input_archive:
        _check_archive_members(input_archive)
        input_archive.extractall(unzipped_dir)

    return verify_export_tree(export_dir, unzipped_dir, require_terrain3d)


def extract_and_verify(
    export_dir: Path,
    archive: Path,
    unzipped_dir: Path,
    require_terrain3d: bool = False,
) -> Path:
    """Extract an existing archive and verify it without modifying the archive."""
    export_dir = export_dir.resolve()
    archive = archive.resolve()
    unzipped_dir = unzipped_dir.resolve()
    if not archive.is_file():
        raise ExportVerificationError(f"Archive does not exist: {archive}")
    if export_dir in archive.parents or unzipped_dir in archive.parents:
        raise ExportVerificationError("Archive must be outside the export and extraction directories.")
    if unzipped_dir == export_dir or export_dir in unzipped_dir.parents:
        raise ExportVerificationError("Unzipped directory must be outside the export directory.")
    if unzipped_dir.exists():
        shutil.rmtree(unzipped_dir)
    unzipped_dir.mkdir(parents=True)
    with zipfile.ZipFile(archive, "r") as input_archive:
        _check_archive_members(input_archive)
        input_archive.extractall(unzipped_dir)
    return verify_export_tree(export_dir, unzipped_dir, require_terrain3d)


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--export-dir", type=Path, required=True)
    parser.add_argument("--archive", type=Path, required=True)
    parser.add_argument("--unzipped-dir", type=Path, required=True)
    parser.add_argument(
        "--require-terrain3d",
        action="store_true",
        help="Require the Terrain3D GDExtension and Windows release native DLL.",
    )
    mode = parser.add_mutually_exclusive_group()
    mode.add_argument(
        "--verify-only",
        action="store_true",
        help="Verify an existing export/unzipped pair without creating a ZIP.",
    )
    mode.add_argument(
        "--extract-existing",
        action="store_true",
        help="Extract and verify an existing ZIP without modifying it.",
    )
    args = parser.parse_args()
    try:
        if args.extract_existing:
            payload = extract_and_verify(
                args.export_dir,
                args.archive,
                args.unzipped_dir,
                args.require_terrain3d,
            )
        elif args.verify_only:
            payload = verify_export_tree(
                args.export_dir.resolve(),
                args.unzipped_dir.resolve(),
                args.require_terrain3d,
            )
        else:
            payload = package_and_verify(
                args.export_dir,
                args.archive,
                args.unzipped_dir,
                args.require_terrain3d,
            )
    except (ExportVerificationError, OSError, zipfile.BadZipFile) as error:
        message = _workflow_command_text(f"ERROR: {error}")
        print(f"::error::{message}", file=sys.stderr)
        return 1

    print(f"Windows Release archive: {args.archive}")
    if args.archive.is_file():
        print(f"Archive size: {args.archive.stat().st_size} bytes")
    print(f"Verified .NET payload: {payload}")
    print(f"Required payload files verified: {len(REQUIRED_PAYLOAD_FILES)}")
    print("Recursive archive tree and zero-.gd assertions passed")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
