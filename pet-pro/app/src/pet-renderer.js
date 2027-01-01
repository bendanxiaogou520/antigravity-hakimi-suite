/* HakimiPet Pro v4.1 — Renderer (Double-Buffered VP9-Alpha + Unified dsh-pet MIT Physics + Soft Sound + Toys 2.0 + Dual Protagonists) */
(async function () {
  'use strict';

  // Unified physics & sound modules loaded by pet.html (<script src="./physics.js"> & <script src="./sound.js">)
  const Phys = window.HakimiPhysics || {};
  const Snd = window.HakimiSound || null;

  const SQ_SQUASH = Phys.SQ_SQUASH ?? 0.55;
  const SQ_DURATION_MS = Phys.SQ_DURATION_MS ?? 220;
  const SLINGSHOT_REF_RATIO = Phys.SLINGSHOT_REF_RATIO ?? 0.6;
  const IMPACT_ANIM_MIN_SPEED = Phys.IMPACT_ANIM_MIN_SPEED ?? 1150;
  const DEFAULT_HIT_BOX = Phys.HIT_BOX || { x0: 210, y0: 55, x1: 430, y1: 315 };

  // DOM refs
  const stageEl = document.getElementById('stage');
  const hitboxEl = document.getElementById('hitbox');
  const bubbleEl = document.getElementById('bubble');
  const bubbleMemeEl = document.getElementById('bubble-meme');
  const bubbleTextEl = document.getElementById('bubble-text');
  const slingSvg = document.getElementById('sling-svg');
  const fxLayer = document.getElementById('fx-layer');
  const ctxMenu = document.getElementById('ctx-menu');
  const ctxSleepLabel = document.getElementById('ctx-sleep-label');
  const ctxSwitchLabel = document.getElementById('ctx-switch-label');
  const vidA = document.getElementById('vid-a');
  const vidB = document.getElementById('vid-b');

  // Guard against any unexpected broken image in meme bubble
  bubbleMemeEl.onerror = () => {
    bubbleMemeEl.classList.remove('has-img');
    bubbleMemeEl.removeAttribute('src');
  };

  const init = await window.hakimiAPI.getInitData();
  let config = init.config;
  let petCfg = init.petCfg;
  let pack = init.pack;
  let petPacks = init.petPacks || {};
  let workArea = init.workArea;
  let dims = init.dims;
  const C = init.constants;

  // Sync soft sound toggle
  Snd?.setEnabled(config.soundEnabled !== false);

  // Stage coordinates (screen space of stage top-left)
  let stageX = window.screenX + dims.padSide;
  let stageY = window.screenY + dims.padTop;
  let vx = 0;
  let vy = 0;
  let facing = pack?.defaultFacing || 'right'; // 'left' | 'right'
  let tiltDeg = 0;
  let squashStart = 0;
  let squashDepth = SQ_SQUASH;
  let mode = petCfg.sleeping ? 'sleep_loop' : 'idle';
  // modes: 'idle' | 'walk' | 'drag' | 'slingshot' | 'flying' | 'impact' | 'sleep_start' | 'sleep_loop' | 'sleep_end' | 'music' | 'work' | 'special'

  let activeVid = vidA;
  let standbyVid = vidB;
  let currentAnimName = '';
  let currentAnimLoop = false;
  let menuOpen = false;
  let hovered = false;
  let bubbleTimer = null;
  let dreamTimer = null;
  let workWatchdogTimer = null;
  let walkTargetX = null;
  let dragOffsetX = 0;
  let dragOffsetY = 0;
  let dragTrail = [];
  let pointerDownTime = 0;
  let pointerDownScreenX = 0;
  let pointerDownScreenY = 0;
  let lastClickTime = 0;
  let slingOriginX = 0;
  let slingOriginY = 0;
  let slingCurX = 0;
  let slingCurY = 0;
  let audioPeakSmooth = 0;
  let musicActiveSince = 0;
  let lastNoteTime = 0;

  // Flight impact tracking (never interrupts bounces; evaluated only at rest)
  let maxFlightImpactSpeed = 0;
  let lastImpactAnimTime = 0;
  let lastReportTs = 0;

  // Toys 2.0 state
  let toyState = {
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
  };
  let wasWandActive = false;
  let wasAnyToyActive = false;
  let isChasingToy = false;
  let chasingFishId = null;
  let wasChasingHeldFish = false;
  const claimedFishIds = new Set();
  const fishEatReqCooldown = new Map();
  const ballBatCooldown = new Map();
  let lastHeldFishEatReq = 0;
  let lastWandBatTs = 0;
  let pounceState = 'none'; // 'none' | 'crouch' | 'leap'
  let pounceUntil = 0;
  let lastPounceTs = 0;
  let pounceTargetX = 0;
  let pounceTargetY = 0;
  let toyRecoilUntil = 0;
  let toyRecoilVx = 0;
  let toyRecoilVy = 0;
  let activeMoveClip = '';
  let lastTeammatePos = null; // { x, y, ts }

  const pick = (arr) => (Array.isArray(arr) && arr.length ? arr[Math.floor(Math.random() * arr.length)] : '');
  const fileUrl = (dir, name, ext) => {
    const norm = String(dir || '').replace(/\\/g, '/').replace(/^\/+/, '');
    const encodedDir = norm
      .split('/')
      .map((seg, idx) => (idx === 0 && /^[a-zA-Z]:$/.test(seg) ? seg : encodeURIComponent(seg)))
      .join('/');
    return 'file:///' + encodedDir + '/' + encodeURIComponent(name + ext);
  };

  function getHitBox() {
    const hb = pack && pack.hitBox;
    if (hb && Number.isFinite(hb.x0) && Number.isFinite(hb.y0) && Number.isFinite(hb.x1) && Number.isFinite(hb.y1)) {
      return hb;
    }
    return DEFAULT_HIT_BOX;
  }

  function getPetCenter() {
    const hb = getHitBox();
    return {
      cx: stageX + (((hb.x0 + hb.x1) * 0.5) / 640) * dims.stageW,
      cy: stageY + (((hb.y0 + hb.y1) * 0.5) / 360) * dims.stageH,
    };
  }

  function setCenterPosition(cx, cy, b) {
    const hb = getHitBox();
    const offX = (((hb.x0 + hb.x1) * 0.5) / 640) * dims.stageW;
    const offY = (((hb.y0 + hb.y1) * 0.5) / 360) * dims.stageH;
    stageX = Math.max(b.minX, Math.min(b.maxX, cx - offX));
    stageY = Math.max(b.minY, Math.min(b.maxY, cy - offY));
  }

  // Pack-agnostic animation pickers (works for Hakimi, DSH, and any external pack)
  function getIdleAnim() {
    const a = pack?.animations || {};
    return pick(a.idle) || pick(a.specialIdle) || pick(a.clicks);
  }

  function getDragAnim() {
    const a = pack?.animations || {};
    return pick(a.drag) || getIdleAnim();
  }

  function getMoveAnim(urgent = false) {
    const moves = pack?.animations?.moves || [];
    if (!moves.length) return getIdleAnim();
    if (urgent) {
      const fastPool = moves.filter((m) => /急躁|小跑|奔跑|walk|run/i.test(m));
      if (fastPool.length) return pick(fastPool);
    }
    return pick(moves);
  }

  function ensureRunningClip(urgent = false) {
    const moves = pack?.animations?.moves || [];
    if (!moves.length) return;
    if (!moves.includes(currentAnimName) || !currentAnimLoop) {
      if (!activeMoveClip || !moves.includes(activeMoveClip)) {
        activeMoveClip = getMoveAnim(urgent);
      }
      playClip(activeMoveClip, { loop: true });
    }
  }

  function getEatFishAnim() {
    const a = pack?.animations || {};
    return pick(a.eatFish) || pick(a.clicks) || getIdleAnim();
  }

  function getHappyJumpAnim() {
    const clicks = pack?.animations?.clicks || [];
    if (clicks.includes('happy_jump')) return 'happy_jump';
    if (clicks.includes('点击回应-开心跃动')) return '点击回应-开心跃动';
    if (clicks.includes('点击回应-元气挥手')) return '点击回应-元气挥手';
    return pick(clicks) || getIdleAnim();
  }

  function getBlushAnim() {
    const clicks = pack?.animations?.clicks || [];
    if (clicks.includes('pet_blush')) return 'pet_blush';
    if (clicks.includes('点击回应-害羞惊讶')) return '点击回应-害羞惊讶';
    if (clicks.includes('点击回应-挠痒咯咯笑')) return '点击回应-挠痒咯咯笑';
    return pick(clicks) || getIdleAnim();
  }

  function getPoutAnim() {
    const clicks = pack?.animations?.clicks || [];
    if (clicks.includes('poke_pout')) return 'poke_pout';
    if (clicks.includes('点击回应-傲娇生气')) return '点击回应-傲娇生气';
    return pick(clicks) || getIdleAnim();
  }

  function resolveMemeKey(keyOrSemantic) {
    if (!keyOrSemantic) return null;
    const memes = Array.isArray(pack?.memes) ? pack.memes : null;
    const sem = pack?.semanticMemes || {};
    // Direct hit in pack.memes
    if (memes && memes.includes(keyOrSemantic)) return keyOrSemantic;
    // Semantic key like 'fish', 'happy', 'done', 'error', 'coding'
    if (sem[keyOrSemantic] && (!memes || memes.includes(sem[keyOrSemantic]))) {
      return sem[keyOrSemantic];
    }
    // Legacy hakimi key like 'meme_fish' -> semantic 'fish'
    if (typeof keyOrSemantic === 'string' && keyOrSemantic.startsWith('meme_')) {
      const stripped = keyOrSemantic.slice(5);
      if (sem[stripped] && (!memes || memes.includes(sem[stripped]))) {
        return sem[stripped];
      }
    }
    // If pack has no explicit memes list, allow key directly
    if (!memes || !memes.length) return keyOrSemantic;
    return null;
  }

  function applyTheme() {
    document.documentElement.setAttribute('data-theme', config.theme === 'dark' ? 'dark' : 'light');
  }

  function updateContextMenuLabels() {
    if (ctxSleepLabel) {
      ctxSleepLabel.textContent = mode.startsWith('sleep') ? '叫醒她 (Z)' : '哄她睡觉 (Z)';
    }
    if (ctxSwitchLabel) {
      if (petCfg.packId === 'hakimi' && petPacks.dsh) {
        ctxSwitchLabel.textContent = '切换成大肥鱼';
      } else if (petCfg.packId === 'dsh' && petPacks.hakimi) {
        ctxSwitchLabel.textContent = '切换成哈基米';
      } else {
        ctxSwitchLabel.textContent = '切换主角';
      }
    }
  }

  function layoutStage() {
    stageEl.style.left = dims.padSide + 'px';
    stageEl.style.top = dims.padTop + 'px';
    stageEl.style.width = dims.stageW + 'px';
    stageEl.style.height = dims.stageH + 'px';

    const hb = getHitBox();
    const hbX = (hb.x0 / 640) * dims.stageW;
    const hbY = (hb.y0 / 360) * dims.stageH;
    const hbW = ((hb.x1 - hb.x0) / 640) * dims.stageW;
    const hbH = ((hb.y1 - hb.y0) / 360) * dims.stageH;
    hitboxEl.style.left = hbX + 'px';
    hitboxEl.style.top = hbY + 'px';
    hitboxEl.style.width = hbW + 'px';
    hitboxEl.style.height = hbH + 'px';

    bubbleEl.style.left = Math.round(dims.padSide + dims.stageW * 0.5) + 'px';
    bubbleEl.style.top = Math.round(dims.padTop + (hb.y0 / 360) * dims.stageH - 12) + 'px';
    updateContextMenuLabels();
  }

  function shouldMirrorX() {
    const defaultFacing = pack?.defaultFacing || 'right';
    const isMovingAnim = (pack?.animations?.moves || []).includes(currentAnimName);
    if (defaultFacing === 'left') {
      // DSH native art faces left; mirror cleanly whenever facing right (except while sleeping)
      return !mode.startsWith('sleep') && facing === 'right';
    }
    // Hakimi native art faces right on walk/chase, front-facing on idle
    if (isMovingAnim || mode === 'walk' || isChasingToy) {
      return facing !== defaultFacing;
    }
    return false;
  }

  function applyVideoTransform(scaleY) {
    const mirrorX = shouldMirrorX();
    let tf = '';
    if (typeof Phys.petTransform === 'function') {
      tf = Phys.petTransform({ tiltDeg, mirrorX, scaleY });
    } else {
      const parts = [];
      if (Math.abs(tiltDeg) > 0.05) parts.push(`rotate(${tiltDeg.toFixed(1)}deg)`);
      if (mirrorX) parts.push('scaleX(-1)');
      if (scaleY !== undefined && Math.abs(scaleY - 1) > 0.002) {
        parts.push(`translateY(${((1 - scaleY) * 50).toFixed(2)}%)`);
        parts.push(`scaleY(${scaleY.toFixed(3)})`);
      }
      tf = parts.join(' ');
    }
    vidA.style.transform = tf;
    vidB.style.transform = tf;
  }

  let playSeq = 0;

  function playClip(animName, { loop = false, onEnd = null } = {}) {
    if (!animName) return;
    const seq = ++playSeq;
    currentAnimName = animName;
    currentAnimLoop = loop;
    const url = fileUrl(pack.webmDir, animName, '.webm');
    standbyVid.onended = null;
    standbyVid.onerror = null;
    standbyVid.loop = loop;
    standbyVid.src = url;
    standbyVid.currentTime = 0;

    let swapped = false;
    const finishIfNeeded = () => {
      if (!loop && onEnd && seq === playSeq) {
        onEnd();
      }
    };
    const swapIn = () => {
      if (swapped || seq !== playSeq) return;
      swapped = true;
      standbyVid.classList.add('active');
      activeVid.classList.remove('active');
      try {
        activeVid.pause();
      } catch (_) {}
      const prev = activeVid;
      activeVid = standbyVid;
      standbyVid = prev;
      if (!loop && onEnd) {
        activeVid.onended = () => {
          activeVid.onended = null;
          finishIfNeeded();
        };
      }
    };

    standbyVid.onerror = () => {
      standbyVid.onerror = null;
      if (seq === playSeq) finishIfNeeded();
    };

    const p = standbyVid.play();
    if (p && p.then) {
      p.then(swapIn).catch(() => {
        swapIn();
        if (!loop && onEnd && seq === playSeq) {
          setTimeout(finishIfNeeded, 250);
        }
      });
    } else {
      swapIn();
    }
  }

  function showBubble(text, durationMs = 4200, memeKey = null) {
    if (bubbleTimer) {
      clearTimeout(bubbleTimer);
      bubbleTimer = null;
    }
    const resolvedMeme = memeKey && config.memeBubblesEnabled ? resolveMemeKey(memeKey) : null;
    if (resolvedMeme && pack?.memesDir) {
      bubbleMemeEl.src = fileUrl(pack.memesDir, resolvedMeme, '.png');
      bubbleMemeEl.classList.add('has-img');
    } else {
      bubbleMemeEl.classList.remove('has-img');
      bubbleMemeEl.removeAttribute('src');
    }
    bubbleTextEl.textContent = text || '';
    bubbleEl.classList.add('show');
    if (durationMs > 0) {
      bubbleTimer = setTimeout(() => {
        bubbleEl.classList.remove('show');
      }, durationMs);
    }
  }

  function spawnFx(glyph, color) {
    const el = document.createElement('div');
    el.className = 'fx-item';
    el.textContent = glyph;
    el.style.left = dims.padSide + dims.stageW * (0.36 + Math.random() * 0.28) + 'px';
    el.style.top = dims.padTop + dims.stageH * (0.18 + Math.random() * 0.14) + 'px';
    el.style.fontSize = 15 + Math.random() * 6 + 'px';
    el.style.color = color;
    el.style.setProperty('--dx', `${Math.round((Math.random() - 0.5) * 48)}px`);
    fxLayer.appendChild(el);
    setTimeout(() => el.remove(), 1400);
  }

  function showRandomMeme() {
    if (mode.startsWith('sleep')) {
      showBubble(pick(C.SLEEP_REFUSE_LINES), 2600);
      return;
    }
    const keys =
      Array.isArray(pack?.memes) && pack.memes.length
        ? pack.memes
        : Object.keys(pack?.memeCaptions || C.DEFAULT_MEME_CAPTIONS || {});
    if (!keys.length) return;
    const key = pick(keys);
    const captionsMap = pack?.memeCaptions || C.DEFAULT_MEME_CAPTIONS || {};
    const lines = captionsMap[key];
    const line = Array.isArray(lines) && lines.length ? pick(lines) : key;
    showBubble(line, 4800, key);
    startSquash(0.76);
    Snd?.playPetHappy();
  }

  function startSquash(depth = SQ_SQUASH) {
    squashStart = performance.now();
    squashDepth = depth;
  }

  function getSideAllow() {
    return Math.round(dims.stageW * 0.25);
  }

  function getBounds() {
    const sideAllow = getSideAllow();
    if (typeof Phys.throwBoundsIn === 'function') {
      return Phys.throwBoundsIn(workArea, dims.stageW, sideAllow);
    }
    return {
      minX: workArea.x - sideAllow,
      minY: workArea.y,
      maxX: workArea.x + workArea.width - dims.stageW + sideAllow,
      maxY: workArea.y + workArea.height - dims.stageH,
    };
  }

  function syncWindowPosition() {
    if (!Number.isFinite(stageX) || !Number.isFinite(stageY)) {
      stageX = workArea.x + workArea.width - dims.stageW - 28;
      stageY = workArea.y + workArea.height - dims.stageH - 20;
      vx = 0;
      vy = 0;
    }
    window.hakimiAPI.moveWindow(stageX - dims.padSide, stageY - dims.padTop);
  }

  function hasAnyActiveToy() {
    return Boolean(
      toyState.wandActive ||
        toyState.fishHoldActive ||
        (toyState.fishes && toyState.fishes.some((f) => !claimedFishIds.has(f.id))) ||
        (toyState.balls && toyState.balls.length > 0)
    );
  }

  function enterFlying(newVx, newVy, resetPeak = true) {
    vx = Number.isFinite(newVx) ? newVx : 0;
    vy = Number.isFinite(newVy) ? newVy : 0;
    if (resetPeak) maxFlightImpactSpeed = 0;
    walkTargetX = null;
    isChasingToy = false;
    pounceState = 'none';
    mode = 'flying';
  }

  function settleOrDropToFloor() {
    const b = getBounds();
    if (stageY < b.maxY - 12 && !hasAnyActiveToy() && config.physics.gravity > 0) {
      enterFlying(vx * 0.25, 0, true);
      playClip(getDragAnim(), { loop: true });
      return;
    }
    mode = 'idle';
    scheduleNextIdleAction();
  }

  function scheduleNextIdleAction() {
    if (mode !== 'idle') return;
    const anims = pack?.animations || {};
    const r = Math.random();
    if (!petCfg.fixedEnabled && !hasAnyActiveToy() && r < 0.22 && anims.moves?.length) {
      const b = getBounds();
      const dist = 100 + Math.random() * 240;
      const dir = Math.random() < 0.5 ? -1 : 1;
      let target = stageX + dir * dist;
      if (target < b.minX + 20) target = stageX + dist;
      if (target > b.maxX - 20) target = stageX - dist;
      walkTargetX = Math.max(b.minX + 10, Math.min(b.maxX - 10, target));
      facing = walkTargetX >= stageX ? 'right' : 'left';
      mode = 'walk';
      playClip(getMoveAnim(false), {
        loop: false,
        onEnd: () => {
          walkTargetX = null;
          if (mode === 'walk') {
            mode = 'idle';
            scheduleNextIdleAction();
          }
        },
      });
      return;
    }
    if (r < 0.46 && anims.specialIdle?.length) {
      const clip = pick(anims.specialIdle);
      playClip(clip, {
        loop: false,
        onEnd: () => {
          if (mode === 'idle') scheduleNextIdleAction();
        },
      });
      if ((anims.eatFish || []).includes(clip) && config.careBubblesEnabled && Math.random() < 0.5) {
        showBubble('偷偷啃一口好吃的 ♪', 3000);
      }
      return;
    }
    playClip(getIdleAnim(), {
      loop: false,
      onEnd: () => {
        if (mode === 'idle') scheduleNextIdleAction();
      },
    });
  }

  function setSleep(shouldSleep) {
    const sl = pack?.animations?.sleep;
    if (!sl) return;
    if (dreamTimer) {
      clearInterval(dreamTimer);
      dreamTimer = null;
    }
    if (shouldSleep) {
      mode = 'sleep_start';
      walkTargetX = null;
      isChasingToy = false;
      pounceState = 'none';
      vx = 0;
      vy = 0;
      updateContextMenuLabels();
      showBubble(pick(C.SLEEP_START_LINES), 3500);
      playClip(sl.start, {
        loop: false,
        onEnd: () => {
          if (mode !== 'sleep_start') return;
          mode = 'sleep_loop';
          playClip(sl.loop, { loop: true });
          dreamTimer = setInterval(() => {
            if (mode === 'sleep_loop') showBubble(pick(C.SLEEP_DREAM_LINES), 4500);
          }, 42000);
        },
      });
    } else {
      mode = 'sleep_end';
      updateContextMenuLabels();
      showBubble(pick(C.SLEEP_END_LINES), 3500);
      playClip(sl.end, {
        loop: false,
        onEnd: () => {
          settleOrDropToFloor();
        },
      });
    }
  }

  // Only invoked AFTER flight comes to complete rest (never interrupts bouncing!)
  function triggerPostLandingImpact() {
    const now = performance.now();
    if (!config.physics.impactAnimEnabled || mode.startsWith('sleep')) {
      mode = 'idle';
      scheduleNextIdleAction();
      return;
    }
    const impacts = pack?.animations?.impacts || [];
    if (!impacts.length || now - lastImpactAnimTime < 2600) {
      mode = 'idle';
      scheduleNextIdleAction();
      return;
    }
    lastImpactAnimTime = now;
    mode = 'impact';
    showBubble(pick(['哎哟晕乎乎的…', '弹完一圈好晕呀！', '天旋地转转转转…']), 2800);
    playClip(pick(impacts), {
      loop: false,
      onEnd: () => {
        if (mode === 'impact') {
          mode = 'idle';
          scheduleNextIdleAction();
        }
      },
    });
  }

  function renderSlingshotLine() {
    if (mode !== 'slingshot') {
      slingSvg.innerHTML = '';
      return;
    }
    const cx = dims.padSide + dims.stageW / 2;
    const cy = dims.padTop + dims.stageH * 0.55;
    const dx = slingCurX - slingOriginX;
    const dy = slingCurY - slingOriginY;
    const dist = Math.hypot(dx, dy);
    const power =
      typeof Phys.slingshotPower === 'function'
        ? Math.min(3.5, Phys.slingshotPower(dist, dims.stageW))
        : Math.min(3.5, dist / (dims.stageW * SLINGSHOT_REF_RATIO));
    const tx = cx - dx * 0.55;
    const ty = cy - dy * 0.55;
    const col = power > 1.8 ? '#FF3B30' : '#007AFF';
    slingSvg.innerHTML = `
      <line x1="${cx}" y1="${cy}" x2="${tx}" y2="${ty}" stroke="${col}" stroke-width="3.5" stroke-dasharray="6 5" stroke-linecap="round" opacity="0.9"/>
      <circle cx="${tx}" cy="${ty}" r="6" fill="${col}"/>
      <circle cx="${cx}" cy="${cy}" r="${(8 + power * 4).toFixed(1)}" fill="none" stroke="${col}" stroke-width="2" opacity="0.7"/>
    `;
  }

  // Mouse click-through management (forward when off hitbox & menu closed)
  function updateMousePassthrough() {
    if (config.clickThrough) {
      window.hakimiAPI.setIgnoreMouse(true);
      return;
    }
    const interactive = hovered || menuOpen || mode === 'drag' || mode === 'slingshot';
    window.hakimiAPI.setIgnoreMouse(!interactive);
  }

  hitboxEl.addEventListener('mouseenter', () => {
    hovered = true;
    updateMousePassthrough();
  });
  hitboxEl.addEventListener('mouseleave', () => {
    hovered = false;
    updateMousePassthrough();
  });
  ctxMenu.addEventListener('mouseenter', () => {
    hovered = true;
    updateMousePassthrough();
  });
  ctxMenu.addEventListener('mouseleave', () => {
    hovered = false;
    updateMousePassthrough();
  });

  function closeMenu() {
    menuOpen = false;
    ctxMenu.classList.remove('open');
    updateMousePassthrough();
  }

  hitboxEl.addEventListener('contextmenu', (e) => {
    e.preventDefault();
    Snd?.unlock();
    menuOpen = true;
    updateContextMenuLabels();
    ctxMenu.classList.add('open');
    const menuW = ctxMenu.offsetWidth || 184;
    const menuH = ctxMenu.offsetHeight || 280;
    const mx = Math.min(Math.max(8, dims.winW - menuW - 8), Math.max(8, e.clientX));
    const my = Math.min(Math.max(8, dims.winH - menuH - 8), Math.max(8, e.clientY));
    ctxMenu.style.left = mx + 'px';
    ctxMenu.style.top = my + 'px';
    updateMousePassthrough();
  });

  window.addEventListener('mousedown', (e) => {
    if (menuOpen && !ctxMenu.contains(e.target)) closeMenu();
  });

  window.addEventListener('blur', () => {
    if (menuOpen) closeMenu();
    if (mode === 'drag' || mode === 'slingshot') {
      hitboxEl.classList.remove('dragging');
      dragTrail = [];
      if (mode === 'slingshot') {
        mode = 'idle';
        renderSlingshotLine();
      }
      settleOrDropToFloor();
      updateMousePassthrough();
    }
  });

  function pickNextPackId() {
    const keys = Object.keys(petPacks);
    if (petCfg.packId === 'hakimi' && petPacks.dsh) return 'dsh';
    if (petCfg.packId === 'dsh' && petPacks.hakimi) return 'hakimi';
    if (keys.length >= 2) {
      const idx = keys.indexOf(petCfg.packId);
      return keys[(idx + 1) % keys.length];
    }
    return petCfg.packId === 'hakimi' ? 'dsh' : 'hakimi';
  }

  ctxMenu.addEventListener('click', (e) => {
    const btn = e.target.closest('.ctx-item');
    if (!btn) return;
    Snd?.unlock();
    const act = btn.dataset.act;
    closeMenu();
    if (act === 'sleep') window.hakimiAPI.toggleSleep(petCfg.id);
    else if (act === 'wand') window.hakimiAPI.triggerToy('wand');
    else if (act === 'fish') window.hakimiAPI.triggerToy('fish');
    else if (act === 'ball') window.hakimiAPI.triggerToy('ball');
    else if (act === 'clear-toys') window.hakimiAPI.triggerToy('clear');
    else if (act === 'meme') showRandomMeme();
    else if (act === 'switch-pack') window.hakimiAPI.switchPetPack?.(petCfg.id, pickNextPackId());
    else if (act === 'summon-dsh') window.hakimiAPI.spawnPet('dsh');
    else if (act === 'summon-hakimi') window.hakimiAPI.spawnPet('hakimi');
    else if (act === 'add') window.hakimiAPI.spawnPet(petCfg.packId);
    else if (act === 'settings') window.hakimiAPI.openSettings();
  });

  // Keyboard shortcuts while hovered (Z=sleep, M=meme, F=fish, W=wand, B=ball)
  window.addEventListener('keydown', (e) => {
    if (e.key === 'Escape') {
      closeMenu();
      return;
    }
    if (!hovered) return;
    Snd?.unlock();
    const k = e.key.toLowerCase();
    if (k === 'z') window.hakimiAPI.toggleSleep(petCfg.id);
    else if (k === 'm') showRandomMeme();
    else if (k === 'f') window.hakimiAPI.triggerToy('fish');
    else if (k === 'w') window.hakimiAPI.triggerToy('wand');
    else if (k === 'b') window.hakimiAPI.triggerToy('ball');
  });

  // Pointer drag + double-click slingshot + click reactions
  hitboxEl.addEventListener('mousedown', (e) => {
    if (e.button !== 0) return;
    Snd?.unlock();
    closeMenu();
    const now = performance.now();
    pointerDownTime = now;
    pointerDownScreenX = e.screenX;
    pointerDownScreenY = e.screenY;

    // Wake up on single click if sleeping
    if (mode === 'sleep_loop' || mode === 'sleep_start') {
      window.hakimiAPI.toggleSleep(petCfg.id);
      return;
    }

    // Double-click-hold enters SLINGSHOT mode!
    if (now - lastClickTime < 340) {
      lastClickTime = 0;
      mode = 'slingshot';
      walkTargetX = null;
      isChasingToy = false;
      pounceState = 'none';
      vx = 0;
      vy = 0;
      slingOriginX = e.screenX;
      slingOriginY = e.screenY;
      slingCurX = e.screenX;
      slingCurY = e.screenY;
      hitboxEl.classList.add('dragging');
      showBubble('拉满弹弓，松手起飞！', 1800);
      renderSlingshotLine();
      updateMousePassthrough();
      return;
    }

    mode = 'drag';
    walkTargetX = null;
    isChasingToy = false;
    pounceState = 'none';
    vx = 0;
    vy = 0;
    dragOffsetX = e.screenX - stageX;
    dragOffsetY = e.screenY - stageY;
    dragTrail = [{ t: now, x: e.screenX, y: e.screenY }];
    hitboxEl.classList.add('dragging');
    playClip(getDragAnim(), { loop: true });
    updateMousePassthrough();
  });

  window.addEventListener('mousemove', (e) => {
    if (mode === 'slingshot') {
      slingCurX = e.screenX;
      slingCurY = e.screenY;
      renderSlingshotLine();
      return;
    }
    if (mode !== 'drag') return;
    const now = performance.now();
    dragTrail.push({ t: now, x: e.screenX, y: e.screenY });
    if (typeof Phys.trimTrail === 'function') {
      dragTrail = Phys.trimTrail(dragTrail, now);
    } else {
      const cutoff = now - (Phys.TRAIL_KEEP_MS ?? 200);
      while (dragTrail.length > 2 && dragTrail[0].t < cutoff) dragTrail.shift();
    }
    if (!config.physics.dragSpring) {
      stageX = e.screenX - dragOffsetX;
      stageY = e.screenY - dragOffsetY;
      syncWindowPosition();
    }
  });

  window.addEventListener('mouseup', (e) => {
    if (mode === 'slingshot') {
      hitboxEl.classList.remove('dragging');
      const dx = slingCurX - slingOriginX;
      const dy = slingCurY - slingOriginY;
      const dist = Math.hypot(dx, dy);
      mode = 'idle';
      renderSlingshotLine();
      if (dist > 14) {
        const power = Phys.slingshotPower(dist, dims.stageW);
        const angle = Phys.pullAngle(dx, dy);
        const vel = Phys.slingshotVelocity(angle, power, config.physics.throwPower);
        enterFlying(vel.vx, vel.vy, true);
        showBubble('咻——起飞啦！！', 1800);
        playClip(getDragAnim(), { loop: true });
      } else {
        settleOrDropToFloor();
      }
      updateMousePassthrough();
      return;
    }

    if (mode !== 'drag') return;
    hitboxEl.classList.remove('dragging');
    const now = performance.now();
    const moveDist = Math.hypot(e.screenX - pointerDownScreenX, e.screenY - pointerDownScreenY);

    if (moveDist < 8 && now - pointerDownTime < 260) {
      // Quick click -> zone-based interactive reaction (works for Hakimi & DSH)
      lastClickTime = now;
      mode = 'special';
      startSquash(0.72);
      Snd?.playPetHappy();
      const rect = hitboxEl.getBoundingClientRect();
      const relY = (e.clientY - rect.top) / Math.max(1, rect.height);
      const finishReaction = () => {
        if (mode === 'special') settleOrDropToFloor();
      };
      if (relY < 0.36) {
        spawnFx('♡', '#FF2D55');
        spawnFx('♡', '#FF6B8B');
        showBubble(pick(['摸摸头最舒服啦～', '呼噜呼噜 ♡', '最喜欢被摸头了！']), 2800);
        playClip(getBlushAnim(), { loop: false, onEnd: finishReaction });
      } else if (relY < 0.62) {
        showBubble(pick(['别戳脸啦，会鼓起来的！', '哼！不理你了～', '呀，好痒！']), 2800);
        playClip(getPoutAnim(), { loop: false, onEnd: finishReaction });
      } else {
        spawnFx('✦', '#007AFF');
        showBubble(pick(['好耶！一起玩嘛～', '元气满满 ♪', '给你跳一个！']), 2800);
        playClip(getHappyJumpAnim(), { loop: false, onEnd: finishReaction });
      }
      updateMousePassthrough();
      return;
    }

    // Drag release -> estimate throw velocity or natural gravity drop
    const rel = Phys.estimateReleaseVelocity(dragTrail, now, config.physics);
    if (rel) {
      enterFlying(rel.vx, rel.vy, true);
      showBubble(pick(['哇啊要飞起来啦！', '慢点慢点——！', '起飞咯！！']), 1800);
      playClip(getDragAnim(), { loop: true });
    } else {
      const b = getBounds();
      if (stageY < b.maxY - 8 && config.physics.gravity > 0) {
        enterFlying(0, 0, true);
      } else {
        mode = 'idle';
        scheduleNextIdleAction();
      }
    }
    updateMousePassthrough();
  });

  // Main commands from main process
  window.hakimiAPI.onCommand((cmd) => {
    if (!cmd) return;
    if (cmd.type === 'set-sleep') {
      setSleep(Boolean(cmd.sleeping));
    } else if (cmd.type === 'resize') {
      petCfg.size = cmd.size;
      dims = cmd.dims;
      layoutStage();
      syncWindowPosition();
    } else if (cmd.type === 'work-area') {
      workArea = cmd.workArea;
      const b = getBounds();
      stageX = Math.max(b.minX, Math.min(b.maxX, stageX));
      stageY = Math.max(b.minY, Math.min(b.maxY, stageY));
      syncWindowPosition();
    } else if (cmd.type === 'set-pack') {
      if (cmd.pack) pack = cmd.pack;
      if (cmd.petCfg) petCfg = cmd.petCfg;
      facing = pack?.defaultFacing || 'right';
      activeMoveClip = '';
      walkTargetX = null;
      pounceState = 'none';
      layoutStage();
      if (mode.startsWith('sleep') && pack?.animations?.sleep) {
        mode = 'sleep_loop';
        playClip(pack.animations.sleep.loop, { loop: true });
      } else {
        mode = 'idle';
        playClip(getIdleAnim(), {
          loop: false,
          onEnd: () => {
            if (mode === 'idle') scheduleNextIdleAction();
          },
        });
        const greeting =
          pack?.id === 'dsh'
            ? '大肥鱼报道！Ciallo～'
            : pack?.id === 'hakimi'
              ? '哈基米闪亮登场 ✨'
              : `${petCfg.name || pack?.name || '桌宠'} 切换完成 ✨`;
        showBubble(greeting, 3600, 'happy');
        Snd?.playPetHappy();
      }
    } else if (cmd.type === 'say') {
      if (mode.startsWith('sleep')) return;
      showBubble(cmd.text, cmd.durationMs || 4500, cmd.meme || null);
    } else if (cmd.type === 'show-meme') {
      if (mode.startsWith('sleep')) return;
      if (cmd.meme) showBubble(cmd.text || '', 4800, cmd.meme);
      else showRandomMeme();
    } else if (cmd.type === 'play-anim') {
      if (mode.startsWith('sleep')) return;
      mode = 'special';
      playClip(cmd.name, {
        loop: false,
        onEnd: () => {
          if (mode === 'special') settleOrDropToFloor();
        },
      });
    } else if (cmd.type === 'collision-impulse') {
      if (mode === 'drag' || mode === 'slingshot' || mode.startsWith('sleep')) return;
      stageX += cmd.dx || 0;
      stageY += cmd.dy || 0;
      const imp = cmd.impactSpeed || 800;
      const wasFlying = mode === 'flying';
      enterFlying(cmd.vx, cmd.vy, !wasFlying);
      maxFlightImpactSpeed = Math.max(maxFlightImpactSpeed, imp);
      startSquash(Phys.landingSquash(imp));
      Snd?.playCollide(imp);
      playClip(getDragAnim(), { loop: true });
      if (imp > 550) {
        showBubble(pick(['哎哟撞一起啦！', '碰碰车发射！', '好弹！！']), 2200);
      }
    }
  });

  window.hakimiAPI.onConfigUpdate(({ config: nextCfg, petPacks: nextPacks }) => {
    config = nextCfg;
    if (nextPacks) petPacks = nextPacks;
    const found = config.pets.find((p) => p.id === petCfg.id);
    if (found) petCfg = found;
    if (petPacks && petPacks[petCfg.packId]) {
      const changedPack = pack?.id !== petPacks[petCfg.packId].id;
      pack = petPacks[petCfg.packId];
      if (changedPack) layoutStage();
    }
    Snd?.setEnabled(config.soundEnabled !== false);
    applyTheme();
    updateContextMenuLabels();
    updateMousePassthrough();
  });

  // Antigravity detailed live work status
  window.hakimiAPI.onWorkStatus((st) => {
    if (!config.workStatusEnabled || mode.startsWith('sleep') || mode === 'drag' || mode === 'flying') return;
    if (!st) return;
    const phase = st.phase || 'idle';
    const animMap = pack?.animations?.work || {};
    if (st.text) {
      let meme = null;
      if (phase === 'success' && Math.random() < 0.35) meme = 'done';
      else if (phase === 'error') meme = 'error';
      showBubble(st.text, st.busy ? 7500 : 5000, meme);
    }
    if (workWatchdogTimer) {
      clearTimeout(workWatchdogTimer);
      workWatchdogTimer = null;
    }
    if (st.busy) {
      const targetAnim = animMap[phase] || animMap.thinking;
      if (targetAnim && currentAnimName !== targetAnim) {
        mode = 'work';
        playClip(targetAnim, { loop: true });
      }
      workWatchdogTimer = setTimeout(() => {
        workWatchdogTimer = null;
        if (mode === 'work') settleOrDropToFloor();
      }, 25000);
    } else if (phase === 'success' || phase === 'error') {
      const targetAnim = animMap[phase];
      if (targetAnim) {
        mode = 'special';
        playClip(targetAnim, {
          loop: false,
          onEnd: () => {
            if (mode === 'special') settleOrDropToFloor();
          },
        });
      }
    } else if (mode === 'work') {
      settleOrDropToFloor();
    }
  });

  // System speaker audio beat reaction (zero mic)
  window.hakimiAPI.onAudioPeak((peak) => {
    if (!config.musicReact) {
      audioPeakSmooth = 0;
      return;
    }
    audioPeakSmooth = audioPeakSmooth * 0.65 + peak * 0.35;
    const now = performance.now();
    if (audioPeakSmooth > 0.06) {
      if (!musicActiveSince) musicActiveSince = now;
      if (now - musicActiveSince > 1100 && mode === 'idle' && !hasAnyActiveToy() && pack?.animations?.music?.length) {
        mode = 'music';
        playClip(pick(pack.animations.music), { loop: true });
      }
      if (mode === 'music' && peak > 0.22 && now - lastNoteTime > 650) {
        lastNoteTime = now;
        spawnFx(pick(['♪', '♫', '♬']), pick(['#007AFF', '#AF52DE', '#FF2D55', '#FF9500']));
      }
    } else {
      musicActiveSince = 0;
      if (mode === 'music') {
        mode = 'idle';
        scheduleNextIdleAction();
      }
    }
  });

  // Toys 2.0 state sync from main process (screen coordinates)
  window.hakimiAPI.onToyState((ts) => {
    toyState = {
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
      ...(ts || {}),
    };
  });

  // Toys 2.0 authoritative multi-pet events (fish competition, held fish, wand/ball rally)
  window.hakimiAPI.onToyEvent?.((evt) => {
    if (!evt || !evt.type) return;
    const now = performance.now();

    // Track teammate position for smart 2-pet ball passing
    const actorId = evt.winnerPetId || evt.petId;
    if (actorId && actorId !== petCfg.id && Number.isFinite(evt.x) && Number.isFinite(evt.y)) {
      lastTeammatePos = { x: evt.x, y: evt.y, ts: now };
    }

    if (evt.type === 'fish-claimed') {
      if (evt.fishId != null) {
        claimedFishIds.add(evt.fishId);
        if (claimedFishIds.size > 300) {
          const oldest = claimedFishIds.values().next().value;
          claimedFishIds.delete(oldest);
        }
      }
      if (mode.startsWith('sleep') || mode === 'drag' || mode === 'slingshot') return;

      if (evt.winnerPetId === petCfg.id) {
        chasingFishId = null;
        isChasingToy = false;
        mode = 'special';
        Snd?.playCrunch();
        startSquash(0.75);
        spawnFx('♡', '#FF2D55');
        spawnFx('♡', '#FF9500');
        spawnFx('✦', '#FFCC00');
        showBubble(pick(['啊呜！小鱼干真香 ♡', '抢到啦！咔嚓咔嚓～', '一口吞掉超满足 ♡']), 3200, 'fish');
        playClip(getEatFishAnim(), {
          loop: false,
          onEnd: () => {
            if (mode === 'special') settleOrDropToFloor();
          },
        });
      } else if (chasingFishId != null && chasingFishId === evt.fishId) {
        chasingFishId = null;
        isChasingToy = false;
        mode = 'special';
        startSquash(0.82);
        const loserLines = [
          '呜哇被抢走啦！',
          '分我一口嘛！',
          evt.winnerName ? `${evt.winnerName}吃太快啦哼！` : '慢了一步呜呜！',
        ];
        showBubble(pick(loserLines), 2800);
        playClip(getPoutAnim(), {
          loop: false,
          onEnd: () => {
            if (mode === 'special') settleOrDropToFloor();
          },
        });
      }
    } else if (evt.type === 'held-fish-eaten') {
      if (mode.startsWith('sleep') || mode === 'drag' || mode === 'slingshot') return;
      if (evt.winnerPetId === petCfg.id) {
        wasChasingHeldFish = false;
        isChasingToy = false;
        mode = 'special';
        Snd?.playCrunch();
        startSquash(0.75);
        spawnFx('♡', '#FF2D55');
        spawnFx('♡', '#FF6B8B');
        spawnFx('✦', '#FFCC00');
        showBubble(pick(['啊呜！直接叼走小鱼干 ♡', '咔嚓咔嚓，谢谢投喂～', '再来一条嘛 ♡']), 3000, 'fish');
        playClip(getEatFishAnim(), {
          loop: false,
          onEnd: () => {
            if (mode === 'special') settleOrDropToFloor();
          },
        });
      } else if (wasChasingHeldFish) {
        wasChasingHeldFish = false;
        showBubble(pick(['呜哇被抢先叼走啦！', '下一条是我的！']), 2200);
      }
    }
  });

  // Helper: 2D full-screen smooth move toward (tx, ty)
  function moveToward2D(tx, ty, speedPxPerSec, dt, b) {
    const { cx, cy } = getPetCenter();
    const dx = tx - cx;
    const dy = ty - cy;
    const dist = Math.hypot(dx, dy);
    if (dist < 1e-3) return { dx, dy, dist, moved: false };
    if (Math.abs(dx) > 8) facing = dx >= 0 ? 'right' : 'left';
    const step = Math.min(dist, speedPxPerSec * dt);
    const nx = cx + (dx / dist) * step;
    const ny = cy + (dy / dist) * step;
    const prevX = stageX;
    const prevY = stageY;
    setCenterPosition(nx, ny, b);
    return { dx, dy, dist, moved: Math.abs(stageX - prevX) > 0.05 || Math.abs(stageY - prevY) > 0.05 };
  }

  // 60fps Physics + Motion + Full-Screen Toy Chase + Squash & Tilt Loop
  let lastFrameTs = performance.now();
  function tick(now) {
    const dt = Math.min(Math.max((now - lastFrameTs) / 1000, 0.001), 0.05);
    lastFrameTs = now;

    let posChanged = false;
    const b = getBounds();
    const anyToyActive = hasAnyActiveToy();

    // If wand just closed (or all toys just cleared) while pet is airborne -> graceful gravity fall back to desktop!
    const wandJustClosed = wasWandActive && !toyState.wandActive;
    const toysJustCleared = wasAnyToyActive && !anyToyActive;
    wasWandActive = Boolean(toyState.wandActive);
    wasAnyToyActive = anyToyActive;

    if (
      (wandJustClosed || toysJustCleared) &&
      stageY < b.maxY - 12 &&
      mode !== 'drag' &&
      mode !== 'slingshot' &&
      mode !== 'flying' &&
      !mode.startsWith('sleep') &&
      config.physics.gravity > 0
    ) {
      enterFlying(toyRecoilVx * 0.4, 0, true);
      playClip(getDragAnim(), { loop: true });
    }

    if (mode === 'drag' && config.physics.dragSpring && dragTrail.length) {
      const targetX = dragTrail[dragTrail.length - 1].x - dragOffsetX;
      const targetY = dragTrail[dragTrail.length - 1].y - dragOffsetY;
      const rx = Phys.springAdvance(stageX, vx, targetX, dt, config.physics.throwPower);
      const ry = Phys.springAdvance(stageY, vy, targetY, dt, config.physics.throwPower);
      stageX = rx.x;
      vx = rx.v;
      stageY = ry.x;
      vy = ry.v;
      posChanged = true;
    } else if (mode === 'flying') {
      const res = Phys.throwFrame({ x: stageX, y: stageY, vx, vy }, dt, b, config.physics);
      stageX = res.x;
      stageY = res.y;
      vx = res.vx;
      vy = res.vy;
      posChanged = true;

      if (config.physics.flightTilt) {
        const spd = Math.hypot(vx, vy);
        if (spd > 150) {
          tiltDeg = Phys.flightTiltDeg(vx, vy);
        } else {
          tiltDeg = Phys.easeTiltDeg(tiltDeg, 0, dt);
        }
      }

      // CRITICAL: On wall/ceiling/floor impact, NEVER change mode or interrupt flight!
      if (res.bounced && res.hit) {
        startSquash(Phys.landingSquash(res.hit.speed));
        Snd?.playBounce(res.hit.speed);
        maxFlightImpactSpeed = Math.max(maxFlightImpactSpeed, res.hit.speed);
      }

      // Only leave flying when physics has completely come to rest
      if (res.atRest) {
        vx = 0;
        vy = 0;
        const peakImpact = maxFlightImpactSpeed;
        maxFlightImpactSpeed = 0;
        if (
          config.physics.impactAnimEnabled &&
          peakImpact > IMPACT_ANIM_MIN_SPEED &&
          (pack?.animations?.impacts?.length || 0) > 0
        ) {
          triggerPostLandingImpact();
        } else {
          mode = 'idle';
          scheduleNextIdleAction();
        }
      }
    } else if (
      !mode.startsWith('sleep') &&
      mode !== 'drag' &&
      mode !== 'slingshot' &&
      mode !== 'special' &&
      mode !== 'impact' &&
      anyToyActive
    ) {
      // Toy AI interrupts idle / walk / music / work
      if (mode === 'walk' || mode === 'music' || mode === 'work') {
        walkTargetX = null;
        mode = 'idle';
      }
      isChasingToy = true;
      const { cx, cy } = getPetCenter();

      // Apply short playful recoil after swatting wand/ball
      if (now < toyRecoilUntil) {
        stageX = Math.max(b.minX, Math.min(b.maxX, stageX + toyRecoilVx * dt));
        stageY = Math.max(b.minY, Math.min(b.maxY, stageY + toyRecoilVy * dt));
        toyRecoilVx *= Math.max(0, 1 - 4.5 * dt);
        toyRecoilVy *= Math.max(0, 1 - 4.5 * dt);
        posChanged = true;
      } else {
        // Priority 1: Small Dried Fish (thrown fishes OR hand-held fish)
        const availFishes = (toyState.fishes || []).filter((f) => !claimedFishIds.has(f.id));
        let closestFish = null;
        let closestFishDist = Infinity;
        for (const f of availFishes) {
          const d = Math.hypot(f.x - cx, f.y - cy);
          if (d < closestFishDist) {
            closestFishDist = d;
            closestFish = f;
          }
        }
        const heldDist = toyState.fishHoldActive
          ? Math.hypot((toyState.heldFishX ?? 0) - cx, (toyState.heldFishY ?? 0) - cy)
          : Infinity;

        if (closestFish || toyState.fishHoldActive) {
          pounceState = 'none';
          // Choose closer fish (held fish wins if significantly closer, e.g. held right in front of nose)
          const chaseHeld = toyState.fishHoldActive && (!closestFish || heldDist < closestFishDist * 0.72);
          if (chaseHeld) {
            wasChasingHeldFish = true;
            chasingFishId = null;
            const tx = toyState.heldFishX ?? cx;
            const ty = toyState.heldFishY ?? cy;
            if (heldDist < 64) {
              if (now - lastHeldFishEatReq > 900) {
                lastHeldFishEatReq = now;
                window.hakimiAPI.sendToyEvent?.({
                  type: 'eat-held-fish',
                  petId: petCfg.id,
                  petName: petCfg.name,
                  x: cx,
                  y: cy,
                });
              }
            } else {
              ensureRunningClip(true);
              const res = moveToward2D(tx, ty, 355, dt, b);
              if (res.moved) posChanged = true;
            }
          } else if (closestFish) {
            wasChasingHeldFish = false;
            chasingFishId = closestFish.id;
            if (closestFishDist < 62) {
              const lastReq = fishEatReqCooldown.get(closestFish.id) || 0;
              if (now - lastReq > 350) {
                fishEatReqCooldown.set(closestFish.id, now);
                if (fishEatReqCooldown.size > 64) {
                  for (const [k, t] of fishEatReqCooldown.entries()) {
                    if (now - t > 10000) fishEatReqCooldown.delete(k);
                  }
                }
                window.hakimiAPI.sendToyEvent?.({
                  type: 'eat-fish',
                  fishId: closestFish.id,
                  petId: petCfg.id,
                  petName: petCfg.name,
                  x: closestFish.x,
                  y: closestFish.y,
                });
              }
            } else {
              ensureRunningClip(true);
              const leapBoost = closestFish.y < cy - 60 ? 440 : 385;
              const res = moveToward2D(closestFish.x, closestFish.y, leapBoost, dt, b);
              if (res.moved) posChanged = true;
            }
          }
        } else if (toyState.wandActive) {
          // Priority 2: Cat Wand 2.0 (Full-screen 2D chase + crouch & pounce when raised high + bat star pendant)
          wasChasingHeldFish = false;
          chasingFishId = null;
          const tx = toyState.wandTipX ?? toyState.wandX ?? cx;
          const ty = toyState.wandTipY ?? toyState.wandY ?? cy;
          const dx = tx - cx;
          const dy = ty - cy;
          const dist = Math.hypot(dx, dy);
          if (Math.abs(dx) > 10) facing = dx >= 0 ? 'right' : 'left';

          if (dist < 68 && now - lastWandBatTs > 450) {
            lastWandBatTs = now;
            pounceState = 'none';
            const dirX = dx >= 0 ? 1 : -1;
            const batVx = dirX * (580 + Math.random() * 280);
            const batVy = -(420 + Math.random() * 260);
            window.hakimiAPI.sendToyEvent?.({
              type: 'bat-wand',
              petId: petCfg.id,
              vx: batVx,
              vy: batVy,
              x: cx,
              y: cy,
            });
            Snd?.playWandBell();
            startSquash(0.74);
            spawnFx('✦', '#007AFF');
            spawnFx('♡', '#FF2D55');
            spawnFx('★', '#FFCC00');
            playClip(getHappyJumpAnim(), {
              loop: false,
              onEnd: () => {
                if (mode === 'idle' && !hasAnyActiveToy()) scheduleNextIdleAction();
              },
            });
            // Playful gentle recoil away from wand so she loops into another pounce
            toyRecoilVx = -dirX * 150;
            toyRecoilVy = 85;
            toyRecoilUntil = now + 240;
          } else if (pounceState === 'crouch') {
            // Brief crouch-charge before leaping upward!
            if (now >= pounceUntil) {
              pounceState = 'leap';
              pounceUntil = now + 440;
              pounceTargetX = tx;
              pounceTargetY = ty;
              ensureRunningClip(true);
            }
          } else if (pounceState === 'leap') {
            // High-speed upward pounce toward raised wand!
            const res = moveToward2D(pounceTargetX, pounceTargetY, 680, dt, b);
            if (res.moved) posChanged = true;
            if (now >= pounceUntil || res.dist < 56) {
              pounceState = 'none';
            }
          } else if (dy < -95 && Math.abs(dx) < 260 && now - lastPounceTs > 950) {
            // Wand lifted high above pet -> crouch & charge!
            lastPounceTs = now;
            pounceState = 'crouch';
            pounceUntil = now + 165;
            startSquash(0.7);
          } else if (dist > 44) {
            // Agile full-screen X/Y chase
            ensureRunningClip(true);
            const chaseSpeed = Math.min(360, Math.max(190, dist * 1.45));
            const res = moveToward2D(tx, ty, chaseSpeed, dt, b);
            if (res.moved) posChanged = true;
          }
        } else if (toyState.balls && toyState.balls.length > 0) {
          // Priority 3: Bouncing Toy Ball (Full-screen chase + head/paw volley + 2-pet rally!)
          wasChasingHeldFish = false;
          chasingFishId = null;
          pounceState = 'none';
          let closestBall = null;
          let closestBallDist = Infinity;
          for (const ball of toyState.balls) {
            const d = Math.hypot(ball.x - cx, ball.y - cy);
            if (d < closestBallDist) {
              closestBallDist = d;
              closestBall = ball;
            }
          }
          if (closestBall) {
            const lastBat = ballBatCooldown.get(closestBall.id) || 0;
            if (closestBallDist < 66 && now - lastBat > 420) {
              ballBatCooldown.set(closestBall.id, now);
              if (ballBatCooldown.size > 64) {
                for (const [k, t] of ballBatCooldown.entries()) {
                  if (now - t > 10000) ballBatCooldown.delete(k);
                }
              }
              // Aim toward teammate pet if known and far enough, else across desktop
              let dirX;
              if (
                lastTeammatePos &&
                now - lastTeammatePos.ts < 15000 &&
                Math.hypot(lastTeammatePos.x - closestBall.x, lastTeammatePos.y - closestBall.y) > 160
              ) {
                dirX = lastTeammatePos.x >= closestBall.x ? 1 : -1;
              } else {
                const screenMidX = workArea.x + workArea.width * 0.5;
                dirX = cx < screenMidX ? 1 : -1;
              }
              facing = dirX > 0 ? 'right' : 'left';
              const batVx = dirX * (560 + Math.random() * 320);
              const batVy = -(650 + Math.random() * 280);
              window.hakimiAPI.sendToyEvent?.({
                type: 'bat-ball',
                ballId: closestBall.id,
                petId: petCfg.id,
                vx: batVx,
                vy: batVy,
                x: closestBall.x,
                y: closestBall.y,
              });
              Snd?.playBallPop();
              startSquash(0.73);
              spawnFx('✦', '#007AFF');
              spawnFx('○', '#5856D6');
              playClip(getHappyJumpAnim(), {
                loop: false,
                onEnd: () => {
                  if (mode === 'idle' && !hasAnyActiveToy()) scheduleNextIdleAction();
                },
              });
              toyRecoilVx = -dirX * 110;
              toyRecoilVy = 55;
              toyRecoilUntil = now + 200;
            } else {
              ensureRunningClip(true);
              const res = moveToward2D(closestBall.x, closestBall.y, 370, dt, b);
              if (res.moved) posChanged = true;
            }
          }
        }
      }
    } else if (mode === 'walk' && walkTargetX !== null) {
      isChasingToy = false;
      const dx = walkTargetX - stageX;
      const step = Math.sign(dx) * Math.min(Math.abs(dx), 115 * dt);
      stageX += step;
      posChanged = true;
      if (Math.abs(dx) < 3) walkTargetX = null;
    } else {
      isChasingToy = false;
      wasChasingHeldFish = false;
      chasingFishId = null;
      pounceState = 'none';
      // If somehow left in idle while looping a move clip after toys stopped, return smoothly to idle clip
      if (mode === 'idle' && currentAnimLoop && (pack?.animations?.moves || []).includes(currentAnimName)) {
        scheduleNextIdleAction();
      }
    }

    // Recover flight tilt smoothly when not flying
    if (mode !== 'flying' && Math.abs(tiltDeg) > 0.05) {
      tiltDeg =
        typeof Phys.easeTiltDeg === 'function'
          ? Phys.easeTiltDeg(tiltDeg, 0, dt)
          : tiltDeg * Math.max(0, 1 - 18 * dt);
    }

    // Squash & stretch curve + subtle music beat bounce
    let scaleY = 1;
    if (squashStart > 0) {
      const u = (now - squashStart) / SQ_DURATION_MS;
      if (u >= 1) {
        squashStart = 0;
        scaleY = 1;
      } else {
        scaleY = typeof Phys.squashScale === 'function' ? Phys.squashScale(u, squashDepth) : 1;
      }
    } else if (mode === 'music' && audioPeakSmooth > 0.08) {
      scaleY = 1 - Math.min(0.06, audioPeakSmooth * 0.14);
    }
    applyVideoTransform(scaleY);

    if (posChanged) syncWindowPosition();

    // Report state to main collision broker (~60Hz while flying, ~11Hz while idle)
    if (now - lastReportTs > (mode === 'flying' ? 16 : 90)) {
      lastReportTs = now;
      window.hakimiAPI.reportState({
        id: petCfg.id,
        x: stageX,
        y: stageY,
        vx,
        vy,
        size: dims.stageW,
        sleeping: mode.startsWith('sleep'),
        flying: mode === 'flying',
      });
    }

    requestAnimationFrame(tick);
  }

  // Boot!
  applyTheme();
  layoutStage();
  syncWindowPosition();
  if (petCfg.sleeping && pack?.animations?.sleep) {
    mode = 'sleep_loop';
    playClip(pack.animations.sleep.loop, { loop: true });
  } else {
    playClip(getIdleAnim(), {
      loop: false,
      onEnd: () => {
        if (mode === 'idle') scheduleNextIdleAction();
      },
    });
    const bootLine =
      pack?.id === 'dsh'
        ? '大肥鱼上线啦！Ciallo～'
        : `${petCfg.name || pack?.name || '哈基米'} Pro v4.1 上线啦 ✨`;
    showBubble(bootLine, 3600, 'happy');
  }
  updateMousePassthrough();
  requestAnimationFrame(tick);
})();
