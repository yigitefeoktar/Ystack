#!/usr/bin/env python3
"""Build the static launcher from the published Ystack skill folders."""

import argparse
from html import escape
from pathlib import Path
import re

import yaml

ROOT = Path(__file__).resolve().parents[1]


def render_skill(path):
    source = path.read_text(encoding="utf-8")
    frontmatter = re.match(r"\A---\s*\n(.*?)\n---(?:\s*\n|$)", source, re.S)
    metadata = yaml.safe_load(frontmatter[1]) if frontmatter else {}
    name = (metadata or {}).get("name", path.parent.name)
    if name != path.parent.name or not re.fullmatch(r"[a-z0-9]+(?:-[a-z0-9]+)*", name):
        raise ValueError(f"Invalid skill name in {path}")

    interface_path = path.parent / "agents" / "openai.yaml"
    interface = {}
    if interface_path.is_file():
        config = yaml.safe_load(interface_path.read_text(encoding="utf-8")) or {}
        interface = config.get("interface") or {}

    summary = interface.get("short_description") or (metadata or {}).get("description") or ""
    summary = " ".join(summary.split())
    if not interface.get("short_description"):
        first, separator, _ = summary.partition(". ")
        summary = first + ("." if separator else "")

    token = f"${name}"
    heading = re.search(r"^# (.+)$", source[frontmatter.end():] if frontmatter else source, re.M)
    title = escape(interface.get("display_name") or (heading[1].strip() if heading else name))
    description = f"\n    <p>{escape(summary)}</p>" if summary else ""
    return f"""<li class="skill">
  <div>
    <h2>{title}</h2>{description}
    <code>{token}</code>
  </div>
  <button type="button" data-copy="{token}" aria-label="Copy {token}">Copy</button>
</li>"""


def build(root, output):
    template = (root / "launcher" / "index.html").read_text(encoding="utf-8")
    paths = sorted((root / "skills").glob("*/SKILL.md"))
    if not paths:
        raise ValueError("No Ystack skills found.")
    cards = "\n".join(render_skill(path) for path in paths)
    output.parent.mkdir(parents=True, exist_ok=True)
    output.write_text(template.replace("<!-- YSTACK_SKILLS -->", cards, 1), encoding="utf-8")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--output", type=Path, default=ROOT / "out" / "skill-launcher" / "index.html")
    args = parser.parse_args()
    build(ROOT, args.output)
