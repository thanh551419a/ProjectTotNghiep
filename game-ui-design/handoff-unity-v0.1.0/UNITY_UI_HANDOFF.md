# The Spike Cross Remastered — Approved UI/HUD Handoff Package (`Night Ticket v0.1.0`)

## 1. Purpose & Authoritative Sources of Truth
This directory (`game-ui-design/handoff-unity-v0.1.0/`) is the **owner-approved visual & interaction handoff** (`"chốt toàn bộ"`) for implementing the redesigned Meta Hub, In-Match Gameplay HUD, Pause/Custom UI, Match Settlements, and System Popups in Unity (`uGUI`).

**Do NOT pass only `index.html` in isolation** — read the complete set below together:
1. **`UNITY_UI_HANDOFF.md` (this file):** Screen-by-screen Unity mapping, interactive motion specs, and scope boundaries.
2. **`web/style.css` & `web/tokens.css`:** Exact `rgba(...)` dark-translucent surface opacities, 3D beveled borders, typography scales, rarity palettes, and keyframe/transition timings.
3. **`web/index.html` & `web/app.js`:** Complete DOM/component hierarchy and dynamic state rendering (including `Players`, `Inventory`, `PvE Campaign` Option C, `In-Match HUD`, and all `07 — Shared Popups & Overlays`).
4. **`tokens-and-maps/design-tokens.json`, `component-map.json`, `screen-map.json`, `art-direction.md`:** Semantic design tokens and Unity `GameObject` anchor/route mappings.
5. **`screenshots/*.png`:** Visual ground-truth renders at `1366×768` (desktop) and `844×390` (phone landscape) for pixel/composition verification.

---

## 2. Core Visual System ("Night Ticket" Atmospheric Dark Game UI)
- **Unified Atmospheric Backdrop:** Never stack opaque boxes inside boxes. Every scene sits over a darkened, softly lit court/arena backdrop (`#0E1014` base + vignette wash) with **dark translucent glass/matte panels** (`rgba(15, 17, 20, 0.58)` to `rgba(18, 21, 26, 0.94)`) and crisp `1px` hairline borders (`rgba(255, 255, 255, 0.10–0.18)`).
- **Restrained Gold Ratio:** Gold (`#F0B64C` / `#F5C360 -> #DF9E2C`) is reserved **strictly** for:
  - Primary Action CTAs (`Play PvE`, `Start Stage`, `Enter Arena`, `Scout ×10`, `Upgrade`, `Synthesize`, `SPIKE`),
  - Active/Selected card borders (`1.5px solid #F0B64C`),
  - Earned Stars (`★`), S-Rank crests, and Gold Coin icons.
  - All secondary text, stat bars, and neutral buttons use warm ivory (`#F8F5EE`), cool silver (`#C2C6C0`), and slate (`#9BA09A`).
- **Tier / Rarity Color Coding:**
  - **S-Rank:** Gold `#F0B64C`
  - **A-Rank:** Emerald `#63D297`
  - **B-Rank:** Sky Blue `#67B7E8`
  - **C-Rank:** Silver Slate `#A7B0BA`
- **Mobile Landscape & Safe-Area Scaling:**
  - Reference landscape stage: `1920×1080` (`CanvasScaler` `Match Width Or Height = 0.5`), verified down to `844×390` and narrow browser viewports with zero text overlap or clipping.

---

## 3. Unity-Implementable Interactive Micro-Effects (Mandatory on Clickable Controls)
Implement via lightweight reusable `MonoBehaviour` components (`IPointerEnterHandler`, `IPointerExitHandler`, `IPointerDownHandler`, `IPointerUpHandler`) with `0 B` per-frame GC:
1. **Universal Spring Hover & Press Physics:**
   - Hover: `localScale = 1.012f`, `anchoredPosition.y + 1.5f` (`135ms` ease-out).
   - Press: `localScale = 0.974f`, `anchoredPosition.y - 2.0f` (`90ms` snappy press, `135ms` release).
2. **Pooled Radial Tap Ripple (`.ui-tap-ripple`):**
   - Single pooled radial UI `Image` spawned at local pointer hit position: scales `0.18 -> 2.6` while alpha fades `0.52 -> 0` over `340ms`.
3. **5 Role-Differentiated Button Effects (Never apply 1 identical effect to every button):**
   - **Primary Gold CTAs (`fx-foil-wave`):** Diagonal specular sheen sweep + `3px` dark-amber 3D bottom bevel (`#8A5A0C`).
   - **Tactical / Confirm / Pause / Details CTAs (`fx-corner-reticle`):** 2px corner reticle brackets (`┌ ┘`) expanding slightly on hover/press.
   - **Play PvE Ticket (`fx-ticket-stamp`):** Cream sports-ticket plaque with dashed stub & circular arrow stamp.
   - **Special / Bump / Milestone (`fx-aura-pulse`):** Soft rim alpha pulse (`2.4s`).
   - **Secondary Tabs / Cards / Filters (`fx-keycap`):** Clean 3D mechanical keycap bevel (`border-bottom: 2.5px solid #07080A`) + `2.8s` subtle breathing rim on `.is-selected`.
4. **Modal Spring Pop-In:**
   - Dialogs open from `scale = 0.94f, alpha = 0f` to `scale = 1.0f, alpha = 1f` in `175ms` (`unscaledDeltaTime` so it works while `Time.timeScale == 0f` in Pause!).

---

## 4. Screen-by-Screen Approved Specification

| Screen / Overlay | Reference Screenshot | Approved Layout & Key Elements |
| --- | --- | --- |
| **Shared Top HUD** (`ui.hub.hud`) | `screenshots/home-preview.png` | Account Level ring + EXP bar, outlined EXP icon, Gold Coin icon, faceted Diamond icon (no Unicode lozenges), `Bag`, `Settings`, `Scenes` / `Full Screen`. |
| **1. Main Menu (`screen.home`)** | `screenshots/home-preview.png`, `home-compact-844x390.png` | Full-body equipped athlete on court left + clickable bottom-left Athlete Summary Plate; Right rail with large cream `Play PvE` Night Ticket, `Play PvP` secondary card, and 3 utility rows (`Shop / Scouting`, `Player Management`, `Inventory Bag`). |
| **2. PvE Campaign (`screen.campaign` — Option C)** | `screenshots/campaign-preview.png`, `campaign-locked-mystery.png`, `campaign-opp-details-modal.png` | Left `4×2` 8-Stage Grid: unopened stages (`05–08`) conceal title/rival/difficulty/rewards as **`???`** on tiles AND across the entire Right Dossier when clicked. Unlocked stages show `DIFFICULTY` bar + **`1:1` Square Opponent Card** (Avatar, Position/Rank, Height `cm`, **Symbolic Upgrade Ring with NO numbers inside**, `BT` pips, and `Stat Details ›` button opening `#modal-opp-details`). |
| **3. PvP Arena (`screen.arena` — Option B)** | `screenshots/arena-preview.png`, `arena-compact-844x390.png` | Broadcast 1v1 Fight-Card (`0px` fixed frame geometry across all rivals), center `HEAD-TO-HEAD` stat tug bars + `ELITE CHAMPION` + `Confirm` button, bottom `Floodlight Betting Desk` (`3 / 5 / 8 / 10` faceted Diamond placards + Gold `Enter Arena` plaque). |
| **4. Shop / Scouting (`screen.scouting` — Option B + Reveals)** | `screenshots/scouting-preview.png`, `scouting-reveal-single.png`, `scouting-reveal-ten.png` | Left Scouting Intelligence Console (`S-Rank Pity`, `Odds / Pool (18) / History` tabs, 4-card Featured Showcase); Center open floodlight stage; Right 30-Pull Milestone + Shared Stone Bag shortcut + `Scout ×1` (`1 ◆`) / `Scout ×10` (`10 ◆`) + `1×` & `10×` Reveal modals. |
| **5. Player Management (`screen.roster` — Option B, Consolidated Upgrade)** | `screenshots/roster-preview.png`, `roster-max-preview.png` | Strictly **1v1 scope** (no 3v3 formation). Upper 3-column Sideline (`Left Bio + Biometrics + Signature Trait + BT pips`, `Center Open Athlete`, `Right Name + Tier-Colored Circular Upgrade Pool Ring (+pts or MAX) + 4 Neutral-Gray Fitted Stat Bars + Equip / Inline Upgrade +10 & Breakthrough +1 CTAs`); Bottom translucent horizontal athlete card deck + 3D `Sorted` plaque. *(Standalone `PlayerUpgrade` scene is consolidated here.)* |
| **6. Inventory · Stone Vault (`screen.inventory` — Layout C)** | `screenshots/inventory-preview.png`, `inventory-role-convert.png` | Left **3-Position Categorized Lanes (`Wing Spiker WS`, `Middle Blocker MB`, `Setter SET`)** across all 13 stone slots; Right **Multi-Recipe Stone Fusion Workbench** (`Tier-Up 3→1` & `Role Convert 2→1`) + Compatible Athletes inspector. |
| **7. In-Match Gameplay HUD (`screen.match` + `custom`)** | `screenshots/match-hud-preview.png`, `match-hud-compact-844x390.png` | `>80%` clear court visibility. Top-left `[INPUT_TRACE]` toggle; Top-center Broadcast Scoreboard + horizontal `SPIKE km/h | CONTACT m` badge; Top-right `⚙ Custom UI` (`55%–260%` button scale + Split Pads vs Slider, reserving top `15%`) & `⏸ Pause`; Bottom-left movement; Bottom-right `BUMP` (`300ms` contact CD), `SET`, `JUMP` (`80%` gate), and `SPIKE` (`LIGHT/MED/STRONG` switcher + CD sweep). |
| **8. Match Settlements & System Popups (`07 — Shared Overlays`)** | `screenshots/overlay-pve-victory.png`, `overlay-pve-defeat.png`, `overlay-pvp-settlement.png`, `overlay-system-dialogs.png`, `overlay-pause-menu.png` | **Pause Menu** (`Resume`, `Customize HUD`, `Audio & Input Settings`, `Restart`, `Exit`), **PvE Victory 3★** (3 reward cards + Account EXP gain bar + `Main Menu / Retry / Next Stage`), **PvE Defeat** (`No Rewards` callout + `Main Menu / Upgrade Player / Retry`), **PvP Diamond Settlement** (`Win +◆` & `Loss -◆` ledger), **Account Level Up** (`+1 ◆`), **Confirm Upgrade**, **Not Enough Diamonds**, and **Settings Modal** (`BGM`, `SFX`, `Mobile Touch / Desktop Keys`). |

---

## 5. Protected Architecture & Feature Scope Notes (Read Before Editing Unity C#)
1. **C++ Simulation & ABI Lock (`AGENTS.md`):** Never modify `MyGame/Source/**`. Never read raw `posY` / `isGrounded` in UI scripts for animations or cooldowns; bind strictly to `SimulationDataTable` / `SimCharacterPresentationData` (`cooldownRemainMs`, `cooldownDurationMs`, `spikeContactHeight`) and existing Meta data providers.
2. **Presentation Restyling vs. Optional Feature Extensions:**
   - **Pure Presentation (Implement Immediately):** All Night Ticket surfaces, typography, gray stat bars, circular Upgrade Pool ring, `???` locked campaign masking, Opponent Stat Details modal, micro-interactions, HUD styling, Pause/Settings, and Result/System popups.
   - **New Gameplay/Economy Feature Extensions (Confirm with Owner or wire cleanly if requested):**
     - *PvP Arena:* `Stake Confirm -> Contender Lottery Roll` (can run as presentation reveal over matched rival or hook matchmaking).
     - *Shop / Scouting:* `50-Pull S-Rank Pity`, `30-Pull Milestone Stone`, and `Pull History` log.
     - *Inventory:* Probability-based `Stone Fusion` (`3→1 Tier-Up` & `2→1 Role Convert`).
