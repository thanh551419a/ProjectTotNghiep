let walletDiamonds = 8;
let walletGold = 1240;
let walletExp = 320;
let pityCounter = 24;
const PITY_CAP = 50;
let milestonePulls = 24;
const MILESTONE_CAP = 30;
let milestoneClaimed = false;

const COST_ONE = 1;
const COST_TEN = 10;

const STONE_SLOTS = [
  { key: 'WS - S', pos: 'WS', rank: 'S', bonusPts: 8, count: 0 },
  { key: 'MB - S', pos: 'MB', rank: 'S', bonusPts: 8, count: 0 },
  { key: 'S - S',  pos: 'S',  rank: 'S', bonusPts: 8, count: 0 },
  { key: 'WS - A', pos: 'WS', rank: 'A', bonusPts: 6, count: 0 },
  { key: 'MB - A', pos: 'MB', rank: 'A', bonusPts: 6, count: 1 },
  { key: 'S - A',  pos: 'S',  rank: 'A', bonusPts: 6, count: 0 },
  { key: 'WS - B', pos: 'WS', rank: 'B', bonusPts: 5, count: 1 },
  { key: 'MB - B', pos: 'MB', rank: 'B', bonusPts: 5, count: 0 },
  { key: 'S - B',  pos: 'S',  rank: 'B', bonusPts: 5, count: 0 },
  { key: 'WS - C', pos: 'WS', rank: 'C', bonusPts: 4, count: 3 },
  { key: 'MB - C', pos: 'MB', rank: 'C', bonusPts: 4, count: 0 },
  { key: 'S - C',  pos: 'S',  rank: 'C', bonusPts: 4, count: 0 },
  { key: 'WS - D-', pos: 'WS', rank: 'D', bonusPts: 3, count: 0 }
];

const FUSION_RULES = {
  D: { nextRank: 'C', req: 3, baseRate: 85, failBonus: 10, goldCost: 60 },
  C: { nextRank: 'B', req: 3, baseRate: 75, failBonus: 10, goldCost: 100 },
  B: { nextRank: 'A', req: 3, baseRate: 45, failBonus: 10, goldCost: 250 },
  A: { nextRank: 'S', req: 3, baseRate: 20, failBonus: 8,  goldCost: 500 }
};

const TIER_PALETTE = {
  S: { col: '#F4C05A', soft: 'rgba(244, 192, 90, 0.22)', line: 'rgba(244, 192, 90, 0.72)' },
  A: { col: '#63D297', soft: 'rgba(99, 210, 151, 0.22)', line: 'rgba(99, 210, 151, 0.66)' },
  B: { col: '#67B7E8', soft: 'rgba(103, 183, 232, 0.22)', line: 'rgba(103, 183, 232, 0.66)' },
  C: { col: '#C0C8D2', soft: 'rgba(192, 200, 210, 0.18)', line: 'rgba(192, 200, 210, 0.56)' },
  D: { col: '#98A0AA', soft: 'rgba(152, 160, 170, 0.16)', line: 'rgba(152, 160, 170, 0.48)' }
};

const STAT_ICON_MAP = {
  ATK: '#ico-stat-atk',
  DEF: '#ico-stat-def',
  SPD: '#ico-stat-spd',
  JMP: '#ico-stat-jmp'
};

const luckyBonusByKey = {};
let lastFusionBanner = { tone: 'neutral', text: '3 × WS-C → 1 × WS-B' };

const POOL_ATHLETES = [
  { id: 'sato',      rank: 'S', pos: 'WS', growth: 300, remPool: 300, lv: 1,  bt: 0, cm: 195, featured: true,  name: 'Ryuji Sato',    jersey: '#01', sprite: 'assets/char_spike_strong.png', owned: false, stats: { ATK: 118, DEF: 96,  SPD: 104, JMP: 122 } },
  { id: 'hren',      rank: 'S', pos: 'S',  growth: 300, remPool: 300, lv: 1,  bt: 0, cm: 186, featured: true,  name: 'H. Ren',        jersey: '#02', sprite: 'assets/char_jump.png',         owned: false, stats: { ATK: 106, DEF: 102, SPD: 116, JMP: 114 } },
  { id: 'hoshino',   rank: 'A', pos: 'S',  growth: 220, remPool: 220, lv: 1,  bt: 0, cm: 182, featured: true,  name: 'Hoshino Kai',   jersey: '#11', sprite: 'assets/char_serve.png',        owned: false, stats: { ATK: 92,  DEF: 88,  SPD: 108, JMP: 104 } },
  { id: 'kuroda',    rank: 'A', pos: 'MB', growth: 220, remPool: 80,  lv: 15, bt: 1, cm: 198, featured: true,  name: 'Kuroda Ren',    jersey: '#03', sprite: 'assets/opponent.png',          owned: true,  stats: { ATK: 94,  DEF: 122, SPD: 88,  JMP: 120 } },
  { id: 'takeda',    rank: 'A', pos: 'WS', growth: 220, remPool: 140, lv: 9,  bt: 0, cm: 189, featured: false, name: 'Takeda Shun',   jersey: '#08', sprite: 'assets/char_jump.png',         owned: true,  stats: { ATK: 102, DEF: 92,  SPD: 100, JMP: 112 } },
  { id: 'yamamoto',  rank: 'A', pos: 'MB', growth: 220, remPool: 220, lv: 1,  bt: 0, cm: 196, featured: false, name: 'D. Yamamoto',   jersey: '#04', sprite: 'assets/opponent.png',          owned: false, stats: { ATK: 88,  DEF: 108, SPD: 84,  JMP: 110 } },
  { id: 'tanaka',    rank: 'B', pos: 'WS', growth: 160, remPool: 0,   lv: 17, bt: 0, cm: 184, featured: false, name: 'K. Tanaka',     jersey: '#07', sprite: 'assets/char_serve.png',        owned: true,  stats: { ATK: 105, DEF: 90,  SPD: 96,  JMP: 114 } },
  { id: 'saito',     rank: 'B', pos: 'WS', growth: 160, remPool: 160, lv: 1,  bt: 0, cm: 185, featured: false, name: 'Saito Haru',    jersey: '#09', sprite: 'assets/char_jump.png',         owned: false, stats: { ATK: 86,  DEF: 78,  SPD: 88,  JMP: 92  } },
  { id: 'minato',    rank: 'B', pos: 'S',  growth: 160, remPool: 160, lv: 1,  bt: 0, cm: 180, featured: false, name: 'Minato Yu',     jersey: '#05', sprite: 'assets/char_idle.png',         owned: false, stats: { ATK: 74,  DEF: 84,  SPD: 95,  JMP: 88  } },
  { id: 'hayashi',   rank: 'B', pos: 'S',  growth: 160, remPool: 160, lv: 1,  bt: 0, cm: 181, featured: false, name: 'Hayashi Jin',   jersey: '#10', sprite: 'assets/char_serve.png',        owned: false, stats: { ATK: 76,  DEF: 82,  SPD: 94,  JMP: 86  } },
  { id: 'aoki',      rank: 'B', pos: 'MB', growth: 160, remPool: 160, lv: 1,  bt: 0, cm: 193, featured: false, name: 'Aoki Jin',      jersey: '#14', sprite: 'assets/opponent.png',          owned: false, stats: { ATK: 78,  DEF: 96,  SPD: 78,  JMP: 98  } },
  { id: 'fujita',    rank: 'B', pos: 'MB', growth: 160, remPool: 160, lv: 1,  bt: 0, cm: 194, featured: false, name: 'Fujita Ken',    jersey: '#15', sprite: 'assets/opponent.png',          owned: false, stats: { ATK: 80,  DEF: 94,  SPD: 80,  JMP: 96  } },
  { id: 'rookie_ws', rank: 'C', pos: 'WS', growth: 100, remPool: 80,  lv: 3,  bt: 0, cm: 181, featured: false, name: 'Club Spiker',   jersey: '#12', sprite: 'assets/char_idle.png',         owned: true,  stats: { ATK: 74,  DEF: 70,  SPD: 76,  JMP: 82  } },
  { id: 'jr_ws',     rank: 'C', pos: 'WS', growth: 100, remPool: 100, lv: 1,  bt: 0, cm: 179, featured: false, name: 'Junior Wing',   jersey: '#16', sprite: 'assets/char_idle.png',         owned: false, stats: { ATK: 68,  DEF: 66,  SPD: 76,  JMP: 78  } },
  { id: 'rookie_mb', rank: 'C', pos: 'MB', growth: 100, remPool: 100, lv: 1,  bt: 0, cm: 190, featured: false, name: 'Club Blocker',  jersey: '#19', sprite: 'assets/opponent.png',          owned: false, stats: { ATK: 64,  DEF: 78,  SPD: 68,  JMP: 84  } },
  { id: 'jr_mb',     rank: 'C', pos: 'MB', growth: 100, remPool: 100, lv: 1,  bt: 0, cm: 188, featured: false, name: 'Junior Middle', jersey: '#20', sprite: 'assets/opponent.png',          owned: false, stats: { ATK: 62,  DEF: 80,  SPD: 66,  JMP: 82  } },
  { id: 'rookie_s',  rank: 'C', pos: 'S',  growth: 100, remPool: 100, lv: 1,  bt: 0, cm: 177, featured: false, name: 'Club Setter',   jersey: '#06', sprite: 'assets/char_serve.png',        owned: false, stats: { ATK: 62,  DEF: 72,  SPD: 82,  JMP: 76  } },
  { id: 'jr_s',      rank: 'C', pos: 'S',  growth: 100, remPool: 100, lv: 1,  bt: 0, cm: 176, featured: false, name: 'Junior Setter', jersey: '#18', sprite: 'assets/char_serve.png',        owned: false, stats: { ATK: 60,  DEF: 70,  SPD: 84,  JMP: 74  } }
];

const PULL_LOG = [
  { pullNo: 24, name: 'Kuroda Ren',  rank: 'A', outcome: '+1 MB-A' },
  { pullNo: 23, name: 'Club Spiker', rank: 'C', outcome: '+1 WS-C' },
  { pullNo: 22, name: 'Takeda Shun', rank: 'A', outcome: 'NEW' },
  { pullNo: 21, name: 'K. Tanaka',   rank: 'B', outcome: '+1 WS-B' }
];

const RIVALS = [
  { index: 1, plainName: 'Takeda Shun', rank: 'A', code: '#08', pos: 'WS',  sprite: 'assets/char_jump.png',         stats: { ATK: 68, DEF: 74, SPD: 84, JMP: 102 } },
  { index: 2, plainName: 'Kuroda Ren',  rank: 'A', code: '#03', pos: 'MB',  sprite: 'assets/opponent.png',          stats: { ATK: 62, DEF: 92, SPD: 78, JMP: 108 } },
  { index: 3, plainName: 'Hoshino Kai', rank: 'A', code: '#11', pos: 'SET', sprite: 'assets/char_serve.png',        stats: { ATK: 82, DEF: 76, SPD: 90, JMP: 106 } },
  { index: 4, plainName: 'Ryuji Sato',  rank: 'S', code: '#01', pos: 'WS',  sprite: 'assets/char_spike_strong.png', stats: { ATK: 98, DEF: 88, SPD: 94, JMP: 118 } }
];

const CAMPAIGN_STAGES = [
  { num: 1, code: 'STAGE 01', env: 'gym',     diff: 'EASY',   diffCls: 'd-easy', unlocked: true,  stars: 3, gemClaimed: true,  gold: 120, exp: 80,  boss: { name: 'Club Spiker', jersey: '#12', rank: 'C', pos: 'WS',  heightCm: 181, upgRatio: 0.24, bt: 0, sprite: 'assets/char_idle.png',         stats: { ATK: 72,  DEF: 68,  SPD: 74,  JMP: 80  } } },
  { num: 2, code: 'STAGE 02', env: 'gym',     diff: 'EASY',   diffCls: 'd-easy', unlocked: true,  stars: 3, gemClaimed: true,  gold: 150, exp: 100, boss: { name: 'Minato Yu',   jersey: '#05', rank: 'B', pos: 'SET', heightCm: 180, upgRatio: 0.40, bt: 0, sprite: 'assets/char_serve.png',        stats: { ATK: 76,  DEF: 84,  SPD: 94,  JMP: 88  } } },
  { num: 3, code: 'STAGE 03', env: 'gym',     diff: 'NORMAL', diffCls: 'd-norm', unlocked: true,  stars: 2, gemClaimed: false, gold: 200, exp: 130, boss: { name: 'Kuroda Ren',  jersey: '#03', rank: 'A', pos: 'MB',  heightCm: 198, upgRatio: 0.64, bt: 1, sprite: 'assets/opponent.png',          stats: { ATK: 90,  DEF: 118, SPD: 86,  JMP: 116 } } },
  { num: 4, code: 'STAGE 04', env: 'gym',     diff: 'NORMAL', diffCls: 'd-norm', unlocked: true,  stars: 0, gemClaimed: false, gold: 240, exp: 160, boss: { name: 'Takeda Shun', jersey: '#08', rank: 'A', pos: 'WS',  heightCm: 189, upgRatio: 0.78, bt: 2, sprite: 'assets/char_jump.png',         stats: { ATK: 102, DEF: 92,  SPD: 100, JMP: 114 } } },
  { num: 5, code: 'STAGE 05', env: 'stadium', diff: 'HARD',   diffCls: 'd-hard', unlocked: false, stars: 0, gemClaimed: false, gold: 300, exp: 200, boss: { name: 'Hoshino Kai', jersey: '#11', rank: 'A', pos: 'SET', heightCm: 182, upgRatio: 0.85, bt: 3, sprite: 'assets/char_serve.png',        stats: { ATK: 106, DEF: 94,  SPD: 112, JMP: 110 } } },
  { num: 6, code: 'STAGE 06', env: 'stadium', diff: 'HARD',   diffCls: 'd-hard', unlocked: false, stars: 0, gemClaimed: false, gold: 360, exp: 240, boss: { name: 'D. Yamamoto', jersey: '#04', rank: 'A', pos: 'MB',  heightCm: 196, upgRatio: 0.90, bt: 3, sprite: 'assets/opponent.png',          stats: { ATK: 100, DEF: 126, SPD: 92,  JMP: 120 } } },
  { num: 7, code: 'STAGE 07', env: 'stadium', diff: 'BOSS',   diffCls: 'd-boss', unlocked: false, stars: 0, gemClaimed: false, gold: 440, exp: 300, boss: { name: 'H. Ren',      jersey: '#02', rank: 'S', pos: 'SET', heightCm: 186, upgRatio: 0.95, bt: 4, sprite: 'assets/char_jump.png',         stats: { ATK: 114, DEF: 110, SPD: 124, JMP: 120 } } },
  { num: 8, code: 'STAGE 08', env: 'stadium', diff: 'BOSS',   diffCls: 'd-boss', unlocked: false, stars: 0, gemClaimed: false, gold: 600, exp: 420, boss: { name: 'Ryuji Sato',  jersey: '#01', rank: 'S', pos: 'WS',  heightCm: 195, upgRatio: 1.00, bt: 5, sprite: 'assets/char_spike_strong.png', stats: { ATK: 128, DEF: 106, SPD: 114, JMP: 132 } } }
];

function posShort(pos) {
  return pos === 'S' ? 'SET' : pos;
}

function gemSvg(size = 24, cls = '') {
  return `<svg class="gem-ico ${cls}" width="${size}" height="${size}" aria-hidden="true"><use href="#ico-diamond"/></svg>`;
}

function getStoneSlotForChar(c) {
  return STONE_SLOTS.find(s => s.key === `${c.pos} - ${c.rank}`) || STONE_SLOTS[0];
}

function getTotalOwnedStones() {
  return STONE_SLOTS.reduce((acc, s) => acc + s.count, 0);
}

function addStoneByChar(c, qty = 1) {
  const slot = getStoneSlotForChar(c);
  if (slot) slot.count += qty;
}

function getFusionTargetSlot(srcSlot) {
  const rule = FUSION_RULES[srcSlot.rank];
  if (!rule) return null;
  return STONE_SLOTS.find(s => s.key === `${srcSlot.pos} - ${rule.nextRank}`) || null;
}

function getTransmuteTargetSlot(srcSlot) {
  if (srcSlot.rank === 'D') return STONE_SLOTS.find(s => s.key === 'WS - C') || null;
  const altPositions = ['WS', 'MB', 'S'].filter(p => p !== srcSlot.pos);
  const tgtPos = altPositions.includes(transmutePos) ? transmutePos : altPositions[0];
  return STONE_SLOTS.find(s => s.pos === tgtPos && s.rank === srcSlot.rank) || null;
}

// =========================================================================
// RUNTIME STATE & DIALOG REFS
// =========================================================================
const params = new URLSearchParams(window.location.search);
let activeMode = params.get('screen') || 'home';
let activeViewport = 'fill';

let equippedCharId = params.get('eq') || 'tanaka';
let rosterSelectedId = params.get('rchar') || 'kuroda';

let activeInvMode = params.get('imode') === 'transmute' ? 'transmute' : 'tierup';
let transmutePos = params.get('tpos') || 'MB';
let selectedStoneKey = params.get('stone') || 'WS - C';

let selectedStageIdx = Number(params.get('stage') || 2);
let leftTab = params.get('ltab') || 'odds';
let selectedCharId = params.get('char') || 'sato';

let selectedRivalIdx = 3;
let selectedStake = 5;
let isRolling = false;
let pvpSettleOutcome = 'win';

const scoutInfoDlg = document.getElementById('modal-scout-info');
const rev1Dlg = document.getElementById('modal-reveal-single');
const rev10Dlg = document.getElementById('modal-reveal-ten');
const scenesDlg = document.getElementById('modal-scenes');
const oppDetailDlg = document.getElementById('modal-opp-details');
const feedbackDlg = document.getElementById('modal-feedback');
const sharedOvDlg = document.getElementById('modal-shared-overlay');
const settingsDlg = document.getElementById('modal-settings');
const dlgSecondary = document.getElementById('dlg-secondary');

// =========================================================================
// ADAPTIVE STAGE SCALER (SMALL PHONES iPhone 6/7/X -> LARGE PHONES -> DESKTOP)
// =========================================================================
const REF_STAGE_W = 1280;
const REF_STAGE_H = 720;

function computeAdaptiveMetrics(hostW, hostH) {
  let refW = REF_STAGE_W;
  let refH = REF_STAGE_H;
  let isCompact = false;
  let isTiny = false;

  if (hostH <= 390 || hostW <= 740) {
    // Budget HD+ 720p phones (785x360, 800x360, 820x360) & iPhone 6/7/8/X (667x375, 812x375)
    refW = 1040;
    refH = 590;
    isCompact = true;
    isTiny = true;
  } else if (hostH <= 440 || hostW <= 920) {
    // Oppo A96 (890x400), iPhone 14/15 Pro, modern Android landscape
    refW = 1180;
    refH = 665;
    isCompact = true;
  }

  const baseScale = Math.min(hostW / refW, hostH / refH);
  const logicalW = Math.min(1680, Math.max(refW, Math.floor(hostW / baseScale)));
  const logicalH = Math.max(refH, Math.floor(hostH / baseScale));
  const aspect = hostW / Math.max(1, hostH);
  const hasNotchAspect = aspect >= 1.92 && hostW <= 980;
  // Reserve >=39dp horizontal safe margin on both edges for 19.5:9–20.5:9 waterdrop/punch-hole phones
  const safeEdgeX = hasNotchAspect ? Math.ceil(39 / baseScale) : (isCompact ? 18 : 26);

  return { scale: baseScale, baseScale, logicalW, logicalH, isCompact, isTiny, hasNotchAspect, safeEdgeX };
}

function applyResponsiveStageScale() {
  const root = document.getElementById('game-root');
  const shell = document.getElementById('viewport-shell');
  if (!root || !shell) return;

  const vv = window.visualViewport;
  const vw = Math.max(320, Math.round(vv ? vv.width : window.innerWidth));
  const vh = Math.max(240, Math.round(vv ? vv.height : window.innerHeight));

  const forceInsp = document.body.classList.contains('force-inspector');
  const isClean = document.body.classList.contains('clean-mode');
  const autoHide = !isClean && !forceInsp && (vw < 1024 || vh < 560);
  document.body.classList.toggle('auto-hide-inspector', autoHide);

  const restoreBtn = document.getElementById('restore-inspector');
  if (restoreBtn) restoreBtn.hidden = !(isClean || autoHide);

  const inspHidden = isClean || autoHide;
  const availHostW = vw;
  const availHostH = inspHidden ? vh : Math.max(220, vh - (document.getElementById('inspector')?.offsetHeight || 38));

  let metrics;
  let effW = availHostW;
  let effH = availHostH;
  if (activeViewport === 'fill') {
    shell.classList.remove('fixed-box');
    shell.style.width = `${availHostW}px`;
    shell.style.height = `${availHostH}px`;
    shell.style.marginTop = '0px';
    metrics = computeAdaptiveMetrics(availHostW, availHostH);
  } else {
    const [targetW, targetH] = activeViewport.split('x').map(Number);
    const fitRatio = Math.min(1, (availHostW - 12) / targetW, (availHostH - 12) / targetH);
    const boxW = Math.floor(targetW * fitRatio);
    const boxH = Math.floor(targetH * fitRatio);
    effW = boxW;
    effH = boxH;

    shell.classList.add('fixed-box');
    shell.style.width = `${boxW}px`;
    shell.style.height = `${boxH}px`;
    shell.style.marginTop = `${Math.max(0, Math.floor((availHostH - boxH) / 2))}px`;
    metrics = computeAdaptiveMetrics(targetW, targetH);
    metrics.scale *= fitRatio;
  }

  document.body.classList.toggle('compact-mobile', metrics.isCompact);
  document.body.classList.toggle('tiny-mobile', metrics.isTiny);
  document.body.classList.toggle('notch-landscape', metrics.hasNotchAspect);

  root.style.width = `${metrics.logicalW}px`;
  root.style.height = `${metrics.logicalH}px`;
  root.style.transform = `scale(${metrics.scale.toFixed(4)})`;

  const uiScale = Math.min(1.15, metrics.scale);
  const dlgScale = Math.max(0.28, Math.min(1.1, metrics.scale, (effW * 0.90) / 860, (effH * 0.92) / 460));
  const shellRect = shell.getBoundingClientRect();
  const centerX = Math.round(shellRect.left + shellRect.width / 2) || Math.round(vw / 2);
  const centerY = Math.round(shellRect.top + shellRect.height / 2) || Math.round(vh / 2);

  const docStyle = document.documentElement.style;
  docStyle.setProperty('--ui-scale', uiScale.toFixed(4));
  docStyle.setProperty('--dlg-scale', dlgScale.toFixed(4));
  docStyle.setProperty('--safe-edge-x', `${metrics.safeEdgeX}px`);
  docStyle.setProperty('--stage-center-x', `${centerX}px`);
  docStyle.setProperty('--stage-center-y', `${centerY}px`);
  docStyle.setProperty('--dlg-unscaled-max-w', `${Math.floor((effW * 0.90) / dlgScale)}px`);
  docStyle.setProperty('--dlg-unscaled-max-h', `${Math.floor((effH * 0.92) / dlgScale)}px`);
}

function syncFullscreenUi() {
  const isNativeFs = !!(document.fullscreenElement || document.webkitFullscreenElement);
  const fsBtn = document.getElementById('hud-fullscreen-btn');
  const fsUse = document.getElementById('fs-ico-use');
  const fsLbl = document.getElementById('fs-btn-label');
  if (fsBtn && fsUse && fsLbl) {
    fsBtn.classList.toggle('is-active', isNativeFs);
    fsUse.setAttribute('href', isNativeFs ? '#ico-exit-fullscreen' : '#ico-fullscreen');
    fsLbl.textContent = isNativeFs ? 'Exit' : 'Full';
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
  try {
    if (docEl.requestFullscreen) await docEl.requestFullscreen({ navigationUI: 'hide' });
    else if (docEl.webkitRequestFullscreen) docEl.webkitRequestFullscreen();
    if (screen.orientation && screen.orientation.lock) screen.orientation.lock('landscape').catch(() => {});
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
// SHARED HUD & OPEN LOBBY SYNC
// =========================================================================
function syncSharedWalletAndHome() {
  const eq = POOL_ATHLETES.find(c => c.id === equippedCharId) || POOL_ATHLETES[6];
  const ownedCount = POOL_ATHLETES.filter(c => c.owned).length;
  const totalStones = getTotalOwnedStones();
  const nextStage = CAMPAIGN_STAGES.find(s => s.unlocked && s.stars < 3) || CAMPAIGN_STAGES[2];

  document.getElementById('hud-exp').textContent = walletExp.toLocaleString();
  document.getElementById('hud-gold').textContent = walletGold.toLocaleString();
  document.getElementById('hud-diamonds').textContent = String(walletDiamonds);

  const homeEqRank = document.getElementById('home-eq-rank');
  if (homeEqRank) {
    homeEqRank.className = `rar-crest rar-${eq.rank.toLowerCase()}`;
    homeEqRank.textContent = eq.rank;
  }
  const homeEqName = document.getElementById('home-eq-name');
  if (homeEqName) homeEqName.textContent = eq.name;
  const homeEqMeta = document.getElementById('home-eq-meta');
  if (homeEqMeta) homeEqMeta.textContent = `${posShort(eq.pos)} ${eq.jersey} · LV.${eq.lv}`;

  const homeImg = document.querySelector('.home-athlete');
  if (homeImg) {
    homeImg.src = eq.sprite;
    homeImg.alt = eq.name;
  }

  const stagePill = document.getElementById('home-stage-pill');
  if (stagePill) stagePill.textContent = nextStage.code;
  const pityPill = document.getElementById('home-pity-pill');
  if (pityPill) pityPill.textContent = `${pityCounter} / ${PITY_CAP}`;
  const ownedPill = document.getElementById('home-owned-pill');
  if (ownedPill) ownedPill.textContent = String(ownedCount);
  const bagPill = document.getElementById('home-bag-sub');
  if (bagPill) bagPill.textContent = String(totalStones);
}

// =========================================================================
// SCENE 2: PVE CAMPAIGN — VISUAL PHOTO CARDS + RIVAL COURT SHOWCASE
// =========================================================================
function getOppTierVars(rank, unlocked) {
  if (!unlocked) {
    return '--opp-col:#8A919A;--opp-soft:rgba(255,255,255,0.06);--opp-line:rgba(255,255,255,0.18);';
  }
  const map = {
    S: '--opp-col:#F4C05A;--opp-soft:rgba(244,192,90,0.20);--opp-line:rgba(244,192,90,0.62);',
    A: '--opp-col:#63D297;--opp-soft:rgba(99,210,151,0.18);--opp-line:rgba(99,210,151,0.56);',
    B: '--opp-col:#67B7E8;--opp-soft:rgba(103,183,232,0.18);--opp-line:rgba(103,183,232,0.56);',
    C: '--opp-col:#C0C8D2;--opp-soft:rgba(192,200,210,0.16);--opp-line:rgba(192,200,210,0.48);'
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
  const numStr = `0${st.num}`;
  const courtUrl = st.env === 'stadium' ? 'assets/alt_arena.jpg' : 'assets/court.jpg';

  if (!st.unlocked) {
    return `
      <button type="button" class="st-card is-locked${isSel ? ' is-selected' : ''}" style="--card-court:url('${courtUrl}')" data-stage-pick="${idx}">
        <div class="st-card-top">
          <span class="st-code">${numStr}</span>
          <svg width="22" height="22" style="color:#9BA4B0" aria-hidden="true"><use href="#ico-lock"/></svg>
        </div>
        <div class="st-card-fig">
          <img class="sprite-locked" src="${st.boss.sprite}" alt="">
        </div>
        <div class="st-card-bot">
          <span class="st-gem-pill">???</span>
        </div>
      </button>
    `;
  }

  const gemBadge = st.gemClaimed
    ? `<span class="st-gem-pill done">✓</span>`
    : `<span class="st-gem-pill">+1 ${gemSvg(18)}</span>`;

  return `
    <button type="button" class="st-card${isSel ? ' is-selected' : ''}" style="--card-court:url('${courtUrl}')" data-stage-pick="${idx}">
      <div class="st-card-top">
        <span class="st-code">${numStr}</span>
        ${gemBadge}
      </div>
      <div class="st-card-fig">
        <img src="${st.boss.sprite}" alt="${st.boss.name}">
      </div>
      <div class="st-card-bot">
        ${renderStarIcons(st.stars)}
      </div>
    </button>
  `;
}

function buildCampaignDossierHtml(st) {
  const unlocked = st.unlocked;
  const b = st.boss;
  const tierVars = getOppTierVars(b.rank, unlocked);

  // Symbolic Upgrade Ring (66x66px, zero numbers inside)
  const r = 27;
  const circ = +(2 * Math.PI * r).toFixed(2);
  const ratio = unlocked ? b.upgRatio : 0;
  const offset = +(circ * (1 - ratio)).toFixed(2);

  const btPips = [1, 2, 3, 4, 5].map(n =>
    `<i class="opp-bt-pip${unlocked && n <= b.bt ? ' on' : ''}"></i>`
  ).join('');

  const s1 = unlocked && st.stars >= 1;
  const s2 = unlocked && st.stars >= 2;
  const s3 = unlocked && st.stars >= 3;

  const miniStatsHtml = ['ATK', 'DEF', 'SPD', 'JMP'].map(k => `
    <div class="omb-cell">
      <span><svg width="16" height="16" aria-hidden="true"><use href="${STAT_ICON_MAP[k]}"/></svg>${k}</span>
      <b>${unlocked ? b.stats[k] : '?'}</b>
    </div>
  `).join('');

  return `
    <div class="cc-top-row">
      <h2>${unlocked ? st.code : 'STAGE ???'}</h2>
      <div class="cc-top-badges">
        <span class="c-diff-pill ${unlocked ? st.diffCls : 'd-myst'}">${unlocked ? st.diff : '???'}</span>
        <button type="button" class="mini-info-btn" id="btn-opp-detail" ${unlocked ? '' : 'disabled'} title="Compare Stats">
          <svg width="20" height="20" aria-hidden="true"><use href="#ico-info"/></svg>
        </button>
      </div>
    </div>

    <div class="opp-visual-showcase" style="${tierVars}">
      <div class="opp-vis-fig">
        <img class="${unlocked ? '' : 'sprite-locked'}" src="${b.sprite}" alt="${unlocked ? b.name : 'Unknown'}">
        ${unlocked
          ? `<span class="opp-avt-rank">${b.rank}</span>`
          : `<span class="opp-myst-q">?</span>`}
      </div>

      <div class="opp-vis-info">
        <div class="opp-sq-name">${unlocked ? b.name : '???'}</div>
        <div class="opp-meta-row">
          <div class="opp-meta-pills">
            <span class="opp-tag-line">${unlocked ? `${b.pos} ${b.jersey} · ${b.heightCm}cm` : '???'}</span>
            <span class="opp-bt-pips">${btPips}</span>
          </div>
          <div class="opp-sym-ring" title="Upgrade Tier">
            <svg class="ring-arc-svg" viewBox="0 0 66 66" aria-hidden="true">
              <circle class="opp-sym-bg" cx="33" cy="33" r="${r}" ${unlocked ? '' : 'stroke-dasharray="4 4"'}></circle>
              <circle class="opp-sym-fg" cx="33" cy="33" r="${r}" stroke-dasharray="${circ}" stroke-dashoffset="${offset}"></circle>
            </svg>
            <span class="opp-sym-ico" aria-hidden="true">
              ${unlocked
                ? `<svg width="24" height="24" viewBox="0 0 24 24" fill="none"><path d="M12 4L19 11H14.5V19H9.5V11H5L12 4Z" fill="currentColor"/></svg>`
                : '?'}
            </span>
          </div>
        </div>
        <div class="opp-mini-bars">${miniStatsHtml}</div>
      </div>
    </div>

    <div class="cc-reward-strip">
      <div class="cc-rew-box${s1 ? ' earned' : ''}">
        <span class="cc-rew-stars">★</span>
        <span class="cc-rew-val">${unlocked ? `+${st.gold} <svg class="coin-ico" width="20" height="20"><use href="#ico-coin"/></svg>` : '???'}</span>
      </div>
      <div class="cc-rew-box${s2 ? ' earned' : ''}">
        <span class="cc-rew-stars">★★</span>
        <span class="cc-rew-val">${unlocked ? `+${st.exp} <svg class="exp-ico" width="20" height="20"><use href="#ico-exp"/></svg>` : '???'}</span>
      </div>
      <div class="cc-rew-box${s3 ? ' earned' : ''}">
        <span class="cc-rew-stars">★★★</span>
        <span class="cc-rew-val">${unlocked ? (st.gemClaimed ? '✓' : `+1 ${gemSvg(20)}`) : '???'}</span>
      </div>
    </div>

    <button type="button" class="compact-gold-cta fx-foil-wave" id="btn-start-campaign" ${unlocked ? '' : 'disabled'}>
      ${unlocked
        ? `<img src="assets/volleyball_icon.png" width="36" height="36" alt=""><strong>Play</strong>`
        : `<svg width="26" height="26" aria-hidden="true"><use href="#ico-lock"/></svg><strong>Locked</strong>`}
    </button>
  `;
}

function openOpponentDetailsModal(st) {
  if (!st || !st.unlocked || !oppDetailDlg) return;
  const b = st.boss;
  const tierVars = getOppTierVars(b.rank, true);
  const eq = POOL_ATHLETES.find(a => a.id === equippedCharId) || POOL_ATHLETES[6];

  const statRows = ['ATK', 'DEF', 'SPD', 'JMP'].map(k => {
    const val = b.stats[k];
    const diff = val - eq.stats[k];
    const dCls = diff > 0 ? 'pos' : (diff < 0 ? 'neg' : 'eq');
    const dTxt = diff > 0 ? `+${diff}` : (diff < 0 ? `${diff}` : '±0');
    const pct = Math.min(100, Math.round((val / 160) * 100));
    return `
      <div class="r-stat-row">
        <div class="r-stat-hdr">
          <small><svg width="18" height="18"><use href="${STAT_ICON_MAP[k]}"/></svg> ${k}</small>
          <span class="r-stat-val"><b>${val}</b> <span class="r-delta ${dCls}">${dTxt}</span></span>
        </div>
        <div class="r-bar-track"><span class="r-bar-fill" style="width:${pct}%"></span></div>
      </div>
    `;
  }).join('');

  document.getElementById('opp-detail-mount').innerHTML = `
    <div class="opp-dlg-grid" style="${tierVars}">
      <div class="opp-dlg-left">
        <span class="c-diff-pill ${st.diffCls}">${st.diff}</span>
        <img class="opp-dlg-sprite" src="${b.sprite}" alt="${b.name}">
        <strong class="opp-dlg-name">${b.name} ${b.jersey}</strong>
        <span class="opp-dlg-phys">${b.rank} · ${b.pos} · ${b.heightCm}cm</span>
      </div>
      <div>
        <div class="dlg-top-row" style="margin-bottom:8px">
          <h2>${st.code}</h2>
          <button type="button" class="set-x-btn" id="opp-detail-x">✕</button>
        </div>
        <div class="r-stat-list">${statRows}</div>
        <div class="dlg-actions">
          <button type="button" class="dlg-btn-gold fx-foil-wave" id="opp-detail-start">Play →</button>
        </div>
      </div>
    </div>
  `;

  document.getElementById('opp-detail-x').addEventListener('click', () => oppDetailDlg.close());
  document.getElementById('opp-detail-start').addEventListener('click', () => {
    oppDetailDlg.close();
    launchMatchPreview('pve', st);
  });
  if (!oppDetailDlg.open) oppDetailDlg.showModal();
}

function renderCampaign() {
  const st = CAMPAIGN_STAGES[selectedStageIdx] || CAMPAIGN_STAGES[2];
  const atmo = document.getElementById('campaign-atmo-bg');
  if (atmo) atmo.classList.toggle('stadium-env', st.env === 'stadium');

  const mount = document.getElementById('campaign-mount');
  if (!mount) return;

  mount.innerHTML = `
    <div class="cc-layout">
      <div class="cc-grid">
        ${CAMPAIGN_STAGES.map((item, i) => buildStageCardHtml(item, i)).join('')}
      </div>
      <aside class="cc-dossier-panel">
        ${buildCampaignDossierHtml(st)}
      </aside>
    </div>
  `;

  mount.querySelectorAll('[data-stage-pick]').forEach(btn => {
    btn.addEventListener('click', () => {
      selectedStageIdx = Number(btn.dataset.stagePick);
      renderCampaign();
    });
  });

  const detailBtn = document.getElementById('btn-opp-detail');
  if (detailBtn) detailBtn.addEventListener('click', () => openOpponentDetailsModal(st));

  const startBtn = document.getElementById('btn-start-campaign');
  if (startBtn) {
    startBtn.addEventListener('click', () => {
      if (!st.unlocked) return;
      launchMatchPreview('pve', st);
    });
  }
}

// =========================================================================
// SCENE 3: PVP ARENA — OPEN 1V1 COURT FACE-OFF
// =========================================================================
function renderArena() {
  const eq = POOL_ATHLETES.find(c => c.id === equippedCharId) || POOL_ATHLETES[6];
  const rival = RIVALS[selectedRivalIdx] || RIVALS[3];
  const canAfford = walletDiamonds >= selectedStake;

  document.getElementById('challenger-name').textContent = eq.name;
  document.getElementById('challenger-meta').textContent = `${posShort(eq.pos)} ${eq.jersey} · LV.${eq.lv}`;
  document.getElementById('challenger-sprite').src = eq.sprite;

  document.getElementById('rival-name').textContent = rival.plainName;
  document.getElementById('rival-jersey').textContent = `${rival.rank} · ${rival.code} · ${rival.pos}`;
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

  document.getElementById('confirm-wager-btn').disabled = isRolling;
  document.getElementById('enter-arena').disabled = isRolling;
  document.getElementById('arena-cta-label').textContent = canAfford ? 'Play' : 'No ◆';
  document.getElementById('arena-cta-eyebrow').innerHTML = `${selectedStake} ${gemSvg(20)}`;
}

document.getElementById('confirm-wager-btn').addEventListener('click', () => {
  if (isRolling) return;
  isRolling = true;
  document.getElementById('fc-right').classList.add('is-rolling');
  renderArena();

  const candidates = [0, 1, 2, 3].filter(i => i !== selectedRivalIdx);
  const finalIdx = candidates[Math.floor(Math.random() * candidates.length)];
  const delays = [60, 75, 95, 120, 150, 190, 240];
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
// SCENE 4: SCOUTING — SPOTLIGHT + VISUAL PORTRAITS + COMPACT PULLS
// =========================================================================
function renderScouting() {
  const char = POOL_ATHLETES.find(c => c.id === selectedCharId) || POOL_ATHLETES[0];
  syncSharedWalletAndHome();

  document.getElementById('pity-fraction').textContent = `${pityCounter} / ${PITY_CAP}`;
  document.getElementById('pity-fill').style.width = `${Math.min(100, Math.round((pityCounter / PITY_CAP) * 100))}%`;

  // Sync Info Modal
  document.querySelectorAll('.ltab').forEach(b => {
    b.setAttribute('aria-selected', String(b.dataset.ltab === leftTab));
  });
  ['odds', 'pool', 'log'].forEach(k => {
    const panel = document.getElementById(`lpanel-${k}`);
    if (panel) panel.hidden = k !== leftTab;
  });

  document.getElementById('pool-scroll-list').innerHTML = POOL_ATHLETES.map(c => {
    const shortName = c.name.split(' ').pop();
    return `
      <button type="button" class="pool-pcard" data-pick-char="${c.id}">
        <span class="fp-rank">${c.rank}</span>
        <img class="${c.owned ? '' : 'sprite-locked'}" src="${c.sprite}" alt="${c.name}">
        <small>${shortName}</small>
      </button>
    `;
  }).join('');

  document.querySelectorAll('[data-pick-char]').forEach(btn => {
    btn.addEventListener('click', () => {
      selectedCharId = btn.dataset.pickChar;
      renderScouting();
      if (scoutInfoDlg.open) scoutInfoDlg.close();
    });
  });

  document.getElementById('pull-log-list').innerHTML = PULL_LOG.slice(0, 12).map(entry => `
    <div class="log-entry">
      <span>#${entry.pullNo} · [${entry.rank}] ${entry.name}</span>
      <small>${entry.outcome}</small>
    </div>
  `).join('');

  // Visual Portrait Strip (Images instead of text tabs!)
  const featuredList = POOL_ATHLETES.filter(c => c.featured);
  document.getElementById('feat-strip').innerHTML = featuredList.map(f => `
    <button type="button" class="feat-portrait-card" data-feat-id="${f.id}" aria-selected="${f.id === char.id}" title="${f.name}">
      <span class="fp-rank">${f.rank}</span>
      <img src="${f.sprite}" alt="${f.name}">
    </button>
  `).join('');

  document.querySelectorAll('[data-feat-id]').forEach(btn => {
    btn.addEventListener('click', () => {
      selectedCharId = btn.dataset.featId;
      renderScouting();
    });
  });

  const haloColors = {
    S: 'rgba(244, 192, 90, 0.38)',
    A: 'rgba(99, 210, 151, 0.34)',
    B: 'rgba(103, 183, 232, 0.34)',
    C: 'rgba(192, 200, 210, 0.28)'
  };
  const tierHex = { S: '#F4C05A', A: '#63D297', B: '#67B7E8', C: '#C8D0DA' };
  const col = tierHex[char.rank] || '#F4C05A';

  document.getElementById('stage-halo').style.background = `radial-gradient(circle, ${haloColors[char.rank] || haloColors.S} 0%, transparent 72%)`;
  const rarBox = document.getElementById('stage-rarity-box');
  rarBox.textContent = char.rank;
  rarBox.style.color = col;
  rarBox.style.borderColor = col;

  document.getElementById('stage-sprite').src = char.sprite;
  document.getElementById('stage-name').textContent = `${char.name} ${char.jersey}`;
  document.getElementById('stage-role').textContent = `${posShort(char.pos)} · ${char.cm}cm`;

  const ownTag = document.getElementById('stage-own-tag');
  ownTag.className = char.owned ? 'ped-own-tag owned' : 'ped-own-tag';
  ownTag.textContent = char.owned ? 'OWNED' : 'NEW';

  document.getElementById('stage-stats').innerHTML = Object.entries(char.stats).map(([k, v]) => `
    <div class="st-cell"><small>${k}</small> <b>${v}</b></div>
  `).join('');

  const clampedMs = Math.min(MILESTONE_CAP, milestonePulls);
  const msBtn = document.getElementById('ms-claim-btn');
  document.getElementById('ms-fill').style.width = `${Math.round((clampedMs / MILESTONE_CAP) * 100)}%`;

  if (milestoneClaimed) {
    msBtn.disabled = true;
    msBtn.className = 'visual-gauge-card mint-rim';
    document.getElementById('ms-progress-txt').textContent = '✓';
  } else if (milestonePulls >= MILESTONE_CAP) {
    msBtn.disabled = false;
    msBtn.className = 'visual-gauge-card mint-rim ready';
    document.getElementById('ms-progress-txt').textContent = 'CLAIM!';
  } else {
    msBtn.disabled = true;
    msBtn.className = 'visual-gauge-card mint-rim';
    document.getElementById('ms-progress-txt').textContent = `${clampedMs} / ${MILESTONE_CAP}`;
  }
}

document.querySelectorAll('[data-open-sinfo]').forEach(btn => {
  btn.addEventListener('click', () => {
    leftTab = btn.dataset.openSinfo;
    renderScouting();
    if (!scoutInfoDlg.open) scoutInfoDlg.showModal();
  });
});
document.getElementById('sinfo-close').addEventListener('click', () => scoutInfoDlg.close());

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
    outcome: wasOwned ? `+1 ${picked.pos}-${picked.rank}` : 'NEW'
  });

  document.getElementById('rev1-img').src = picked.sprite;
  document.getElementById('rev1-tier').textContent = wasOwned ? `${picked.rank} · +1 STONE` : `${picked.rank} · NEW!`;
  document.getElementById('rev1-name').textContent = `${picked.name} ${picked.jersey}`;
  document.getElementById('rev1-outcome').innerHTML = wasOwned
    ? `<svg class="stone-ico" width="24" height="24"><use href="#ico-stone"/></svg> +1 <b>[${posShort(picked.pos)}-${picked.rank}]</b>`
    : `ATK <b>${picked.stats.ATK}</b> · DEF <b>${picked.stats.DEF}</b> · SPD <b>${picked.stats.SPD}</b> · JMP <b>${picked.stats.JMP}</b>`;

  const eqBtn = document.getElementById('rev1-equip');
  eqBtn.disabled = equippedCharId === picked.id;
  eqBtn.textContent = equippedCharId === picked.id ? 'Equipped ✓' : 'Equip';
  eqBtn.onclick = () => {
    equippedCharId = picked.id;
    eqBtn.textContent = 'Equipped ✓';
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
      outcome: wasOwned ? `+1 ${picked.pos}-${picked.rank}` : 'NEW'
    });
    batch.push({ picked, wasOwned });
  }

  document.getElementById('rev10-new-pill').textContent = `NEW ${newCount}`;
  document.getElementById('rev10-stone-pill').innerHTML = `+${stoneCount} <svg class="stone-ico" width="20" height="20"><use href="#ico-stone"/></svg>`;

  document.getElementById('rev10-grid').innerHTML = batch.map(({ picked, wasOwned }) => {
    const tagHtml = wasOwned
      ? `<span class="rev10-tag dup">+1 <svg class="stone-ico" width="13" height="13" aria-hidden="true"><use href="#ico-stone"/></svg></span>`
      : `<span class="rev10-tag is-new">NEW</span>`;
    return `
      <div class="rev10-card r-${picked.rank.toLowerCase()}">
        <div class="rev10-top">
          <span class="rev10-rar">${picked.rank}</span>
          ${tagHtml}
        </div>
        <div class="rev10-fig">
          <img src="${picked.sprite}" alt="${picked.name}">
        </div>
        <b class="rev10-name">${picked.name}</b>
      </div>
    `;
  }).join('');

  renderScouting();
  renderRoster();
  renderInventory();
  renderArena();
  if (!rev10Dlg.open) rev10Dlg.showModal();
}

// =========================================================================
// SCENE 5: PLAYERS — OPEN COURT SHOWCASE + PORTRAIT CAROUSEL
// =========================================================================
function buildPoolRingHtml(sel) {
  const usedPts = sel.owned ? Math.max(0, sel.growth - sel.remPool) : 0;
  const isMax = sel.owned && usedPts >= sel.growth;
  const ratio = Math.min(1, usedPts / sel.growth);
  const r = 43;
  const circ = +(2 * Math.PI * r).toFixed(2);
  const offset = +(circ * (1 - ratio)).toFixed(2);

  return `
    <div class="r-pool-ring-cluster" title="Pool: ${usedPts} / ${sel.growth}">
      <div class="r-ring-wrap">
        <svg class="r-ring-svg" viewBox="0 0 104 104" aria-hidden="true">
          <circle class="r-ring-bg" cx="52" cy="52" r="${r}"></circle>
          <circle class="r-ring-fg" cx="52" cy="52" r="${r}" stroke-dasharray="${circ}" stroke-dashoffset="${offset}"></circle>
        </svg>
        <div class="r-ring-center">
          <b>${isMax ? 'MAX' : `+${usedPts}`}</b>
          <small>/${sel.growth}</small>
        </div>
      </div>
    </div>
  `;
}

function buildRosterStatRows(sel, eq) {
  const isEq = sel.id === eq.id && sel.owned;
  return ['ATK', 'DEF', 'SPD', 'JMP'].map(k => {
    const val = sel.stats[k];
    const diff = val - eq.stats[k];
    let deltaHtml = '';
    if (isEq) deltaHtml = `<span class="r-delta eq">★</span>`;
    else if (diff > 0) deltaHtml = `<span class="r-delta pos">+${diff}</span>`;
    else if (diff < 0) deltaHtml = `<span class="r-delta neg">${diff}</span>`;
    else deltaHtml = `<span class="r-delta eq">±0</span>`;
    const pct = Math.min(100, Math.round((val / 200) * 100));
    return `
      <div class="r-stat-row">
        <div class="r-stat-hdr">
          <small><svg width="18" height="18" aria-hidden="true"><use href="${STAT_ICON_MAP[k]}"/></svg>${k}</small>
          <span class="r-stat-val"><b>${val}</b>${deltaHtml}</span>
        </div>
        <div class="r-bar-track"><i class="r-bar-fill${sel.owned ? '' : ' locked-fill'}" style="width:${pct}%"></i></div>
      </div>
    `;
  }).join('');
}

const STAT_UPGRADE_STEP = 2;
const STAT_UPGRADE_COST = 30;

function ensureAthleteStatFloors(c) {
  if (c.minStats) return;
  const spent = Math.max(0, (c.growth || 0) - (c.remPool || 0));
  const perStatRefund = Math.floor(spent / 4);
  c.minStats = {
    ATK: Math.max(40, c.stats.ATK - perStatRefund),
    DEF: Math.max(40, c.stats.DEF - perStatRefund),
    SPD: Math.max(40, c.stats.SPD - perStatRefund),
    JMP: Math.max(40, c.stats.JMP - perStatRefund)
  };
}

function renderRoster() {
  const eq = POOL_ATHLETES.find(c => c.id === equippedCharId) || POOL_ATHLETES[6];
  syncSharedWalletAndHome();

  // Owned athletes only — clean, uncluttered Player Management list
  const rarityOrder = { S: 0, A: 1, B: 2, C: 3 };
  const owned = POOL_ATHLETES.filter(c => c.owned).sort((a, b) => {
    const aEq = a.id === equippedCharId ? 1 : 0;
    const bEq = b.id === equippedCharId ? 1 : 0;
    if (bEq !== aEq) return bEq - aEq;
    if (rarityOrder[a.rank] !== rarityOrder[b.rank]) return rarityOrder[a.rank] - rarityOrder[b.rank];
    return b.lv - a.lv;
  });

  const mount = document.getElementById('roster-mount');
  if (!mount) return;

  mount.innerHTML = `
    <div class="pm-layout">
      <div class="pm-header">
        <div class="pm-header-left">
          <span class="pm-count-pill">${owned.length} OWNED</span>
          <span class="pm-hint">Tap a player to upgrade</span>
        </div>
        <button type="button" class="pm-scout-link" id="pm-go-scout">
          <span>Scout New</span>
          <b>›</b>
        </button>
      </div>

      <div class="pm-grid">
        ${owned.map(c => {
          const isEq = c.id === eq.id;
          const ovr = Math.round((c.stats.ATK + c.stats.DEF + c.stats.SPD + c.stats.JMP) / 4);
          const tierTheme = `tier-theme-${c.rank.toLowerCase()}`;
          return `
            <button type="button" class="pm-card ${tierTheme}${isEq ? ' is-active' : ''}" data-open-player="${c.id}">
              <div class="pm-card-top">
                <span class="rar-crest rar-${c.rank.toLowerCase()}">${c.rank}</span>
                ${isEq
                  ? `<span class="pm-badge active">★ ACTIVE</span>`
                  : (c.bt > 0 ? `<span class="pm-badge bt">BT +${c.bt}</span>` : `<span class="pm-badge pos">${posShort(c.pos)}</span>`)}
              </div>
              <div class="pm-card-fig">
                <span class="pm-fig-glow"></span>
                <img src="${c.sprite}" alt="${c.name}">
              </div>
              <div class="pm-card-foot">
                <strong class="pm-card-name">${c.name}</strong>
                <div class="pm-card-meta">
                  <span>${posShort(c.pos)} · LV.${c.lv}</span> <b>OVR ${ovr}</b>
                </div>
              </div>
            </button>
          `;
        }).join('')}
      </div>
    </div>
  `;

  mount.querySelectorAll('[data-open-player]').forEach(btn => {
    btn.addEventListener('click', () => {
      rosterSelectedId = btn.dataset.openPlayer;
      renderPlayerUpdate();
      setMode('player-update');
    });
  });

  const scoutBtn = document.getElementById('pm-go-scout');
  if (scoutBtn) scoutBtn.addEventListener('click', () => setMode('scouting'));

  if (activeMode === 'player-update') {
    renderPlayerUpdate();
  }
}

function renderPlayerUpdate() {
  const eq = POOL_ATHLETES.find(c => c.id === equippedCharId) || POOL_ATHLETES[6];
  const owned = POOL_ATHLETES.filter(c => c.owned);
  const sel = owned.find(c => c.id === rosterSelectedId) || eq;
  rosterSelectedId = sel.id;
  ensureAthleteStatFloors(sel);

  const isEq = sel.id === eq.id;
  const selSlot = getStoneSlotForChar(sel);
  const selStoneQty = selSlot ? selSlot.count : 0;

  syncSharedWalletAndHome();

  const rarCls = `rar-${sel.rank.toLowerCase()}`;
  const tierThemeCls = `tier-theme-${sel.rank.toLowerCase()}`;
  const ovr = Math.round((sel.stats.ATK + sel.stats.DEF + sel.stats.SPD + sel.stats.JMP) / 4);
  const btVal = sel.bt || 0;
  const btPipsHtml = [1, 2, 3, 4, 5].map(n => `<i class="pu-bt-pip${n <= btVal ? ' on' : ''}"></i>`).join('');

  const canSpendGold = walletGold >= STAT_UPGRADE_COST;
  const hasPool = sel.remPool > 0;

  const statDefs = [
    { key: 'ATK', label: 'ATK' },
    { key: 'DEF', label: 'DEF' },
    { key: 'SPD', label: 'SPD' },
    { key: 'JMP', label: 'JMP' }
  ];

  const statRowsHtml = statDefs.map(({ key, label }) => {
    const val = sel.stats[key];
    const minVal = sel.minStats[key];
    const pct = Math.min(100, Math.round((val / 200) * 100));
    const canUp = hasPool && canSpendGold && val < 200;
    const canDown = val > minVal && sel.remPool < sel.growth;
    return `
      <div class="pu-stat-row">
        <div class="pu-stat-main">
          <div class="pu-stat-top">
            <span class="pu-stat-lbl">${label}</span>
            <b class="pu-stat-val">${val}</b>
          </div>
          <div class="pu-bar-track">
            <span class="pu-bar-fill" style="width:${pct}%"></span>
          </div>
        </div>
        <div class="pu-stepper">
          <button type="button" class="pu-step-btn minus" data-stat-down="${key}" ${canDown ? '' : 'disabled'} aria-label="Decrease ${label}">−</button>
          <button type="button" class="pu-step-btn plus" data-stat-up="${key}" ${canUp ? '' : 'disabled'} aria-label="Increase ${label}">+</button>
        </div>
      </div>
    `;
  }).join('');

  let btBtnCls = 'pu-bt-cta';
  let btBtnTxt = 'Breakthrough';
  let btDisabled = false;
  if (btVal >= 5) {
    btBtnCls = 'pu-bt-cta is-max';
    btBtnTxt = 'MAX BT ✓';
    btDisabled = true;
  } else if (selStoneQty > 0) {
    btBtnCls = 'pu-bt-cta bt-ready fx-foil-wave';
    btBtnTxt = `Breakthrough +${btVal + 1}`;
  } else {
    btBtnCls = 'pu-bt-cta shop-mode';
    btBtnTxt = 'Get Stone ›';
  }

  const mount = document.getElementById('player-update-mount');
  if (!mount) return;

  mount.innerHTML = `
    <div class="pu-split ${tierThemeCls}">
      <!-- LEFT HALF (50%): CHARACTER SHOWCASE -->
      <section class="pu-left">
        <div class="pu-id-bar">
          <span class="rar-crest ${rarCls}">${sel.rank}</span>
          <div class="pu-id-text">
            <h2>${sel.name}</h2>
            <span>${posShort(sel.pos)} ${sel.jersey} · LV.${sel.lv}</span>
          </div>
          <div class="pu-ovr-pill">
            <small>OVR</small>
            <b>${ovr}</b>
          </div>
        </div>

        <div class="pu-hero-stage">
          <span class="pu-stage-glow"></span>
          <span class="lobby-floor-shadow" style="bottom:8px"></span>
          <img src="${sel.sprite}" alt="${sel.name}">
        </div>

        <div class="pu-left-actions">
          <button type="button" class="pu-equip-btn${isEq ? ' is-equipped' : ''}" id="btn-pu-equip" ${isEq ? 'disabled' : ''}>
            <span>${isEq ? '★ Active On Court' : 'Equip To Court'}</span>
          </button>
        </div>
      </section>

      <!-- RIGHT HALF (50%): STAT UPGRADE (+) & BREAKTHROUGH -->
      <section class="pu-right">
        <div class="pu-pool-bar">
          <div class="pu-pool-copy">
            <span>STAT POOL</span>
            <b>${sel.remPool} / ${sel.growth}</b>
          </div>
          <span class="pu-cost-chip">
            +${STAT_UPGRADE_STEP} · ${STAT_UPGRADE_COST}
            <svg class="coin-ico" width="18" height="18" aria-hidden="true"><use href="#ico-coin"/></svg>
          </span>
        </div>

        <div class="pu-stat-list">
          ${statRowsHtml}
        </div>

        <div class="pu-bt-card">
          <button type="button" class="pu-stone-btn" id="pu-open-bag" title="Open Crystal Bag">
            <svg class="stone-ico" width="38" height="38" aria-hidden="true"><use href="#ico-crystal-lg"/></svg>
            <div class="pu-stone-meta">
              <div class="pu-stone-row">
                <span>${posShort(sel.pos)}-${sel.rank}</span>
                <b>×${selStoneQty}</b>
              </div>
              <span class="pu-bt-pips">${btPipsHtml}</span>
            </div>
          </button>
          <button type="button" class="${btBtnCls}" id="btn-pu-breakthrough" ${btDisabled ? 'disabled' : ''}>
            <span>${btBtnTxt}</span>
          </button>
        </div>
      </section>
    </div>
  `;

  document.getElementById('btn-pu-equip').addEventListener('click', () => {
    equippedCharId = sel.id;
    renderRoster();
    renderPlayerUpdate();
    renderArena();
  });

  mount.querySelectorAll('[data-stat-down]').forEach(btn => {
    btn.addEventListener('click', () => {
      const k = btn.dataset.statDown;
      const minVal = sel.minStats[k];
      if (sel.stats[k] <= minVal || sel.remPool >= sel.growth) return;
      const step = Math.min(STAT_UPGRADE_STEP, sel.stats[k] - minVal, sel.growth - sel.remPool);
      const prevSpent = sel.growth - sel.remPool;
      sel.stats[k] -= step;
      sel.remPool += step;
      walletGold += STAT_UPGRADE_COST;
      const nextSpent = sel.growth - sel.remPool;
      if (Math.floor(nextSpent / 10) < Math.floor(prevSpent / 10)) {
        sel.lv = Math.max(1, sel.lv - 1);
      }
      renderRoster();
      renderPlayerUpdate();
      renderArena();
    });
  });

  mount.querySelectorAll('[data-stat-up]').forEach(btn => {
    btn.addEventListener('click', () => {
      const k = btn.dataset.statUp;
      if (sel.remPool <= 0 || walletGold < STAT_UPGRADE_COST || sel.stats[k] >= 200) return;
      const step = Math.min(STAT_UPGRADE_STEP, sel.remPool, 200 - sel.stats[k]);
      const prevSpent = sel.growth - sel.remPool;
      sel.stats[k] += step;
      sel.remPool -= step;
      walletGold = Math.max(0, walletGold - STAT_UPGRADE_COST);
      const nextSpent = sel.growth - sel.remPool;
      if (Math.floor(nextSpent / 10) > Math.floor(prevSpent / 10)) {
        sel.lv += 1;
      }
      renderRoster();
      renderPlayerUpdate();
      renderArena();
    });
  });

  document.getElementById('pu-open-bag').addEventListener('click', () => {
    openStoneBagScene(`${sel.pos} - ${sel.rank}`);
  });

  document.getElementById('btn-pu-breakthrough').addEventListener('click', () => {
    if (sel.bt >= 5) return;
    if (selSlot && selSlot.count > 0) {
      selSlot.count -= 1;
      sel.bt += 1;
      sel.growth += 20;
      sel.remPool += 20;
      sel.stats.ATK = Math.min(200, sel.stats.ATK + 2);
      sel.stats.JMP = Math.min(200, sel.stats.JMP + 2);
      sel.stats.DEF = Math.min(200, sel.stats.DEF + 1);
      renderRoster();
      renderPlayerUpdate();
      renderInventory();
      renderArena();
      openNotice(`BT +${sel.bt} / 5`, `${sel.name} · +2 ATK · +2 JMP · +1 DEF · +20 Pool`);
      return;
    }
    if (selSlot) openStoneBagScene(selSlot.key);
  });
}

// =========================================================================
// SCENE 6: BAG — VISUAL CRYSTAL LANES + 3-SOCKET ALCHEMY STAGE
// =========================================================================
function buildStoneTileHtml(slot, selKey) {
  const isSel = slot.key === selKey;
  const hasQty = slot.count > 0;
  const tierTheme = `tier-theme-${slot.rank.toLowerCase()}`;
  const rankBadge = slot.rank === 'D' ? 'D-' : slot.rank;

  return `
    <button type="button" class="scard ${tierTheme}${hasQty ? ' has-qty' : ' is-empty'}${isSel ? ' is-selected' : ''}" data-stone-pick="${slot.key}">
      <div class="scard-top">
        <span class="scard-rar">${rankBadge}</span>
        <span class="scard-qty">×${slot.count}</span>
      </div>
      <svg class="scard-crystal" aria-hidden="true"><use href="#ico-crystal-lg"/></svg>
    </button>
  `;
}

function buildAlchemySocketsHtml(reqCount, ownedCount, pal) {
  const sockets = [];
  for (let i = 0; i < reqCount; i++) {
    const filled = ownedCount > i;
    sockets.push(`
      <span class="crystal-socket${filled ? ' filled' : ''}" style="--node-col:${pal.col};--node-line:${pal.line};--node-soft:${pal.soft}">
        <svg aria-hidden="true"><use href="#ico-crystal-lg"/></svg>
      </span>
    `);
  }
  return sockets.join('');
}

function buildInventoryInspectorHtml(selSlot) {
  const topBarHtml = `
    <div class="alchemy-top-bar">
      <div class="inv-mode-tabs" role="tablist">
        <button type="button" class="inv-mtab${activeInvMode === 'tierup' ? ' active' : ''}" data-imode="tierup">3 → 1</button>
        <button type="button" class="inv-mtab${activeInvMode === 'transmute' ? ' active' : ''}" data-imode="transmute">2 → 1</button>
      </div>
      <button type="button" class="demo-plus-chip" id="btn-demo-add-stones" title="Add +3 Demo Crystals">+3</button>
    </div>
  `;

  if (activeInvMode === 'transmute' && selSlot.rank !== 'D') {
    const altPositions = ['WS', 'MB', 'S'].filter(p => p !== selSlot.pos);
    const activeTargetPos = altPositions.includes(transmutePos) ? transmutePos : altPositions[0];
    const dstSlot = getTransmuteTargetSlot(selSlot);
    const goldCost = selSlot.rank === 'S' ? 400 : (selSlot.rank === 'A' ? 200 : 80);
    const lucky = luckyBonusByKey[`tr_${selSlot.key}`] || 0;
    const finalRate = Math.min(100, 80 + lucky);
    const pal = TIER_PALETTE[selSlot.rank] || TIER_PALETTE.C;
    const canExecute = selSlot.count >= 2 && walletGold >= goldCost && dstSlot;

    return `
      ${topBarHtml}
      <div class="fuse-rpos-bar">
        ${altPositions.map(p => `<button type="button" class="fuse-rchip${activeTargetPos === p ? ' active' : ''}" data-tpos="${p}">→ ${posShort(p)}</button>`).join('')}
      </div>
      <div class="alchemy-stage">
        <div class="socket-cluster">
          <div class="socket-row">${buildAlchemySocketsHtml(2, selSlot.count, pal)}</div>
          <b class="socket-lbl">${posShort(selSlot.pos)}-${selSlot.rank} (${Math.min(2, selSlot.count)}/2)</b>
        </div>
        <div class="fuse-odds-bridge">
          <div class="fuse-rate-ring"><strong>${finalRate}%</strong><small>→</small></div>
          ${lucky > 0 ? `<span class="fuse-bonus-pill">+${lucky}%</span>` : ''}
        </div>
        <div class="output-orb">
          <div class="output-orb-box" style="--node-col:${pal.col};--node-line:${pal.line};--node-soft:${pal.soft}">
            <svg aria-hidden="true"><use href="#ico-crystal-lg"/></svg>
          </div>
          <b class="socket-lbl">${dstSlot ? `${posShort(dstSlot.pos)}-${dstSlot.rank}` : posShort(activeTargetPos)}</b>
        </div>
      </div>
      <div class="fuse-toast ${lastFusionBanner.tone}">${lastFusionBanner.tone === 'neutral' ? `2 × ${posShort(selSlot.pos)}-${selSlot.rank} → 1 × ${dstSlot ? `${posShort(dstSlot.pos)}-${dstSlot.rank}` : posShort(activeTargetPos)}` : lastFusionBanner.text}</div>
      <button type="button" class="compact-gold-cta fx-foil-wave" id="btn-execute-fuse" ${canExecute ? '' : 'disabled'}>
        <strong>Convert</strong>
        <span class="cta-cost-badge">${goldCost} <svg class="coin-ico" width="20" height="20"><use href="#ico-coin"/></svg></span>
      </button>
    `;
  }

  const rule = FUSION_RULES[selSlot.rank];
  const dstSlot = getFusionTargetSlot(selSlot);
  if (!rule || !dstSlot) {
    const palS = TIER_PALETTE.S;
    return `
      ${topBarHtml}
      <div class="alchemy-stage" style="grid-template-columns:1fr">
        <div class="output-orb">
          <div class="output-orb-box" style="--node-col:${palS.col};--node-line:${palS.line};--node-soft:${palS.soft}">
            <svg aria-hidden="true"><use href="#ico-crystal-lg"/></svg>
          </div>
          <b class="socket-lbl">${posShort(selSlot.pos)}-S · MAX (×${selSlot.count})</b>
        </div>
      </div>
      <button type="button" class="compact-gold-cta fx-foil-wave" data-imode="transmute">
        <strong>2 → 1 Convert</strong>
      </button>
    `;
  }

  const srcPal = TIER_PALETTE[selSlot.rank] || TIER_PALETTE.C;
  const dstPal = TIER_PALETTE[dstSlot.rank] || TIER_PALETTE.B;
  const lucky = luckyBonusByKey[selSlot.key] || 0;
  const finalRate = Math.min(100, rule.baseRate + lucky);
  const canExecute = selSlot.count >= rule.req && walletGold >= rule.goldCost;

  return `
    ${topBarHtml}
    <div class="alchemy-stage">
      <div class="socket-cluster">
        <div class="socket-row">${buildAlchemySocketsHtml(3, selSlot.count, srcPal)}</div>
        <b class="socket-lbl">${posShort(selSlot.pos)}-${selSlot.rank === 'D' ? 'D-' : selSlot.rank} (${Math.min(3, selSlot.count)}/3)</b>
      </div>
      <div class="fuse-odds-bridge">
        <div class="fuse-rate-ring"><strong>${finalRate}%</strong><small>→</small></div>
        ${lucky > 0 ? `<span class="fuse-bonus-pill">+${lucky}%</span>` : ''}
      </div>
      <div class="output-orb">
        <div class="output-orb-box" style="--node-col:${dstPal.col};--node-line:${dstPal.line};--node-soft:${dstPal.soft}">
          <svg aria-hidden="true"><use href="#ico-crystal-lg"/></svg>
        </div>
        <b class="socket-lbl">${posShort(dstSlot.pos)}-${dstSlot.rank}</b>
      </div>
    </div>
    <div class="fuse-toast ${lastFusionBanner.tone}">${lastFusionBanner.tone === 'neutral' ? `3 × ${posShort(selSlot.pos)}-${selSlot.rank === 'D' ? 'D-' : selSlot.rank} → 1 × ${posShort(dstSlot.pos)}-${dstSlot.rank}` : lastFusionBanner.text}</div>
    <button type="button" class="compact-gold-cta fx-foil-wave" id="btn-execute-fuse" ${canExecute ? '' : 'disabled'}>
      <strong>Fuse</strong>
      <span class="cta-cost-badge">${rule.goldCost} <svg class="coin-ico" width="20" height="20"><use href="#ico-coin"/></svg></span>
    </button>
  `;
}

function handleExecuteFusion(srcSlot) {
  if (activeInvMode === 'transmute' && srcSlot.rank !== 'D') {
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
      lastFusionBanner = { tone: 'ok', text: `✦ +1 ${posShort(dstSlot.pos)}-${dstSlot.rank}!` };
    } else {
      srcSlot.count -= 1;
      luckyBonusByKey[luckyKey] = lucky + 10;
      lastFusionBanner = { tone: 'fail', text: `+10% Lucky (${Math.min(100, finalRate + 10)}%)` };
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
  if (Math.random() * 100 < finalRate) {
    srcSlot.count -= rule.req;
    dstSlot.count += 1;
    luckyBonusByKey[srcSlot.key] = 0;
    lastFusionBanner = { tone: 'ok', text: `✦ +1 ${posShort(dstSlot.pos)}-${dstSlot.rank}!` };
  } else {
    srcSlot.count -= (rule.req - 1);
    luckyBonusByKey[srcSlot.key] = lucky + rule.failBonus;
    lastFusionBanner = { tone: 'fail', text: `+${rule.failBonus}% Lucky (${Math.min(100, finalRate + rule.failBonus)}%)` };
  }
  renderInventory();
  renderRoster();
  renderScouting();
}

function renderInventory() {
  syncSharedWalletAndHome();

  const selSlot = STONE_SLOTS.find(s => s.key === selectedStoneKey) || STONE_SLOTS[9];
  const tierTheme = `tier-theme-${selSlot.rank.toLowerCase()}`;
  const lanes = [
    ['WS', 'WS'],
    ['MB', 'MB'],
    ['S',  'SET']
  ];

  const mount = document.getElementById('inventory-mount');
  mount.innerHTML = `
    <div class="ic-layout">
      <section class="ic-lanes-col">
        ${lanes.map(([posCode, posTitle]) => {
          const rowSlots = STONE_SLOTS.filter(s => s.pos === posCode);
          const rowOwned = rowSlots.reduce((a, x) => a + x.count, 0);
          return `
            <div class="ic-lane">
              <div class="ic-lane-hdr">
                <b>${posTitle}</b>
                <span>×${rowOwned}</span>
              </div>
              <div class="ic-lane-cards${posCode === 'WS' ? '' : ' cols-4'}">
                ${rowSlots.map(s => buildStoneTileHtml(s, selSlot.key)).join('')}
              </div>
            </div>
          `;
        }).join('')}
      </section>

      <aside class="ia-inspector-panel ${tierTheme}">
        ${buildInventoryInspectorHtml(selSlot)}
      </aside>
    </div>
  `;

  mount.querySelectorAll('[data-stone-pick]').forEach(btn => {
    btn.addEventListener('click', () => {
      selectedStoneKey = btn.dataset.stonePick;
      const picked = STONE_SLOTS.find(s => s.key === selectedStoneKey);
      if (picked && FUSION_RULES[picked.rank]) {
        const dst = getFusionTargetSlot(picked);
        if (dst) lastFusionBanner = { tone: 'neutral', text: `3 × ${posShort(picked.pos)}-${picked.rank} → 1 × ${posShort(dst.pos)}-${dst.rank}` };
      }
      renderInventory();
    });
  });

  mount.querySelectorAll('[data-imode]').forEach(btn => {
    btn.addEventListener('click', () => {
      activeInvMode = btn.dataset.imode;
      lastFusionBanner.tone = 'neutral';
      renderInventory();
    });
  });

  mount.querySelectorAll('[data-tpos]').forEach(btn => {
    btn.addEventListener('click', () => {
      transmutePos = btn.dataset.tpos;
      lastFusionBanner.tone = 'neutral';
      renderInventory();
    });
  });

  const demoBtn = document.getElementById('btn-demo-add-stones');
  if (demoBtn) {
    demoBtn.addEventListener('click', () => {
      selSlot.count += 3;
      walletGold += 500;
      lastFusionBanner = { tone: 'ok', text: `+3 ${posShort(selSlot.pos)}-${selSlot.rank}` };
      renderInventory();
      renderRoster();
    });
  }

  const execBtn = document.getElementById('btn-execute-fuse');
  if (execBtn) execBtn.addEventListener('click', () => handleExecuteFusion(selSlot));
}

// =========================================================================
// NAVIGATION, FLOATING DOCK & MODAL WIRING
// =========================================================================
function setMode(mode) {
  const validModes = ['home', 'campaign', 'arena', 'scouting', 'roster', 'player-update', 'inventory', 'match'];
  activeMode = validModes.includes(mode) ? mode : 'home';

  if (activeMode === 'player-update') {
    renderPlayerUpdate();
  }

  const screenMap = {
    home: 'screen-home',
    campaign: 'screen-campaign',
    arena: 'screen-arena',
    scouting: 'screen-scouting',
    roster: 'screen-roster',
    'player-update': 'screen-player-update',
    inventory: 'screen-inventory',
    match: 'screen-match'
  };
  for (const [k, id] of Object.entries(screenMap)) {
    const el = document.getElementById(id);
    if (el) el.hidden = k !== activeMode;
  }

  document.body.classList.toggle('in-match-mode', activeMode === 'match');

  const homeAcct = document.getElementById('hud-home-acct');
  const subNav = document.getElementById('hud-sub-nav');
  if (homeAcct && subNav) {
    homeAcct.hidden = activeMode !== 'home';
    subNav.hidden = activeMode === 'home';
  }

  const titleMap = {
    campaign: 'PVE',
    arena: 'PVP',
    scouting: 'SCOUTING',
    roster: 'PLAYERS',
    'player-update': 'PLAYERS',
    inventory: 'BAG'
  };
  const hudTitle = document.getElementById('hud-scene-title');
  if (hudTitle && titleMap[activeMode]) {
    hudTitle.textContent = titleMap[activeMode];
  }

  const navHighlight = activeMode === 'player-update' ? 'roster' : activeMode;
  document.querySelectorAll('.dock-tab[data-dock-nav]').forEach(tab => {
    tab.classList.toggle('active', tab.dataset.dockNav === navHighlight);
  });
  document.querySelectorAll('.insp-tabs button').forEach(b => {
    b.setAttribute('aria-selected', String(b.dataset.mode === navHighlight));
  });
  document.querySelectorAll('[data-quick-scene]').forEach(b => {
    b.classList.toggle('active', b.dataset.quickScene === navHighlight);
  });

  const tagMap = {
    home: 'HOME',
    campaign: 'PVE',
    arena: 'PVP',
    scouting: 'SCOUTING',
    roster: 'PLAYER MANAGEMENT',
    'player-update': 'PLAYER UPDATE',
    inventory: 'BAG',
    match: 'MATCH HUD'
  };
  const inspTag = document.getElementById('insp-screen-tag');
  if (inspTag) inspTag.textContent = tagMap[activeMode] || 'HOME';

  applyResponsiveStageScale();
}

function openNotice(title, body) {
  dlgSecondary.hidden = true;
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

function openStoneBagScene(preferKey) {
  if (preferKey) selectedStoneKey = preferKey;
  renderInventory();
  setMode('inventory');
}

document.querySelectorAll('.dock-tab[data-dock-nav]').forEach(tab => {
  tab.addEventListener('click', () => setMode(tab.dataset.dockNav));
});
document.querySelectorAll('.js-go-home').forEach(b => b.addEventListener('click', () => {
  if (b.id === 'hud-sub-nav' && activeMode === 'player-update') {
    setMode('roster');
    return;
  }
  setMode('home');
}));
document.getElementById('go-campaign').addEventListener('click', () => setMode('campaign'));
document.getElementById('go-campaign-chip').addEventListener('click', () => setMode('campaign'));
document.getElementById('go-arena').addEventListener('click', () => setMode('arena'));
document.getElementById('go-scouting').addEventListener('click', () => setMode('scouting'));

document.getElementById('demo-topup-btn').addEventListener('click', addDemoDiamonds);
document.getElementById('quick-topup-btn').addEventListener('click', () => {
  addDemoDiamonds();
  if (scenesDlg.open) scenesDlg.close();
});

document.querySelectorAll('.ltab').forEach(b => {
  b.addEventListener('click', () => {
    leftTab = b.dataset.ltab;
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
    openNotice('+1 [WS-A]', 'Added to Crystal Bag');
  }
});

document.getElementById('btn-recruit-1').addEventListener('click', handleSingleScout);
document.getElementById('btn-recruit-10').addEventListener('click', handleTenScout);
document.getElementById('rev1-close').addEventListener('click', () => rev1Dlg.close());
document.getElementById('rev1-again').addEventListener('click', handleSingleScout);
document.getElementById('rev10-close').addEventListener('click', () => rev10Dlg.close());
const rev10XBtn = document.getElementById('rev10-x');
if (rev10XBtn) rev10XBtn.addEventListener('click', () => rev10Dlg.close());
document.getElementById('rev10-again').addEventListener('click', handleTenScout);
document.getElementById('rev10-open-bag').addEventListener('click', () => {
  rev10Dlg.close();
  openStoneBagScene();
});

document.querySelectorAll('.insp-tabs button').forEach(b => {
  b.addEventListener('click', () => setMode(b.dataset.mode));
});
document.querySelectorAll('.wager-placard').forEach(c => {
  c.addEventListener('click', () => {
    selectedStake = Number(c.dataset.stake);
    renderArena();
  });
});
document.getElementById('enter-arena').addEventListener('click', () => {
  if (walletDiamonds < selectedStake) {
    openSharedOverlay('warn-gem');
    return;
  }
  launchMatchPreview('pvp');
});

document.querySelectorAll('.insp-sizes button[data-vp]').forEach(btn => {
  btn.addEventListener('click', () => {
    document.querySelectorAll('.insp-sizes button[data-vp]').forEach(b => b.classList.remove('active'));
    btn.classList.add('active');
    activeViewport = btn.dataset.vp || 'fill';
    applyResponsiveStageScale();
  });
});

function setCleanMode(clean) {
  document.body.classList.toggle('clean-mode', clean);
  document.body.classList.toggle('force-inspector', !clean);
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
  const inspHidden = document.body.classList.contains('clean-mode') || document.body.classList.contains('auto-hide-inspector');
  setCleanMode(!inspHidden);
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
document.getElementById('bgm-slider').addEventListener('input', e => {
  document.getElementById('bgm-val').textContent = `${e.target.value}%`;
});
document.getElementById('sfx-slider').addEventListener('input', e => {
  document.getElementById('sfx-val').textContent = `${e.target.value}%`;
});
document.querySelectorAll('[data-input-mode]').forEach(btn => {
  btn.addEventListener('click', () => {
    document.querySelectorAll('[data-input-mode]').forEach(b => b.classList.toggle('active', b === btn));
  });
});

// =========================================================================
// SCENE 7: ILLUSTRATED MATCH HUD & OVERLAYS
// =========================================================================
let matchContext = {
  mode: 'pve',
  spikeMode: 'MEDIUM',
  hudScale: 100,
  moveStyle: 'split'
};

document.addEventListener('pointerdown', e => {
  const target = e.target.closest('button:not(:disabled)');
  if (!target) return;
  const rect = target.getBoundingClientRect();
  if (!rect.width || !rect.height) return;
  const rip = document.createElement('span');
  rip.className = 'ui-tap-ripple';
  const scaleVar = target.closest('.nt-dialog') ? '--dlg-scale' : '--ui-scale';
  const scale = parseFloat(document.documentElement.style.getPropertyValue(scaleVar)) || 1;
  rip.style.left = `${(e.clientX - rect.left) / scale}px`;
  rip.style.top = `${(e.clientY - rect.top) / scale}px`;
  target.appendChild(rip);
  setTimeout(() => rip.remove(), 340);
});

function launchMatchPreview(kind, stObj) {
  matchContext.mode = kind || 'pve';
  const eq = POOL_ATHLETES.find(a => a.id === equippedCharId) || POOL_ATHLETES[6];
  document.getElementById('m-sb-p1').textContent = eq.name.split(' ').pop().toUpperCase();

  if (kind === 'pvp') {
    const rv = RIVALS[selectedRivalIdx] || RIVALS[3];
    document.getElementById('m-sb-p2').textContent = rv.plainName.split(' ').pop().toUpperCase();
  } else {
    const st = stObj || CAMPAIGN_STAGES[selectedStageIdx] || CAMPAIGN_STAGES[2];
    document.getElementById('m-sb-p2').textContent = st.boss.name.split(' ').pop().toUpperCase();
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

const protoDock = document.getElementById('m-proto-dock');
const popupsToggleBtn = document.getElementById('btn-toggle-popups');
popupsToggleBtn.addEventListener('click', () => {
  protoDock.hidden = !protoDock.hidden;
  popupsToggleBtn.textContent = protoDock.hidden ? 'Popups ▾' : 'Popups ▴';
});

document.getElementById('m-spike-lbl').addEventListener('click', e => {
  e.stopPropagation();
  const order = ['LIGHT', 'MEDIUM', 'STRONG'];
  matchContext.spikeMode = order[(order.indexOf(matchContext.spikeMode) + 1) % order.length];
  document.getElementById('m-spike-lbl').textContent = matchContext.spikeMode[0];
});

document.querySelectorAll('[data-sim-act]').forEach(btn => {
  btn.addEventListener('click', () => {
    const act = btn.dataset.simAct;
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

const customSheet = document.getElementById('m-custom-ui-sheet');
document.getElementById('btn-match-custom').addEventListener('click', () => {
  customSheet.hidden = false;
});
document.getElementById('m-hud-scale-slider').addEventListener('input', e => {
  const v = Number(e.target.value);
  matchContext.hudScale = v;
  document.getElementById('m-hud-scale-val').textContent = `${v}%`;
  document.getElementById('m-scale-badge').textContent = `${v}%`;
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
  document.getElementById('m-scale-badge').textContent = '100%';
  document.getElementById('match-hud-layer').style.setProperty('--hud-ctrl-scale', '1');
});
document.getElementById('m-custom-save').addEventListener('click', () => {
  customSheet.hidden = true;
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
    sharedOvDlg.style.setProperty('--dlg-w', '640px');
    sharedOvDlg.style.setProperty('--dlg-accent', '#F4C05A');
    mount.innerHTML = `
      <div class="ov-head">
        <div>
          <h2 class="ov-title">VICTORY</h2>
          <span class="ov-score-big">11 : 03</span>
        </div>
        ${renderStarIcons(3)}
      </div>

      <div class="ov-reward-trio">
        <div class="ov-rew-card gold-c">
          <span class="c-stars"><i class="c-star-on" style="font-style:normal">★</i></span>
          <strong>+${st.gold} <svg class="coin-ico" width="28" height="28"><use href="#ico-coin"/></svg></strong>
        </div>
        <div class="ov-rew-card exp-c">
          <span class="c-stars"><i class="c-star-on" style="font-style:normal">★★</i></span>
          <strong>+${st.exp} <svg class="exp-ico" width="28" height="28"><use href="#ico-exp"/></svg></strong>
        </div>
        <div class="ov-rew-card gem-c">
          <span class="c-stars"><i class="c-star-on" style="font-style:normal">★★★</i></span>
          <strong>+1 ${gemSvg(28)}</strong>
        </div>
      </div>

      <div class="ov-exp-box">
        <div class="ov-exp-hdr"><b>LV.08</b><span>450 / 500</span></div>
        <div class="ov-exp-bar"><span class="ov-exp-base"></span><span class="ov-exp-gain"></span></div>
      </div>

      <div class="ov-cta-row">
        <button type="button" class="dlg-btn-sec" data-ov-act="home">Home</button>
        <button type="button" class="dlg-btn-sec" data-ov-act="close">Retry</button>
        <button type="button" class="dlg-btn-gold fx-foil-wave" data-ov-act="next-stage">Next →</button>
      </div>
    `;
  } else if (type === 'pve-loss') {
    sharedOvDlg.style.setProperty('--dlg-w', '540px');
    sharedOvDlg.style.setProperty('--dlg-accent', '#F06D5B');
    mount.innerHTML = `
      <div class="ov-head">
        <div>
          <h2 class="ov-title crimson">DEFEAT</h2>
          <span class="ov-score-big">07 : 11</span>
        </div>
        ${renderStarIcons(0)}
      </div>
      <div class="ov-cta-row">
        <button type="button" class="dlg-btn-sec" data-ov-act="home">Home</button>
        <button type="button" class="dlg-btn-sec" data-ov-act="roster">Players</button>
        <button type="button" class="dlg-btn-crimson fx-foil-wave" data-ov-act="close">Retry →</button>
      </div>
    `;
  } else if (type === 'pvp-settle') {
    const isWin = pvpSettleOutcome === 'win';
    const stake = selectedStake || 5;
    const pot = stake * 2;
    sharedOvDlg.style.setProperty('--dlg-w', '580px');
    sharedOvDlg.style.setProperty('--dlg-accent', isWin ? '#63D297' : '#F06D5B');
    mount.innerHTML = `
      <div class="ov-head">
        <div>
          <h2 class="ov-title ${isWin ? 'emerald' : 'crimson'}">${isWin ? 'VICTORY' : 'DEFEAT'}</h2>
          <span class="ov-score-big">${isWin ? '11 : 08' : '08 : 11'}</span>
        </div>
        <div class="m-seg-pair">
          <button type="button" class="m-seg-btn${isWin ? ' active' : ''}" data-pvp-tab="win">Win</button>
          <button type="button" class="m-seg-btn${!isWin ? ' active' : ''}" data-pvp-tab="loss">Loss</button>
        </div>
      </div>

      <div class="ov-ledger">
        <div class="ov-ledger-row"><span>Stake</span><b>${stake} ${gemSvg(24)}</b></div>
        <div class="ov-ledger-row"><span>Pot</span><b>${pot} ${gemSvg(24)}</b></div>
        <div class="ov-ledger-row ${isWin ? 'gain' : 'loss'}"><span>Net</span><b>${isWin ? `+${stake}` : `-${stake}`} ${gemSvg(24)}</b></div>
      </div>

      <div class="ov-cta-row">
        <button type="button" class="dlg-btn-sec" data-ov-act="home">Home</button>
        <button type="button" class="dlg-btn-gold fx-foil-wave" data-ov-act="arena">Arena →</button>
      </div>
    `;
  } else if (type === 'level-up' || type === 'system-trio') {
    sharedOvDlg.style.setProperty('--dlg-w', '480px');
    sharedOvDlg.style.setProperty('--dlg-accent', '#F4C05A');
    mount.innerHTML = `
      <div class="ov-single-sys">
        <h2 class="ov-title">LEVEL UP</h2>
        <div class="ov-lv-Transition">LV.08 → <span>LV.09</span></div>
        <div class="ov-pill-banner">+1 ${gemSvg(28)}</div>
        <button type="button" class="dlg-btn-gold fx-foil-wave" style="width:100%" data-ov-act="claim-lv">Claim</button>
      </div>
    `;
  } else if (type === 'confirm-upg') {
    const sel = POOL_ATHLETES.find(c => c.id === rosterSelectedId) || POOL_ATHLETES[3];
    sharedOvDlg.style.setProperty('--dlg-w', '500px');
    sharedOvDlg.style.setProperty('--dlg-accent', '#67B7E8');
    mount.innerHTML = `
      <div class="ov-single-sys">
        <h2 class="ov-title">UPGRADE +10</h2>
        <div class="ov-score-big">${sel.name} ${sel.jersey}</div>
        <div class="ov-pill-banner">120 <svg class="coin-ico" width="26" height="26"><use href="#ico-coin"/></svg></div>
        <div class="ov-cta-row" style="width:100%;justify-content:center">
          <button type="button" class="dlg-btn-sec" data-ov-act="close">Cancel</button>
          <button type="button" class="dlg-btn-gold fx-foil-wave" data-ov-act="close">Confirm</button>
        </div>
      </div>
    `;
  } else if (type === 'warn-gem') {
    sharedOvDlg.style.setProperty('--dlg-w', '500px');
    sharedOvDlg.style.setProperty('--dlg-accent', '#F06D5B');
    mount.innerHTML = `
      <div class="ov-single-sys">
        <h2 class="ov-title crimson">NO DIAMONDS</h2>
        <div class="ov-pill-banner crimson">${walletDiamonds} / ${selectedStake} ${gemSvg(26)}</div>
        <div class="ov-cta-row" style="width:100%;justify-content:center">
          <button type="button" class="dlg-btn-sec" data-ov-act="topup">+10 ◆</button>
          <button type="button" class="dlg-btn-gold" data-ov-act="close">OK</button>
        </div>
      </div>
    `;
  } else if (type === 'pause') {
    sharedOvDlg.style.setProperty('--dlg-w', '480px');
    sharedOvDlg.style.setProperty('--dlg-accent', '#67B7E8');
    mount.innerHTML = `
      <div class="ov-head">
        <div>
          <h2 class="ov-title">PAUSED</h2>
          <span class="ov-score-big">10 : 08</span>
        </div>
        <button type="button" class="set-x-btn" data-ov-act="close">✕</button>
      </div>
      <div class="ov-pause-grid">
        <button type="button" class="ov-pause-btn primary fx-foil-wave" data-ov-act="close"><span>▶ Resume</span><span>ESC</span></button>
        <button type="button" class="ov-pause-btn" data-ov-act="open-custom"><span>⚙ Custom HUD</span><span>›</span></button>
        <button type="button" class="ov-pause-btn" data-ov-act="open-settings"><span>🔊 Settings</span><span>›</span></button>
        <button type="button" class="ov-pause-btn" data-ov-act="close"><span>↻ Restart</span><span>›</span></button>
        <button type="button" class="ov-pause-btn danger" data-ov-act="home"><span>← Home</span><span>›</span></button>
      </div>
    `;
  }

  mount.querySelectorAll('[data-pvp-tab]').forEach(btn => {
    btn.addEventListener('click', () => {
      pvpSettleOutcome = btn.dataset.pvpTab;
      openSharedOverlay('pvp-settle');
    });
  });

  mount.querySelectorAll('[data-ov-act]').forEach(btn => {
    btn.addEventListener('click', () => {
      const act = btn.dataset.ovAct;
      if (act === 'close') sharedOvDlg.close();
      else if (act === 'home') { sharedOvDlg.close(); setMode('home'); }
      else if (act === 'roster') { sharedOvDlg.close(); setMode('roster'); }
      else if (act === 'arena') { sharedOvDlg.close(); setMode('arena'); }
      else if (act === 'next-stage') {
        sharedOvDlg.close();
        selectedStageIdx = Math.min(3, selectedStageIdx + 1);
        renderCampaign();
        setMode('campaign');
      } else if (act === 'claim-lv') {
        walletDiamonds += 1;
        renderScouting();
        renderArena();
        sharedOvDlg.close();
      } else if (act === 'topup') {
        addDemoDiamonds();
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

// =========================================================================
// INITIAL BOOTSTRAP
// =========================================================================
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
if (params.get('ov')) {
  const ovParam = params.get('ov');
  if (ovParam === 'settings') settingsDlg.showModal();
  else if (ovParam === 'custom') customSheet.hidden = false;
  else openSharedOverlay(ovParam);
}
