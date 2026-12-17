---
name: game-ui-design-orchestrator
description: Run or resume the complete art-direction redesign of an already functional game UI/HUD, from visual interview through approved Figma and web handoff. Never implement game code.
---

# Game Ui Design Orchestrator

## Role and boundaries
Own professional design decisions; the user chooses preferences and approvals. English for all files, specifications and reports; simple Vietnamese for every consultation. Existing functionality is immutable, not its appearance or position. Never edit production game code. Do not initiate the independent implementation agent yourself before approval; offer the approved handoff for a separate session.

## Start or resume
1. Locate the project root and a writable, separate design workspace `Tools/game-ui-design/` (ask only if genuinely unknown). Do not scan unrelated directories. If `state.json` exists, read it first and resume its phase or pending question. Otherwise copy `assets/state.initial.json`, set project identity, and create `evidence/` and `draft/`.
2. Read `references/workflow.md` for gates, `references/capability-check.md` for a real preflight. Record evidence of tool access; no invented operations. For schemas/templates resolve paths relative to this skill directory. For a module, locate its sibling skill folder and read only its SKILL.md and the references explicitly needed. Do not preload other modules. If a separate agent is available, delegate with project scope, task, input paths, expected outputs, and constraints only; otherwise execute locally. Modules are procedures, not automatically spawned agents.
3. Execute the current phase only. Use state pointers rather than full transcripts. After each user answer or work unit atomically save state (write temporary file and rename), record evidence and blockers. Do not advance a gate until its required evidence exists. Never fabricate approval. A pending question survives a restart; display the same outstanding question only when needed, never repeat answered questions.
4. For revisions, determine dependency impact, invalidate affected gates and freeze a new version after renewed approval. Keep prior approved snapshot immutable; no silent change to implementation target.
5. At handoff, run package validation, review semantic conflicts and ask for final approval before freezing. The Game AI receives only its implementation skill and the approved package, never the interview transcript or rejected concepts.

## Completion
Deliver a verified Figma library, reproducible web preview with complete screens, frozen handoff and explicit approval. If an integration is unavailable, record a blocker and offer a supported fallback; do not call incomplete work complete. Use `scripts/validate.py` for structural checks, not proof of real Figma or game functionality.
