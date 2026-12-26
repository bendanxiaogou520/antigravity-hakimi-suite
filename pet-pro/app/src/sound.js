/**
 * HakimiPet Pro v4.1 — Soft Procedural Web Audio Sound Engine
 * Zero external audio assets; synthesizes soft, non-intrusive tactile cues
 * via Web Audio API with automatic user-gesture unlock, soft gain cap (<= 0.22),
 * per-sound throttling, and dynamics compression to prevent clipping.
 *
 * Exposes window.HakimiSound (and module.exports in Node/CommonJS).
 */

(function (root, factory) {
  'use strict';
  const api = factory(root);
  if (typeof module === 'object' && module.exports) {
    module.exports = api;
  }
  if (typeof root !== 'undefined' && root) {
    root.HakimiSound = api;
  }
})(typeof globalThis !== 'undefined' ? globalThis : typeof window !== 'undefined' ? window : this, function (root) {
  'use strict';

  const MAX_MASTER_VOLUME = 0.22;
  const DEFAULT_MASTER_VOLUME = 0.20;
  const MIN_BOUNCE_SPEED = 120; // Ignore floor sliding micro-contacts
  const MAX_ACTIVE_VOICES = 6;

  const COOLDOWN_MS = {
    bounce: 65,
    crunch: 180,
    wandBell: 120,
    ballPop: 90,
    collide: 110,
    petHappy: 220,
  };

  let enabled = true;
  let masterVolume = DEFAULT_MASTER_VOLUME;
  let audioCtx = null;
  let masterGain = null;
  let noiseBuffer = null;
  let activeVoices = 0;
  let unlockBound = false;

  const lastPlayedAt = {
    bounce: 0,
    crunch: 0,
    wandBell: 0,
    ballPop: 0,
    collide: 0,
    petHappy: 0,
  };

  function nowMs() {
    if (typeof performance !== 'undefined' && typeof performance.now === 'function') {
      return performance.now();
    }
    return Date.now();
  }

  function clamp(v, min, max) {
    return v < min ? min : v > max ? max : v;
  }

  function getAudioContextCtor() {
    if (!root) return null;
    return root.AudioContext || root.webkitAudioContext || null;
  }

  function ensureContext() {
    const Ctor = getAudioContextCtor();
    if (!Ctor) return null;
    if (!audioCtx) {
      try {
        audioCtx = new Ctor();
        const compressor = audioCtx.createDynamicsCompressor();
        compressor.threshold.setValueAtTime(-16, audioCtx.currentTime);
        compressor.knee.setValueAtTime(18, audioCtx.currentTime);
        compressor.ratio.setValueAtTime(4, audioCtx.currentTime);
        compressor.attack.setValueAtTime(0.004, audioCtx.currentTime);
        compressor.release.setValueAtTime(0.08, audioCtx.currentTime);

        masterGain = audioCtx.createGain();
        masterGain.gain.setValueAtTime(masterVolume, audioCtx.currentTime);
        masterGain.connect(compressor);
        compressor.connect(audioCtx.destination);
      } catch (_) {
        audioCtx = null;
        masterGain = null;
        return null;
      }
    }
    return audioCtx;
  }

  function getNoiseBuffer(ctx) {
    if (noiseBuffer && noiseBuffer.sampleRate === ctx.sampleRate) return noiseBuffer;
    const len = Math.floor(ctx.sampleRate * 0.12);
    const buf = ctx.createBuffer(1, len, ctx.sampleRate);
    const data = buf.getChannelData(0);
    for (let i = 0; i < len; i++) {
      // Softened white noise with slight gentle envelope tail
      data[i] = (Math.random() * 2 - 1) * 0.85;
    }
    noiseBuffer = buf;
    return buf;
  }

  function unlock() {
    const ctx = ensureContext();
    if (!ctx) return false;
    if (ctx.state === 'suspended' && typeof ctx.resume === 'function') {
      try {
        const p = ctx.resume();
        if (p && typeof p.catch === 'function') p.catch(() => {});
      } catch (_) {}
    }
    return ctx.state === 'running';
  }

  function bindAutoUnlock() {
    if (unlockBound || !root || typeof root.addEventListener !== 'function') return;
    unlockBound = true;
    const onGesture = () => {
      unlock();
      if (audioCtx && audioCtx.state === 'running') {
        root.removeEventListener('pointerdown', onGesture, true);
        root.removeEventListener('mousedown', onGesture, true);
        root.removeEventListener('keydown', onGesture, true);
      }
    };
    root.addEventListener('pointerdown', onGesture, { capture: true, passive: true });
    root.addEventListener('mousedown', onGesture, { capture: true, passive: true });
    root.addEventListener('keydown', onGesture, { capture: true, passive: true });
  }

  bindAutoUnlock();

  function canTrigger(kind) {
    if (!enabled) return false;
    const now = nowMs();
    const minGap = COOLDOWN_MS[kind] || 65;
    if (now - (lastPlayedAt[kind] || 0) < minGap) return false;
    if (activeVoices >= MAX_ACTIVE_VOICES) return false;

    const ctx = ensureContext();
    if (!ctx || !masterGain) return false;
    if (ctx.state === 'suspended') {
      // Attempt silent resume; skip sound if browser hasn't unlocked yet
      unlock();
      if (ctx.state !== 'running') return false;
    }

    lastPlayedAt[kind] = now;
    return true;
  }

  function trackVoice(durationSec) {
    activeVoices += 1;
    const releaseMs = Math.max(40, Math.ceil(durationSec * 1000) + 25);
    setTimeout(() => {
      activeVoices = Math.max(0, activeVoices - 1);
    }, releaseMs);
  }

  function setEnabled(bool) {
    enabled = Boolean(bool);
    if (enabled) unlock();
  }

  function isEnabled() {
    return enabled;
  }

  function setMasterVolume(vol) {
    const v = typeof vol === 'number' && Number.isFinite(vol) ? vol : DEFAULT_MASTER_VOLUME;
    masterVolume = clamp(v, 0, MAX_MASTER_VOLUME);
    if (masterGain && audioCtx) {
      try {
        masterGain.gain.setTargetAtTime(masterVolume, audioCtx.currentTime, 0.015);
      } catch (_) {}
    }
  }

  /**
   * Soft rubbery Q-bounce thump; pitch & volume scale smoothly with impactSpeed.
   * Throttled at >= 65ms; ignores slow sliding (< 120 px/s).
   */
  function playBounce(impactSpeed = 600) {
    const spd = Math.abs(typeof impactSpeed === 'number' && Number.isFinite(impactSpeed) ? impactSpeed : 600);
    if (spd < MIN_BOUNCE_SPEED) return false;
    if (!canTrigger('bounce')) return false;

    const ctx = audioCtx;
    const t0 = ctx.currentTime;
    const intensity = clamp((spd - MIN_BOUNCE_SPEED) / 1400, 0, 1);
    const jitter = 0.96 + Math.random() * 0.08;

    // Warm rounded rubber thump (sine pitch drop + gentle harmonic)
    const osc = ctx.createOscillator();
    const bodyGain = ctx.createGain();
    osc.type = 'sine';

    const startHz = (145 + intensity * 95) * jitter;
    const lowHz = (76 + intensity * 24) * jitter;
    const endHz = (108 + intensity * 38) * jitter;
    const peakGain = 0.28 + intensity * 0.52; // Scaled by masterGain (<= 0.22) => <= 0.176 effective

    osc.frequency.setValueAtTime(startHz, t0);
    osc.frequency.exponentialRampToValueAtTime(lowHz, t0 + 0.048);
    osc.frequency.exponentialRampToValueAtTime(endHz, t0 + 0.105);

    bodyGain.gain.setValueAtTime(0.0001, t0);
    bodyGain.gain.linearRampToValueAtTime(peakGain, t0 + 0.008);
    bodyGain.gain.exponentialRampToValueAtTime(0.0001, t0 + 0.115);

    osc.connect(bodyGain);
    bodyGain.connect(masterGain);

    osc.start(t0);
    osc.stop(t0 + 0.125);
    trackVoice(0.125);
    return true;
  }

  /**
   * Cute double-crunch dried fish nibble (two crisp filtered noise bursts + tiny woody click).
   */
  function playCrunch() {
    if (!canTrigger('crunch')) return false;

    const ctx = audioCtx;
    const t0 = ctx.currentTime;
    const buf = getNoiseBuffer(ctx);
    const offsets = [0, 0.095];

    offsets.forEach((off, idx) => {
      const start = t0 + off;
      const src = ctx.createBufferSource();
      src.buffer = buf;

      const bp = ctx.createBiquadFilter();
      bp.type = 'bandpass';
      bp.frequency.setValueAtTime(idx === 0 ? 2350 : 2850, start);
      bp.Q.setValueAtTime(2.1, start);

      const nGain = ctx.createGain();
      nGain.gain.setValueAtTime(0.0001, start);
      nGain.gain.linearRampToValueAtTime(0.55, start + 0.007);
      nGain.gain.exponentialRampToValueAtTime(0.0001, start + 0.068);

      src.connect(bp);
      bp.connect(nGain);
      nGain.connect(masterGain);
      src.start(start);
      src.stop(start + 0.075);

      // Tiny crisp pop accent
      const osc = ctx.createOscillator();
      const oGain = ctx.createGain();
      osc.type = 'triangle';
      osc.frequency.setValueAtTime(idx === 0 ? 780 : 920, start);
      osc.frequency.exponentialRampToValueAtTime(340, start + 0.032);
      oGain.gain.setValueAtTime(0.0001, start);
      oGain.gain.linearRampToValueAtTime(0.24, start + 0.004);
      oGain.gain.exponentialRampToValueAtTime(0.0001, start + 0.038);
      osc.connect(oGain);
      oGain.connect(masterGain);
      osc.start(start);
      osc.stop(start + 0.045);
    });

    trackVoice(0.19);
    return true;
  }

  /**
   * Delicate sparkling cat-wand bell chime (soft dual-harmonic sine shimmer).
   */
  function playWandBell() {
    if (!canTrigger('wandBell')) return false;

    const ctx = audioCtx;
    const t0 = ctx.currentTime;
    const jitter = 0.97 + Math.random() * 0.06;
    const freqs = [1567.98 * jitter, 2349.32 * jitter]; // G6 + D7 shimmer

    freqs.forEach((f, idx) => {
      const osc = ctx.createOscillator();
      const gain = ctx.createGain();
      osc.type = 'sine';
      osc.frequency.setValueAtTime(f, t0);

      const amp = idx === 0 ? 0.34 : 0.16;
      const dur = idx === 0 ? 0.24 : 0.17;
      gain.gain.setValueAtTime(0.0001, t0);
      gain.gain.linearRampToValueAtTime(amp, t0 + 0.006);
      gain.gain.exponentialRampToValueAtTime(0.0001, t0 + dur);

      osc.connect(gain);
      gain.connect(masterGain);
      osc.start(t0);
      osc.stop(t0 + dur + 0.015);
    });

    trackVoice(0.26);
    return true;
  }

  /**
   * Lively bouncy toy-ball pop (quick upward sine chirp + soft tap).
   */
  function playBallPop() {
    if (!canTrigger('ballPop')) return false;

    const ctx = audioCtx;
    const t0 = ctx.currentTime;
    const jitter = 0.95 + Math.random() * 0.1;

    const osc = ctx.createOscillator();
    const gain = ctx.createGain();
    osc.type = 'sine';
    osc.frequency.setValueAtTime(240 * jitter, t0);
    osc.frequency.exponentialRampToValueAtTime(560 * jitter, t0 + 0.052);
    osc.frequency.exponentialRampToValueAtTime(420 * jitter, t0 + 0.088);

    gain.gain.setValueAtTime(0.0001, t0);
    gain.gain.linearRampToValueAtTime(0.62, t0 + 0.007);
    gain.gain.exponentialRampToValueAtTime(0.0001, t0 + 0.095);

    osc.connect(gain);
    gain.connect(masterGain);
    osc.start(t0);
    osc.stop(t0 + 0.105);
    trackVoice(0.11);
    return true;
  }

  /**
   * Playful bumper-car elastic "boing" when two pets collide.
   */
  function playCollide(impactSpeed = 700) {
    if (!canTrigger('collide')) return false;

    const ctx = audioCtx;
    const t0 = ctx.currentTime;
    const spd = Math.abs(typeof impactSpeed === 'number' && Number.isFinite(impactSpeed) ? impactSpeed : 700);
    const intensity = clamp((spd - 150) / 1400, 0, 1);

    const osc = ctx.createOscillator();
    const lfo = ctx.createOscillator();
    const lfoGain = ctx.createGain();
    const gain = ctx.createGain();

    osc.type = 'triangle';
    const baseHz = 185 + intensity * 65;
    const peakHz = 360 + intensity * 130;
    osc.frequency.setValueAtTime(baseHz, t0);
    osc.frequency.exponentialRampToValueAtTime(peakHz, t0 + 0.085);
    osc.frequency.exponentialRampToValueAtTime(baseHz * 1.18, t0 + 0.19);

    // Subtle cartoon spring wobble
    lfo.type = 'sine';
    lfo.frequency.setValueAtTime(26, t0);
    lfoGain.gain.setValueAtTime(18 + intensity * 14, t0);
    lfo.connect(lfoGain);
    lfoGain.connect(osc.frequency);

    const amp = 0.36 + intensity * 0.44;
    gain.gain.setValueAtTime(0.0001, t0);
    gain.gain.linearRampToValueAtTime(amp, t0 + 0.009);
    gain.gain.exponentialRampToValueAtTime(0.0001, t0 + 0.21);

    osc.connect(gain);
    gain.connect(masterGain);

    lfo.start(t0);
    osc.start(t0);
    lfo.stop(t0 + 0.22);
    osc.stop(t0 + 0.22);
    trackVoice(0.22);
    return true;
  }

  /**
   * Warm gentle chord chime when petting head / happy reaction.
   */
  function playPetHappy() {
    if (!canTrigger('petHappy')) return false;

    const ctx = audioCtx;
    const t0 = ctx.currentTime;
    const notes = [523.25, 659.25, 783.99]; // C5 - E5 - G5 warm gentle triad

    notes.forEach((freq, idx) => {
      const start = t0 + idx * 0.048;
      const osc = ctx.createOscillator();
      const gain = ctx.createGain();
      osc.type = 'sine';
      osc.frequency.setValueAtTime(freq, start);

      gain.gain.setValueAtTime(0.0001, start);
      gain.gain.linearRampToValueAtTime(0.26 - idx * 0.03, start + 0.014);
      gain.gain.exponentialRampToValueAtTime(0.0001, start + 0.24);

      osc.connect(gain);
      gain.connect(masterGain);
      osc.start(start);
      osc.stop(start + 0.25);
    });

    trackVoice(0.35);
    return true;
  }

  return {
    MAX_MASTER_VOLUME,
    setEnabled,
    isEnabled,
    setMasterVolume,
    unlock,
    playBounce,
    playCrunch,
    playWandBell,
    playBallPop,
    playCollide,
    playPetHappy,
  };
});
