#!/usr/bin/env python3
"""OCR every keyframe with macOS Vision.

This is the step people skip and then regret. Engineering UIs are dense with
text - ribbon tabs, panel titles, field labels, units, table headers, dialog
captions. OCR turns the video into a *searchable index of the entire UI*, which
is how the screen/field inventory gets built without re-watching anything.
"""
import argparse, json, sys
from pathlib import Path


def main():
    p = argparse.ArgumentParser()
    p.add_argument("framedir"); p.add_argument("out")
    p.add_argument("--min-conf", type=float, default=0.35)
    a = p.parse_args()

    try:
        from ocrmac import ocrmac
    except ImportError:
        print("  ! ocrmac not installed - skipping OCR", file=sys.stderr)
        Path(a.out).write_text("")
        return

    frames = sorted(Path(a.framedir).glob("*.png"))
    with open(a.out, "w") as fh:
        for i, f in enumerate(frames, 1):
            try:
                res = ocrmac.OCR(str(f), language_preference=["en-US"]).recognize()
            except Exception as e:
                print(f"  ! {f.name}: {e}", file=sys.stderr); continue
            items = [{"text": t, "conf": round(c, 3),
                      "box": [round(v, 4) for v in b]}
                     for t, c, b in res if c >= a.min_conf and t.strip()]
            fh.write(json.dumps({"frame": f.name, "items": items}) + "\n")
            if i % 25 == 0:
                print(f"  ocr {i}/{len(frames)}", file=sys.stderr)
    print(f"  OCR'd {len(frames)} frames -> {a.out}", file=sys.stderr)


if __name__ == "__main__":
    main()
