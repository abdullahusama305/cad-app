#!/usr/bin/env python3
"""Verify every [TAG@m:ss] citation in docs/ resolves to a real session+timestamp.

Cheap insurance. Six months in, the docs are only trustworthy if the citations
are, and a citation that silently rots is worse than no citation - it launders a
guess into an observation.
"""
import json, re, sys
from pathlib import Path

CITE = re.compile(r"\[([A-Za-z0-9][\w.-]*?)@(~?)(\d+):(\d{2})(?::(\d{2}))?\]")
ROOT = Path(__file__).resolve().parent.parent


def main():
    sessions = {}
    for fj in (ROOT / "research/sessions").glob("*/frames.json"):
        d = json.loads(fj.read_text())
        sessions[fj.parent.name] = d["info"]["duration"]

    bad, total, unknown_tags = [], 0, set()
    for md in sorted((ROOT / "docs").rglob("*.md")):
        if md.name.endswith("-template.md"):   # examples, not claims
            continue
        for n, line in enumerate(md.read_text().splitlines(), 1):
            for m in CITE.finditer(line):
                total += 1
                tag, approx, a, b, c = m.groups()
                secs = (int(a) * 3600 + int(b) * 60 + int(c)) if c else (int(a) * 60 + int(b))
                loc = f"{md.relative_to(ROOT)}:{n}"
                if tag not in sessions:
                    unknown_tags.add(tag)
                    bad.append(f"{loc}  unknown session '{tag}'")
                elif secs > sessions[tag] + 1:
                    bad.append(f"{loc}  {tag}@{a}:{b} past end "
                               f"({sessions[tag]:.0f}s)")

    print(f"{total} citations across {len(sessions)} sessions")
    if unknown_tags:
        print(f"known sessions: {', '.join(sorted(sessions)) or '(none)'}")
    for b in bad:
        print(f"  FAIL  {b}")
    if not bad:
        print("  all citations resolve")
    return 1 if bad else 0


if __name__ == "__main__":
    sys.exit(main())
