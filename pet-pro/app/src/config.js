'use strict';

const fs = require('fs');
const path = require('path');
const os = require('os');
const { DEFAULT_PHYSICS } = require('./physics');

const USER_DATA_DIR = path.join(os.homedir(), '.hakimi-pet-pro');
const CONFIG_PATH = path.join(USER_DATA_DIR, 'config.json');
const PET_PACK_DIR = path.join(USER_DATA_DIR, 'pet');

const DEFAULT_HAKIMI_ANIMATIONS = {
  idle: ['idle_breathe', 'idle_look_around'],
  turn: ['turn_around'],
  drag: ['drag_struggle'],
  clicks: ['happy_jump', 'pet_blush', 'poke_pout'],
  impacts: ['impact_dizzy'],
  moves: ['walk_right'],
  specialIdle: ['idle_eat_fish', 'idle_music_vibe', 'happy_jump', 'turn_around'],
  eatFish: ['idle_eat_fish'],
  music: ['idle_music_vibe'],
  work: {
    thinking: 'work_typing',
    read: 'work_typing',
    search: 'work_typing',
    edit: 'work_typing',
    exec: 'work_typing',
    ask: 'idle_look_around',
    success: 'happy_jump',
    error: 'work_error',
  },
  sleep: {
    start: 'sleep_start',
    loop: 'sleep_loop',
    end: 'sleep_wake',
  },
};

const DEFAULT_CONFIG = {
  version: 4,
  theme: 'light', // 'light' | 'dark' (default Apple iOS light, manual toggle)
  autoStart: false,
  musicReact: true,
  workStatusEnabled: true,
  careBubblesEnabled: true,
  memeBubblesEnabled: true,
  clickThrough: false,
  httpPort: 17340,
  physics: { ...DEFAULT_PHYSICS },
  pets: [
    {
      id: 'hakimi-1',
      name: '哈基米',
      packId: 'hakimi',
      size: 380,
      corner: 'bottom-right',
      marginX: 28,
      marginY: 20,
      fixedEnabled: false,
      sleeping: false,
    },
  ],
};

const DEFAULT_MEME_CAPTIONS = {
  meme_coding: ['代码写冒烟啦…', '键盘敲出火星子 ♪', '专心干活中～'],
  meme_done: ['搞定收工！✨', '大功告成喵 ✓', '轻轻松松～'],
  meme_error: ['哎呀报错啦…', '代码怎么又红了！', '先深呼吸一下…'],
  meme_fish: ['小鱼干真香！🐟', '投喂成功 ♡', '再来一条嘛～'],
  meme_sleepy: ['让我再睡五分钟…', 'Zzz… 别叫我…', '困到融化了…'],
  meme_happy: ['好耶！！✨', '最喜欢你啦 ♡', '贴贴！'],
  meme_think: ['陷入沉思…', '让我研究研究…', '嗯… 好像懂了'],
  meme_slacking: ['合理摸鱼中 ♪', '劳逸结合嘛～', '看会儿风景～'],
};

const SLEEP_START_LINES = ['好困呀… 我先眯一会儿～', '那我去睡啦，晚安喵…', '打个哈欠，先充会儿电…'];
const SLEEP_END_LINES = ['唔… 睡饱啦！', '早安早安，满血复活 ✨', '揉揉眼睛，我醒啦～'];
const SLEEP_REFUSE_LINES = ['呼… 呼… 我在睡觉呢…', '再让我眯五分钟嘛…', 'Zzz… 装作没听见…'];
const SLEEP_DREAM_LINES = [
  '唔… 好多小鱼干在天上飞…',
  'Zzz… 今天的 Bug 全自己修好了…',
  '喵呜… 别抢我的星光抱枕…',
  '呼… 好像闻到烤鱼的香味了…',
  'Zzz… 代码一次就编译通过啦…',
];

function ensureDirs() {
  fs.mkdirSync(USER_DATA_DIR, { recursive: true });
  fs.mkdirSync(PET_PACK_DIR, { recursive: true });
}

function loadConfig() {
  ensureDirs();
  try {
    if (fs.existsSync(CONFIG_PATH)) {
      const raw = JSON.parse(fs.readFileSync(CONFIG_PATH, 'utf8'));
      return {
        ...DEFAULT_CONFIG,
        ...raw,
        physics: { ...DEFAULT_PHYSICS, ...(raw.physics || {}) },
        pets: Array.isArray(raw.pets) && raw.pets.length ? raw.pets : DEFAULT_CONFIG.pets.map((p) => ({ ...p })),
      };
    }
  } catch (err) {
    console.error('[config] load failed, using defaults:', err.message);
  }
  const fresh = JSON.parse(JSON.stringify(DEFAULT_CONFIG));
  saveConfig(fresh);
  return fresh;
}

function saveConfig(cfg) {
  ensureDirs();
  const tmp = CONFIG_PATH + '.tmp';
  fs.writeFileSync(tmp, JSON.stringify(cfg, null, 2), 'utf8');
  fs.renameSync(tmp, CONFIG_PATH);
}

/**
 * Scan built-in Hakimi pack + external Pet Packs in ~/.hakimi-pet-pro/pet/
 * Compatible with dsh-pet Pet Pack convention:
 *   pet/<name>-config.json + pet/<name>-animation/(webm/)?*.webm
 */
function discoverPetPacks(appRoot) {
  ensureDirs();
  const builtinWebmDir = path.join(appRoot, 'assets', 'webm');
  const builtinMemesDir = path.join(appRoot, 'assets', 'memes');
  const packs = {
    hakimi: {
      id: 'hakimi',
      name: '哈基米（默认）',
      builtin: true,
      webmDir: builtinWebmDir,
      memesDir: builtinMemesDir,
      animations: DEFAULT_HAKIMI_ANIMATIONS,
    },
  };

  try {
    const entries = fs.readdirSync(PET_PACK_DIR);
    for (const file of entries) {
      if (!file.endsWith('-config.json')) continue;
      const prefix = file.slice(0, -'-config.json'.length);
      if (!prefix || prefix === 'hakimi') continue;
      const cfgFile = path.join(PET_PACK_DIR, file);
      const animBase = path.join(PET_PACK_DIR, `${prefix}-animation`);
      const webmDir = fs.existsSync(path.join(animBase, 'webm')) ? path.join(animBase, 'webm') : animBase;
      if (!fs.existsSync(webmDir)) continue;
      try {
        const parsed = JSON.parse(fs.readFileSync(cfgFile, 'utf8'));
        const webms = fs.readdirSync(webmDir).filter((f) => f.endsWith('.webm')).map((f) => f.slice(0, -5));
        if (!webms.length) continue;
        const a = parsed.animations || {};
        const normArr = (v, fallback) => (Array.isArray(v) && v.length ? v : fallback);
        const sleepRaw = Array.isArray(a.sleep) ? a.sleep[0] : a.sleep;
        packs[prefix] = {
          id: prefix,
          name: parsed.name || prefix,
          builtin: false,
          webmDir,
          memesDir: fs.existsSync(path.join(animBase, 'memes')) ? path.join(animBase, 'memes') : builtinMemesDir,
          animations: {
            idle: normArr(a.idle, [webms[0]]),
            turn: normArr(a.turn, [webms[0]]),
            drag: normArr(a.drag, [webms[0]]),
            clicks: normArr(a.clicks, [webms[0]]),
            impacts: normArr(a.impacts, []),
            moves: Array.isArray(a.moves?.actions)
              ? a.moves.actions.map((x) => x.name).filter(Boolean)
              : normArr(a.moves, [webms[0]]),
            specialIdle: webms.slice(0, 12),
            eatFish: normArr(a.eatFish, normArr(a.clicks, [webms[0]])),
            music: normArr(a.music, normArr(a.idle, [webms[0]])),
            work: DEFAULT_HAKIMI_ANIMATIONS.work,
            sleep: sleepRaw
              ? {
                  start: Array.isArray(sleepRaw.start) ? sleepRaw.start[0] : sleepRaw.start,
                  loop: Array.isArray(sleepRaw.loop) ? sleepRaw.loop[0] : sleepRaw.loop,
                  end: Array.isArray(sleepRaw.end) ? sleepRaw.end[0] : sleepRaw.end,
                }
              : null,
          },
        };
      } catch (e) {
        console.warn(`[pet-pack] skip invalid ${file}:`, e.message);
      }
    }
  } catch (_) {}

  return packs;
}

module.exports = {
  USER_DATA_DIR,
  CONFIG_PATH,
  PET_PACK_DIR,
  DEFAULT_CONFIG,
  DEFAULT_HAKIMI_ANIMATIONS,
  DEFAULT_MEME_CAPTIONS,
  SLEEP_START_LINES,
  SLEEP_END_LINES,
  SLEEP_REFUSE_LINES,
  SLEEP_DREAM_LINES,
  loadConfig,
  saveConfig,
  discoverPetPacks,
};
