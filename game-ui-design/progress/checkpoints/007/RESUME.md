# Resume Night Ticket

Read this file, `state.json` and the last entries of `progress/prompts.jsonl` first. Load only the skill required by the active phase. All paths below are relative to `game-ui-design` unless absolute.

## Current position

- Project is **The Spike Cross Remastered**, `Y:/Learn/ProjectTotNghiep`.
- Phase `06` / provisional `07` (`v0.1.0`).
- **PvP Arena (`screen.arena`) — Finalized with Fixed Frames + Confirm Lottery Spin (`p21`):**
  1. **0px Frame Stability:** Locked `.fc-banner` (`minmax(0, 1fr) minmax(0, 1.15fr) minmax(0, 1fr)`), `.fc-portrait-wrap` (`168 × 260`), `.fc-img` (`146 × 226`), `.fc-bio h2` (`76px` fixed 2-line height), and `.fc-desk` (`118px` fixed height) so switching or spinning across any contender (`Takeda Shun`, `Kuroda Ren`, `Hoshino Kai`, `Ryuji Sato`) or stake (`3–10`) causes **0.00 px** frame resize.
  2. **Center Bottom Strip (`arena.confirm`):** Replaced manual `Prev/Next` buttons with the **`ELITE CHAMPION`** tier badge on the left and a **`Confirm`** button on the right.
  3. **Contender Lottery Spin (`quay xổ số`):** Clicking **`Confirm`** after choosing an eligible diamond stake runs a 13-step decelerating slot-reel draw across contenders before revealing the matched opponent, ready for **`Enter Arena`**.
  4. **Scope / Handoff Note:** Replacing manual `Prev/Next` rival cycling with *Select Stake → Confirm → Lottery Rival Draw* is an **Owner-requested interaction change** recorded in `state.json` (`revision_log` / `pending_decisions`) so Phase 11 (`game-ui-implementation`) aligns whether this is a presentation roll or matchmaking logic update.
- **Approved screens / gates:** `G0`, `G1` (`C - Night Ticket`), `G2` specification, `screen.home` (`1:59` Main Menu), and `screen.arena` visual layout (`p21`).
- **Deferred screen:** `screen.campaign` (PvE Stage Selection) — deferred in `p17` for later redesign.
- **Pending question (`p21.next-screen`):** Confirm the `Confirm` lottery roll feel on `screen.arena` and choose the visual layout direction to start **Shop / Scouting (`screen.scouting`)**.

## Figma & Local Preview

- Authoritative Figma file: `https://www.figma.com/design/yyEKcjh8PhOokoWd0EyZxe?node-id=1-59` (Figma MCP Starter quota currently rate-limited).
- Synchronized local plugin: `draft/figma-arena/manifest.json` + `code.js` (`node --check` verified).
- Live no-store web preview server: `node y:\Learn\ProjectTotNghiep\game-ui-design\draft\web\serve.js` (`http://127.0.0.1:8765/draft/web/index.html`).
