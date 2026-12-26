#!/usr/bin/env node
'use strict';

/**
 * HakimiPet Pro v4.1 — Physics & Sound Stress Test Suite
 * Verifies:
 *   1. UMD dual-environment export (Node module.exports + Browser window.HakimiPhysics & window.HakimiSound)
 *   2. 3 physics presets (classic >= 5 bounces, pinball >= 15 bounces, space longer airtime & multi-bounce)
 *   3. Zero mid-air stall, zero NaN/Infinity, zero boundary tunneling
 *   4. High-power spring drag stability & convergence over 500 frames
 *   5. Per-pack custom hitBox support & two-pet elastic momentum conservation
 *   6. Slingshot, release velocity, squash, tilt, and adversarial NaN/Infinity resilience
 *   7. Web Audio sound engine volume cap (<= 0.22), throttling (>= 65ms bounce), and toggle behavior
 */

const assert = require('assert');
const fs = require('fs');
const path = require('path');
const vm = require('vm');

const P = require('../src/physics');

let passed = 0;
let failed = 0;

function test(name, fn) {
  try {
    fn();
    passed += 1;
    console.log(`  [PASS] ${name}`);
  } catch (err) {
    failed += 1;
    console.error(`  [FAIL] ${name}`);
    console.error('        ', err && err.stack ? err.stack : err);
  }
}

function assertAllFinite(obj, label) {
  for (const [k, v] of Object.entries(obj)) {
    if (typeof v === 'number') {
      assert(Number.isFinite(v), `${label}.${k} must be finite, got ${v}`);
    }
  }
}

function simulateThrow(presetId, { vx = 2100, vy = -1550, size = 340, maxSec = 30 } = {}) {
  const phys = P.getPhysicsPreset(presetId);
  const workArea = { x: 0, y: 0, width: 1920, height: 1080 };
  const sideAllow = Math.round(size * 0.25);
  const bounds = P.throwBoundsIn(workArea, size, sideAllow);

  let state = {
    x: (bounds.minX + bounds.maxX) * 0.35,
    y: bounds.maxY - 120,
    vx,
    vy,
  };

  const dt = 1 / 60;
  const maxFrames = Math.ceil(maxSec / dt);
  let bounceCount = 0;
  let floorBounces = 0;
  let wallBounces = 0;
  let ceilingBounces = 0;
  let airFrames = 0;
  let atRestFrame = -1;
  let prevOnEdge = { left: false, right: false, ceiling: false, floor: false };

  for (let frame = 0; frame < maxFrames; frame++) {
    const res = P.throwFrame(state, dt, bounds, phys);
    assertAllFinite({ x: res.x, y: res.y, vx: res.vx, vy: res.vy }, `${presetId}@f${frame}`);

    // Bounds guardrail (with ceilingBounce=true pet stays strictly inside [min, max])
    assert(res.x >= bounds.minX - 1e-6 && res.x <= bounds.maxX + 1e-6, `${presetId}: x out of bounds (${res.x})`);
    assert(res.y >= bounds.minY - 1e-6 && res.y <= bounds.maxY + 1e-6, `${presetId}: y out of bounds (${res.y})`);

    if (res.y < bounds.maxY - 2) {
      airFrames += 1;
    }

    // Count distinct rebound bounces (hit normal speed >= REST_NORMAL so sliding doesn't inflate count)
    if (res.bounced && res.hit && res.hit.speed >= P.REST_NORMAL) {
      const edge = res.hit.edge;
      if (!prevOnEdge[edge] || res.hit.speed >= 80) {
        bounceCount += 1;
        if (edge === 'floor') floorBounces += 1;
        else if (edge === 'ceiling') ceilingBounces += 1;
        else wallBounces += 1;
      }
    }

    prevOnEdge = {
      left: res.contacts.includes('left'),
      right: res.contacts.includes('right'),
      ceiling: res.contacts.includes('ceiling'),
      floor: res.contacts.includes('floor'),
    };

    // Never stall mid-air!
    if (res.atRest) {
      const touchingSurface = res.contacts.length > 0;
      const onFloor = res.y >= bounds.maxY - 1;
      assert(touchingSurface && onFloor, `${presetId}: stalled mid-air at frame ${frame} (y=${res.y}, maxY=${bounds.maxY})`);
      assert(Math.hypot(res.vx, res.vy) < P.REST_TANGENT + 1, `${presetId}: atRest with high speed`);
      atRestFrame = frame;
      state = { x: res.x, y: res.y, vx: res.vx, vy: res.vy };
      break;
    }

    state = { x: res.x, y: res.y, vx: res.vx, vy: res.vy };
  }

  return {
    presetId,
    bounceCount,
    floorBounces,
    wallBounces,
    ceilingBounces,
    airSec: airFrames * dt,
    totalSec: (atRestFrame >= 0 ? atRestFrame : maxFrames) * dt,
    settled: atRestFrame >= 0,
    finalState: state,
  };
}

console.log('=== HakimiPet Pro v4.1 Physics & Sound Stress Tests ===');

test('UMD exports complete API in Node & Browser global window', () => {
  const requiredFns = [
    'sanitizePhysics',
    'getPhysicsPreset',
    'springAdvance',
    'springStep',
    'softClampSpeed',
    'landingSquash',
    'squashScale',
    'resolveContact',
    'isRestingOnContacts',
    'throwBoundsIn',
    'throwSubsteps',
    'throwStep',
    'throwFrame',
    'trimTrail',
    'throwVelocity',
    'slingshotRefDist',
    'slingshotPower',
    'pullAngle',
    'slingshotVelocity',
    'estimateReleaseVelocity',
    'bodyPixelBox',
    'rectsOverlap',
    'collidePet',
    'overlapPush',
    'flightTiltDeg',
    'uprightTiltDeg',
    'easeTiltDeg',
    'petTransform',
    'impactAnimReady',
  ];
  for (const name of requiredFns) {
    assert.strictEqual(typeof P[name], 'function', `Missing Node export function: ${name}`);
  }
  assert(P.PHYSICS_PRESETS && P.PHYSICS_PRESETS.classic && P.PHYSICS_PRESETS.pinball && P.PHYSICS_PRESETS.space);
  assert.deepStrictEqual(P.DEFAULT_PHYSICS, P.PHYSICS_PRESETS.classic);

  // Load physics.js into simulated browser global (no module/exports)
  const physicsCode = fs.readFileSync(path.join(__dirname, '..', 'src', 'physics.js'), 'utf8');
  const browserWin = {};
  browserWin.window = browserWin;
  browserWin.globalThis = browserWin;
  vm.runInNewContext(physicsCode, browserWin);
  assert(browserWin.HakimiPhysics, 'window.HakimiPhysics not attached');
  for (const name of requiredFns) {
    assert.strictEqual(typeof browserWin.HakimiPhysics[name], 'function', `Missing browser export: ${name}`);
  }
  assert.deepStrictEqual(
    JSON.parse(JSON.stringify(browserWin.HakimiPhysics.PHYSICS_PRESETS.pinball)),
    JSON.parse(JSON.stringify(P.PHYSICS_PRESETS.pinball))
  );
});

let classicSim, pinballSim, spaceSim;

test('Preset "classic": full-screen throw bounces >= 5 times without mid-air stall', () => {
  classicSim = simulateThrow('classic', { vx: 2100, vy: -1550, maxSec: 25 });
  console.log(
    `         classic -> bounces=${classicSim.bounceCount} (floor=${classicSim.floorBounces}, wall=${classicSim.wallBounces}, ceil=${classicSim.ceilingBounces}), air=${classicSim.airSec.toFixed(2)}s, settled=${classicSim.settled}`
  );
  assert(classicSim.bounceCount >= 5, `Expected classic bounces >= 5, got ${classicSim.bounceCount}`);
  assert(classicSim.ceilingBounces >= 1, 'Expected classic high throw to bounce off ceiling');
  assert(classicSim.wallBounces >= 1, 'Expected classic throw to bounce off side walls');
  assert(classicSim.settled, 'Expected classic throw to eventually settle on floor');
});

test('Preset "pinball": super-elastic throw bounces >= 15 times cleanly', () => {
  pinballSim = simulateThrow('pinball', { vx: 2400, vy: -1800, maxSec: 40 });
  console.log(
    `         pinball -> bounces=${pinballSim.bounceCount} (floor=${pinballSim.floorBounces}, wall=${pinballSim.wallBounces}, ceil=${pinballSim.ceilingBounces}), air=${pinballSim.airSec.toFixed(2)}s, settled=${pinballSim.settled}`
  );
  assert(pinballSim.bounceCount >= 15, `Expected pinball bounces >= 15, got ${pinballSim.bounceCount}`);
  assert(pinballSim.ceilingBounces >= 2, 'Expected multiple ceiling bounces in pinball mode');
  assert(pinballSim.wallBounces >= 4, 'Expected multiple wall bounces in pinball mode');
});

test('Preset "space": low-gravity stays airborne significantly longer and bounces continuously', () => {
  spaceSim = simulateThrow('space', { vx: 1700, vy: -1100, maxSec: 45 });
  console.log(
    `         space   -> bounces=${spaceSim.bounceCount} (floor=${spaceSim.floorBounces}, wall=${spaceSim.wallBounces}, ceil=${spaceSim.ceilingBounces}), air=${spaceSim.airSec.toFixed(2)}s, settled=${spaceSim.settled}`
  );
  assert(spaceSim.bounceCount >= 6, `Expected space bounces >= 6, got ${spaceSim.bounceCount}`);
  assert(
    spaceSim.airSec > classicSim.airSec * 1.4,
    `Expected space airtime (${spaceSim.airSec.toFixed(2)}s) > 1.4x classic (${classicSim.airSec.toFixed(2)}s)`
  );
});

test('High-power spring drag converges stably over 500 frames (powers 1.15 / 1.45 / 3.0 / 5.0)', () => {
  for (const power of [1.15, 1.45, 3.0, 5.0]) {
    for (const dt of [1 / 60, 0.05]) {
      let x = 0;
      let v = 0;
      const target = 1200;
      for (let i = 0; i < 500; i++) {
        const next = P.springAdvance(x, v, target, dt, power);
        assertAllFinite(next, `spring(power=${power},dt=${dt})@f${i}`);
        assert(Math.abs(next.x) < 1e5, `Spring diverged at frame ${i}: x=${next.x}`);
        x = next.x;
        v = next.v;
      }
      assert(Math.abs(x - target) < 0.5, `Spring did not converge for power=${power}, dt=${dt}: err=${Math.abs(x - target)}`);
      assert(Math.abs(v) < 5, `Spring velocity not settled for power=${power}, dt=${dt}: v=${v}`);
    }
  }
});

test('Custom hitBox per character pack works in bodyPixelBox (hakimi vs dsh)', () => {
  const hakimiBox = P.bodyPixelBox(100, 200, 320);
  const dshHitBox = { x0: 200, y0: 50, x1: 440, y1: 335 };
  const dshBox = P.bodyPixelBox(100, 200, 320, dshHitBox);

  assert.strictEqual(hakimiBox.left, 100 + (210 / 640) * 320);
  assert.strictEqual(dshBox.left, 100 + (200 / 640) * 320);
  assert(dshBox.right - dshBox.left > hakimiBox.right - hakimiBox.left, 'dsh hitBox should produce wider pixel box');
  assert(dshBox.bottom - dshBox.top > hakimiBox.bottom - hakimiBox.top, 'dsh hitBox should produce taller pixel box');
});

test('Two-pet elastic collision preserves momentum & separates cleanly', () => {
  // Equal-size head-on collision
  const fly = { x: 100, y: 300, vx: 1000, vy: 0, size: 320 };
  const hit = { x: 240, y: 300, vx: 0, vy: 0, size: 320 };
  const res = P.collidePet(fly, hit);
  assert(res, 'Expected valid collision result');
  assertAllFinite(res, 'collidePet-headon');
  assert(res.hvx > 950, `Stationary pet should fly forward, got hvx=${res.hvx}`);
  assert(Math.abs(res.fvx) < 20, `Equal-mass flying pet should transfer almost all momentum, got fvx=${res.fvx}`);

  // Momentum conservation for unequal sizes (big fish 420 vs hakimi 300)
  const big = { x: 200, y: 200, vx: 900, vy: -300, size: 420 };
  const small = { x: 310, y: 240, vx: -200, vy: 150, size: 300 };
  const m1 = big.size * big.size;
  const m2 = small.size * small.size;
  const pxBefore = m1 * big.vx + m2 * small.vx;
  const pyBefore = m1 * big.vy + m2 * small.vy;

  const col = P.collidePet(big, small);
  assert(col, 'Expected oblique collision');
  assertAllFinite(col, 'collidePet-oblique');
  const pxAfter = m1 * col.fvx + m2 * col.hvx;
  const pyAfter = m1 * col.fvy + m2 * col.hvy;
  assert(Math.abs(pxAfter - pxBefore) < 1e-4, `X momentum mismatch: ${pxBefore} vs ${pxAfter}`);
  assert(Math.abs(pyAfter - pyBefore) < 1e-4, `Y momentum mismatch: ${pyBefore} vs ${pyAfter}`);

  // Already separating -> must return null
  const sep = P.collidePet(
    { ...big, vx: col.fvx, vy: col.fvy },
    { ...small, vx: col.hvx, vy: col.hvy }
  );
  assert.strictEqual(sep, null, 'Separating pets must not re-collide');

  // Overlap push moves box A away from box B
  const boxA = P.bodyPixelBox(100, 200, 320);
  const boxB = P.bodyPixelBox(150, 200, 320);
  assert(P.rectsOverlap(boxA, boxB));
  const push = P.overlapPush(boxA, boxB);
  assert(push && push.dx < 0 && push.dy === 0, `Expected negative dx push, got ${JSON.stringify(push)}`);
});

test('Release velocity, slingshot, squash, tilt & NaN/Infinity guards', () => {
  // Release velocity
  const now = 1000;
  const trail = [
    { t: 900, x: 100, y: 500 },
    { t: 940, x: 200, y: 420 },
    { t: 980, x: 340, y: 310 },
  ];
  const rel = P.estimateReleaseVelocity(trail, now, P.PHYSICS_PRESETS.classic);
  assert(rel && rel.vx > 0 && rel.vy < 0, `Expected up-right release velocity, got ${JSON.stringify(rel)}`);

  // Slingshot
  const pwr = P.slingshotPower(192, 320); // 320 * 0.6 = 192 => 1.0
  assert(Math.abs(pwr - 1.0) < 1e-6);
  const ang = P.pullAngle(-100, 100); // pulled down-left -> launches up-right (+45 deg)
  assert(Math.abs(ang - 45) < 1e-6);
  const sv = P.slingshotVelocity(ang, pwr, 1.15);
  assert(sv.vx > 0 && sv.vy < 0);

  // Squash range
  const softSq = P.landingSquash(100);
  const hardSq = P.landingSquash(2500);
  assert(softSq <= 0.8 && softSq >= P.SQ_MAX_SQUASH);
  assert(Math.abs(hardSq - P.SQ_MAX_SQUASH) < 1e-6);
  for (let u = 0; u <= 1.001; u += 0.1) {
    const s = P.squashScale(u, hardSq);
    assert(Number.isFinite(s) && s >= 0.4 && s <= 1.15);
  }

  // Shortest-angle tilt recovery across +/-180
  const eased = P.easeTiltDeg(175, -175, 0.05);
  assert(eased > 175 || eased <= -175, `Expected shortest wrap across 180 deg, got ${eased}`);
  assert.strictEqual(P.flightTiltDeg(0, -1000), 0); // straight up = upright 0 deg

  // Adversarial NaN / Infinity inputs never throw or produce NaN
  const badFrame = P.throwFrame({ x: NaN, y: Infinity, vx: -Infinity, vy: NaN }, NaN, { minX: 0, minY: 0, maxX: 1000, maxY: 800 }, { gravity: NaN, restitution: 99, groundFriction: -5, throwPower: -10 });
  assertAllFinite({ x: badFrame.x, y: badFrame.y, vx: badFrame.vx, vy: badFrame.vy }, 'adversarial-throwFrame');

  const badSpring = P.springAdvance(NaN, Infinity, 500, 0.016, NaN);
  assertAllFinite(badSpring, 'adversarial-springAdvance');
});

test('Web Audio sound.js exposes window.HakimiSound with <=0.22 gain cap & 65ms bounce throttle', () => {
  const soundCode = fs.readFileSync(path.join(__dirname, '..', 'src', 'sound.js'), 'utf8');
  let clockMs = 1000;
  const scheduledNodes = [];

  class MockParam {
    constructor(val = 0) {
      this.value = val;
      this.events = [];
    }
    setValueAtTime(v, t) { this.value = v; this.events.push(['set', v, t]); }
    linearRampToValueAtTime(v, t) { this.value = v; this.events.push(['lin', v, t]); }
    exponentialRampToValueAtTime(v, t) { this.value = v; this.events.push(['exp', v, t]); }
    setTargetAtTime(v, t) { this.value = v; this.events.push(['tgt', v, t]); }
  }
  class MockNode {
    connect() {}
    start() { scheduledNodes.push(this); }
    stop() {}
  }
  let createdMasterGain = null;
  class MockAudioContext {
    constructor() {
      this.state = 'running';
      this.currentTime = 1.0;
      this.sampleRate = 44100;
      this.destination = new MockNode();
    }
    resume() { this.state = 'running'; return Promise.resolve(); }
    createGain() {
      const n = new MockNode();
      n.gain = new MockParam(1);
      if (!createdMasterGain) createdMasterGain = n;
      return n;
    }
    createDynamicsCompressor() {
      const n = new MockNode();
      n.threshold = new MockParam();
      n.knee = new MockParam();
      n.ratio = new MockParam();
      n.attack = new MockParam();
      n.release = new MockParam();
      return n;
    }
    createOscillator() {
      const n = new MockNode();
      n.type = 'sine';
      n.frequency = new MockParam(440);
      return n;
    }
    createBiquadFilter() {
      const n = new MockNode();
      n.type = 'bandpass';
      n.frequency = new MockParam(1000);
      n.Q = new MockParam(1);
      return n;
    }
    createBuffer(ch, len, sr) {
      const arr = new Float32Array(len);
      return { sampleRate: sr, getChannelData: () => arr };
    }
    createBufferSource() {
      const n = new MockNode();
      n.buffer = null;
      return n;
    }
  }

  const timers = [];
  const advanceClock = (ms) => {
    clockMs += ms;
    for (let i = timers.length - 1; i >= 0; i--) {
      if (timers[i].at <= clockMs) {
        const fn = timers[i].fn;
        timers.splice(i, 1);
        fn();
      }
    }
  };

  const win = {
    AudioContext: MockAudioContext,
    performance: { now: () => clockMs },
    addEventListener: () => {},
    removeEventListener: () => {},
    setTimeout: (fn, delay) => {
      timers.push({ fn, at: clockMs + (delay || 0) });
      return timers.length;
    },
  };
  win.window = win;
  win.globalThis = win;

  vm.runInNewContext(soundCode, win);
  const S = win.HakimiSound;
  assert(S, 'window.HakimiSound not attached');
  assert(S.MAX_MASTER_VOLUME <= 0.22, `MAX_MASTER_VOLUME must be <= 0.22, got ${S.MAX_MASTER_VOLUME}`);

  // Slow floor sliding (<120 px/s) should be silently ignored
  assert.strictEqual(S.playBounce(80), false);

  // Normal bounce plays and enforces 65ms cooldown
  assert.strictEqual(S.playBounce(900), true);
  assert(createdMasterGain && createdMasterGain.gain.value <= 0.22, 'Master gain exceeded 0.22');
  advanceClock(30);
  assert.strictEqual(S.playBounce(900), false, 'Bounce within 65ms should be throttled');
  advanceClock(40);
  assert.strictEqual(S.playBounce(900), true, 'Bounce after >=65ms should succeed');

  // Force volume cap test
  S.setMasterVolume(1.0);
  assert(createdMasterGain.gain.value <= 0.22, 'setMasterVolume(1.0) must clamp to <= 0.22');

  // Release previous bounce voices and test all 6 cues
  advanceClock(200);
  assert.strictEqual(S.playCrunch(), true);
  assert.strictEqual(S.playWandBell(), true);
  assert.strictEqual(S.playBallPop(), true);
  assert.strictEqual(S.playCollide(850), true);
  assert.strictEqual(S.playPetHappy(), true);
  assert(scheduledNodes.length >= 10, 'Expected synthesized audio nodes to schedule');

  // Disabled state mutes all cues
  S.setEnabled(false);
  advanceClock(500);
  assert.strictEqual(S.playBounce(1200), false);
  assert.strictEqual(S.playCrunch(), false);
  assert.strictEqual(S.playPetHappy(), false);
});

console.log(`\nSummary: ${passed} passed, ${failed} failed.`);
if (failed > 0) {
  process.exit(1);
}
