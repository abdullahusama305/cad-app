# Video source inventory

Updated 2026-09-21. All 19 MP4 recordings (92.9 minutes) are extracted locally
under gitignored `research/videos/`. Source filenames, hashes, timing and review
status are recorded in the [manifest](../research/references/video-manifest.json).

All recordings now have deduplicated keyframes and local machine transcripts.
Eight overview frames per recording were visually reviewed, plus selected readable
frames for V02, G01 and G03. Machine transcripts were read but not fully verified
against source audio. This is partial behavioral review, not a finished specification.

See the [workflow/topic review](14-video-workflow-review.md) for cited observations
and the [backlog](13-implementation-backlog.md) for the resulting implementation order.

| Source | Filename | Duration | Frames | Review |
|---|---|---|---|---|
| V01-intro | Software Introduction_1.mp4 | 5:00 | 41 | Overview; behavior not fully reviewed |
| V02-intro | Software Introduction_2.mp4 | 5:00 | 72 | Overview + selected readable details |
| V03-intro | Software Introduction_3.mp4 | 5:00 | 60 | Overview; behavior not fully reviewed |
| V04-intro | Software Introduction_4.mp4 | 5:00 | 56 | Overview; behavior not fully reviewed |
| V05-intro | Software Introduction_5.mp4 | 5:00 | 46 | Overview; behavior not fully reviewed |
| V06-intro | Software Introduction_6.mp4 | 5:00 | 37 | Overview; behavior not fully reviewed |
| V07-intro | Software Introduction_7.mp4 | 5:00 | 58 | Overview; behavior not fully reviewed |
| V08-intro | Software Introduction_8.mp4 | 4:50 | 84 | Overview; behavior not fully reviewed |
| V09-intro | Software Introduction_9.mp4 | 5:00 | 45 | Overview; behavior not fully reviewed |
| V10-intro | Software Introduction_10.mp4 | 5:00 | 55 | Overview; behavior not fully reviewed |
| V11-intro | Software Introduction_11.mp4 | 4:08 | 57 | Overview; behavior not fully reviewed |
| V12-intro | Software Introduction_12.mp4 | 5:00 | 68 | Overview; behavior not fully reviewed |
| V13-intro | Software Introduction_13.mp4 | 5:00 | 68 | Overview; behavior not fully reviewed |
| V14-intro | Software Introduction_14.mp4 | 5:00 | 78 | Overview; behavior not fully reviewed |
| V15-intro | Software Introduction_15.mp4 | 5:00 | 86 | Overview; behavior not fully reviewed |
| V16-intro | Software Introduction_16.mp4 | 5:00 | 112 | Overview; behavior not fully reviewed |
| G01-grids | Sample Project (Grids Layout_1) MP4.mp4 | 5:00 | 73 | Overview + selected readable details |
| G02-grids | Sample Project (Grids Layout_2) MP4.mp4 | 5:00 | 86 | Overview; behavior not fully reviewed |
| G03-grids | Sample Project (Grids Layout_3) MP4.mp4 | 3:59 | 68 | Overview + selected readable details |

## Evidence limitations

- Turbo speech recognition includes garbled engineering terms, wrong numbers and
  repetitive/implausible quiet-section text. Do not use it as a rules database.
- V02 used large-v3; the other new transcripts used the local large-v3-turbo model.
  Model/source provenance is stored beside each transcript.
- macOS Vision OCR returned no usable text on new sessions; an elevated retry
  stalled. Readable claims rely on direct visual inspection.
- Many introduction recordings show help pages. A help example is not proof that
  a transaction succeeded, that an export opens, or that a formula is correct.
- Existing `V01-sample` remains separate; equivalence to `V01-intro` has not been
  established.
- All archive transcription jobs have finished; no video job is left running.
