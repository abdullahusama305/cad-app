#!/usr/bin/env python3
"""Interleave narration + keyframes + OCR into one reviewable session document.

Neither stream is usable alone: the transcript is full of "click here" and
"this panel", the frames have no explanation. Merging them on the timeline is
what makes the recording specifiable - every spoken claim sits next to the
picture that proves it, and every frame carries a citation you can jump back to.
"""
import argparse, json, re
from pathlib import Path

# UI text worth surfacing; drops the drawing-canvas noise (dimensions, coords)
NOISE = re.compile(r"^[\d\s.,:;/\\|\-+()x°'\"]*$")


def ui_text(items, limit=14):
    seen, out = set(), []
    for it in items:
        t = it["text"].strip()
        if len(t) < 2 or NOISE.match(t) or t.lower() in seen:
            continue
        seen.add(t.lower()); out.append(t)
        if len(out) >= limit:
            break
    return out


def ts(t):
    m, s = divmod(int(t), 60)
    h, m = divmod(m, 60)
    return f"{h:d}:{m:02d}:{s:02d}" if h else f"{m:d}:{s:02d}"


def main():
    p = argparse.ArgumentParser()
    p.add_argument("session"); p.add_argument("--tag", required=True)
    a = p.parse_args()
    S = Path(a.session)

    frames = json.loads((S / "frames.json").read_text())
    tr = json.loads((S / "transcript.json").read_text()) if (S / "transcript.json").exists() else {"segments": []}

    ocr = {}
    if (S / "ocr.jsonl").exists():
        for line in (S / "ocr.jsonl").read_text().splitlines():
            if line.strip():
                d = json.loads(line); ocr[d["frame"]] = d["items"]

    events = []
    for f in frames["frames"]:
        events.append((f["t"], "frame", f))
    for s in tr["segments"]:
        events.append((s["start"], "speech", s))
    events.sort(key=lambda e: (e[0], e[1] != "speech"))

    info = frames["info"]
    L = [f"# {a.tag} — session notes",
         "",
         f"- **Source:** `{Path(frames['video']).name}`",
         f"- **Length:** {ts(info['duration'])}  ·  {info['width']}x{info['height']}",
         f"- **Keyframes:** {len(frames['frames'])}  ·  **Narration segments:** {len(tr['segments'])}",
         f"- **Cite anything from this video as** `[{a.tag}@m:ss]`",
         "",
         "> Machine transcript: terminology, numbers and quiet-section repetitions may be wrong.",
         "> This generated timeline does not certify that claims or behavior were reviewed.",
         ("> OCR text is available below where detected." if any(ocr.values()) else
          "> No usable OCR text is available; inspect the frame images directly."),
         "> See extraction.yaml (when present) and docs/14-video-workflow-review.md for review scope.",
         ">",
         "> Review pass: read top to bottom, open the frame links you need, then fill",
         "> `extraction.yaml`. Anything the video does not answer goes straight into",
         "> `docs/06-open-questions.md` with its citation — do not guess.",
         "", "---", ""]

    for t, kind, d in events:
        if kind == "speech":
            L.append(f"**[{ts(t)}]** {d['text'].strip()}")
            L.append("")
        else:
            rel = f"frames/{d['file']}"
            words = ui_text(ocr.get(d["file"], []))
            mark = "📍" if d["kind"] == "anchor" else "🖼"
            L.append(f"{mark} `[{a.tag}@{ts(t)}]` [{d['file']}]({rel})")
            if words:
                L.append(f"   ↳ on screen: {' · '.join('`'+w+'`' for w in words)}")
            L.append("")

    (S / "notes.md").write_text("\n".join(L))

    # searchable flat index of every UI string seen, with where it was seen
    idx = {}
    for fr in frames["frames"]:
        for w in ui_text(ocr.get(fr["file"], []), limit=200):
            idx.setdefault(w, []).append(ts(fr["t"]))
    lines = [f"{w}\t{a.tag}@{','.join(v[:6])}" for w, v in sorted(idx.items())]
    (S / "ui-strings.tsv").write_text("\n".join(lines))
    print(f"  notes.md ({len(L)} lines) + ui-strings.tsv ({len(lines)} strings)")


if __name__ == "__main__":
    main()
