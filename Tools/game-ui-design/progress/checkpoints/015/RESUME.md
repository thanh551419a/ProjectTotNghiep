# Resume Night Ticket

Read this file, `state.json` and the last entries of `progress/prompts.jsonl` first. Load only the skill required by the active phase. All paths below are relative to `game-ui-design` unless absolute.

## Current position

- Project is **The Spike Cross Remastered**, `Y:/Learn/ProjectTotNghiep`.
- Phase `06` / provisional `07` (`v0.1.0`).
- **Approved Hub Screens (`p15`–`p29`):**
  - `screen.home` (Main Menu — Night Ticket)
  - `screen.arena` (PvP Arena — Option B Broadcast Fight-Card + `ELITE CHAMPION / Confirm` lottery spin + 4 Diamond wager tiers + Gold `Enter Arena` plaque)
  - `screen.scouting` + `1×`/`10×` Reveals (Shop / Scouting — Option B Center-Stage Spotlight + Left Intelligence Console + 30-Pull Milestone)
  - `screen.roster` (Players / Character Management — Option B 1v1 Open Sideline Stage + Bottom Deck + Tier-colored circular `Upgrade Pool` ring + gray fitted stat bars, explicitly approved in `p29`)
- **Latest Synchronization & Mobile Upgrade (`p29` — `Checkpoint 015`):**
  - **Unified Atmospheric Depth & 3D Polish Across All 4 Scenes:** Synced `Home`, `PvP Arena`, and `Shop / Scouting` with the exact dark-translucent glass/matte overlay surfaces (`rgba(15,17,20,0.58)` + `backdrop-filter: blur(8px)`), blurred stadium backdrop, elevated 3D header plaques (`| PVP ARENA · 1V1 DUEL`, `| PLAYER SCOUTING`), dynamic 3D beveled borders (`border 3D động`), and restrained gold hierarchy of `Player Management` without altering any approved layout.
  - **Unity-Style Proportional Mobile Stage Scaler (`applyResponsiveStageScale`):** Eliminated mobile browser-bar layout crushing (`~800×285` with Chrome address bar) and `844×390` landscape overlap across every scene (`Home`, `Arena`, `Scouting`, `Roster`) plus modals (`--ui-scale`), and replaced the colliding floating `☰ Screens` pill with an integrated `Scenes` quick-jumper dialog inside `.top-hud`.
  - **True Fullscreen Toggle (`#hud-fullscreen-btn` + `manifest.json`):** Added `Full Screen` / `Exit Full` button in `.top-hud` (and portrait bottom prompt) invoking `requestFullscreen({ navigationUI: 'hide' })` + `screen.orientation.lock('landscape')` to hide the Chrome address bar and Android status bar.
- **Pending question (`p29.all-scenes-mobile-confirm`):** Waiting for owner confirmation after testing `Full Screen` and all 4 scenes (`Home`, `PvP Arena`, `Shop / Scouting`, `Player Management`) on phone over Wi-Fi before advancing to `screen.upgrade` (`Player Upgrade & Breakthrough`).

## Figma & Local / Wi-Fi Preview

- Local URL (Laptop): `http://127.0.0.1:8765/draft/web/index.html`
- Same-Wi-Fi Phone URL: `http://192.168.0.100:8765` (or `http://192.168.0.105:8765`)
- Server command: `node y:\Learn\ProjectTotNghiep\game-ui-design\draft\web\serve.js`
