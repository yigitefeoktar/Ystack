#!/usr/bin/env python3
"""Print the shared log location without creating files or directories."""

import argparse
import hashlib
from pathlib import Path


def id_key(identifier: str) -> str:
    return hashlib.sha256(identifier.encode("utf-8")).hexdigest()


def main() -> None:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--project", help="Verified project ID")
    parser.add_argument("--thread", help="Verified thread ID")
    args = parser.parse_args()
    if not args.project and not args.thread:
        parser.error("provide a project ID or a thread ID")

    bucket = id_key(args.project) if args.project else "standalone"
    path = Path.home() / ".ystack" / "work-logs" / bucket
    if args.thread:
        path = path / f"{id_key(args.thread)}.md"
    print(path)


if __name__ == "__main__":
    main()
