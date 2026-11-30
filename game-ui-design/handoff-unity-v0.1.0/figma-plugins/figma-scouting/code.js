// Night Ticket Scouting Builder v0.1.0 — Non-destructive local Figma Design plugin
const TOKENS = {"palette.coal":{"type":"color","value":"#191A19","unit":"none","description":"palette coal"},"palette.panel":{"type":"color","value":"#30312E","unit":"none","description":"palette panel"},"palette.raised":{"type":"color","value":"#41423C","unit":"none","description":"palette raised"},"palette.paper":{"type":"color","value":"#F2EBDD","unit":"none","description":"palette paper"},"palette.muted":{"type":"color","value":"#C6C4B7","unit":"none","description":"palette muted"},"palette.amber":{"type":"color","value":"#FFC04B","unit":"none","description":"palette amber"},"palette.dark":{"type":"color","value":"#20211E","unit":"none","description":"palette dark"},"palette.line":{"type":"color","value":"#74766B","unit":"none","description":"palette line"},"palette.error":{"type":"color","value":"#FFAC9D","unit":"none","description":"palette error"},"palette.success":{"type":"color","value":"#A0D9B2","unit":"none","description":"palette success"},"color.canvas":{"type":"color","value":"{palette.coal}","unit":"none","description":"color canvas"},"color.surface":{"type":"color","value":"{palette.panel}","unit":"none","description":"color surface"},"color.pressed":{"type":"color","value":"{palette.raised}","unit":"none","description":"color pressed"},"color.ticket":{"type":"color","value":"{palette.paper}","unit":"none","description":"color ticket"},"color.text":{"type":"color","value":"{palette.paper}","unit":"none","description":"color text"},"color.secondary":{"type":"color","value":"{palette.muted}","unit":"none","description":"color secondary"},"color.focus":{"type":"color","value":"{palette.amber}","unit":"none","description":"color focus"},"color.ink":{"type":"color","value":"{palette.dark}","unit":"none","description":"color ink"},"color.border":{"type":"color","value":"{palette.line}","unit":"none","description":"color border"},"color.warning":{"type":"color","value":"{palette.error}","unit":"none","description":"color warning"},"color.gain":{"type":"color","value":"{palette.success}","unit":"none","description":"color gain"},"space.xs":{"type":"dimension","value":4,"unit":"px","description":"space xs"},"space.sm":{"type":"dimension","value":8,"unit":"px","description":"space sm"},"space.md":{"type":"dimension","value":16,"unit":"px","description":"space md"},"space.lg":{"type":"dimension","value":24,"unit":"px","description":"space lg"},"space.xl":{"type":"dimension","value":32,"unit":"px","description":"space xl"},"size.touch":{"type":"dimension","value":44,"unit":"px","description":"size touch"},"size.row":{"type":"dimension","value":52,"unit":"px","description":"size row"},"radius.ticket":{"type":"dimension","value":6,"unit":"px","description":"radius ticket"},"radius.row":{"type":"dimension","value":2,"unit":"px","description":"radius row"},"stroke.normal":{"type":"dimension","value":1,"unit":"px","description":"stroke normal"},"stroke.focus":{"type":"dimension","value":3,"unit":"px","description":"stroke focus"},"text.caption":{"type":"dimension","value":14,"unit":"px","description":"text caption"},"text.body":{"type":"dimension","value":18,"unit":"px","description":"text body"},"text.heading":{"type":"dimension","value":32,"unit":"px","description":"text heading"},"text.display":{"type":"dimension","value":48,"unit":"px","description":"text display"},"tracking.label":{"type":"dimension","value":0.5,"unit":"px","description":"tracking label"},"shadow.offset":{"type":"dimension","value":3,"unit":"px","description":"shadow offset"},"line.body":{"type":"number","value":1.4,"unit":"none","description":"line body"},"line.heading":{"type":"number","value":1.1,"unit":"none","description":"line heading"},"opacity.disabled":{"type":"number","value":0.72,"unit":"none","description":"opacity disabled"},"layer.base":{"type":"number","value":0,"unit":"none","description":"layer base"},"layer.hud":{"type":"number","value":10,"unit":"none","description":"layer hud"},"layer.modal":{"type":"number","value":30,"unit":"none","description":"layer modal"},"font.display":{"type":"fontFamily","value":"Georgia, serif","unit":"none","description":"font display"},"font.body":{"type":"fontFamily","value":"\"Segoe UI\", sans-serif","unit":"none","description":"font body"},"font.weight":{"type":"fontWeight","value":600,"unit":"none","description":"font weight"},"motion.press":{"type":"duration","value":100,"unit":"ms","description":"motion press"},"motion.reduced":{"type":"duration","value":0,"unit":"ms","description":"motion reduced"},"motion.ease":{"type":"easing","value":"ease-out","unit":"none","description":"motion ease"}};
const SATO_B64 = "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";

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
  if (page.children.some(n => n.name === 'screen.scouting')) {
    throw new Error('screen.scouting already exists on this page.');
  }
  const fontDisplay = await loadBestFont([{ family: 'Lora', style: 'Bold' }, { family: 'Georgia', style: 'Bold' }]);
  const fontBody = await loadBestFont([{ family: 'Inter', style: 'Regular' }]);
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
    const kind = def.type === 'color' ? 'COLOR' : typeof def.value === 'number' ? 'FLOAT' : 'STRING';
    if (!v) { v = figma.variables.createVariable(slash, collection, kind); varByName.set(slash, v); }
    vars[id] = v;
  }
  for (const [id, def] of Object.entries(TOKENS)) {
    const v = vars[id];
    const kind = def.type === 'color' ? 'COLOR' : typeof def.value === 'number' ? 'FLOAT' : 'STRING';
    const alias = String(def.value).match(/^\{(.+)\}$/);
    if (alias && vars[alias[1]]) v.setValueForMode(modeId, figma.variables.createVariableAlias(vars[alias[1]]));
    else if (kind === 'COLOR' && String(def.value).startsWith('#')) v.setValueForMode(modeId, hexToRgb(def.value));
    else v.setValueForMode(modeId, def.value);
  }
  const paint = id => figma.variables.setBoundVariableForPaint({ type: 'SOLID', color: { r: 0, g: 0, b: 0 } }, 'color', vars[id]);

  let maxX = 0;
  for (const c of page.children) maxX = Math.max(maxX, c.x + c.width);
  const baseX = maxX > 0 ? maxX + 160 : 120;

  function addText(p, str, f, sz, col, x, y) {
    const t = figma.createText(); p.appendChild(t); t.fontName = f; t.fontSize = sz; t.characters = str; t.fills = [paint(col)]; t.x = x; t.y = y; return t;
  }
  function addRect(p, name, x, y, w, h, col, ell = false) {
    const r = ell ? figma.createEllipse() : figma.createRectangle(); p.appendChild(r); r.name = name; r.resize(w, h); r.x = x; r.y = y; if (col) r.fills = [paint(col)]; return r;
  }

  const screen = figma.createFrame();
  screen.name = 'screen.scouting';
  screen.resize(960, 540);
  screen.x = baseX;
  screen.y = 0;
  screen.fills = [paint('color.canvas')];
  page.appendChild(screen);

  function addDiamond(parent, x, y, sz, col) {
    const v = figma.createVector();
    parent.appendChild(v);
    v.name = 'Diamond Icon';
    v.vectorPaths = [{ windingRule: 'NONZERO', data: 'M 4 0 L 10 0 L 14 4.5 L 7 14 L 0 4.5 Z' }];
    v.resize(sz, sz);
    v.x = x;
    v.y = y;
    v.fills = [paint(col)];
    v.strokes = [];
    return v;
  }

  // Shared Top HUD
  addRect(screen, 'HUD line', 0, 46, 960, 1, 'color.border').opacity = 0.45;
  addText(screen, '08   ACCOUNT LV. 08 · 320 / 500 EXP', fontSemi, 11, 'color.text', 24, 16);
  addText(screen, 'EXP 320      1,240', fontSemi, 11, 'color.text', 590, 16);
  addDiamond(screen, 706, 16, 11, 'color.secondary');
  addText(screen, '8     |     Bag     |     Settings', fontSemi, 11, 'color.text', 722, 16);

  // Sub-bar
  addText(screen, '<- Home   /   PLAYER SCOUTING & GACHA', fontSemi, 10, 'color.secondary', 24, 58);
  addText(screen, '18 ATHLETES IN POOL · ROSTER 04 / 18 OWNED', fontSemi, 10, 'color.focus', 670, 58);

  // =========================================================================
  // COLUMN 1 (LEFT): ENRICHED SCOUTING INTELLIGENCE CONSOLE (24, 80, 272 x 440)
  // =========================================================================
  const leftCol = addRect(screen, 'scouting.list.2 · Intelligence Console', 24, 80, 272, 440, 'color.surface');
  leftCol.strokes = [paint('color.border')]; leftCol.strokeWeight = 1;

  // 1. S-Rank Pity Guarantee Box
  const pityBox = addRect(screen, 'S-Rank Pity Box', 36, 92, 248, 54, 'color.canvas');
  addRect(screen, 'Pity Accent', 36, 92, 3, 54, 'color.focus');
  addText(screen, 'S-RANK PITY GUARANTEE', fontSemi, 8, 'color.focus', 48, 100);
  addText(screen, '26 pulls until guaranteed S-Rank', fontSemi, 10, 'color.text', 48, 113);
  addText(screen, '24 / 50', fontDisplay, 14, 'color.focus', 228, 104);
  addRect(screen, 'Pity Track', 48, 133, 224, 5, 'color.pressed');
  addRect(screen, 'Pity Fill', 48, 133, 108, 5, 'color.focus');

  // 2. 3-Tab Switcher (Odds & Tiers | Pool (18) | History)
  const tab1 = addRect(screen, 'Tab Odds', 36, 156, 80, 24, 'color.pressed');
  tab1.strokes = [paint('color.focus')]; tab1.strokeWeight = 1;
  addText(screen, 'Odds & Tiers', fontSemi, 9, 'color.focus', 47, 163);
  addRect(screen, 'Tab Pool', 120, 156, 80, 24, 'color.canvas');
  addText(screen, 'Pool (18)', fontSemi, 9, 'color.secondary', 140, 163);
  addRect(screen, 'Tab History', 204, 156, 80, 24, 'color.canvas');
  addText(screen, 'History (4)', fontSemi, 9, 'color.secondary', 219, 163);

  // 3. 4-Tier Rarity & Growth Pool Ledger
  const tiers = [
    { r: 'S', title: 'World-Class Ace', sub: 'Pool +300 Pts · Cap 200', pct: '2.0%', col: 'color.focus', y: 190 },
    { r: 'A', title: 'Varsity Starter', sub: 'Pool +220 Pts · Cap 200', pct: '13.0%', col: 'color.gain', y: 238 },
    { r: 'B', title: 'Club Regular', sub: 'Pool +160 Pts · Cap 200', pct: '35.0%', col: 'color.text', y: 286 },
    { r: 'C', title: 'Rookie Prospect', sub: 'Pool +100 Pts · Shared Stone', pct: '50.0%', col: 'color.secondary', y: 334 }
  ];
  for (const t of tiers) {
    addRect(screen, 'Tier ' + t.r, 36, t.y, 248, 42, 'color.canvas');
    addRect(screen, 'Tier Bar ' + t.r, 36, t.y, 3, 42, t.col);
    addText(screen, t.r, fontDisplay, 14, t.col, 48, t.y + 12);
    addText(screen, t.title, fontSemi, 10, 'color.text', 72, t.y + 8);
    addText(screen, t.sub, fontBody, 8, 'color.secondary', 72, t.y + 23);
    addText(screen, t.pct, fontSemi, 11, t.col, 240, t.y + 14);
  }

  // 4. Bottom-Left Featured Showcase Selector (4 mini cards)
  addText(screen, 'FEATURED SHOWCASE', fontSemi, 8, 'color.focus', 36, 392);
  addText(screen, '0px fixed frame', fontBody, 8, 'color.secondary', 218, 392);
  const feats = [
    { tag: 'S · WS', name: 'Ryuji', active: true },
    { tag: 'S · SET', name: 'H. Ren', active: false },
    { tag: 'A · SET', name: 'Hoshino', active: false },
    { tag: 'A · MB', name: 'Kuroda', active: false }
  ];
  feats.forEach((f, idx) => {
    const fx = 36 + idx * 63;
    const card = addRect(screen, 'Featured ' + f.name, fx, 408, 59, 44, f.active ? 'color.pressed' : 'color.canvas');
    card.strokes = [paint(f.active ? 'color.focus' : 'color.border')];
    card.strokeWeight = f.active ? 1.5 : 1;
    addText(screen, f.tag, fontSemi, 8, 'color.focus', fx + 12, 416);
    addText(screen, f.name, fontSemi, 9, 'color.text', fx + 10, 431);
  });
  addText(screen, 'Switch Odds / Pool (18) / History above to inspect all athletes.', fontBody, 8, 'color.secondary', 36, 466);

  // =========================================================================
  // COLUMN 2 (CENTER): FLOODLIGHT STAGE PEDESTAL (310, 80, 356 x 440)
  // =========================================================================
  const stage = addRect(screen, 'scouting.hero.1 · Center Spotlight Stage', 310, 80, 356, 440, 'color.surface');
  addRect(screen, 'Stage Top Gold Bar', 310, 80, 356, 3, 'color.focus');
  addText(screen, 'S-RANK FEATURED · 1.0%', fontSemi, 9, 'color.focus', 326, 96);
  addText(screen, 'POOL +300 PTS · CAP 200', fontSemi, 9, 'color.secondary', 526, 96);

  addRect(screen, 'Spotlight Halo', 414, 134, 148, 148, 'color.focus', true).opacity = 0.56;
  const satoHash = figma.createImage(figma.base64Decode(SATO_B64)).hash;
  const hero = addRect(screen, 'Ryuji Sato Sprite', 422, 136, 132, 224, null);
  hero.fills = [{ type: 'IMAGE', scaleMode: 'FIT', imageHash: satoHash }];

  // Pedestal Base
  addRect(screen, 'Pedestal Card', 324, 376, 328, 130, 'color.canvas');
  const rBox = addRect(screen, 'Rarity Badge S', 338, 390, 32, 32, 'color.pressed');
  rBox.strokes = [paint('color.focus')]; rBox.strokeWeight = 1.5;
  addText(screen, 'S', fontDisplay, 18, 'color.focus', 348, 395);
  addText(screen, 'Ryuji Sato #01', fontDisplay, 22, 'color.text', 380, 388);
  addText(screen, 'WING SPIKER (WS) · [WS - S]', fontSemi, 9, 'color.secondary', 380, 414);
  addText(screen, 'NEW TARGET', fontSemi, 8, 'color.focus', 576, 398);

  const statLabels = [['ATK', '118'], ['DEF', '96'], ['SPD', '104'], ['JMP', '122']];
  statLabels.forEach(([k, val], idx) => {
    const sx = 338 + idx * 76;
    addRect(screen, 'Stat ' + k, sx, 438, 70, 52, 'color.surface');
    addText(screen, k, fontSemi, 8, 'color.secondary', sx + 24, 448);
    addText(screen, val, fontSemi, 13, 'color.text', sx + 22, 464);
  });

  // =========================================================================
  // COLUMN 3 (RIGHT): MILESTONE, STONE BAG & DIAMOND CTAs (680, 80, 256 x 440)
  // =========================================================================
  const rightCol = addRect(screen, 'Right Dispatch Console', 680, 80, 256, 440, 'color.surface');
  rightCol.strokes = [paint('color.border')]; rightCol.strokeWeight = 1;

  // 1. Milestone Card
  addRect(screen, 'Milestone Card', 692, 92, 232, 74, 'color.canvas');
  addRect(screen, 'Milestone Mint Bar', 692, 92, 3, 74, 'color.gain');
  addText(screen, 'SCOUTING MILESTONE REWARD', fontSemi, 8, 'color.gain', 704, 100);
  addText(screen, 'Bonus [WS - A] Stone', fontSemi, 11, 'color.text', 704, 114);
  addText(screen, '24 / 30', fontDisplay, 13, 'color.gain', 870, 106);
  addRect(screen, 'Milestone Track', 704, 142, 152, 6, 'color.pressed');
  addRect(screen, 'Milestone Fill', 704, 142, 122, 6, 'color.gain');
  addText(screen, '6 Left', fontSemi, 9, 'color.secondary', 872, 139);

  // 2. Duplicate Conversion & Stone Bag Shortcut
  addRect(screen, 'Stone Rule Card', 692, 178, 232, 122, 'color.canvas');
  addText(screen, 'DUPLICATE CONVERSION RULE', fontSemi, 8, 'color.secondary', 704, 190);
  addText(screen, 'Shared [Pos - Rarity] Stones', fontSemi, 11, 'color.text', 704, 204);
  addText(screen, 'Duplicates grant Breakthrough Stones\n(up to +5). Overflow grants +150 Gold.', fontBody, 9, 'color.secondary', 704, 226);
  addText(screen, 'Owned Stones: 3', fontSemi, 9, 'color.gain', 704, 274);
  addText(screen, 'Stone Bag >', fontSemi, 9, 'color.focus', 852, 274);

  // 3. Cost Bar & Unwrapped Dual Diamond CTAs
  addRect(screen, 'Cost Status Bar', 692, 314, 232, 26, 'color.canvas');
  addText(screen, '1x: 1     |     10x: 10     |     Wallet: 8', fontSemi, 9, 'color.secondary', 716, 321);

  const btn1 = addRect(screen, 'scouting.primary.3 · Scout x1', 692, 350, 232, 72, 'color.canvas');
  btn1.strokes = [paint('color.border')]; btn1.strokeWeight = 1.5;
  addText(screen, 'SINGLE CONTRACT', fontSemi, 8, 'color.secondary', 708, 366);
  addText(screen, 'Scout x1', fontDisplay, 22, 'color.text', 708, 382);
  addText(screen, '1', fontDisplay, 16, 'color.text', 874, 378);
  addDiamond(screen, 892, 380, 12, 'color.secondary');

  addRect(screen, 'scouting.other.4 · Scout x10', 692, 434, 232, 72, 'color.focus');
  addText(screen, 'A-RANK+ GUARANTEED · +10 PITY', fontSemi, 8, 'color.ink', 708, 450);
  addText(screen, 'Scout x10', fontDisplay, 22, 'color.ink', 708, 466);
  addText(screen, '10', fontDisplay, 16, 'color.ink', 866, 462);
  addDiamond(screen, 892, 464, 12, 'color.ink');

  figma.viewport.scrollAndZoomIntoView([screen]);
  figma.closePlugin('screen.scouting (Option B Enriched) created.');
}
run().catch(e => figma.closePlugin('Error: ' + (e && e.message ? e.message : String(e))));
