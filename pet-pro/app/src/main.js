'use strict';

const {
  app,
  BrowserWindow,
  Tray,
  Menu,
  ipcMain,
  screen,
  nativeImage,
  shell,
  globalShortcut,
  powerMonitor,
} = require('electron');
const path = require('path');
const fs = require('fs');
const http = require('http');
const { spawn, execFile } = require('child_process');

const physicsMod = require('./physics');
const {
  DEFAULT_PHYSICS,
  bodyPixelBox,
  rectsOverlap,
  collidePet,
  overlapPush,
} = physicsMod;

const {
  loadConfig,
  saveConfig,
  discoverPetPacks,
  PET_PACK_DIR,
  DEFAULT_MEME_CAPTIONS,
  SLEEP_START_LINES,
  SLEEP_END_LINES,
  SLEEP_REFUSE_LINES,
  SLEEP_DREAM_LINES,
} = require('./config');

const FALLBACK_PHYSICS_PRESETS = {
  classic: {
    gravity: 1400,
    restitution: 0.84,
    groundFriction: 1.8,
    ceilingBounce: true,
    throwPower: 1.15,
    petCollision: true,
    dragSpring: true,
    flightTilt: true,
  },
  pinball: {
    gravity: 950,
    restitution: 0.94,
    groundFriction: 0.45,
    ceilingBounce: true,
    throwPower: 1.45,
    petCollision: true,
    dragSpring: true,
    flightTilt: true,
  },
  space: {
    gravity: 360,
    restitution: 0.89,
    groundFriction: 0.55,
    ceilingBounce: true,
    throwPower: 1.05,
    petCollision: true,
    dragSpring: true,
    flightTilt: true,
  },
};

function resolvePhysicsPreset(presetId) {
  const map = physicsMod.PHYSICS_PRESETS || FALLBACK_PHYSICS_PRESETS;
  const preset = map[presetId] || FALLBACK_PHYSICS_PRESETS[presetId] || DEFAULT_PHYSICS;
  // Strip any display-only metadata fields if present
  const {
    gravity,
    restitution,
    groundFriction,
    ceilingBounce,
    throwPower,
    petCollision,
    impactAnimEnabled,
    dragSpring,
    flightTilt,
  } = preset;
  const out = {};
  if (gravity !== undefined) out.gravity = gravity;
  if (restitution !== undefined) out.restitution = restitution;
  if (groundFriction !== undefined) out.groundFriction = groundFriction;
  if (ceilingBounce !== undefined) out.ceilingBounce = ceilingBounce;
  if (throwPower !== undefined) out.throwPower = throwPower;
  if (petCollision !== undefined) out.petCollision = petCollision;
  if (impactAnimEnabled !== undefined) out.impactAnimEnabled = impactAnimEnabled;
  if (dragSpring !== undefined) out.dragSpring = dragSpring;
  if (flightTilt !== undefined) out.flightTilt = flightTilt;
  return out;
}

const APP_ROOT = path.resolve(__dirname, '..');
process.on('uncaughtException', (err) => {
  console.error('[HakimiPetPro] uncaught:', err && err.stack ? err.stack : err);
});

const SINGLE_INSTANCE = app.requestSingleInstanceLock();
if (!SINGLE_INSTANCE) {
  app.quit();
  process.exit(0);
}

// Allow crisp autoplay of muted VP9-alpha videos
app.commandLine.appendSwitch('autoplay-policy', 'no-user-gesture-required');
app.commandLine.appendSwitch('disable-background-timer-throttling');
app.commandLine.appendSwitch('disable-renderer-backgrounding');

let config = loadConfig();
let petPacks = discoverPetPacks(APP_ROOT);
const petWindows = new Map(); // petId -> BrowserWindow
const petWinDims = new Map(); // petId -> { winW, winH, stageW, stageH, padTop, padSide }
const petStates = new Map();  // petId -> { x, y, vx, vy, size, sleeping, flying }
let settingsWin = null;
let toyWin = null;
let toyHudWin = null;
let tray = null;
let rebuildTrayMenuFn = null;
let httpServer = null;
let audioProc = null;
let audioRestartTimer = null;
let collisionTimer = null;
let isQuitting = false;
let lastWorkStatus = { busy: false, phase: 'idle', text: '', ts: 0 };

function createEmptyToyState() {
  return {
    wandActive: false,
    wandX: 0,
    wandY: 0,
    wandTipX: 0,
    wandTipY: 0,
    fishHoldActive: false,
    heldFishX: 0,
    heldFishY: 0,
    fishes: [],
    balls: [],
    hasParticles: false,
  };
}

let activeToyState = createEmptyToyState();
let escRegistered = false;
let cursorPollTimer = null;
const claimedFishIds = new Set();
let lastHeldFishEatTs = 0;

// Window extra padding for bubble & meme above character
const BUBBLE_PAD_TOP = 180;
const BUBBLE_PAD_SIDE = 40;

const TOY_HUD_W = 368;
const TOY_HUD_H = 72;

function computeWinDims(size) {
  const stageW = Math.round(size);
  const stageH = Math.round((size * 9) / 16);
  return {
    stageW,
    stageH,
    winW: stageW + BUBBLE_PAD_SIDE * 2,
    winH: stageH + BUBBLE_PAD_TOP + 24,
    padTop: BUBBLE_PAD_TOP,
    padSide: BUBBLE_PAD_SIDE,
  };
}

function getPetPack(petId) {
  const p = config.pets.find((x) => x.id === petId);
  if (!p) return petPacks.hakimi;
  return petPacks[p.packId] || petPacks.hakimi;
}

function getPetHitBox(petId) {
  const pack = getPetPack(petId);
  return pack && pack.hitBox ? pack.hitBox : undefined;
}

function cleanPackDisplayName(pack) {
  if (!pack || !pack.name) return '桌宠';
  return String(pack.name).replace(/（默认）|\(默认\)/g, '').trim() || pack.id;
}

function getWorkAreaForPet() {
  const displays = screen.getAllDisplays();
  const primary = screen.getPrimaryDisplay();
  const wa = primary.workArea;
  return { wa, displays };
}

function initialPetCoords(petCfg, index) {
  const { wa } = getWorkAreaForPet();
  const dims = computeWinDims(petCfg.size || 320);
  const mx = petCfg.marginX ?? 36;
  const my = petCfg.marginY ?? 48;
  const offset = index * 90;
  let stageX = wa.x + wa.width - dims.stageW - mx - offset;
  let stageY = wa.y + wa.height - dims.stageH - my;
  if (petCfg.corner === 'bottom-left') {
    stageX = wa.x + mx + offset;
  } else if (petCfg.corner === 'top-right') {
    stageY = wa.y + my;
  } else if (petCfg.corner === 'top-left') {
    stageX = wa.x + mx + offset;
    stageY = wa.y + my;
  }
  stageX = Math.max(wa.x - 40, Math.min(wa.x + wa.width - dims.stageW + 40, stageX));
  stageY = Math.max(wa.y, Math.min(wa.y + wa.height - dims.stageH, stageY));
  return { stageX, stageY, dims };
}

function createPetWindow(petCfg, index = 0) {
  if (petWindows.has(petCfg.id)) return petWindows.get(petCfg.id);
  const { stageX, stageY, dims } = initialPetCoords(petCfg, index);
  const win = new BrowserWindow({
    width: dims.winW,
    height: dims.winH,
    minWidth: dims.winW,
    minHeight: dims.winH,
    maxWidth: dims.winW,
    maxHeight: dims.winH,
    x: Math.round(stageX - dims.padSide),
    y: Math.round(stageY - dims.padTop),
    transparent: true,
    frame: false,
    resizable: false,
    movable: false,
    minimizable: false,
    maximizable: false,
    fullscreenable: false,
    skipTaskbar: true,
    alwaysOnTop: true,
    hasShadow: false,
    focusable: true,
    show: false,
    webPreferences: {
      preload: path.join(__dirname, 'preload.js'),
      contextIsolation: true,
      nodeIntegration: false,
      backgroundThrottling: false,
    },
  });

  win.setAlwaysOnTop(true, 'screen-saver');
  win.setVisibleOnAllWorkspaces(true, { visibleOnFullScreen: false });
  win.setIgnoreMouseEvents(Boolean(config.clickThrough), { forward: true });

  win.loadFile(path.join(__dirname, 'pet.html'), { query: { petId: petCfg.id } });
  win.once('ready-to-show', () => {
    win.setSkipTaskbar(true);
    win.showInactive();
    setTimeout(() => {
      if (!win.isDestroyed()) win.setSkipTaskbar(true);
    }, 50);
  });
  win.webContents.once('did-finish-load', () => {
    setTimeout(() => {
      if (!win.isDestroyed() && !win.isVisible()) win.showInactive();
    }, 400);
  });

  // Windows pointer fallback pump (60ms) so hover/drag/click never gets stuck
  const pointerTimer = setInterval(() => {
    if (win.isDestroyed() || config.clickThrough) return;
    // When holding dried fish, keep toyWin capturing clicks without pet window stealing clicks
    if (activeToyState.fishHoldActive) return;
    const st = petStates.get(petCfg.id);
    if (!st) return;
    const pt = screen.getCursorScreenPoint();
    const box = bodyPixelBox(st.x, st.y, st.size, getPetHitBox(petCfg.id));
    const overBody =
      pt.x >= box.left - 12 &&
      pt.x <= box.right + 12 &&
      pt.y >= box.top - 12 &&
      pt.y <= box.bottom + 12;
    if (overBody) {
      win.setIgnoreMouseEvents(false);
    }
  }, 60);

  // Topmost & taskbar watchdog (every 8s)
  const topmostTimer = setInterval(() => {
    if (win.isDestroyed()) return;
    if (win.isVisible()) {
      win.setAlwaysOnTop(true, 'screen-saver');
      win.setSkipTaskbar(true);
      if (toyHudWin && !toyHudWin.isDestroyed() && toyHudWin.isVisible()) {
        toyHudWin.setAlwaysOnTop(true, 'screen-saver');
      }
    }
  }, 8000);

  win.on('closed', () => {
    clearInterval(pointerTimer);
    clearInterval(topmostTimer);
    petWindows.delete(petCfg.id);
    petWinDims.delete(petCfg.id);
    petStates.delete(petCfg.id);
  });

  petWindows.set(petCfg.id, win);
  petWinDims.set(petCfg.id, dims);
  petStates.set(petCfg.id, {
    x: stageX,
    y: stageY,
    vx: 0,
    vy: 0,
    size: petCfg.size || 320,
    sleeping: Boolean(petCfg.sleeping),
    flying: false,
  });
  return win;
}

function getToyHudPosition() {
  const wa = screen.getPrimaryDisplay().workArea;
  return {
    x: Math.round(wa.x + wa.width - TOY_HUD_W - 12),
    y: Math.round(wa.y + 14),
  };
}

function createToyOverlayWindow() {
  if (toyWin && !toyWin.isDestroyed()) return toyWin;
  const primary = screen.getPrimaryDisplay();
  const b = primary.bounds;
  toyWin = new BrowserWindow({
    x: b.x,
    y: b.y,
    width: b.width,
    height: b.height,
    transparent: true,
    frame: false,
    resizable: false,
    movable: false,
    minimizable: false,
    maximizable: false,
    fullscreenable: false,
    skipTaskbar: true,
    alwaysOnTop: true,
    hasShadow: false,
    focusable: false,
    show: false,
    webPreferences: {
      preload: path.join(__dirname, 'preload.js'),
      contextIsolation: true,
      nodeIntegration: false,
      backgroundThrottling: false,
    },
  });
  toyWin.setAlwaysOnTop(true, 'screen-saver');
  toyWin.setVisibleOnAllWorkspaces(true, { visibleOnFullScreen: false });
  toyWin.setIgnoreMouseEvents(true, { forward: true });
  toyWin.loadFile(path.join(__dirname, 'toys.html'));
  toyWin.on('closed', () => {
    toyWin = null;
  });
  return toyWin;
}

function createToyHudWindow() {
  if (toyHudWin && !toyHudWin.isDestroyed()) return toyHudWin;
  const pos = getToyHudPosition();
  toyHudWin = new BrowserWindow({
    x: pos.x,
    y: pos.y,
    width: TOY_HUD_W,
    height: TOY_HUD_H,
    transparent: true,
    frame: false,
    resizable: false,
    movable: false,
    minimizable: false,
    maximizable: false,
    fullscreenable: false,
    skipTaskbar: true,
    alwaysOnTop: true,
    hasShadow: false,
    focusable: false,
    show: false,
    webPreferences: {
      preload: path.join(__dirname, 'preload.js'),
      contextIsolation: true,
      nodeIntegration: false,
      backgroundThrottling: false,
    },
  });
  toyHudWin.setAlwaysOnTop(true, 'screen-saver');
  toyHudWin.setVisibleOnAllWorkspaces(true, { visibleOnFullScreen: false });
  toyHudWin.loadFile(path.join(__dirname, 'toy-hud.html'));
  toyHudWin.on('closed', () => {
    toyHudWin = null;
  });
  return toyHudWin;
}

function isAnyToyActive(st = activeToyState) {
  return Boolean(
    st.wandActive ||
      st.fishHoldActive ||
      (Array.isArray(st.fishes) && st.fishes.length > 0) ||
      (Array.isArray(st.balls) && st.balls.length > 0)
  );
}

function buildHudStatePayload() {
  return {
    wandActive: Boolean(activeToyState.wandActive),
    fishHoldActive: Boolean(activeToyState.fishHoldActive),
    fishCount: Array.isArray(activeToyState.fishes) ? activeToyState.fishes.length : 0,
    ballCount: Array.isArray(activeToyState.balls) ? activeToyState.balls.length : 0,
    theme: config.theme === 'dark' ? 'dark' : 'light',
  };
}

function syncToyGlobalEscape(active) {
  if (active && !escRegistered) {
    try {
      escRegistered = globalShortcut.register('Escape', () => {
        triggerToy('clear');
      });
    } catch (_) {
      escRegistered = false;
    }
  } else if (!active && escRegistered) {
    try {
      globalShortcut.unregister('Escape');
    } catch (_) {}
    escRegistered = false;
  }
}

function syncCursorPoller(needCursor) {
  if (needCursor && !cursorPollTimer) {
    cursorPollTimer = setInterval(() => {
      if (!toyWin || toyWin.isDestroyed()) return;
      const pt = screen.getCursorScreenPoint();
      const b = screen.getPrimaryDisplay().bounds;
      toyWin.webContents.send('toy:cursor', {
        x: pt.x - b.x,
        y: pt.y - b.y,
      });
    }, 16);
  } else if (!needCursor && cursorPollTimer) {
    clearInterval(cursorPollTimer);
    cursorPollTimer = null;
  }
}

let lastHudPayloadKey = '';
let lastFishHoldState = false;

function syncToyOverlayAndHud() {
  const anyActive = isAnyToyActive(activeToyState);
  const needCursor = Boolean(activeToyState.wandActive || activeToyState.fishHoldActive);
  const fishHoldNow = Boolean(activeToyState.fishHoldActive);
  const fishHoldChanged = fishHoldNow !== lastFishHoldState;
  lastFishHoldState = fishHoldNow;

  syncToyGlobalEscape(anyActive);
  syncCursorPoller(needCursor);

  if (fishHoldChanged) {
    for (const win of petWindows.values()) {
      if (!win.isDestroyed()) {
        if (fishHoldNow) {
          win.setIgnoreMouseEvents(true, { forward: true });
        } else if (!config.clickThrough) {
          win.setIgnoreMouseEvents(true, { forward: true });
        }
      }
    }
  }

  if (toyWin && !toyWin.isDestroyed()) {
    if (fishHoldNow) {
      toyWin.setIgnoreMouseEvents(false);
      if (fishHoldChanged) {
        if (!toyWin.isVisible()) toyWin.showInactive();
        toyWin.setAlwaysOnTop(true, 'screen-saver');
        toyWin.moveTop();
      }
    } else {
      toyWin.setIgnoreMouseEvents(true, { forward: true });
    }
    if (!anyActive && !activeToyState.hasParticles && toyWin.isVisible()) {
      toyWin.hide();
    }
  }

  const hud = createToyHudWindow();
  const payload = buildHudStatePayload();
  const payloadKey = JSON.stringify(payload);
  const deliverHud = () => {
    if (!hud || hud.isDestroyed()) return;
    if (payloadKey !== lastHudPayloadKey) {
      lastHudPayloadKey = payloadKey;
      hud.webContents.send('toy:hud-state', payload);
    }
    if (anyActive) {
      const wasHidden = !hud.isVisible();
      if (wasHidden) {
        const pos = getToyHudPosition();
        hud.setBounds({ x: pos.x, y: pos.y, width: TOY_HUD_W, height: TOY_HUD_H }, false);
        hud.showInactive();
      }
      if (wasHidden || fishHoldChanged) {
        hud.setAlwaysOnTop(true, 'screen-saver');
        hud.moveTop();
      }
    } else if (hud.isVisible()) {
      hud.hide();
    }
  };
  if (hud.webContents.isLoading()) {
    hud.webContents.once('did-finish-load', deliverHud);
  } else {
    deliverHud();
  }
}

function toScreenToyState(localState) {
  const b = screen.getPrimaryDisplay().bounds;
  const ox = b.x || 0;
  const oy = b.y || 0;
  return {
    wandActive: Boolean(localState.wandActive),
    wandX: Number(localState.wandX || 0) + ox,
    wandY: Number(localState.wandY || 0) + oy,
    wandTipX: Number(localState.wandTipX ?? localState.wandX ?? 0) + ox,
    wandTipY: Number(localState.wandTipY ?? localState.wandY ?? 0) + oy,
    fishHoldActive: Boolean(localState.fishHoldActive),
    heldFishX: Number(localState.heldFishX || 0) + ox,
    heldFishY: Number(localState.heldFishY || 0) + oy,
    fishes: Array.isArray(localState.fishes)
      ? localState.fishes.map((f) => ({
          id: f.id,
          x: Number(f.x || 0) + ox,
          y: Number(f.y || 0) + oy,
          vx: Number(f.vx || 0),
          vy: Number(f.vy || 0),
          landed: Boolean(f.landed),
        }))
      : [],
    balls: Array.isArray(localState.balls)
      ? localState.balls.map((ball) => ({
          id: ball.id,
          x: Number(ball.x || 0) + ox,
          y: Number(ball.y || 0) + oy,
          vx: Number(ball.vx || 0),
          vy: Number(ball.vy || 0),
          r: Number(ball.r || 22),
        }))
      : [],
  };
}

function broadcastToyStateToPets() {
  const payload = toScreenToyState(activeToyState);
  for (const win of petWindows.values()) {
    if (!win.isDestroyed()) {
      win.webContents.send('toy:state', payload);
    }
  }
}

function broadcastToyEventToPets(evt) {
  for (const win of petWindows.values()) {
    if (!win.isDestroyed()) {
      win.webContents.send('toy:event', evt);
    }
  }
}

function sendToyCommandToOverlay(cmd) {
  const win = createToyOverlayWindow();
  const deliver = () => {
    if (win.isDestroyed()) return;
    if (cmd.kind !== 'clear' && !win.isVisible()) {
      win.showInactive();
      win.setAlwaysOnTop(true, 'screen-saver');
    }
    win.webContents.send('toy:command', cmd);
    if (toyHudWin && !toyHudWin.isDestroyed() && toyHudWin.isVisible()) {
      toyHudWin.setAlwaysOnTop(true, 'screen-saver');
      toyHudWin.moveTop();
    }
  };
  if (win.webContents.isLoading()) {
    win.webContents.once('did-finish-load', deliver);
  } else {
    deliver();
  }
}

function openSettingsWindow() {
  if (settingsWin && !settingsWin.isDestroyed()) {
    settingsWin.show();
    settingsWin.focus();
    return;
  }
  settingsWin = new BrowserWindow({
    width: 452,
    height: 740,
    resizable: false,
    frame: false,
    transparent: false,
    backgroundColor: config.theme === 'dark' ? '#1C1C1E' : '#F2F2F7',
    title: '哈基米桌宠 Pro · 控制卡片',
    alwaysOnTop: false,
    show: false,
    webPreferences: {
      preload: path.join(__dirname, 'preload.js'),
      contextIsolation: true,
      nodeIntegration: false,
    },
  });
  settingsWin.loadFile(path.join(__dirname, 'settings.html'));
  settingsWin.once('ready-to-show', () => settingsWin.show());
  settingsWin.on('closed', () => {
    settingsWin = null;
  });
}

function buildTrayIcon() {
  const iconPng = path.join(APP_ROOT, 'assets', 'icon.png');
  if (fs.existsSync(iconPng)) {
    return nativeImage.createFromPath(iconPng).resize({ width: 32, height: 32 });
  }
  return nativeImage.createEmpty();
}

function setupTray() {
  tray = new Tray(buildTrayIcon());
  tray.setToolTip('哈基米桌宠 Pro v4.1');
  rebuildTrayMenuFn = () => {
    const anySleeping = config.pets.some((p) => p.sleeping);
    const hasDsh = Boolean(petPacks.dsh);
    const menuItems = [
      { label: '打开控制卡片（iOS 设置）', click: () => openSettingsWindow() },
      { type: 'separator' },
      { label: '挥动逗猫棒（Esc 收起）', click: () => triggerToy('wand') },
      { label: '手拿 / 抛喂小鱼干（右键或 Esc 收起）', click: () => triggerToy('fish') },
      { label: '丢一颗弹跳玩具球', click: () => triggerToy('ball') },
      { label: '一键收起全部玩具 (Esc)', click: () => triggerToy('clear') },
      { type: 'separator' },
      {
        label: anySleeping ? '叫醒全部桌宠' : '哄全部桌宠睡觉（Z）',
        click: () => {
          for (const p of config.pets) togglePetSleep(p.id);
        },
      },
      ...(hasDsh
        ? [
            { label: '双宠同屏（哈基米 + 大肥鱼）', click: () => summonDuoPets() },
            { label: '召唤一只大肥鱼', click: () => addPetInstance('dsh') },
          ]
        : []),
      { label: '召唤一只哈基米', click: () => addPetInstance('hakimi') },
      {
        label: config.clickThrough ? '关闭鼠标穿透' : '开启鼠标穿透',
        click: () => {
          config.clickThrough = !config.clickThrough;
          saveConfig(config);
          for (const win of petWindows.values()) {
            if (!win.isDestroyed()) win.setIgnoreMouseEvents(config.clickThrough, { forward: true });
          }
          broadcastConfig();
        },
      },
      { type: 'separator' },
      { label: '打开外部角色包目录 (pet/)', click: () => shell.openPath(PET_PACK_DIR) },
      { label: '退出哈基米桌宠 Pro', click: () => app.quit() },
    ];
    tray.setContextMenu(Menu.buildFromTemplate(menuItems));
  };
  rebuildTrayMenuFn();
  tray.on('click', () => openSettingsWindow());
  tray.on('double-click', () => openSettingsWindow());
}

function broadcastConfig() {
  for (const win of petWindows.values()) {
    if (!win.isDestroyed()) {
      win.webContents.send('config:updated', { config, petPacks });
    }
  }
  if (settingsWin && !settingsWin.isDestroyed()) {
    settingsWin.webContents.send('config:updated', { config, petPacks });
  }
  if (toyHudWin && !toyHudWin.isDestroyed()) {
    toyHudWin.webContents.send('toy:hud-state', buildHudStatePayload());
  }
  if (rebuildTrayMenuFn) rebuildTrayMenuFn();
}

function broadcastCommand(petId, cmd) {
  if (petId === '*') {
    for (const win of petWindows.values()) {
      if (!win.isDestroyed()) win.webContents.send('pet:command', cmd);
    }
    return;
  }
  const win = petWindows.get(petId);
  if (win && !win.isDestroyed()) win.webContents.send('pet:command', cmd);
}

function togglePetSleep(petId) {
  const p = config.pets.find((x) => x.id === petId);
  if (!p) return;
  p.sleeping = !p.sleeping;
  saveConfig(config);
  broadcastCommand(petId, { type: 'set-sleep', sleeping: p.sleeping });
  broadcastConfig();
}

function makeUniquePetName(pack) {
  const base = cleanPackDisplayName(pack);
  const sameCount = config.pets.filter((p) => p.packId === pack.id).length;
  return sameCount > 0 ? `${base} ${sameCount + 1}号` : base;
}

function addPetInstance(packId = 'hakimi', opts = {}) {
  if (!petPacks[packId]) {
    petPacks = discoverPetPacks(APP_ROOT);
  }
  const pack = petPacks[packId] || petPacks.hakimi;
  const corner = opts.corner || (config.pets.length % 2 === 1 ? 'bottom-left' : 'bottom-right');
  const newPet = {
    id: `${pack.id}-${Date.now().toString(36)}-${Math.floor(Math.random() * 100)}`,
    name: makeUniquePetName(pack),
    packId: pack.id,
    size: opts.size || 320,
    corner,
    marginX: opts.marginX ?? 48,
    marginY: opts.marginY ?? 36,
    fixedEnabled: false,
    sleeping: false,
  };
  config.pets.push(newPet);
  saveConfig(config);
  createPetWindow(newPet, config.pets.length - 1);
  broadcastConfig();
  return newPet;
}

function removePetInstance(petId) {
  if (config.pets.length <= 1) return { ok: false, error: '至少保留一只桌宠' };
  const idx = config.pets.findIndex((p) => p.id === petId);
  if (idx < 0) return { ok: false, error: '未找到该桌宠' };
  config.pets.splice(idx, 1);
  saveConfig(config);
  const win = petWindows.get(petId);
  if (win && !win.isDestroyed()) win.close();
  petWindows.delete(petId);
  petStates.delete(petId);
  broadcastConfig();
  return { ok: true };
}

function switchPetPack(petId, packId) {
  if (!petPacks[packId]) {
    petPacks = discoverPetPacks(APP_ROOT);
  }
  const pet = config.pets.find((p) => p.id === petId);
  const pack = petPacks[packId];
  if (!pet || !pack) return { ok: false, error: '角色包不存在' };
  const prevPackId = pet.packId;
  pet.packId = pack.id;
  if (prevPackId !== pack.id) {
    const othersSame = config.pets.filter((p) => p.id !== pet.id && p.packId === pack.id).length;
    const base = cleanPackDisplayName(pack);
    pet.name = othersSame > 0 ? `${base} ${othersSame + 1}号` : base;
  }
  saveConfig(config);
  broadcastCommand(petId, { type: 'set-pack', pack, petCfg: pet });
  broadcastConfig();
  return { ok: true, pet, pack };
}

function summonDuoPets() {
  if (!petPacks.dsh) {
    petPacks = discoverPetPacks(APP_ROOT);
  }
  const hasHakimi = config.pets.some((p) => p.packId === 'hakimi');
  const hasDsh = config.pets.some((p) => p.packId === 'dsh');
  if (!hasHakimi) {
    addPetInstance('hakimi', { corner: 'bottom-right', marginX: 44, marginY: 28, size: 340 });
  }
  if (!hasDsh && petPacks.dsh) {
    addPetInstance('dsh', { corner: 'bottom-left', marginX: 44, marginY: 28, size: 340 });
  }
  return { ok: true, config, petPacks };
}

function triggerToy(kind) {
  if (kind === 'clear') {
    claimedFishIds.clear();
    activeToyState = createEmptyToyState();
    syncToyOverlayAndHud();
    broadcastToyStateToPets();
    if (toyWin && !toyWin.isDestroyed()) {
      toyWin.webContents.send('toy:command', { kind: 'clear' });
    }
    return;
  }

  const pt = screen.getCursorScreenPoint();
  const b = screen.getPrimaryDisplay().bounds;
  const cursor = { x: pt.x - b.x, y: pt.y - b.y };

  // Optimistically arm cursor/escape immediately so user feels zero latency
  if (kind === 'wand') {
    const nextWand = !activeToyState.wandActive;
    activeToyState.wandActive = nextWand;
    if (nextWand) {
      activeToyState.fishHoldActive = false;
      activeToyState.wandX = cursor.x;
      activeToyState.wandY = cursor.y;
    }
    syncToyOverlayAndHud();
  } else if (kind === 'fish') {
    const nextHold = !activeToyState.fishHoldActive;
    activeToyState.fishHoldActive = nextHold;
    if (nextHold) {
      activeToyState.wandActive = false;
      activeToyState.heldFishX = cursor.x;
      activeToyState.heldFishY = cursor.y;
    }
    syncToyOverlayAndHud();
  }

  sendToyCommandToOverlay({ kind, cursor });
}

function applyAutoStart(enable) {
  if (process.platform !== 'win32') return;
  const exePath = process.execPath;
  const args = app.isPackaged ? '' : ` "${APP_ROOT}"`;
  const cmd = `"${exePath}"${args}`;
  const regKey = 'HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\Run';
  if (enable) {
    execFile('reg.exe', ['add', regKey, '/v', 'HakimiPetPro', '/t', 'REG_SZ', '/d', cmd, '/f'], () => {});
  } else {
    execFile('reg.exe', ['delete', regKey, '/v', 'HakimiPetPro', '/f'], () => {});
  }
}

// Multi-pet elastic collision broker (runs at 60Hz when >=2 pets exist)
function startCollisionBroker() {
  if (collisionTimer) return;
  const cooldowns = new Map();
  collisionTimer = setInterval(() => {
    if (!config.physics.petCollision || petStates.size < 2) return;
    const ids = [...petStates.keys()];
    const now = Date.now();
    if (cooldowns.size > 64) {
      for (const [k, exp] of cooldowns.entries()) {
        if (exp <= now) cooldowns.delete(k);
      }
    }
    for (let i = 0; i < ids.length; i++) {
      for (let j = i + 1; j < ids.length; j++) {
        const idA = ids[i];
        const idB = ids[j];
        const a = petStates.get(idA);
        const b = petStates.get(idB);
        if (!a || !b) continue;
        if (!a.flying && !b.flying) continue;
        const pairKey = `${idA}|${idB}`;
        if ((cooldowns.get(pairKey) || 0) > now) continue;
        const boxA = bodyPixelBox(a.x, a.y, a.size, getPetHitBox(idA));
        const boxB = bodyPixelBox(b.x, b.y, b.size, getPetHitBox(idB));
        if (!rectsOverlap(boxA, boxB)) continue;
        const res = collidePet(a, b);
        const push = overlapPush(boxA, boxB);
        if (res) {
          cooldowns.set(pairKey, now + 120);
          broadcastCommand(idA, {
            type: 'collision-impulse',
            vx: res.fvx,
            vy: res.fvy,
            dx: push ? push.dx : 0,
            dy: push ? push.dy : 0,
            impactSpeed: res.impactSpeed,
          });
          broadcastCommand(idB, {
            type: 'collision-impulse',
            vx: res.hvx,
            vy: res.hvy,
            dx: push ? -push.dx : 0,
            dy: push ? -push.dy : 0,
            impactSpeed: res.impactSpeed,
          });
        }
      }
    }
  }, 16);
}

// Native Windows Core Audio peak monitor (zero microphone, loopback speaker level only)
function stopAudioMeter() {
  if (audioRestartTimer) {
    clearTimeout(audioRestartTimer);
    audioRestartTimer = null;
  }
  if (audioProc) {
    const proc = audioProc;
    audioProc = null;
    try {
      proc.kill();
    } catch (_) {}
  }
}

function startAudioMeter() {
  if (isQuitting || !config.musicReact) return;
  if (audioProc) return;
  const exe = path.join(APP_ROOT, 'tools', 'AudioMeterHelper.exe');
  if (!fs.existsSync(exe)) return;
  try {
    const proc = spawn(exe, [], { windowsHide: true, stdio: ['ignore', 'pipe', 'ignore'] });
    audioProc = proc;
    let buf = '';
    proc.stdout.on('data', (chunk) => {
      if (!config.musicReact) return;
      buf += chunk.toString('utf8');
      if (buf.length > 8192) buf = buf.slice(-1024);
      const lines = buf.split(/\r?\n/);
      buf = lines.pop() || '';
      const last = lines[lines.length - 1];
      if (!last) return;
      const peak = parseFloat(last);
      if (Number.isFinite(peak)) {
        for (const win of petWindows.values()) {
          if (!win.isDestroyed()) win.webContents.send('audio:peak', peak);
        }
      }
    });
    proc.on('error', () => {
      if (audioProc === proc) audioProc = null;
    });
    proc.on('exit', () => {
      if (audioProc === proc) audioProc = null;
      if (!isQuitting && config.musicReact && !audioRestartTimer) {
        audioRestartTimer = setTimeout(() => {
          audioRestartTimer = null;
          startAudioMeter();
        }, 4000);
      }
    });
  } catch (e) {
    console.warn('[audio] helper start failed:', e.message);
  }
}

// Local HTTP API (127.0.0.1:17340) for Antigravity pet_hook.py & external triggers
function startLocalHttpApi() {
  const port = config.httpPort || 17340;
  httpServer = http.createServer((req, res) => {
    res.setHeader('Content-Type', 'application/json; charset=utf-8');
    if (req.method === 'GET' && req.url === '/state') {
      res.end(
        JSON.stringify({
          ok: true,
          version: '4.1.0',
          pets: [...petStates.entries()].map(([id, st]) => {
            const cfgPet = config.pets.find((p) => p.id === id);
            return { id, packId: cfgPet ? cfgPet.packId : 'hakimi', name: cfgPet ? cfgPet.name : id, ...st };
          }),
          workStatus: lastWorkStatus,
        })
      );
      return;
    }
    if (
      req.method === 'POST' &&
      (req.url === '/work-status' ||
        req.url === '/say' ||
        req.url === '/anim' ||
        req.url === '/meme' ||
        req.url === '/toy')
    ) {
      let body = '';
      let aborted = false;
      req.on('error', () => {
        aborted = true;
      });
      req.on('data', (c) => {
        if (aborted) return;
        body += c;
        if (body.length > 65536) {
          aborted = true;
          res.statusCode = 413;
          res.end(JSON.stringify({ ok: false, error: 'payload_too_large' }));
          req.destroy();
        }
      });
      req.on('end', () => {
        if (aborted) return;
        try {
          const data = JSON.parse(body || '{}');
          if (req.url === '/work-status') {
            lastWorkStatus = { ...data, ts: Date.now() };
            if (config.workStatusEnabled) {
              for (const win of petWindows.values()) {
                if (!win.isDestroyed()) win.webContents.send('work:status', lastWorkStatus);
              }
            }
          } else if (req.url === '/say') {
            broadcastCommand(data.petId || '*', {
              type: 'say',
              text: String(data.text || ''),
              durationMs: Number(data.durationMs || 4500),
              meme: data.meme || null,
            });
          } else if (req.url === '/anim') {
            broadcastCommand(data.petId || '*', { type: 'play-anim', name: String(data.name || '') });
          } else if (req.url === '/meme') {
            broadcastCommand(data.petId || '*', {
              type: 'show-meme',
              meme: data.meme || null,
              text: data.text || '',
            });
          } else if (req.url === '/toy' && data.kind) {
            triggerToy(String(data.kind));
          }
          res.end(JSON.stringify({ ok: true }));
        } catch (err) {
          res.statusCode = 400;
          res.end(JSON.stringify({ ok: false, error: err.message }));
        }
      });
      return;
    }
    res.statusCode = 404;
    res.end(JSON.stringify({ ok: false, error: 'not_found' }));
  });
  httpServer.on('error', (err) => {
    console.warn('[http] local API bind skipped:', err.message);
  });
  httpServer.listen(port, '127.0.0.1');
}

// IPC wiring
function setupIpc() {
  ipcMain.handle('pet:get-init', (evt) => {
    const win = BrowserWindow.fromWebContents(evt.sender);
    let petId = config.pets[0].id;
    for (const [id, w] of petWindows.entries()) {
      if (w === win) {
        petId = id;
        break;
      }
    }
    const petCfg = config.pets.find((p) => p.id === petId) || config.pets[0];
    const pack = petPacks[petCfg.packId] || petPacks.hakimi;
    const primary = screen.getPrimaryDisplay();
    return {
      petCfg,
      pack,
      config,
      petPacks,
      workArea: primary.workArea,
      dims: computeWinDims(petCfg.size || 320),
      constants: {
        DEFAULT_MEME_CAPTIONS,
        SLEEP_START_LINES,
        SLEEP_END_LINES,
        SLEEP_REFUSE_LINES,
        SLEEP_DREAM_LINES,
      },
    };
  });

  ipcMain.on('pet:report-state', (_, st) => {
    if (!st || !st.id) return;
    petStates.set(st.id, st);
  });

  ipcMain.on('pet:set-ignore-mouse', (evt, ignore) => {
    const win = BrowserWindow.fromWebContents(evt.sender);
    if (win && !win.isDestroyed()) {
      win.setIgnoreMouseEvents(config.clickThrough || activeToyState.fishHoldActive || Boolean(ignore), {
        forward: true,
      });
    }
  });

  ipcMain.on('pet:move-window', (evt, pos) => {
    const win = BrowserWindow.fromWebContents(evt.sender);
    if (!win || win.isDestroyed() || !pos) return;
    const rawX = Number(pos.x);
    const rawY = Number(pos.y);
    if (!Number.isFinite(rawX) || !Number.isFinite(rawY)) return;
    const x = Math.max(-10000, Math.min(10000, Math.round(rawX)));
    const y = Math.max(-10000, Math.min(10000, Math.round(rawY)));
    let dims = null;
    for (const [id, w] of petWindows.entries()) {
      if (w === win) {
        dims = petWinDims.get(id);
        break;
      }
    }
    try {
      if (dims) {
        // Explicit setBounds avoids Electron Windows high-DPI (125%/150%) setPosition window-growth bug
        win.setBounds({ x, y, width: dims.winW, height: dims.winH }, false);
      } else {
        win.setPosition(x, y, false);
      }
    } catch (_) {}
  });

  ipcMain.on('ui:open-settings', () => openSettingsWindow());
  ipcMain.on('pet:toggle-sleep', (_, petId) => togglePetSleep(petId));
  ipcMain.on('toy:trigger', (_, kind) => triggerToy(kind));
  ipcMain.on('app:quit', () => app.quit());

  // Toy overlay state sync -> pets & HUD
  ipcMain.on('toy:overlay-update', (_, data) => {
    activeToyState = { ...createEmptyToyState(), ...(data || {}) };
    syncToyOverlayAndHud();
    broadcastToyStateToPets();
  });

  ipcMain.handle('toy:get-hud-state', () => buildHudStatePayload());

  // Authoritative multi-pet toy event broker
  ipcMain.on('toy:event', (_, evt) => {
    if (!evt || !evt.type) return;
    const b = screen.getPrimaryDisplay().bounds;
    const ox = b.x || 0;
    const oy = b.y || 0;
    const localX = evt.x != null ? Number(evt.x) - ox : undefined;
    const localY = evt.y != null ? Number(evt.y) - oy : undefined;

    if (evt.type === 'eat-fish') {
      const fishId = evt.fishId;
      if (fishId == null || claimedFishIds.has(fishId)) return;
      claimedFishIds.add(fishId);
      if (claimedFishIds.size > 300) {
        const first = claimedFishIds.values().next().value;
        claimedFishIds.delete(first);
      }
      // Remove immediately from cached state to reduce duplicate triggers
      if (Array.isArray(activeToyState.fishes)) {
        activeToyState.fishes = activeToyState.fishes.filter((f) => f.id !== fishId);
      }
      sendToyCommandToOverlay({
        kind: 'consume-fish',
        fishId,
        x: localX,
        y: localY,
      });
      broadcastToyEventToPets({
        type: 'fish-claimed',
        fishId,
        winnerPetId: evt.petId,
        winnerName: evt.petName || '',
        x: evt.x,
        y: evt.y,
      });
    } else if (evt.type === 'eat-held-fish') {
      if (!activeToyState.fishHoldActive) return;
      const now = Date.now();
      if (now - lastHeldFishEatTs < 550) return;
      lastHeldFishEatTs = now;
      sendToyCommandToOverlay({
        kind: 'consume-held-fish',
        x: localX,
        y: localY,
      });
      broadcastToyEventToPets({
        type: 'held-fish-eaten',
        winnerPetId: evt.petId,
        winnerName: evt.petName || '',
        x: evt.x,
        y: evt.y,
      });
    } else if (evt.type === 'bat-wand') {
      if (!activeToyState.wandActive) return;
      sendToyCommandToOverlay({
        kind: 'wand-batted',
        vx: Number(evt.vx || 0),
        vy: Number(evt.vy || 0),
        x: localX,
        y: localY,
      });
      broadcastToyEventToPets({
        type: 'wand-batted',
        petId: evt.petId,
        x: evt.x,
        y: evt.y,
      });
    } else if (evt.type === 'bat-ball') {
      if (evt.ballId == null) return;
      sendToyCommandToOverlay({
        kind: 'ball-batted',
        ballId: evt.ballId,
        vx: Number(evt.vx || 0),
        vy: Number(evt.vy || 0),
        x: localX,
        y: localY,
      });
      broadcastToyEventToPets({
        type: 'ball-batted',
        ballId: evt.ballId,
        petId: evt.petId,
        x: evt.x,
        y: evt.y,
      });
    }
  });

  // Settings IPC
  ipcMain.handle('settings:get-state', () => ({ config, petPacks, petPackDir: PET_PACK_DIR }));

  ipcMain.handle('settings:update-config', (_, patch) => {
    const prevAuto = config.autoStart;
    config = { ...config, ...patch };
    saveConfig(config);
    if (patch.autoStart !== undefined && patch.autoStart !== prevAuto) {
      applyAutoStart(Boolean(config.autoStart));
    }
    if (patch.clickThrough !== undefined) {
      for (const win of petWindows.values()) {
        if (!win.isDestroyed()) {
          win.setIgnoreMouseEvents(Boolean(config.clickThrough), { forward: true });
        }
      }
    }
    if (patch.musicReact !== undefined) {
      if (config.musicReact) startAudioMeter();
      else stopAudioMeter();
    }
    broadcastConfig();
    return { config, petPacks };
  });

  ipcMain.handle('settings:update-physics', (_, patch) => {
    config.physics = { ...config.physics, ...patch };
    if (
      patch &&
      (patch.gravity !== undefined ||
        patch.restitution !== undefined ||
        patch.throwPower !== undefined ||
        patch.groundFriction !== undefined)
    ) {
      config.physicsPreset = 'custom';
    }
    saveConfig(config);
    broadcastConfig();
    return { config, petPacks };
  });

  ipcMain.handle('settings:apply-physics-preset', (_, presetId) => {
    const preset = resolvePhysicsPreset(presetId);
    config.physicsPreset = presetId;
    config.physics = { ...config.physics, ...preset };
    saveConfig(config);
    broadcastConfig();
    return { config, petPacks };
  });

  ipcMain.handle('settings:reset-physics', () => {
    const classic = resolvePhysicsPreset('classic');
    config.physicsPreset = 'classic';
    config.physics = { ...DEFAULT_PHYSICS, ...classic };
    saveConfig(config);
    broadcastConfig();
    return { config, petPacks };
  });

  ipcMain.handle('settings:update-pet', (_, { petId, patch }) => {
    const p = config.pets.find((x) => x.id === petId);
    if (!p) return { config, petPacks };
    const prevSize = p.size;
    Object.assign(p, patch);
    saveConfig(config);
    const win = petWindows.get(petId);
    if (win && !win.isDestroyed() && patch.size && patch.size !== prevSize) {
      const dims = computeWinDims(p.size);
      petWinDims.set(petId, dims);
      win.setMinimumSize(dims.winW, dims.winH);
      win.setMaximumSize(dims.winW, dims.winH);
      const cur = win.getBounds();
      win.setBounds({ x: cur.x, y: cur.y, width: dims.winW, height: dims.winH }, false);
      win.webContents.send('pet:command', { type: 'resize', size: p.size, dims });
    }
    if (patch.sleeping !== undefined) {
      broadcastCommand(petId, { type: 'set-sleep', sleeping: Boolean(p.sleeping) });
    }
    broadcastConfig();
    return { config, petPacks };
  });

  ipcMain.handle('pets:add', (_, packId) => {
    addPetInstance(packId);
    return { config, petPacks };
  });

  ipcMain.handle('pets:remove', (_, petId) => {
    const res = removePetInstance(petId);
    return { ...res, config, petPacks };
  });

  ipcMain.handle('pets:switch-pack', (_, { petId, packId }) => {
    const res = switchPetPack(petId, packId);
    return { ...res, config, petPacks };
  });

  ipcMain.handle('pets:summon-duo', () => summonDuoPets());

  ipcMain.handle('settings:reload-packs', () => {
    petPacks = discoverPetPacks(APP_ROOT);
    broadcastConfig();
    return { config, petPacks };
  });

  ipcMain.on('settings:open-pet-folder', () => shell.openPath(PET_PACK_DIR));
  ipcMain.on('settings:close', () => {
    if (settingsWin && !settingsWin.isDestroyed()) settingsWin.close();
  });
}

app.on('second-instance', () => openSettingsWindow());

app.whenReady().then(() => {
  setupIpc();
  setupTray();
  config.pets.forEach((p, idx) => createPetWindow(p, idx));
  createToyOverlayWindow();
  createToyHudWindow();
  startCollisionBroker();
  startAudioMeter();
  startLocalHttpApi();

  // Keep pet, toy overlay and HUD windows aligned on display resolution/DPI/monitor changes
  const syncDisplayLayout = () => {
    const primary = screen.getPrimaryDisplay();
    broadcastCommand('*', { type: 'work-area', workArea: primary.workArea });
    if (toyWin && !toyWin.isDestroyed()) {
      toyWin.setBounds(primary.bounds);
    }
    if (toyHudWin && !toyHudWin.isDestroyed()) {
      const pos = getToyHudPosition();
      toyHudWin.setBounds({ x: pos.x, y: pos.y, width: TOY_HUD_W, height: TOY_HUD_H }, false);
    }
  };
  screen.on('display-metrics-changed', syncDisplayLayout);
  screen.on('display-added', syncDisplayLayout);
  screen.on('display-removed', syncDisplayLayout);

  // Sleep / Lock-Screen / Resume recovery (topmost Z-order, cursor poller, audio meter, display bounds)
  const onSuspendOrLock = () => {
    if (cursorPollTimer) {
      clearInterval(cursorPollTimer);
      cursorPollTimer = null;
    }
    stopAudioMeter();
  };
  const onResumeOrUnlock = () => {
    setTimeout(() => {
      if (isQuitting) return;
      syncDisplayLayout();
      for (const win of petWindows.values()) {
        if (!win.isDestroyed() && win.isVisible()) {
          win.setAlwaysOnTop(true, 'screen-saver');
          win.setSkipTaskbar(true);
        }
      }
      if (toyWin && !toyWin.isDestroyed() && toyWin.isVisible()) {
        toyWin.setAlwaysOnTop(true, 'screen-saver');
      }
      if (toyHudWin && !toyHudWin.isDestroyed() && toyHudWin.isVisible()) {
        toyHudWin.setAlwaysOnTop(true, 'screen-saver');
        toyHudWin.moveTop();
      }
      syncCursorPoller(Boolean(activeToyState.wandActive || activeToyState.fishHoldActive));
      if (config.musicReact) startAudioMeter();
    }, 500);
  };
  powerMonitor.on('suspend', onSuspendOrLock);
  powerMonitor.on('lock-screen', onSuspendOrLock);
  powerMonitor.on('resume', onResumeOrUnlock);
  powerMonitor.on('unlock-screen', onResumeOrUnlock);
});

app.on('will-quit', () => {
  isQuitting = true;
  try {
    globalShortcut.unregisterAll();
  } catch (_) {}
  if (cursorPollTimer) {
    clearInterval(cursorPollTimer);
    cursorPollTimer = null;
  }
  if (collisionTimer) {
    clearInterval(collisionTimer);
    collisionTimer = null;
  }
  stopAudioMeter();
});

app.on('before-quit', () => {
  isQuitting = true;
  try {
    globalShortcut.unregisterAll();
  } catch (_) {}
  if (cursorPollTimer) {
    clearInterval(cursorPollTimer);
    cursorPollTimer = null;
  }
  if (collisionTimer) {
    clearInterval(collisionTimer);
    collisionTimer = null;
  }
  stopAudioMeter();
  if (httpServer) {
    try {
      if (typeof httpServer.closeAllConnections === 'function') httpServer.closeAllConnections();
      httpServer.close();
    } catch (_) {}
    httpServer = null;
  }
  if (tray && !tray.isDestroyed()) {
    try {
      tray.destroy();
    } catch (_) {}
    tray = null;
  }
});

app.on('window-all-closed', (e) => {
  e.preventDefault();
});
