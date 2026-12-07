#!/usr/bin/env python3
"""Resume local, segment-only transcription of the inventoried source videos.

Generated speech text is unreviewed evidence. This does not mark a recording
reviewed or promote claims into the specification.
"""
import argparse
import json
import subprocess
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--model", required=True)
    parser.add_argument("--tags", nargs="*")
    parser.add_argument("--manifest", type=Path, default=ROOT / "research/references/video-manifest.json")
    args = parser.parse_args()
    manifest = json.loads(args.manifest.read_text())
    for video in manifest["videos"]:
        tag = video["tag"]
        if args.tags and tag not in args.tags:
            continue
        output = ROOT / "research/sessions" / tag
        output.mkdir(parents=True, exist_ok=True)
        if all((output / name).is_file() for name in ("transcript.json", "transcript.srt")):
            print(f"SKIP {tag}: transcript already present", flush=True)
            continue
        print(f"START {tag}", flush=True)
        with (output / "transcribe.log").open("w") as log:
            subprocess.run([
                sys.executable, str(ROOT / "tools/transcribe.py"),
                str(ROOT / video["path"]), str(output),
                "--model", args.model, "--segment-only",
            ], stdout=log, stderr=log, check=True)
        provenance = {
            "source_sha256": video["sha256"], "model": args.model,
            "word_timestamps": False, "status": "machine transcript; human review pending",
        }
        (output / "transcription-provenance.json").write_text(json.dumps(provenance, indent=2) + "\n")
        print(f"DONE {tag}", flush=True)


if __name__ == "__main__":
    main()
