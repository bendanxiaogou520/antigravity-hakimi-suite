/* HakimiPet Pro v4.0 — Renderer (Double-Buffered VP9-Alpha + dsh-pet MIT Physics + Toys + Music + Sleep) */
(async function () {
  'use strict';

  // Inline browser-safe copy of MIT physics constants & helpers (matches src/physics.js)
  const SPRING_K = 200, SPRING_C = 30, TRAIL_KEEP_MS = 200, RELEASE_WINDOW_MS = 150;
  const RELEASE_STALE_MS = 150, MIN_SPAN_MS = 20, SEG_MIN_DT_MS = 8, DEAD_ZONE_SPEED = 420;
  const MAX_THROW_SPEED = 3600, PEAK_WEIGHT = 0.5, ACCEL_REF = 8000, ACCEL_GAIN_MAX = 0.6;
  const REST_NORMAL = 40, REST_TANGENT = 15, REST_NORMAL_EPS = 1, MAX_STEP_DT = 0.05;
  const SQ_SQUASH = 0.55, SQ_DURATION_MS = 220, SQ_SOFT_SPEED = 300, SQ_HARD_SPEED = 1500, SQ_MAX_SQUASH = 0.55;
  const TILT_RECOVER_HZ = 18, THROW_SPEED_ANCHOR = 1200, SLINGSHOT_REF_RATIO = 0.6;
  const SUBSTEP_PX = 8, SUBSTEP_MAX = 64;
  const HIT_BOX = { x0: 210, y0: 55, x1: 430, y1: 315 };
  const NORMALS = { left: { nx: 1, ny: 0 }, right: { nx: -1, ny: 0 }, ceiling: { nx: 0, ny: 1 }, floor: { nx: 0, ny: -1 } };

  const softClamp = (s) => (s <= 0 ? 0 : MAX_THROW_SPEED * (1 - Math.exp(-s / MAX_THROW_SPEED)));
  const springAdvance = (x, v, target, dt, power = 1) => {
    const safeDt = Math.min(Math.max(dt, 0), MAX_STEP_DT);
    const steps = Math.max(1, Math.ceil(safeDt / 0.005));
    const subDt = safeDt / steps;
    let cx = x, cv = v;
    for (let i = 0; i < steps; i++) {
      const acc = ((target - cx) * SPRING_K - cv * SPRING_C) * power;
      cv = Math.max(-8000, Math.min(8000, cv + acc * subDt));
      cx += cv * subDt;
    }
    return { x: cx, v: cv };
  };
  const landingSquash = (spd) => {
    const t = Math.min(Math.max((Math.abs(spd) - SQ_SOFT_SPEED) / (SQ_HARD_SPEED - SQ_SOFT_SPEED), 0), 1);
    return Math.min(0.8, 1 - t * (1 - SQ_MAX_SQUASH));
  };
  const squashScale = (u, sq = SQ_SQUASH) => {
    if (u < 0.45) { const p = u / 0.45; return 1 - (1 - sq) * p * p; }
    const p = (u - 0.45) / 0.55, c1 = 1.70158, c3 = c1 + 1;
    const f = 1 + c3 * Math.pow(p - 1, 3) + c1 * Math.pow(p - 1, 2);
    return Math.min(1.12, sq + (1 - sq) * Math.max(f, 0));
  };
  const resolveContact = (spd, edge, phys, dt) => {
    const { nx, ny } = NORMALS[edge], tx = -ny, ty = nx;
    const vn = spd.vx * nx + spd.vy * ny, vt = spd.vx * tx + spd.vy * ty;
    const ns = Math.abs(vn) < REST_NORMAL ? 0 : Math.abs(vn) * phys.restitution;
    const ts = vt * Math.max(0, 1 - phys.groundFriction * dt);
    return { vx: ns * nx + ts * tx, vy: ns * ny + ts * ty };
  };
  const isResting = (edges, spd) => edges.length > 0 && edges.every((e) => {
    const { nx, ny } = NORMALS[e];
    return Math.abs(spd.vx * nx + spd.vy * ny) < REST_NORMAL_EPS && Math.abs(spd.vx * -ny + spd.vy * nx) < REST_TANGENT;
  });
  const throwStep = (s, dtRaw, b, phys) => {
    const dt = Math.min(Math.max(dtRaw, 0), MAX_STEP_DT);
    let { x, y, vx, vy } = s;
    vy += phys.gravity * dt;
    x += vx * dt;
    y += vy * dt;
    let bounced = false, hit = null;
    const contacts = [];
    const rec = (edge, speed) => { contacts.push(edge); if (!hit || speed > hit.speed) hit = { edge, speed }; };
    if (x < b.minX) { rec('left', Math.abs(vx)); x = b.minX; ({ vx, vy } = resolveContact({ vx, vy }, 'left', phys, dt)); bounced = true; }
    else if (x > b.maxX) { rec('right', Math.abs(vx)); x = b.maxX; ({ vx, vy } = resolveContact({ vx, vy }, 'right', phys, dt)); bounced = true; }
    if (y < b.minY) {
      if (phys.ceilingBounce) { rec('ceiling', Math.abs(vy)); y = b.minY; ({ vx, vy } = resolveContact({ vx, vy }, 'ceiling', phys, dt)); bounced = true; }
    } else if (y >= b.maxY) { rec('floor', Math.abs(vy)); y = b.maxY; ({ vx, vy } = resolveContact({ vx, vy }, 'floor', phys, dt)); bounced = true; }
    return { x, y, vx, vy, bounced, atRest: isResting(contacts, { vx, vy }), hit, contacts };
  };
  const throwFrame = (s, dtRaw, b, phys) => {
    const cdt = Math.min(Math.max(dtRaw, 0), MAX_STEP_DT);
    const travel = Math.hypot(s.vx, s.vy) * cdt;
    const sub = travel > SUBSTEP_PX ? Math.min(SUBSTEP_MAX, Math.ceil(travel / SUBSTEP_PX)) : 1;
    if (sub === 1) return throwStep(s, dtRaw, b, phys);
    const sdt = cdt / sub;
    let res = throwStep(s, sdt, b, phys), bounced = res.bounced, hit = res.hit;
    const contacts = [...res.contacts];
    for (let i = 1; i < sub && !res.atRest; i++) {
      res = throwStep(res, sdt, b, phys);
      if (res.bounced) bounced = true;
      if (res.hit && (!hit || res.hit.speed > hit.speed)) hit = res.hit;
      for (const e of res.contacts) if (!contacts.includes(e)) contacts.push(e);
    }
    return { ...res, bounced, hit, contacts };
  };
  const estimateRelease = (trail, now, phys) => {
    if (!trail.length) return null;
    if (now - trail[trail.length - 1].t > RELEASE_STALE_MS) return null;
    const win = trail.filter((s) => now - s.t <= RELEASE_WINDOW_MS);
    if (win.length < 2) return null;
    const span = win[win.length - 1].t - win[0].t;
    if (span < MIN_SPAN_MS) return null;
    const bvx = ((win[win.length - 1].x - win[0].x) / span) * 1000;
    const bvy = ((win[win.length - 1].y - win[0].y) / span) * 1000;
    const bspd = Math.hypot(bvx, bvy);
    if (bspd < 1e-6) return null;
    const segs = [];
    let px = win[0].x, py = win[0].y, pt = win[0].t;
    for (let i = 1; i < win.length; i++) {
      const dt = win[i].t - pt;
      if (dt >= SEG_MIN_DT_MS) { segs.push({ spd: (Math.hypot(win[i].x - px, win[i].y - py) / dt) * 1000, t: win[i].t }); px = win[i].x; py = win[i].y; pt = win[i].t; }
    }
    const peak = segs.length ? Math.max(...segs.map((v) => v.spd)) : bspd;
    let accel = 0;
    if (segs.length >= 2) accel = (segs[segs.length - 1].spd - segs[0].spd) / Math.max((segs[segs.length - 1].t - segs[0].t) / 1000, MIN_SPAN_MS / 1000);
    const rawSpd = ((1 - PEAK_WEIGHT) * bspd + PEAK_WEIGHT * peak) * (1 + Math.min(Math.max(accel, 0) / ACCEL_REF, 1) * ACCEL_GAIN_MAX);
    const spd = softClamp(rawSpd) * phys.throwPower;
    if (spd < DEAD_ZONE_SPEED) return null;
    return { vx: (bvx / bspd) * spd, vy: (bvy / bspd) * spd };
  };
  const flightTiltDeg = (vx, vy) => {
    if (vx === 0 && vy === 0) return 0;
    let d = (Math.atan2(vy, vx) * 180) / Math.PI + 90;
    while (d > 180) d -= 360;
    while (d <= -180) d += 360;
    return d;
  };
  const easeTilt = (cur, target, dt) => {
    const next = cur + (target - cur) * (1 - Math.exp(-TILT_RECOVER_HZ * Math.max(0, dt)));
    return Math.abs(next - target) < 0.05 ? target : next;
  };

  // DOM refs
  const rootEl = document.getElementById('root');
  const stageEl = document.getElementById('stage');
  const hitboxEl = document.getElementById('hitbox');
  const bubbleEl = document.getElementById('bubble');
  const bubbleMemeEl = document.getElementById('bubble-meme');
  const bubbleTextEl = document.getElementById('bubble-text');
  const slingSvg = document.getElementById('sling-svg');
  const fxLayer = document.getElementById('fx-layer');
  const ctxMenu = document.getElementById('ctx-menu');
  const ctxSleepLabel = document.getElementById('ctx-sleep-label');
  const vidA = document.getElementById('vid-a');
  const vidB = document.getElementById('vid-b');

  const init = await window.hakimiAPI.getInitData();
  let config = init.config;
  let petCfg = init.petCfg;
  let pack = init.pack;
  let workArea = init.workArea;
  let dims = init.dims;
  const C = init.constants;

  // Stage coordinates (screen space of stage top-left)
  let stageX = window.screenX + dims.padSide;
  let stageY = window.screenY + dims.padTop;
  let vx = 0, vy = 0;
  let facing = 'left'; // 'left' | 'right' (walk_right is naturally facing right, idle front)
  let tiltDeg = 0;
  let squashStart = 0, squashDepth = SQ_SQUASH;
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
  let walkTargetX = null;
  let dragOffsetX = 0, dragOffsetY = 0;
  let dragTrail = [];
  let pointerDownTime = 0, pointerDownScreenX = 0, pointerDownScreenY = 0;
  let lastClickTime = 0;
  let slingOriginX = 0, slingOriginY = 0, slingCurX = 0, slingCurY = 0;
  let audioPeakSmooth = 0, musicActiveSince = 0, lastNoteTime = 0;
  let toyState = { wandActive: false, wandX: 0, wandY: 0, fishes: [] };
  let eatenFishIds = new Set();
  let lastImpactAnimTime = 0;
  let lastReportTs = 0;

  const pick = (arr) => arr[Math.floor(Math.random() * arr.length)];
  const fileUrl = (dir, name, ext) => 'file:///' + (dir.replace(/\\/g, '/')) + '/' + encodeURIComponent(name + ext);

  function applyTheme() {
    document.documentElement.setAttribute('data-theme', config.theme === 'dark' ? 'dark' : 'light');
  }

  function layoutStage() {
    stageEl.style.left = dims.padSide + 'px';
    stageEl.style.top = dims.padTop + 'px';
    stageEl.style.width = dims.stageW + 'px';
    stageEl.style.height = dims.stageH + 'px';

    const hbX = (HIT_BOX.x0 / 640) * dims.stageW;
    const hbY = (HIT_BOX.y0 / 360) * dims.stageH;
    const hbW = ((HIT_BOX.x1 - HIT_BOX.x0) / 640) * dims.stageW;
    const hbH = ((HIT_BOX.y1 - HIT_BOX.y0) / 360) * dims.stageH;
    hitboxEl.style.left = hbX + 'px';
    hitboxEl.style.top = hbY + 'px';
    hitboxEl.style.width = hbW + 'px';
    hitboxEl.style.height = hbH + 'px';

    bubbleEl.style.bottom = (Math.round(dims.stageH * 0.84) + 28) + 'px';
    ctxSleepLabel.textContent = (mode.startsWith('sleep') ? '叫醒她 (Z)' : '哄她睡觉 (Z)');
  }

  function applyVideoTransform(scaleY) {
    const parts = [];
    if (Math.abs(tiltDeg) > 0.1) parts.push(`rotate(${tiltDeg.toFixed(1)}deg)`);
    // walk_right naturally runs right; mirror when moving left
    if (facing === 'left' && currentAnimName === 'walk_right') parts.push('scaleX(-1)');
    else if (facing === 'right' && currentAnimName !== 'walk_right' && mode === 'idle') {
      // keep front-facing clean
    }
    if (scaleY !== undefined && Math.abs(scaleY - 1) > 0.002) {
      parts.push(`translateY(${((1 - scaleY) * 50).toFixed(2)}%)`);
      parts.push(`scaleY(${scaleY.toFixed(3)})`);
    }
    const tf = parts.join(' ');
    vidA.style.transform = tf;
    vidB.style.transform = tf;
  }

  function playClip(animName, { loop = false, onEnd = null } = {}) {
    if (!animName) return;
    currentAnimName = animName;
    currentAnimLoop = loop;
    const url = fileUrl(pack.webmDir, animName, '.webm');
    standbyVid.onended = null;
    standbyVid.loop = loop;
    standbyVid.src = url;
    standbyVid.currentTime = 0;

    const swapIn = () => {
      standbyVid.classList.add('active');
      activeVid.classList.remove('active');
      try { activeVid.pause(); } catch (_) {}
      const prev = activeVid;
      activeVid = standbyVid;
      standbyVid = prev;
      if (!loop && onEnd) {
        activeVid.onended = () => {
          activeVid.onended = null;
          onEnd();
        };
      }
    };

    const p = standbyVid.play();
    if (p && p.then) {
      p.then(swapIn).catch(() => swapIn());
    } else {
      swapIn();
    }
  }

  function showBubble(text, durationMs = 4200, memeKey = null) {
    if (bubbleTimer) { clearTimeout(bubbleTimer); bubbleTimer = null; }
    if (memeKey && config.memeBubblesEnabled) {
      bubbleMemeEl.src = fileUrl(pack.memesDir, memeKey, '.png');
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
    el.style.left = (dims.padSide + dims.stageW * (0.38 + Math.random() * 0.24)) + 'px';
    el.style.top = (dims.padTop + dims.stageH * 0.22) + 'px';
    el.style.fontSize = (15 + Math.random() * 6) + 'px';
    el.style.color = color;
    el.style.setProperty('--dx', `${Math.round((Math.random() - 0.5) * 42)}px`);
    fxLayer.appendChild(el);
    setTimeout(() => el.remove(), 1400);
  }

  function showRandomMeme() {
    if (mode.startsWith('sleep')) {
      showBubble(pick(C.SLEEP_REFUSE_LINES), 2600);
      return;
    }
    const keys = Object.keys(C.DEFAULT_MEME_CAPTIONS);
    const key = pick(keys);
    const line = pick(C.DEFAULT_MEME_CAPTIONS[key]);
    showBubble(line, 4800, key);
    startSquash(0.76);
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
      vx = 0; vy = 0;
    }
    window.hakimiAPI.moveWindow(stageX - dims.padSide, stageY - dims.padTop);
  }

  function scheduleNextIdleAction() {
    if (mode !== 'idle') return;
    const anims = pack.animations;
    const r = Math.random();
    if (!petCfg.fixedEnabled && r < 0.22 && anims.moves.length) {
      // Autonomous walk across the desktop
      const b = getBounds();
      const dist = 100 + Math.random() * 240;
      const dir = Math.random() < 0.5 ? -1 : 1;
      let target = stageX + dir * dist;
      if (target < b.minX + 20) target = stageX + dist;
      if (target > b.maxX - 20) target = stageX - dist;
      walkTargetX = Math.max(b.minX + 10, Math.min(b.maxX - 10, target));
      facing = walkTargetX >= stageX ? 'right' : 'left';
      mode = 'walk';
      playClip(pick(anims.moves), {
        loop: false,
        onEnd: () => {
          walkTargetX = null;
          if (mode === 'walk') { mode = 'idle'; scheduleNextIdleAction(); }
        },
      });
      return;
    }
    if (r < 0.44 && anims.specialIdle.length) {
      const clip = pick(anims.specialIdle);
      playClip(clip, { loop: false, onEnd: () => { if (mode === 'idle') scheduleNextIdleAction(); } });
      if (clip === 'idle_eat_fish' && config.careBubblesEnabled && Math.random() < 0.5) {
        showBubble('偷偷啃一口小鱼干 ♪', 3000);
      }
      return;
    }
    playClip(pick(anims.idle), { loop: false, onEnd: () => { if (mode === 'idle') scheduleNextIdleAction(); } });
  }

  function setSleep(shouldSleep) {
    const sl = pack.animations.sleep;
    if (!sl) return;
    if (dreamTimer) { clearInterval(dreamTimer); dreamTimer = null; }
    if (shouldSleep) {
      mode = 'sleep_start';
      walkTargetX = null;
      vx = 0; vy = 0;
      ctxSleepLabel.textContent = '叫醒她 (Z)';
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
      ctxSleepLabel.textContent = '哄她睡觉 (Z)';
      showBubble(pick(C.SLEEP_END_LINES), 3500);
      playClip(sl.end, {
        loop: false,
        onEnd: () => {
          mode = 'idle';
          scheduleNextIdleAction();
        },
      });
    }
  }

  function triggerImpactAnim() {
    const now = performance.now();
    if (!config.physics.impactAnimEnabled || mode.startsWith('sleep')) return;
    if (now - lastImpactAnimTime < 2800) return;
    if (!pack.animations.impacts.length) return;
    lastImpactAnimTime = now;
    mode = 'impact';
    showBubble(pick(['哎哟晕乎乎的…', '撞到脑袋啦！', '天旋地转喵…']), 2800);
    playClip(pick(pack.animations.impacts), {
      loop: false,
      onEnd: () => {
        if (mode === 'impact') { mode = 'idle'; scheduleNextIdleAction(); }
      },
    });
  }

  function renderSlingshotLine() {
    if (mode !== 'slingshot') { slingSvg.innerHTML = ''; return; }
    const cx = dims.padSide + dims.stageW / 2;
    const cy = dims.padTop + dims.stageH * 0.55;
    const dx = slingCurX - slingOriginX;
    const dy = slingCurY - slingOriginY;
    const dist = Math.hypot(dx, dy);
    const power = Math.min(3.5, dist / (dims.stageW * SLINGSHOT_REF_RATIO));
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
    if (config.clickThrough) { window.hakimiAPI.setIgnoreMouse(true); return; }
    const interactive = hovered || menuOpen || mode === 'drag' || mode === 'slingshot';
    window.hakimiAPI.setIgnoreMouse(!interactive);
  }

  hitboxEl.addEventListener('mouseenter', () => { hovered = true; updateMousePassthrough(); });
  hitboxEl.addEventListener('mouseleave', () => { hovered = false; updateMousePassthrough(); });
  ctxMenu.addEventListener('mouseenter', () => { hovered = true; updateMousePassthrough(); });
  ctxMenu.addEventListener('mouseleave', () => { hovered = false; updateMousePassthrough(); });

  function closeMenu() {
    menuOpen = false;
    ctxMenu.classList.remove('open');
    updateMousePassthrough();
  }

  hitboxEl.addEventListener('contextmenu', (e) => {
    e.preventDefault();
    menuOpen = true;
    const mx = Math.min(dims.winW - 176, Math.max(8, e.clientX));
    const my = Math.min(dims.winH - 220, Math.max(8, e.clientY));
    ctxMenu.style.left = mx + 'px';
    ctxMenu.style.top = my + 'px';
    ctxMenu.classList.add('open');
    updateMousePassthrough();
  });

  window.addEventListener('mousedown', (e) => {
    if (menuOpen && !ctxMenu.contains(e.target)) closeMenu();
  });

  ctxMenu.addEventListener('click', (e) => {
    const btn = e.target.closest('.ctx-item');
    if (!btn) return;
    const act = btn.dataset.act;
    closeMenu();
    if (act === 'sleep') window.hakimiAPI.toggleSleep(petCfg.id);
    else if (act === 'wand') window.hakimiAPI.triggerToy('wand');
    else if (act === 'fish') window.hakimiAPI.triggerToy('fish');
    else if (act === 'meme') showRandomMeme();
    else if (act === 'add') window.hakimiAPI.spawnPet(petCfg.packId);
    else if (act === 'settings') window.hakimiAPI.openSettings();
  });

  // Keyboard shortcuts while hovered (Z=sleep, M=meme, F=fish, W=wand)
  window.addEventListener('keydown', (e) => {
    if (e.key === 'Escape') { closeMenu(); return; }
    if (!hovered) return;
    const k = e.key.toLowerCase();
    if (k === 'z') window.hakimiAPI.toggleSleep(petCfg.id);
    else if (k === 'm') showRandomMeme();
    else if (k === 'f') window.hakimiAPI.triggerToy('fish');
    else if (k === 'w') window.hakimiAPI.triggerToy('wand');
  });

  // Pointer drag + double-click slingshot + click reactions
  hitboxEl.addEventListener('mousedown', (e) => {
    if (e.button !== 0) return;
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

    // Double-click-hold enters SLINGSHOT mode! (dsh-pet signature move)
    if (now - lastClickTime < 340) {
      lastClickTime = 0;
      mode = 'slingshot';
      walkTargetX = null;
      vx = 0; vy = 0;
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
    vx = 0; vy = 0;
    dragOffsetX = e.screenX - stageX;
    dragOffsetY = e.screenY - stageY;
    dragTrail = [{ t: now, x: e.screenX, y: e.screenY }];
    hitboxEl.classList.add('dragging');
    if (pack.animations.drag.length) playClip(pick(pack.animations.drag), { loop: true });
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
    const cutoff = now - TRAIL_KEEP_MS;
    while (dragTrail.length > 2 && dragTrail[0].t < cutoff) dragTrail.shift();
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
        const power = dist / (dims.stageW * SLINGSHOT_REF_RATIO);
        const angle = (Math.atan2(dy, -dx) * 180) / Math.PI;
        const spd = THROW_SPEED_ANCHOR * power * config.physics.throwPower;
        const rad = (angle * Math.PI) / 180;
        vx = Math.cos(rad) * spd;
        vy = -Math.sin(rad) * spd;
        mode = 'flying';
        showBubble('咻——起飞啦！！', 1800);
        if (pack.animations.drag.length) playClip(pick(pack.animations.drag), { loop: true });
      } else {
        scheduleNextIdleAction();
      }
      updateMousePassthrough();
      return;
    }

    if (mode !== 'drag') return;
    hitboxEl.classList.remove('dragging');
    const now = performance.now();
    const moveDist = Math.hypot(e.screenX - pointerDownScreenX, e.screenY - pointerDownScreenY);

    if (moveDist < 8 && now - pointerDownTime < 260) {
      // Quick click → pet / poke reaction based on vertical zone!
      lastClickTime = now;
      mode = 'special';
      startSquash(0.72);
      const rect = hitboxEl.getBoundingClientRect();
      const relY = (e.clientY - rect.top) / Math.max(1, rect.height);
      if (relY < 0.36) {
        spawnFx('♡', '#FF2D55');
        spawnFx('♡', '#FF6B8B');
        showBubble(pick(['摸摸头最舒服啦～', '呼噜呼噜 ♡', '最喜欢被摸头了！']), 2800);
        playClip('pet_blush', { loop: false, onEnd: () => { if (mode === 'special') { mode = 'idle'; scheduleNextIdleAction(); } } });
      } else if (relY < 0.62) {
        showBubble(pick(['别戳脸啦，会鼓起来的！', '哼！不理你了～', '呀，好痒！']), 2800);
        playClip('poke_pout', { loop: false, onEnd: () => { if (mode === 'special') { mode = 'idle'; scheduleNextIdleAction(); } } });
      } else {
        spawnFx('✦', '#007AFF');
        showBubble(pick(['好耶！一起玩嘛～', '喵呜 ♪', '给你跳一个！']), 2800);
        playClip('happy_jump', { loop: false, onEnd: () => { if (mode === 'special') { mode = 'idle'; scheduleNextIdleAction(); } } });
      }
      updateMousePassthrough();
      return;
    }

    // Drag release → estimate throw velocity or gentle drop under gravity!
    const rel = estimateRelease(dragTrail, now, config.physics);
    if (rel) {
      vx = rel.vx;
      vy = rel.vy;
      mode = 'flying';
      showBubble(pick(['哇啊要飞起来啦！', '慢点慢点——！', '起飞喵！']), 1800);
    } else {
      const b = getBounds();
      if (stageY < b.maxY - 8 && config.physics.gravity > 0) {
        vx = 0; vy = 0;
        mode = 'flying';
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
      playClip(cmd.name, { loop: false, onEnd: () => { if (mode === 'special') { mode = 'idle'; scheduleNextIdleAction(); } } });
    } else if (cmd.type === 'collision-impulse') {
      if (mode === 'drag' || mode === 'slingshot') return;
      if (mode.startsWith('sleep')) return;
      stageX += cmd.dx || 0;
      stageY += cmd.dy || 0;
      vx = cmd.vx;
      vy = cmd.vy;
      mode = 'flying';
      startSquash(landingSquash(cmd.impactSpeed || 800));
      if ((cmd.impactSpeed || 0) > 650) {
        showBubble(pick(['哎哟撞一起啦！', '碰碰车喵！', '好弹！']), 2200);
      }
    }
  });

  window.hakimiAPI.onConfigUpdate(({ config: nextCfg, petPacks }) => {
    config = nextCfg;
    const found = config.pets.find((p) => p.id === petCfg.id);
    if (found) petCfg = found;
    if (petPacks && petPacks[petCfg.packId]) pack = petPacks[petCfg.packId];
    applyTheme();
    updateMousePassthrough();
  });

  // Antigravity detailed live work status
  window.hakimiAPI.onWorkStatus((st) => {
    if (!config.workStatusEnabled || mode.startsWith('sleep') || mode === 'drag' || mode === 'flying') return;
    if (!st) return;
    const phase = st.phase || 'idle';
    const animMap = pack.animations.work || {};
    if (st.text) {
      let meme = null;
      if (phase === 'success' && Math.random() < 0.35) meme = 'meme_done';
      else if (phase === 'error') meme = 'meme_error';
      showBubble(st.text, st.busy ? 7500 : 5000, meme);
    }
    if (st.busy) {
      const targetAnim = animMap[phase] || animMap.thinking;
      if (targetAnim && currentAnimName !== targetAnim) {
        mode = 'work';
        playClip(targetAnim, { loop: true });
      }
    } else if (phase === 'success' || phase === 'error') {
      const targetAnim = animMap[phase];
      if (targetAnim) {
        mode = 'special';
        playClip(targetAnim, { loop: false, onEnd: () => { if (mode === 'special') { mode = 'idle'; scheduleNextIdleAction(); } } });
      }
    } else if (mode === 'work') {
      mode = 'idle';
      scheduleNextIdleAction();
    }
  });

  // System speaker audio beat reaction (zero mic)
  window.hakimiAPI.onAudioPeak((peak) => {
    if (!config.musicReact) { audioPeakSmooth = 0; return; }
    audioPeakSmooth = audioPeakSmooth * 0.65 + peak * 0.35;
    const now = performance.now();
    if (audioPeakSmooth > 0.06) {
      if (!musicActiveSince) musicActiveSince = now;
      if (now - musicActiveSince > 1100 && mode === 'idle' && pack.animations.music.length) {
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

  // Toys (cat wand & tossed fish)
  window.hakimiAPI.onToyState((ts) => {
    toyState = ts || { wandActive: false, wandX: 0, wandY: 0, fishes: [] };
  });

  // 60fps Physics + Motion + Toy Chase + Squash & Tilt Loop
  let lastFrameTs = performance.now();
  function tick(now) {
    const dt = Math.min(Math.max((now - lastFrameTs) / 1000, 0.001), 0.05);
    lastFrameTs = now;

    let posChanged = false;
    const b = getBounds();

    if (mode === 'drag' && config.physics.dragSpring && dragTrail.length) {
      const targetX = dragTrail[dragTrail.length - 1].x - dragOffsetX;
      const targetY = dragTrail[dragTrail.length - 1].y - dragOffsetY;
      const rx = springAdvance(stageX, vx, targetX, dt, config.physics.throwPower);
      const ry = springAdvance(stageY, vy, targetY, dt, config.physics.throwPower);
      stageX = rx.x; vx = rx.v;
      stageY = ry.x; vy = ry.v;
      posChanged = true;
    } else if (mode === 'flying') {
      const res = throwFrame({ x: stageX, y: stageY, vx, vy }, dt, b, config.physics);
      stageX = res.x;
      stageY = res.y;
      vx = res.vx;
      vy = res.vy;
      posChanged = true;

      if (config.physics.flightTilt) {
        const spd = Math.hypot(vx, vy);
        if (spd > 280) tiltDeg = flightTiltDeg(vx, vy) * 0.28;
      }
      if (res.bounced && res.hit) {
        startSquash(landingSquash(res.hit.speed));
        if (res.hit.speed > 760) triggerImpactAnim();
      }
      if (res.atRest) {
        vx = 0; vy = 0;
        if (mode === 'flying') {
          mode = 'idle';
          scheduleNextIdleAction();
        }
      }
    } else if (mode === 'walk' && walkTargetX !== null) {
      const dx = walkTargetX - stageX;
      const step = Math.sign(dx) * Math.min(Math.abs(dx), 115 * dt);
      stageX += step;
      posChanged = true;
      if (Math.abs(dx) < 3) walkTargetX = null;
    } else if ((mode === 'idle' || mode === 'music') && !mode.startsWith('sleep')) {
      // Toy chase: fish takes priority, then wand!
      const targetFish = (toyState.fishes || []).find((f) => f.landed && !eatenFishIds.has(f.id));
      if (targetFish) {
        const petCenterX = stageX + dims.stageW / 2;
        const dx = targetFish.x - petCenterX;
        if (Math.abs(dx) > 36) {
          facing = dx >= 0 ? 'right' : 'left';
          if (currentAnimName !== 'walk_right' && pack.animations.moves.length) {
            playClip('walk_right', { loop: true });
          }
          stageX = Math.max(b.minX, Math.min(b.maxX, stageX + Math.sign(dx) * 240 * dt));
          posChanged = true;
        } else {
          eatenFishIds.add(targetFish.id);
          mode = 'special';
          spawnFx('♡', '#FF2D55');
          showBubble('啊呜！小鱼干真香 ♡', 3400, 'meme_fish');
          playClip('idle_eat_fish', {
            loop: false,
            onEnd: () => { if (mode === 'special') { mode = 'idle'; scheduleNextIdleAction(); } },
          });
        }
      } else if (toyState.wandActive) {
        const petCenterX = stageX + dims.stageW / 2;
        const dx = toyState.wandX - petCenterX;
        if (Math.abs(dx) > 58) {
          facing = dx >= 0 ? 'right' : 'left';
          if (currentAnimName !== 'walk_right') playClip('walk_right', { loop: true });
          stageX = Math.max(b.minX, Math.min(b.maxX, stageX + Math.sign(dx) * 260 * dt));
          posChanged = true;
        } else if (currentAnimName === 'walk_right') {
          playClip('happy_jump', { loop: false, onEnd: () => { if (mode === 'idle') scheduleNextIdleAction(); } });
        }
      }
    }

    // Recover flight tilt smoothly when not flying fast
    if (mode !== 'flying' && Math.abs(tiltDeg) > 0.05) {
      tiltDeg = easeTilt(tiltDeg, 0, dt);
    }

    // Squash & stretch curve + subtle music beat bounce
    let scaleY = 1;
    if (squashStart > 0) {
      const u = (now - squashStart) / SQ_DURATION_MS;
      if (u >= 1) { squashStart = 0; scaleY = 1; }
      else scaleY = squashScale(u, squashDepth);
    } else if (mode === 'music' && audioPeakSmooth > 0.08) {
      scaleY = 1 - Math.min(0.06, audioPeakSmooth * 0.14);
    }
    applyVideoTransform(scaleY);

    if (posChanged) syncWindowPosition();

    // Report state to main collision broker at ~30Hz (or immediately while flying)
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
  if (petCfg.sleeping && pack.animations.sleep) {
    mode = 'sleep_loop';
    playClip(pack.animations.sleep.loop, { loop: true });
  } else {
    playClip('idle_breathe', { loop: false, onEnd: () => { if (mode === 'idle') scheduleNextIdleAction(); } });
    showBubble('哈基米 Pro v4.0 上线啦 ✨', 3600, 'meme_happy');
  }
  updateMousePassthrough();
  requestAnimationFrame(tick);
})();
