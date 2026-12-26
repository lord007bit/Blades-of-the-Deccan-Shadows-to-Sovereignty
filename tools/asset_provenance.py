#!/usr/bin/env python3
"""Shared helpers for recording lean asset outputs in the Markdown registers."""

from __future__ import annotations

from pathlib import Path, PurePosixPath


DEFAULT_FILE_CAP_BYTES = 10 * 1024**2
BAKED_EXR_CAP_BYTES = 32 * 1024**2


def is_baked_exr(path: PurePosixPath) -> bool:
    return len(path.parts) >= 3 and path.parts[:2] == ("assets", "baked") and path.suffix == ".exr"


def checked_asset_path(repo_root: Path, value: str) -> tuple[Path, PurePosixPath]:
    relative = PurePosixPath(value)
    if relative.is_absolute() or ".." in relative.parts or not relative.parts or relative.parts[0] != "assets":
        raise ValueError(f"Asset output must be a repository-relative path under assets/: {value}")
    output = repo_root.joinpath(*relative.parts)
    if not output.is_file():
        raise ValueError(f"Asset output does not exist: {value}")
    cap = BAKED_EXR_CAP_BYTES if is_baked_exr(relative) else DEFAULT_FILE_CAP_BYTES
    size = output.stat().st_size
    if size > cap:
        raise ValueError(f"Asset exceeds {cap / 1024**2:.0f} MB: {value} ({size} bytes)")
    return output, relative


def _replace_or_append_row(path: Path, row: str, key: str) -> None:
    lines = path.read_text(encoding="utf-8").splitlines()
    prefix = f"| {key} |"
    for index, line in enumerate(lines):
        if line.startswith(prefix):
            lines[index] = row
            break
    else:
        while lines and not lines[-1].strip():
            lines.pop()
        if lines and not lines[-1].startswith("|"):
            lines.append("")
        lines.append(row)
    path.write_text("\n".join(lines) + "\n", encoding="utf-8")


def record_asset(
    repo_root: Path,
    value: str,
    *,
    source: str,
    license_name: str,
    approval: str,
    notes: str,
) -> None:
    """Record one asset, replacing an existing row for the same path."""
    _, relative = checked_asset_path(repo_root, value)
    fields = (source, license_name, approval, notes)
    if any("|" in field or "\n" in field for field in fields):
        raise ValueError("Manifest fields cannot contain pipe characters or newlines")

    manifest = repo_root / "docs/assets/ASSET_MANIFEST.md"
    licenses = repo_root / "docs/assets/LICENSES.md"
    if not manifest.is_file() or not licenses.is_file():
        raise ValueError("Asset manifest and license register must exist before recording")

    row = f"| {relative.as_posix()} | {source} | {license_name} | {approval} | {notes} |"
    _replace_or_append_row(manifest, row, relative.as_posix())

    license_lines = licenses.read_text(encoding="utf-8").splitlines()
    license_prefix = f"| {license_name} |"
    if not any(line.startswith(license_prefix) for line in license_lines):
        _replace_or_append_row(
            licenses,
            f"| {license_name} | See ASSET_MANIFEST.md | Registered by asset automation. |",
            license_name,
        )
