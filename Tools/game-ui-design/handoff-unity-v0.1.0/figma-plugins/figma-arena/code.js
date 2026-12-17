// Night Ticket Arena Builder v0.1.0 (Style B: Broadcast Fight-Card + Vector Diamond Icons + Duel Seal CTA)
const TOKENS = {"palette.coal":{"type":"color","value":"#191A19","unit":"none","description":"palette coal"},"palette.panel":{"type":"color","value":"#30312E","unit":"none","description":"palette panel"},"palette.raised":{"type":"color","value":"#41423C","unit":"none","description":"palette raised"},"palette.paper":{"type":"color","value":"#F2EBDD","unit":"none","description":"palette paper"},"palette.muted":{"type":"color","value":"#C6C4B7","unit":"none","description":"palette muted"},"palette.amber":{"type":"color","value":"#FFC04B","unit":"none","description":"palette amber"},"palette.dark":{"type":"color","value":"#20211E","unit":"none","description":"palette dark"},"palette.line":{"type":"color","value":"#74766B","unit":"none","description":"palette line"},"palette.error":{"type":"color","value":"#FFAC9D","unit":"none","description":"palette error"},"palette.success":{"type":"color","value":"#A0D9B2","unit":"none","description":"palette success"},"color.canvas":{"type":"color","value":"{palette.coal}","unit":"none","description":"color canvas"},"color.surface":{"type":"color","value":"{palette.panel}","unit":"none","description":"color surface"},"color.pressed":{"type":"color","value":"{palette.raised}","unit":"none","description":"color pressed"},"color.ticket":{"type":"color","value":"{palette.paper}","unit":"none","description":"color ticket"},"color.text":{"type":"color","value":"{palette.paper}","unit":"none","description":"color text"},"color.secondary":{"type":"color","value":"{palette.muted}","unit":"none","description":"color secondary"},"color.focus":{"type":"color","value":"{palette.amber}","unit":"none","description":"color focus"},"color.ink":{"type":"color","value":"{palette.dark}","unit":"none","description":"color ink"},"color.border":{"type":"color","value":"{palette.line}","unit":"none","description":"color border"},"color.warning":{"type":"color","value":"{palette.error}","unit":"none","description":"color warning"},"color.gain":{"type":"color","value":"{palette.success}","unit":"none","description":"color gain"},"space.xs":{"type":"dimension","value":4,"unit":"px","description":"space xs"},"space.sm":{"type":"dimension","value":8,"unit":"px","description":"space sm"},"space.md":{"type":"dimension","value":16,"unit":"px","description":"space md"},"space.lg":{"type":"dimension","value":24,"unit":"px","description":"space lg"},"space.xl":{"type":"dimension","value":32,"unit":"px","description":"space xl"},"size.touch":{"type":"dimension","value":44,"unit":"px","description":"size touch"},"size.row":{"type":"dimension","value":52,"unit":"px","description":"size row"},"radius.ticket":{"type":"dimension","value":6,"unit":"px","description":"radius ticket"},"radius.row":{"type":"dimension","value":2,"unit":"px","description":"radius row"},"stroke.normal":{"type":"dimension","value":1,"unit":"px","description":"stroke normal"},"stroke.focus":{"type":"dimension","value":3,"unit":"px","description":"stroke focus"},"text.caption":{"type":"dimension","value":14,"unit":"px","description":"text caption"},"text.body":{"type":"dimension","value":18,"unit":"px","description":"text body"},"text.heading":{"type":"dimension","value":32,"unit":"px","description":"text heading"},"text.display":{"type":"dimension","value":48,"unit":"px","description":"text display"},"tracking.label":{"type":"dimension","value":0.5,"unit":"px","description":"tracking label"},"shadow.offset":{"type":"dimension","value":3,"unit":"px","description":"shadow offset"},"line.body":{"type":"number","value":1.4,"unit":"none","description":"line body"},"line.heading":{"type":"number","value":1.1,"unit":"none","description":"line heading"},"opacity.disabled":{"type":"number","value":0.72,"unit":"none","description":"opacity disabled"},"layer.base":{"type":"number","value":0,"unit":"none","description":"layer base"},"layer.hud":{"type":"number","value":10,"unit":"none","description":"layer hud"},"layer.modal":{"type":"number","value":30,"unit":"none","description":"layer modal"},"font.display":{"type":"fontFamily","value":"Georgia, serif","unit":"none","description":"font display"},"font.body":{"type":"fontFamily","value":"\"Segoe UI\", sans-serif","unit":"none","description":"font body"},"font.weight":{"type":"fontWeight","value":600,"unit":"none","description":"font weight"},"motion.press":{"type":"duration","value":100,"unit":"ms","description":"motion press"},"motion.reduced":{"type":"duration","value":0,"unit":"ms","description":"motion reduced"},"motion.ease":{"type":"easing","value":"ease-out","unit":"none","description":"motion ease"}};
const SERVE_B64 = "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";
const JUMP_B64 = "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";

const DIAMOND_SVG = (hex, size = 14) =>
  '<svg width="' + size + '" height="' + size + '" viewBox="0 0 24 24" fill="none" xmlns="http://www.w3.org/2000/svg">' +
  '<path d="M7 4h10l4 6-9 10L3 10l4-6Z" fill="' + hex + '" stroke="' + hex + '" stroke-width="1.2" stroke-linejoin="round"/>' +
  '</svg>';

async function loadBestFont(candidates) {
  for (const c of candidates) {
    try { await figma.loadFontAsync(c); return c; } catch (_) {}
  }
  const fallback = { family: 'Inter', style: 'Regular' };
  await figma.loadFontAsync(fallback);
  return fallback;
}

function hexToRgb(hex) {
  return {
    r: parseInt(hex.slice(1, 3), 16) / 255,
    g: parseInt(hex.slice(3, 5), 16) / 255,
    b: parseInt(hex.slice(5, 7), 16) / 255
  };
}

function scopesForToken(id, kind) {
  if (id.startsWith('palette.')) return [];
  if (kind === 'COLOR') {
    if (id.includes('text') || id.includes('ink') || id.includes('secondary')) return ['TEXT_FILL'];
    if (id.includes('border') || id.includes('focus')) return ['STROKE_COLOR', 'FRAME_FILL', 'SHAPE_FILL', 'TEXT_FILL'];
    return ['FRAME_FILL', 'SHAPE_FILL', 'TEXT_FILL', 'STROKE_COLOR'];
  }
  if (id.startsWith('space.')) return ['GAP'];
  if (id.startsWith('radius.')) return ['CORNER_RADIUS'];
  if (id.startsWith('stroke.')) return ['STROKE_FLOAT'];
  if (id.startsWith('text.')) return ['FONT_SIZE'];
  return ['ALL_SCOPES'];
}

async function run() {
  const page = figma.currentPage;
  await figma.setCurrentPageAsync(page);

  if (page.children.some(n => n.name === 'screen.arena')) {
    throw new Error('screen.arena already exists on this page. Inspect or rename it before re-running.');
  }

  const fontDisplay = await loadBestFont([{ family: 'Lora', style: 'Bold' }, { family: 'Georgia', style: 'Bold' }]);
  const fontBody = await loadBestFont([{ family: 'Inter', style: 'Regular' }]);
  const fontSemi = await loadBestFont([{ family: 'Inter', style: 'Semi Bold' }, { family: 'Inter', style: 'Bold' }]);

  const existingCols = await figma.variables.getLocalVariableCollectionsAsync();
  const existingVars = await figma.variables.getLocalVariablesAsync();
  const varByName = new Map(existingVars.map(v => [v.name, v]));

  let collection = existingCols[0] || figma.variables.createVariableCollection('Night Ticket · 0.1.0');
  const modeId = collection.modes[0].modeId;

  const vars = {};
  for (const [id, def] of Object.entries(TOKENS)) {
    const slashName = id.replace(/\./g, '/');
    let v = varByName.get(slashName);
    const kind = def.type === 'color' ? 'COLOR' : typeof def.value === 'number' ? 'FLOAT' : 'STRING';
    if (!v) {
      v = figma.variables.createVariable(slashName, collection, kind);
      v.scopes = scopesForToken(id, kind);
      varByName.set(slashName, v);
    }
    vars[id] = v;
  }
  for (const [id, def] of Object.entries(TOKENS)) {
    const v = vars[id];
    const kind = def.type === 'color' ? 'COLOR' : typeof def.value === 'number' ? 'FLOAT' : 'STRING';
    const aliasMatch = String(def.value).match(/^\{(.+)\}$/);
    if (aliasMatch && vars[aliasMatch[1]]) {
      v.setValueForMode(modeId, figma.variables.createVariableAlias(vars[aliasMatch[1]]));
    } else if (kind === 'COLOR' && String(def.value).startsWith('#')) {
      v.setValueForMode(modeId, hexToRgb(def.value));
    } else {
      v.setValueForMode(modeId, def.value);
    }
  }

  const paint = tokenId => figma.variables.setBoundVariableForPaint({ type: 'SOLID', color: { r: 0, g: 0, b: 0 } }, 'color', vars[tokenId]);

  let maxX = 0;
  for (const child of page.children) maxX = Math.max(maxX, child.x + child.width);
  const baseX = maxX > 0 ? maxX + 160 : 120;

  function addText(parent, chars, font, size, colorToken, x, y) {
    const t = figma.createText();
    parent.appendChild(t);
    t.fontName = font;
    t.fontSize = size;
    t.characters = chars;
    t.fills = [paint(colorToken)];
    if (typeof x === 'number') t.x = x;
    if (typeof y === 'number') t.y = y;
    return t;
  }

  function addRect(parent, name, x, y, w, h, colorToken, ellipse = false) {
    const r = ellipse ? figma.createEllipse() : figma.createRectangle();
    parent.appendChild(r);
    r.name = name;
    r.resize(w, h);
    r.x = x;
    r.y = y;
    if (colorToken) r.fills = [paint(colorToken)];
    return r;
  }

  function addDiamond(parent, x, y, size, hex) {
    const d = figma.createNodeFromSvg(DIAMOND_SVG(hex, size));
    d.name = 'icon/diamond';
    d.x = x;
    d.y = y;
    parent.appendChild(d);
    return d;
  }

  // 1. Component Set: ui.input.stepper (Wager Tier Placards with Vector Diamond Icons)
  const tierVariants = [];
  for (const state of ['Normal', 'Focused', 'Pressed', 'Disabled', 'Selected']) {
    const c = figma.createComponent();
    c.name = 'State=' + state;
    c.resize(96, 68);
    c.fills = [paint(state === 'Pressed' ? 'color.pressed' : 'color.surface')];
    c.strokes = [paint(state === 'Selected' || state === 'Focused' ? 'color.focus' : 'color.border')];
    c.strokeWeight = state === 'Selected' || state === 'Focused' ? 2 : 1;
    if (state === 'Disabled') c.opacity = 0.72;

    const tLbl = addText(c, 'TIER II', fontSemi, 8, 'color.secondary', 32, 8);
    const vLbl = addText(c, '5', fontDisplay, 20, state === 'Selected' ? 'color.focus' : 'color.text', 31, 21);
    addDiamond(c, 48, 25, 14, state === 'Selected' ? '#FFC04B' : '#C6D8D3');
    const wLbl = addText(c, 'Win 10', fontSemi, 9, state === 'Disabled' ? 'color.warning' : 'color.gain', 24, 49);
    addDiamond(c, 59, 50, 10, state === 'Disabled' ? '#FFAC9D' : '#A0D9B2');

    const pT = c.addComponentProperty('Tier', 'TEXT', tLbl.characters);
    const pV = c.addComponentProperty('Stake', 'TEXT', vLbl.characters);
    const pW = c.addComponentProperty('WinText', 'TEXT', wLbl.characters);
    tLbl.componentPropertyReferences = { characters: pT };
    vLbl.componentPropertyReferences = { characters: pV };
    wLbl.componentPropertyReferences = { characters: pW };
    tierVariants.push(c);
  }
  const tierSet = figma.combineAsVariants(tierVariants, page);
  tierSet.name = 'ui.input.stepper';
  tierSet.description = 'PvP Arena diamond wager tier placard with vector Diamond currency icons.';
  tierSet.x = baseX + 1020;
  tierSet.y = 0;
  tierVariants.forEach((v, i) => { v.x = 20 + i * 112; v.y = 20; });
  tierSet.resize(580, 108);

  // 2. Component Set: ui.action.arena (Distinct Floodlight Wager-Lock Duel Seal CTA)
  const duelVariants = [];
  for (const state of ['Normal', 'Focused', 'Pressed', 'Disabled', 'Selected']) {
    const c = figma.createComponent();
    c.name = 'State=' + state;
    c.resize(296, 68);
    const isDisabled = state === 'Disabled';
    c.fills = [paint(isDisabled ? 'color.surface' : 'color.focus')];
    if (state === 'Focused' || state === 'Selected') {
      c.strokes = [paint('color.ticket')];
      c.strokeWeight = 3;
    }
    if (isDisabled) c.opacity = 0.8;

    // Left broadcast stripe accent
    addRect(c, 'Broadcast stripe band', 0, 0, 10, 68, 'color.ink').opacity = isDisabled ? 0.35 : 0.22;
    const eye = addText(c, isDisabled ? 'STAKE EXCEEDS WALLET' : 'LOCK WAGER · FIRST TO 11', fontSemi, 8, isDisabled ? 'color.warning' : 'color.ink', 20, 13);
    const lbl = addText(c, isDisabled ? 'Insufficient Diamonds' : 'Enter Arena', fontDisplay, isDisabled ? 16 : 22, isDisabled ? 'color.secondary' : 'color.ink', 20, 28);

    // Inset Dark Obsidian Pot Crest (No tear notches, no paper barcode)
    addRect(c, 'Pot seal bg', 202, 5, 89, 58, 'color.canvas');
    addText(c, isDisabled ? 'SHORT' : 'POT', fontSemi, 7, 'color.secondary', 236, 11);
    const potNum = addText(c, '10', fontDisplay, 17, isDisabled ? 'color.warning' : 'color.focus', 226, 22);
    addDiamond(c, 250, 25, 13, isDisabled ? '#FFAC9D' : '#FFC04B');
    addText(c, isDisabled ? 'LOCKED' : 'DUEL »', fontSemi, 8, isDisabled ? 'color.warning' : 'color.gain', 229, 46);

    const pE = c.addComponentProperty('Eyebrow', 'TEXT', eye.characters);
    const pL = c.addComponentProperty('Label', 'TEXT', lbl.characters);
    const pP = c.addComponentProperty('PotValue', 'TEXT', potNum.characters);
    eye.componentPropertyReferences = { characters: pE };
    lbl.componentPropertyReferences = { characters: pL };
    potNum.componentPropertyReferences = { characters: pP };
    duelVariants.push(c);
  }
  const duelSet = figma.combineAsVariants(duelVariants, page);
  duelSet.name = 'ui.action.arena';
  duelSet.description = 'PvP Arena Floodlight Wager-Lock Duel Seal CTA (distinct from Hub/PvE paper ticket).';
  duelSet.x = baseX + 1020;
  duelSet.y = 136;
  duelVariants.forEach((v, i) => { v.x = 20 + i * 314; v.y = 20; });
  duelSet.resize(1590, 108);

  // 3. Screen Frame: screen.arena (960 x 540 — Style B Broadcast Fight-Card)
  const screen = figma.createFrame();
  screen.name = 'screen.arena';
  screen.resize(960, 540);
  screen.x = baseX;
  screen.y = 0;
  screen.fills = [paint('color.canvas')];
  page.appendChild(screen);

  // Shared Top HUD with Outlined EXP Icon + Coin + Vector Diamond Unit
  addRect(screen, 'Top HUD divider', 0, 50, 960, 1, 'color.border').opacity = 0.45;
  const lvlRing = addRect(screen, 'Level ring', 28, 9, 32, 32, null, true);
  lvlRing.fills = [];
  lvlRing.strokes = [paint('color.focus')];
  lvlRing.strokeWeight = 1.5;
  addText(screen, '08', fontSemi, 12, 'color.text', 36, 17);
  addText(screen, 'ACCOUNT LV. 08', fontSemi, 11, 'color.text', 70, 11);
  addText(screen, '320 / 500 EXP', fontBody, 9, 'color.secondary', 70, 26);
  addRect(screen, 'EXP track', 176, 16, 74, 4, 'color.surface');
  addRect(screen, 'EXP fill', 176, 16, 48, 4, 'color.focus');

  const expIcon = figma.createNodeFromSvg('<svg width="16" height="16" viewBox="0 0 24 24" fill="none" xmlns="http://www.w3.org/2000/svg"><path d="M12 3L19.5 7.5V16.5L12 21L4.5 16.5V7.5L12 3Z" stroke="#A0D9B2" stroke-width="1.8" stroke-linejoin="round"/><path d="M8.5 13.5L12 9.5L15.5 13.5M12 9.5V16.5" stroke="#A0D9B2" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round"/></svg>');
  expIcon.name = 'icon/exp';
  expIcon.x = 532;
  expIcon.y = 17;
  screen.appendChild(expIcon);
  addText(screen, 'EXP 320', fontSemi, 12, 'color.text', 554, 17);
  addText(screen, '◉ 1,240', fontSemi, 12, 'color.text', 626, 17);
  addDiamond(screen, 698, 17, 15, '#C6D8D3');
  addText(screen, '8      |      Bag      |      Settings', fontSemi, 12, 'color.text', 718, 17);

  // Sub-bar
  addText(screen, '← Home', fontSemi, 11, 'color.text', 28, 62);
  addText(screen, '/   TONIGHT\'S MAIN EVENT · PVP ARENA', fontSemi, 11, 'color.secondary', 88, 62);
  addText(screen, '✓ ELIGIBLE · WALLET 8', fontSemi, 10, 'color.gain', 640, 63);
  addDiamond(screen, 774, 62, 12, '#A0D9B2');
  addText(screen, '|   CONTENDER 01 — 04', fontSemi, 10, 'color.text', 798, 63);

  // Upper Fight-Card Banner (28, 86, 904 x 296)
  const banner = figma.createFrame();
  banner.name = 'Fight-Card Banner · arena.step.1';
  banner.resize(904, 296);
  banner.x = 28;
  banner.y = 86;
  banner.clipsContent = true;
  banner.fills = [paint('color.surface')];
  screen.appendChild(banner);
  addRect(banner, 'Top amber bar', 0, 0, 904, 3, 'color.focus');

  // Left Fighter: K. Tanaka
  addText(banner, 'CHALLENGER · YOUR CORNER', fontSemi, 9, 'color.secondary', 22, 96);
  addText(banner, 'K. Tanaka', fontDisplay, 28, 'color.text', 22, 112);
  addText(banner, '#07 WING SPIKER · LV 12', fontSemi, 9, 'color.focus', 22, 150);
  addRect(banner, 'Warm halo', 156, 36, 128, 128, 'color.focus', true).opacity = 0.58;
  const serveHash = figma.createImage(figma.base64Decode(SERVE_B64)).hash;
  const leftFighter = addRect(banner, 'K. Tanaka sprite', 166, 54, 110, 224, null);
  leftFighter.fills = [{ type: 'IMAGE', scaleMode: 'FIT', imageHash: serveHash }];

  // Center Tale of the Tape
  addRect(banner, 'Center tape bg', 298, 3, 308, 293, 'color.canvas').opacity = 0.88;
  addText(banner, 'HEAD-TO-HEAD TALE OF THE TAPE', fontSemi, 9, 'color.focus', 362, 18);
  const tapeStats = [
    ['65', 60, 'ATK', 64, '68'],
    ['74', 68, 'DEF', 68, '74'],
    ['80', 74, 'SPD', 78, '84'],
    ['105', 96, 'JMP', 93, '102']
  ];
  tapeStats.forEach(([lv, lw, key, rw, rv], idx) => {
    const ry = 76 + idx * 34;
    addText(banner, lv, fontSemi, 11, 'color.focus', 318, ry);
    addRect(banner, key + ' track L', 344, ry + 4, 88, 6, 'color.surface');
    addRect(banner, key + ' fill L', 344 + (88 - lw), ry + 4, lw, 6, 'color.focus');
    addText(banner, key, fontSemi, 9, 'color.secondary', 442, ry + 1);
    addRect(banner, key + ' track R', 472, ry + 4, 88, 6, 'color.surface');
    addRect(banner, key + ' fill R', 472, ry + 4, rw, 6, 'color.gain');
    addText(banner, rv, fontSemi, 11, 'color.gain', 568, ry);
  });
  const rankTag = addRect(banner, 'Tier rank tag', 314, 248, 148, 30, 'color.surface');
  rankTag.strokes = [paint('color.focus')];
  rankTag.strokeWeight = 1;
  addRect(banner, 'Rank dot', 326, 260, 6, 6, 'color.focus', true);
  addText(banner, 'ELITE CHAMPION', fontSemi, 9, 'color.focus', 340, 258);
  const confirmBtn = addRect(banner, 'Confirm roll btn', 494, 248, 96, 30, 'color.surface');
  confirmBtn.strokes = [paint('color.focus')];
  confirmBtn.strokeWeight = 1.5;
  addText(banner, 'CONFIRM', fontSemi, 10, 'color.focus', 516, 257);

  // Right Fighter: Takeda Shun
  addRect(banner, 'Cool halo', 622, 36, 128, 128, 'color.gain', true).opacity = 0.36;
  const jumpHash = figma.createImage(figma.base64Decode(JUMP_B64)).hash;
  const rightFighter = addRect(banner, 'Takeda Shun sprite', 628, 54, 112, 224, null);
  rightFighter.fills = [{ type: 'IMAGE', scaleMode: 'FIT', imageHash: jumpHash }];
  addText(banner, 'WING SPIKER · RATING 1,420', fontSemi, 9, 'color.secondary', 748, 96);
  addText(banner, 'Takeda Shun', fontDisplay, 26, 'color.text', 730, 112);
  addText(banner, '#08 · CONTENDER', fontSemi, 9, 'color.gain', 796, 150);

  // Lower Floodlight Betting Desk (28, 396, 904 x 118)
  const desk = figma.createFrame();
  desk.name = 'Floodlight Betting Desk · arena.step.3';
  desk.resize(904, 118);
  desk.x = 28;
  desk.y = 396;
  desk.fills = [paint('color.surface')];
  desk.strokes = [paint('color.border')];
  desk.strokeWeight = 1;
  screen.appendChild(desk);

  addText(desk, 'SELECT MATCH WAGER (3 – 10)', fontSemi, 8, 'color.secondary', 18, 22);
  addDiamond(desk, 166, 20, 11, '#C6D8D3');
  addText(desk, 'Floodlight Betting Desk', fontDisplay, 18, 'color.text', 18, 38);
  addText(desk, 'Entry: 5     ·  Wallet: 8     (3 left)', fontSemi, 10, 'color.focus', 18, 68);
  addDiamond(desk, 60, 68, 11, '#C6D8D3');
  addDiamond(desk, 130, 68, 11, '#C6D8D3');

  const tierSpecs = [
    ['TIER I', '3', 'Win 6', 0],
    ['TIER II', '5', 'Win 10', 4],
    ['ALL-IN', '8', 'Win 16', 0],
    ['HIGH ROLLER', '10', 'Win 20', 3]
  ];
  tierSpecs.forEach(([tName, stVal, wTxt, vIdx], i) => {
    const inst = tierVariants[vIdx].createInstance();
    desk.appendChild(inst);
    inst.resize(86, 86);
    inst.x = 224 + i * 92;
    inst.y = 16;
    const props = {};
    for (const k of Object.keys(inst.componentProperties)) {
      if (k.startsWith('Tier#')) props[k] = tName;
      if (k.startsWith('Stake#')) props[k] = stVal;
      if (k.startsWith('WinText#')) props[k] = wTxt;
    }
    inst.setProperties(props);
  });

  const duelInst = duelVariants[0].createInstance();
  desk.appendChild(duelInst);
  duelInst.name = 'arena.primary.4';
  duelInst.resize(280, 86);
  duelInst.x = 606;
  duelInst.y = 16;

  const readback = {
    pageId: page.id,
    arenaScreenId: screen.id,
    style: 'B-Broadcast-Fight-Card',
    componentSets: {
      'ui.input.stepper': tierSet.id,
      'ui.action.arena': duelSet.id
    },
    instanceCount: screen.findAllWithCriteria({ types: ['INSTANCE'] }).length,
    verifiedAt: new Date().toISOString()
  };
  page.setPluginData('arena-readback', JSON.stringify(readback));
  console.log('ARENA_READBACK_JSON:', JSON.stringify(readback));
  figma.viewport.scrollAndZoomIntoView([screen]);
  figma.closePlugin('screen.arena (Style B + Diamond Icons + Duel Seal CTA) created.');
}

run().catch(err => figma.closePlugin('Error: ' + (err && err.message ? err.message : String(err))));


