#!/usr/bin/env python3
"""Transcribe narration with timestamps, primed with the domain glossary.

The glossary prompt matters more than the model size here: without it Whisper
turns "ligature", "cog", "lap splice", "AS 3600" into nonsense, and those are
exactly the words the spec is made of.
"""
import argparse, json, subprocess, sys
from pathlib import Path

# Prefer the locally fetched copy (tools/fetch_model.py); fall back to the hub.
LOCAL = Path(__file__).resolve().parent.parent / "models/whisper-large-v3-mlx"
MODEL = str(LOCAL) if LOCAL.is_dir() else "mlx-community/whisper-large-v3-mlx"


def extract_audio(video, wav):
    subprocess.run(["ffmpeg", "-v", "error", "-y", "-i", str(video),
                    "-vn", "-ac", "1", "-ar", "16000", "-c:a", "pcm_s16le",
                    str(wav)], check=True)


def srt_time(t):
    h, r = divmod(t, 3600); m, s = divmod(r, 60)
    return f"{int(h):02d}:{int(m):02d}:{int(s):02d},{int((s % 1) * 1000):03d}"


def main():
    p = argparse.ArgumentParser()
    p.add_argument("video"); p.add_argument("outdir")
    p.add_argument("--model", default=MODEL)
    p.add_argument("--prompt-file", default=str(Path(__file__).parent / "glossary_prompt.txt"))
    p.add_argument("--segment-only", action="store_true",
                   help="retain segment timestamps but skip word alignment for a faster research pass")
    a = p.parse_args()

    out = Path(a.outdir); out.mkdir(parents=True, exist_ok=True)
    wav = out / "audio.wav"
    extract_audio(a.video, wav)

    prompt = None
    if Path(a.prompt_file).exists():
        prompt = " ".join(Path(a.prompt_file).read_text().split())
        print(f"  priming with {len(prompt.split())} glossary words", file=sys.stderr)

    import mlx_whisper
    r = mlx_whisper.transcribe(
        str(wav), path_or_hf_repo=a.model,
        initial_prompt=prompt, condition_on_previous_text=False,
        word_timestamps=not a.segment_only, verbose=False)

    (out / "transcript.json").write_text(json.dumps(r, indent=2))

    lines = []
    for i, s in enumerate(r["segments"], 1):
        lines.append(f"{i}\n{srt_time(s['start'])} --> {srt_time(s['end'])}\n"
                     f"{s['text'].strip()}\n")
    (out / "transcript.srt").write_text("\n".join(lines))

    words = sum(len(s["text"].split()) for s in r["segments"])
    print(f"  {len(r['segments'])} segments / {words} words -> {out}/transcript.srt",
          file=sys.stderr)
    wav.unlink(missing_ok=True)


if __name__ == "__main__":
    main()
