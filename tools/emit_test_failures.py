#!/usr/bin/env python3
"""Emit failed TRX test results as GitHub Actions error annotations."""

from __future__ import annotations

import argparse
from pathlib import Path
import xml.etree.ElementTree as ET


def local_name(tag: str) -> str:
    return tag.rsplit("}", 1)[-1]


def escape_message(value: str) -> str:
    return value.replace("%", "%25").replace("\r", "%0D").replace("\n", "%0A")


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("trx", type=Path)
    args = parser.parse_args()
    if not args.trx.is_file():
        return 0

    root = ET.parse(args.trx).getroot()
    for result in root.iter():
        if local_name(result.tag) != "UnitTestResult" or result.attrib.get("outcome") != "Failed":
            continue
        name = result.attrib.get("testName", "Unnamed test")
        message = "Test failed without a message."
        for child in result.iter():
            if local_name(child.tag) == "Message" and child.text:
                message = child.text.strip()
                break
        print(f"::error::{escape_message(f'{name}: {message}')}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
