# Resume Night Ticket

Read this file, `state.json` and the last entries of `progress/prompts.jsonl` first. Load only the skill required by the active phase. All paths below are relative to `game-ui-design` unless absolute.

## Current position

- Project is **The Spike Cross Remastered**, `Y:/Learn/ProjectTotNghiep`.
- Phase `06` / provisional `07` (`v0.1.0`).
- **Active screen under owner style selection:** `screen.scouting` (`MetaHubSceneId.ShopScouting` — Shop / Scouting, plus `screen.reveal.single` & `screen.reveal.ten`).
- **Approved screens / gates:**
  - `G0` discovery, `G1` direction (`C - Night Ticket`), `G2` specification: **approved**.
  - `screen.home` (`1:59` Main Menu): **accepted** (`p15`).
  - `screen.arena` (PvP Arena — Option B Broadcast Fight-Card with `0px` fixed frames, `ELITE CHAMPION + CONFIRM` contender lottery spin, and Gold Wager Plaque): **accepted** (`p21`–`p22`, *"Da on , chuyen sang man Shop / Scouting"*).
- **Deferred screen:** `screen.campaign` (PvE Stage Selection) — deferred in `p17` for later redesign.
- **3 distinct Shop / Scouting compositions built in `draft/web/` (`?screen=scouting&style=a|b|c`):**
  - **A — Editorial Scout Poster + Dual Recruitment Desk (`draft/scouting-directions/a-editorial.png`):** Fixed-geometry featured spotlight poster + official `S 3% / A 17% / B 80%` probability ledger + lower dual `Scout ×1` (dark contract) vs `Scout ×10 Batch` (gold dispatch).
  - **B — Center-Stage Spotlight Pedestal (`draft/scouting-directions/b-centerstage.png`):** 3-column symmetrical stage with drop-rate pool on left, overhead floodlight pedestal in center, and stacked `Scout ×1` / `Scout ×10` actions on right.
  - **C — 4-Card Talent Dossier Board (`draft/scouting-directions/c-talentboard.png`):** Displays all 4 pool tiers/athletes side-by-side above the bottom contract bar.
  - Both **`1× Single Reveal` (`evidence/scouting-reveal-single.png`)** and **`10× Batch Reveal 5×2 Grid` (`evidence/scouting-reveal-ten.png`)** are wired live when clicking `Scout ×1` or `Scout ×10`.
- **Pending question (`p22.scouting-style`):** Waiting for the owner to choose `A`, `B`, or `C` (or request refinements) for `screen.scouting`.

## Figma & Local Preview

- Authoritative Figma file: `https://www.figma.com/design/yyEKcjh8PhOokoWd0EyZxe?node-id=1-59` (Figma MCP Starter quota currently rate-limited).
- Local Figma plugins ready & syntax-verified: `draft/figma-arena/` (approved Arena) and `draft/figma-scouting/` (Scouting Style A baseline, to sync if owner selects B or C).
- Live no-store web preview server: `node y:\Learn\ProjectTotNghiep\game-ui-design\draft\web\serve.js` (`http://127.0.0.1:8765/draft/web/index.html`).
