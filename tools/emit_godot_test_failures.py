#!/usr/bin/env python3
"""Emit bounded GitHub annotations from a failed Godot test run."""

from __future__ import annotations

import re
import sys


CHUNK_LINES = 20
MAX_CHUNKS = 10
FAILURE = re.compile(
    r"invalidoperationexception|assertion|test failed|test failure|failed!|orphan|did not|unable|missing|^error:",
    re.IGNORECASE,
)


def annotate(line: str) -> str:
    """Escape a log message for a GitHub workflow command."""
    return line.replace("%", "%25").replace("\r", "%0D").replace("\n", "%0A")


def main() -> int:
    lines = [line.rstrip("\r\n") for line in sys.stdin if line.strip()]
    if not lines:
        print("::error::Godot test runner produced no output")
        return 0

    chunk_count = (len(lines) + CHUNK_LINES - 1) // CHUNK_LINES
    failure_indexes = [index for index, line in enumerate(lines) if FAILURE.search(line)]
    if failure_indexes:
        first_chunk = max(0, failure_indexes[0] // CHUNK_LINES - 2)
        last_chunk = min(chunk_count, first_chunk + MAX_CHUNKS)
        first_chunk = max(0, last_chunk - MAX_CHUNKS)
    else:
        first_chunk = max(0, chunk_count - MAX_CHUNKS)
        last_chunk = chunk_count

    for chunk in range(first_chunk, last_chunk):
        start = chunk * CHUNK_LINES
        end = min(start + CHUNK_LINES, len(lines))
        message = f"Godot log lines {start + 1}-{end}:\n" + "\n".join(lines[start:end])
        print(f"::error::{annotate(message)}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
