# Native PvP Arena Builder · 0.1.0 (Style B — Broadcast Fight-Card)

Non-destructive local Figma Design plugin for `screen.arena` (`MetaHubSceneId.PvPArena`), synchronized to **Style B (Broadcast Fight-Card & Floodlight Betting Desk)** selected by the owner in `p19`.

## Run in Figma Desktop

1. Open `https://www.figma.com/design/yyEKcjh8PhOokoWd0EyZxe?node-id=1-59` in Figma Desktop.
2. Choose **Plugins → Development → Import plugin from manifest…** and select `game-ui-design/draft/figma-arena/manifest.json`.
3. Run **Night Ticket Arena Builder**.

## Created native nodes

- Reuses local variables (`Night Ticket · 0.1.0`) and verified fonts (`Lora` / `Inter`).
- Replaces all diamond text placeholders with editable vector **faceted Diamond unit icons** (`icon/diamond`) matching the Top HUD currency unit across HUD, Tier cards, and Pot seal.
- Creates reusable component sets:
  - `ui.input.stepper` — 5 states (`Normal`, `Focused`, `Pressed`, `Disabled`, `Selected`) for the 4 Wager Tier placards (`TIER I`, `TIER II`, `ALL-IN`, `HIGH ROLLER`) with vector Diamond icons.
  - `ui.action.arena` — 5 states (`Normal`, `Focused`, `Pressed`, `Disabled`, `Selected`) for the **Floodlight Wager-Lock Duel Seal** (`Enter Arena` + diagonal broadcast stripe bar + inset dark `POT 10` crest), visually distinct from the Hub/PvE ivory paper tear-off ticket.
- Assembles `screen.arena` (`960 × 540`) to the right of `maxX + 160` with Top HUD (outlined EXP icon + Coin + faceted Diamond), Upper Broadcast Fight-Card (`K. Tanaka` vs `Takeda Shun` + symmetrical Tug-of-War stat bars), and Lower Floodlight Betting Desk.
- Writes native readback JSON to `figma.currentPage.setPluginData('arena-readback', ...)` and console.
