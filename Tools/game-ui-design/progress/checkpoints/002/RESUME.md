# Resume Night Ticket

Read this file, `state.json` and the last entries of `progress/prompts.jsonl` first. Load only the skill required by the active phase. All paths below are relative to `game-ui-design` unless absolute.

## Current position

- Project is **The Spike Cross Remastered**, `Y:/Learn/ProjectTotNghiep`.
- Phase `06` / provisional `07` (`v0.1.0`). Active screen under owner review: `screen.campaign` (PvE Stage Selection).
- `G0` discovery, `G1` direction (`C - Night Ticket`) and `G2` specification are **approved**. `Main Menu` (`screen.home`, Figma node `1:59`) was **accepted** by the owner in `p15`. `G3`, `G4` and `G5` remain pending full native Figma readback.
- **Pending question (`p16.campaign-review`):** Waiting for the owner's decision on `screen.campaign` (`A` approve Campaign and advance to `screen.arena` PvP, `B` switch bottom stage rail to a left vertical list, or `C` targeted detail tweak).
- Production game code is outside the authorized design scope. Consult in Vietnamese, one visually illustrated multiple-choice question at a time. Documentation is English.

## Figma & Local Plugin Fallback

- Authoritative file: `https://www.figma.com/design/yyEKcjh8PhOokoWd0EyZxe?node-id=1-59` (Session `2e24be63-91aa-439f-984f-574ba4951d2d`).
- Verified native Home nodes recorded in `draft/component-map.json` and `draft/screen-map.json`: `screen.home` = `1:59`, `ui.navigation.mode` = `1:11`, `ui.navigation.utility` = `1:27`, `ui.athlete.summary` = `1:43`.
- **Current MCP status (`blocked` on Starter quota):** `whoami` confirmed account `ANDREWASDA` (`hi andrew's team`, `starter` tier), and `use_figma` returned the Starter plan monthly MCP call limit (`mcp_rate_limit_paywall`).
- **Ready fallback (`draft/figma-campaign/`):** Syntax-verified (`node --check`), non-destructive local Figma Design plugin (`manifest.json` + `code.js`) that reuses local variables, loads `Lora`/`Inter`, creates `ui.action.primary`, `ui.campaign.stage`, and `ui.detail.summary` variants, places `screen.campaign` (`960 × 540`) to the right of `maxX + 160` without touching `1:59`, and writes `campaign-readback` JSON to console and page pluginData. Do **not** run `draft/figma-home/code.js` on the existing document.

## Interactive Web Preview (`draft/web/`)

- Complete provisional interactive preview covering both `screen.home` (accepted Main Menu) and `screen.campaign` (8 stages: Stage `01` cleared `★★☆`, Stage `02` playable `NEW`, Stages `03–08` locked with venue transition from `court.jpg` School Gym to `alt_arena.jpg` Tournament Arena), plus `Components`, `Tokens`, viewport presets (`1920×1080`, `1280×800`, `960×540`, `844×390`), and `Fullscreen Game` clean mode.
- Verified with headless Chrome across `1366×768` and `844×390` mobile landscape:
  - `evidence/campaign-preview.png` (Stage 02 playable)
  - `evidence/campaign-cleared-preview.png` (Stage 01 cleared `★★☆`)
  - `evidence/campaign-locked-arena-preview.png` (Stage 05 locked Tournament Arena)
  - `evidence/campaign-compact-844x390.png` (compact landscape fit)

## Remaining work in order

1. Receive owner response to `p16.campaign-review` on `screen.campaign`.
2. Design the next hub screens in order (`screen.arena` PvP -> `screen.scouting` Shop/Recruit -> `screen.players` & `screen.upgrade` -> `screen.inventory` Bag -> `modal.settings` -> `screen.match` HUD & `screen.result`), extending both `draft/web/` and the local Figma plugin / native Figma library.
3. Run `draft/figma-campaign` (or resume `use_figma` once Figma MCP quota is available) and record native readback IDs to pass `G3` and `G4`.
4. Perform `G4` consistency/responsive review and request explicit `G5` final approval before freezing `releases/0.1.0/`.

## Prompt persistence

Append every new owner prompt to `progress/prompts.jsonl` (`in-progress`) before substantive work, update `state.json` atomically via `.tmp` rename, append completion events, refresh `RESUME.md`, and save numbered snapshots under `progress/checkpoints/`.
