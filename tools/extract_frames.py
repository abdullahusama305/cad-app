#!/usr/bin/env python3
"""Extract semantically-distinct keyframes from a screen recording.

Strategy (tuned for UI recordings, not movies):
  pass 1  sample at --fps into a tiny greyscale buffer, find timestamps where
          the screen CHANGED vs the last kept frame and has since SETTLED
          (so we capture the finished dialog, not the animation mid-flight)
  pass 2  seek the original video at those timestamps and write full-res PNGs

Global scene-detection is wrong here: a dropdown opening is a tiny pixel delta
but a big semantic one, while scrolling a drawing canvas is the reverse. So we
count *changed pixels* on a downscaled frame, which fires on localised UI
changes, and gate it on stability.
"""
import argparse, json, subprocess, sys
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path

W, H = 160, 90          # downscale for change detection
NPX = W * H


def probe(video):
    out = subprocess.run(
        ["ffprobe", "-v", "error", "-print_format", "json",
         "-show_format", "-show_streams", str(video)],
        capture_output=True, text=True, check=True).stdout
    d = json.loads(out)
    v = next(s for s in d["streams"] if s["codec_type"] == "video")
    return {
        "duration": float(d["format"]["duration"]),
        "width": v["width"], "height": v["height"],
        "fps": eval(v["r_frame_rate"]) if "/" in v["r_frame_rate"] else float(v["r_frame_rate"]),
        "size_bytes": int(d["format"]["size"]),
        "has_audio": any(s["codec_type"] == "audio" for s in d["streams"]),
    }


def changed_timestamps(video, fps, thresh_pct, pix_delta, settle_pct,
                       min_gap, max_hold):
    """Return timestamps (s) where the UI changed and then settled."""
    import numpy as np
    proc = subprocess.Popen(
        ["ffmpeg", "-v", "error", "-i", str(video),
         "-vf", f"fps={fps},scale={W}:{H}:flags=area,format=gray",
         "-f", "rawvideo", "-pix_fmt", "gray", "-"],
        stdout=subprocess.PIPE)

    keep, last_kept, prev = [], None, None
    pending_since = None
    i = -1
    while True:
        buf = proc.stdout.read(NPX)
        if len(buf) < NPX:
            break
        i += 1
        t = i / fps
        f = np.frombuffer(buf, dtype=np.uint8).astype(np.int16)

        if last_kept is None:                       # always keep frame 0
            keep.append(t); last_kept = f; prev = f
            continue

        d_kept = (np.abs(f - last_kept) > pix_delta).sum() / NPX * 100
        d_prev = (np.abs(f - prev) > pix_delta).sum() / NPX * 100
        prev = f

        if d_kept < thresh_pct:                     # nothing new on screen
            pending_since = None
            continue

        if pending_since is None:
            pending_since = t
        held = t - pending_since
        settled = d_prev < settle_pct

        if (settled or held >= max_hold) and (t - keep[-1]) >= min_gap:
            keep.append(t); last_kept = f; pending_since = None

    proc.stdout.close(); proc.wait()
    return keep


def grab(video, t, dest):
    subprocess.run(["ffmpeg", "-v", "error", "-y", "-ss", f"{t:.3f}",
                    "-i", str(video), "-frames:v", "1", str(dest)], check=True)


def hms(t):
    h, r = divmod(int(t), 3600); m, s = divmod(r, 60)
    return f"{h:02d}h{m:02d}m{s:02d}s"


def main():
    p = argparse.ArgumentParser()
    p.add_argument("video"); p.add_argument("outdir")
    p.add_argument("--fps", type=float, default=2.0, help="sampling rate")
    p.add_argument("--thresh", type=float, default=0.45,
                   help="%% of pixels that must change to count as a new screen")
    p.add_argument("--pix-delta", type=int, default=12,
                   help="per-pixel grey delta counted as changed")
    p.add_argument("--settle", type=float, default=0.20,
                   help="%% change between samples below which screen is 'settled'")
    p.add_argument("--min-gap", type=float, default=0.75, help="min seconds between frames")
    p.add_argument("--max-hold", type=float, default=4.0,
                   help="force a frame after this long of continuous motion")
    p.add_argument("--anchors", help="transcript.json - force a frame per segment")
    p.add_argument("--max-frames", type=int, default=500)
    a = p.parse_args()

    out = Path(a.outdir); out.mkdir(parents=True, exist_ok=True)
    info = probe(a.video)
    print(f"  {info['width']}x{info['height']} {info['fps']:.1f}fps "
          f"{info['duration']:.0f}s audio={info['has_audio']}", file=sys.stderr)

    ts = changed_timestamps(a.video, a.fps, a.thresh, a.pix_delta,
                            a.settle, a.min_gap, a.max_hold)
    print(f"  {len(ts)} change frames", file=sys.stderr)

    anchors = []
    if a.anchors and Path(a.anchors).exists():
        segs = json.loads(Path(a.anchors).read_text()).get("segments", [])
        anchors = [s["start"] + 0.4 for s in segs]        # just after speech starts
        print(f"  + {len(anchors)} narration anchors", file=sys.stderr)

    merged, seen = [], []
    for t, kind in sorted([(t, "change") for t in ts] + [(t, "anchor") for t in anchors]):
        if seen and t - seen[-1] < a.min_gap:
            continue
        seen.append(t); merged.append((t, kind))

    if len(merged) > a.max_frames:
        print(f"  ! {len(merged)} frames > --max-frames; raise --thresh to cut noise",
              file=sys.stderr)
        merged = merged[:a.max_frames]

    jobs = []
    for n, (t, kind) in enumerate(merged, 1):
        name = f"f{n:04d}_{hms(t)}.png"
        jobs.append({"n": n, "t": round(t, 2), "ts": hms(t), "kind": kind, "file": name})

    with ThreadPoolExecutor(max_workers=6) as ex:
        list(ex.map(lambda j: grab(a.video, j["t"], out / j["file"]), jobs))

    (out.parent / "frames.json").write_text(json.dumps(
        {"video": str(a.video), "info": info, "frames": jobs}, indent=2))
    print(f"  wrote {len(jobs)} frames -> {out}", file=sys.stderr)


if __name__ == "__main__":
    main()
