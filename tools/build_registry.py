#!/usr/bin/env python3
"""Merge every research/sessions/*/extraction.yaml into the feature registry.

Generated rather than hand-maintained so the citations stay trustworthy and so
duplicate/conflicting rows across videos surface instead of hiding. Rewrites only
the table bodies in docs/02-feature-registry.md, leaving the prose alone.
"""
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
REG = ROOT / "docs/02-feature-registry.md"
HDR = "| ID | Area | Feature | Priority | Cplx | Evidence | Source | Status |"


def cell(v):
    return str(v).replace("\n", " ").replace("|", "\\|").strip() if v else "—"


def main():
    try:
        import yaml
    except ImportError:
        sys.exit("pip install pyyaml")

    rows, dupes, stats = [], {}, {"sessions": 0, "unfilled": 0}
    for f in sorted((ROOT / "research/sessions").glob("*/extraction.yaml")):
        d = yaml.safe_load(f.read_text()) or {}
        stats["sessions"] += 1
        feats = [x for x in (d.get("features") or []) if x and x.get("id")]
        if not feats:
            stats["unfilled"] += 1
            continue
        for x in feats:
            rows.append(x)
            dupes.setdefault(str(x.get("name", "")).lower(), []).append(
                f"{x['id']} ({f.parent.name})")

    rows.sort(key=lambda r: str(r.get("id")))
    body = [HDR, "|---|---|---|---|---|---|---|---|"] + [
        "| " + " | ".join(cell(r.get(k)) for k in
        ("id", "area", "name", "priority", "complexity", "evidence", "src", "status"))
        + " |" for r in rows]

    txt = REG.read_text()
    if HDR in txt:
        pre, rest = txt.split(HDR, 1)
        rest = rest.split("\n\n", 1)[1] if "\n\n" in rest else ""
        REG.write_text(pre + "\n".join(body) + "\n\n" + rest)
    else:
        sys.exit(f"header row not found in {REG}")

    print(f"{len(rows)} features from {stats['sessions']} sessions "
          f"({stats['unfilled']} extraction.yaml still unfilled)")
    for name, ids in dupes.items():
        if len(ids) > 1:
            print(f"  ! same feature named in {len(ids)} places: {', '.join(ids)}")
    if rows:
        musts = sum(1 for r in rows if r.get("priority") == "must")
        print(f"  {musts}/{len(rows)} marked 'must'"
              + ("  <- too many; prioritise harder" if musts > len(rows) * 0.2 else ""))


if __name__ == "__main__":
    main()
