/**
 * HakimiPet Pro v4.0 — Physics Engine
 * Adapted from PC2005-cloud/dsh-pet (MIT License, Copyright (c) 2026 PC2005-cloud).
 * Covers spring drag, release velocity estimation, slingshot launch, multi-substep
 * wall/ceiling/floor bouncing, squash-and-stretch landing, flight tilt, and elastic
 * multi-pet momentum collision.
 */

'use strict';

const SPRING_K = 200;
const SPRING_C = 30;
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

const GRAVITY = 1400;
const RESTITUTION = 0.78;
const GROUND_FRICTION = 2.5;
const DEFAULT_THROW_POWER = 1.0;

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

// Character hit-box inside 640x360 frame (matches hakimi_master_ref padded bounds)
const HIT_BOX = { x0: 210, y0: 55, x1: 430, y1: 315 };

const DEFAULT_PHYSICS = {
  gravity: GRAVITY,
  restitution: RESTITUTION,
  groundFriction: GROUND_FRICTION,
  ceilingBounce: true,
  throwPower: DEFAULT_THROW_POWER,
  petCollision: true,
  impactAnimEnabled: true,
  dragSpring: true,
  flightTilt: true,
};

const CONTACT_NORMALS = {
  left: { nx: 1, ny: 0 },
  right: { nx: -1, ny: 0 },
  ceiling: { nx: 0, ny: 1 },
  floor: { nx: 0, ny: -1 },
};

function springStep(v, x, target, dt, power = DEFAULT_THROW_POWER) {
  const safeDt = Math.min(Math.max(dt, 0), MAX_STEP_DT);
  const steps = Math.max(1, Math.ceil(safeDt / 0.005));
  const subDt = safeDt / steps;
  let curV = v;
  let curX = x;
  for (let i = 0; i < steps; i++) {
    const acc = ((target - curX) * SPRING_K - curV * SPRING_C) * power;
    curV = Math.max(-8000, Math.min(8000, curV + acc * subDt));
    curX += curV * subDt;
  }
  return curV;
}

function softClampSpeed(speed) {
  if (speed <= 0) return 0;
  return MAX_THROW_SPEED * (1 - Math.exp(-speed / MAX_THROW_SPEED));
}

function landingSquash(impactSpeed) {
  const t = Math.min(Math.max((Math.abs(impactSpeed) - SQ_SOFT_SPEED) / (SQ_HARD_SPEED - SQ_SOFT_SPEED), 0), 1);
  return Math.min(0.8, 1 - t * (1 - SQ_MAX_SQUASH));
}

function squashScale(u, squash = SQ_SQUASH) {
  if (u < 0.45) {
    const p = u / 0.45;
    return 1 - (1 - squash) * p * p;
  }
  const p = (u - 0.45) / 0.55;
  const c1 = 1.70158;
  const c3 = c1 + 1;
  const f = 1 + c3 * Math.pow(p - 1, 3) + c1 * Math.pow(p - 1, 2);
  return Math.min(1.12, squash + (1 - squash) * Math.max(f, 0));
}

function resolveContact(speed, edge, physics, dt) {
  const { nx, ny } = CONTACT_NORMALS[edge];
  const tx = -ny;
  const ty = nx;
  const vn = speed.vx * nx + speed.vy * ny;
  const vt = speed.vx * tx + speed.vy * ty;
  const normalSpeed = Math.abs(vn) < REST_NORMAL ? 0 : Math.abs(vn) * physics.restitution;
  const tangentSpeed = vt * Math.max(0, 1 - physics.groundFriction * dt);
  return {
    vx: normalSpeed * nx + tangentSpeed * tx,
    vy: normalSpeed * ny + tangentSpeed * ty,
    normalSpeed,
    tangentSpeed,
  };
}

function isRestingOnContacts(edges, speed) {
  if (!edges.length) return false;
  return edges.every((edge) => {
    const { nx, ny } = CONTACT_NORMALS[edge];
    const normal = Math.abs(speed.vx * nx + speed.vy * ny);
    const tangent = Math.abs(speed.vx * -ny + speed.vy * nx);
    return normal < REST_NORMAL_EPS && tangent < REST_TANGENT;
  });
}

function throwBoundsIn(area, size, sideAllow) {
  const h = (size * 9) / 16;
  return {
    minX: area.x - sideAllow,
    minY: area.y,
    maxX: area.x + area.width - size + sideAllow,
    maxY: area.y + area.height - h,
  };
}

function throwStep(s, dtRaw, b, physics = DEFAULT_PHYSICS) {
  const dt = Math.min(Math.max(dtRaw, 0), MAX_STEP_DT);
  let { x, y, vx, vy } = s;
  vy += physics.gravity * dt;
  x += vx * dt;
  y += vy * dt;
  let bounced = false;
  let hit = null;
  const contacts = [];
  const record = (edge, speed) => {
    contacts.push(edge);
    if (hit === null || speed > hit.speed) hit = { edge, speed };
  };
  if (x < b.minX) {
    record('left', Math.abs(vx));
    x = b.minX;
    ({ vx, vy } = resolveContact({ vx, vy }, 'left', physics, dt));
    bounced = true;
  } else if (x > b.maxX) {
    record('right', Math.abs(vx));
    x = b.maxX;
    ({ vx, vy } = resolveContact({ vx, vy }, 'right', physics, dt));
    bounced = true;
  }
  if (y < b.minY) {
    if (physics.ceilingBounce) {
      record('ceiling', Math.abs(vy));
      y = b.minY;
      ({ vx, vy } = resolveContact({ vx, vy }, 'ceiling', physics, dt));
      bounced = true;
    }
  } else if (y >= b.maxY) {
    record('floor', Math.abs(vy));
    y = b.maxY;
    ({ vx, vy } = resolveContact({ vx, vy }, 'floor', physics, dt));
    bounced = true;
  }
  return { x, y, vx, vy, bounced, atRest: isRestingOnContacts(contacts, { vx, vy }), hit, contacts };
}

function throwFrame(s, dtRaw, b, physics = DEFAULT_PHYSICS) {
  const clampedDt = Math.min(Math.max(dtRaw, 0), MAX_STEP_DT);
  const travel = Math.hypot(s.vx, s.vy) * clampedDt;
  const substeps = travel > SUBSTEP_PX ? Math.min(SUBSTEP_MAX, Math.ceil(travel / SUBSTEP_PX)) : 1;
  if (substeps === 1) return throwStep(s, dtRaw, b, physics);
  const subDt = clampedDt / substeps;
  let res = throwStep(s, subDt, b, physics);
  let bounced = res.bounced;
  let hit = res.hit;
  const contacts = [...res.contacts];
  for (let i = 1; i < substeps && !res.atRest; i++) {
    res = throwStep(res, subDt, b, physics);
    if (res.bounced) bounced = true;
    if (res.hit && (!hit || res.hit.speed > hit.speed)) hit = res.hit;
    for (const e of res.contacts) {
      if (!contacts.includes(e)) contacts.push(e);
    }
  }
  return { ...res, bounced, hit, contacts };
}

function trimTrail(trail, now) {
  const cutoff = now - TRAIL_KEEP_MS;
  let i = 0;
  while (i < trail.length && trail[i].t < cutoff) i++;
  return i === 0 ? trail : trail.slice(i);
}

function slingshotPower(dist, size) {
  const ref = size > 0 ? size * SLINGSHOT_REF_RATIO : 0;
  if (!(ref > 0) || !(dist > 0) || !Number.isFinite(dist)) return 0;
  return dist / ref;
}

function pullAngle(pullX, pullY) {
  return (Math.atan2(pullY, -pullX) * 180) / Math.PI;
}

function slingshotVelocity(angleDeg, power, throwPower = DEFAULT_THROW_POWER) {
  const speed = THROW_SPEED_ANCHOR * Math.max(0, power) * Math.max(0, throwPower);
  if (speed === 0) return { vx: 0, vy: 0 };
  const rad = (angleDeg * Math.PI) / 180;
  return { vx: Math.cos(rad) * speed, vy: -Math.sin(rad) * speed };
}

function estimateReleaseVelocity(trail, now, physics = DEFAULT_PHYSICS) {
  if (!trail.length) return null;
  const last = trail[trail.length - 1];
  if (now - last.t > RELEASE_STALE_MS) return null;
  const win = trail.filter((s) => now - s.t <= RELEASE_WINDOW_MS);
  if (win.length < 2) return null;
  const t0 = win[0].t, x0 = win[0].x, y0 = win[0].y;
  const t1 = win[win.length - 1].t, x1 = win[win.length - 1].x, y1 = win[win.length - 1].y;
  const spanMs = t1 - t0;
  if (spanMs < MIN_SPAN_MS) return null;
  const baseVx = ((x1 - x0) / spanMs) * 1000;
  const baseVy = ((y1 - y0) / spanMs) * 1000;
  const baseSpeed = Math.hypot(baseVx, baseVy);
  if (baseSpeed < 1e-6) return null;
  const segSpeeds = [];
  let px = x0, py = y0, pt = t0;
  for (const s of win.slice(1)) {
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
    (1 + Math.min(Math.max(accel, 0) / ACCEL_REF, 1) * ACCEL_GAIN_MAX);
  const speed = softClampSpeed(speedBeforeClamp) * physics.throwPower;
  if (speed < DEAD_ZONE_SPEED) return null;
  return { vx: (baseVx / baseSpeed) * speed, vy: (baseVy / baseSpeed) * speed };
}

function bodyPixelBox(x, y, size) {
  const h = (size * 9) / 16;
  return {
    left: x + (HIT_BOX.x0 / 640) * size,
    top: y + (HIT_BOX.y0 / 360) * h,
    right: x + (HIT_BOX.x1 / 640) * size,
    bottom: y + (HIT_BOX.y1 / 360) * h,
  };
}

function rectsOverlap(a, b) {
  return a.left < b.right && a.right > b.left && a.top < b.bottom && a.bottom > b.top;
}

function collidePet(fly, hit) {
  const hf = (fly.size * 9) / 16 / 2;
  const hh = (hit.size * 9) / 16 / 2;
  const cx = hit.x + hit.size / 2 - (fly.x + fly.size / 2);
  const cy = hit.y + hh - (fly.y + hf);
  const dist = Math.hypot(cx, cy);
  if (dist < 1e-6) return null;
  const nx = cx / dist;
  const ny = cy / dist;
  const vrel = (fly.vx - hit.vx) * nx + (fly.vy - hit.vy) * ny;
  if (vrel <= 0) return null;
  const e = PET_BOUNCE_E;
  const m1 = fly.size * fly.size;
  const m2 = hit.size * hit.size;
  const v1n = fly.vx * nx + fly.vy * ny;
  const v2n = hit.vx * nx + hit.vy * ny;
  const v1n2 = ((m1 - e * m2) * v1n + (1 + e) * m2 * v2n) / (m1 + m2);
  const v2n2 = ((m2 - e * m1) * v2n + (1 + e) * m1 * v1n) / (m1 + m2);
  return {
    fvx: fly.vx - v1n * nx + v1n2 * nx,
    fvy: fly.vy - v1n * ny + v1n2 * ny,
    hvx: hit.vx - v2n * nx + v2n2 * nx,
    hvy: hit.vy - v2n * ny + v2n2 * ny,
    impactSpeed: vrel,
  };
}

function overlapPush(a, b) {
  const ox = Math.min(a.right, b.right) - Math.max(a.left, b.left);
  const oy = Math.min(a.bottom, b.bottom) - Math.max(a.top, b.top);
  if (ox <= 0 || oy <= 0) return null;
  const alongX = ox <= oy;
  const sign = alongX
    ? (a.left + a.right) / 2 >= (b.left + b.right) / 2 ? 1 : -1
    : (a.top + a.bottom) / 2 >= (b.top + b.bottom) / 2 ? 1 : -1;
  return alongX ? { dx: (sign * ox) / 2, dy: 0 } : { dx: 0, dy: (sign * oy) / 2 };
}

function flightTiltDeg(vx, vy) {
  if (vx === 0 && vy === 0) return 0;
  let deg = (Math.atan2(vy, vx) * 180) / Math.PI + 90;
  while (deg > 180) deg -= 360;
  while (deg <= -180) deg += 360;
  // Clamp subtle aesthetic lean if moving slowly; full tumble when flying fast!
  return deg;
}

function easeTiltDeg(current, target, dt) {
  const alpha = 1 - Math.exp(-TILT_RECOVER_HZ * Math.max(0, dt));
  const next = current + (target - current) * alpha;
  return Math.abs(next - target) < 0.05 ? target : next;
}

module.exports = {
  DEFAULT_PHYSICS,
  HIT_BOX,
  SQ_DURATION_MS,
  SQ_SQUASH,
  springStep,
  softClampSpeed,
  landingSquash,
  squashScale,
  throwBoundsIn,
  throwFrame,
  trimTrail,
  slingshotPower,
  pullAngle,
  slingshotVelocity,
  estimateReleaseVelocity,
  bodyPixelBox,
  rectsOverlap,
  collidePet,
  overlapPush,
  flightTiltDeg,
  easeTiltDeg,
};
