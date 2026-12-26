#!/usr/bin/env python3
"""Emit bounded GitHub annotations from a failed Godot test run."""

from __future__ import annotations

import sys


CHUNK_LINES = 100
MAX_CHUNKS = 12


def annotate(line: str) -> str:
    """Escape a log message for a GitHub workflow command."""
    return line.replace("%", "%25").replace("\r", "%0D").replace("\n", "%0A")


def main() -> int:
    lines = [line.rstrip("\r\n") for line in sys.stdin if line.strip()]
    if not lines:
        print("::error::Godot test runner produced no output")
        return 0

    chunk_count = (len(lines) + CHUNK_LINES - 1) // CHUNK_LINES
    if chunk_count <= MAX_CHUNKS:
        ranges = [(start, min(start + CHUNK_LINES, len(lines))) for start in range(0, len(lines), CHUNK_LINES)]
    else:
        ranges = [(start, start + CHUNK_LINES) for start in range(0, (MAX_CHUNKS - 1) * CHUNK_LINES, CHUNK_LINES)]
        ranges.append((len(lines) - CHUNK_LINES, len(lines)))

    for start, end in ranges:
        message = f"Godot log lines {start + 1}-{end}:\n" + "\n".join(lines[start:end])
        print(f"::error::{annotate(message)}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
