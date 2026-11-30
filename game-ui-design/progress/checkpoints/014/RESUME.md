# Resume Night Ticket

Read this file, `state.json` and the last entries of `progress/prompts.jsonl` first. Load only the skill required by the active phase. All paths below are relative to `game-ui-design` unless absolute.

## Current position

- Project is **The Spike Cross Remastered**, `Y:/Learn/ProjectTotNghiep`.
- Phase `06` / provisional `07` (`v0.1.0`).
- **Active screen awaiting final owner sign-off (`p28`):** `screen.roster` (`MetaHubSceneId.PlayerManagement` — Players / Roster Management, `1v1` scope), locked to **Option B (Open Sideline Stage + Full-Width Translucent Bottom Deck)** with:
  - **Elevated 3D Header & Filter Plaques:** High-contrast 3D plaques for `PLAYER MANAGEMENT`, `Shared Stones` (`[MB-A ×1]`, `[WS-B ×1]`, `[WS-C ×1]`), `04 / 18 OWNED`, and interactive `⇅ Sorted: Rarity S → C / Level ↓ / OVR ↓`.
  - **100% Neutral Gray Stat Bars** fitted inside their parent container + **Dynamic 3D Beveled Buttons (`border 3D động`)**.
  - **Tier-Colored Circular `Upgrade Pool` Progress Ring** beside the athlete name (`+140 / 220` or `MAX` when full).
  - **1v1 Athlete Duel Profile & Signature Trait + 5-Pip Breakthrough Track** in the lower-left bio panel (`3v3` formation removed per 1v1 scope).
  - **Live Wi-Fi Phone Access (`0.0.0.0:8765`):** Auto-fullscreen on phones (`844×390` landscape & `390×844` portrait) with boosted mobile font sizes.
- **Pending question (`p28.roster-phone-confirm`):** Waiting for owner confirmation after testing on their phone over Wi-Fi (`A` finalize `screen.roster` -> advance to `screen.upgrade`, or `B` adjust mobile sizing/details).

## Figma & Local / Wi-Fi Preview

- Local URL (Laptop): `http://127.0.0.1:8765/draft/web/index.html`
- Same-Wi-Fi Phone URL: `http://192.168.0.100:8765` (or `http://192.168.0.105:8765`)
- Server command: `node y:\Learn\ProjectTotNghiep\game-ui-design\draft\web\serve.js`
