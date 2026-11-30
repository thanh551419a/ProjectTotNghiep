# P04 — Basic Ball Feedback (Trail, Landing Particle, Landing SFX)

Precondition: P02 PASS. P03 may also be done; do not modify its unapproved files.

Assign **spike_ball_feedback_engineer** and **spike_qa_release**; request joint **spike_cpp_guardian** and **spike_unity_guardian** review if native output contact events/fields need change. Pass a concise **Context Packet** (target feedback/state-table file paths, line ranges, and diffs) to each subagent so they inspect only their department's code without re-reading project-wide Markdown docs.

1. Trace actual ball entity ID (`7`) and authoritative C++ ball position and ground-contact/game-rule state (`stateFrame`). Document whether a reliable once-per-contact signal exists.
2. Add minimal presentation-only ball trail driven by snapshot positions; clear on restart/teleport/serve, avoid lingering ghost streaks, optimize for current platform.
3. On real authoritative ball-ground contact, play **a small landing impact effect** and **one ground-hit sound**. Do not decide authoritative impact by Unity collision or screen position. No speculative contact trigger on every visual fall.
4. If only state is available, implement once-per-transition edge detection **for presentation only** where source proves semantics; if ambiguous, propose minimal native presentation event with eventId/frameIndex and request approval.
5. Find available licensed audio/particle assets; use legal assets or report missing resource. No copying proprietary game audio.
6. Test one contact = one effect and SFX, repeated contacts, resets, frame drops, camera offscreen, idle/spawn and false triggers. Capture screenshots/logs.
7. Submit diff approval batch and protected change requests as required, preserve 1v1 gameplay.

OUTPUT: Basic trail + effect + audio implemented when authorized and QA evidence, no advanced post-processing.
