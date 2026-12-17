# Resume Night Ticket

Read this file, `state.json` and the last entries of `progress/prompts.jsonl` first. Load only the skill required by the active phase. All paths below are relative to `game-ui-design` unless absolute.

## Current position

- Project is **The Spike Cross Remastered**, `Y:/Learn/ProjectTotNghiep`.
- Phase `06` / provisional `07` (`v0.1.0`).
- **Active screen under owner review:** `screen.arena` (PvP Arena — `MetaHubSceneId.PvPArena`).
- **Deferred screen:** `screen.campaign` (PvE Stage Selection) — deferred by the owner in `p17` (*"tạm thời bỏ qua Scene này , thiết kế lại sau"*); recorded in `pending_decisions` and NOT marked approved.
- **Top HUD update (`p17`):** Added a crisp outlined hexagonal upward-chevron **EXP icon** next to `EXP 320` in `ui.hub.hud` across Web (`draft/web/`) and Figma local plugin (`draft/figma-arena/`).
- `G0` discovery, `G1` direction (`C - Night Ticket`) and `G2` specification are **approved**. `Main Menu` (`screen.home`, Figma node `1:59`) was **accepted** in `p15`. `G3`, `G4` and `G5` remain pending full native Figma readback.
- **Pending question (`p17.arena-review`):** Waiting for the owner's decision on `screen.arena` (`A` approve PvP Arena and advance to `screen.scouting` Shop/Recruit, `B` adjust rival/stake layout, or `C` defer/revise specific details).

## Figma & Local Plugin Fallbacks

- Authoritative file: `https://www.figma.com/design/yyEKcjh8PhOokoWd0EyZxe?node-id=1-59` (Session `2e24be63-91aa-439f-984f-574ba4951d2d`).
- Verified native Home nodes: `screen.home` = `1:59`, `ui.navigation.mode` = `1:11`, `ui.navigation.utility` = `1:27`, `ui.athlete.summary` = `1:43`.
- **Current MCP status (`blocked` on Starter quota):** Account `ANDREWASDA` (`starter` tier) hit the monthly Figma MCP call limit (`mcp_rate_limit_paywall`).
- **Ready local plugins:**
  - `draft/figma-arena/manifest.json` + `code.js` (syntax-verified) — creates `ui.input.stepper`, `ui.action.primary`, and `screen.arena` (`960 × 540`) with the new **EXP icon** non-destructively to the right of `maxX + 160`.
  - `draft/figma-campaign/manifest.json` + `code.js` — deferred until `screen.campaign` redesign is revisited.

## Interactive Web Preview (`draft/web/`)

- Live server script: `node y:\Learn\ProjectTotNghiep\game-ui-design\draft\web\serve.js` (`http://127.0.0.1:8765/draft/web/index.html`).
- Covers `screen.arena` (active default: 4 floodlit rivals with stat comparison vs `K. Tanaka`, bounded `3–10 ◇` stake stepper + preset wager pills, live affordability transition on `10 ◇` > `8 ◇` wallet + `Modal_Resource_Warning` recovery action), `screen.home` (accepted Main Menu), and `screen.campaign` (marked Deferred).
- Verified screenshots:
  - `evidence/arena-preview.png` (`1366×768` eligible `5 ◇` wager + EXP icon)
  - `evidence/arena-shortfall-preview.png` (`1366×768` `10 ◇` insufficient-diamond state + recovery bar)
  - `evidence/arena-compact-844x390.png` (`844×390` mobile landscape fit)

## Remaining work in order

1. Receive owner response to `p17.arena-review` on `screen.arena`.
2. Design remaining hub & match screens (`screen.scouting` Shop/Recruit -> `screen.roster` & `screen.upgrade` -> `screen.inventory` Bag -> `screen.settings` & shared modals -> `screen.match` HUD & `screen.result`), then revisit deferred `screen.campaign`.
3. Execute local Figma plugins in Figma Desktop (or resume `use_figma` when quota resets) to complete native readback for `G3`/`G4`, then request `G5` approval before freezing `releases/0.1.0/`.
