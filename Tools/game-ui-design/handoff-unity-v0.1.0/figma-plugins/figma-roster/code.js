// Night Ticket Roster Builder v0.1.0 — Locked Option B (Atmospheric Translucent Depth & Low-Gold Accent)
const TOKENS = {"palette.coal":{"type":"color","value":"#191A19"},"palette.panel":{"type":"color","value":"#30312E"},"palette.raised":{"type":"color","value":"#41423C"},"palette.paper":{"type":"color","value":"#F2EBDD"},"palette.muted":{"type":"color","value":"#C6C4B7"},"palette.amber":{"type":"color","value":"#FFC04B"},"palette.dark":{"type":"color","value":"#20211E"},"palette.line":{"type":"color","value":"#74766B"},"palette.error":{"type":"color","value":"#FFAC9D"},"palette.success":{"type":"color","value":"#A0D9B2"},"color.canvas":{"type":"color","value":"{palette.coal}"},"color.surface":{"type":"color","value":"{palette.panel}"},"color.pressed":{"type":"color","value":"{palette.raised}"},"color.ticket":{"type":"color","value":"{palette.paper}"},"color.text":{"type":"color","value":"{palette.paper}"},"color.secondary":{"type":"color","value":"{palette.muted}"},"color.focus":{"type":"color","value":"{palette.amber}"},"color.ink":{"type":"color","value":"{palette.dark}"},"color.border":{"type":"color","value":"{palette.line}"},"color.warning":{"type":"color","value":"{palette.error}"},"color.gain":{"type":"color","value":"{palette.success}"}};

async function loadBestFont(candidates) {
  for (const c of candidates) { try { await figma.loadFontAsync(c); return c; } catch (_) {} }
  const fb = { family: 'Inter', style: 'Regular' }; await figma.loadFontAsync(fb); return fb;
}
function hexToRgb(hex) {
  return { r: parseInt(hex.slice(1,3),16)/255, g: parseInt(hex.slice(3,5),16)/255, b: parseInt(hex.slice(5,7),16)/255 };
}

async function run() {
  const page = figma.currentPage;
  await figma.setCurrentPageAsync(page);
  if (page.children.some(n => n.name === 'screen.roster')) {
    throw new Error('screen.roster already exists on this page.');
  }
  const fontDisplay = await loadBestFont([{ family: 'Lora', style: 'Bold' }, { family: 'Georgia', style: 'Bold' }]);
  const fontSemi = await loadBestFont([{ family: 'Inter', style: 'Semi Bold' }, { family: 'Inter', style: 'Bold' }]);

  const cols = await figma.variables.getLocalVariableCollectionsAsync();
  const existingVars = await figma.variables.getLocalVariablesAsync();
  const varByName = new Map(existingVars.map(v => [v.name, v]));
  const collection = cols[0] || figma.variables.createVariableCollection('Night Ticket · 0.1.0');
  const modeId = collection.modes[0].modeId;

  const vars = {};
  for (const [id, def] of Object.entries(TOKENS)) {
    const slash = id.replace(/\./g, '/');
    let v = varByName.get(slash);
    if (!v) { v = figma.variables.createVariable(slash, collection, 'COLOR'); varByName.set(slash, v); }
    vars[id] = v;
  }
  for (const [id, def] of Object.entries(TOKENS)) {
    const v = vars[id];
    const alias = String(def.value).match(/^\{(.+)\}$/);
    if (alias && vars[alias[1]]) v.setValueForMode(modeId, figma.variables.createVariableAlias(vars[alias[1]]));
    else v.setValueForMode(modeId, hexToRgb(def.value));
  }
  const paint = (id, op = 1) => {
    const p = figma.variables.setBoundVariableForPaint({ type: 'SOLID', color: { r: 0, g: 0, b: 0 }, opacity: op }, 'color', vars[id]);
    return p;
  };

  let maxX = 0;
  for (const c of page.children) maxX = Math.max(maxX, c.x + c.width);
  const baseX = maxX > 0 ? maxX + 160 : 120;

  function addText(p, str, f, sz, col, x, y, op = 1) {
    const t = figma.createText(); p.appendChild(t); t.fontName = f; t.fontSize = sz; t.characters = str; t.fills = [paint(col, op)]; t.x = x; t.y = y; return t;
  }
  function addOverlay(p, name, x, y, w, h, fillOp, strokeCol = 'color.border', strokeOp = 0.35) {
    const r = figma.createRectangle(); p.appendChild(r); r.name = name; r.resize(w, h); r.x = x; r.y = y;
    r.cornerRadius = 4; r.fills = [paint('color.ink', fillOp)]; r.strokes = [paint(strokeCol, strokeOp)]; r.strokeWeight = 1;
    return r;
  }
  function addDiamond(parent, x, y, sz, col) {
    const v = figma.createVector(); parent.appendChild(v); v.name = 'Diamond Icon';
    v.vectorPaths = [{ windingRule: 'NONZERO', data: 'M 4 0 L 10 0 L 14 4.5 L 7 14 L 0 4.5 Z' }];
    v.resize(sz, sz); v.x = x; v.y = y; v.fills = [paint(col)]; v.strokes = []; return v;
  }

  // Unified Atmospheric Canvas
  const screen = figma.createFrame();
  screen.name = 'screen.roster';
  screen.resize(960, 540);
  screen.x = baseX;
  screen.y = 0;
  screen.fills = [paint('color.canvas')];
  page.appendChild(screen);

  // Subtle Ambient Stage Glow (Open Center — No Box!)
  const glow = figma.createEllipse();
  screen.appendChild(glow);
  glow.name = 'Ambient Court Depth Glow';
  glow.resize(260, 220);
  glow.x = 342;
  glow.y = 112;
  glow.fills = [paint('color.text', 0.08)];

  // Shared Top HUD
  const hudLine = figma.createRectangle(); screen.appendChild(hudLine); hudLine.resize(960, 1); hudLine.x = 0; hudLine.y = 46; hudLine.fills = [paint('color.border', 0.3)];
  addText(screen, '08   ACCOUNT LV. 08 · 320 / 500 EXP', fontSemi, 11, 'color.text', 24, 16);
  addText(screen, 'EXP 320      1,240', fontSemi, 11, 'color.text', 590, 16);
  addDiamond(screen, 706, 16, 11, 'color.secondary');
  addText(screen, '8     |     Bag     |     Settings', fontSemi, 11, 'color.text', 722, 16);

  // Elevated Sub-bar 3D Plaques (High-Contrast & Mobile-Legible)
  addOverlay(screen, 'Back Home 3D', 24, 52, 68, 22, 0.85, 'color.border', 0.55);
  addText(screen, '<- Home', fontSemi, 9.5, 'color.text', 33, 57);
  addOverlay(screen, 'PLAYER MANAGEMENT Plaque', 100, 52, 168, 22, 0.78, 'color.border', 0.45);
  addText(screen, 'PLAYER MANAGEMENT', fontSemi, 10, 'color.text', 112, 57);
  addOverlay(screen, 'Shared Stones Capsule', 478, 52, 248, 22, 0.84, 'color.border', 0.45);
  addText(screen, 'Shared Stones: [MB-A x1] [WS-B x1] [WS-C x1]', fontSemi, 8.5, 'color.text', 488, 57);
  addOverlay(screen, 'Stone Bag 3D', 732, 52, 92, 22, 0.85, 'color.border', 0.55);
  addText(screen, 'Stone Bag (3) >', fontSemi, 8.5, 'color.text', 742, 57);
  addOverlay(screen, 'Owned Plaque', 830, 52, 106, 22, 0.88, 'color.border', 0.55);
  addText(screen, '04 / 18 OWNED', fontSemi, 9, 'color.gain', 842, 57);

  // =========================================================================
  // OPTION B UPPER BAND: FLOATING TRANSLUCENT SIDELINE OVERLAYS + OPEN STAGE
  // =========================================================================
  // Left Translucent Bio Overlay + Tier-Colored Circular Upgrade Pool Ring
  addOverlay(screen, 'roster.detail.2 · Bio Translucent Overlay', 24, 82, 276, 258, 0.56);
  addText(screen, 'LV.15 · VS K. TANAKA', fontSemi, 8.5, 'color.secondary', 38, 98, 0.9);
  addText(screen, 'Kuroda Ren #03', fontDisplay, 20, 'color.text', 38, 114);
  addText(screen, '[A]  MB · A-TIER   OWNED   +1', fontSemi, 8.5, 'color.gain', 38, 144);

  // Circular Upgrade Pool Ring beside Name (+140 / 220 or MAX when full)
  const poolRing = figma.createEllipse();
  screen.appendChild(poolRing);
  poolRing.name = 'Upgrade Pool Circular Ring';
  poolRing.resize(48, 48);
  poolRing.x = 238;
  poolRing.y = 98;
  poolRing.fills = [paint('color.ink', 0.65)];
  poolRing.strokes = [paint('color.gain', 0.95)];
  poolRing.strokeWeight = 4;
  addText(screen, '+140', fontDisplay, 12, 'color.gain', 248, 112);
  addText(screen, '/ 220', fontSemi, 7, 'color.secondary', 252, 128);
  addText(screen, 'UPGRADE POOL', fontSemi, 7.5, 'color.gain', 232, 151);

  // 1v1 Duel Profile + Signature Trait + 5-Pip Breakthrough (Fills Lower-Left Zone)
  addText(screen, 'OVR 106   ·   HT 198cm   ·   REACH 346cm      [IRON WALL]', fontSemi, 8, 'color.text', 38, 174, 0.9);
  addOverlay(screen, 'Signature Trait Card', 38, 194, 248, 62, 0.35, 'color.gain', 0.35);
  addText(screen, 'Iron Wall Read', fontSemi, 9.5, 'color.text', 48, 204);
  addText(screen, 'High net defense ceiling with\nrapid floor recovery.', fontSemi, 8, 'color.secondary', 48, 220, 0.88);

  addText(screen, 'SHARED BREAKTHROUGH STONE', fontSemi, 8, 'color.secondary', 38, 286, 0.85);
  addText(screen, '[MB - A] Material · 1 Owned          Tier +1 / 5', fontSemi, 9.5, 'color.gain', 38, 302, 0.95);

  // Open Center Athlete Stage (No enclosing panel!)
  addText(screen, '#03', fontDisplay, 72, 'color.text', 468, 92, 0.05);
  addText(screen, '[ Athlete Full-Body Rig ]', fontSemi, 9, 'color.secondary', 418, 298, 0.55);

  // Right Translucent Stats & Action Overlay (All-Gray Fitted Stat Bars + 3D Buttons)
  addOverlay(screen, 'Stats & Actions Translucent Overlay', 640, 82, 296, 258, 0.56);
  const stats = [
    ['ATK', '94', '-11', 94],
    ['DEF', '122', '+32', 122],
    ['SPD', '88', '-8', 88],
    ['JMP', '120', '+6', 120]
  ];
  stats.forEach(([k, v, d, bar], idx) => {
    const sy = 96 + idx * 41;
    addOverlay(screen, k + ' Row Fit Box', 654, sy, 268, 35, 0.35, 'color.border', 0.18);
    addText(screen, k, fontSemi, 8.5, 'color.secondary', 664, sy + 6);
    addText(screen, v + '  ' + d, fontSemi, 9.5, 'color.text', 874, sy + 6);
    const tr = figma.createRectangle(); screen.appendChild(tr); tr.resize(248, 6); tr.x = 664; tr.y = sy + 22; tr.fills = [paint('color.ink', 0.8)];
    const fl = figma.createRectangle(); screen.appendChild(fl); fl.resize(Math.round(bar * 1.24), 6); fl.x = 664; fl.y = sy + 22;
    fl.fills = [paint('color.secondary', 0.85)];
  });

  // 3D Beveled Buttons
  const eq3d = addOverlay(screen, 'roster.primary.3 · Equip Player (3D)', 654, 272, 126, 52, 0.85, 'color.border', 0.55);
  eq3d.strokeWeight = 1.5;
  addText(screen, 'SET AS STARTER', fontSemi, 7.5, 'color.secondary', 666, 282);
  addText(screen, 'Equip Player', fontDisplay, 14, 'color.text', 666, 296);

  const upg = figma.createRectangle(); screen.appendChild(upg); upg.name = 'roster.other.4 · Upgrade (3D)';
  upg.resize(134, 52); upg.x = 788; upg.y = 272; upg.cornerRadius = 4; upg.fills = [paint('color.focus')];
  upg.strokes = [paint('color.text', 0.45)]; upg.strokeWeight = 1.5;
  addText(screen, 'TRAIN +10 · CAP 200', fontSemi, 7.5, 'color.ink', 800, 282);
  addText(screen, 'Upgrade ->', fontDisplay, 15, 'color.ink', 800, 296);

  // =========================================================================
  // OPTION B LOWER BAND: FULL-WIDTH 1v1 ROSTER DECK + 3D SORT PLAQUE
  // =========================================================================
  addOverlay(screen, 'roster.list.1 · Translucent Roster Deck', 24, 354, 912, 166, 0.48);
  const filters = ['ALL (18)', 'OWNED (4)', 'WS (6)', 'MB (6)', 'SET (6)'];
  filters.forEach((f, idx) => {
    const fx = 38 + idx * 76;
    addOverlay(screen, 'Filter ' + f, fx, 365, 70, 24, idx === 0 ? 0.72 : 0.52, idx === 0 ? 'color.focus' : 'color.border', idx === 0 ? 0.85 : 0.35);
    addText(screen, f, fontSemi, 8.5, idx === 0 ? 'color.text' : 'color.secondary', fx + 10, 372);
  });
  addOverlay(screen, 'Sort 3D Button', 794, 365, 130, 24, 0.82, 'color.border', 0.55);
  addText(screen, 'Sorted: Rarity S -> C', fontSemi, 8.5, 'color.text', 806, 372);

  const cards = [
    ['S', 'Ryuji Sato #01', 'Locked · WS', false, false],
    ['S', 'H. Ren #02', 'Locked · S', false, false],
    ['A', 'Hoshino Kai #11', 'Locked · S', false, false],
    ['A', 'Kuroda Ren #03', 'Owned · Lv.15 · +1', true, true],
    ['A', 'Takeda Shun #08', 'Owned · Lv.9', true, false],
    ['B', 'K. Tanaka #07', 'Equipped · Lv.17', true, false],
    ['B', 'Saito Haru #09', 'Locked · WS', false, false]
  ];
  cards.forEach(([r, nm, st, own, sel], idx) => {
    const cx = 38 + idx * 127;
    addOverlay(screen, nm, cx, 398, 118, 110, sel ? 0.78 : (own ? 0.56 : 0.34), sel ? 'color.focus' : 'color.border', sel ? 0.88 : 0.22);
    addText(screen, r, fontDisplay, 12, r === 'S' ? 'color.focus' : (r === 'A' ? 'color.gain' : 'color.secondary'), cx + 8, 405);
    addText(screen, nm, fontSemi, 9, own ? 'color.text' : 'color.secondary', cx + 8, 476, own ? 1 : 0.75);
    addText(screen, st, fontSemi, 8, st.startsWith('Equipped') ? 'color.focus' : (own ? 'color.gain' : 'color.secondary'), cx + 8, 491, own ? 0.95 : 0.7);
  });

  figma.viewport.scrollAndZoomIntoView([screen]);
  figma.closePlugin('screen.roster (Option B Atmospheric Translucent) created.');
}
run().catch(e => figma.closePlugin('Error: ' + (e && e.message ? e.message : String(e))));
