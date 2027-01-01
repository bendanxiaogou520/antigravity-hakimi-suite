'use strict';

const fs = require('fs');
const path = require('path');
const os = require('os');
const physicsMod = require('./physics');

const FALLBACK_DEFAULT_PHYSICS = {
  gravity: 1400,
  restitution: 0.84,
  groundFriction: 1.8,
  ceilingBounce: true,
  throwPower: 1.15,
  petCollision: true,
  impactAnimEnabled: true,
  dragSpring: true,
  flightTilt: true,
};

const DEFAULT_PHYSICS = physicsMod.DEFAULT_PHYSICS || FALLBACK_DEFAULT_PHYSICS;

const PHYSICS_PRESETS = physicsMod.PHYSICS_PRESETS || {
  classic: { ...DEFAULT_PHYSICS },
  pinball: {
    gravity: 950,
    restitution: 0.94,
    groundFriction: 0.45,
    ceilingBounce: true,
    throwPower: 1.45,
    petCollision: true,
    impactAnimEnabled: true,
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
    impactAnimEnabled: true,
    dragSpring: true,
    flightTilt: true,
  },
};

const USER_DATA_DIR = path.join(os.homedir(), '.hakimi-pet-pro');
const CONFIG_PATH = path.join(USER_DATA_DIR, 'config.json');
const PET_PACK_DIR = path.join(USER_DATA_DIR, 'pet');

const HAKIMI_HIT_BOX = { x0: 210, y0: 55, x1: 430, y1: 315 };
const DSH_HIT_BOX = { x0: 200, y0: 50, x1: 440, y1: 335 };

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

const DEFAULT_DSH_ANIMATIONS = {
  idle: ['待机呼吸休闲'],
  turn: ['东张西望'],
  drag: ['被鼠标拖拽悬空反馈'],
  clicks: [
    '点击回应-开心跃动',
    '点击回应-害羞惊讶',
    '点击回应-傲娇生气',
    '点击回应-挠痒咯咯笑',
    '点击回应-元气挥手',
  ],
  impacts: ['碰撞回应-眩晕扶额'],
  moves: ['开心小跑', '侧身急躁跑', '螃蟹走路', '原地漂浮踏步', '原地左转奔跑'],
  specialIdle: [
    '悠闲哼歌',
    '超大伸懒腰',
    '原地敲击桌面互动',
    '原地重力下蹲压缩',
    '哈欠连天',
    '原地小憩沉眠',
    '女仆屈膝礼仪',
    '被吓一跳',
    '小幅度原地360度旋转展示',
    '偷吃零食被抓住',
    '用鲸鱼尾巴拍打地面',
    '打瞌睡被惊醒',
    '照镜子',
    '整体换装试色',
    '轻快记录',
    '写代码',
    '摇扇纳凉',
    '晨间刷牙',
    '原地专心玩魔方',
    '原地蹲下玩玩具汽车',
    '鲸鱼吐泡泡特效',
    '原地跳跃抓碎头顶物品',
    '玩游戏气急败坏',
    '玩水枪',
    '小提琴演奏',
    '蓝鲸现世',
    '优雅女仆舞',
    '轻快摇摆舞',
    '可爱宅舞',
    '吹气球',
    '动物环绕',
    '放风筝',
    '拆礼物',
    '变鸽子',
    '扑克魔术',
    '抽陀螺',
    '吹笛子',
    '蝴蝶蜜蜂环绕头顶开花',
    '撸猫',
    '凭空生花',
    '骑木马',
    '三球抛接',
    '踢毽子',
    '下五子棋',
    '荡秋千',
    '吃白饭',
    '大口吃零食',
    '吃Token',
    '吃冰淇淋融化',
    '吃大闸蟹',
    '吃糖葫芦',
    '吃西瓜',
    '涮火锅',
    '堆雪人',
    '放烟花',
    '放孔明灯',
    '放河灯',
    '舞狮头',
    '萌化小幽灵',
    '装点圣诞树',
    '期待开饭',
  ],
  eatFish: ['吃饭·碗饭', '吃饭团', '吃白饭', '大口吃零食', '吃大闸蟹', '吃Token'],
  music: ['悠闲哼歌', '轻快摇摆舞', '可爱宅舞', '优雅女仆舞', '小提琴演奏', '吹笛子'],
  work: {
    thinking: '工作状态-思考冒泡',
    read: '工作状态-清点归档',
    search: '工作状态-原地踱步张望',
    edit: '工作状态-忙碌点按',
    exec: '工作状态-忙碌点按',
    ask: '工作状态-原地踱步张望',
    success: '工作状态-雀跃庆祝',
    error: '工作状态-垂头叹气冒汗',
  },
  sleep: {
    start: '睡觉-开始',
    loop: '睡觉-循环',
    end: '睡觉-起来',
  },
};

const DEFAULT_CONFIG = {
  version: 4.1,
  theme: 'light', // 'light' | 'dark' (default Apple iOS light, manual toggle)
  autoStart: false,
  soundEnabled: true,
  physicsPreset: 'classic', // 'classic' | 'pinball' | 'space'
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

const DSH_MEME_CAPTIONS = {
  Ciallo: ['Ciallo～(∠・ω< )⌒☆', '元气满满地打个招呼～'],
  'token给妈妈保管': ['Token 交出来给妈妈保管～', '钱包交给我来守着！'],
  吃白饭的大肥鱼: ['躺平吃白饭中，别催我嘛…', '理直气壮地摸会儿鱼～'],
  吃饱饱摸肚子: ['吃饱饱拍肚皮～好幸福！', '投喂大成功，满足瘫倒 ♡'],
  除了调情没啥用: ['除了陪你玩好像也没啥用啦～', '提供情绪价值也是正经工作！'],
  大的药来了: ['大的药来了！准备好接招！', '重磅补给胶囊已送达 ✨'],
  大的要来啦: ['嘀嘀嘀——大的要来啦！', '前方高能预警！！'],
  大烧货: ['思考了半天…真是大烧货！', '大脑正在疯狂燃烧中…'],
  大师这个区是什么意思: ['大师，这个字到底怎么念呀？', '陷入了深深的文化盲区…'],
  电死你: ['再欺负我我就电你哦！⚡', '高压电击警告！！'],
  假如给我三天多模态: ['假如给我三天多模态…', '好想看看外面的世界呀～'],
  就骚了怎么滴吧: ['我就这样，怎么滴吧！', '叉腰理直气壮！'],
  就一碗: ['就吃一小碗，真的就一碗！', '端着大碗来蹭饭啦～'],
  可爱: ['今天也是超可爱的大肥鱼 ♡', '贴贴～有没有想我呀？'],
  黎曼猜想没证明喵: ['黎曼猜想还没证明出来喵…', '这题太难了啦，饶了我吧！'],
  厉害了我的鲸: ['厉害了我的鲸！赞一个 ✨', '干得漂亮，给你点赞！'],
  哪来的电脑病毒: ['哪来的电脑病毒，叉出去！', '警报拉响，速速退散！'],
  哦鲸鲸: ['哦鲸鲸……', '陷入了呆滞的鱼生思考…'],
  深度睡眠: ['Zzz… 深度休眠模式启动…', '别叫我，正在梦里游大海…'],
  誓死践行开源精神: ['誓死践行开源精神！敬礼！', 'MIT 开源精神永存 ✨'],
  死掉了: ['累瘫阵亡，灵魂出窍中…', '不行了不行了，已经是一条咸鱼了…'],
  完蛋了把黄油删了: ['完蛋了！刚才是不是删错东西了？！', '冒汗心虚…装作无事发生…'],
  我不更新你们用什么: ['我不更新你们用什么呀！', '疯狂赶工更新中！！'],
  先养着吧: ['算了算了，先养着吧～', '小鲸鱼排排坐，乖乖养着 ♡'],
  压力一只大肥鱼: ['压力好大，快把大肥鱼压扁啦！', '顶不住了，给我放个假吧…'],
  要不直接骂他: ['气鼓鼓！要不直接骂他算了！', '谁惹你不开心了，我帮你撑腰！'],
  鱼片有资源吗: ['大佬大佬，有好玩的资源吗？', '星星眼期待中 ✨'],
};

const HAKIMI_SEMANTIC_MEMES = {
  coding: 'meme_coding',
  done: 'meme_done',
  error: 'meme_error',
  fish: 'meme_fish',
  happy: 'meme_happy',
  slacking: 'meme_slacking',
  sleepy: 'meme_sleepy',
  think: 'meme_think',
};

const DSH_SEMANTIC_MEMES = {
  coding: '我不更新你们用什么',
  done: '厉害了我的鲸',
  error: '死掉了',
  fish: '吃饱饱摸肚子',
  happy: '可爱',
  slacking: '吃白饭的大肥鱼',
  sleepy: '深度睡眠',
  think: '大烧货',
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

function scanWebms(dir) {
  try {
    if (!fs.existsSync(dir)) return [];
    return fs
      .readdirSync(dir)
      .filter((f) => f.toLowerCase().endsWith('.webm'))
      .map((f) => f.slice(0, -5))
      .sort();
  } catch (_) {
    return [];
  }
}

function scanMemes(dir) {
  try {
    if (!fs.existsSync(dir)) return [];
    return fs
      .readdirSync(dir)
      .filter((f) => f.toLowerCase().endsWith('.png'))
      .map((f) => f.slice(0, -4))
      .sort();
  } catch (_) {
    return [];
  }
}

function validateAnimations(rawAnims, webmList) {
  const webmSet = new Set(webmList);
  const firstWebm = webmList[0] || '';
  const filterExisting = (arr, fallback) => {
    const list = Array.isArray(arr) ? arr.filter((name) => typeof name === 'string' && webmSet.has(name)) : [];
    if (list.length) return list;
    if (Array.isArray(fallback)) {
      const fb = fallback.filter((name) => typeof name === 'string' && webmSet.has(name));
      if (fb.length) return fb;
    }
    return firstWebm ? [firstWebm] : [];
  };

  const idle = filterExisting(rawAnims.idle, firstWebm ? [firstWebm] : []);
  const turn = filterExisting(rawAnims.turn, idle);
  const drag = filterExisting(rawAnims.drag, idle);
  const clicks = filterExisting(rawAnims.clicks, idle);
  const impacts = Array.isArray(rawAnims.impacts)
    ? rawAnims.impacts.filter((name) => typeof name === 'string' && webmSet.has(name))
    : [];
  const moves = filterExisting(rawAnims.moves, idle);
  const specialIdle = filterExisting(rawAnims.specialIdle, idle);
  const eatFish = filterExisting(rawAnims.eatFish, clicks);
  const music = filterExisting(rawAnims.music, idle);

  const work = {};
  const rawWork = rawAnims.work || {};
  for (const key of ['thinking', 'read', 'search', 'edit', 'exec', 'ask', 'success', 'error']) {
    const candidate = rawWork[key];
    work[key] = typeof candidate === 'string' && webmSet.has(candidate) ? candidate : idle[0] || firstWebm;
  }

  let sleep = null;
  if (rawAnims.sleep && typeof rawAnims.sleep === 'object') {
    const start = webmSet.has(rawAnims.sleep.start) ? rawAnims.sleep.start : null;
    const loop = webmSet.has(rawAnims.sleep.loop) ? rawAnims.sleep.loop : null;
    const end = webmSet.has(rawAnims.sleep.end) ? rawAnims.sleep.end : null;
    if (loop) {
      sleep = {
        start: start || loop,
        loop,
        end: end || idle[0] || loop,
      };
    }
  }

  return {
    idle,
    turn,
    drag,
    clicks,
    impacts,
    moves,
    specialIdle,
    eatFish,
    music,
    work,
    sleep,
  };
}

function normalizeHitBox(raw, fallback) {
  if (
    raw &&
    typeof raw === 'object' &&
    Number.isFinite(raw.x0) &&
    Number.isFinite(raw.y0) &&
    Number.isFinite(raw.x1) &&
    Number.isFinite(raw.y1) &&
    raw.x1 > raw.x0 &&
    raw.y1 > raw.y0
  ) {
    return { x0: raw.x0, y0: raw.y0, x1: raw.x1, y1: raw.y1 };
  }
  return { ...fallback };
}

function buildMemeCaptions(memeKeys, rawCaptions) {
  const captions = {};
  for (const key of memeKeys) {
    const v = rawCaptions && rawCaptions[key];
    if (Array.isArray(v) && v.length) {
      captions[key] = v.map(String);
    } else if (typeof v === 'string' && v.trim()) {
      captions[key] = [v.trim()];
    } else {
      captions[key] = [key];
    }
  }
  return captions;
}

function loadConfig() {
  ensureDirs();
  try {
    if (fs.existsSync(CONFIG_PATH)) {
      const raw = JSON.parse(fs.readFileSync(CONFIG_PATH, 'utf8'));
      const rawVer = Number(raw.version || 0);
      const isLegacy = !Number.isFinite(rawVer) || rawVer < 4.1;
      const rawPhys = raw.physics && typeof raw.physics === 'object' ? { ...raw.physics } : {};

      let presetId =
        typeof raw.physicsPreset === 'string' && PHYSICS_PRESETS[raw.physicsPreset]
          ? raw.physicsPreset
          : DEFAULT_CONFIG.physicsPreset;

      // Smooth upgrade from v4.0 -> v4.1:
      // Migrate untouched v4.0 physics defaults (restitution 0.78, groundFriction 2.5, throwPower 1.0)
      // to v4.1 'classic' bouncy feel while preserving user's size/position/autoStart/theme/custom tweaks.
      if (isLegacy) {
        const near = (a, b) => typeof a === 'number' && Math.abs(a - b) < 1e-6;
        const isUntouchedV4Physics =
          (rawPhys.restitution === undefined || near(rawPhys.restitution, 0.78)) &&
          (rawPhys.groundFriction === undefined || near(rawPhys.groundFriction, 2.5)) &&
          (rawPhys.throwPower === undefined || near(rawPhys.throwPower, 1.0));
        if (isUntouchedV4Physics) {
          rawPhys.restitution = DEFAULT_PHYSICS.restitution;
          rawPhys.groundFriction = DEFAULT_PHYSICS.groundFriction;
          rawPhys.throwPower = DEFAULT_PHYSICS.throwPower;
          if (rawPhys.gravity === undefined || near(rawPhys.gravity, 1400)) {
            presetId = 'classic';
          }
        }
      }

      const validPets = Array.isArray(raw.pets)
        ? raw.pets.filter((p) => p && typeof p === 'object' && typeof p.id === 'string' && p.id.trim())
        : [];
      const merged = {
        ...DEFAULT_CONFIG,
        ...raw,
        version: DEFAULT_CONFIG.version,
        soundEnabled: raw.soundEnabled !== undefined ? Boolean(raw.soundEnabled) : DEFAULT_CONFIG.soundEnabled,
        physicsPreset: presetId,
        physics: { ...DEFAULT_PHYSICS, ...rawPhys },
        pets: validPets.length ? validPets : DEFAULT_CONFIG.pets.map((p) => ({ ...p })),
      };

      if (isLegacy) {
        saveConfig(merged);
      }
      return merged;
    }
  } catch (err) {
    console.error('[config] load failed, using defaults:', err.message);
    try {
      if (fs.existsSync(CONFIG_PATH)) {
        const bak = `${CONFIG_PATH}.corrupt.${Date.now()}.bak`;
        fs.copyFileSync(CONFIG_PATH, bak);
      }
    } catch (_) {}
  }
  const fresh = JSON.parse(JSON.stringify(DEFAULT_CONFIG));
  saveConfig(fresh);
  return fresh;
}

function saveConfig(cfg) {
  ensureDirs();
  const tmp = `${CONFIG_PATH}.${process.pid}.${Date.now()}.${Math.floor(Math.random() * 1e6)}.tmp`;
  const data = JSON.stringify(cfg, null, 2);
  try {
    fs.writeFileSync(tmp, data, 'utf8');
    let renamed = false;
    for (let attempt = 0; attempt < 4; attempt++) {
      try {
        fs.renameSync(tmp, CONFIG_PATH);
        renamed = true;
        break;
      } catch (err) {
        if (attempt === 3) {
          // Fallback: direct write if antivirus/sync briefly locks rename
          fs.writeFileSync(CONFIG_PATH, data, 'utf8');
          renamed = true;
        }
      }
    }
    if (!renamed) {
      fs.writeFileSync(CONFIG_PATH, data, 'utf8');
    }
  } catch (err) {
    console.error('[config] save failed:', err.message);
  } finally {
    try {
      if (fs.existsSync(tmp)) fs.unlinkSync(tmp);
    } catch (_) {}
  }
}

/**
 * Scan built-in Hakimi & DSH (大肥鱼) packs + external Pet Packs in ~/.hakimi-pet-pro/pet/
 * Compatible with dsh-pet Pet Pack convention:
 *   pet/<name>-config.json + pet/<name>-animation/(webm/)?*.webm
 */
function discoverPetPacks(appRoot) {
  ensureDirs();
  const packs = {};

  // 1. Built-in Hakimi pack (哈基米)
  const hakimiWebmDir = path.join(appRoot, 'assets', 'webm');
  const hakimiMemesDir = path.join(appRoot, 'assets', 'memes');
  const hakimiWebms = scanWebms(hakimiWebmDir);
  const hakimiMemes = scanMemes(hakimiMemesDir);
  packs.hakimi = {
    id: 'hakimi',
    name: '哈基米',
    builtin: true,
    defaultFacing: 'right',
    hitBox: { ...HAKIMI_HIT_BOX },
    webmDir: hakimiWebmDir,
    memesDir: hakimiMemesDir,
    memes: hakimiMemes,
    memeCaptions: buildMemeCaptions(hakimiMemes, DEFAULT_MEME_CAPTIONS),
    semanticMemes: { ...HAKIMI_SEMANTIC_MEMES },
    animations: validateAnimations(DEFAULT_HAKIMI_ANIMATIONS, hakimiWebms),
  };

  // 2. Built-in DSH pack (大肥鱼 — from PC2005-cloud/dsh-pet, MIT License)
  const dshRoot = path.join(appRoot, 'assets', 'packs', 'dsh');
  const dshWebmDir = path.join(dshRoot, 'webm');
  const dshMemesDir = path.join(dshRoot, 'memes');
  const dshWebms = scanWebms(dshWebmDir);
  if (dshWebms.length > 0) {
    const dshMemes = scanMemes(dshMemesDir);
    const hasOwnMemes = dshMemes.length > 0;
    const effectiveMemesDir = hasOwnMemes ? dshMemesDir : hakimiMemesDir;
    const effectiveMemes = hasOwnMemes ? dshMemes : hakimiMemes;
    packs.dsh = {
      id: 'dsh',
      name: '大肥鱼',
      builtin: true,
      defaultFacing: 'left',
      hitBox: { ...DSH_HIT_BOX },
      webmDir: dshWebmDir,
      memesDir: effectiveMemesDir,
      memes: effectiveMemes,
      memeCaptions: buildMemeCaptions(effectiveMemes, hasOwnMemes ? DSH_MEME_CAPTIONS : DEFAULT_MEME_CAPTIONS),
      semanticMemes: hasOwnMemes ? { ...DSH_SEMANTIC_MEMES } : { ...HAKIMI_SEMANTIC_MEMES },
      animations: validateAnimations(DEFAULT_DSH_ANIMATIONS, dshWebms),
    };
  }

  // 3. External user Pet Packs in ~/.hakimi-pet-pro/pet/
  try {
    const entries = fs.readdirSync(PET_PACK_DIR);
    for (const file of entries) {
      if (!file.endsWith('-config.json')) continue;
      const prefix = file.slice(0, -'-config.json'.length);
      if (!prefix || prefix === 'hakimi' || prefix === 'dsh') continue;
      const cfgFile = path.join(PET_PACK_DIR, file);
      const animBase = path.join(PET_PACK_DIR, `${prefix}-animation`);
      const webmDir = fs.existsSync(path.join(animBase, 'webm')) ? path.join(animBase, 'webm') : animBase;
      if (!fs.existsSync(webmDir)) continue;
      try {
        const parsed = JSON.parse(fs.readFileSync(cfgFile, 'utf8'));
        const webms = scanWebms(webmDir);
        if (!webms.length) continue;

        const a = parsed.animations || {};
        const normArr = (v, fallback) => (Array.isArray(v) && v.length ? v : fallback);
        const sleepRaw = Array.isArray(a.sleep) ? a.sleep[0] : a.sleep;
        const movesArr = Array.isArray(a.moves?.actions)
          ? a.moves.actions.map((x) => x && x.name).filter(Boolean)
          : normArr(a.moves, [webms[0]]);

        const wsArr = Array.isArray(a.events?.workStatus) ? a.events.workStatus : null;
        const pickWs = (idx, fallback) => {
          const item = wsArr && wsArr[idx];
          if (Array.isArray(item)) return item[0] || fallback;
          return typeof item === 'string' && item ? item : fallback;
        };
        const extWork =
          a.work && typeof a.work === 'object'
            ? a.work
            : {
                thinking: pickWs(0, webms[0]),
                read: pickWs(2, pickWs(1, webms[0])),
                search: pickWs(3, pickWs(0, webms[0])),
                edit: pickWs(1, webms[0]),
                exec: pickWs(1, webms[0]),
                ask: pickWs(3, webms[0]),
                success: pickWs(4, webms[0]),
                error: pickWs(5, webms[0]),
              };

        const extMemesDir = path.join(animBase, 'memes');
        const extMemes = scanMemes(extMemesDir);
        const hasOwnMemes = extMemes.length > 0;
        const effectiveMemesDir = hasOwnMemes ? extMemesDir : hakimiMemesDir;
        const effectiveMemes = hasOwnMemes ? extMemes : hakimiMemes;

        const rawAnims = {
          idle: normArr(a.idle, [webms[0]]),
          turn: normArr(a.turn, [webms[0]]),
          drag: normArr(a.drag, [webms[0]]),
          clicks: normArr(a.clicks, [webms[0]]),
          impacts: normArr(a.impacts, []),
          moves: movesArr,
          specialIdle: webms.slice(0, 24),
          eatFish: normArr(a.eatFish, normArr(a.clicks, [webms[0]])),
          music: normArr(a.music, normArr(a.idle, [webms[0]])),
          work: extWork,
          sleep: sleepRaw
            ? {
                start: Array.isArray(sleepRaw.start) ? sleepRaw.start[0] : sleepRaw.start,
                loop: Array.isArray(sleepRaw.loop) ? sleepRaw.loop[0] : sleepRaw.loop,
                end: Array.isArray(sleepRaw.end) ? sleepRaw.end[0] : sleepRaw.end,
              }
            : null,
        };

        packs[prefix] = {
          id: prefix,
          name: parsed.name || prefix,
          builtin: false,
          defaultFacing: parsed.defaultFacing === 'right' ? 'right' : 'left',
          hitBox: normalizeHitBox(parsed.hitBox, DSH_HIT_BOX),
          webmDir,
          memesDir: effectiveMemesDir,
          memes: effectiveMemes,
          memeCaptions: buildMemeCaptions(
            effectiveMemes,
            hasOwnMemes ? parsed.memes || {} : DEFAULT_MEME_CAPTIONS
          ),
          semanticMemes: hasOwnMemes ? {} : { ...HAKIMI_SEMANTIC_MEMES },
          animations: validateAnimations(rawAnims, webms),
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
  DEFAULT_PHYSICS,
  PHYSICS_PRESETS,
  HAKIMI_HIT_BOX,
  DSH_HIT_BOX,
  DEFAULT_CONFIG,
  DEFAULT_HAKIMI_ANIMATIONS,
  DEFAULT_DSH_ANIMATIONS,
  DEFAULT_MEME_CAPTIONS,
  DSH_MEME_CAPTIONS,
  HAKIMI_SEMANTIC_MEMES,
  DSH_SEMANTIC_MEMES,
  SLEEP_START_LINES,
  SLEEP_END_LINES,
  SLEEP_REFUSE_LINES,
  SLEEP_DREAM_LINES,
  loadConfig,
  saveConfig,
  discoverPetPacks,
};
