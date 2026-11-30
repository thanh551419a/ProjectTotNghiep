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
  - `screen.upgrade` — **Consolidated into `screen.roster` per explicit owner decision (`p30`).**
- **Active Screen Under Consultation (`p31` — `Checkpoint 017`):**
  - **`screen.inventory` (`MetaHubSceneId.InventoryBag` — `Inventory · Stone Vault`)** now prototyped WITH **Probability-Based Stone Fusion (`Hợp Nhất Đá 3 → 1 Theo Tỉ Lệ`: `C→B 75%`, `B→A 45%`, `A→S 20%` + Fail-Safe `1` stone refund & Lucky Rate bonus)** across **Layout A**, **Layout B**, and **Layout C**:
    - **Layout A (Recommended for Stone Fusion):** Left 4-Column Vault Grid (full `S/A/B/C` tier hierarchy visible at once + `FUSE ×3` badges + `FUSIBLE` filter) + Right Dual-Tab `Stone Fusion (%)` / `Athletes` Workbench (`draft/inventory-directions/a-fusion-workbench.png`).
    - **Layout B:** Center `3 → 1` Crystal Fusion Reactor Stage + Bottom 13-Stone Carousel (`draft/inventory-directions/b-fusion-altar.png`).
    - **Layout C:** 3-Position `C → B → A → S` Upgrade Chains (`WS / MB / SET`) + Right Workbench (`draft/inventory-directions/c-fusion-lanes.png`).
- **Pending question (`p31.inventory-fusion-layout`):** Waiting for owner confirmation to lock **Layout A** (or **B** / **C**) with the new `3 → 1` Stone Fusion feature.

## Figma & Local / Wi-Fi Preview

- Local URL (Laptop): `http://127.0.0.1:8765/draft/web/index.html`
- Same-Wi-Fi Phone URL: `http://192.168.0.100:8765` (or `http://192.168.0.105:8765`)
- Server command: `node y:\Learn\ProjectTotNghiep\game-ui-design\draft\web\serve.js`
