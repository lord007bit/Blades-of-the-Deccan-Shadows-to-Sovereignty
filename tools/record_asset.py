#!/usr/bin/env python3
"""Register a lean, self-authored or human-approved asset output."""

from __future__ import annotations

import argparse
from pathlib import Path

from asset_provenance import record_asset


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--repo-root", type=Path, default=Path.cwd())
    parser.add_argument("--path", required=True)
    parser.add_argument("--source", required=True)
    parser.add_argument("--license", required=True, dest="license_name")
    parser.add_argument("--approval", required=True)
    parser.add_argument("--notes", default="")
    args = parser.parse_args()
    record_asset(
        args.repo_root.resolve(),
        args.path,
        source=args.source,
        license_name=args.license_name,
        approval=args.approval,
        notes=args.notes,
    )
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
