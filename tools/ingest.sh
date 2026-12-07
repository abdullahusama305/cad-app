#!/usr/bin/env bash
# One command per video:  tools/ingest.sh <video.mp4> <TAG>
# e.g.                    tools/ingest.sh ~/Downloads/rec.mp4 V03-bar-schedule
set -euo pipefail

VIDEO="${1:?usage: ingest.sh <video> <TAG> [extra extract_frames args]}"
TAG="${2:?usage: ingest.sh <video> <TAG>}"
shift 2

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
PY="$ROOT/.venv/bin/python"
SESS="$ROOT/research/sessions/$TAG"
mkdir -p "$SESS/frames"

echo "==> $TAG"
echo "--> transcribing narration"
"$PY" "$ROOT/tools/transcribe.py" "$VIDEO" "$SESS"

echo "--> extracting keyframes"
"$PY" "$ROOT/tools/extract_frames.py" "$VIDEO" "$SESS/frames" \
      --anchors "$SESS/transcript.json" "$@"

echo "--> OCR"
"$PY" "$ROOT/tools/ocr_frames.py" "$SESS/frames" "$SESS/ocr.jsonl"

echo "--> building notes"
"$PY" "$ROOT/tools/build_notes.py" "$SESS" --tag "$TAG"

[ -f "$SESS/extraction.yaml" ] || cp "$ROOT/tools/extraction-template.yaml" "$SESS/extraction.yaml"

echo
echo "==> done: research/sessions/$TAG/"
echo "    notes.md         <- read this"
echo "    extraction.yaml  <- fill this"
echo "    ui-strings.tsv   <- grep this"
