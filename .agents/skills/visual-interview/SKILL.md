---
name: visual-interview
description: Conduct a sequential Vietnamese visual multiple-choice interview for game art direction. Use real rendered examples and one question at a time.
---

# Visual Interview

## Inputs and procedure
Load current state, inventory and previous preferences. Read `references/requirements.md` and `assets/question-template.md`.
- Choose the next high-impact undecided visual dimension; start with emotional tone and overall language, not pixels. If a prior answer covers this dimension, skip it.
- Produce 3–5 meaningfully distinct A–E choices when appropriate, with real swatches, rendered samples, side-by-side mockups or relevant images. Use the same game content, text and unrelated styling for controlled comparisons. Show examples in the chat or a reachable local preview, not merely descriptions or hex codes. If rendering unavailable, mark blocked rather than pretending. `assets/visual-question.html` is a local palette comparison starter; adapt its content to the actual game and inspect in a browser.
- Ask exactly one question in simple Vietnamese, explain differences and recommend one option with a practical reason. Allow combination, reject, more options, delegate, and revise. Wait for answer; persist question ID, alternatives, evidence path and decision. Keep only compact decisions, not transcript.
- If user delegates, make a coherent professional choice, record `delegated` and rationale. Do not keep asking low-value questions; explicit art direction and final gates still require user approval.
## Output and gate
Update state decisions and pending question. Finish when sufficient preferences exist to explore cohesive directions; never require the user to configure exact typography, spacing or radii.
