'use strict';

const { app, BrowserWindow, Tray, Menu, ipcMain, screen, nativeImage, shell } = require('electron');
const path = require('path');
const fs = require('fs');
const http = require('http');
const { spawn, execFile } = require('child_process');

const {
  DEFAULT_PHYSICS,
  bodyPixelBox,
  rectsOverlap,
  collidePet,
  overlapPush,
} = require('./physics');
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
const petStates = new Map();  // petId -> { x, y, vx, vy, size, sleeping, flying }
let settingsWin = null;
let toyWin = null;
let tray = null;
let httpServer = null;
let audioProc = null;
let lastWorkStatus = { busy: false, phase: 'idle', text: '', ts: 0 };
let activeToyState = { wandActive: false, wandX: 0, wandY: 0, fishes: [] };

// Window extra padding for bubble & meme above character
const BUBBLE_PAD_TOP = 160;
const BUBBLE_PAD_SIDE = 40;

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

function getWorkAreaForPet(petCfg) {
  const displays = screen.getAllDisplays();
  const primary = screen.getPrimaryDisplay();
  const wa = primary.workArea;
  return { wa, displays };
}

function initialPetCoords(petCfg, index) {
  const { wa } = getWorkAreaForPet(petCfg);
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
    setTimeout(() => { if (!win.isDestroyed()) win.setSkipTaskbar(true); }, 50);
  });
  win.webContents.once('did-finish-load', () => {
    setTimeout(() => {
      if (!win.isDestroyed() && !win.isVisible()) win.showInactive();
    }, 400);
  });

  // Windows pointer fallback pump (60ms) so hover/drag/click never gets stuck
  const pointerTimer = setInterval(() => {
    if (win.isDestroyed() || config.clickThrough) return;
    const st = petStates.get(petCfg.id);
    if (!st) return;
    const pt = screen.getCursorScreenPoint();
    const box = bodyPixelBox(st.x, st.y, st.size);
    const overBody = pt.x >= box.left - 12 && pt.x <= box.right + 12 && pt.y >= box.top - 12 && pt.y <= box.bottom + 12;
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
    }
  }, 8000);

  win.on('closed', () => {
    clearInterval(pointerTimer);
    clearInterval(topmostTimer);
    petWindows.delete(petCfg.id);
    petStates.delete(petCfg.id);
  });

  petWindows.set(petCfg.id, win);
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
  toyWin.setIgnoreMouseEvents(true, { forward: true });
  toyWin.loadFile(path.join(__dirname, 'toys.html'));
  toyWin.on('closed', () => { toyWin = null; });
  return toyWin;
}

function openSettingsWindow() {
  if (settingsWin && !settingsWin.isDestroyed()) {
    settingsWin.show();
    settingsWin.focus();
    return;
  }
  settingsWin = new BrowserWindow({
    width: 440,
    height: 700,
    resizable: false,
    frame: false,
    transparent: false,
    backgroundColor: config.theme === 'dark' ? '#1C1C1E' : '#F2F2F7',
    title: '哈基米桌宠 Pro · 设置',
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
  settingsWin.on('closed', () => { settingsWin = null; });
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
  tray.setToolTip('哈基米桌宠 Pro v4.0');
  const rebuildMenu = () => {
    const anySleeping = config.pets.some((p) => p.sleeping);
    const menu = Menu.buildFromTemplate([
      { label: '打开控制卡片（iOS 设置）', click: () => openSettingsWindow() },
      { type: 'separator' },
      { label: '挥动逗猫棒（右键/Esc收起）', click: () => triggerToy('wand') },
      { label: '投喂小鱼干', click: () => triggerToy('fish') },
      {
        label: anySleeping ? '叫醒哈基米' : '哄哈基米睡觉（Z）',
        click: () => {
          for (const p of config.pets) togglePetSleep(p.id);
        },
      },
      { type: 'separator' },
      { label: '多开一只哈基米', click: () => addPetInstance('hakimi') },
      {
        label: config.clickThrough ? '关闭鼠标穿透' : '开启鼠标穿透',
        click: () => {
          config.clickThrough = !config.clickThrough;
          saveConfig(config);
          for (const win of petWindows.values()) {
            if (!win.isDestroyed()) win.setIgnoreMouseEvents(config.clickThrough, { forward: true });
          }
          broadcastConfig();
          rebuildMenu();
        },
      },
      { type: 'separator' },
      { label: '打开外部角色包目录 (pet/)', click: () => shell.openPath(PET_PACK_DIR) },
      { label: '退出哈基米桌宠 Pro', click: () => app.quit() },
    ]);
    tray.setContextMenu(menu);
  };
  rebuildMenu();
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

function addPetInstance(packId = 'hakimi') {
  const pack = petPacks[packId] || petPacks.hakimi;
  const idx = config.pets.length + 1;
  const newPet = {
    id: `${pack.id}-${Date.now().toString(36)}`,
    name: idx > 1 ? `${pack.name.replace(/（默认）/, '')} ${idx}号` : pack.name.replace(/（默认）/, ''),
    packId: pack.id,
    size: 300,
    corner: 'bottom-right',
    marginX: 48,
    marginY: 48,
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

function triggerToy(kind) {
  const win = createToyOverlayWindow();
  const send = () => {
    if (!win.isDestroyed()) {
      if (!win.isVisible()) win.showInactive();
      const cursor = screen.getCursorScreenPoint();
      win.webContents.send('toy:command', { kind, cursor });
    }
  };
  if (win.webContents.isLoading()) {
    win.webContents.once('did-finish-load', send);
  } else {
    send();
  }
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
  const cooldowns = new Map();
  setInterval(() => {
    if (!config.physics.petCollision || petStates.size < 2) return;
    const ids = [...petStates.keys()];
    const now = Date.now();
    for (let i = 0; i < ids.length; i++) {
      for (let j = i + 1; j < ids.length; j++) {
        const idA = ids[i], idB = ids[j];
        const a = petStates.get(idA), b = petStates.get(idB);
        if (!a || !b) continue;
        if (!a.flying && !b.flying) continue;
        const pairKey = `${idA}|${idB}`;
        if ((cooldowns.get(pairKey) || 0) > now) continue;
        const boxA = bodyPixelBox(a.x, a.y, a.size);
        const boxB = bodyPixelBox(b.x, b.y, b.size);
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
function startAudioMeter() {
  const exe = path.join(APP_ROOT, 'tools', 'AudioMeterHelper.exe');
  if (!fs.existsSync(exe)) return;
  try {
    audioProc = spawn(exe, [], { windowsHide: true, stdio: ['ignore', 'pipe', 'ignore'] });
    let buf = '';
    audioProc.stdout.on('data', (chunk) => {
      if (!config.musicReact) return;
      buf += chunk.toString('utf8');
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
    audioProc.on('exit', () => { audioProc = null; });
  } catch (e) {
    console.warn('[audio] helper start failed:', e.message);
  }
}

// Local HTTP API (127.0.0.1:17340) for Antigravity pet_hook.py & external triggers (Muse/scripts)
function startLocalHttpApi() {
  const port = config.httpPort || 17340;
  httpServer = http.createServer((req, res) => {
    res.setHeader('Content-Type', 'application/json; charset=utf-8');
    if (req.method === 'GET' && req.url === '/state') {
      res.end(JSON.stringify({
        ok: true,
        version: '4.0.0',
        pets: [...petStates.entries()].map(([id, st]) => ({ id, ...st })),
        workStatus: lastWorkStatus,
      }));
      return;
    }
    if (req.method === 'POST' && (req.url === '/work-status' || req.url === '/say' || req.url === '/anim' || req.url === '/meme')) {
      let body = '';
      req.on('data', (c) => { body += c; if (body.length > 65536) req.destroy(); });
      req.on('end', () => {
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
            broadcastCommand(data.petId || '*', { type: 'say', text: String(data.text || ''), durationMs: Number(data.durationMs || 4500), meme: data.meme || null });
          } else if (req.url === '/anim') {
            broadcastCommand(data.petId || '*', { type: 'play-anim', name: String(data.name || '') });
          } else if (req.url === '/meme') {
            broadcastCommand(data.petId || '*', { type: 'show-meme', meme: data.meme || null, text: data.text || '' });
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
      if (w === win) { petId = id; break; }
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

  ipcMain.on('pet:report-state', (evt, st) => {
    if (!st || !st.id) return;
    petStates.set(st.id, st);
  });

  ipcMain.on('pet:set-ignore-mouse', (evt, ignore) => {
    const win = BrowserWindow.fromWebContents(evt.sender);
    if (win && !win.isDestroyed()) {
      win.setIgnoreMouseEvents(config.clickThrough || Boolean(ignore), { forward: true });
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
    try {
      win.setPosition(x, y, false);
    } catch (_) {}
  });

  ipcMain.on('ui:open-settings', () => openSettingsWindow());
  ipcMain.on('pet:toggle-sleep', (_, petId) => togglePetSleep(petId));
  ipcMain.on('toy:trigger', (_, kind) => triggerToy(kind));
  ipcMain.on('app:quit', () => app.quit());

  ipcMain.on('toy:overlay-update', (_, data) => {
    activeToyState = data || { wandActive: false, wandX: 0, wandY: 0, fishes: [] };
    if (toyWin && !toyWin.isDestroyed()) {
      const active = Boolean(activeToyState.wandActive || (activeToyState.fishes && activeToyState.fishes.length > 0));
      // When wand is active, let right-click/Esc on overlay cancel wand cleanly while staying click-through for mouse move
      toyWin.setIgnoreMouseEvents(true, { forward: true });
      if (!active && toyWin.isVisible()) toyWin.hide();
    }
    for (const win of petWindows.values()) {
      if (!win.isDestroyed()) win.webContents.send('toy:state', activeToyState);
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
        if (!win.isDestroyed()) win.setIgnoreMouseEvents(Boolean(config.clickThrough), { forward: true });
      }
    }
    broadcastConfig();
    return { config, petPacks };
  });

  ipcMain.handle('settings:update-physics', (_, patch) => {
    config.physics = { ...config.physics, ...patch };
    saveConfig(config);
    broadcastConfig();
    return { config, petPacks };
  });

  ipcMain.handle('settings:reset-physics', () => {
    config.physics = { ...DEFAULT_PHYSICS };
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
      win.setSize(dims.winW, dims.winH, false);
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
  startCollisionBroker();
  startAudioMeter();
  startLocalHttpApi();

  // Keep pet windows crisp on display resolution/DPI changes
  screen.on('display-metrics-changed', () => {
    const primary = screen.getPrimaryDisplay();
    broadcastCommand('*', { type: 'work-area', workArea: primary.workArea });
  });
});

app.on('before-quit', () => {
  if (audioProc) {
    try { audioProc.kill(); } catch (_) {}
  }
  if (httpServer) {
    try { httpServer.close(); } catch (_) {}
  }
});

app.on('window-all-closed', (e) => {
  e.preventDefault();
});
