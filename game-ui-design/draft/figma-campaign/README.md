# Native Campaign Builder · 0.1.0

Local Figma Design plugin fallback prepared while the Figma MCP Starter plan rate limit blocks remote `use_figma` writes on `yyEKcjh8PhOokoWd0EyZxe`.

## How to run in Figma Desktop (non-destructive)

1. Open the authoritative Night Ticket Figma file: `https://www.figma.com/design/yyEKcjh8PhOokoWd0EyZxe?node-id=1-59` (or an empty draft file for isolated inspection).
2. In Figma Desktop, select **Plugins → Development → Import plugin from manifest…** and choose `game-ui-design/draft/figma-campaign/manifest.json`.
3. Run **Plugins → Development → Night Ticket Campaign Builder**.

## What it creates and preserves

- **Non-destructive placement:** Scans `figma.currentPage.children` and places new Campaign component sets and `screen.campaign` (`960 × 540`) to the right of `maxX + 160`. Existing `screen.home` (`1:59`) and sets (`1:11`, `1:27`, `1:43`) are never modified or overwritten.
- **Token reconciliation:** Reuses existing local variables by slash-separated token name (`palette/*`, `color/*`, `space/*`, `radius/*`, `stroke/*`, `text/*`) and creates only missing Phase 05 tokens with explicit scopes and primitive aliases.
- **Font matching:** Loads `Lora` (`Bold`, `Regular`) and `Inter` (`Regular`, `Semi Bold`, `Bold`) to match the verified `yyEKcjh8PhOokoWd0EyZxe` typography, falling back cleanly to `Georgia` / `Inter` if unavailable locally.
- **Reusable component sets:**
  - `ui.action.primary` — 5 states (`Normal`, `Focused`, `Pressed`, `Disabled`, `Selected`) with ivory Night Ticket surface, amber top bar, semicircular tear notches, dashed perforation, circled arrow vector, barcode stub, and `Eyebrow` / `Label` text properties.
  - `ui.campaign.stage` — 5 states (`Normal`, `Focused`, `Pressed`, `Disabled`, `Selected`) with `StageNum` and `Status` text properties and amber active border.
  - `ui.detail.summary` — Star objective row component with `Stars`, `Objective`, `Condition`, `Reward`, and `Cadence` text properties.
- **Screen composition (`screen.campaign`):** Assembled from component instances plus shared Top HUD, breadcrumb bar, perspective gym court vectors, warm spotlight halo, local `char_opponent.png` raster silhouette, opponent stat plate, and 8 stage selector instances (`01` cleared, `02` active, `03–08` locked).
- **Readback output:** Writes structured node IDs and token counts to `figma.currentPage.setPluginData('campaign-readback', ...)` and prints the JSON to the Figma developer console so `component-map.json`, `screen-map.json`, and `evidence/figma-readback.md` can be updated with verified native IDs.
