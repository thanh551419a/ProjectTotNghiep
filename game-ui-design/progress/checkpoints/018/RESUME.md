# Resume Night Ticket

Read this file, `state.json` and the last entries of `progress/prompts.jsonl` first. Load only the skill required by the active phase. All paths below are relative to `game-ui-design` unless absolute.

## Current position

- Project is **The Spike Cross Remastered**, `Y:/Learn/ProjectTotNghiep`.
- Phase `06` / provisional `07` (`v0.1.0`).
- **Approved Hub Screens (`p15`–`p32`):**
  - `screen.home` (Main Menu — Night Ticket)
  - `screen.arena` (PvP Arena — Option B Broadcast Fight-Card + `ELITE CHAMPION / Confirm` lottery spin + 4 Diamond wager tiers + Gold `Enter Arena` plaque)
  - `screen.scouting` + `1×`/`10×` Reveals (Shop / Scouting — Option B Center-Stage Spotlight + Left Intelligence Console + 30-Pull Milestone)
  - `screen.roster` (Players / Character Management — Option B 1v1 Open Sideline Stage + Bottom Deck + Consolidated inline `Upgrade +10` & `Breakthrough +1`)
  - `screen.upgrade` — **Consolidated into `screen.roster` (`p30`).**
  - `screen.inventory` (Inventory · Stone Vault — **Locked to Layout C: 3-Position Categorized Lanes `WS / MB / SET` + Multi-Recipe Stone Fusion Workbench (`Tier-Up 3→1` & `Role Convert 2→1`)**, approved in `p32`).
- **Active Screen Under Consultation (`p32` — `Checkpoint 018`):**
  - **Redesigned `screen.campaign` (`MetaHubSceneId.PvEStageSelect` — `PvE Campaign · 1v1 Tour`, 8 Stages, 3-Star 11-Pt Rules, Dynamic School Gym / Main Stadium backdrops)** — previously deferred in `p17` until core hub screens finished, now built in **3 interactive Night Ticket layouts**:
    - **Layout A:** Briefing & 3-Star Overlay + Open Boss Court + Bottom 8-Stage Tour Rail (`draft/campaign-directions/a-briefing-rail.png`)
    - **Layout B (Recommended):** Left 8-Stage Championship Ladder + Center Open Boss Spotlight + Right 3-Star Mission & Start CTA (`draft/campaign-directions/b-ladder-stage.png`)
    - **Layout C:** `4×2` 8-Stage Ticket Grid (Zero Scroll) + Right Boss & Mission Dossier (`draft/campaign-directions/c-grid-dossier.png`)
- **Pending question (`p32.campaign-style`):** Waiting for owner selection of `A`, `B`, or `C` for redesigned `screen.campaign` (or moving to Match Result / In-Match HUD).

## Figma & Local / Wi-Fi Preview

- Local URL (Laptop): `http://127.0.0.1:8765/draft/web/index.html`
- Same-Wi-Fi Phone URL: `http://192.168.0.100:8765` (or `http://192.168.0.105:8765`)
- Server command: `node y:\Learn\ProjectTotNghiep\game-ui-design\draft\web\serve.js`
