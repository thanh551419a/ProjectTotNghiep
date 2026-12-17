# Resume Night Ticket

Read this file, `state.json` and the last entries of `progress/prompts.jsonl` first. Load only the skill required by the active phase. All paths below are relative to `game-ui-design` unless absolute.

## Current position

- Project is **The Spike Cross Remastered**, `Y:/Learn/ProjectTotNghiep`.
- Phase `06` / provisional `07` (`v0.1.0`).
- **Active screen under final confirmation:** `screen.arena` (PvP Arena — `MetaHubSceneId.PvPArena`).
- **Locked Arena direction (`p19`):** Owner selected **Style B — Broadcast Fight-Card & Floodlight Betting Desk**, and requested two refinements (both completed in `p19`):
  1. Replaced every Unicode lozenge symbol across all 4 Tier wager cards (`TIER I`, `TIER II`, `ALL-IN`, `HIGH ROLLER`), wallet readouts, and pot badges with the exact **faceted Diamond SVG currency unit icon** used in the Top HUD (`0` lozenge characters remain).
  2. Redesigned the `Enter Arena` CTA into a distinct **Chamfered Floodlight Wager-Lock Duel Seal** (warm `#FFC04B` octagonal bar + diagonal broadcast stripes + inset dark `POT 10 [Diamond] · ⚔ DUEL »` crest), completely differentiated from the Hub/PvE ivory paper tear-off ticket.
- **Deferred screen:** `screen.campaign` (PvE Stage Selection) — deferred in `p17` for later redesign (`pending_decisions`).
- **Approved screens / gates:** `G0`, `G1` (`C - Night Ticket`), `G2` specification, and `screen.home` (`1:59` Main Menu) are **approved**. `G3`, `G4` and `G5` remain pending full native Figma readback.
- **Pending question (`p19.arena-confirm`):** Waiting for owner confirmation on the refined Style B PvP Arena (`A` finalize PvP Arena and move to `screen.scouting` Shop/Recruit, or `B` tweak specific details on the new `Enter Arena` Duel Seal / Tier cards).

## Figma & Local Preview

- Authoritative Figma file: `https://www.figma.com/design/yyEKcjh8PhOokoWd0EyZxe?node-id=1-59`. Figma MCP Starter quota remains rate-limited (`mcp_rate_limit_paywall`).
- Synchronized local plugin: `draft/figma-arena/manifest.json` + `code.js` (`node --check` verified) builds Style B + vector Diamond icons + `ui.action.arena` Duel Seal non-destructively.
- Live web preview server: `node y:\Learn\ProjectTotNghiep\game-ui-design\draft\web\serve.js` (`http://127.0.0.1:8765/draft/web/index.html`).
- Verified screenshots:
  - `evidence/arena-preview.png` (`1366×768` — Style B `5`-Diamond Duel + faceted Diamond icons + Duel Seal CTA)
  - `evidence/arena-shortfall-preview.png` (`1366×768` — `10`-Diamond insufficient state + recovery bar)
  - `evidence/arena-compact-844x390.png` (`844×390` — compact phone landscape fit)

## Remaining work in order

1. Receive owner confirmation on `p19.arena-confirm`, then design `screen.scouting` (Shop / Recruit 1× & 10×), `screen.roster` & `screen.upgrade`, `screen.inventory`, modals, and `screen.match` HUD, and revisit deferred `screen.campaign`.
2. Execute local Figma plugins in Figma Desktop (or resume `use_figma` when quota resets) to complete native readback for `G3`/`G4`, then request `G5` approval before freezing `releases/0.1.0/`.
