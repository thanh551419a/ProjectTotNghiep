# Resume Night Ticket

Read this file, `state.json` and the last entries of `progress/prompts.jsonl` first. Load only the skill required by the active phase. All paths below are relative to `game-ui-design` unless absolute.

## Current position

- Project is **The Spike Cross Remastered**, `Y:/Learn/ProjectTotNghiep`.
- Phase `06` / provisional `07` (`v0.1.0`).
- **Active screen awaiting owner confirmation:** `screen.scouting` (`MetaHubSceneId.ShopScouting` — Shop / Scouting, plus `screen.reveal.single` & `screen.reveal.ten`), locked to **Option B (Center-Stage Spotlight Pedestal)** with redesigned Left Intelligence Console (`p23`).
- **Approved screens / gates:**
  - `G0` discovery, `G1` direction (`C - Night Ticket`), `G2` specification: **approved**.
  - `screen.home` (`1:59` Main Menu): **accepted** (`p15`).
  - `screen.arena` (PvP Arena — Option B Broadcast Fight-Card with `0px` fixed frames, `ELITE CHAMPION + CONFIRM` contender lottery spin, and Gold Wager Plaque): **accepted** (`p21`–`p22`).
- **Deferred screen:** `screen.campaign` (PvE Stage Selection) — deferred in `p17` for later redesign after core hub screens.
- **Shop / Scouting Option B (`p23` — built & verified in `draft/web/` and `draft/figma-scouting/`):**
  - **Left Column (`Scouting Intelligence Console`):** S-Rank Pity Guarantee (`24 / 50`), 3 interactive tabs (`Odds & Tiers` showing official `S 2% +300 / A 13% +220 / B 35% +160 / C 50% +100`, `Pool (18)` filterable by `ALL / WS / MB / SET`, and `History` pull log), plus 4-card Featured Showcase dock (`Ryuji`, `H. Ren`, `Hoshino`, `Kuroda`) with `0.00px` frame shift.
  - **Center Column (`Floodlight Stage Pedestal`):** Overhead spotlight cone, athlete sprite, rarity crest, role/ownership tag, and 4-stat grid (`ATK`, `DEF`, `SPD`, `JMP`).
  - **Right Column (`Milestone, Stone Rules & Diamond CTAs`):** 30-Pull Scouting Milestone (`Bonus [WS - A] Breakthrough Stone`), Shared `[Pos - Rarity]` Duplicate Conversion rule + `Stone Bag ›` shortcut, live Diamond wallet status bar, and unwrapped `Scout ×1` (`1 Diamond`) & `Scout ×10` (`10 Diamonds`) CTAs.
  - **Live Overlays:** `Overlay_RecruitmentResult` (`1×` reveal with `Continue / Equip / Scout ×1`) and `Overlay_TenPullReveal` (`5×2` batch grid with `Open Stone Bag ›` and `Scout ×10 Again`).
- **Pending question (`p23.scouting-confirm`):** Waiting for the owner to finalize `screen.scouting` (`A` -> advance to `screen.roster` Players / Roster Management) or request further adjustments (`B`).

## Next screen queue after `screen.scouting`

1. `screen.roster` (`MetaHubSceneId.PlayerManagement`)
2. `screen.upgrade` + `screen.breakthrough` (`MetaHubSceneId.PlayerUpgrade`)
3. `screen.inventory` (`MetaHubSceneId.InventoryBag`)
4. `screen.settings` & shared modals (`screen.warning`, `screen.confirm`, `screen.levelup`)
5. `screen.match` gameplay HUD & match overlays (`pause`, `custom`, `stats`, `guide`)
6. `screen.result.win`, `screen.result.loss`, `screen.result.arena`
7. Revisit deferred `screen.campaign`

## Figma & Local Preview

- Authoritative Figma file: `https://www.figma.com/design/yyEKcjh8PhOokoWd0EyZxe?node-id=1-59` (Figma MCP Starter quota currently rate-limited).
- Local Figma plugins ready & syntax-verified: `draft/figma-arena/` (approved Arena) and `draft/figma-scouting/` (synced to enriched Scouting Option B).
- Live no-store web preview server: `node y:\Learn\ProjectTotNghiep\game-ui-design\draft\web\serve.js` (`http://127.0.0.1:8765/draft/web/index.html`).
