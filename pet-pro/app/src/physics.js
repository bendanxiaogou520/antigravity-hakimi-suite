/**
 * HakimiPet Pro v4.1 — Unified Physics Engine (UMD: Node + Browser window.HakimiPhysics)
 * Adapted from PC2005-cloud/dsh-pet (MIT License, Copyright (c) 2026 PC2005-cloud).
 * Single source of truth for main process & renderer:
 *   - 3 one-click physics presets (classic / pinball / space)
 *   - Substepped overdamped spring drag (stable even at high power)
 *   - Release velocity estimation & slingshot launch
 *   - Multi-substep wall/ceiling/floor bouncing with NaN/Infinity guards
 *   - Squash-and-stretch landing & velocity-aligned flight tilt
 *   - Per-pack custom hitBox support & elastic multi-pet momentum collision
 */

(function (root, factory) {
  'use strict';
  const api = factory();
  if (typeof module === 'object' && module.exports) {
    module.exports = api;
  }
  if (typeof root !== 'undefined' && root) {
    root.HakimiPhysics = api;
  }
})(typeof globalThis !== 'undefined' ? globalThis : typeof window !== 'undefined' ? window : this, function () {
  'use strict';

  // ---- Core constants (aligned with PC2005-cloud/dsh-pet) ----
  const SPRING_K = 200;
  const SPRING_C = 30;
  const SPRING_MAX_VEL = 8000;
  const TRAIL_KEEP_MS = 200;
  const RELEASE_WINDOW_MS = 150;
  const RELEASE_STALE_MS = 150;
  const MIN_SPAN_MS = 20;
  const SEG_MIN_DT_MS = 8;
  const DEAD_ZONE_SPEED = 420;
  const MAX_THROW_SPEED = 3600;
  const PEAK_WEIGHT = 0.5;
  const ACCEL_REF = 8000;
  const ACCEL_GAIN_MAX = 0.6;

  // Classic preset defaults (dsh-pet crisp bouncy feel, slightly livelier bounce)
  const GRAVITY = 1400;
  const RESTITUTION = 0.84;
  const GROUND_FRICTION = 1.8;
  const DEFAULT_THROW_POWER = 1.15;

  const REST_NORMAL = 40;
  const REST_TANGENT = 15;
  const REST_NORMAL_EPS = 1;
  const MAX_STEP_DT = 0.05;

  const SQ_SQUASH = 0.55;
  const SQ_DURATION_MS = 220;
  const SQ_SOFT_SPEED = 300;
  const SQ_HARD_SPEED = 1500;
  const SQ_MAX_SQUASH = 0.55;

  const TILT_RECOVER_HZ = 18;
  const THROW_SPEED_ANCHOR = 1200;
  const SLINGSHOT_REF_RATIO = 0.6;
  const SUBSTEP_PX = 8;
  const SUBSTEP_MAX = 64;
  const PET_BOUNCE_E = 0.995;
  const IMPACT_ANIM_MIN_SPEED = 1150;

  // Default character hit-box inside 640x360 frame (matches hakimi_master_ref padded bounds)
  const HIT_BOX = Object.freeze({ x0: 210, y0: 55, x1: 430, y1: 315 });

  // Three one-click presets (pure physics param objects, safe to spread directly into config.physics)
  const PHYSICS_PRESETS = Object.freeze({
    classic: Object.freeze({
      gravity: GRAVITY,
      restitution: RESTITUTION,
      groundFriction: GROUND_FRICTION,
      throwPower: DEFAULT_THROW_POWER,
      ceilingBounce: true,
      petCollision: true,
      impactAnimEnabled: true,
      dragSpring: true,
      flightTilt: true,
    }),
    pinball: Object.freeze({
      gravity: 950,
      restitution: 0.94,
      groundFriction: 0.45,
      throwPower: 1.45,
      ceilingBounce: true,
      petCollision: true,
      impactAnimEnabled: true,
      dragSpring: true,
      flightTilt: true,
    }),
    space: Object.freeze({
      gravity: 360,
      restitution: 0.89,
      groundFriction: 0.55,
      throwPower: 1.05,
      ceilingBounce: true,
      petCollision: true,
      impactAnimEnabled: true,
      dragSpring: true,
      flightTilt: true,
    }),
  });

  const PHYSICS_PRESET_INFO = Object.freeze({
    classic: Object.freeze({ id: 'classic', label: '原版 Q 弹', desc: '大肥鱼同款爽弹手感' }),
    pinball: Object.freeze({ id: 'pinball', label: '疯狂弹珠', desc: '超高弹性全屏连弹' }),
    space: Object.freeze({ id: 'space', label: '太空低重力', desc: '轻盈漂浮慢动作弹跳' }),
  });

  const DEFAULT_PHYSICS = Object.freeze({ ...PHYSICS_PRESETS.classic });

  const CONTACT_NORMALS = Object.freeze({
    left: Object.freeze({ nx: 1, ny: 0 }),
    right: Object.freeze({ nx: -1, ny: 0 }),
    ceiling: Object.freeze({ nx: 0, ny: 1 }),
    floor: Object.freeze({ nx: 0, ny: -1 }),
  });

  // ---- Numeric safety guards ----
  function finite(value, fallback) {
    return typeof value === 'number' && Number.isFinite(value) ? value : fallback;
  }

  function clamp(value, min, max) {
    if (min > max) return min;
    return value < min ? min : value > max ? max : value;
  }

  function sanitizePhysics(physics) {
    const src = physics && typeof physics === 'object' ? physics : DEFAULT_PHYSICS;
    return {
      gravity: clamp(finite(src.gravity, DEFAULT_PHYSICS.gravity), 0, 10000),
      restitution: clamp(finite(src.restitution, DEFAULT_PHYSICS.restitution), 0, 0.995),
      groundFriction: clamp(finite(src.groundFriction, DEFAULT_PHYSICS.groundFriction), 0, 50),
      throwPower: clamp(finite(src.throwPower, DEFAULT_PHYSICS.throwPower), 0.1, 5.0),
      ceilingBounce: src.ceilingBounce !== undefined ? Boolean(src.ceilingBounce) : DEFAULT_PHYSICS.ceilingBounce,
      petCollision: src.petCollision !== undefined ? Boolean(src.petCollision) : DEFAULT_PHYSICS.petCollision,
      impactAnimEnabled:
        src.impactAnimEnabled !== undefined ? Boolean(src.impactAnimEnabled) : DEFAULT_PHYSICS.impactAnimEnabled,
      dragSpring: src.dragSpring !== undefined ? Boolean(src.dragSpring) : DEFAULT_PHYSICS.dragSpring,
      flightTilt: src.flightTilt !== undefined ? Boolean(src.flightTilt) : DEFAULT_PHYSICS.flightTilt,
    };
  }

  function getPhysicsPreset(presetId) {
    const preset = PHYSICS_PRESETS[presetId] || PHYSICS_PRESETS.classic;
    return { ...preset };
  }

  function sanitizeHitBox(hitBox) {
    if (!hitBox || typeof hitBox !== 'object') return HIT_BOX;
    const x0 = clamp(finite(hitBox.x0, HIT_BOX.x0), 0, 640);
    const y0 = clamp(finite(hitBox.y0, HIT_BOX.y0), 0, 360);
    const x1 = clamp(finite(hitBox.x1, HIT_BOX.x1), x0 + 1, 640);
    const y1 = clamp(finite(hitBox.y1, HIT_BOX.y1), y0 + 1, 360);
    return { x0, y0, x1, y1 };
  }

  // ---- Overdamped spring drag ----
  // Adaptive substepped semi-implicit Euler: stays unconditionally convergent even at high power (e.g. 1.5~5.0)
  function springAdvance(x, v, target, dt, power = DEFAULT_THROW_POWER) {
    const safeTarget = finite(target, 0);
    const safeX = finite(x, safeTarget);
    const safeV = clamp(finite(v, 0), -SPRING_MAX_VEL, SPRING_MAX_VEL);
    const safeDt = clamp(finite(dt, 0), 0, MAX_STEP_DT);
    const safePower = clamp(finite(power, DEFAULT_THROW_POWER), 0.1, 5.0);

    if (safeDt === 0) {
      return { x: safeX, v: safeV };
    }

    // Keep (SPRING_C * power * subDt) well below stability threshold (< 0.2)
    const maxSubDt = Math.min(0.004, 0.004 / Math.max(1, safePower));
    const steps = Math.max(1, Math.min(64, Math.ceil(safeDt / maxSubDt)));
    const subDt = safeDt / steps;
    let curX = safeX;
    let curV = safeV;

    for (let i = 0; i < steps; i++) {
      const acc = ((safeTarget - curX) * SPRING_K - curV * SPRING_C) * safePower;
      curV = clamp(curV + acc * subDt, -SPRING_MAX_VEL, SPRING_MAX_VEL);
      curX += curV * subDt;
    }

    if (!Number.isFinite(curX) || !Number.isFinite(curV)) {
      return { x: safeTarget, v: 0 };
    }
    return { x: curX, v: curV };
  }

  function springStep(v, x, target, dt, power = DEFAULT_THROW_POWER) {
    return springAdvance(x, v, target, dt, power).v;
  }

  function softClampSpeed(speed) {
    const s = finite(speed, 0);
    if (s <= 0) return 0;
    return MAX_THROW_SPEED * (1 - Math.exp(-s / MAX_THROW_SPEED));
  }

  // ---- Squash & stretch ----
  function landingSquash(impactSpeed) {
    const spd = Math.abs(finite(impactSpeed, 0));
    const t = clamp((spd - SQ_SOFT_SPEED) / (SQ_HARD_SPEED - SQ_SOFT_SPEED), 0, 1);
    return Math.min(0.8, 1 - t * (1 - SQ_MAX_SQUASH));
  }

  function squashScale(u, squash = SQ_SQUASH) {
    const safeU = clamp(finite(u, 0), 0, 1);
    const safeSq = clamp(finite(squash, SQ_SQUASH), 0.25, 1);
    if (safeU < 0.45) {
      const p = safeU / 0.45;
      return 1 - (1 - safeSq) * p * p;
    }
    const p = (safeU - 0.45) / 0.55;
    const c1 = 1.70158;
    const c3 = c1 + 1;
    const f = 1 + c3 * Math.pow(p - 1, 3) + c1 * Math.pow(p - 1, 2);
    return Math.min(1.12, safeSq + (1 - safeSq) * Math.max(f, 0));
  }

  // ---- Contact & bounce solver ----
  function resolveContact(speed, edge, physics, dt) {
    const normal = CONTACT_NORMALS[edge];
    if (!normal) {
      const vx0 = finite(speed && speed.vx, 0);
      const vy0 = finite(speed && speed.vy, 0);
      return { vx: vx0, vy: vy0, normalSpeed: 0, tangentSpeed: Math.hypot(vx0, vy0) };
    }
    const phys = sanitizePhysics(physics);
    const safeDt = clamp(finite(dt, 0), 0, MAX_STEP_DT);
    const vxIn = finite(speed && speed.vx, 0);
    const vyIn = finite(speed && speed.vy, 0);

    const { nx, ny } = normal;
    const tx = -ny;
    const ty = nx;
    const vn = vxIn * nx + vyIn * ny;
    const vt = vxIn * tx + vyIn * ty;
    const normalSpeed = Math.abs(vn) < REST_NORMAL ? 0 : Math.abs(vn) * phys.restitution;
    const tangentSpeed = vt * Math.max(0, 1 - phys.groundFriction * safeDt);
    return {
      vx: normalSpeed * nx + tangentSpeed * tx,
      vy: normalSpeed * ny + tangentSpeed * ty,
      normalSpeed,
      tangentSpeed,
    };
  }

  function isRestingOnContacts(edges, speed) {
    if (!Array.isArray(edges) || !edges.length) return false;
    const vx = finite(speed && speed.vx, 0);
    const vy = finite(speed && speed.vy, 0);
    return edges.every((edge) => {
      const normalDef = CONTACT_NORMALS[edge];
      if (!normalDef) return false;
      const { nx, ny } = normalDef;
      const normal = Math.abs(vx * nx + vy * ny);
      const tangent = Math.abs(vx * -ny + vy * nx);
      return normal < REST_NORMAL_EPS && tangent < REST_TANGENT;
    });
  }

  function throwBoundsIn(area, size, sideAllow = 0) {
    const safeSize = Math.max(1, finite(size, 320));
    const safeAllow = finite(sideAllow, 0);
    const ax = finite(area && area.x, 0);
    const ay = finite(area && area.y, 0);
    const aw = Math.max(safeSize, finite(area && area.width, 1920));
    const ah = Math.max((safeSize * 9) / 16, finite(area && area.height, 1080));
    const h = (safeSize * 9) / 16;
    return {
      minX: ax - safeAllow,
      minY: ay,
      maxX: ax + aw - safeSize + safeAllow,
      maxY: ay + ah - h,
    };
  }

  function sanitizeBounds(b) {
    const minX = finite(b && b.minX, 0);
    const minY = finite(b && b.minY, 0);
    const rawMaxX = finite(b && b.maxX, minX);
    const rawMaxY = finite(b && b.maxY, minY);
    return {
      minX,
      minY,
      maxX: rawMaxX < minX ? minX : rawMaxX,
      maxY: rawMaxY < minY ? minY : rawMaxY,
    };
  }

  function throwSubsteps(vx, vy, dt) {
    const safeDt = clamp(finite(dt, 0), 0, MAX_STEP_DT);
    const travel = Math.hypot(finite(vx, 0), finite(vy, 0)) * safeDt;
    if (!(travel > SUBSTEP_PX)) return 1;
    return Math.min(SUBSTEP_MAX, Math.ceil(travel / SUBSTEP_PX));
  }

  function throwStep(s, dtRaw, b, physics = DEFAULT_PHYSICS, gravity) {
    const dt = clamp(finite(dtRaw, 0), 0, MAX_STEP_DT);
    const bounds = sanitizeBounds(b);
    const phys = sanitizePhysics(physics);
    const gx = gravity && Number.isFinite(gravity.gx) ? gravity.gx : 0;
    const gy = gravity && Number.isFinite(gravity.gy) ? gravity.gy : phys.gravity;

    const fallbackX = (bounds.minX + bounds.maxX) / 2;
    const fallbackY = (bounds.minY + bounds.maxY) / 2;
    let x = finite(s && s.x, fallbackX);
    let y = finite(s && s.y, fallbackY);
    let vx = finite(s && s.vx, 0);
    let vy = finite(s && s.vy, 0);

    vx += gx * dt;
    vy += gy * dt;
    x += vx * dt;
    y += vy * dt;

    let bounced = false;
    let hit = null;
    const contacts = [];
    const record = (edge, speed) => {
      contacts.push(edge);
      if (hit === null || speed > hit.speed) hit = { edge, speed };
    };

    if (x < bounds.minX) {
      record('left', Math.abs(vx));
      x = bounds.minX;
      ({ vx, vy } = resolveContact({ vx, vy }, 'left', phys, dt));
      bounced = true;
    } else if (x > bounds.maxX) {
      record('right', Math.abs(vx));
      x = bounds.maxX;
      ({ vx, vy } = resolveContact({ vx, vy }, 'right', phys, dt));
      bounced = true;
    }

    if (y < bounds.minY) {
      if (phys.ceilingBounce) {
        record('ceiling', Math.abs(vy));
        y = bounds.minY;
        ({ vx, vy } = resolveContact({ vx, vy }, 'ceiling', phys, dt));
        bounced = true;
      }
    } else if (y >= bounds.maxY) {
      record('floor', Math.abs(vy));
      y = bounds.maxY;
      ({ vx, vy } = resolveContact({ vx, vy }, 'floor', phys, dt));
      bounced = true;
    }

    if (!Number.isFinite(x) || !Number.isFinite(y) || !Number.isFinite(vx) || !Number.isFinite(vy)) {
      return { x: fallbackX, y: bounds.maxY, vx: 0, vy: 0, bounced: false, atRest: true, hit: null, contacts: ['floor'] };
    }

    return {
      x,
      y,
      vx,
      vy,
      bounced,
      atRest: isRestingOnContacts(contacts, { vx, vy }),
      hit,
      contacts,
    };
  }

  function throwFrame(s, dtRaw, b, physics = DEFAULT_PHYSICS, gravity) {
    const clampedDt = clamp(finite(dtRaw, 0), 0, MAX_STEP_DT);
    const substeps = throwSubsteps(s && s.vx, s && s.vy, clampedDt);
    if (substeps === 1) return throwStep(s, clampedDt, b, physics, gravity);

    const subDt = clampedDt / substeps;
    let res = throwStep(s, subDt, b, physics, gravity);
    let bounced = res.bounced;
    let hit = res.hit;
    const contacts = [...res.contacts];

    for (let i = 1; i < substeps && !res.atRest; i++) {
      res = throwStep(res, subDt, b, physics, gravity);
      if (res.bounced) bounced = true;
      if (res.hit && (!hit || res.hit.speed > hit.speed)) hit = res.hit;
      for (const e of res.contacts) {
        if (!contacts.includes(e)) contacts.push(e);
      }
    }
    return { ...res, bounced, hit, contacts };
  }

  // ---- Release velocity & slingshot ----
  function trimTrail(trail, now) {
    if (!Array.isArray(trail) || !trail.length) return [];
    const safeNow = finite(now, 0);
    const cutoff = safeNow - TRAIL_KEEP_MS;
    let i = 0;
    while (i < trail.length && trail[i].t < cutoff) i++;
    return i === 0 ? trail : trail.slice(i);
  }

  function throwVelocity(angleDeg, power) {
    const safeAngle = finite(angleDeg, 0);
    const safePower = Math.max(0, finite(power, 0));
    const speed = softClampSpeed(safePower * THROW_SPEED_ANCHOR);
    if (speed === 0) return { vx: 0, vy: 0 };
    const rad = (safeAngle * Math.PI) / 180;
    return { vx: Math.cos(rad) * speed, vy: -Math.sin(rad) * speed };
  }

  function slingshotRefDist(size) {
    const safeSize = finite(size, 0);
    return safeSize > 0 ? safeSize * SLINGSHOT_REF_RATIO : 0;
  }

  function slingshotPower(dist, size) {
    const ref = slingshotRefDist(size);
    if (!(ref > 0) || !(dist > 0) || !Number.isFinite(dist)) return 0;
    return dist / ref;
  }

  function pullAngle(pullX, pullY) {
    const px = finite(pullX, 0);
    const py = finite(pullY, 0);
    if (px === 0 && py === 0) return 0;
    return (Math.atan2(py, -px) * 180) / Math.PI;
  }

  function slingshotVelocity(angleDeg, power, throwPower = DEFAULT_THROW_POWER) {
    const safeAngle = finite(angleDeg, 0);
    const safePower = Math.max(0, finite(power, 0));
    const safeThrowPower = Math.max(0, finite(throwPower, DEFAULT_THROW_POWER));
    const speed = THROW_SPEED_ANCHOR * safePower * safeThrowPower;
    if (speed === 0 || !Number.isFinite(speed)) return { vx: 0, vy: 0 };
    const rad = (safeAngle * Math.PI) / 180;
    return { vx: Math.cos(rad) * speed, vy: -Math.sin(rad) * speed };
  }

  function estimateReleaseVelocity(trail, now, physics = DEFAULT_PHYSICS) {
    if (!Array.isArray(trail) || !trail.length) return null;
    const safeNow = finite(now, 0);
    const phys = sanitizePhysics(physics);
    const last = trail[trail.length - 1];
    if (!last || !Number.isFinite(last.t) || safeNow - last.t > RELEASE_STALE_MS) return null;

    const win = trail.filter(
      (s) => s && Number.isFinite(s.t) && Number.isFinite(s.x) && Number.isFinite(s.y) && safeNow - s.t <= RELEASE_WINDOW_MS
    );
    if (win.length < 2) return null;

    const t0 = win[0].t, x0 = win[0].x, y0 = win[0].y;
    const t1 = win[win.length - 1].t, x1 = win[win.length - 1].x, y1 = win[win.length - 1].y;
    const spanMs = t1 - t0;
    if (spanMs < MIN_SPAN_MS) return null;

    const baseVx = ((x1 - x0) / spanMs) * 1000;
    const baseVy = ((y1 - y0) / spanMs) * 1000;
    const baseSpeed = Math.hypot(baseVx, baseVy);
    if (baseSpeed < 1e-6 || !Number.isFinite(baseSpeed)) return null;

    const segSpeeds = [];
    let px = x0, py = y0, pt = t0;
    for (let i = 1; i < win.length; i++) {
      const s = win[i];
      const dt = s.t - pt;
      if (dt >= SEG_MIN_DT_MS) {
        segSpeeds.push({ speed: (Math.hypot(s.x - px, s.y - py) / dt) * 1000, tEnd: s.t });
        px = s.x; py = s.y; pt = s.t;
      }
    }

    const peakSpeed = segSpeeds.length ? Math.max(...segSpeeds.map((v) => v.speed)) : baseSpeed;
    let accel = 0;
    if (segSpeeds.length >= 2) {
      const lastSeg = segSpeeds[segSpeeds.length - 1];
      const firstSeg = segSpeeds[0];
      accel = (lastSeg.speed - firstSeg.speed) / Math.max((lastSeg.tEnd - firstSeg.tEnd) / 1000, MIN_SPAN_MS / 1000);
    }

    const speedBeforeClamp =
      ((1 - PEAK_WEIGHT) * baseSpeed + PEAK_WEIGHT * peakSpeed) *
      (1 + clamp(accel / ACCEL_REF, 0, 1) * ACCEL_GAIN_MAX);
    const speed = softClampSpeed(speedBeforeClamp) * phys.throwPower;
    if (speed < DEAD_ZONE_SPEED || !Number.isFinite(speed)) return null;
    return { vx: (baseVx / baseSpeed) * speed, vy: (baseVy / baseSpeed) * speed };
  }

  // ---- Multi-pet geometry & elastic collision ----
  // Supports per-pack custom hitBox (defaulting to HIT_BOX) and optional bottomPad
  function bodyPixelBox(x, y, size, hitBox = HIT_BOX, bottomPad = 0) {
    const safeX = finite(x, 0);
    const safeY = finite(y, 0);
    const safeSize = Math.max(1, finite(size, 320));
    const safePad = finite(bottomPad, 0);
    const hb = sanitizeHitBox(hitBox);
    const h = (safeSize * 9) / 16;
    return {
      left: safeX + (hb.x0 / 640) * safeSize,
      top: safeY + safePad + (hb.y0 / 360) * h,
      right: safeX + (hb.x1 / 640) * safeSize,
      bottom: safeY + safePad + (hb.y1 / 360) * h,
    };
  }

  function rectsOverlap(a, b) {
    if (!a || !b) return false;
    return a.left < b.right && a.right > b.left && a.top < b.bottom && a.bottom > b.top;
  }

  function collidePet(fly, hit) {
    if (!fly || !hit) return null;
    const fSize = Math.max(1, finite(fly.size, 320));
    const hSize = Math.max(1, finite(hit.size, 320));
    const fx = finite(fly.x, 0), fy = finite(fly.y, 0);
    const hx = finite(hit.x, 0), hy = finite(hit.y, 0);
    const fvxIn = finite(fly.vx, 0), fvyIn = finite(fly.vy, 0);
    const hvxIn = finite(hit.vx, 0), hvyIn = finite(hit.vy, 0);

    const hf = (fSize * 9) / 16 / 2;
    const hh = (hSize * 9) / 16 / 2;
    const cx = hx + hSize / 2 - (fx + fSize / 2);
    const cy = hy + hh - (fy + hf);
    const dist = Math.hypot(cx, cy);
    if (dist < 1e-6 || !Number.isFinite(dist)) return null;

    const nx = cx / dist;
    const ny = cy / dist;
    const vrel = (fvxIn - hvxIn) * nx + (fvyIn - hvyIn) * ny;
    if (vrel <= 0) return null;

    const e = PET_BOUNCE_E;
    const m1 = fSize * fSize;
    const m2 = hSize * hSize;
    const v1n = fvxIn * nx + fvyIn * ny;
    const v2n = hvxIn * nx + hvyIn * ny;
    const v1n2 = ((m1 - e * m2) * v1n + (1 + e) * m2 * v2n) / (m1 + m2);
    const v2n2 = ((m2 - e * m1) * v2n + (1 + e) * m1 * v1n) / (m1 + m2);

    return {
      fvx: fvxIn - v1n * nx + v1n2 * nx,
      fvy: fvyIn - v1n * ny + v1n2 * ny,
      hvx: hvxIn - v2n * nx + v2n2 * nx,
      hvy: hvyIn - v2n * ny + v2n2 * ny,
      impactSpeed: vrel,
    };
  }

  function overlapPush(a, b) {
    if (!a || !b) return null;
    const ox = Math.min(a.right, b.right) - Math.max(a.left, b.left);
    const oy = Math.min(a.bottom, b.bottom) - Math.max(a.top, b.top);
    if (!(ox > 0) || !(oy > 0) || !Number.isFinite(ox) || !Number.isFinite(oy)) return null;
    const alongX = ox <= oy;
    const sign = alongX
      ? (a.left + a.right) / 2 >= (b.left + b.right) / 2 ? 1 : -1
      : (a.top + a.bottom) / 2 >= (b.top + b.bottom) / 2 ? 1 : -1;
    return alongX ? { dx: (sign * ox) / 2, dy: 0 } : { dx: 0, dy: (sign * oy) / 2 };
  }

  // ---- Flight tilt & CSS transform ----
  function normalizeDeg(deg) {
    let d = finite(deg, 0);
    while (d > 180) d -= 360;
    while (d <= -180) d += 360;
    return d;
  }

  function flightTiltDeg(vx, vy) {
    const safeVx = finite(vx, 0);
    const safeVy = finite(vy, 0);
    if (safeVx === 0 && safeVy === 0) return 0;
    return normalizeDeg((Math.atan2(safeVy, safeVx) * 180) / Math.PI + 90);
  }

  function uprightTiltDeg(gx, gy) {
    const safeGx = finite(gx, 0);
    const safeGy = finite(gy, 0);
    if (Math.hypot(safeGx, safeGy) < 1) return 0;
    return normalizeDeg((Math.atan2(-safeGy, -safeGx) * 180) / Math.PI + 90);
  }

  function easeTiltDeg(current, target, dt) {
    const safeCur = normalizeDeg(current);
    const safeTarget = normalizeDeg(target);
    const safeDt = Math.max(0, finite(dt, 0));
    const diff = normalizeDeg(safeTarget - safeCur);
    const alpha = 1 - Math.exp(-TILT_RECOVER_HZ * safeDt);
    const next = normalizeDeg(safeCur + diff * alpha);
    return Math.abs(normalizeDeg(safeTarget - next)) < 0.05 ? safeTarget : next;
  }

  function petTransform(opts) {
    const o = opts || {};
    const parts = [];
    const tilt = finite(o.tiltDeg, 0);
    if (Math.abs(tilt) > 0.05) parts.push('rotate(' + tilt.toFixed(1) + 'deg)');
    if (o.mirrorX) parts.push('scaleX(-1)');
    if (o.scaleY !== undefined && Number.isFinite(o.scaleY)) {
      if (Math.abs(o.scaleY - 1) > 0.002) {
        parts.push('translateY(' + ((1 - o.scaleY) * 50).toFixed(2) + '%)');
      }
      parts.push('scaleY(' + o.scaleY.toFixed(3) + ')');
    }
    return parts.join(' ');
  }

  function impactAnimReady(pool, enabled, current, speed) {
    if (!enabled || !Array.isArray(pool) || pool.length === 0) return false;
    if (!(finite(speed, 0) >= IMPACT_ANIM_MIN_SPEED)) return false;
    return !pool.includes(current);
  }

  return {
    // Constants
    SPRING_K,
    SPRING_C,
    TRAIL_KEEP_MS,
    RELEASE_WINDOW_MS,
    RELEASE_STALE_MS,
    MIN_SPAN_MS,
    SEG_MIN_DT_MS,
    DEAD_ZONE_SPEED,
    MAX_THROW_SPEED,
    GRAVITY,
    RESTITUTION,
    GROUND_FRICTION,
    DEFAULT_THROW_POWER,
    REST_NORMAL,
    REST_TANGENT,
    REST_NORMAL_EPS,
    MAX_STEP_DT,
    SQ_DURATION_MS,
    SQ_SQUASH,
    SQ_SOFT_SPEED,
    SQ_HARD_SPEED,
    SQ_MAX_SQUASH,
    TILT_RECOVER_HZ,
    THROW_SPEED_ANCHOR,
    SLINGSHOT_REF_RATIO,
    SUBSTEP_PX,
    SUBSTEP_MAX,
    PET_BOUNCE_E,
    IMPACT_ANIM_MIN_SPEED,
    HIT_BOX,
    CONTACT_NORMALS,
    PHYSICS_PRESETS,
    PHYSICS_PRESET_INFO,
    DEFAULT_PHYSICS,

    // Helpers & solvers
    sanitizePhysics,
    getPhysicsPreset,
    springAdvance,
    springStep,
    softClampSpeed,
    landingSquash,
    squashScale,
    resolveContact,
    isRestingOnContacts,
    throwBoundsIn,
    throwSubsteps,
    throwStep,
    throwFrame,
    trimTrail,
    throwVelocity,
    slingshotRefDist,
    slingshotPower,
    pullAngle,
    slingshotVelocity,
    estimateReleaseVelocity,
    bodyPixelBox,
    rectsOverlap,
    collidePet,
    overlapPush,
    flightTiltDeg,
    uprightTiltDeg,
    easeTiltDeg,
    petTransform,
    impactAnimReady,
  };
});
