#!/usr/bin/env python3
"""Emit useful GitHub annotations from a failed Godot test run."""

from __future__ import annotations

import re
import sys


FAILURE = re.compile(
    r"invalidoperationexception|assert|failed|failure|error|orphan|missing|did not|unable",
    re.IGNORECASE,
)


def annotate(line: str) -> str:
    """Escape a log line for a GitHub workflow command."""
    return line.replace("%", "%25").replace("\r", "%0D").replace("\n", "%0A")


def main() -> int:
    lines = [line.rstrip("\r\n") for line in sys.stdin if line.strip()]
    failures = [line for line in lines if FAILURE.search(line)]
    if not failures:
        failures = lines[-40:]
    for line in failures[-80:]:
        print(f"::error::{annotate(line)}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
