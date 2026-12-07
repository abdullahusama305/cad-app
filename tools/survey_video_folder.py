#!/usr/bin/env python3
"""Inventory a numbered recording set and create timestamped review contact sheets.

Overview sampling is a topic survey, not a complete behavioral review. Existing
sessions are never overwritten, allowing detailed extraction to follow later.
"""
import argparse
from concurrent.futures import ThreadPoolExecutor
import hashlib
import json
from pathlib import Path
import re

from PIL import Image, ImageDraw
from extract_frames import probe, grab, hms

ROOT = Path(__file__).resolve().parent.parent


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("folder", type=Path)
    parser.add_argument("--prefix", required=True)
    parser.add_argument("--manifest", type=Path, required=True)
    args = parser.parse_args()
    files = sorted(args.folder.glob("*.mp4"), key=lambda p: int(re.search(r"(\d+)$", p.stem).group()))
    videos = []
    overview = ROOT / "tmp/video-overviews"
    overview.mkdir(parents=True, exist_ok=True)
    for video in files:
        number = int(re.search(r"(\d+)$", video.stem).group())
        tag = f"{args.prefix}{number:02d}-sample2"
        output = ROOT / "research/sessions" / tag
        frames_dir = output / "frames"
        frames_dir.mkdir(parents=True, exist_ok=True)
        info = probe(video)
        times = [round((info["duration"] - 1) * i / 7, 2) for i in range(8)]
        frames = [{"n": i + 1, "t": t, "ts": hms(t), "kind": "overview", "file": f"overview_{hms(t)}.png"}
                  for i, t in enumerate(times)]
        def capture(frame):
            path = frames_dir / frame["file"]
            if not path.exists():
                grab(video, frame["t"], path)
        with ThreadPoolExecutor(max_workers=4) as pool:
            list(pool.map(capture, frames))
        metadata = {"video": str(video), "info": info, "frames": frames}
        if not (output / "frames.json").exists():
            (output / "frames.json").write_text(json.dumps(metadata, indent=2) + "\n")
        sheet = Image.new("RGB", (1280, 1552), "#eeeeee")
        draw = ImageDraw.Draw(sheet)
        for i, frame in enumerate(frames):
            x, y = i % 2 * 640, i // 2 * 388
            with Image.open(frames_dir / frame["file"]) as source:
                source.thumbnail((640, 360))
                sheet.paste(source, (x, y+28))
            draw.text((x+8, y+7), f"{tag}  {frame['ts']}", fill="black")
        sheet.save(overview / f"{tag}.jpg", quality=90)
        videos.append({"tag": tag, "path": str(video), "sha256": hashlib.sha256(video.read_bytes()).hexdigest(),
                       "duration_seconds": info["duration"], "width": info["width"], "height": info["height"],
                       "has_audio": info["has_audio"], "overview_seconds": times,
                       "review_status": "overview prepared; visual review pending",
                       "transcription_status": "pending"})
        print(f"Prepared {tag}: {info['duration']:.1f}s", flush=True)
    args.manifest.parent.mkdir(parents=True, exist_ok=True)
    args.manifest.write_text(json.dumps({"folder": str(args.folder), "inventory_date": "2026-10-16", "videos": videos}, indent=2)+"\n")


if __name__ == "__main__":
    main()
