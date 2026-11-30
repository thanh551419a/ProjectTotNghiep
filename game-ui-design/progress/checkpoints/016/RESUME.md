# Resume Night Ticket

Read this file, `state.json` and the last entries of `progress/prompts.jsonl` first. Load only the skill required by the active phase. All paths below are relative to `game-ui-design` unless absolute.

## Current position

- Project is **The Spike Cross Remastered**, `Y:/Learn/ProjectTotNghiep`.
- Phase `06` / provisional `07` (`v0.1.0`).
- **Approved Hub Screens (`p15`–`p30`):**
  - `screen.home` (Main Menu — Night Ticket)
  - `screen.arena` (PvP Arena — Option B Broadcast Fight-Card + `ELITE CHAMPION / Confirm` lottery spin + 4 Diamond wager tiers + Gold `Enter Arena` plaque)
  - `screen.scouting` + `1×`/`10×` Reveals (Shop / Scouting — Option B Center-Stage Spotlight + Left Intelligence Console + 30-Pull Milestone)
  - `screen.roster` (Players / Character Management — Option B 1v1 Open Sideline Stage + Bottom Deck + Consolidated inline `Upgrade +10` & `Breakthrough +1`)
  - `screen.upgrade` — **Consolidated into `screen.roster` per explicit owner decision (`p30`), skipped as a standalone screen.**
- **Differentiated Button Effects (`p30`):**
  - Replaced single repeated diagonal border sweep with **5 role-specific button effects**:
    1. `fx-foil-wave` — Warm Gold Foil Sheen + Medallion/Pill Glide (`Enter Arena`, `Scout ×10`, `Upgrade +10`)
    2. `fx-corner-reticle` — Tactical 4-Corner Reticle Brackets `[  ]` (`Confirm`, `Play PvP`, `Equip Player`)
    3. `fx-aura-pulse` — Breathing Under-Rim Energy Aura (`Scout ×1`, `Equipped Starter Plate`)
    4. `fx-ticket-stamp` — Physical Paper Ticket Perforation Pivot & Stamp (`Play PvE`)
    5. `fx-accent-slide` & `fx-keycap` — Color-coded Left Accent Rail Slide (`Shop / Players / Bag` hub rows) & Crisp Mechanical 3D Keycap Press (`HUD`, `Sub-bar`, `Filters`, `Wager Cards`).
- **Active Screen Under Consultation (`p30` — `Checkpoint 016`):**
  - **`screen.inventory` (`MetaHubSceneId.InventoryBag` — `Inventory · Stone Vault`, 13 Shared `[Position – Rarity]` Breakthrough Stones)** rendered in **3 interactive layout options**:
    - **Option A:** 4-Column Vault Grid + Right Crystal Inspector (`draft/inventory-directions/a-vault-inspector.png`)
    - **Option B (Recommended):** Open Center Crystal Pedestal + Left Material Spec + Right Compatible Athletes + Bottom 13-Stone Deck (`draft/inventory-directions/b-pedestal-deck.png`)
    - **Option C:** 3-Position Tactical Lanes (`WS / MB / SET`) + Right Inspector (`draft/inventory-directions/c-position-lanes.png`)
- **Pending question (`p30.inventory-style`):** Waiting for owner choice of `A`, `B`, or `C` for `screen.inventory` (Inventory Bag).

## Figma & Local / Wi-Fi Preview

- Local URL (Laptop): `http://127.0.0.1:8765/draft/web/index.html`
- Same-Wi-Fi Phone URL: `http://192.168.0.100:8765` (or `http://192.168.0.105:8765`)
- Server command: `node y:\Learn\ProjectTotNghiep\game-ui-design\draft\web\serve.js`
