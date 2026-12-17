# Night Ticket · Interactive Web Preview (`v0.1.0`)

Provisional interactive preview for **The Spike Cross Remastered** (`screen.home` + `screen.campaign`), sharing semantic tokens (`../tokens.css` / `../design-tokens.json`), component IDs (`../component-map.json`), and local MetaUI assets.

> **Status:** Provisional until `draft/figma-campaign` is executed and read back in Figma (`yyEKcjh8PhOokoWd0EyZxe`), as Figma MCP Starter plan calls are currently rate-limited.

## Run locally

```powershell
node y:\Learn\ProjectTotNghiep\game-ui-design\draft\web\serve.js
```

Open `http://127.0.0.1:8765/draft/web/index.html` in Edge or Chrome.

## Query parameters for direct screen / clean capture

- `?screen=campaign&stage=2&clean=1` — Clean fullscreen Campaign (Stage 02 playable)
- `?screen=campaign&stage=1&clean=1` — Campaign cleared stage (`★★☆`)
- `?screen=campaign&stage=5&clean=1` — Campaign locked tournament arena (`alt_arena.jpg`)
- `?screen=home&clean=1` — Approved Main Menu reference (`screen.home`)
