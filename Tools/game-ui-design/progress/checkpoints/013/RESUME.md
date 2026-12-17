# Resume Night Ticket

Read this file, `state.json` and the last entries of `progress/prompts.jsonl` first. Load only the skill required by the active phase. All paths below are relative to `game-ui-design` unless absolute.

## Current position

- Project is **The Spike Cross Remastered**, `Y:/Learn/ProjectTotNghiep`.
- Phase `06` / provisional `07` (`v0.1.0`).
- **Active screen awaiting final owner sign-off (`p27`):** `screen.roster` (`MetaHubSceneId.PlayerManagement` — Players / Roster Management), locked to **Option B (Open Sideline Stage + Translucent Bottom Deck + 3v3 Court Formation Dock)** with:
  - **100% Neutral Gray Stat Bars (`ATK`, `DEF`, `SPD`, `JMP`)** cleanly fitted inside their parent container.
  - **Dynamic 3D Beveled Buttons (`border 3D động`)** with animated specular rim sweep and physical press-down motion.
  - **Tier-Colored Circular `Upgrade Pool` Progress Ring** right beside the character's name (`+140 / 220` or `MAX` when full).
  - **Lower-Left Volleyball Profile:** Physical Biometrics (`OVR · Height · Spike Reach`), Mini Half-Court Position SVG (`WS / MB / S Zone`), Signature Playstyle Trait card, and 5-pip Breakthrough track (`+1..+5`).
  - **Bottom-Right `COURT FORMATION (3v3)` Dock:** Interactive `WS / MB / SET` positional lineup slots + `SQUAD OVR` & `2-Touch Sync`, ensuring zero empty lower-right corner even when filtering to `OWNED (4)`.
- **Approved screens / gates:**
  - `G0` discovery, `G1` direction (`C - Night Ticket`), `G2` specification: **approved**.
  - `screen.home` (`1:59` Main Menu): **accepted** (`p15`).
  - `screen.arena` (PvP Arena — Option B Broadcast Fight-Card with `0px` fixed frames & Confirm contender lottery spin): **accepted** (`p21`–`p22`).
  - `screen.scouting` + `screen.reveal.single` + `screen.reveal.ten` (Shop / Scouting — Option B Enriched Left Console & 30-Pull Milestone): **accepted** (`p23`–`p24`).
- **Deferred screen:** `screen.campaign` (PvE Stage Selection) — deferred in `p17` for later redesign after core hub screens.
- **Pending question (`p27.roster-final`):** Waiting for the owner to finalize `screen.roster` (`A` -> advance to `screen.upgrade` Player Upgrade & Breakthrough) or tweak details (`B`).

## Next screen queue after `screen.roster`

1. `screen.upgrade` + `screen.breakthrough` (`MetaHubSceneId.PlayerUpgrade`)
2. `screen.inventory` (`MetaHubSceneId.InventoryBag`)
3. `screen.settings` & shared modals (`screen.warning`, `screen.confirm`, `screen.levelup`)
4. `screen.match` gameplay HUD & match overlays (`pause`, `custom`, `stats`, `guide`)
5. `screen.result.win`, `screen.result.loss`, `screen.result.arena`
6. Revisit deferred `screen.campaign`

## Figma & Local Preview

- Authoritative Figma file: `https://www.figma.com/design/yyEKcjh8PhOokoWd0EyZxe?node-id=1-59` (Figma MCP Starter quota currently rate-limited).
- Local Figma plugins ready & syntax-verified: `draft/figma-arena/` (approved), `draft/figma-scouting/` (approved), and `draft/figma-roster/` (synced to `p27` Option B).
- Live no-store web preview server: `node y:\Learn\ProjectTotNghiep\game-ui-design\draft\web\serve.js` (`http://127.0.0.1:8765/draft/web/index.html`).
