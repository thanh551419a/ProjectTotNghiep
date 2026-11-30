# Resume Night Ticket

Read this file, `state.json` and the last entries of `progress/prompts.jsonl` first. Load only the skill required by the active phase. All paths below are relative to `game-ui-design` unless absolute.

## Current position

- Project is **The Spike Cross Remastered**, `Y:/Learn/ProjectTotNghiep`.
- Phase `06` / provisional `07` (`v0.1.0`).
- **Active screen under owner confirmation:** `screen.arena` (PvP Arena — `MetaHubSceneId.PvPArena`).
- **Refined Style B (`p20`):**
  1. Restored the exact clean matte gradient **Broadcast Fight-Card & Betting Desk** (`Phương án B`) and disabled HTTP caching (`Cache-Control: no-store` in `draft/web/serve.js` + `?v=20` cache-bust) so reloading the browser never displays stale layouts.
  2. Replaced all 4 Tier lozenges (`TIER I`, `TIER II`, `ALL-IN`, `HIGH ROLLER`) and wallet/win amounts with the **exact clean solid Diamond icon** matching the Top HUD currency unit.
  3. Refined the **Enter Arena** button into a sleek, editorial **Gold Championship Wager Plaque** (burnished `#FFCA5C -> #ECA828` frame with fine inner keyline, `STAKE 5 💎 · WIN 10 💎 POT` eyebrow, bold Georgia `Enter Arena`, and a dark circular arrow medallion — clean and distinct from PvE's ivory tear-off paper ticket).
- **Deferred screen:** `screen.campaign` (PvE Stage Selection) — deferred in `p17` for later redesign (`pending_decisions`).
- **Approved screens / gates:** `G0`, `G1` (`C - Night Ticket`), `G2` specification, and `screen.home` (`1:59` Main Menu) are **approved**.
- **Pending question (`p20.arena-confirm`):** Waiting for owner confirmation on the polished Option B PvP Arena (`A` finalize PvP Arena and proceed to `screen.scouting` Shop/Recruit, or `B` adjust details).

## Figma & Local Preview

- Authoritative Figma file: `https://www.figma.com/design/yyEKcjh8PhOokoWd0EyZxe?node-id=1-59`. Figma MCP Starter quota remains rate-limited (`mcp_rate_limit_paywall`).
- Synchronized local plugin: `draft/figma-arena/manifest.json` + `code.js` (`node --check` verified).
- Live no-store web preview server: `node y:\Learn\ProjectTotNghiep\game-ui-design\draft\web\serve.js` (`http://127.0.0.1:8765/draft/web/index.html`).
- Verified screenshots:
  - `evidence/arena-preview.png` (`1366×768` — Option B `5`-Diamond Duel)
  - `evidence/arena-shortfall-preview.png` (`1366×768` — `10`-Diamond insufficient state)
  - `evidence/arena-compact-844x390.png` (`844×390` — compact phone landscape fit)
