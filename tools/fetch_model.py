#!/usr/bin/env python3
"""Download a Whisper model into models/<name>/, surviving a flaky link.

Why not just let mlx-whisper pull it from HuggingFace: on a poor connection the
transfer stalls at 0% CPU and never errors, and `snapshot_download` does NOT
resume — each retry writes a *new* temp blob and starts from zero, so retrying
makes things strictly worse. curl does real HTTP range resume, so this picks up
where it left off and gives up only when the server does.

Run once before the first ingest:

    .venv/bin/python tools/fetch_model.py
"""
import argparse, subprocess, sys
from pathlib import Path
from urllib.request import urlopen, Request

ROOT = Path(__file__).resolve().parent.parent
BASE = "https://huggingface.co/{repo}/resolve/main/{f}"


def remote_size(url):
    r = Request(url, method="HEAD")
    with urlopen(r) as resp:                       # follows the CDN redirect
        return int(resp.headers.get("content-length", 0))


def fetch(url, dest, expect):
    have = dest.stat().st_size if dest.exists() else 0
    if expect and have == expect:
        print(f"  {dest.name}: already complete ({have/1e9:.2f}GB)")
        return True
    if have:
        print(f"  {dest.name}: resuming at {have/1e9:.2f}GB of {expect/1e9:.2f}GB")

    # --speed-limit/--speed-time turn a stall into an error so --retry can act
    rc = subprocess.run([
        "curl", "--fail", "-L", "-C", "-", "--retry", "30", "--retry-all-errors",
        "--retry-delay", "3", "--speed-limit", "20480", "--speed-time", "25",
        "-#", "-o", str(dest), url]).returncode

    now = dest.stat().st_size if dest.exists() else 0
    if expect and now != expect:
        print(f"  {dest.name}: got {now} of {expect} bytes (curl rc={rc})",
              file=sys.stderr)
        return False
    return rc == 0


def main():
    p = argparse.ArgumentParser()
    p.add_argument("--repo", default="mlx-community/whisper-large-v3-mlx",
                   help="smaller fallback: mlx-community/whisper-large-v3-turbo")
    p.add_argument("--outdir", default=None)
    p.add_argument("--weights-file", choices=["weights.npz", "weights.safetensors"],
                   default="weights.npz")
    a = p.parse_args()

    out = Path(a.outdir) if a.outdir else ROOT / "models" / a.repo.split("/")[-1]
    out.mkdir(parents=True, exist_ok=True)
    print(f"  {a.repo} -> {out}")

    ok = True
    for f in ["config.json", a.weights_file]:
        url = BASE.format(repo=a.repo, f=f)
        try:
            size = remote_size(url)
        except Exception as e:
            print(f"  {f}: cannot reach HuggingFace ({e})", file=sys.stderr)
            return 1
        ok &= fetch(url, out / f, size)

    if ok:
        print(f"\n  ready. Pass to transcribe.py with --model:\n    {out}")
        return 0
    print("\n  incomplete - rerun to resume", file=sys.stderr)
    return 1


if __name__ == "__main__":
    sys.exit(main())
