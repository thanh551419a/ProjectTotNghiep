let walletDiamonds = 8;
let walletGold = 1240;
let pityCounter = 24;
const PITY_CAP = 50;
let milestonePulls = 24;
const MILESTONE_CAP = 30;
let milestoneClaimed = false;

const COST_ONE = 1;
const COST_TEN = 10;

// Authoritative 13 Breakthrough Stone Slots (Matches SpikeMetaInventoryView.cs: WS/MB/S x S/A/B/C + WS-D-)
const STONE_SLOTS = [
  { key: 'WS - S', pos: 'WS', posName: 'Wing Spiker', rank: 'S', bonusPts: 8, count: 0 },
  { key: 'MB - S', pos: 'MB', posName: 'Middle Blocker', rank: 'S', bonusPts: 8, count: 0 },
  { key: 'S - S',  pos: 'S',  posName: 'Setter',         rank: 'S', bonusPts: 8, count: 0 },
  { key: 'WS - A', pos: 'WS', posName: 'Wing Spiker', rank: 'A', bonusPts: 6, count: 0 },
  { key: 'MB - A', pos: 'MB', posName: 'Middle Blocker', rank: 'A', bonusPts: 6, count: 1 },
  { key: 'S - A',  pos: 'S',  posName: 'Setter',         rank: 'A', bonusPts: 6, count: 0 },
  { key: 'WS - B', pos: 'WS', posName: 'Wing Spiker', rank: 'B', bonusPts: 5, count: 1 },
  { key: 'MB - B', pos: 'MB', posName: 'Middle Blocker', rank: 'B', bonusPts: 5, count: 0 },
  { key: 'S - B',  pos: 'S',  posName: 'Setter',         rank: 'B', bonusPts: 5, count: 0 },
  { key: 'WS - C', pos: 'WS', posName: 'Wing Spiker', rank: 'C', bonusPts: 4, count: 3 },
  { key: 'MB - C', pos: 'MB', posName: 'Middle Blocker', rank: 'C', bonusPts: 4, count: 0 },
  { key: 'S - C',  pos: 'S',  posName: 'Setter',         rank: 'C', bonusPts: 4, count: 0 },
  { key: 'WS - D-', pos: 'WS', posName: 'Wing Spiker (Starter)', rank: 'D', bonusPts: 3, count: 0 }
];

// Stone Fusion / Synthesis Table (3x Lower Tier -> 1x Next Tier, Same Position)
const FUSION_RULES = {
  D: { nextRank: 'C', req: 3, baseRate: 85, failBonus: 10, goldCost: 60 },
  C: { nextRank: 'B', req: 3, baseRate: 75, failBonus: 10, goldCost: 100 },
  B: { nextRank: 'A', req: 3, baseRate: 45, failBonus: 10, goldCost: 250 },
  A: { nextRank: 'S', req: 3, baseRate: 20, failBonus: 8,  goldCost: 500 }
};
const TIER_PALETTE = {
  S: { col: '#F0B64C', soft: 'rgba(240, 182, 76, 0.18)', line: 'rgba(240, 182, 76, 0.65)' },
  A: { col: '#63D297', soft: 'rgba(99, 210, 151, 0.18)', line: 'rgba(99, 210, 151, 0.60)' },
  B: { col: '#67B7E8', soft: 'rgba(103, 183, 232, 0.18)', line: 'rgba(103, 183, 232, 0.60)' },
  C: { col: '#A7B0BA', soft: 'rgba(167, 176, 186, 0.16)', line: 'rgba(167, 176, 186, 0.52)' },
  D: { col: '#8B929B', soft: 'rgba(139, 146, 155, 0.14)', line: 'rgba(139, 146, 155, 0.45)' }
};
const luckyBonusByKey = {};
let lastFusionBanner = { tone: 'neutral', text: 'Select a C / B / A stone stack (3×) to fuse into a higher tier.' };

function getFusionTargetSlot(srcSlot) {
  const rule = FUSION_RULES[srcSlot.rank];
  if (!rule) return null;
  const targetKey = `${srcSlot.pos} - ${rule.nextRank}`;
  return STONE_SLOTS.find(s => s.key === targetKey) || null;
}

const POOL_ATHLETES = [
  { id: 'sato', rank: 'S', pos: 'WS', posFull: 'WING SPIKER (WS)', growth: 300, remPool: 300, lv: 1, bt: 0, rate: '1.0%', featured: true, name: 'Ryuji Sato', jersey: '#01', sprite: 'assets/char_spike_strong.png', owned: false, stats: { ATK: 118, DEF: 96, SPD: 104, JMP: 122 } },
  { id: 'hren', rank: 'S', pos: 'S', posFull: 'SETTER (S)', growth: 300, remPool: 300, lv: 1, bt: 0, rate: '1.0%', featured: true, name: 'H. Ren', jersey: '#02', sprite: 'assets/char_jump.png', owned: false, stats: { ATK: 106, DEF: 102, SPD: 116, JMP: 114 } },
  { id: 'hoshino', rank: 'A', pos: 'S', posFull: 'SETTER (S)', growth: 220, remPool: 220, lv: 1, bt: 0, rate: '3.25%', featured: true, name: 'Hoshino Kai', jersey: '#11', sprite: 'assets/char_serve.png', owned: false, stats: { ATK: 92, DEF: 88, SPD: 108, JMP: 104 } },
  { id: 'kuroda', rank: 'A', pos: 'MB', posFull: 'MIDDLE BLOCKER (MB)', growth: 220, remPool: 80, lv: 15, bt: 1, rate: '3.25%', featured: true, name: 'Kuroda Ren', jersey: '#03', sprite: 'assets/opponent.png', owned: true, stats: { ATK: 94, DEF: 122, SPD: 88, JMP: 120 } },
  { id: 'takeda', rank: 'A', pos: 'WS', posFull: 'WING SPIKER (WS)', growth: 220, remPool: 140, lv: 9, bt: 0, rate: '3.25%', featured: false, name: 'Takeda Shun', jersey: '#08', sprite: 'assets/char_jump.png', owned: true, stats: { ATK: 102, DEF: 92, SPD: 100, JMP: 112 } },
  { id: 'yamamoto', rank: 'A', pos: 'MB', posFull: 'MIDDLE BLOCKER (MB)', growth: 220, remPool: 220, lv: 1, bt: 0, rate: '3.25%', featured: false, name: 'D. Yamamoto', jersey: '#04', sprite: 'assets/opponent.png', owned: false, stats: { ATK: 88, DEF: 108, SPD: 84, JMP: 110 } },
  { id: 'tanaka', rank: 'B', pos: 'WS', posFull: 'WING SPIKER (WS)', growth: 160, remPool: 0, lv: 17, bt: 0, rate: '5.8%', featured: false, name: 'K. Tanaka', jersey: '#07', sprite: 'assets/char_serve.png', owned: true, stats: { ATK: 105, DEF: 90, SPD: 96, JMP: 114 } },
  { id: 'saito', rank: 'B', pos: 'WS', posFull: 'WING SPIKER (WS)', growth: 160, remPool: 160, lv: 1, bt: 0, rate: '5.8%', featured: false, name: 'Saito Haru', jersey: '#09', sprite: 'assets/char_jump.png', owned: false, stats: { ATK: 86, DEF: 78, SPD: 88, JMP: 92 } },
  { id: 'minato', rank: 'B', pos: 'S', posFull: 'SETTER (S)', growth: 160, remPool: 160, lv: 1, bt: 0, rate: '5.8%', featured: false, name: 'Minato Yu', jersey: '#05', sprite: 'assets/char_idle.png', owned: false, stats: { ATK: 74, DEF: 84, SPD: 95, JMP: 88 } },
  { id: 'hayashi', rank: 'B', pos: 'S', posFull: 'SETTER (S)', growth: 160, remPool: 160, lv: 1, bt: 0, rate: '5.8%', featured: false, name: 'Hayashi Jin', jersey: '#10', sprite: 'assets/char_serve.png', owned: false, stats: { ATK: 76, DEF: 82, SPD: 94, JMP: 86 } },
  { id: 'aoki', rank: 'B', pos: 'MB', posFull: 'MIDDLE BLOCKER (MB)', growth: 160, remPool: 160, lv: 1, bt: 0, rate: '5.9%', featured: false, name: 'Aoki Jin', jersey: '#14', sprite: 'assets/opponent.png', owned: false, stats: { ATK: 78, DEF: 96, SPD: 78, JMP: 98 } },
  { id: 'fujita', rank: 'B', pos: 'MB', posFull: 'MIDDLE BLOCKER (MB)', growth: 160, remPool: 160, lv: 1, bt: 0, rate: '5.9%', featured: false, name: 'Fujita Ken', jersey: '#15', sprite: 'assets/opponent.png', owned: false, stats: { ATK: 80, DEF: 94, SPD: 80, JMP: 96 } },
  { id: 'rookie_ws', rank: 'C', pos: 'WS', posFull: 'WING SPIKER (WS)', growth: 100, remPool: 80, lv: 3, bt: 0, rate: '8.4%', featured: false, name: 'Club Spiker', jersey: '#12', sprite: 'assets/char_idle.png', owned: true, stats: { ATK: 74, DEF: 70, SPD: 76, JMP: 82 } },
  { id: 'jr_ws', rank: 'C', pos: 'WS', posFull: 'WING SPIKER (WS)', growth: 100, remPool: 100, lv: 1, bt: 0, rate: '8.3%', featured: false, name: 'Junior Wing', jersey: '#16', sprite: 'assets/char_idle.png', owned: false, stats: { ATK: 68, DEF: 66, SPD: 76, JMP: 78 } },
  { id: 'rookie_mb', rank: 'C', pos: 'MB', posFull: 'MIDDLE BLOCKER (MB)', growth: 100, remPool: 100, lv: 1, bt: 0, rate: '8.4%', featured: false, name: 'Club Blocker', jersey: '#19', sprite: 'assets/opponent.png', owned: false, stats: { ATK: 64, DEF: 78, SPD: 68, JMP: 84 } },
  { id: 'jr_mb', rank: 'C', pos: 'MB', posFull: 'MIDDLE BLOCKER (MB)', growth: 100, remPool: 100, lv: 1, bt: 0, rate: '8.3%', featured: false, name: 'Junior Middle', jersey: '#20', sprite: 'assets/opponent.png', owned: false, stats: { ATK: 62, DEF: 80, SPD: 66, JMP: 82 } },
  { id: 'rookie_s', rank: 'C', pos: 'S', posFull: 'SETTER (S)', growth: 100, remPool: 100, lv: 1, bt: 0, rate: '8.3%', featured: false, name: 'Club Setter', jersey: '#06', sprite: 'assets/char_serve.png', owned: false, stats: { ATK: 62, DEF: 72, SPD: 82, JMP: 76 } },
  { id: 'jr_s', rank: 'C', pos: 'S', posFull: 'SETTER (S)', growth: 100, remPool: 100, lv: 1, bt: 0, rate: '8.3%', featured: false, name: 'Junior Setter', jersey: '#18', sprite: 'assets/char_serve.png', owned: false, stats: { ATK: 60, DEF: 70, SPD: 84, JMP: 74 } }
];

function getStoneSlotForChar(c) {
  const key = `${c.pos} - ${c.rank}`;
  return STONE_SLOTS.find(s => s.key === key) || STONE_SLOTS[0];
}
function getTotalOwnedStones() {
  return STONE_SLOTS.reduce((acc, s) => acc + s.count, 0);
}
function addStoneByChar(c, qty = 1) {
  const slot = getStoneSlotForChar(c);
  if (slot) slot.count += qty;
}

const PULL_LOG = [
  { pullNo: 24, name: 'Kuroda Ren', rank: 'A', outcome: '+1 [MB-A] Stone' },
  { pullNo: 23, name: 'Club Spiker', rank: 'C', outcome: '+1 [WS-C] Stone' },
  { pullNo: 22, name: 'Takeda Shun', rank: 'A', outcome: 'NEW ROSTER' },
  { pullNo: 21, name: 'K. Tanaka', rank: 'B', outcome: '+1 [WS-B] Stone' }
];

const RIVALS = [
  { index: 1, displayName: 'Takeda<br>Shun', plainName: 'Takeda Shun', jersey: '#08 · A-RANK RIVAL', roleShort: 'WING SPIKER', rating: 1420, threat: 'EVEN MATCH', sprite: 'assets/char_jump.png', bonusGold: 240, stats: { ATK: 68, DEF: 74, SPD: 84, JMP: 102 } },
  { index: 2, displayName: 'Kuroda<br>Ren', plainName: 'Kuroda Ren', jersey: '#03 · A-RANK RIVAL', roleShort: 'MIDDLE BLOCKER', rating: 1580, threat: 'IRON WALL', sprite: 'assets/opponent.png', bonusGold: 300, stats: { ATK: 62, DEF: 92, SPD: 78, JMP: 108 } },
  { index: 3, displayName: 'Hoshino<br>Kai', plainName: 'Hoshino Kai', jersey: '#11 · A-RANK RIVAL', roleShort: 'PINCH SERVER', rating: 1710, threat: 'HIGH PRESSURE', sprite: 'assets/char_serve.png', bonusGold: 360, stats: { ATK: 82, DEF: 76, SPD: 90, JMP: 106 } },
  { index: 4, displayName: 'Ryuji<br>Sato', plainName: 'Ryuji Sato', jersey: '#01 · S-RANK RIVAL', roleShort: 'ELITE CHAMPION', rating: 1940, threat: 'ELITE CHAMPION', sprite: 'assets/char_spike_strong.png', bonusGold: 480, stats: { ATK: 98, DEF: 88, SPD: 94, JMP: 118 } }
];

function gemSvg(size = 12, cls = 'inline-gem') {
  return `<svg class="gem-ico ${cls}" width="${size}" height="${size}" aria-hidden="true"><use href="#ico-diamond"/></svg>`;
}

const params = new URLSearchParams(window.location.search);
let activeMode = params.get('screen') || 'match';
let rosterStyle = params.get('rstyle') || 'b';
let rosterFilter = params.get('rfilter') || 'ALL';
let rosterSort = params.get('rsort') || 'rarity';
let equippedCharId = params.get('eq') || 'tanaka';
let rosterSelectedId = params.get('rchar') || 'kuroda';

let invStyle = params.get('istyle') || 'c';
let invFilter = params.get('ifilter') || 'ALL';
let invTab = params.get('itab') || 'fusion';
let fuseRecipeMode = params.get('fmode') || 'tierup'; // 'tierup' (3->1 higher rank) | 'transmute' (2->1 role convert)
let transmutePos = params.get('tpos') || 'MB';
let selectedStoneKey = params.get('stone') || 'WS - C';

let campStyle = params.get('cstyle') || 'c';
let selectedStageIdx = Number(params.get('stage') || 2);

let leftTab = params.get('ltab') || 'odds';
let posFilter = 'ALL';
let selectedCharId = params.get('char') || 'sato';

let selectedRivalIdx = 3;
let selectedStake = 5;
let isRolling = false;

const rev1Dlg = document.getElementById('modal-reveal-single');
const rev10Dlg = document.getElementById('modal-reveal-ten');
const scenesDlg = document.getElementById('modal-scenes');
const oppDetailDlg = document.getElementById('modal-opp-details');
const feedbackDlg = document.getElementById('modal-feedback');
const settingsDlg = document.getElementById('modal-settings');
const dlgSecondary = document.getElementById('dlg-secondary');

// =========================================================================
// UNITY-STYLE RESPONSIVE VIEWPORT SCALER & TRUE BROWSER FULLSCREEN API
// =========================================================================
const REF_STAGE_W = 1220;
const REF_STAGE_H = 628;

function applyResponsiveStageScale() {
  const root = document.getElementById('game-root');
  const shell = document.getElementById('viewport-shell');
  if (!root || !shell) return;

  if (root.classList.contains('fixed-vp')) {
    document.body.classList.remove('stage-scaled-active');
    root.classList.remove('scaled-stage');
    root.style.transform = '';
    shell.style.width = '';
    shell.style.height = '';
    document.documentElement.style.setProperty('--ui-scale', '1');
    return;
  }

  const vv = window.visualViewport;
  const vw = Math.round(vv ? vv.width : window.innerWidth);
  const vh = Math.round(vv ? vv.height : window.innerHeight);
  const isLandscape = vw >= vh;
  const forceInsp = document.body.classList.contains('force-inspector');

  if (!isLandscape && vw <= 680) {
    document.body.classList.remove('stage-scaled-active');
    root.classList.remove('scaled-stage');
    root.style.width = '';
    root.style.height = '';
    root.style.transform = '';
    shell.style.width = '';
    shell.style.height = '';
    document.documentElement.style.setProperty('--ui-scale', '1');
    return;
  }

  const needsCompactScale = isLandscape && !forceInsp && (vw < REF_STAGE_W || vh < REF_STAGE_H);
  if (needsCompactScale) {
    const scale = Math.min(vw / REF_STAGE_W, vh / REF_STAGE_H);
    const logicalW = Math.round(vw / scale);
    const logicalH = Math.round(vh / scale);

    document.body.classList.add('stage-scaled-active');
    root.classList.add('scaled-stage');
    shell.style.width = `${vw}px`;
    shell.style.height = `${vh}px`;
    root.style.width = `${logicalW}px`;
    root.style.height = `${logicalH}px`;
    root.style.transform = `scale(${scale.toFixed(4)})`;
    document.documentElement.style.setProperty('--ui-scale', Math.min(1, scale * 1.08).toFixed(4));
  } else {
    document.body.classList.remove('stage-scaled-active');
    root.classList.remove('scaled-stage');
    shell.style.width = '';
    shell.style.height = '';
    root.style.width = '';
    root.style.height = '';
    root.style.transform = '';
    document.documentElement.style.setProperty('--ui-scale', '1');
  }
}

function syncFullscreenUi() {
  const isNativeFs = !!(document.fullscreenElement || document.webkitFullscreenElement);
  const fsBtn = document.getElementById('hud-fullscreen-btn');
  const fsUse = document.getElementById('fs-ico-use');
  const fsLbl = document.getElementById('fs-btn-label');
  if (fsBtn && fsUse && fsLbl) {
    fsBtn.classList.toggle('is-active', isNativeFs);
    fsUse.setAttribute('href', isNativeFs ? '#ico-exit-fullscreen' : '#ico-fullscreen');
    fsLbl.textContent = isNativeFs ? 'Exit Full' : 'Full Screen';
  }
  if (isNativeFs) {
    document.body.classList.add('clean-mode');
    document.body.classList.remove('force-inspector');
  }
  applyResponsiveStageScale();
}

async function toggleTrueFullscreen() {
  const docEl = document.documentElement;
  const isNativeFs = !!(document.fullscreenElement || document.webkitFullscreenElement);

  if (isNativeFs) {
    try {
      if (document.exitFullscreen) await document.exitFullscreen();
      else if (document.webkitExitFullscreen) document.webkitExitFullscreen();
    } catch (_) {}
    syncFullscreenUi();
    return;
  }

  document.body.classList.add('clean-mode');
  document.body.classList.remove('force-inspector');
  document.getElementById('restore-inspector').hidden = true;

  try {
    if (docEl.requestFullscreen) {
      await docEl.requestFullscreen({ navigationUI: 'hide' });
    } else if (docEl.webkitRequestFullscreen) {
      docEl.webkitRequestFullscreen();
    } else {
      window.scrollTo(0, 1);
      openNotice(
        'FULL SCREEN TIP (iOS SAFARI)',
        'Hide Browser Address Bar',
        'On iPhone Safari, tap Share -> "Add to Home Screen" to open in 100% edge-to-edge Full Screen.'
      );
    }
    if (screen.orientation && screen.orientation.lock) {
      screen.orientation.lock('landscape').catch(() => {});
    }
  } catch (_) {
    window.scrollTo(0, 1);
  }
  syncFullscreenUi();
}

window.addEventListener('resize', applyResponsiveStageScale);
window.addEventListener('orientationchange', () => setTimeout(applyResponsiveStageScale, 80));
if (window.visualViewport) window.visualViewport.addEventListener('resize', applyResponsiveStageScale);
document.addEventListener('fullscreenchange', syncFullscreenUi);
document.addEventListener('webkitfullscreenchange', syncFullscreenUi);

// =========================================================================
// NEW SCENE: INVENTORY BAG (13 SHARED BREAKTHROUGH STONES — A / B / C)
// =========================================================================
function getCompatibleAthletesForSlot(slot) {
  if (slot.rank === 'D') return [];
  return POOL_ATHLETES.filter(c => c.pos === slot.pos && c.rank === slot.rank);
}

function buildStoneTileHtml(slot, selKey) {
  const isSel = slot.key === selKey;
  const hasQty = slot.count > 0;
  const rule = FUSION_RULES[slot.rank];
  const canFuse = !!(rule && slot.count >= rule.req && getFusionTargetSlot(slot));
  const tierTheme = `tier-theme-${slot.rank.toLowerCase()}`;
  const compat = getCompatibleAthletesForSlot(slot);
  const ownedCompat = compat.filter(c => c.owned).length;
  const rankBadge = slot.rank === 'D' ? 'D-' : slot.rank;

  let footCls = '';
  let footTxt = `${ownedCompat}/${compat.length} Athletes`;
  if (canFuse) {
    footCls = 'ready';
    footTxt = `Fuse 3→1 (${rule.baseRate}%)`;
  } else if (slot.rank === 'D') {
    footTxt = 'Starter Archive';
  } else if (hasQty && ownedCompat > 0) {
    footCls = 'ready';
    footTxt = `Ready · ${ownedCompat}/${compat.length} Owned`;
  } else if (hasQty) {
    footCls = 'wait';
    footTxt = `Stored · 0/${compat.length} Owned`;
  }

  return `
    <button type="button" class="scard fx-keycap ${tierTheme}${hasQty ? ' has-qty' : ' is-empty'}${canFuse ? ' fuse-ready' : ''}${isSel ? ' is-selected' : ''}" data-stone-pick="${slot.key}">
      <div class="scard-top">
        <span class="scard-rar">${rankBadge}</span>
        ${canFuse ? `<span class="scard-fuse-tag">FUSE ×${slot.count}</span>` : `<span class="scard-qty">×${slot.count}</span>`}
      </div>
      <div class="scard-gem-wrap">
        <span class="scard-halo"></span>
        <svg class="scard-crystal" aria-hidden="true"><use href="#ico-crystal-lg"/></svg>
      </div>
      <div class="scard-foot">
        <b>${slot.key}</b>
        <small class="${footCls}">${footTxt}</small>
      </div>
    </button>
  `;
}

function buildInvFilterBarHtml(ownedTypes) {
  const fusibleCount = STONE_SLOTS.filter(s => FUSION_RULES[s.rank] && s.count >= FUSION_RULES[s.rank].req && getFusionTargetSlot(s)).length;
  const chips = [
    ['ALL', 'ALL (13)'],
    ['FUSIBLE', `FUSIBLE (${fusibleCount})`],
    ['OWNED', `OWNED (${ownedTypes})`],
    ['WS', 'WS (5)'],
    ['MB', 'MB (4)'],
    ['S', 'SET (4)']
  ];
  return `
    <div class="r-filter-bar">
      <div class="r-filter-chips" role="group" aria-label="Filter Breakthrough Stones">
        ${chips.map(([k, lbl]) => `<button type="button" class="rf-chip fx-keycap${invFilter === k ? ' active' : ''}" data-ifilter="${k}">${lbl}</button>`).join('')}
      </div>
      <button type="button" class="r-sort-btn fx-keycap" id="btn-inv-go-shop">
        <i>✦</i>
        <span>Scout Duplicates ›</span>
      </button>
    </div>
  `;
}

function getTransmuteTargetSlot(srcSlot) {
  if (srcSlot.rank === 'D') return STONE_SLOTS.find(s => s.key === 'WS - C') || null;
  const altPositions = ['WS', 'MB', 'S'].filter(p => p !== srcSlot.pos);
  const tgtPos = altPositions.includes(transmutePos) ? transmutePos : altPositions[0];
  return STONE_SLOTS.find(s => s.pos === tgtPos && s.rank === srcSlot.rank) || null;
}

function buildFusionWorkbenchHtml(srcSlot) {
  const isTransmute = fuseRecipeMode === 'transmute' && srcSlot.rank !== 'D';
  const altPositions = ['WS', 'MB', 'S'].filter(p => p !== srcSlot.pos);
  const activeTargetPos = altPositions.includes(transmutePos) ? transmutePos : altPositions[0];

  const recipeBarHtml = `
    <div class="fuse-recipe-bar">
      <div class="fuse-rmode-group" role="tablist" aria-label="Select Fusion Recipe Type">
        <button type="button" class="fuse-rchip fx-keycap${!isTransmute ? ' active' : ''}" data-fmode="tierup">Tier-Up (3→1)</button>
        <button type="button" class="fuse-rchip fx-keycap${isTransmute ? ' active' : ''}" data-fmode="transmute">Role Convert (2→1)</button>
      </div>
      ${isTransmute ? `
        <div class="fuse-rpos-group">
          ${altPositions.map(p => `<button type="button" class="fuse-rchip fx-keycap${activeTargetPos === p ? ' active' : ''}" data-tpos="${p}">→ ${p}</button>`).join('')}
        </div>
      ` : `<span style="font-size:9.5px;font-weight:800;color:#8E949E">RECIPE #01</span>`}
    </div>
  `;

  if (isTransmute) {
    const dstSlot = getTransmuteTargetSlot(srcSlot);
    const req = 2;
    const baseRate = 80;
    const goldCost = srcSlot.rank === 'S' ? 400 : (srcSlot.rank === 'A' ? 200 : 80);
    const lucky = luckyBonusByKey[`tr_${srcSlot.key}`] || 0;
    const finalRate = Math.min(100, baseRate + lucky);
    const srcPal = TIER_PALETTE[srcSlot.rank] || TIER_PALETTE.C;
    const enoughStones = srcSlot.count >= req;
    const enoughGold = walletGold >= goldCost;
    const canExecute = enoughStones && enoughGold && dstSlot;

    return `
      <div class="fuse-workbench">
        ${recipeBarHtml}
        <div class="fuse-diagram">
          <div class="fuse-node" style="--node-col:${srcPal.col};--node-line:${srcPal.line}">
            <svg aria-hidden="true"><use href="#ico-crystal-lg"/></svg>
            <b>2× [${srcSlot.key}]</b>
            <small class="${enoughStones ? '' : 'short'}">In Bag: ${srcSlot.count} / 2</small>
          </div>
          <div class="fuse-odds-bridge">
            <div class="fuse-rate-ring">
              <strong>${finalRate}%</strong>
              <small>CONVERT</small>
            </div>
            <span style="font-size:9px;font-weight:800;color:#8BCEF7">ROLE SHIFT</span>
          </div>
          <div class="fuse-node target-node" style="--node-col:${srcPal.col};--node-line:${srcPal.line};--node-soft:${srcPal.soft}">
            <svg aria-hidden="true"><use href="#ico-crystal-lg"/></svg>
            <b>1× [${dstSlot ? dstSlot.key : activeTargetPos}]</b>
            <small>Owned: ×${dstSlot ? dstSlot.count : 0}</small>
          </div>
        </div>
        <div class="fuse-rules-card">
          <b>Cross-Position Conversion:</b><br>
          Converts <b>2× [${srcSlot.key}]</b> into <b>1× [${dstSlot ? dstSlot.key : ''}]</b> (${baseRate}% rate). Fail-safe refunds 1 stone + <b>+10% Lucky</b>.
        </div>
        <div class="fuse-toast ${lastFusionBanner.tone}"><span>${lastFusionBanner.text}</span></div>
        <div class="fuse-cta-row">
          <button type="button" class="fuse-demo-btn fx-keycap" id="btn-demo-add-stones">+3 Test Stones</button>
          <button type="button" class="fuse-main-cta fx-foil-wave" id="btn-execute-fuse" ${canExecute ? '' : 'disabled'}>
            <span>
              <small>${enoughStones ? `CONVERT ${srcSlot.key} → ${dstSlot ? dstSlot.key : ''}` : `NEED ${req - srcSlot.count} MORE`}</small>
              <strong>Convert 2 → 1</strong>
            </span>
            <span class="fuse-cost-pill"><span>${goldCost}</span><svg class="coin-ico" width="13" height="13" aria-hidden="true"><use href="#ico-coin"/></svg></span>
          </button>
        </div>
      </div>
    `;
  }

  const rule = FUSION_RULES[srcSlot.rank];
  const dstSlot = getFusionTargetSlot(srcSlot);
  if (!rule || !dstSlot) {
    return `
      <div class="fuse-workbench">
        ${recipeBarHtml}
        <div class="inv-empty-box" style="padding:14px 10px">
          <b>[${srcSlot.key}] Is Pinnacle S-Rank</b>
          <p>Switch to <b>Role Convert (2→1)</b> above to convert S-Rank positions, or select any <b>C, B, or A</b> stone lane to tier up!</p>
          <button type="button" class="dlg-btn-sec fx-keycap" data-pick-fusible="1">Select Fusible [WS - C] Stack ›</button>
        </div>
      </div>
    `;
  }

  const srcPal = TIER_PALETTE[srcSlot.rank] || TIER_PALETTE.C;
  const dstPal = TIER_PALETTE[dstSlot.rank] || TIER_PALETTE.B;
  const lucky = luckyBonusByKey[srcSlot.key] || 0;
  const finalRate = Math.min(100, rule.baseRate + lucky);
  const enoughStones = srcSlot.count >= rule.req;
  const enoughGold = walletGold >= rule.goldCost;
  const canExecute = enoughStones && enoughGold;

  return `
    <div class="fuse-workbench">
      ${recipeBarHtml}
      <div class="fuse-diagram">
        <div class="fuse-node" style="--node-col:${srcPal.col};--node-line:${srcPal.line}">
          <svg aria-hidden="true"><use href="#ico-crystal-lg"/></svg>
          <b>3× [${srcSlot.key}]</b>
          <small class="${enoughStones ? '' : 'short'}">In Bag: ${srcSlot.count} / ${rule.req}</small>
        </div>

        <div class="fuse-odds-bridge">
          <div class="fuse-rate-ring">
            <strong>${finalRate}%</strong>
            <small>SUCCESS</small>
          </div>
          ${lucky > 0
            ? `<span class="fuse-bonus-pill">+${lucky}% Lucky</span>`
            : `<span style="font-size:9px;font-weight:800;color:#AEB2AC">3 → 1 UPGRADE</span>`}
        </div>

        <div class="fuse-node target-node" style="--node-col:${dstPal.col};--node-line:${dstPal.line};--node-soft:${dstPal.soft}">
          <svg aria-hidden="true"><use href="#ico-crystal-lg"/></svg>
          <b>1× [${dstSlot.key}]</b>
          <small>Owned: ×${dstSlot.count}</small>
        </div>
      </div>

      <div class="fuse-rules-card">
        <b>Synthesis &amp; Fail-Safe Rule:</b><br>
        Base <b>${rule.baseRate}%</b> (${srcSlot.rank} → ${dstSlot.rank}). If fusion fails, <b>1× [${srcSlot.key}] is refunded</b> (only 2 consumed) and grants <b>+${rule.failBonus}% Lucky Rate</b> until success.
      </div>

      <div class="fuse-toast ${lastFusionBanner.tone}">
        <span>${lastFusionBanner.text}</span>
      </div>

      <div class="fuse-cta-row">
        <button type="button" class="fuse-demo-btn fx-keycap" id="btn-demo-add-stones" title="Add +3 of selected stone to test fusion">+3 Test Stones</button>
        <button type="button" class="fuse-main-cta fx-foil-wave" id="btn-execute-fuse" ${canExecute ? '' : 'disabled'}>
          <span>
            <small>${enoughStones ? `SYNTHESIZE ${srcSlot.key} → ${dstSlot.key}` : `NEED ${rule.req - srcSlot.count} MORE`}</small>
            <strong>Fuse 3 → 1</strong>
          </span>
          <span class="fuse-cost-pill">
            <span>${rule.goldCost}</span>
            <svg class="coin-ico" width="13" height="13" aria-hidden="true"><use href="#ico-coin"/></svg>
          </span>
        </button>
      </div>
    </div>
  `;
}

function handleExecuteFusion(srcSlot) {
  if (fuseRecipeMode === 'transmute' && srcSlot.rank !== 'D') {
    const dstSlot = getTransmuteTargetSlot(srcSlot);
    const goldCost = srcSlot.rank === 'S' ? 400 : (srcSlot.rank === 'A' ? 200 : 80);
    if (!dstSlot || srcSlot.count < 2 || walletGold < goldCost) return;
    walletGold -= goldCost;
    const luckyKey = `tr_${srcSlot.key}`;
    const lucky = luckyBonusByKey[luckyKey] || 0;
    const finalRate = Math.min(100, 80 + lucky);
    if (Math.random() * 100 < finalRate) {
      srcSlot.count -= 2;
      dstSlot.count += 1;
      luckyBonusByKey[luckyKey] = 0;
      lastFusionBanner = { tone: 'ok', text: `✦ CONVERTED (${finalRate}%): +1 [${dstSlot.key}] Crystal!` };
    } else {
      srcSlot.count -= 1;
      luckyBonusByKey[luckyKey] = lucky + 10;
      lastFusionBanner = { tone: 'fail', text: `⚠ FAILED: Refunded 1× [${srcSlot.key}] · Next Rate ${Math.min(100, finalRate + 10)}%!` };
    }
    renderInventory();
    renderRoster();
    renderScouting();
    return;
  }

  const rule = FUSION_RULES[srcSlot.rank];
  const dstSlot = getFusionTargetSlot(srcSlot);
  if (!rule || !dstSlot || srcSlot.count < rule.req || walletGold < rule.goldCost) return;

  walletGold -= rule.goldCost;
  const lucky = luckyBonusByKey[srcSlot.key] || 0;
  const finalRate = Math.min(100, rule.baseRate + lucky);
  const roll = Math.random() * 100;

  if (roll < finalRate) {
    srcSlot.count -= rule.req;
    dstSlot.count += 1;
    luckyBonusByKey[srcSlot.key] = 0;
    lastFusionBanner = {
      tone: 'ok',
      text: `✦ SUCCESS (${finalRate}%): Crafted +1 [${dstSlot.key}] Crystal!`
    };
  } else {
    srcSlot.count -= (rule.req - 1);
    luckyBonusByKey[srcSlot.key] = lucky + rule.failBonus;
    lastFusionBanner = {
      tone: 'fail',
      text: `⚠ FAILED: Refunded 1× [${srcSlot.key}] · Next Rate boosted to ${Math.min(100, finalRate + rule.failBonus)}%!`
    };
  }
  renderInventory();
  renderRoster();
  renderScouting();
}

function buildCompatibleRowsHtml(slot) {
  const compat = getCompatibleAthletesForSlot(slot);
  if (compat.length === 0) {
    return `
      <div class="inv-empty-box">
        <b>Starter Material Slot</b>
        <p>Use Stone Fusion to combine 3× D-Rank stones into C-Rank stones (85% rate), or recruit S–C athletes in Shop.</p>
        <button type="button" class="dlg-btn-gold fx-foil-wave" data-inv-shop="1">Open Shop / Scouting →</button>
      </div>
    `;
  }

  return `
    <div class="compat-list">
      ${compat.map(c => {
        const canBt = c.owned && slot.count > 0 && c.bt < 5;
        const statusTxt = c.owned
          ? `Owned · Lv.${c.lv} · Tier +${c.bt}/5`
          : `Unowned · Base OVR ${Math.round((c.stats.ATK + c.stats.DEF + c.stats.SPD + c.stats.JMP) / 4)}`;
        const btnCls = canBt
          ? 'compat-act-btn ready-gold fx-foil-wave'
          : (c.owned ? 'compat-act-btn fx-keycap' : 'compat-act-btn shop-link fx-keycap');
        const btnTxt = canBt
          ? 'Breakthrough +1 →'
          : (c.owned ? 'Manage Player ›' : 'Scout in Shop ›');
        return `
          <div class="compat-row${canBt ? ' can-bt' : ''}">
            <div class="compat-avatar">
              <img class="${c.owned ? '' : 'sprite-locked'}" src="${c.sprite}" alt="${c.name}">
            </div>
            <div class="compat-copy">
              <b>${c.name} ${c.jersey}</b>
              <small class="${c.owned ? 'owned-txt' : ''}">${statusTxt}</small>
            </div>
            <button type="button" class="${btnCls}" data-compat-char="${c.id}" data-compat-bt="${canBt ? '1' : '0'}">${btnTxt}</button>
          </div>
        `;
      }).join('')}
    </div>
  `;
}

function buildRightInspectorTabsAndContent(selSlot, compat, ownedCompatCount, rankDisplay) {
  const rule = FUSION_RULES[selSlot.rank];
  const lucky = luckyBonusByKey[selSlot.key] || 0;
  const fuseTabLabel = rule ? `Stone Fusion (${Math.min(100, rule.baseRate + lucky)}%)` : 'Stone Fusion (MAX)';

  return `
    <div class="ia-hero-row" style="padding-bottom:9px;margin-bottom:8px">
      <div class="ia-gem-box" style="width:66px;height:66px">
        <svg style="width:44px;height:44px" class="${selSlot.count > 0 ? '' : 'dim'}" aria-hidden="true"><use href="#ico-crystal-lg"/></svg>
      </div>
      <div style="min-width:0;flex:1">
        <span class="ib-sec-kicker">${selSlot.posName.toUpperCase()} · ${rankDisplay}</span>
        <h2 class="ib-left-title" style="margin:2px 0 4px;font-size:22px">[${selSlot.key}] Crystal</h2>
        <span class="pos-type-pill">IN BAG: ×${selSlot.count} &nbsp;·&nbsp; +${selSlot.bonusPts} PTS / BT</span>
      </div>
    </div>

    <div class="inv-mode-tabs" role="tablist" aria-label="Stone inspector mode">
      <button type="button" class="inv-mtab fx-keycap${invTab === 'fusion' ? ' active' : ''}" data-itab="fusion">✦ ${fuseTabLabel}</button>
      <button type="button" class="inv-mtab fx-keycap${invTab === 'compat' ? ' active' : ''}" data-itab="compat">Athletes (${ownedCompatCount}/${compat.length})</button>
    </div>

    ${invTab === 'fusion' ? buildFusionWorkbenchHtml(selSlot) : `
      <div class="ib-rule-note" style="margin-bottom:8px;flex-shrink:0">
        Grants <b>+1 Breakthrough Tier</b> (up to +5) and <b>+${selSlot.bonusPts} permanent stat points</b> to any <b>${selSlot.key}</b> athlete.
      </div>
      ${buildCompatibleRowsHtml(selSlot)}
    `}
  `;
}

function renderInventory() {
  const totalStones = getTotalOwnedStones();
  const ownedTypes = STONE_SLOTS.filter(s => s.count > 0).length;

  document.getElementById('hud-gold').textContent = walletGold.toLocaleString();
  document.getElementById('hud-diamonds').textContent = String(walletDiamonds);
  const homeBagSub = document.getElementById('home-bag-sub');
  if (homeBagSub) homeBagSub.textContent = `Shared Breakthrough Stones (${totalStones})`;

  document.getElementById('inv-total-plaque').innerHTML =
    `<svg class="stone-ico" width="15" height="15" aria-hidden="true"><use href="#ico-stone"/></svg> TOTAL STONES: <b>${totalStones}</b>`;
  document.getElementById('inv-types-plaque').innerHTML =
    `<b>${String(ownedTypes).padStart(2, '0')}</b> / 13 TYPES`;

  document.querySelectorAll('[data-istyle]').forEach(b => {
    b.classList.toggle('active', b.dataset.istyle === invStyle);
  });

  const filteredSlots = STONE_SLOTS.filter(s => {
    if (invFilter === 'FUSIBLE') return !!(FUSION_RULES[s.rank] && s.count >= FUSION_RULES[s.rank].req && getFusionTargetSlot(s));
    if (invFilter === 'OWNED') return s.count > 0;
    if (invFilter === 'ALL') return true;
    return s.pos === invFilter;
  });

  let selSlot = STONE_SLOTS.find(s => s.key === selectedStoneKey) || STONE_SLOTS[9];
  if ((invFilter === 'OWNED' || invFilter === 'FUSIBLE') && !filteredSlots.includes(selSlot) && filteredSlots.length > 0) {
    selSlot = filteredSlots[0];
    selectedStoneKey = selSlot.key;
  }

  const tierTheme = `tier-theme-${selSlot.rank.toLowerCase()}`;
  const compat = getCompatibleAthletesForSlot(selSlot);
  const ownedCompatCount = compat.filter(c => c.owned).length;
  const rankDisplay = selSlot.rank === 'D' ? 'D-' : `${selSlot.rank}-RANK`;
  const stateHeadline = selSlot.count > 0
    ? (ownedCompatCount > 0 ? `READY FOR ${ownedCompatCount} OWNED ATHLETE` : `STORED · RECRUIT ${selSlot.key} ATHLETE`)
    : `0 IN BAG · OBTAIN VIA DUPLICATE SCOUT`;

  const sCnt = STONE_SLOTS.filter(s => s.rank === 'S').reduce((a, x) => a + x.count, 0);
  const aCnt = STONE_SLOTS.filter(s => s.rank === 'A').reduce((a, x) => a + x.count, 0);
  const bCnt = STONE_SLOTS.filter(s => s.rank === 'B').reduce((a, x) => a + x.count, 0);
  const cCnt = STONE_SLOTS.filter(s => s.rank === 'C').reduce((a, x) => a + x.count, 0);

  const emptyOwnedHtml = `
    <div class="inv-empty-box">
      <b>No Matching Stones Right Now</b>
      <p>Recruit duplicate athletes in Shop / Scouting or switch back to ALL (13) to inspect and test Stone Synthesis.</p>
      <button type="button" class="dlg-btn-gold fx-foil-wave" data-inv-reset-all="1">Show All 13 Stones</button>
    </div>
  `;

  const mount = document.getElementById('inventory-mount');

  if (invStyle === 'a') {
    // OPTION A (RECOMMENDED FOR FUSION): 4-Col Left Vault Matrix + Right Synthesis/Athletes Workbench
    mount.innerHTML = `
      <div class="ia-layout">
        <section class="ia-vault-panel" data-component-id="ui.list.collection" data-instance-id="inventory.list.2">
          ${buildInvFilterBarHtml(ownedTypes)}
          ${filteredSlots.length === 0 ? emptyOwnedHtml : `
            <div class="ia-grid">
              ${filteredSlots.map(s => buildStoneTileHtml(s, selSlot.key)).join('')}
            </div>
          `}
        </section>

        <aside class="ia-inspector-panel ${tierTheme}" data-component-id="ui.detail.summary" data-instance-id="inventory.detail.3">
          ${buildRightInspectorTabsAndContent(selSlot, compat, ownedCompatCount, rankDisplay)}
        </aside>
      </div>
    `;
  } else if (invStyle === 'c') {
    // OPTION C: 3 Position Tactical Lanes + Right Synthesis/Athletes Workbench
    const lanes = [
      ['WS', 'Wing Spiker', 'C → B → A → S Upgrade Chain'],
      ['MB', 'Middle Blocker', 'C → B → A → S Upgrade Chain'],
      ['S',  'Setter', 'C → B → A → S Upgrade Chain']
    ];
    mount.innerHTML = `
      <div class="ic-layout">
        <section class="ic-lanes-col" data-component-id="ui.list.collection" data-instance-id="inventory.list.2">
          ${lanes.map(([posCode, posTitle, posSub]) => {
            const rowSlots = STONE_SLOTS.filter(s => s.pos === posCode);
            const rowOwned = rowSlots.reduce((a, x) => a + x.count, 0);
            return `
              <div class="ic-lane">
                <div class="ic-lane-hdr">
                  <b>${posTitle}</b>
                  <small>[${posCode}] · ${rowOwned} OWNED</small>
                  <small style="color:#7F847E;margin-top:4px">${posSub}</small>
                </div>
                <div class="ic-lane-cards">
                  ${rowSlots.map(s => buildStoneTileHtml(s, selSlot.key)).join('')}
                </div>
              </div>
            `;
          }).join('')}
        </section>

        <aside class="ia-inspector-panel ${tierTheme}" data-component-id="ui.detail.summary" data-instance-id="inventory.detail.3">
          ${buildRightInspectorTabsAndContent(selSlot, compat, ownedCompatCount, rankDisplay)}
        </aside>
      </div>
    `;
  } else {
    // OPTION B: Center 3->1 Crystal Reactor Stage + Left Spec + Right Action + Bottom Deck
    const rule = FUSION_RULES[selSlot.rank];
    const dstSlot = getFusionTargetSlot(selSlot);
    const srcPal = TIER_PALETTE[selSlot.rank] || TIER_PALETTE.C;
    const dstPal = dstSlot ? (TIER_PALETTE[dstSlot.rank] || TIER_PALETTE.B) : srcPal;
    const lucky = luckyBonusByKey[selSlot.key] || 0;
    const finalRate = rule ? Math.min(100, rule.baseRate + lucky) : 0;

    const centerBHtml = (invTab === 'fusion' && rule && dstSlot) ? `
      <div class="ib-fusion-stage">
        <div class="ib-reactor-row">
          <div class="ib-tri-inputs" style="--src-col:${srcPal.col}">
            ${[1, 2, 3].map(n => `
              <div class="ib-mini-slot${selSlot.count >= n ? ' filled' : ''}">
                <svg aria-hidden="true"><use href="#ico-crystal-lg"/></svg>
                <span>${selSlot.count >= n ? '1/1' : '0/1'}</span>
              </div>
            `).join('')}
          </div>
          <div class="fuse-odds-bridge">
            <div class="fuse-rate-ring">
              <strong>${finalRate}%</strong>
              <small>SUCCESS</small>
            </div>
            ${lucky > 0 ? `<span class="fuse-bonus-pill">+${lucky}% Lucky</span>` : ''}
          </div>
          <div class="ib-crystal-orb" style="width:136px;height:136px;--tier-line:${dstPal.line};--tier-col:${dstPal.col}">
            <span class="ib-orb-glow"></span>
            <svg class="ib-crystal-svg" style="width:92px;height:92px" aria-hidden="true"><use href="#ico-crystal-lg"/></svg>
          </div>
        </div>
        <div class="ib-pedestal-plaque" style="--tier-line:${dstPal.line};--tier-col:${dstPal.col}">
          <strong>3× [${selSlot.key}] → 1× [${dstSlot.key}]</strong>
          <span>FAIL-SAFE: REFUNDS 1 STONE + +${rule.failBonus}% LUCKY RATE</span>
        </div>
      </div>
    ` : `
      <span class="ib-pedestal-wm">${selSlot.key.replace(/\s+/g, '')}</span>
      <div class="ib-crystal-orb">
        <span class="ib-orb-glow"></span>
        <svg class="ib-crystal-svg${selSlot.count > 0 ? '' : ' dim'}" aria-hidden="true"><use href="#ico-crystal-lg"/></svg>
      </div>
      <div class="ib-pedestal-plaque">
        <strong>Breakthrough Stone · ×${selSlot.count}</strong>
        <span>${stateHeadline}</span>
      </div>
    `;

    mount.innerHTML = `
      <div class="ib-layout ${tierTheme}">
        <div class="ib-stage-row">
          <aside class="ib-left-card">
            <div>
              <span class="ib-sec-kicker">SHARED MATERIAL SPEC</span>
              <h2 class="ib-left-title">[${selSlot.key}] Crystal</h2>
              <div class="rb-badges" style="margin-top:6px">
                <span class="rar-crest">${selSlot.rank === 'D' ? 'D-' : selSlot.rank}</span>
                <span class="pos-type-pill">${selSlot.posName.toUpperCase()}</span>
                <span class="pos-type-pill">×${selSlot.count} IN BAG</span>
              </div>
            </div>

            <div class="inv-mode-tabs" style="margin-bottom:0">
              <button type="button" class="inv-mtab fx-keycap${invTab === 'fusion' ? ' active' : ''}" data-itab="fusion">✦ Fusion Altar</button>
              <button type="button" class="inv-mtab fx-keycap${invTab === 'compat' ? ' active' : ''}" data-itab="compat">Inspect Only</button>
            </div>

            <div>
              <small style="display:block;font-size:9px;font-weight:800;letter-spacing:0.11em;color:#AEB2AC;margin-bottom:6px">OWNED STONES BY RARITY</small>
              <div class="ib-tier-summary">
                <div class="ib-tier-cell"><small style="color:#F0B64C">S-TIER</small><b>${sCnt}</b></div>
                <div class="ib-tier-cell"><small style="color:#63D297">A-TIER</small><b>${aCnt}</b></div>
                <div class="ib-tier-cell"><small style="color:#67B7E8">B-TIER</small><b>${bCnt}</b></div>
                <div class="ib-tier-cell"><small style="color:#A7B0BA">C-TIER</small><b>${cCnt}</b></div>
              </div>
            </div>
          </aside>

          <section class="ib-center-pedestal">
            ${centerBHtml}
          </section>

          <aside class="ib-right-card" data-component-id="ui.detail.summary" data-instance-id="inventory.detail.3">
            ${invTab === 'fusion' ? buildFusionWorkbenchHtml(selSlot) : `
              <div class="ib-right-hdr">
                <b>COMPATIBLE ATHLETES (${selSlot.key})</b>
                <span>${ownedCompatCount} / ${compat.length} OWNED</span>
              </div>
              ${buildCompatibleRowsHtml(selSlot)}
            `}
          </aside>
        </div>

        <section class="ib-deck-panel" data-component-id="ui.list.collection" data-instance-id="inventory.list.2">
          ${buildInvFilterBarHtml(ownedTypes)}
          ${filteredSlots.length === 0 ? emptyOwnedHtml : `
            <div class="ib-deck-scroll">
              ${filteredSlots.map(s => buildStoneTileHtml(s, selSlot.key)).join('')}
            </div>
          `}
        </section>
      </div>
    `;
  }

  // Bind Inventory & Fusion Events
  mount.querySelectorAll('[data-stone-pick]').forEach(btn => {
    btn.addEventListener('click', () => {
      selectedStoneKey = btn.dataset.stonePick;
      renderInventory();
    });
  });
  mount.querySelectorAll('[data-ifilter]').forEach(btn => {
    btn.addEventListener('click', () => {
      invFilter = btn.dataset.ifilter;
      renderInventory();
    });
  });
  mount.querySelectorAll('[data-itab]').forEach(btn => {
    btn.addEventListener('click', () => {
      invTab = btn.dataset.itab;
      renderInventory();
    });
  });
  mount.querySelectorAll('[data-fmode]').forEach(btn => {
    btn.addEventListener('click', () => {
      fuseRecipeMode = btn.dataset.fmode;
      renderInventory();
    });
  });
  mount.querySelectorAll('[data-tpos]').forEach(btn => {
    btn.addEventListener('click', () => {
      transmutePos = btn.dataset.tpos;
      renderInventory();
    });
  });
  mount.querySelectorAll('[data-inv-reset-all]').forEach(btn => {
    btn.addEventListener('click', () => {
      invFilter = 'ALL';
      renderInventory();
    });
  });
  mount.querySelectorAll('[data-pick-fusible]').forEach(btn => {
    btn.addEventListener('click', () => {
      selectedStoneKey = 'WS - C';
      renderInventory();
    });
  });
  const demoStonesBtn = document.getElementById('btn-demo-add-stones');
  if (demoStonesBtn) {
    demoStonesBtn.addEventListener('click', () => {
      selSlot.count += 3;
      walletGold += 500;
      lastFusionBanner = { tone: 'ok', text: `Added +3 [${selSlot.key}] Stones & +500 Gold for Fusion testing.` };
      renderInventory();
      renderRoster();
    });
  }
  const execFuseBtn = document.getElementById('btn-execute-fuse');
  if (execFuseBtn) {
    execFuseBtn.addEventListener('click', () => handleExecuteFusion(selSlot));
  }
  const goShopBtn = document.getElementById('btn-inv-go-shop');
  if (goShopBtn) goShopBtn.addEventListener('click', () => setMode('scouting'));
  mount.querySelectorAll('[data-inv-shop]').forEach(btn => {
    btn.addEventListener('click', () => setMode('scouting'));
  });
  mount.querySelectorAll('[data-compat-char]').forEach(btn => {
    btn.addEventListener('click', () => {
      const cid = btn.dataset.compatChar;
      const c = POOL_ATHLETES.find(x => x.id === cid);
      if (!c) return;
      if (c.owned) {
        rosterSelectedId = c.id;
        renderRoster();
        setMode('roster');
      } else {
        selectedCharId = c.id;
        renderScouting();
        setMode('scouting');
      }
    });
  });
}

// =========================================================================
// SHOP / SCOUTING RENDERER
// =========================================================================
function renderScouting() {
  const char = POOL_ATHLETES.find(c => c.id === selectedCharId) || POOL_ATHLETES[0];
  const ownedCount = POOL_ATHLETES.filter(c => c.owned).length;
  const totalStones = getTotalOwnedStones();

  document.getElementById('hud-diamonds').textContent = String(walletDiamonds);
  document.getElementById('scout-owned-Summary').innerHTML = `<b>${String(ownedCount).padStart(2, '0')}</b> / 18 OWNED`;

  const remPity = Math.max(1, PITY_CAP - pityCounter);
  document.getElementById('pity-headline').textContent = `${remPity} pulls until guaranteed S-Rank`;
  document.getElementById('pity-fraction').textContent = `${pityCounter} / ${PITY_CAP}`;
  document.getElementById('pity-fill').style.width = `${Math.min(100, Math.round((pityCounter / PITY_CAP) * 100))}%`;

  document.querySelectorAll('.ltab').forEach(b => {
    b.setAttribute('aria-selected', String(b.dataset.ltab === leftTab));
  });
  ['odds', 'pool', 'log'].forEach(k => {
    document.getElementById(`lpanel-${k}`).hidden = k !== leftTab;
  });
  document.getElementById('log-count').textContent = String(PULL_LOG.length);

  const filteredPool = POOL_ATHLETES.filter(c => posFilter === 'ALL' || c.pos === posFilter);
  document.getElementById('pool-scroll-list').innerHTML = filteredPool.map(c => `
    <button type="button" class="pool-item${c.id === char.id ? ' active' : ''}" data-pick-char="${c.id}">
      <span class="pi-rar">${c.rank}</span>
      <span class="pi-name">${c.name} ${c.jersey}</span>
      <span class="pi-pos">${c.pos}</span>
      <span class="pi-own${c.owned ? ' owned' : ''}">${c.owned ? 'OWNED' : 'NEW'}</span>
    </button>
  `).join('');
  document.querySelectorAll('[data-pick-char]').forEach(btn => {
    btn.addEventListener('click', () => {
      selectedCharId = btn.dataset.pickChar;
      renderScouting();
    });
  });

  document.getElementById('pull-log-list').innerHTML = PULL_LOG.slice(0, 10).map(entry => `
    <div class="log-entry rar-${entry.rank.toLowerCase()}">
      <span><b>#${entry.pullNo} · [${entry.rank}] ${entry.name}</b></span>
      <small>${entry.outcome}</small>
    </div>
  `).join('');

  const featuredList = POOL_ATHLETES.filter(c => c.featured);
  document.getElementById('feat-strip').innerHTML = featuredList.map(f => {
    const shortLabel = f.name.length <= 7 ? f.name : f.name.split(' ')[0];
    return `
      <button type="button" class="feat-card-mini fx-keycap" data-feat-id="${f.id}" aria-selected="${f.id === char.id}">
        <small>${f.rank} · ${f.pos}</small>
        <b>${shortLabel}</b>
      </button>
    `;
  }).join('');
  document.querySelectorAll('[data-feat-id]').forEach(btn => {
    btn.addEventListener('click', () => {
      selectedCharId = btn.dataset.featId;
      renderScouting();
    });
  });

  const haloColors = {
    S: 'rgba(240, 182, 76, 0.36)',
    A: 'rgba(99, 210, 151, 0.34)',
    B: 'rgba(103, 183, 232, 0.34)',
    C: 'rgba(167, 176, 186, 0.28)'
  };
  const tierHex = { S: '#F4C464', A: '#63D297', B: '#67B7E8', C: '#B4BCC4' };
  const col = tierHex[char.rank] || '#F4C464';
  const stageHalo = document.getElementById('stage-halo');
  if (stageHalo) stageHalo.style.background = `radial-gradient(circle, ${haloColors[char.rank] || haloColors.S} 0%, transparent 72%)`;
  const rarBox = document.getElementById('stage-rarity-box');
  if (rarBox) {
    rarBox.textContent = char.rank;
    rarBox.style.color = col;
    rarBox.style.borderColor = col;
  }

  document.getElementById('stage-watermark').textContent = char.jersey;
  document.getElementById('stage-tier-pill').textContent = `${char.rank}-RANK ${char.featured ? 'FEATURED' : 'POOL'} · ${char.rate}`;
  document.getElementById('stage-growth-pill').textContent = `POOL +${char.growth} PTS · STAT CAP 200`;
  document.getElementById('stage-sprite').src = char.sprite;
  document.getElementById('stage-name').textContent = `${char.name} ${char.jersey}`;
  document.getElementById('stage-role').textContent = `${char.posFull} · [${char.pos} - ${char.rank}]`;

  const ownTag = document.getElementById('stage-own-tag');
  ownTag.className = char.owned ? 'ped-own-tag owned' : 'ped-own-tag';
  ownTag.textContent = char.owned ? `OWNED · +1 [${char.pos}-${char.rank}]` : 'NEW ROSTER';

  document.getElementById('stage-stats').innerHTML = Object.entries(char.stats).map(([k, v]) => `
    <div class="st-cell"><small>${k}</small><b>${v}</b></div>
  `).join('');

  const clampedMs = Math.min(MILESTONE_CAP, milestonePulls);
  document.getElementById('ms-progress-txt').textContent = `${clampedMs} / ${MILESTONE_CAP}`;
  document.getElementById('ms-fill').style.width = `${Math.round((clampedMs / MILESTONE_CAP) * 100)}%`;
  const msBtn = document.getElementById('ms-claim-btn');
  if (milestoneClaimed) {
    msBtn.disabled = true;
    msBtn.className = 'ms-claim-btn';
    msBtn.textContent = '✓ Claimed';
  } else if (milestonePulls >= MILESTONE_CAP) {
    msBtn.disabled = false;
    msBtn.className = 'ms-claim-btn ready';
    msBtn.textContent = 'Claim Stone';
  } else {
    msBtn.disabled = true;
    msBtn.className = 'ms-claim-btn';
    msBtn.textContent = `${MILESTONE_CAP - milestonePulls} Left`;
  }

  document.getElementById('stone-bag-count').innerHTML = `Owned Stones: <b>${totalStones}</b>`;
  document.getElementById('scout-cost-bar').innerHTML =
    `1×: <b>${COST_ONE}</b> ${gemSvg(11)} &nbsp;|&nbsp; 10×: <b>${COST_TEN}</b> ${gemSvg(11)} &nbsp;|&nbsp; Wallet: <b>${walletDiamonds}</b> ${gemSvg(11)}`;

  document.getElementById('sc10-eyebrow').textContent = walletDiamonds >= COST_TEN
    ? 'A-RANK+ GUARANTEED · +10 PITY'
    : `PREVIEW 10× (WALLET HAS ${walletDiamonds}/10)`;
}

function drawOneFromPool(forceAPlus = false, forceS = false) {
  if (forceS || pityCounter + 1 >= PITY_CAP) {
    pityCounter = 0;
    return POOL_ATHLETES[Math.random() < 0.5 ? 0 : 1];
  }
  pityCounter++;
  const r = Math.random() * 100;
  if (r < 5) { pityCounter = 0; return POOL_ATHLETES[Math.random() < 0.5 ? 0 : 1]; }
  if (forceAPlus || r < 22) return POOL_ATHLETES[2 + Math.floor(Math.random() * 4)];
  if (r < 56) return POOL_ATHLETES[6 + Math.floor(Math.random() * 6)];
  return POOL_ATHLETES[12 + Math.floor(Math.random() * 6)];
}

function handleSingleScout() {
  if (walletDiamonds >= COST_ONE) walletDiamonds -= COST_ONE;
  milestonePulls++;
  const picked = drawOneFromPool(false, false);
  const wasOwned = picked.owned;
  if (!wasOwned) picked.owned = true;
  else addStoneByChar(picked, 1);

  const nextNo = (PULL_LOG[0]?.pullNo || 24) + 1;
  PULL_LOG.unshift({
    pullNo: nextNo,
    name: picked.name,
    rank: picked.rank,
    outcome: wasOwned ? `+1 [${picked.pos}-${picked.rank}] Stone` : 'NEW ROSTER'
  });

  document.getElementById('rev1-img').src = picked.sprite;
  document.getElementById('rev1-tier').textContent = wasOwned ? `${picked.rank}-RANK · DUPLICATE CONVERSION` : `${picked.rank}-RANK · NEW PLAYER!`;
  document.getElementById('rev1-name').textContent = `${picked.name} ${picked.jersey}`;
  document.getElementById('rev1-sub').textContent = `${picked.posFull} · POOL +${picked.growth} PTS`;
  document.getElementById('rev1-outcome').innerHTML = wasOwned
    ? `Already in Roster — granted <b>+1 [${picked.pos} - ${picked.rank}] Breakthrough Stone</b> into your Inventory Bag.`
    : `<b>Added to Club Roster!</b> Base stats: ATK ${picked.stats.ATK} · DEF ${picked.stats.DEF} · SPD ${picked.stats.SPD} · JMP ${picked.stats.JMP}.`;

  const eqBtn = document.getElementById('rev1-equip');
  eqBtn.disabled = false;
  eqBtn.innerHTML = `<span class="reticle-tl"></span><span class="reticle-br"></span><span>Equip</span>`;
  eqBtn.onclick = () => {
    equippedCharId = picked.id;
    eqBtn.innerHTML = `<span>✓ Equipped</span>`;
    eqBtn.disabled = true;
    renderRoster();
    renderArena();
  };
  selectedCharId = picked.id;
  renderScouting();
  renderRoster();
  renderInventory();
  renderArena();
  if (!rev1Dlg.open) rev1Dlg.showModal();
}

function handleTenScout() {
  if (walletDiamonds >= COST_TEN) walletDiamonds -= COST_TEN;
  milestonePulls += 10;

  const batch = [];
  let newCount = 0;
  let stoneCount = 0;
  for (let i = 0; i < 10; i++) {
    const picked = drawOneFromPool(i === 0, i === 4 && Math.random() < 0.5);
    const wasOwned = picked.owned;
    if (!wasOwned) { picked.owned = true; newCount++; }
    else { addStoneByChar(picked, 1); stoneCount++; }
    const nextNo = (PULL_LOG[0]?.pullNo || 24) + 1;
    PULL_LOG.unshift({
      pullNo: nextNo,
      name: picked.name,
      rank: picked.rank,
      outcome: wasOwned ? `+1 [${picked.pos}-${picked.rank}] Stone` : 'NEW ROSTER'
    });
    batch.push({ picked, wasOwned });
  }

  document.getElementById('rev10-new-pill').textContent = `NEW: ${newCount} ATHLETES`;
  document.getElementById('rev10-stone-pill').textContent = `STONES: +${stoneCount}`;
  document.getElementById('rev10-agg-stones').textContent =
    `Total Breakthrough Stones in Vault: ${getTotalOwnedStones()} (Duplicates auto-converted by Position & Rarity)`;

  document.getElementById('rev10-grid').innerHTML = batch.map(({ picked, wasOwned }) => `
    <div class="rev10-card r-${picked.rank.toLowerCase()}">
      <small>${wasOwned ? `+1 [${picked.pos}-${picked.rank}]` : `${picked.rank}-RANK · NEW`}</small>
      <img src="${picked.sprite}" alt="${picked.name}">
      <b>${picked.name}</b>
    </div>
  `).join('');

  renderScouting();
  renderRoster();
  renderInventory();
  renderArena();
  if (!rev10Dlg.open) rev10Dlg.showModal();
}

// =========================================================================
// PLAYERS / ROSTER MANAGEMENT (CONSOLIDATED INLINE UPGRADE & BREAKTHROUGH)
// =========================================================================
const CHAR_TRAITS = {
  sato: { cm: 195, reach: 352, role1v1: 'POWER ACE', icon: '⚡', title: 'Thunder Charge', desc: 'Steep high-velocity downward spike above 80% jump apex.' },
  hren: { cm: 186, reach: 334, role1v1: 'TEMPO SPECIALIST', icon: '✦', title: 'Quick-Tempo Toss', desc: 'Pinpoint self-toss & fast strike control at peak jump.' },
  hoshino: { cm: 182, reach: 326, role1v1: 'SPIN SERVER', icon: '◎', title: 'Float Spin Serve', desc: 'Deceptive serve trajectory and fast court coverage.' },
  kuroda: { cm: 198, reach: 346, role1v1: 'IRON WALL', icon: '▣', title: 'Iron Wall Read', desc: 'High net defense ceiling with rapid floor recovery.' },
  takeda: { cm: 189, reach: 338, role1v1: 'SKY JUMPER', icon: '▲', title: 'Boom Jump Drive', desc: 'Explosive vertical takeoff granting high spike contact.' },
  yamamoto: { cm: 196, reach: 342, role1v1: 'NET GUARDIAN', icon: '▣', title: 'Heavy Block Seal', desc: 'High defensive reach against sharp downward spikes.' },
  tanaka: { cm: 184, reach: 330, role1v1: 'ALL-ROUNDER', icon: '★', title: 'Clutch Duelist', desc: 'Balanced 1v1 receive stability and reliable attack serve.' }
};

function getCharTrait(c) {
  if (CHAR_TRAITS[c.id]) return CHAR_TRAITS[c.id];
  if (c.pos === 'MB') return { cm: 193, reach: 334, role1v1: 'DEFENSE ANCHOR', icon: '▣', title: 'Net Front Guard', desc: 'Solid front-court timing and strong dig resilience.' };
  if (c.pos === 'S') return { cm: 180, reach: 318, role1v1: 'AGILE TECHNICIAN', icon: '✦', title: 'Quick Footwork', desc: 'High movement speed to chase deep baseline shots.' };
  return { cm: 185, reach: 326, role1v1: 'WING STRIKER', icon: '▲', title: 'Baseline Striker', desc: 'Consistent spike approach and deep attack serves.' };
}

function buildRosterStatRows(sel, eq) {
  const isEq = sel.id === eq.id && sel.owned;
  return ['ATK', 'DEF', 'SPD', 'JMP'].map(k => {
    const val = sel.stats[k];
    const diff = val - eq.stats[k];
    let deltaHtml = '';
    if (isEq) deltaHtml = `<span class="r-delta eq">Equipped</span>`;
    else if (diff > 0) deltaHtml = `<span class="r-delta pos">+${diff}</span>`;
    else if (diff < 0) deltaHtml = `<span class="r-delta neg">${diff}</span>`;
    else deltaHtml = `<span class="r-delta eq">±0</span>`;
    const pct = Math.min(100, Math.round((val / 200) * 100));
    const fillCls = !sel.owned ? ' locked-fill' : '';
    return `
      <div class="r-stat-row">
        <div class="r-stat-hdr">
          <small>${k}</small>
          <span class="r-stat-val"><b>${val}</b>${deltaHtml}</span>
        </div>
        <div class="r-bar-track"><i class="r-bar-fill${fillCls}" style="width:${pct}%"></i></div>
      </div>
    `;
  }).join('');
}

function buildPoolRingHtml(sel) {
  const usedPts = sel.owned ? Math.max(0, sel.growth - sel.remPool) : 0;
  const isMax = sel.owned && usedPts >= sel.growth;
  const ratio = Math.min(1, usedPts / sel.growth);
  const r = 24;
  const circ = +(2 * Math.PI * r).toFixed(2);
  const offset = +(circ * (1 - ratio)).toFixed(2);
  const centerMain = isMax ? 'MAX' : `+${usedPts}`;
  const centerSub = isMax ? `${sel.growth}/${sel.growth}` : `/ ${sel.growth}`;
  const captionTxt = isMax ? 'POOL MAX' : 'UPGRADE POOL';

  return `
    <div class="r-pool-ring-cluster${isMax ? ' is-max' : ''}" title="Upgraded Points: ${usedPts} / ${sel.growth} (Stat Cap 200)">
      <div class="r-ring-wrap">
        <svg class="r-ring-svg" viewBox="0 0 60 60" aria-hidden="true">
          <circle class="r-ring-bg" cx="30" cy="30" r="${r}"></circle>
          <circle class="r-ring-fg" cx="30" cy="30" r="${r}" stroke-dasharray="${circ}" stroke-dashoffset="${offset}"></circle>
        </svg>
        <div class="r-ring-center">
          <b>${centerMain}</b>
          <small>${centerSub}</small>
        </div>
      </div>
      <span class="r-pool-caption">${captionTxt}</span>
    </div>
  `;
}

function buildRosterCardHtml(c, selId, eqId) {
  const isSel = c.id === selId;
  const isEq = c.owned && c.id === eqId;
  const rarCls = `rar-${c.rank.toLowerCase()}`;
  const stateCls = isEq ? 'st-eq' : (c.owned ? 'st-own' : 'st-lck');
  const stateTxt = isEq
    ? `Equipped · Lv.${c.lv}`
    : (c.owned ? `Owned · Lv.${c.lv}${c.bt > 0 ? ' · +' + c.bt : ''}` : `Locked · ${c.pos}`);
  const rightBadge = c.owned
    ? (isEq ? `<span class="bt-tag star-eq">★</span>` : (c.bt > 0 ? `<span class="bt-tag">+${c.bt}</span>` : ''))
    : `<svg class="rcard-lock" width="13" height="13" aria-hidden="true"><use href="#ico-lock"/></svg>`;

  return `
    <button type="button" class="rcard fx-keycap${isSel ? ' is-selected' : ''}${isEq ? ' is-equipped' : ''}${!c.owned ? ' is-locked' : ''}" data-roster-pick="${c.id}">
      <div class="rcard-top">
        <span class="rcard-rar ${rarCls}">${c.rank}</span>
        ${rightBadge}
      </div>
      <div class="rcard-fig">
        <span class="rcard-halo"></span>
        <img class="${c.owned ? '' : 'sprite-locked'}" src="${c.sprite}" alt="${c.name}">
      </div>
      <div class="rcard-foot">
        <b>${c.name} ${c.jersey}</b>
        <small class="${stateCls}">${stateTxt}</small>
      </div>
    </button>
  `;
}

function buildRosterFiltersHtml() {
  const ownedTotal = POOL_ATHLETES.filter(c => c.owned).length;
  const chips = [
    ['ALL', `ALL (18)`],
    ['OWNED', `OWNED (${ownedTotal})`],
    ['WS', 'WS (6)'],
    ['MB', 'MB (6)'],
    ['S', 'SET (6)']
  ];
  const sortLabels = { rarity: 'Rarity S → C', level: 'Level ↓', ovr: 'OVR ↓' };
  return `
    <div class="r-filter-bar">
      <div class="r-filter-chips" role="group" aria-label="Filter roster">
        ${chips.map(([k, lbl]) => `<button type="button" class="rf-chip fx-keycap${rosterFilter === k ? ' active' : ''}" data-rfilter="${k}">${lbl}</button>`).join('')}
      </div>
      <button type="button" class="r-sort-btn fx-keycap" id="btn-roster-sort" title="Tap to cycle sort order">
        <i>⇅</i>
        <span>Sorted: ${sortLabels[rosterSort] || sortLabels.rarity}</span>
      </button>
    </div>
  `;
}

function buildRosterCtasHtml(sel, isEq) {
  const slot = getStoneSlotForChar(sel);
  const canBt = sel.owned && slot && slot.count > 0 && sel.bt < 5;
  const canTrain = sel.owned && sel.remPool > 0;

  const eqDisabled = isEq ? 'disabled' : '';
  const eqSmall = isEq ? 'ACTIVE LINEUP' : (sel.owned ? 'SET AS STARTER' : 'UNOWNED ATHLETE');
  const eqStrong = isEq ? 'Equipped ✓' : (sel.owned ? 'Equip Player' : 'Scout in Shop');

  let upgSmall = 'RECRUIT TO UNLOCK';
  let upgStrong = 'Go to Shop →';
  let upgCls = 'r-btn-upgrade shop-mode fx-aura-pulse warm-aura';

  if (sel.owned) {
    if (canTrain) {
      upgSmall = `TRAIN +10 PTS · 120 GOLD`;
      upgStrong = 'Upgrade +10 →';
      upgCls = 'r-btn-upgrade fx-foil-wave';
    } else if (canBt) {
      upgSmall = `CONSUME 1× [${slot.key}] STONE`;
      upgStrong = `Breakthrough +${sel.bt + 1} →`;
      upgCls = 'r-btn-upgrade bt-ready fx-foil-wave';
    } else {
      upgSmall = sel.bt >= 5 ? 'MAX POOL & +5 TIER' : `NEED [${slot.key}] STONE`;
      upgStrong = sel.bt >= 5 ? 'Fully Maxed ✓' : 'Stone Vault ›';
      upgCls = 'r-btn-upgrade shop-mode fx-aura-pulse mint-aura';
    }
  }

  return `
    <div class="r-cta-pair">
      <button type="button" class="r-btn-equip fx-corner-reticle" id="btn-roster-equip" ${eqDisabled} data-component-id="ui.action.primary" data-instance-id="roster.primary.3">
        <span class="reticle-tl" aria-hidden="true"></span>
        <span class="reticle-br" aria-hidden="true"></span>
        <small>${eqSmall}</small>
        <strong>${eqStrong}</strong>
      </button>
      <button type="button" class="${upgCls}" id="btn-roster-upgrade" data-component-id="ui.action.secondary" data-instance-id="roster.other.4">
        <small>${upgSmall}</small>
        <strong>${upgStrong}</strong>
      </button>
    </div>
  `;
}

function renderRoster() {
  const eq = POOL_ATHLETES.find(c => c.id === equippedCharId) || POOL_ATHLETES[6];
  const sel = POOL_ATHLETES.find(c => c.id === rosterSelectedId) || eq;
  const isEq = sel.owned && sel.id === eq.id;
  const ownedCount = POOL_ATHLETES.filter(c => c.owned).length;
  const totalStones = getTotalOwnedStones();
  const selSlot = getStoneSlotForChar(sel);
  const selStoneQty = selSlot ? selSlot.count : 0;

  const homeEqName = document.getElementById('home-eq-name');
  const homeEqMeta = document.getElementById('home-eq-meta');
  const homeWatermark = document.querySelector('.home-court-watermark');
  if (homeEqName) homeEqName.textContent = eq.name;
  if (homeEqMeta) homeEqMeta.innerHTML = `${eq.jersey} &nbsp;/&nbsp; ${eq.posFull.split(' (')[0]} &nbsp;/&nbsp; LV ${eq.lv} &nbsp;/&nbsp; EQUIPPED`;
  if (homeWatermark) homeWatermark.textContent = eq.jersey.replace('#', '');
  const homeHeroImg = document.querySelector('.home-athlete');
  if (homeHeroImg) homeHeroImg.src = eq.sprite;

  document.getElementById('roster-owned-summary').innerHTML = `<b>${String(ownedCount).padStart(2, '0')}</b> / 18 OWNED`;
  document.getElementById('roster-stone-bag-btn').textContent = `Stone Bag (${totalStones}) ›`;

  const topOwnedSlots = STONE_SLOTS.filter(s => s.count > 0).slice(0, 3);
  const chipsHtml = topOwnedSlots.length > 0
    ? topOwnedSlots.map(s => `<span class="mat-chip mc-${s.rank.toLowerCase()}">${s.key.replace(/\s+/g, '')} ×${s.count}</span>`).join('')
    : `<span class="mat-chip mc-c">0 Owned</span>`;

  document.getElementById('roster-mat-strip').innerHTML =
    `<svg class="stone-ico" width="15" height="15" aria-hidden="true"><use href="#ico-stone"/></svg>` +
    `<span class="mat-lbl">Shared Stones:</span>` + chipsHtml;

  document.querySelectorAll('[data-rstyle]').forEach(b => {
    b.classList.toggle('active', b.dataset.rstyle === rosterStyle);
  });

  const rarityOrder = { S: 0, A: 1, B: 2, C: 3 };
  const filtered = POOL_ATHLETES.filter(c => {
    if (rosterFilter === 'OWNED') return c.owned;
    if (rosterFilter === 'ALL') return true;
    return c.pos === rosterFilter;
  }).sort((a, b) => {
    if (rosterSort === 'level') {
      const la = a.owned ? a.lv : 0;
      const lb = b.owned ? b.lv : 0;
      if (lb !== la) return lb - la;
    } else if (rosterSort === 'ovr') {
      const oa = a.stats.ATK + a.stats.DEF + a.stats.SPD + a.stats.JMP;
      const ob = b.stats.ATK + b.stats.DEF + b.stats.SPD + b.stats.JMP;
      if (ob !== oa) return ob - oa;
    }
    return rarityOrder[a.rank] - rarityOrder[b.rank];
  });

  const rarCls = `rar-${sel.rank.toLowerCase()}`;
  const tierThemeCls = `tier-theme-${sel.rank.toLowerCase()}`;
  const posTypePillHtml = `<span class="pos-type-pill">${sel.pos} · ${sel.rank}-TIER</span>`;
  const stateTagHtml = isEq
    ? `<span class="state-tag eq">EQUIPPED</span>`
    : (sel.owned ? `<span class="state-tag own">OWNED</span>` : `<span class="state-tag lck">LOCKED</span>`);
  const btTagHtml = sel.owned && sel.bt > 0 ? `<span class="bt-tag">+${sel.bt}</span>` : '';
  const subRoleTxt = sel.owned
    ? `LV.${String(sel.lv).padStart(2, '0')} · VS ${eq.name.toUpperCase()}`
    : `BASE PREVIEW · RECRUIT IN SHOP`;
  const poolRingHtml = buildPoolRingHtml(sel);
  const ovr = Math.round((sel.stats.ATK + sel.stats.DEF + sel.stats.SPD + sel.stats.JMP) / 4);
  const trait = getCharTrait(sel);
  const btVal = sel.owned ? (sel.bt || 0) : 0;
  const btPipsHtml = [1, 2, 3, 4, 5].map(n => `<i class="r-bt-pip${n <= btVal ? ' on' : ''}"></i>`).join('');

  const traitSectionHtml = `
    <div class="r-trait-section">
      <div class="r-bio-court-row">
        <div class="r-phys-chips">
          <span>OVR<b>${ovr}</b></span>
          <span>HT<b>${trait.cm}cm</b></span>
          <span>REACH<b>${trait.reach}cm</b></span>
        </div>
        <span class="r-duel-role-tag">${trait.role1v1}</span>
      </div>
      <div class="r-trait-card">
        <span class="r-trait-ico" aria-hidden="true">${trait.icon}</span>
        <div class="r-trait-copy">
          <b>${trait.title}</b>
          <small>${trait.desc}</small>
        </div>
      </div>
    </div>
  `;

  const stoneBoxHtml = `
    <div class="r-stone-box">
      <div class="r-stone-left">
        <svg class="stone-ico" width="16" height="16" aria-hidden="true"><use href="#ico-stone"/></svg>
        <div>
          <small>SHARED BREAKTHROUGH STONE</small>
          <b>[${sel.pos} – ${sel.rank}] Material · ${selStoneQty} Owned</b>
        </div>
      </div>
      <div class="r-bt-pips-col">
        <span class="r-bt-pips" aria-hidden="true">${btPipsHtml}</span>
        <span class="r-stone-tier">Tier +${btVal} / 5</span>
      </div>
    </div>
  `;

  const scoutMoreTileHtml = filtered.length <= 6 ? `
    <button type="button" class="rcard-scout-more fx-keycap" id="btn-deck-scout-more">
      <strong>+ Scout Talent</strong>
      <small>Recruit new S–C athletes in Shop ›</small>
    </button>
  ` : '';

  const mount = document.getElementById('roster-mount');
  if (rosterStyle === 'a') {
    mount.innerHTML = `
      <div class="ra-layout">
        <article class="ra-dossier ${tierThemeCls}" data-component-id="ui.detail.summary" data-instance-id="roster.detail.2">
          <div class="ra-dossier-body">
            <div class="ra-stage-box">
              <span class="ra-wm">${sel.jersey}</span>
              <span class="ra-halo"></span>
              <img class="${sel.owned ? '' : 'sprite-locked'}" src="${sel.sprite}" alt="${sel.name}">
              <span class="ra-pos-cap">${sel.posFull}</span>
            </div>
            <div class="ra-spec-col">
              <div class="r-name-pool-row">
                <div class="r-name-left">
                  <div class="ra-badge-strip" style="margin-bottom:4px">
                    <span class="rar-crest ${rarCls}">${sel.rank}</span>
                    ${posTypePillHtml}
                    ${stateTagHtml}
                    ${btTagHtml}
                  </div>
                  <div class="ra-title-block">
                    <h2>${sel.name} ${sel.jersey}</h2>
                    <p>${subRoleTxt}</p>
                  </div>
                </div>
                ${poolRingHtml}
              </div>
              <div class="r-stat-list">${buildRosterStatRows(sel, eq)}</div>
              ${stoneBoxHtml}
            </div>
          </div>
          ${buildRosterCtasHtml(sel, isEq)}
        </article>

        <section class="ra-vault" data-component-id="ui.list.collection" data-instance-id="roster.list.1">
          ${buildRosterFiltersHtml()}
          <div class="ra-grid">
            ${filtered.map(c => buildRosterCardHtml(c, sel.id, eq.id)).join('')}
            ${scoutMoreTileHtml}
          </div>
        </section>
      </div>
    `;
  } else {
    mount.innerHTML = `
      <div class="rb-layout">
        <article class="rb-sideline ${tierThemeCls}" data-component-id="ui.detail.summary" data-instance-id="roster.detail.2">
          <div class="rb-bio-col">
            <div class="r-name-pool-row">
              <div class="rb-bio-top r-name-left">
                <small>${subRoleTxt}</small>
                <h2>${sel.name} ${sel.jersey}</h2>
                <div class="rb-badges">
                  <span class="rar-crest ${rarCls}">${sel.rank}</span>
                  ${posTypePillHtml}
                  ${stateTagHtml}
                  ${btTagHtml}
                </div>
              </div>
              ${poolRingHtml}
            </div>
            ${traitSectionHtml}
            ${stoneBoxHtml}
          </div>

          <div class="rb-center-fig">
            <span class="rb-center-wm">${sel.jersey}</span>
            <span class="rb-stage-glow"></span>
            <span class="rb-floor-shadow"></span>
            <img class="${sel.owned ? '' : 'sprite-locked'}" src="${sel.sprite}" alt="${sel.name}">
          </div>

          <div class="rb-stats-col">
            <div class="r-stat-list">${buildRosterStatRows(sel, eq)}</div>
            ${buildRosterCtasHtml(sel, isEq)}
          </div>
        </article>

        <section class="rb-deck-panel" data-component-id="ui.list.collection" data-instance-id="roster.list.1">
          ${buildRosterFiltersHtml()}
          <div class="rb-deck-scroll">
            ${filtered.map(c => buildRosterCardHtml(c, sel.id, eq.id)).join('')}
            ${scoutMoreTileHtml}
          </div>
        </section>
      </div>
    `;
  }

  mount.querySelectorAll('[data-roster-pick]').forEach(btn => {
    btn.addEventListener('click', () => {
      rosterSelectedId = btn.dataset.rosterPick;
      renderRoster();
    });
  });
  mount.querySelectorAll('[data-rfilter]').forEach(btn => {
    btn.addEventListener('click', () => {
      rosterFilter = btn.dataset.rfilter;
      renderRoster();
    });
  });
  const sortBtn = document.getElementById('btn-roster-sort');
  if (sortBtn) {
    sortBtn.addEventListener('click', () => {
      const order = ['rarity', 'level', 'ovr'];
      rosterSort = order[(order.indexOf(rosterSort) + 1) % order.length];
      renderRoster();
    });
  }
  const scoutMoreBtn = document.getElementById('btn-deck-scout-more');
  if (scoutMoreBtn) scoutMoreBtn.addEventListener('click', () => setMode('scouting'));

  document.getElementById('btn-roster-equip').addEventListener('click', () => {
    if (!sel.owned) {
      selectedCharId = sel.id;
      renderScouting();
      setMode('scouting');
      return;
    }
    equippedCharId = sel.id;
    renderRoster();
    renderArena();
  });

  // Consolidated Inline Stat Upgrade (+10) & Breakthrough (+1) inside Player Management!
  document.getElementById('btn-roster-upgrade').addEventListener('click', () => {
    if (!sel.owned) {
      selectedCharId = sel.id;
      renderScouting();
      setMode('scouting');
      return;
    }
    const slot = getStoneSlotForChar(sel);
    if (sel.remPool > 0) {
      const step = Math.min(10, sel.remPool);
      sel.remPool -= step;
      sel.lv += 1;
      const keys = ['ATK', 'DEF', 'SPD', 'JMP'];
      keys.forEach((k, idx) => { sel.stats[k] = Math.min(200, sel.stats[k] + (idx < 2 ? 3 : 2)); });
      walletGold = Math.max(0, walletGold - 120);
      document.getElementById('hud-gold').textContent = walletGold.toLocaleString();
      renderRoster();
      renderArena();
      return;
    }
    if (slot && slot.count > 0 && sel.bt < 5) {
      slot.count -= 1;
      sel.bt += 1;
      sel.stats.ATK = Math.min(200, sel.stats.ATK + 2);
      sel.stats.JMP = Math.min(200, sel.stats.JMP + 2);
      sel.stats.DEF = Math.min(200, sel.stats.DEF + 1);
      renderRoster();
      renderInventory();
      renderArena();
      openNotice(
        'BREAKTHROUGH COMPLETE!',
        `${sel.name} reached Tier +${sel.bt}/5`,
        `Consumed 1× [${slot.key}] Stone · Permanent bonus stats applied (+2 ATK, +2 JMP, +1 DEF).`
      );
      return;
    }
    if (slot) selectedStoneKey = slot.key;
    renderInventory();
    setMode('inventory');
  });
}

// =========================================================================
// PVP ARENA RENDERER
// =========================================================================
function renderArena() {
  const eq = POOL_ATHLETES.find(c => c.id === equippedCharId) || POOL_ATHLETES[6];
  const rival = RIVALS[selectedRivalIdx];
  const pot = selectedStake * 2;
  const shortfall = Math.max(0, selectedStake - walletDiamonds);
  const canAfford = shortfall === 0;

  const chName = document.getElementById('challenger-name');
  const chMeta = document.getElementById('challenger-meta');
  const chSprite = document.getElementById('challenger-sprite');
  if (chName) chName.textContent = eq.name;
  if (chMeta) chMeta.textContent = `${eq.jersey} ${eq.posFull.split(' (')[0]} · LV ${eq.lv}`;
  if (chSprite) chSprite.src = eq.sprite;

  document.getElementById('arena-rival-counter').innerHTML = `CONTENDER <b>0${rival.index}</b> / 04`;
  document.getElementById('rival-name').innerHTML = rival.displayName;
  document.getElementById('rival-jersey').textContent = rival.jersey;
  document.getElementById('rival-threat').textContent = isRolling ? 'ROLLING DRAW...' : rival.threat;
  document.getElementById('rival-meta').textContent = `${rival.roleShort} · ${rival.rating.toLocaleString()} MMR`;
  document.getElementById('rival-sprite').src = rival.sprite;

  document.getElementById('tug-bars').innerHTML = ['ATK', 'DEF', 'SPD', 'JMP'].map(k => {
    const lv = eq.stats[k];
    const rv = rival.stats[k];
    const lPct = Math.min(100, Math.round((lv / 140) * 100));
    const rPct = Math.min(100, Math.round((rv / 140) * 100));
    return `
      <div class="tug-row">
        <span class="tug-val-l">${lv}</span>
        <span class="tug-bar-l"><i style="width:${lPct}%"></i></span>
        <span class="tug-lbl">${k}</span>
        <span class="tug-bar-r"><i style="width:${rPct}%"></i></span>
        <span class="tug-val-r">${rv}</span>
      </div>
    `;
  }).join('');

  document.querySelectorAll('.wager-placard').forEach(c => {
    const v = Number(c.dataset.stake);
    c.setAttribute('aria-checked', String(v === selectedStake));
    c.classList.toggle('over', v > walletDiamonds);
  });

  document.getElementById('confirm-wager-btn').disabled = isRolling || !canAfford;
  document.getElementById('enter-arena').disabled = isRolling || !canAfford;

  const eligEl = document.getElementById('arena-elig-inline');
  eligEl.classList.toggle('warn', !canAfford);
  eligEl.innerHTML = canAfford
    ? `✓ ELIGIBLE · WALLET <b>${walletDiamonds}</b> ${gemSvg(12)}`
    : `⚠ NEED +${shortfall} ${gemSvg(12)}`;

  document.getElementById('desk-wallet-line').innerHTML = canAfford
    ? `Entry: <b>${selectedStake}</b> ${gemSvg(11)} &nbsp;·&nbsp; Wallet: <b>${walletDiamonds}</b> ${gemSvg(11)}`
    : `Short by <b>${shortfall}</b> ${gemSvg(11)} (Wallet: ${walletDiamonds} ${gemSvg(11)})`;
  document.getElementById('arena-cta-eyebrow').innerHTML = `STAKE ${selectedStake} ${gemSvg(11)} · WIN ${pot} ${gemSvg(11)} POT`;
  document.getElementById('arena-cta-label').textContent = canAfford ? 'Enter Arena' : 'Need Diamonds';
}

document.getElementById('confirm-wager-btn').addEventListener('click', () => {
  if (isRolling || selectedStake > walletDiamonds) return;
  isRolling = true;
  document.getElementById('fc-right').classList.add('is-rolling');
  renderArena();
  const candidates = [0, 1, 2, 3].filter(i => i !== selectedRivalIdx);
  const finalIdx = candidates[Math.floor(Math.random() * candidates.length)];
  const delays = [60, 70, 85, 100, 120, 145, 180, 220, 270];
  let s = 0;
  function step() {
    if (s < delays.length) {
      selectedRivalIdx = (selectedRivalIdx + 1) % RIVALS.length;
      renderArena();
      setTimeout(step, delays[s++]);
    } else {
      selectedRivalIdx = finalIdx;
      isRolling = false;
      document.getElementById('fc-right').classList.remove('is-rolling');
      renderArena();
    }
  }
  step();
});

// =========================================================================
// REDESIGNED PVE CAMPAIGN TOUR (OPTION C LOCKED: 4x2 GRID, ??? FOG, RIVAL BOX)
// =========================================================================
const CAMPAIGN_STAGES = [
  { num: 1, code: 'STAGE 01', title: 'Schoolyard Warmup', venue: 'SCHOOL GYM', env: 'gym', diff: 'EASY', diffCls: 'd-easy', diffBars: 1, unlocked: true, stars: 3, gemClaimed: true, gold: 120, exp: 80, boss: { name: 'Club Spiker', jersey: '#12', rank: 'C', pos: 'WS', role: 'WING SPIKER', heightCm: 181, reachCm: 308, upgRatio: 0.24, upgLabel: 'LOW TIER', upgPts: '+24 / 100 PTS', bt: 0, sprite: 'assets/char_idle.png', trait: 'Basic High-Toss Swing — Predictable cross-court spike timing ideal for block practice.', stats: { ATK: 72, DEF: 68, SPD: 74, JMP: 80 } } },
  { num: 2, code: 'STAGE 02', title: 'Setter Rhythm Drill', venue: 'SCHOOL GYM', env: 'gym', diff: 'EASY', diffCls: 'd-easy', diffBars: 1, unlocked: true, stars: 3, gemClaimed: true, gold: 150, exp: 100, boss: { name: 'Minato Yu', jersey: '#05', rank: 'B', pos: 'SET', role: 'SETTER', heightCm: 180, reachCm: 312, upgRatio: 0.40, upgLabel: 'LIGHT TUNE', upgPts: '+64 / 160 PTS', bt: 0, sprite: 'assets/char_serve.png', trait: 'Float Serve Placement — Targets back-court seams to test early bump control.', stats: { ATK: 76, DEF: 84, SPD: 94, JMP: 88 } } },
  { num: 3, code: 'STAGE 03', title: 'District Block Wall', venue: 'SCHOOL GYM', env: 'gym', diff: 'NORMAL', diffCls: 'd-norm', diffBars: 2, unlocked: true, stars: 2, gemClaimed: false, gold: 200, exp: 130, boss: { name: 'Kuroda Ren', jersey: '#03', rank: 'A', pos: 'MB', role: 'MIDDLE BLOCKER', heightCm: 198, reachCm: 338, upgRatio: 0.64, upgLabel: 'MID TUNE', upgPts: '+140 / 220 PTS', bt: 1, sprite: 'assets/opponent.png', trait: 'Iron Wall Read-Block — High jump reach seals low-arc spikes at the net.', stats: { ATK: 90, DEF: 118, SPD: 86, JMP: 116 } } },
  { num: 4, code: 'STAGE 04', title: 'Sky Jumper Qualifier', venue: 'SCHOOL GYM', env: 'gym', diff: 'NORMAL', diffCls: 'd-norm', diffBars: 2, unlocked: true, stars: 0, gemClaimed: false, gold: 240, exp: 160, boss: { name: 'Takeda Shun', jersey: '#08', rank: 'A', pos: 'WS', role: 'WING SPIKER', heightCm: 189, reachCm: 334, upgRatio: 0.78, upgLabel: 'HIGH TUNE', upgPts: '+172 / 220 PTS', bt: 2, sprite: 'assets/char_jump.png', trait: 'Delayed Hang-Time Strike — Holds apex at 80% jump gate before whipping sharp angles.', stats: { ATK: 102, DEF: 92, SPD: 100, JMP: 114 } } },
  { num: 5, code: 'STAGE 05', title: 'Pinch Serve Storm', venue: 'FLOODLIGHT ARENA', env: 'stadium', diff: 'HARD', diffCls: 'd-hard', diffBars: 3, unlocked: false, stars: 0, gemClaimed: false, gold: 300, exp: 200, boss: { name: 'Hoshino Kai', jersey: '#11', rank: 'A', pos: 'SET', role: 'PINCH SERVER', heightCm: 182, reachCm: 320, upgRatio: 0.85, upgLabel: 'HEAVY TUNE', upgPts: '+188 / 220 PTS', bt: 3, sprite: 'assets/char_serve.png', trait: 'Jump Attack Serve — Heavy top-spin serve forcing deep reception.', stats: { ATK: 106, DEF: 94, SPD: 112, JMP: 110 } } },
  { num: 6, code: 'STAGE 06', title: 'Iron Fortress Semifinal', venue: 'FLOODLIGHT ARENA', env: 'stadium', diff: 'HARD', diffCls: 'd-hard', diffBars: 3, unlocked: false, stars: 0, gemClaimed: false, gold: 360, exp: 240, boss: { name: 'D. Yamamoto', jersey: '#04', rank: 'A', pos: 'MB', role: 'MIDDLE BLOCKER', heightCm: 196, reachCm: 340, upgRatio: 0.90, upgLabel: 'ELITE TUNE', upgPts: '+198 / 220 PTS', bt: 3, sprite: 'assets/opponent.png', trait: 'Fortress Counter-Seal — Instant block recovery and heavy overpower deflections.', stats: { ATK: 100, DEF: 126, SPD: 92, JMP: 120 } } },
  { num: 7, code: 'STAGE 07', title: 'Quick-Tempo Prodigy', venue: 'FLOODLIGHT ARENA', env: 'stadium', diff: 'BOSS', diffCls: 'd-boss', diffBars: 4, unlocked: false, stars: 0, gemClaimed: false, gold: 440, exp: 300, boss: { name: 'H. Ren', jersey: '#02', rank: 'S', pos: 'SET', role: 'ACE SETTER', heightCm: 186, reachCm: 332, upgRatio: 0.95, upgLabel: 'NEAR MAX', upgPts: '+285 / 300 PTS', bt: 4, sprite: 'assets/char_jump.png', trait: 'Zero-Tempo Feint & Dump — Mixes sudden second-touch dumps with rapid counter-sets.', stats: { ATK: 114, DEF: 110, SPD: 124, JMP: 120 } } },
  { num: 8, code: 'STAGE 08', title: 'World Ace Grand Final', venue: 'FLOODLIGHT ARENA', env: 'stadium', diff: 'BOSS', diffCls: 'd-boss', diffBars: 4, unlocked: false, stars: 0, gemClaimed: false, gold: 600, exp: 420, boss: { name: 'Ryuji Sato', jersey: '#01', rank: 'S', pos: 'WS', role: 'WORLD-CLASS ACE', heightCm: 195, reachCm: 352, upgRatio: 1.0, upgLabel: 'MAX TUNE', upgPts: 'MAX (+300 PTS)', bt: 5, sprite: 'assets/char_spike_strong.png', trait: 'Meteor Over-Block Cannon — Full jump-serve pressure and 352 cm steep-angle spikes.', stats: { ATK: 128, DEF: 106, SPD: 114, JMP: 132 } } }
];

function getOppTierVars(rank, unlocked) {
  if (!unlocked) {
    return '--opp-col:#8A919A;--opp-soft:rgba(255,255,255,0.05);--opp-line:rgba(255,255,255,0.16);';
  }
  const map = {
    S: '--opp-col:#F0B64C;--opp-soft:rgba(240,182,76,0.14);--opp-line:rgba(240,182,76,0.52);',
    A: '--opp-col:#63D297;--opp-soft:rgba(99,210,151,0.13);--opp-line:rgba(99,210,151,0.48);',
    B: '--opp-col:#67B7E8;--opp-soft:rgba(103,183,232,0.13);--opp-line:rgba(103,183,232,0.48);',
    C: '--opp-col:#A7B0BA;--opp-soft:rgba(167,176,186,0.12);--opp-line:rgba(167,176,186,0.42);'
  };
  return map[rank] || map.C;
}

function renderStarIcons(stars) {
  return `<span class="c-stars" aria-label="${stars} of 3 stars">` +
    [1, 2, 3].map(n => `<i style="font-style:normal" class="${n <= stars ? 'c-star-on' : 'c-star-off'}">★</i>`).join('') +
    `</span>`;
}

function buildStageCardHtml(st, idx) {
  const isSel = idx === selectedStageIdx;
  if (!st.unlocked) {
    return `
      <button type="button" class="st-card fx-keycap is-locked${isSel ? ' is-selected' : ''}" data-stage-pick="${idx}" aria-label="${st.code} Undiscovered Stage">
        <div class="st-card-top">
          <span class="st-code">${st.code}</span>
          <svg width="13" height="13" class="rcard-lock" aria-hidden="true"><use href="#ico-lock"/></svg>
        </div>
        <div class="st-mid">
          <div class="st-title">???</div>
          <div class="st-rival-chip">
            <span class="st-rival-avt">?</span>
            <span class="st-rival-txt">??? · ???</span>
          </div>
        </div>
        <div class="st-meta">
          <span class="c-diff-pill d-myst" style="padding:1.5px 6px;font-size:8.5px">???</span>
          <span class="st-myst-rew">???</span>
        </div>
      </button>
    `;
  }

  const gemNote = st.gemClaimed
    ? `<span class="st-gem-done">✓ 3★ Done</span>`
    : `<span class="st-gem-bonus">+1 ${gemSvg(10)}</span>`;
  return `
    <button type="button" class="st-card fx-keycap${isSel ? ' is-selected' : ''}" data-stage-pick="${idx}">
      <div class="st-card-top">
        <span class="st-code">${st.code}</span>
        ${renderStarIcons(st.stars)}
      </div>
      <div class="st-mid">
        <div class="st-title">${st.title}</div>
        <div class="st-rival-chip">
          <span class="st-rival-avt"><img src="${st.boss.sprite}" alt="${st.boss.name}"></span>
          <span class="st-rival-txt">${st.boss.name} · ${st.boss.pos}</span>
        </div>
      </div>
      <div class="st-meta">
        <span class="c-diff-pill ${st.diffCls}" style="padding:1.5px 6px;font-size:8.5px">${st.diff}</span>
        ${gemNote}
      </div>
    </button>
  `;
}

function buildOpponentSquareCardHtml(st) {
  const unlocked = st.unlocked;
  const b = st.boss;
  const tierVars = getOppTierVars(b.rank, unlocked);
  const r = 17;
  const circ = +(2 * Math.PI * r).toFixed(2);
  const ratio = unlocked ? b.upgRatio : 0;
  const offset = +(circ * (1 - ratio)).toFixed(2);

  const btPips = [1, 2, 3, 4, 5].map(n =>
    `<i class="opp-bt-pip${unlocked && n <= b.bt ? ' on' : ''}"></i>`
  ).join('');

  return `
    <div class="opp-square-card${unlocked ? '' : ' is-myst'}" style="${tierVars}">
      <div class="opp-sq-top">
        <span class="opp-pos-tag">${unlocked ? `${b.pos} · ${b.rank}` : 'POS · ???'}</span>
        <span class="opp-ht-tag">${unlocked ? `${b.heightCm} cm` : '??? cm'}</span>
      </div>

      <div class="opp-sq-mid">
        <div class="opp-sq-avt">
          <img class="${unlocked ? '' : 'sprite-locked'}" src="${b.sprite}" alt="${unlocked ? b.name : 'Undiscovered rival'}">
          ${unlocked
            ? `<span class="opp-avt-rank">${b.rank}</span>`
            : `<span class="opp-myst-q">?</span>`}
        </div>

        <div class="opp-sq-gauges">
          <div class="opp-sym-ring-row" title="${unlocked ? 'Symbolic Upgrade Level at Stage Difficulty' : 'Unknown Upgrade Level'}">
            <div class="opp-sym-ring">
              <svg class="ring-arc-svg" viewBox="0 0 42 42" aria-hidden="true">
                <circle class="opp-sym-bg" cx="21" cy="21" r="${r}" ${unlocked ? '' : 'stroke-dasharray="3 3"'}></circle>
                <circle class="opp-sym-fg" cx="21" cy="21" r="${r}" stroke-dasharray="${circ}" stroke-dashoffset="${offset}"></circle>
              </svg>
              <span class="opp-sym-ico" aria-hidden="true">
                ${unlocked
                  ? `<svg width="14" height="14" viewBox="0 0 24 24" fill="none"><path d="M12 5L18 11H14.2V18.5H9.8V11H6L12 5Z" fill="currentColor"/></svg>`
                  : `<b style="font-size:12px;color:#8A919A">?</b>`}
              </span>
            </div>
            <div class="opp-sym-lbl">
              <small>${unlocked ? 'UPGRADE' : 'UPG · ???'}</small>
            </div>
          </div>

          <div class="opp-sq-bt" title="${unlocked ? `Breakthrough Tier +${b.bt}` : 'Unknown Breakthrough'}">
            <small>${unlocked ? `BT +${b.bt}` : 'BT ???'}</small>
            <span class="opp-bt-pips">${btPips}</span>
          </div>
        </div>
      </div>

      <div class="opp-sq-name">${unlocked ? `${b.name} ${b.jersey}` : '???'}</div>

      <button type="button" class="opp-sq-detail-btn fx-corner-reticle" id="btn-opp-detail" ${unlocked ? '' : 'disabled'}>
        <span class="reticle-tl" aria-hidden="true"></span>
        <span class="reticle-br" aria-hidden="true"></span>
        <span>${unlocked ? 'Stat Details ›' : 'Details · ???'}</span>
      </button>
    </div>
  `;
}

function buildOptionCDossierHtml(st) {
  const unlocked = st.unlocked;
  const s1 = unlocked && st.stars >= 1;
  const s2 = unlocked && st.stars >= 2;
  const s3 = unlocked && st.stars >= 3;

  const diffBarsHtml = [1, 2, 3, 4].map(n =>
    `<i class="c-diff-bar${unlocked && n <= st.diffBars ? ` on ${st.diffCls}` : ''}"></i>`
  ).join('');

  return `
    <div class="cc-brief-top">
      <div class="cc-stage-meta-col">
        <div class="cc-stage-eyebrow${unlocked ? '' : ' is-myst'}">
          <span>${st.code} · ${unlocked ? st.venue : '???'}</span>
          ${unlocked ? renderStarIcons(st.stars) : `<span class="c-myst-stars">? ? ?</span>`}
        </div>

        <h2 class="cc-stage-title${unlocked ? '' : ' is-myst'}">${unlocked ? st.title : '???'}</h2>

        <div class="c-diff-field">
          <div class="c-diff-label-grp">
            <small>DIFFICULTY</small>
            <span class="c-diff-bars" aria-hidden="true">${diffBarsHtml}</span>
          </div>
          <span class="c-diff-pill ${unlocked ? st.diffCls : 'd-myst'}">${unlocked ? st.diff : '???'}</span>
        </div>

        <div class="cc-venue-subline">
          ${unlocked
            ? `1V1 FIRST TO 11 PTS · RECORD: ${st.stars} / 3 ★`
            : `UNDISCOVERED STAGE · CLEAR STAGE 0${st.num - 1} FIRST`}
        </div>
      </div>

      ${buildOpponentSquareCardHtml(st)}
    </div>

    <div class="cc-rules-hdr">
      <span>3-STAR MATCH OBJECTIVES</span>
      <span>${unlocked ? 'STAGE REWARDS' : '???'}</span>
    </div>

    <div class="c-rule-list">
      <div class="c-rule-row${s1 ? ' earned' : ''}">
        <div class="c-rule-left">
          <b>★☆☆ &nbsp;${unlocked ? 'Win 1v1 Match (First to 11 Pts)' : '???'}</b>
          <small>${unlocked ? 'Standard match victory reward' : '???'}</small>
        </div>
        <span class="c-reward-pill">${unlocked ? `+${st.gold} <svg class="coin-ico" width="12" height="12"><use href="#ico-coin"/></svg>` : '???'}</span>
      </div>

      <div class="c-rule-row${s2 ? ' earned' : ''}">
        <div class="c-rule-left">
          <b>★★☆ &nbsp;${unlocked ? 'Win &amp; Concede ≤ 6 Pts (11 : 6)' : '???'}</b>
          <small>${unlocked ? 'Dominant defense &amp; serve control' : '???'}</small>
        </div>
        <span class="c-reward-pill">${unlocked ? `+${st.exp} EXP` : '???'}</span>
      </div>

      <div class="c-rule-row${unlocked ? ' gem-row' : ''}${s3 ? ' earned' : ''}">
        <div class="c-rule-left">
          <b>★★★ &nbsp;${unlocked ? 'Win &amp; Concede ≤ 3 Pts (11 : 3)' : '???'}</b>
          <small>${unlocked ? (st.gemClaimed ? 'First-time 3★ bonus claimed' : 'First-time 3★ clear bonus') : '???'}</small>
        </div>
        <span class="c-reward-pill${unlocked && st.gemClaimed ? ' claimed' : ''}">${unlocked ? (st.gemClaimed ? '✓ Claimed' : `+1 ${gemSvg(11)}`) : '???'}</span>
      </div>
    </div>

    <button type="button" class="c-start-cta fx-foil-wave" id="btn-start-campaign" style="height:54px" ${unlocked ? '' : 'disabled'}>
      <span>
        <small>${unlocked ? `1V1 FIRST TO 11 PTS · ${st.venue} · ${st.diff}` : `UNDISCOVERED FIXTURE · ???`}</small>
        <strong>${unlocked ? `Start ${st.code}` : '??? · Stage Locked'}</strong>
      </span>
      <span class="plaque-medallion"><span class="medallion-arrow">${unlocked ? '→' : '🔒'}</span></span>
    </button>
  `;
}

function openOpponentDetailsModal(st) {
  if (!st || !st.unlocked || !oppDetailDlg) return;
  const b = st.boss;
  const tierVars = getOppTierVars(b.rank, true);
  const eq = POOL_ATHLETES.find(a => a.id === equippedCharId) || POOL_ATHLETES[0];
  const eqStats = eq.stats || { ATK: 100, DEF: 100, SPD: 100, JMP: 100 };

  const statRows = ['ATK', 'DEF', 'SPD', 'JMP'].map(k => {
    const val = b.stats[k];
    const diff = val - (eqStats[k] || 100);
    const dCls = diff > 0 ? 'pos' : (diff < 0 ? 'neg' : 'eq');
    const dTxt = diff > 0 ? `+${diff} vs You` : (diff < 0 ? `${diff} vs You` : `= Tied`);
    const pct = Math.min(100, Math.round((val / 160) * 100));
    return `
      <div class="r-stat-row">
        <div class="r-stat-hdr">
          <small>${k}</small>
          <span class="r-stat-val">${val} <em class="r-delta ${dCls}" style="font-style:normal">${dTxt}</em></span>
        </div>
        <div class="r-bar-track"><span class="r-bar-fill" style="width:${pct}%"></span></div>
      </div>
    `;
  }).join('');

  const btPips = [1, 2, 3, 4, 5].map(n =>
    `<i class="opp-bt-pip${n <= b.bt ? ' on' : ''}" style="width:11px;height:5px"></i>`
  ).join('');

  document.getElementById('opp-detail-mount').innerHTML = `
    <div class="opp-dlg-grid" style="${tierVars}">
      <div class="opp-dlg-left">
        <div style="width:100%;display:flex;justify-content:space-between;align-items:center">
          <span class="opp-pos-tag">${b.pos} · ${b.rank}-RANK</span>
          <span class="c-diff-pill ${st.diffCls}">${st.diff}</span>
        </div>
        <img class="opp-dlg-sprite" src="${b.sprite}" alt="${b.name}">
        <div>
          <small style="font-size:9px;font-weight:800;letter-spacing:0.11em;color:#AEB2AC;display:block">${st.code} RIVAL</small>
          <strong style="font-family:var(--font-display);font-size:21px;color:#F8F5EE">${b.name} ${b.jersey}</strong>
        </div>
        <div class="opp-dlg-phys">
          <div>HEIGHT<b>${b.heightCm} cm</b></div>
          <div>REACH<b>${b.reachCm} cm</b></div>
        </div>
      </div>

      <div class="opp-dlg-right">
        <div style="display:flex;justify-content:space-between;align-items:flex-start;gap:10px">
          <div>
            <small class="dlg-eyebrow">STAGE OPPONENT STAT DETAILS</small>
            <h2 style="margin:2px 0 0;font-size:22px">${b.role} · Full Attributes</h2>
          </div>
          <span style="font-size:10px;font-weight:700;color:#9BA09A">vs Equipped: <b style="color:#EAE7DF">${eq.name}</b></span>
        </div>

        <div class="opp-dlg-prog-strip">
          <div class="opp-dlg-prog-box">
            <small>DIFFICULTY UPGRADE POOL</small>
            <b>${b.upgPts} (${Math.round(b.upgRatio * 100)}%)</b>
          </div>
          <div class="opp-dlg-prog-box">
            <small>BREAKTHROUGH TIER</small>
            <div style="display:flex;align-items:center;justify-content:space-between;gap:6px;margin-top:2px">
              <b style="margin:0">BT +${b.bt} / 5</b>
              <span class="opp-bt-pips">${btPips}</span>
            </div>
          </div>
        </div>

        <div class="r-stat-list" style="padding:0;gap:5px">
          ${statRows}
        </div>

        <div class="r-trait-card" style="--tier-col:var(--opp-col);--tier-soft:var(--opp-soft);--tier-line:var(--opp-line)">
          <span class="r-trait-ico">★</span>
          <div class="r-trait-copy">
            <b>AI Matchup Pattern</b>
            <small>${b.trait}</small>
          </div>
        </div>

        <div class="dlg-actions" style="margin-top:2px">
          <button type="button" class="dlg-btn-sec fx-keycap" id="opp-detail-close">Close</button>
          <button type="button" class="dlg-btn-gold fx-foil-wave" id="opp-detail-start">Start ${st.code} →</button>
        </div>
      </div>
    </div>
  `;

  document.getElementById('opp-detail-close').addEventListener('click', () => oppDetailDlg.close());
  document.getElementById('opp-detail-start').addEventListener('click', () => {
    oppDetailDlg.close();
    openNotice('PVE MATCH ENTRY', `Entering ${st.code}: ${st.title}`, `1v1 First to 11 Pts against ${b.name} (${st.venue} · ${st.diff}). Prototype stops at match launch.`);
  });

  if (!oppDetailDlg.open) oppDetailDlg.showModal();
}

function buildBossStageHtml(st) {
  const unlocked = st.unlocked;
  const rarCls = `rar-${st.boss.rank.toLowerCase()}`;
  return `
    <div class="c-boss-stage">
      <span class="c-boss-wm">0${st.num}</span>
      <span class="c-boss-halo"></span>
      <img class="c-boss-sprite${unlocked ? '' : ' sprite-locked'}" src="${st.boss.sprite}" alt="${unlocked ? st.boss.name : 'Undiscovered'}">
      <div class="c-boss-plate">
        <div class="c-boss-hdr">
          <div style="display:flex;align-items:center;gap:8px">
            <span class="rar-crest ${unlocked ? rarCls : ''}" style="width:26px;height:26px;font-size:14px">${unlocked ? st.boss.rank : '?'}</span>
            <div>
              <small style="display:block;font-size:8.5px;font-weight:800;letter-spacing:0.11em;color:#AEB2AC">OPPONENT · ${unlocked ? st.boss.role : '???'}</small>
              <b>${unlocked ? `${st.boss.name} ${st.boss.jersey}` : '???'}</b>
            </div>
          </div>
          <span class="c-diff-pill ${unlocked ? st.diffCls : 'd-myst'}">${unlocked ? st.diff : '???'}</span>
        </div>
        <div class="c-boss-stats">
          <span>ATK<i>${unlocked ? st.boss.stats.ATK : '???'}</i></span>
          <span>DEF<i>${unlocked ? st.boss.stats.DEF : '???'}</i></span>
          <span>SPD<i>${unlocked ? st.boss.stats.SPD : '???'}</i></span>
          <span>JMP<i>${unlocked ? st.boss.stats.JMP : '???'}</i></span>
        </div>
      </div>
    </div>
  `;
}

function buildBriefingBodyHtml(st) {
  return buildOptionCDossierHtml(st);
}

function renderCampaign() {
  const st = CAMPAIGN_STAGES[selectedStageIdx] || CAMPAIGN_STAGES[2];
  const totalStars = CAMPAIGN_STAGES.reduce((acc, x) => acc + x.stars, 0);

  const atmo = document.getElementById('campaign-atmo-bg');
  if (atmo) atmo.classList.toggle('stadium-env', st.unlocked && st.env === 'stadium');

  document.getElementById('camp-venue-plaque').innerHTML = `VENUE: <b>${st.unlocked ? st.venue : '???'}</b>`;
  document.getElementById('camp-stars-plaque').innerHTML = `<b>${String(totalStars).padStart(2, '0')}</b> / 24 ★`;

  document.querySelectorAll('[data-cstyle]').forEach(b => {
    b.classList.toggle('active', b.dataset.cstyle === campStyle);
  });

  const mount = document.getElementById('campaign-mount');
  if (!mount) return;

  if (campStyle === 'a') {
    mount.innerHTML = `
      <div class="ca-layout">
        <div class="ca-upper">
          <aside class="cc-dossier-panel">
            ${buildOptionCDossierHtml(st)}
          </aside>
          ${buildBossStageHtml(st)}
        </div>
        <section class="ca-rail-panel">
          <div class="ca-rail-scroll">
            ${CAMPAIGN_STAGES.map((item, i) => buildStageCardHtml(item, i)).join('')}
          </div>
        </section>
      </div>
    `;
  } else if (campStyle === 'b') {
    mount.innerHTML = `
      <div class="cb-layout">
        <aside class="cb-ladder-panel">
          <div style="display:flex;justify-content:space-between;align-items:center;margin-bottom:8px;flex-shrink:0">
            <b style="font-size:11.5px;letter-spacing:0.1em;color:#EAE7DF">CHAMPIONSHIP LADDER (8)</b>
            <span style="font-size:10.5px;font-weight:800;color:#84E0B0">4 / 8 OPEN</span>
          </div>
          <div class="cb-ladder-scroll">
            ${CAMPAIGN_STAGES.map((item, i) => `
              <button type="button" class="cb-ladder-row fx-keycap${i === selectedStageIdx ? ' is-selected' : ''}${!item.unlocked ? ' is-locked' : ''}" data-stage-pick="${i}">
                <span class="cb-num">0${item.num}</span>
                <div style="flex:1;min-width:0">
                  <b style="display:block;font-size:12.5px;color:#F6F3EC;white-space:nowrap;overflow:hidden;text-overflow:ellipsis">${item.unlocked ? item.title : '???'}</b>
                  <small style="display:block;font-size:10px;color:#9BA09A;margin-top:1px">${item.unlocked ? `vs ${item.boss.name} · ${item.diff}` : '??? · ???'}</small>
                </div>
                ${item.unlocked ? renderStarIcons(item.stars) : `<svg width="13" height="13" class="rcard-lock" aria-hidden="true"><use href="#ico-lock"/></svg>`}
              </button>
            `).join('')}
          </div>
        </aside>

        ${buildBossStageHtml(st)}

        <aside class="cc-dossier-panel">
          ${buildOptionCDossierHtml(st)}
        </aside>
      </div>
    `;
  } else {
    // OPTION C (LOCKED DEFAULT): 4x2 8-Stage Grid + Right Dossier (Difficulty + Square Opponent Card)
    mount.innerHTML = `
      <div class="cc-layout">
        <section class="cc-grid-panel">
          <div style="display:flex;justify-content:space-between;align-items:center;margin-bottom:9px;flex-shrink:0">
            <b style="font-size:12px;letter-spacing:0.09em;color:#EAE7DF">1V1 TOUR FIXTURES · 4×2 STAGE GRID</b>
            <span style="font-size:11px;font-weight:800;color:#84E0B0">04 OPEN · 04 ???</span>
          </div>
          <div class="cc-grid">
            ${CAMPAIGN_STAGES.map((item, i) => buildStageCardHtml(item, i)).join('')}
          </div>
        </section>

        <aside class="cc-dossier-panel">
          ${buildOptionCDossierHtml(st)}
        </aside>
      </div>
    `;
  }

  mount.querySelectorAll('[data-stage-pick]').forEach(btn => {
    btn.addEventListener('click', () => {
      selectedStageIdx = Number(btn.dataset.stagePick);
      renderCampaign();
    });
  });

  const detailBtn = document.getElementById('btn-opp-detail');
  if (detailBtn) {
    detailBtn.addEventListener('click', () => openOpponentDetailsModal(st));
  }

  const startBtn = document.getElementById('btn-start-campaign');
  if (startBtn) {
    startBtn.addEventListener('click', () => {
      if (!st.unlocked) return;
      launchMatchPreview('pve', st);
    });
  }
}

// =========================================================================
// NAVIGATION, MODALS & FULLSCREEN WIRING
// =========================================================================
function setMode(mode) {
  activeMode = mode;
  const map = {
    match: 'screen-match',
    inventory: 'screen-inventory',
    roster: 'screen-roster',
    scouting: 'screen-scouting',
    arena: 'screen-arena',
    home: 'screen-home',
    campaign: 'screen-campaign'
  };
  for (const [k, id] of Object.entries(map)) {
    const el = document.getElementById(id);
    if (el) el.hidden = k !== mode;
  }
  document.body.classList.toggle('in-match-mode', mode === 'match');
  document.querySelectorAll('.insp-tabs button').forEach(b => b.setAttribute('aria-selected', String(b.dataset.mode === mode)));
  document.querySelectorAll('[data-quick-scene]').forEach(b => b.classList.toggle('active', b.dataset.quickScene === mode));
  document.getElementById('insp-rstyles').hidden = mode !== 'roster';
  document.getElementById('insp-istyles').hidden = mode !== 'inventory';
  document.getElementById('insp-cstyles').hidden = mode !== 'campaign';
  const tagMap = {
    match: 'IN-MATCH GAMEPLAY HUD · PAUSE · RESULT & SYSTEM POPUPS',
    campaign: 'PVE CAMPAIGN · OPTION C (APPROVED)',
    inventory: 'INVENTORY · LAYOUT C (3-ROLE MULTI-FUSION — APPROVED)',
    home: 'MAIN MENU · NIGHT TICKET (APPROVED)',
    arena: 'PVP ARENA · 1V1 FIGHT-CARD (APPROVED)',
    scouting: 'SHOP / SCOUTING · SPOTLIGHT CONSOLE (APPROVED)',
    roster: 'PLAYER MANAGEMENT · INLINE UPGRADE & BT (APPROVED)'
  };
  document.getElementById('insp-screen-tag').textContent = tagMap[mode] || 'NIGHT TICKET';
  applyResponsiveStageScale();
}

function openNotice(eyebrow, title, body) {
  dlgSecondary.hidden = true;
  document.getElementById('dlg-eyebrow').textContent = eyebrow;
  document.getElementById('dlg-title').textContent = title;
  document.getElementById('dlg-body').textContent = body;
  if (!feedbackDlg.open) feedbackDlg.showModal();
}

function addDemoDiamonds() {
  walletDiamonds += 10;
  renderScouting();
  renderArena();
  renderInventory();
}

document.getElementById('demo-topup-btn').addEventListener('click', addDemoDiamonds);
document.getElementById('quick-topup-btn').addEventListener('click', () => {
  addDemoDiamonds();
  if (scenesDlg.open) scenesDlg.close();
});

document.querySelectorAll('.ltab').forEach(b => {
  b.addEventListener('click', () => { leftTab = b.dataset.ltab; renderScouting(); });
});
document.querySelectorAll('.pos-chip').forEach(b => {
  b.addEventListener('click', () => {
    document.querySelectorAll('.pos-chip').forEach(x => x.classList.remove('active'));
    b.classList.add('active');
    posFilter = b.dataset.pos;
    renderScouting();
  });
});

document.getElementById('ms-claim-btn').addEventListener('click', () => {
  if (milestonePulls >= MILESTONE_CAP && !milestoneClaimed) {
    milestoneClaimed = true;
    const wsA = STONE_SLOTS.find(s => s.key === 'WS - A');
    if (wsA) wsA.count += 1;
    renderScouting();
    renderRoster();
    renderInventory();
    openNotice('MILESTONE CLAIMED', '+1 [WS - A] Breakthrough Stone', 'Added directly into your Inventory Stone Vault.');
  }
});

document.getElementById('btn-recruit-1').addEventListener('click', handleSingleScout);
document.getElementById('btn-recruit-10').addEventListener('click', handleTenScout);
document.getElementById('rev1-close').addEventListener('click', () => rev1Dlg.close());
document.getElementById('rev1-again').addEventListener('click', handleSingleScout);
document.getElementById('rev10-close').addEventListener('click', () => rev10Dlg.close());
document.getElementById('rev10-again').addEventListener('click', handleTenScout);

// Route all Bag / Stone Bag buttons directly to the new Inventory Bag scene!
function openStoneBagScene(preferKey) {
  if (preferKey) selectedStoneKey = preferKey;
  renderInventory();
  setMode('inventory');
}
document.getElementById('hud-bag').addEventListener('click', () => openStoneBagScene());
document.getElementById('home-bag-row').addEventListener('click', () => openStoneBagScene());
document.getElementById('open-stone-bag-btn').addEventListener('click', () => openStoneBagScene());
document.getElementById('roster-stone-bag-btn').addEventListener('click', () => {
  const sel = POOL_ATHLETES.find(c => c.id === rosterSelectedId);
  openStoneBagScene(sel ? `${sel.pos} - ${sel.rank}` : null);
});
document.getElementById('rev10-open-bag').addEventListener('click', () => {
  rev10Dlg.close();
  openStoneBagScene();
});

document.querySelectorAll('.insp-tabs button').forEach(b => b.addEventListener('click', () => setMode(b.dataset.mode)));
document.querySelectorAll('.wager-placard').forEach(c => c.addEventListener('click', () => { selectedStake = Number(c.dataset.stake); renderArena(); }));
document.getElementById('enter-arena').addEventListener('click', () => {
  if (walletDiamonds < selectedStake) {
    openSharedOverlay('warn-gem');
    return;
  }
  launchMatchPreview('pvp');
});

document.querySelectorAll('[data-rstyle]').forEach(b => {
  b.addEventListener('click', () => {
    rosterStyle = b.dataset.rstyle;
    renderRoster();
  });
});
document.querySelectorAll('[data-istyle]').forEach(b => {
  b.addEventListener('click', () => {
    invStyle = b.dataset.istyle;
    renderInventory();
  });
});
document.querySelectorAll('[data-cstyle]').forEach(b => {
  b.addEventListener('click', () => {
    campStyle = b.dataset.cstyle;
    renderCampaign();
  });
});

document.querySelectorAll('.js-go-home').forEach(b => b.addEventListener('click', () => setMode('home')));
document.getElementById('go-campaign').addEventListener('click', () => setMode('campaign'));
document.getElementById('go-arena').addEventListener('click', () => setMode('arena'));
document.getElementById('go-scouting').addEventListener('click', () => setMode('scouting'));
document.getElementById('go-roster').addEventListener('click', () => setMode('roster'));

document.querySelectorAll('.insp-sizes button[data-vp]').forEach(btn => {
  btn.addEventListener('click', () => {
    document.querySelectorAll('.insp-sizes button[data-vp]').forEach(b => b.classList.remove('active'));
    btn.classList.add('active');
    const root = document.getElementById('game-root');
    if (btn.dataset.vp === 'fill') {
      root.classList.remove('fixed-vp');
      root.style.width = '';
      root.style.height = '';
    } else {
      const [w, h] = btn.dataset.vp.split('x').map(Number);
      root.classList.add('fixed-vp');
      root.style.width = `${w}px`;
      root.style.height = `${h}px`;
    }
    applyResponsiveStageScale();
  });
});

function setCleanMode(clean) {
  document.body.classList.toggle('clean-mode', clean);
  document.body.classList.toggle('force-inspector', !clean);
  document.getElementById('restore-inspector').hidden = true;
  applyResponsiveStageScale();
}

document.getElementById('btn-clean').addEventListener('click', toggleTrueFullscreen);
document.getElementById('hud-fullscreen-btn').addEventListener('click', toggleTrueFullscreen);
document.getElementById('portrait-fs-pill').addEventListener('click', toggleTrueFullscreen);
document.getElementById('restore-inspector').addEventListener('click', () => setCleanMode(false));

document.getElementById('hud-scenes-btn').addEventListener('click', () => {
  if (!scenesDlg.open) scenesDlg.showModal();
});
document.querySelectorAll('[data-quick-scene]').forEach(btn => {
  btn.addEventListener('click', () => {
    setMode(btn.dataset.quickScene);
    if (scenesDlg.open) scenesDlg.close();
  });
});
document.getElementById('quick-toggle-insp').addEventListener('click', () => {
  if (scenesDlg.open) scenesDlg.close();
  const isClean = document.body.classList.contains('clean-mode') || document.body.classList.contains('stage-scaled-active');
  setCleanMode(!isClean);
});
document.getElementById('scenes-close').addEventListener('click', () => scenesDlg.close());

document.getElementById('home-athlete-btn').addEventListener('click', () => {
  rosterSelectedId = equippedCharId;
  renderRoster();
  setMode('roster');
});
document.getElementById('hud-settings').addEventListener('click', () => settingsDlg.showModal());
document.getElementById('dlg-close').addEventListener('click', () => feedbackDlg.close());
document.getElementById('settings-cancel').addEventListener('click', () => settingsDlg.close());
document.getElementById('settings-save').addEventListener('click', () => settingsDlg.close());
document.getElementById('bgm-slider').addEventListener('input', e => { document.getElementById('bgm-val').textContent = `${e.target.value}%`; });
document.getElementById('sfx-slider').addEventListener('input', e => { document.getElementById('sfx-val').textContent = `${e.target.value}%`; });

if (params.get('hidepills') === '1') {
  document.body.classList.add('clean-mode-hide-pills');
}

renderRoster();
renderScouting();
renderArena();
renderInventory();
renderCampaign();
setMode(activeMode);
if (params.get('clean') === '1') setCleanMode(true);
applyResponsiveStageScale();
if (params.get('reveal') === '1') handleSingleScout();
if (params.get('reveal') === '10') handleTenScout();
if (params.get('oppdetail') === '1') openOpponentDetailsModal(CAMPAIGN_STAGES[selectedStageIdx] || CAMPAIGN_STAGES[2]);


// =========================================================================
// UNIVERSAL CLICKABLE TAP-RIPPLE + IN-MATCH HUD & ALL 07 SHARED POPUPS
// =========================================================================
const sharedOvDlg = document.getElementById('modal-shared-overlay');
let matchContext = { mode: 'pve', stageIdx: 2, spikeMode: 'MEDIUM', traceVisible: true, tick: 1842, hudScale: 100, moveStyle: 'split' };

// Pooled-style radial tap ripple on every interactive clickable element
document.addEventListener('pointerdown', e => {
  const target = e.target.closest('button:not(:disabled), [role="tab"], [role="radio"]');
  if (!target) return;
  const computed = window.getComputedStyle(target);
  if (computed.overflow === 'visible') {
    // Keep overflow clean only when safe; ripple still clips neatly inside buttons
  }
  const rect = target.getBoundingClientRect();
  if (!rect.width || !rect.height) return;
  const rip = document.createElement('span');
  rip.className = 'ui-tap-ripple';
  const scale = parseFloat(document.documentElement.style.getPropertyValue('--ui-scale')) || 1;
  rip.style.left = `${(e.clientX - rect.left) / scale}px`;
  rip.style.top = `${(e.clientY - rect.top) / scale}px`;
  target.appendChild(rip);
  setTimeout(() => rip.remove(), 360);
});

function launchMatchPreview(kind, stObj) {
  matchContext.mode = kind || 'pve';
  const eq = POOL_ATHLETES.find(a => a.id === equippedCharId) || POOL_ATHLETES[6];
  document.getElementById('m-sb-p1').textContent = eq.name.toUpperCase();
  document.getElementById('m-sb-p1-sub').textContent = `YOU · ${eq.pos} ${eq.jersey}`;

  if (kind === 'pvp') {
    const rv = RIVALS[selectedRivalIdx] || RIVALS[3];
    document.getElementById('m-sb-p2').textContent = rv.plainName.toUpperCase();
    document.getElementById('m-sb-p2-sub').textContent = `PVP STAKE ${selectedStake} ◆ · 1ST TO 11`;
  } else {
    const st = stObj || CAMPAIGN_STAGES[selectedStageIdx] || CAMPAIGN_STAGES[2];
    document.getElementById('m-sb-p2').textContent = st.boss.name.toUpperCase();
    document.getElementById('m-sb-p2-sub').textContent = `${st.code} · 1ST TO 11`;
  }
  setMode('match');
}

function animateButtonCooldown(overlayId, durationMs) {
  const el = document.getElementById(overlayId);
  if (!el) return;
  el.style.transition = 'none';
  el.style.height = '100%';
  requestAnimationFrame(() => {
    requestAnimationFrame(() => {
      el.style.transition = `height ${durationMs}ms linear`;
      el.style.height = '0%';
    });
  });
}

// Match HUD Interactive Controls
document.getElementById('btn-toggle-trace').addEventListener('click', () => {
  matchContext.traceVisible = !matchContext.traceVisible;
  const btn = document.getElementById('btn-toggle-trace');
  btn.classList.toggle('trace-muted', !matchContext.traceVisible);
  document.getElementById('m-trace-text').textContent = matchContext.traceVisible
    ? `[INPUT_TRACE] T:${matchContext.tick} · SPIKE_${matchContext.spikeMode.slice(0, 3)} · PRESSED`
    : `[INPUT_TRACE] HIDDEN (TAP TO SHOW)`;
});

document.querySelectorAll('[data-spike-mode]').forEach(btn => {
  btn.addEventListener('click', () => {
    matchContext.spikeMode = btn.dataset.spikeMode;
    document.querySelectorAll('[data-spike-mode]').forEach(b => b.classList.toggle('active', b === btn));
    const shortMap = { LIGHT: 'SPIKE LIGHT', MEDIUM: 'SPIKE MED', STRONG: 'SPIKE STRONG' };
    document.getElementById('m-spike-lbl').textContent = shortMap[matchContext.spikeMode] || 'SPIKE MED';
    matchContext.tick += 4;
    if (matchContext.traceVisible) {
      document.getElementById('m-trace-text').textContent = `[INPUT_TRACE] T:${matchContext.tick} · MODE_${matchContext.spikeMode} · SET`;
    }
  });
});

document.querySelectorAll('[data-sim-act]').forEach(btn => {
  btn.addEventListener('click', () => {
    const act = btn.dataset.simAct;
    matchContext.tick += 6;
    if (matchContext.traceVisible) {
      document.getElementById('m-trace-text').textContent = `[INPUT_TRACE] T:${matchContext.tick} · ${act} · PRESSED`;
    }
    if (act === 'BUMP_HOLD') {
      animateButtonCooldown('cd-bump', 300);
    } else if (act === 'SPIKE_STRIKE') {
      animateButtonCooldown('cd-spike', 450);
      const kmhMap = { LIGHT: 108, MEDIUM: 136, STRONG: 158 };
      const ht = (3.18 + Math.random() * 0.28).toFixed(2);
      document.getElementById('m-tele-kmh').textContent = `${kmhMap[matchContext.spikeMode] || 136} km/h`;
      document.getElementById('m-tele-m').textContent = `${ht} m`;
      const tele = document.getElementById('m-spike-telemetry');
      tele.classList.add('pop-pulse');
      setTimeout(() => tele.classList.remove('pop-pulse'), 220);
    }
  });
});

// Custom UI Sheet (55% - 260% Scale + Split vs Slider Movement)
const customSheet = document.getElementById('m-custom-ui-sheet');
document.getElementById('btn-match-custom').addEventListener('click', () => {
  customSheet.hidden = false;
});
document.getElementById('m-hud-scale-slider').addEventListener('input', e => {
  const v = Number(e.target.value);
  matchContext.hudScale = v;
  document.getElementById('m-hud-scale-val').textContent = `${v}%`;
  document.getElementById('m-scale-badge').textContent = `SCALE: ${v}%`;
  document.getElementById('match-hud-layer').style.setProperty('--hud-ctrl-scale', (v / 100).toFixed(2));
});
document.querySelectorAll('[data-move-style]').forEach(btn => {
  btn.addEventListener('click', () => {
    matchContext.moveStyle = btn.dataset.moveStyle;
    document.querySelectorAll('[data-move-style]').forEach(b => b.classList.toggle('active', b === btn));
    document.getElementById('m-move-split').hidden = matchContext.moveStyle !== 'split';
    document.getElementById('m-move-slider-box').hidden = matchContext.moveStyle !== 'slider';
  });
});
document.getElementById('m-custom-reset').addEventListener('click', () => {
  document.getElementById('m-hud-scale-slider').value = 100;
  document.getElementById('m-hud-scale-val').textContent = '100%';
  document.getElementById('m-scale-badge').textContent = 'SCALE: 100%';
  document.getElementById('match-hud-layer').style.setProperty('--hud-ctrl-scale', '1');
});
document.getElementById('m-custom-save').addEventListener('click', () => {
  customSheet.hidden = true;
});

document.querySelectorAll('[data-input-mode]').forEach(btn => {
  btn.addEventListener('click', () => {
    document.querySelectorAll('[data-input-mode]').forEach(b => b.classList.toggle('active', b === btn));
  });
});

document.getElementById('btn-match-pause').addEventListener('click', () => openSharedOverlay('pause'));
document.querySelectorAll('[data-open-ov]').forEach(btn => {
  btn.addEventListener('click', () => {
    if (btn.dataset.openOv === 'hub') {
      setMode('home');
      return;
    }
    openSharedOverlay(btn.dataset.openOv);
  });
});

function openSharedOverlay(type) {
  if (!sharedOvDlg) return;
  const st = CAMPAIGN_STAGES[selectedStageIdx] || CAMPAIGN_STAGES[2];
  const mount = document.getElementById('shared-ov-mount');

  if (type === 'pve-win') {
    sharedOvDlg.style.setProperty('--dlg-w', '660px');
    sharedOvDlg.style.setProperty('--dlg-accent', '#F0B64C');
    mount.innerHTML = `
      <div class="ov-head">
        <div>
          <h2 class="ov-title">VICTORY</h2>
          <span class="ov-sub">${st.code} · ${st.venue} · 11 – 03</span>
        </div>
        <div style="font-size:20px">${renderStarIcons(3)}</div>
      </div>

      <div class="ov-reward-trio">
        <div class="ov-rew-card gold-c">
          <span class="c-star-on">★</span>
          <small>MATCH WIN</small>
          <strong>+${st.gold} GOLD</strong>
        </div>
        <div class="ov-rew-card exp-c">
          <span class="c-star-on">★★</span>
          <small>SKILL BONUS (≤6 PTS)</small>
          <strong>+${st.exp} EXP</strong>
        </div>
        <div class="ov-rew-card gem-c">
          <span class="c-star-on">★★★</span>
          <small>3-STAR CLEAR</small>
          <strong>+1 DIAMOND ${gemSvg(15)}</strong>
        </div>
      </div>

      <div class="ov-exp-box">
        <div class="ov-exp-hdr">
          <b>ACCOUNT LV. 08</b>
          <span>450 / 500 EXP (+${st.exp})</span>
        </div>
        <div class="ov-exp-bar">
          <span class="ov-exp-base"></span>
          <span class="ov-exp-gain"></span>
        </div>
      </div>

      <div class="ov-cta-row">
        <button type="button" class="dlg-btn-sec fx-keycap" data-ov-act="home">MAIN MENU</button>
        <button type="button" class="dlg-btn-sec fx-keycap" data-ov-act="close">RETRY STAGE</button>
        <button type="button" class="dlg-btn-gold fx-foil-wave" data-ov-act="next-stage">→ NEXT STAGE</button>
      </div>
    `;
  } else if (type === 'pve-loss') {
    sharedOvDlg.style.setProperty('--dlg-w', '600px');
    sharedOvDlg.style.setProperty('--dlg-accent', '#EB7060');
    mount.innerHTML = `
      <div class="ov-head">
        <div>
          <h2 class="ov-title crimson">DEFEAT</h2>
          <span class="ov-sub">${st.code} · ${st.venue} · 07 – 11</span>
        </div>
        <div style="font-size:20px">${renderStarIcons(0)}</div>
      </div>

      <div class="ov-defeat-box">
        <b>NO STAGE REWARDS EARNED</b>
        <small>Win the match (First to 11 Pts) to earn Gold, concede ≤ 6 Pts for 2-Star EXP, and concede ≤ 3 Pts for +1 Diamond.</small>
      </div>

      <div class="ov-cta-row">
        <button type="button" class="dlg-btn-sec fx-keycap" data-ov-act="home">MAIN MENU</button>
        <button type="button" class="dlg-btn-sec fx-keycap" data-ov-act="roster">UPGRADE PLAYER</button>
        <button type="button" class="dlg-btn-crimson fx-foil-wave" data-ov-act="close">→ RETRY STAGE</button>
      </div>
    `;
  } else if (type === 'pvp-settle') {
    sharedOvDlg.style.setProperty('--dlg-w', '840px');
    sharedOvDlg.style.setProperty('--dlg-accent', '#63D297');
    const stake = selectedStake || 5;
    const pot = stake * 2;
    mount.innerHTML = `
      <div style="display:flex;justify-content:space-between;align-items:center;margin-bottom:12px">
        <small class="dlg-eyebrow">DIAMOND ARENA SETTLEMENT · WIN &amp; LOSS STATES</small>
        <button type="button" class="set-x-btn fx-keycap" data-ov-act="close">✕</button>
      </div>
      <div class="ov-pvp-dual">
        <div class="ov-pvp-card">
          <div>
            <h3 class="ov-title emerald" style="font-size:26px">ARENA VICTORY</h3>
            <span class="ov-sub">YOU 11 – 08 RIVAL_KAI</span>
          </div>
          <div class="ov-ledger">
            <div class="ov-ledger-row"><span>YOUR ENTRY STAKE</span><b>${stake} DIAMONDS ${gemSvg(12)}</b></div>
            <div class="ov-ledger-row"><span>TOTAL PRIZE POOL RECEIVED</span><b>${pot} DIAMONDS ${gemSvg(12)}</b></div>
            <div class="ov-ledger-row gain"><span>NET GAIN</span><b>+${stake} DIAMONDS ${gemSvg(12)}</b></div>
            <div class="ov-ledger-row"><span>UPDATED BALANCE</span><b>${walletDiamonds + stake} DIAMONDS ${gemSvg(12)}</b></div>
          </div>
          <div style="display:grid;grid-template-columns:1fr 1.2fr;gap:8px">
            <button type="button" class="dlg-btn-sec fx-keycap" data-ov-act="home">MAIN MENU</button>
            <button type="button" class="dlg-btn-gold fx-foil-wave" data-ov-act="arena">ARENA LOBBY →</button>
          </div>
        </div>

        <div class="ov-pvp-card loss">
          <div>
            <h3 class="ov-title crimson" style="font-size:26px">ARENA DEFEAT</h3>
            <span class="ov-sub">YOU 08 – 11 RIVAL_KAI (LOSS STATE)</span>
          </div>
          <div class="ov-ledger">
            <div class="ov-ledger-row"><span>YOUR ENTRY STAKE</span><b>${stake} DIAMONDS ${gemSvg(12)}</b></div>
            <div class="ov-ledger-row"><span>PRIZE POOL TO OPPONENT</span><b>${pot} DIAMONDS ${gemSvg(12)}</b></div>
            <div class="ov-ledger-row loss"><span>NET LOSS</span><b>-${stake} DIAMONDS ${gemSvg(12)}</b></div>
            <div class="ov-ledger-row"><span>UPDATED BALANCE</span><b>${Math.max(0, walletDiamonds - stake)} DIAMONDS ${gemSvg(12)}</b></div>
          </div>
          <div style="display:grid;grid-template-columns:1fr 1.2fr;gap:8px">
            <button type="button" class="dlg-btn-sec fx-keycap" data-ov-act="home">MAIN MENU</button>
            <button type="button" class="dlg-btn-sec fx-keycap" data-ov-act="arena">REMATCH LOBBY</button>
          </div>
        </div>
      </div>
    `;
  } else if (type === 'level-up' || type === 'confirm-upg' || type === 'warn-gem' || type === 'system-trio') {
    sharedOvDlg.style.setProperty('--dlg-w', '940px');
    sharedOvDlg.style.setProperty('--dlg-accent', '#F0B64C');
    mount.innerHTML = `
      <div style="display:flex;justify-content:space-between;align-items:center;margin-bottom:12px">
        <small class="dlg-eyebrow">REUSABLE SYSTEM DIALOGS · LEVEL UP / CONFIRMATION / RESOURCE WARNING</small>
        <button type="button" class="set-x-btn fx-keycap" data-ov-act="close">✕</button>
      </div>
      <div class="ov-sys-trio">
        <!-- 1. Account Level Up -->
        <div class="ov-sys-card lvup">
          <div>
            <small class="dlg-eyebrow">MILESTONE REACHED</small>
            <h3 style="font-family:var(--font-display);font-size:23px;margin:3px 0 8px">ACCOUNT LEVEL UP</h3>
            <div class="ov-lv-Transition">LV. 08 → <span>LV. 09</span></div>
          </div>
          <div class="ov-pill-banner">+1 DIAMOND REWARD ${gemSvg(13)}</div>
          <button type="button" class="dlg-btn-gold fx-foil-wave" style="width:100%;justify-content:center" data-ov-act="claim-lv">CLAIM REWARD</button>
        </div>

        <!-- 2. Confirm Upgrade -->
        <div class="ov-sys-card">
          <div>
            <small class="dlg-eyebrow" style="color:#8BCEF7">ACTION CONFIRMATION</small>
            <h3 style="font-family:var(--font-display);font-size:23px;margin:3px 0 6px">CONFIRM UPGRADE</h3>
            <p style="font-size:11.5px;margin:0;color:#C2C6C0">Upgrade <b style="color:#F8F5EE">KURODA REN</b> (+10 Stat Pool) using Gold &amp; EXP?</p>
          </div>
          <div class="ov-pill-banner" style="background:rgba(255,255,255,0.04);border-color:rgba(255,255,255,0.14);color:#F4C464">
            300 GOLD + 120 EXP
          </div>
          <div style="display:grid;grid-template-columns:1fr 1fr;gap:8px">
            <button type="button" class="dlg-btn-sec fx-keycap" data-ov-act="close">CANCEL</button>
            <button type="button" class="dlg-btn-gold fx-foil-wave" data-ov-act="close">CONFIRM</button>
          </div>
        </div>

        <!-- 3. Not Enough Diamonds -->
        <div class="ov-sys-card warn">
          <div>
            <small class="dlg-eyebrow" style="color:#F58B7C">⚠ RESOURCE WARNING</small>
            <h3 style="font-family:var(--font-display);font-size:22px;margin:3px 0 6px;color:#F58B7C">NOT ENOUGH DIAMONDS</h3>
            <p style="font-size:11px;margin:0;color:#C2C6C0">Entry requires at least 5 Diamonds. Earn Diamonds from 3-Star PvE clears or Account Level-Up.</p>
          </div>
          <div class="ov-pill-banner crimson">BALANCE: 3 / REQUIRED: 5 ${gemSvg(12)}</div>
          <button type="button" class="dlg-btn-sec fx-keycap" style="width:100%;justify-content:center;background:#F4F1EA;color:#141618" data-ov-act="close">UNDERSTOOD</button>
        </div>
      </div>
    `;
  } else if (type === 'pause') {
    sharedOvDlg.style.setProperty('--dlg-w', '480px');
    sharedOvDlg.style.setProperty('--dlg-accent', '#8BCEF7');
    mount.innerHTML = `
      <div class="ov-head" style="margin-bottom:12px">
        <div>
          <small class="dlg-eyebrow" style="color:#8BCEF7">TWO-LAYER SIMULATION PAUSE</small>
          <h2 class="ov-title" style="font-size:28px">MATCH PAUSED</h2>
          <span class="ov-sub">SCORE 10 : 08 · ${st.code} (${st.venue})</span>
        </div>
        <button type="button" class="set-x-btn fx-keycap" data-ov-act="close">✕</button>
      </div>
      <div class="ov-pause-grid">
        <button type="button" class="ov-pause-btn primary fx-foil-wave" data-ov-act="close"><span>▶ &nbsp;RESUME MATCH</span><span>ESC</span></button>
        <button type="button" class="ov-pause-btn fx-keycap" data-ov-act="open-custom"><span>⚙ &nbsp;CUSTOMIZE HUD LAYOUT (55%–260%)</span><span>›</span></button>
        <button type="button" class="ov-pause-btn fx-keycap" data-ov-act="open-settings"><span>🔊 &nbsp;AUDIO &amp; INPUT SETTINGS</span><span>›</span></button>
        <button type="button" class="ov-pause-btn fx-keycap" data-ov-act="close"><span>↻ &nbsp;RESTART STAGE</span><span>›</span></button>
        <button type="button" class="ov-pause-btn danger fx-keycap" data-ov-act="home"><span>🚪 &nbsp;EXIT TO MAIN MENU</span><span>›</span></button>
      </div>
    `;
  }

  mount.querySelectorAll('[data-ov-act]').forEach(btn => {
    btn.addEventListener('click', () => {
      const act = btn.dataset.ovAct;
      if (act === 'close') {
        sharedOvDlg.close();
      } else if (act === 'home') {
        sharedOvDlg.close();
        setMode('home');
      } else if (act === 'roster') {
        sharedOvDlg.close();
        setMode('roster');
      } else if (act === 'arena') {
        sharedOvDlg.close();
        setMode('arena');
      } else if (act === 'next-stage') {
        sharedOvDlg.close();
        selectedStageIdx = Math.min(3, selectedStageIdx + 1);
        renderCampaign();
        setMode('campaign');
      } else if (act === 'claim-lv') {
        walletDiamonds += 1;
        renderScouting();
        renderArena();
        sharedOvDlg.close();
      } else if (act === 'open-custom') {
        sharedOvDlg.close();
        customSheet.hidden = false;
      } else if (act === 'open-settings') {
        sharedOvDlg.close();
        settingsDlg.showModal();
      }
    });
  });

  if (!sharedOvDlg.open) sharedOvDlg.showModal();
}

if (params.get('ov')) {
  const ovParam = params.get('ov');
  if (ovParam === 'settings') settingsDlg.showModal();
  else if (ovParam === 'custom') customSheet.hidden = false;
  else openSharedOverlay(ovParam);
}
