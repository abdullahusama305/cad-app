# How to record the walkthroughs

**Send this to your buddy before he records anything else.**

Improving the input is worth more than any amount of clever processing on our
end. A well-recorded 5-minute video is worth more than an hour of rambling, and
the difference is almost entirely in these few habits.

---

## The rules

**1. One feature per video. 3–8 minutes. Never 40.**
A 40-minute video is unreviewable, unciteable and gets watched once. Ten 4-minute
videos get watched ten times each. If it takes longer than 8 minutes, it is two
videos.

**2. Name the file `NN-area-feature.mp4`**
`03-scheduling-bar-marks.mp4`, `04-export-dwg.mp4`. The number is the order you
recorded it; never renumber. This becomes the citation key for the whole spec.

**3. Say the name of every thing you touch — out loud, before you click it.**
> ❌ "Then you click here, and here, and it shows up over there."
> ✅ "I'm opening the **Bar Marks** panel from the **Detailing** menu, and setting
>    **Spacing** to 12 inches, and the callout updates in the drawing."

We cannot see your cursor in a way we can cite. We can transcribe your words.
Anything you don't name, we have to guess at or ask you about later.

**4. Narrate the WHY and the RULES, not just the clicks.**
This is the single most valuable thing you can do, and the thing most people skip.
The clicks we can see. The reasoning is invisible and it is the actual product.
> "Cover defaults to 2 inches here **because** that's the minimum for concrete
>  cast against earth. And notice the length rounded **up** to the next whole inch
>  — the software always rounds bar lengths up, never down, because you can cut a
>  bar shorter on site but you can't make it longer."

Every number that appears on screen: say where it comes from. Code clause,
company standard, or "honestly I don't know, it's always been that way" — all
three are useful answers. **"I don't know" is a valid and valuable answer.**

**5. Show it breaking.**
Type an invalid value. Leave a required field blank. Put in a bar size that
doesn't exist. Delete something that other things depend on. The error messages
and the validation rules are half the spec and they never appear in a happy-path
demo.

**6. Show the empty state and the settings.**
Start a brand new blank project once and walk through it. Then open every
Preferences / Options / Project Setup screen and read the options out loud, even
the ones you never change. **That is where the entire configuration model lives**,
and it is invisible in a normal demo.

**7. Slow down on dialogs and tables.**
When a dialog opens, pause 3 seconds before clicking anything. When a table or
schedule appears, scroll it slowly to the bottom. Zoom in on small text. Our
frame extractor grabs the screen when it settles — if you open and close a
dialog in half a second, it is gone.

**8. Two minutes of Q&A at the end of every video.**
Just talk, answering these four:
- What does the user have **before** this step? (which file, which prior task)
- What do they have **after**? (what did this produce)
- What goes **wrong** if this is done wrong? (how bad, who notices, when)
- How **often** does a user do this — every drawing, every project, or twice a year?

---

## Worth more than the videos

If you can get any of these, send them first. They pin down the data model in a
way no video can, because they are the software's actual output.

| Artifact | Why it matters |
|---|---|
| **A sample bar bending schedule** (XLSX/CSV/PDF) | Every column is a field in our domain model, exactly named, with real values and units. Highest-value single artifact. |
| **A sample exported DWG/DXF** | Layer names, block names, text styles, dimension styles — the entire drawing output convention, machine-readable. |
| **A saved project file** from the app | If it's XML/SQLite/JSON we can read the schema directly. Even a binary blob tells us the storage model. |
| **A printed/PDF drawing sheet** | The deliverable the end customer actually pays for. Work backwards from this. |
| **The app's own help file / PDF manual** | Their own feature list and terminology, written by them. |
| **Keyboard shortcut reference** | Reveals which operations are high-frequency — tells us what to optimise. |
| **A screenshot of the shape-code / bar-shape library** | The geometry vocabulary. Big and fiddly; better as a document than a video. |
| **Anything he's ever complained about** in this software | This is our wedge. Write the list down. |

Ask him, in writing, for the last one especially: *"what are the five things about
this software that annoy you most, and what do you do to work around them?"*

---

## Also cheap, also worth doing

- Their **website, pricing page, feature list, changelog** — their own scoping doc
- **YouTube tutorials** by them or by users — free extra walkthroughs, often better
  narrated than an internal demo
- A **trial version**, if one exists. The installer's DLLs tell us the tech stack
  (AutoCAD plugin? .NET? Qt?), which is a first-week architecture decision.
- **Forum / review complaints** — Capterra, Reddit, LinkedIn groups. Unfiltered
  requirements from people who use it daily.

---

## Recording setup

- **1080p minimum**, 30fps is plenty. Don't downscale.
- **Use a headset mic**, not the laptop mic. Whisper accuracy on domain jargon
  drops off a cliff with room echo, and the jargon is the part we need.
- **Turn off the Bandicam watermark** if possible (the sample has it stamped over
  the middle of the canvas, which is exactly where the drawing is).
- **Full screen the app.** Don't record a window with your desktop visible.
- **One take, don't edit.** Mistakes and backtracking are useful data.
