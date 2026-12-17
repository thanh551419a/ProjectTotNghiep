# Resume Night Ticket

Read this file, `state.json` and the last entries of `progress/prompts.jsonl` first. Load only the skill required by the active phase. All paths below are relative to `game-ui-design` unless absolute.

## Current position

- Project is **The Spike Cross Remastered**, `Y:/Learn/ProjectTotNghiep`.
- Phase `06` / provisional `07` (`v0.1.0`).
- **Active screen under owner style selection:** `screen.arena` (PvP Arena — `MetaHubSceneId.PvPArena`).
- **Why `p18` opened 3 Arena directions:** Owner rejected the initial `p17` 2-column PvP Arena layout because it felt too similar to the deferred PvE Campaign layout (*"tôi muốn đổi phong cách vì nó đang giống phong cách của PvE"*).
- **3 distinct PvP Arena compositions built & live in `draft/web/` (`?style=a|b|c|compare`):**
  - **A — Split-Court 1v1 Face-Off (`draft/arena-directions/a-faceoff.png`):** Full-bleed arena divided by the net; `K. Tanaka` on left vs Contender on right, with giant `VS`, Winner-Takes-All Diamond Pot, and Night Ticket CTA centered on the court.
  - **B — Broadcast Fight-Card & Betting Desk (`draft/arena-directions/b-fightcard.png`):** 2-tier horizontal layout — upper Head-to-Head banner with tug-of-war stat comparison bars, lower 4-card diamond wager desk + corner Night Ticket.
  - **C — 4-Card Contender Portrait Deck + Vertical Betting Slip (`draft/arena-directions/c-deck.png`):** All 4 contenders shown side-by-side as tall spotlight cards on the left + a single vertical Night Ticket betting slip with horizontal tear perforation on the right.
- **Deferred screen:** `screen.campaign` (PvE Stage Selection) — deferred in `p17` for later redesign.
- **Top HUD:** Outlined hexagonal upward-chevron **EXP icon** active on `ui.hub.hud`.
- **Pending question (`p18.arena-style`):** Waiting for the owner to pick `A`, `B`, or `C` (or combine/request new options) for `screen.arena`.

## Figma & Local Preview

- Authoritative Figma file: `https://www.figma.com/design/yyEKcjh8PhOokoWd0EyZxe?node-id=1-59` (`screen.home` = `1:59`). Figma MCP Starter quota remains rate-limited (`mcp_rate_limit_paywall`); once `p18.arena-style` is chosen, regenerate `draft/figma-arena/code.js` to match the selected Arena composition before Figma Desktop execution.
- Live web preview server: `node y:\Learn\ProjectTotNghiep\game-ui-design\draft\web\serve.js` (`http://127.0.0.1:8765/draft/web/index.html`).

## Remaining work in order

1. Receive owner selection on `p18.arena-style` (`A`, `B`, or `C`), lock the chosen PvP Arena composition, and sync `draft/figma-arena/code.js`.
2. Proceed to `screen.scouting` (Shop / Recruit), `screen.roster` & `screen.upgrade`, `screen.inventory`, modals, and `screen.match` HUD, then revisit deferred `screen.campaign`.
3. Complete native Figma readback (`G3`/`G4`) and obtain explicit `G5` approval before freezing `releases/0.1.0/`.
