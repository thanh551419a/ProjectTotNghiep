# The Spike Cross Remastered — Master Unity UI/HUD Handoff Specification (`v0.2.0`)

> **CRITICAL VERSION NOTICE FOR UNITY AI & ENGINEERS:**
> This specification (`game-ui-design/handoff-unity-v0.2.0/` and `game-ui-design/UNITY_UI_HANDOFF_V2.md`) is the **latest Owner-approved Visual-First & Target-Market-Verified UI Architecture (`?v=55`)**.
> It **SUPERSEDES** `game-ui-design/handoff-unity-v0.1.0/` and `draft/art-direction.md` (`0.1.0`). Do **NOT** implement the old `v0.1.0` half-screen Main Menu right button rail, serif fonts, text-heavy consoles, or inline-only Roster panel. Follow this `v0.2.0` specification and the runnable reference in `handoff-unity-v0.2.0/web/` strictly.

---

## 1. Authoritative Files & Live Reference Routes

Read this document together with the companion machine-readable files inside `game-ui-design/handoff-unity-v0.2.0/`:

1. **`UNITY_UI_HANDOFF.md` (this report):** Complete Unity `uGUI` hierarchy, anchor/layout rules, anti-overlap guarantees, target-device hardware constraints, and C++ ABI / Clean Architecture boundaries.
2. **`tokens-and-maps/design-tokens-v2.json` & `tokens.css`:** Exact color hex/`rgba` values, `S/A/B/C/D-` rarity palettes, `>= 2.5×` typography/icon scale on `1280×720`, radii, and animation timings.
3. **`tokens-and-maps/screen-layout-spec-v2.json`:** Machine-readable mapping of all **8 views** and **11 modals/overlays** to Unity `MetaHubSceneId` routes, `LayoutGroup` settings, and callbacks.
4. **`tokens-and-maps/target-devices-spec.json`:** Hardware, DPI, cutout, GPU, and RAM specifications for the **7 top active-user Android models** in the target deployment market + `iPhone 6/7` small `16:9` baseline.
5. **`web/index.html`, `web/style.css`, `web/app.js`, `web/assets/*`:** Runnable 1:1 visual & interactive ground truth (`?v=55`). Start via `node game-ui-design/draft/web/serve.js` and inspect any state directly:
   - `Home`: `?screen=home&clean=1`
   - `PvE Campaign`: `?screen=campaign&clean=1` (Opponent Details popup: `&oppdetail=1`)
   - `PvP Arena`: `?screen=arena&clean=1`
   - `Scouting`: `?screen=scouting&clean=1` (`10×` Reveal: `&reveal=10`, `1×` Reveal: `&reveal=1`)
   - `Player Management (5A)`: `?screen=roster&clean=1`
   - `Player Update (5B)`: `?screen=player-update&clean=1`
   - `Inventory Bag`: `?screen=inventory&clean=1` (`2→1` Convert: `&imode=transmute`)
   - `Match HUD`: `?screen=match&clean=1` (Overlays: `&ov=pve-win`, `pve-loss`, `pvp-settle`, `level-up`, `confirm-upg`, `warn-gem`, `pause`, `settings`, `custom`)
6. **`screenshots/*.png`:** Verified renders at `1280×720` (Desktop), `800×360` (`1600×720` Redmi/Realme HD+ with `39dp` symmetric notch safe areas), and `667×375` (`iPhone 6/7` small `16:9` phone).

---

## 2. Core Visual Identity ("The Spike Cross" Visual-First Architecture)

1. **Vivid Unblurred Full-Bleed Backdrops (`>75%–82%` Open Scene):**
   - Use full-bleed unblurred court (`assets/court.jpg`) for `Home`, `PvE Stages 01–04`, `Scouting`, `Players`, and `Bag`; use floodlit stadium (`assets/alt_arena.jpg`) for `PvE Stages 05–08`, `PvP Arena`, and `Match HUD`, with only a subtle top/bottom edge vignette (`rgba(8, 10, 15, 0.50 -> 0.08 -> 0.68)`) so top HUD icons and bottom buttons read crisply.
   - **Never** stack opaque boxes inside boxes or cover half the screen with oversized menu rails.
2. **`>= 2.5×` Typography & Icon Scale + Zero Explanatory Prose:**
   - All subtitles, eyebrows, and multi-sentence descriptions are **removed**. Every button/badge uses concise `1–2` word labels paired with large icons (`26px–72px`) or character portraits.
   - Reference stage (`1280×720`) font scale (`tabular-nums` bold sans-serif: `Bahnschrift` / `DIN Condensed Bold` for titles & numerals, `Segoe UI Bold` / `NotoSans-Bold` for labels):
     - Pill/Badge: `16px–19px`
     - Stat/Card Meta: `20px–22px`
     - Section/Card Title: `25px–32px`
     - Primary CTA (`Play`, `×10`, `Spike`): `32px–40px`
     - Result Overlay Hero (`VICTORY`, `DEFEAT`): `46px–52px`
3. **Disciplined Color & Rarity Palette:**
   - **Gold (`#F4C05A` / `#F5C563 -> #DF9E2C`, dark ink `#151618`):** Reserved strictly for primary CTAs (`Play`, `×10`, `Equip To Court`, `+` stat button, `Fuse`/`Convert`, `Spike`), active card borders (`2px–2.5px`), active dock underline, earned `★` stars, and `S-Rank` badges.
   - **Per-Tier Semantic Colors (Applied consistently to crests, card rims, radial glows, OVR text, and crystal icons):**
     - `S-Rank`: Gold `#F4C05A` (`growth = 300`)
     - `A-Rank`: Emerald `#63D297` (`growth = 220`)
     - `B-Rank`: Sky Blue `#67B7E8` (`growth = 160`)
     - `C-Rank`: Silver `#C0C8D2` (`growth = 100`)
     - `D-` (Stone): Slate `#98A0AA`
   - **Currency Icons (Strictly vector/sprite icons — ZERO Unicode `◇` lozenge characters):**
     - `EXP`: Outlined emerald upward emblem `#63D297`
     - `Gold`: Gold coin `#F4C05A`
     - `Diamond`: Faceted sky-blue gem `#8FD4FF`
     - `Breakthrough Stone`: Faceted crystal `#74C0F0` (or tier-tinted)

---

## 3. Target-Market Hardware, Responsive Scaling & Anti-Overlap Rules (CRITICAL)

### 3.1 Target Deployment Device Matrix (From Live User Analytics)
`100%` of the top 7 active-user devices in the deployment market are **6.52"–6.88" HD+ (`720p` short-edge, `~256–269 PPI`) ultra-wide (`19.6:9 – 20.5:9`) Android phones** reporting `320 DPI` (`360dp` landscape height) with **Waterdrop Notches (`32–34dp`)** or **Punch-Hole Cameras (`38dp`)**, and **`58%` run entry-level `IMG PowerVR GE8320 / GE8322` GPUs with `2–3 GB RAM`**:

| Rank | Model Code | Commercial Device | Physical px (Landscape) | Logical `dp` (`320 DPI`) | Cutout Depth | SoC / GPU / RAM |
| :---: | :--- | :--- | :---: | :---: | :---: | :--- |
| 1 | `M2006C3LI` | Xiaomi Redmi 9A / 9i | `1600 × 720` (`20:9`) | `800 × 360` | `32dp` Notch | Helio G25 · **PowerVR GE8320 · 2–3GB** |
| 2 | `RMX3231` | Realme C11 (2021) | `1600 × 720` (`20:9`) | `800 × 360` | `32dp` Notch | SC9863A · **PowerVR GE8322 · 2GB** |
| 3 | `23124RN87I` | Xiaomi Redmi 13C 5G | `1600 × 720` (`20:9`) | `800 × 360` | `32dp` Notch | Dimensity 6100+ · Mali-G57 · 4–8GB |
| 4 | `2411DRN47I` | Xiaomi Redmi 14C 5G | `1640 × 720` (`20.5:9`) | `820 × 360` | `34dp` Notch | Snapdragon 4 Gen 2 · Adreno 613 · 4–8GB |
| 5 | `M2006C3MII` | Redmi 9 / 9 Activ | `1600 × 720` (`20:9`) | `800 × 360` | `32dp` Notch | Helio G35 · **PowerVR GE8320 · 3–4GB** |
| 6 | `23028RN4DI` | Xiaomi Redmi A2 (Go) | `1600 × 720` (`20:9`) | `800 × 360` | `32dp` Notch | Helio G36 · **PowerVR GE8320 · 2–3GB** |
| 7 | `CPH2823` | OPPO A6x 5G | `1570 × 720` (`19.6:9`) | `785 × 360` | **`38dp` Punch-Hole** | Dimensity 6300 · Mali-G57 · 4–6GB |
| Ref | Small `16:9` | iPhone 6/7 / LDPlayer | `1334 × 750` (`16:9`) | `667 × 375` | `0dp` | Flat `16:9` narrow-width baseline |

### 3.2 Unity `CanvasScaler` & Symmetric Notch Safe-Area Implementation
1. **`CanvasScaler` Setup:**
   - Set `UI Scale Mode = Scale With Screen Size`, `Reference Resolution = 1280 × 720`.
   - Dynamically adjust `matchWidthOrHeight` on resolution change:
     - When `aspect >= 1.77f` (`16:9`, `19.6:9`, `20:9`, `20.5:9`): set `matchWidthOrHeight = 1.0f` (Match Height — or `1040×590` compact reference equivalent). On `1600×720` (`20:9`), matching `720` height yields `1600 × 720` canvas units (`+320` extra horizontal units over `1280`!), which naturally absorbs left/right notch cutouts while keeping vertical layouts identical.
     - When `aspect < 1.77f` (`16:10`, `4:3` tablets): set `matchWidthOrHeight = 0.0f` (Match Width) so horizontal content never clips.
2. **Symmetric `>= 39dp` Cutout Safe-Area Floor (Applies to `TopHUD`, `MetaScenes`, AND `MatchHUD`):**
   - Read `Screen.safeArea` AND enforce a symmetric horizontal inset floor whenever `(float)Screen.width / Screen.height >= 1.92f`:
     ```csharp
     float dpi = Screen.dpi > 0f ? Screen.dpi : 320f;
     float minNotchPx = ((float)Screen.width / Screen.height >= 1.92f) ? Mathf.Ceil(39f * (dpi / 160f)) : 0f;
     float safeLeftPx  = Mathf.Max(Screen.safeArea.xMin, minNotchPx);
     float safeRightPx = Mathf.Max(Screen.width - Screen.safeArea.xMax, minNotchPx);
     float symInsetPx  = Mathf.Max(safeLeftPx, safeRightPx); // Symmetric left & right margin!
     ```
   - Why symmetric? Players flip between `LandscapeLeft` and `LandscapeRight`, and certain Android OEM ROMs / emulators report `Screen.safeArea.width == Screen.width` even over waterdrop notches. Symmetric `>= 39dp` inset (`~78 physical px` on `1600×720`) protects `< BACK`, `Home` poster, `⚙ Settings`, `Play`, `◀` Move pad, and `Spike` on **all 7 target phones** while still leaving `1444 × 720` usable canvas area!

### 3.3 Mandatory `PowerVR GE8320 / GE8322` (`2GB RAM`) Performance Rules
1. **ZERO Real-Time UI Blur Shaders:** Do **NOT** use `GrabPass`, URP `ScriptableRendererFeature` UI blur, or multi-pass Kawase blur anywhere in Meta Hub or Match HUD. On `PowerVR GE8320/GE8322` (`Redmi 9A`, `Realme C11`, `Redmi A2`), full-screen blur passes drop frame rate from `60 FPS` to `< 22 FPS` and allocate extra render textures. Instead, use **9-slice dark matte translucent sprites (`rgba(12, 16, 24, 0.90–0.94)`)** with crisp `1.5px–2px` borders.
2. **Memory Budget (`2GB RAM` / Android Go Safe):**
   - Pack all icons, badges, crystals, and round HUD buttons into **1–2 `SpriteAtlas` assets** (minimizing uGUI draw calls).
   - Compress `court.jpg`, `alt_arena.jpg`, and character sprites with **`ASTC 6x6`** on Android (never leave `1920×1080` textures as uncompressed `RGBA32`).
   - Pool dynamic list items (`PlayerCard`, `Rev10Card`, `PullLogRow`, `TapRipple`) — `0 B` per-frame GC allocation.

### 3.4 Mandatory `uGUI` Layout Rules (Preventing Glued Text, Collapsed Cards & Clipped Modals)
1. **Never Allow Card Children to Shrink Horizontally:**
   - Every vertical card (`PlayerCard`, `StageCard`, `StoneTile`, `Rev10Card`) using `VerticalLayoutGroup` **MUST** set:
     - `Child Control Width = true`, **`Child Force Expand Width = true`**
     - `Child Control Height = true`, **`Child Force Expand Height = false`**
   - Inside card footers (`POS · LV.17` left + `OVR 101` right) and stat headers (`ATK` left + `105 +17` right), use `HorizontalLayoutGroup` with **`spacing >= 10f`**, left label aligned `MiddleLeft` (`flexibleWidth = 1`), and right value aligned `MiddleRight` (`minWidth = preferredWidth`, `enableWordWrapping = false`) so text **never glues together** (`WS · LV.17OVR 101` is impossible).
2. **Prevent Character Sprites from Pushing Card Footers Out of Bounds:**
   - Give `.pm-card-top` and `.pm-card-foot` `LayoutElement(flexibleHeight = 0)` (fixed header/footer height).
   - Give the middle `.pm-card-fig` container `LayoutElement(flexibleHeight = 1, minHeight = 0)` + `RectMask2D` (if needed), and set the child `Image.preserveAspect = true` anchored stretch inside `.pm-card-fig`. That guarantees the footer (`Name` + `POS · LV` + `OVR`) is **100% visible** across any grid row height.
3. **Viewport-Safe Modal Centering & Scaling:**
   - Every modal panel (`10× Reveal`, `1× Reveal`, `Scout Info`, `Opponent Details`, `Victory/Defeat/PvP/Pause/Settings`) **MUST** use `anchorMin = anchorMax = pivot = (0.5f, 0.5f)`, `anchoredPosition = Vector2.zero`, and compute uniform `localScale`:
     `float s = Mathf.Min(1f, (safeCanvasW * 0.90f) / modalDesignW, (safeCanvasH * 0.92f) / modalDesignH);`
     All modal animations must run on **`Time.unscaledDeltaTime`** so Pause/Settings/Custom HUD work while `Time.timeScale == 0f`.

---

## 4. Screen-by-Screen Unity `uGUI` Specification (8 Views + 11 Modals)

### Shared Floating Top HUD (`ui.hub.hud` — Visible in Views 1–6, Hidden in View 7 `Match HUD`)
- **Height:** `76px` (`64px` compact) over top gradient `rgba(8, 10, 15, 0.80 -> 0)`.
- **Left Group:**
  - On `Home`: Account Pill (`lvl-badge` circle + `LV.XX` + `64×6px` gold EXP bar).
  - On Sub-Screens (`PvE`, `PvP`, `Scouting`, `Players`, `Player Update`, `Bag`): `< TITLE` back button (`hud-back-chip`, gold `<` chevron + bold scene name). **Important routing rule:** When in `Player Update` (View 5B), clicking `< PLAYERS` returns to `Player Management` (View 5A); in all other sub-screens it returns to `Home`.
  - Wallet Strip: 3 rounded pills (`EXP` emerald icon + value, `Gold` coin icon + value, `Diamond` sky gem icon + value).
- **Center Group (`hud-center-dock`):** 4 icon-over-label tabs (`Home`, `Scouting`, `Players` with emerald owned-count pip, `Bag` with sky total-stone pip). Active tab shows `3px` bottom `#F4C05A` border + warm radial glow.
- **Right Group:** `50×50px` circular `⚙ Settings` icon button (with `+7px` invisible raycast padding).

### View 1 — Main Menu (`screen.home` -> `MetaHubSceneId.MainMenu`)
- **Backdrop:** Full-bleed `court.jpg` + warm golden sunbeam radial flare behind center athlete.
- **Top-Left Floating Featured Poster (`232×152`):** `alt_arena.jpg` card + `Ryuji Sato` art on right + `S · FEATURED` badge, `Ryuji Sato`, and `24 / 50` pity pill on left -> clicks navigate to `ShopScouting`.
- **Center Full-Body Athlete Stage (`380×560`, bottom-anchored):** Subtle gold halo ring + floor shadow + full-body sprite of equipped athlete (`height: 430px`, `preserveAspect = true`) + floating pill `[Rank Crest] Name / POS #Jersey · LV.XX` -> clicking athlete or pill opens `PlayerManagement`.
- **Bottom-Right Compact Action Cluster (`~5.3%` screen area — replaces old half-screen menu):**
  - Left card: `PvP` (`126×92`, crossed-swords duel icon, `PvP`, `3–10 ◆`) -> opens `PvPArena`.
  - Right stack (`226px` wide): Current unlocked stage pill (`STAGE 03   ★★☆`, `42px` tall) above Primary Gold `Play` CTA (`226×92`, volleyball icon + `Play` `40px` bold + foil sheen) -> opens `PvEStageSelect`.

### View 2 — PvE Campaign (`screen.campaign` -> `MetaHubSceneId.PvEStageSelect`)
- **Backdrop:** Switches dynamically between `court.jpg` (Stages `01–04` Gym) and `alt_arena.jpg` (Stages `05–08` Stadium).
- **Left `4×2` Photo Stage Grid (`8` stages):**
  - Unlocked card: Court photo background, top `[01..04]` badge + `[+1 ◆]` / `[✓]` first-clear gem pill, center boss sprite, bottom `★★★` star row. Selected card has `2.5px` `#F4C05A` border + glow.
  - **Locked Mystery Rule (`Stages 05–08`):** Dashed border, darkened silhouette sprite, lock icon, and **`???`** pill. Clicking a locked stage **keeps all fields masked as `???`** on the right dossier too (`STAGE ???`, difficulty `???`, name `???`, stats `?`, rewards `???`, disabled `Locked` CTA).
- **Right Rival Dossier Panel (`428px` wide):**
  - Top row: `STAGE XX` + Difficulty pill (`EASY` emerald, `NORMAL` sky, `HARD` gold, `BOSS` crimson) + circular `(i)` button (`46×46px` -> opens `#modal-opp-details`).
  - Opponent Visual Showcase card: Left boss sprite + `[Rank]` badge; Right Boss Name, `POS #Jersey · Height cm`, `5` Breakthrough pips, **Symbolic Upgrade Progress Ring** (`66×66px` circular radial `Image.fillAmount` arc + upward arrow icon inside — **strictly ZERO numbers inside the ring**), and `2×2` mini stat cells (`ATK`, `DEF`, `SPD`, `JMP`).
  - 3-Star Reward Strip (`★ +Gold`, `★★ +EXP`, `★★★ +1 ◆` or `✓`) + Primary Gold `Play` CTA (`70px` tall).

### View 3 — PvP Arena (`screen.arena` -> `MetaHubSceneId.PvPArena`)
- **Backdrop:** Full-bleed `alt_arena.jpg`.
- **Upper 1v1 Open Court Face-Off (`0px` frame resize across all rivals):**
  - Left Fighter: Full-body equipped athlete + warm glow + pill (`Name` / `POS #Jersey · LV`).
  - Center `VS` Tug-of-War Card (`340px` wide): `VS` gold header + 4 horizontal mirrored stat comparison rows (`Left Val | Gold Left Bar | ATK/DEF/SPD/JMP | Emerald Right Bar | Right Val`).
  - Right Rival: Full-body rival sprite + emerald glow + pill (`Rival Name` / `Rank · #Code · POS` + `50×50px` **`🎲` Dice Lottery Roll** button that runs a decelerating slot-flicker rival roll).
- **Bottom Stake & Entry Dock (`max-width: 820px`, `76px` tall):**
  - 4 Diamond Wager Placards (`3 ◆`, `5 ◆`, `8 ◆`, `10 ◆`, showing `Pot` / shortfall state) + Primary Gold `Play` CTA (switches label to `No ◆` and opens `#ov-warn-gem` if `walletDiamonds < selectedStake`).

### View 4 — Scouting (`screen.scouting` -> `MetaHubSceneId.ShopScouting`)
- **Backdrop:** Full-bleed `court.jpg` + overhead golden spotlight cone.
- **Left Spotlight Zone:**
  - Top-left `50×50px` `(i)` button -> opens `#modal-scout-info` (`Rates`, `Pool 18`, `Log`).
  - Center full-body featured athlete sprite over tier-colored halo.
  - 4-card Featured Portrait Thumbnail Strip (`78×78px` square portrait buttons with `[Rank]` corner tag; tapping switches spotlight athlete with `0px` layout shift).
  - Single-row Hero Caption bar (`[Rank Crest]` | `Name #Jersey` + `POS · cm` | `OWNED` emerald / `NEW` gold tag | 4 compact `ATK / DEF / SPD / JMP` cells).
- **Right Recruitment Dock (`360px` wide):**
  - `S-Rank Pity` gauge card (`gold-rim`,gem icon + `24 / 50` + gold progress bar).
  - `30-Pull Milestone` claimable gauge card (`mint-rim`, crystal icon + `24 / 30` or `CLAIM!` / `✓` + emerald progress bar).
  - Compact Pull Pair: `×1` (`1 ◆` dark glass button) + `×10` (`10 ◆` gold foil primary button, `1.22fr` width).

### View 5A — Player Management (`screen.roster` -> `MetaHubSceneId.PlayerManagement`)
- **Clean Owned-Only Roster Grid (1v1 Scope — No 3v3 Formation, No Cluttered Filter Bars):**
  - Header bar: `[N OWNED]` gold-rimmed pill + `Tap a player to upgrade` hint on left; `[Scout New ›]` shortcut button on right (`NavigateTo(ShopScouting)`).
  - Scrollable **4-Column Card Grid** (`minmax(236px, 1fr)`, row height `>= 236px` desktop / `208px` mobile; sorted: Equipped first -> Rarity `S..C` -> Level desc):
    - Top row: `[Rank Crest]` left, `[★ ACTIVE]` (gold) or `[BT +n]` (emerald) or `[POS]` (neutral) badge right.
    - Center: Tier radial glow + centered full-body sprite (`minHeight = 0`, `preserveAspect = true`).
    - Footer (`1.5px` top divider): Athlete `Name` + full-width spaced meta row (`POS · LV.XX` left, tier-colored `OVR XXX` right).
  - **Interaction:** Tapping any owned athlete card selects that athlete and navigates to **View 5B (`Player Update`)**.

### View 5B — Player Update (`screen.player-update` -> `MetaHubSceneId.PlayerUpgrade`)
- **50% / 50% Two-Column Split (`.pu-split`):**
  - **Left Column (50% — Character Showcase):**
    - Top ID bar: `[Rank Crest]` + `Name` & `POS #Jersey · LV.XX` + right `OVR` badge box.
    - Center full-body athlete stage (`tier` glow + floor shadow + large sprite).
    - Bottom full-width button: Gold `Equip To Court` (or emerald `★ Active On Court` disabled when already equipped).
  - **Right Column (50% — Individual `+ / −` Stat Allocation & Breakthrough):**
    - Top Pool Bar: `STAT POOL   remPool / growth` on left + `+2 · 30 [Coin]` cost pill on right.
    - **4 Individual Stat Upgrade Rows (`ATK`, `DEF`, `SPD`, `JMP`):** Each row contains `Label` (left) + `Current Value` (right) above a tier-gradient progress bar (`val / 200`), paired on the right with **`−` (`50×48px` dark keycap)** and **`+` (`50×48px` gold keycap)** stepper buttons (enabling direct per-stat `+` upgrade or `−` refund/pending step adjustment).
    - **Bottom Breakthrough Row (`2` equal columns):**
      - Left Stone Shortcut Button (`#pu-open-bag`): Faceted crystal icon + `POS-RANK   ×qty` + `5` Breakthrough pips -> tapping opens `InventoryBag` pre-selected to that `[POS - RANK]` stone!
      - Right Breakthrough CTA: Emerald foil `Breakthrough +n` when `qty > 0`, gold-bordered `Get Stone ›` (opens `InventoryBag`) when `qty == 0`, or `MAX BT ✓` when `bt == 5`.

### View 6 — Inventory · Crystal Bag (`screen.inventory` -> `MetaHubSceneId.InventoryBag`)
- **Left Categorized Crystal Lanes (`1.24fr`):**
  - 3 horizontal position lanes: **`WS`** (`5` cards: `S, A, B, C, D-`), **`MB`** (`4` cards: `S, A, B, C`), **`SET`** (`4` cards: `S, A, B, C`) = `13` total stone slots.
  - Each lane has a left header (`WS / MB / SET` + total `×count`) and clickable `.scard` tiles (`Rank` top-left, `×qty` top-right, tier-colored faceted crystal SVG center; dimmed when `×0`, gold border when selected).
- **Right Visual Multi-Socket Alchemy Workbench (`420px` desktop / `344px` mobile):**
  - Top mode tabs: **`3 → 1`** (Same-Role Tier-Up: `D- -> C 85%`, `C -> B 75%`, `B -> A 45%`, `A -> S 20%`, fail refunds `req - 1` stones & adds `+Lucky%` pity) and **`2 → 1`** (Same-Rank Cross-Role Convert `80% + Lucky%`, with target role pills `→ WS / → MB / → SET`).
  - **Visual Socket Diagram (`.alchemy-stage`):** Left `2` or `3` dashed/filled crystal sockets (`POS-RANK (have/req)`) -> Center circular `%` success ring + `+Lucky%` emerald badge -> Right output crystal orb (`Target POS-RANK`).
  - Outcome status toast + Primary Gold `Fuse` / `Convert` CTA with `[Gold Cost]` badge.

### View 7 — In-Match Gameplay HUD (`screen.match` -> `New Scene.unity`)
- **Sightline Contract:** `>82%` clear court/net/ball visibility; shared Hub `TopHUD` is hidden; horizontal padding obeys the symmetric `>= 39dp` notch safe area.
- **Top Bar:**
  - Top-left: Compact pill (`[INPUT_TRACE]` / diagnostic toggle).
  - Top-center: Broadcast Scoreboard (`P1 + serve pip | 10 : 08 | P2 + serve pip`, gold top border) + horizontal Spike Telemetry pill (`136 km/h | 3.32 m`, pops `scale 1.12` for `220ms` on valid spike).
  - Top-right: Circular `⚙ Custom HUD` button + Gold `⏸ Pause` button (`50×50px`).
- **Bottom Touch Controls (Scalable via `--hud-ctrl-scale`, Unity `55%–260%` contract):**
  - Bottom-left Move Zone: Either Split round pads (`◀` and `▶`, `86×86px` logical = `52.5dp` on `800×360`) or horizontal `Slider` bar.
  - Bottom-right Action Cluster: 4 illustrated round volleyball buttons:
    - `Bump` (`82×82px` = `50dp`, emerald rim, hold/release for 2-phase Attack Serve & receive, bottom-up cooldown sweep `300ms` **on ball contact only**).
    - `Set` (`82×82px` = `50dp`, sky rim).
    - `Jump` (`86×86px` = `52.5dp`, ivory rim, `80%` ascent gate for airborne spike).
    - `Spike` (`110×110px` = `67.1dp`, gold radial gradient, bottom-right `L / M / S` mode pip supporting `DedicatedSpike` hold-drag `>= 0.22s` mode switching + cooldown sweep).
- **Inline Custom HUD Editor (`#m-custom-ui-sheet`):** Scale slider + `◀ / ▶` vs `Slider` movement toggle + `Reset` / `Save` (reserving top `15%` HUD zone during drag).

### Shared Modals & End-Match Overlays (`11` Total)
1. **`#modal-reveal-ten` (`850px` wide):** Header (`×10` left, `NEW n` gold pill + `+m [Stone]` sky pill + `✕` close right), **`5×2` uniform `138px`-tall card grid** (each `.rev10-card` has tier border/glow, top-left `[Rank]` crest, top-right `NEW` gold or `+1 [Stone]` sky badge, centered `70px` sprite, single-line athlete name), Footer (`Bag`, `OK`, `×10 · 10 ◆`).
2. **`#modal-reveal-single` (`680px` wide):** Left `200×236px` spotlight sprite + Right tier/outcome badge, `Name #Jersey`, stats or `+1 [POS-RANK]` stone box, Footer (`OK`, `Equip`, `×1 · 1 ◆`).
3. **`#modal-scout-info` (`760px` wide):** 3 pill tabs (`Rates` 4-card S/A/B/C grid | `Pool 18` `6×3` clickable portrait grid | `Log` pull history list) + `✕`.
4. **`#modal-opp-details` (`680px` wide):** Left `200px` rival portrait card + Right stage title, `✕`, 4 spaced stat comparison rows (`Icon + Stat` left, `Value + Delta pill` right, progress bar below), `Play →`.
5. **`PvE Victory 3★` (`640px`):** `VICTORY` + `11 : 03` + `★★★`, 3 reward cards (`+Gold`, `+EXP`, `+1 ◆`), Account `LV` EXP gain bar, `Home / Retry / Next →`.
6. **`PvE Defeat` (`540px`):** Crimson `DEFEAT` + `07 : 11` + `☆☆☆`, `Home / Players / Retry →`.
7. **`PvP Settlement` (`580px`):** Emerald `VICTORY` or Crimson `DEFEAT` + Score, 3-row Diamond Ledger (`Stake`, `Pot`, `Net +◆ / -◆`), `Home / Arena →`.
8. **`Account Level Up` (`480px`):** `LEVEL UP`, `LV.08 → LV.09`, `+1 ◆` banner, `Claim`.
9. **`Confirm Action` (`500px`) & `Not Enough Diamonds` (`500px`):** Single-focus confirmation / resource shortfall dialog with clear recovery CTA.
10. **`Pause Menu` (`480px`) & `Settings Modal` (`500px`):** `PAUSED` (`Resume`, `Custom HUD`, `Settings`, `Restart`, `Home`); `Settings` (`BGM` slider, `SFX` slider, `Touch / Keys` input mode toggle, `Save`).

---

## 5. Protected Architecture, C++ ABI & Guardian Rules (`AGENTS.md` Compliance)

When implementing this handoff in Unity (`Unity/**`), strictly obey all workspace governance rules:

1. **100% C++ Write-Lock:** Never modify `MyGame/Source/**` or ABI structs (`Input = 36B`, `SimEntityData = 156B`, `data = 4772B`).
2. **Upper-Layer `anim`-Blindness & Authoritative Bindings:**
   - Never poll raw `posY` or `isGrounded` in UI scripts to guess cooldowns or jump states.
   - Read cooldown progress strictly from `SimCharacterPresentationData` (`cooldownAction`, `cooldownRemainMs`, `cooldownDurationMs`), spike telemetry from `SimulationDataTable` (`spikeContactHeight` + ball speed), and pause state via the existing Two-Layer Pause (`Time.timeScale = 0f`, `Animator.speed = 0f`, UI animations on `Time.unscaledDeltaTime`).
3. **Anti-Patchwork & Standalone Harness Guards (`spike_unity_guardian`):**
   - Zero `GameObject.Find`, `GetComponent`, `Instantiate` (unpooled), or `new Material` inside `Update` / `LateUpdate` / `OnGUI`.
   - Guard any `UnityEngine` reference in files shared with standalone `.NET` `UnityDecoderHarness` behind `#if UNITY_5_3_OR_NEWER`.
   - Preserve exact press/hold/release/drag-switch input contracts on `SpikeInputAdapter.cs` and `P02ActionButtonBootstrap.cs` (`Bump` hold/release Attack Serve, `DedicatedSpike` `>= 0.22s/0.25s` drag switcher, direct `Action_5..7` taps).
4. **Presentation Restyling vs. Optional Economy Extensions:**
   - **Implement Immediately (100% Presentation):** All `v0.2.0` layouts, colors, `>=2.5×` typography/icons, Top HUD 4-icon dock, compact Home corners, PvE `???` mystery masking + zero-number Symbolic Upgrade Ring + Opponent Details modal, 4-column Roster -> 50/50 Player Update split, Match HUD round illustrated controls, symmetric `>=39dp` notch safe area, and no-blur PowerVR matte surfaces.
   - **Wire to Existing Providers or Confirm Extension Scope:** Contender Lottery Roll animation (can play as visual reveal on rival selection), Scouting Pity/Milestone/Log telemetry, and `3→1` / `2→1` Crystal Fusion recipes (wire to economy service if enabled, or keep existing stone count bindings authoritative without breaking `P02 / P03 / P04` `0 FAIL` acceptance tests).
