# Resume Night Ticket

Read this file, `state.json` and the last entries of `progress/prompts.jsonl` first. Load only the skill required by the active phase. All paths below are relative to `game-ui-design` unless absolute.

## Current position

- Project is **The Spike Cross Remastered**, `Y:/Learn/ProjectTotNghiep`.
- Phase `06` / provisional `07` (`v0.1.0`).
- **Active screen under owner style selection:** `screen.roster` (`MetaHubSceneId.PlayerManagement` — Players / Roster Management).
- **Approved screens / gates:**
  - `G0` discovery, `G1` direction (`C - Night Ticket`), `G2` specification: **approved**.
  - `screen.home` (`1:59` Main Menu): **accepted** (`p15`).
  - `screen.arena` (PvP Arena — Option B Broadcast Fight-Card with `0px` fixed frames, `ELITE CHAMPION + CONFIRM` contender lottery spin, and Gold Wager Plaque): **accepted** (`p21`–`p22`).
  - `screen.scouting` + `screen.reveal.single` + `screen.reveal.ten` (Shop / Scouting — Option B Center-Stage Spotlight with Enriched Left Intelligence Console & 30-Pull Milestone): **accepted** (`p23`–`p24`, *"chốt shop Scouting"*).
- **Deferred screen:** `screen.campaign` (PvE Stage Selection) — deferred in `p17` for later redesign after core hub screens.
- **3 distinct Players / Roster (`screen.roster`) compositions built in `draft/web/` (`?screen=roster&rstyle=a|b|c`):**
  - **A — Locker Dossier + 4-Column Card Vault (`draft/roster-directions/a-dossier-vault.png`):** Integrated left locker dossier (`0px` fixed stage + Upgrade Pool `/ 200 Cap` + 4 stat delta bars `± vs Equipped` + Shared `[Pos-Rarity]` Stone box + `Equip Player` / `Upgrade →`) paired with a 4-column portrait card vault (`ALL 18 | OWNED | WS | MB | SET`, darkened silhouettes for locked athletes).
  - **B — Sideline Inspection Stage + Horizontal Bottom Deck (`draft/roster-directions/b-sideline-deck.png`):** Full-width upper sideline stage (`3` zones) above a horizontal scrollable 18-card locker rail.
  - **C — Coach's Tactical Stats Table + Right Spotlight Locker (`draft/roster-directions/c-tactical-table.png`):** Multi-column tactical roster clipboard (`Tier, Athlete, Pos, Lv/BT, ATK/DEF/SPD/JMP, OVR, Status`) on the left + spotlight locker card on the right.
- **Pending question (`p24.roster-style`):** Waiting for the owner to choose `A`, `B`, or `C` (or request refinements) for `screen.roster`.

## Next screen queue after `screen.roster`

1. `screen.upgrade` + `screen.breakthrough` (`MetaHubSceneId.PlayerUpgrade`)
2. `screen.inventory` (`MetaHubSceneId.InventoryBag`)
3. `screen.settings` & shared modals (`screen.warning`, `screen.confirm`, `screen.levelup`)
4. `screen.match` gameplay HUD & match overlays (`pause`, `custom`, `stats`, `guide`)
5. `screen.result.win`, `screen.result.loss`, `screen.result.arena`
6. Revisit deferred `screen.campaign`

## Figma & Local Preview

- Authoritative Figma file: `https://www.figma.com/design/yyEKcjh8PhOokoWd0EyZxe?node-id=1-59` (Figma MCP Starter quota currently rate-limited).
- Local Figma plugins ready & syntax-verified: `draft/figma-arena/` (approved), `draft/figma-scouting/` (approved), and `draft/figma-roster/` (Style A baseline, to sync when owner chooses A/B/C).
- Live no-store web preview server: `node y:\Learn\ProjectTotNghiep\game-ui-design\draft\web\serve.js` (`http://127.0.0.1:8765/draft/web/index.html`).
