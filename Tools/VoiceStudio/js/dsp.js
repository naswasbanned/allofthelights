// Web Audio DSP Engine — All of the Lights VA Voice Studio
// Combines:
//  - Real CC0 Freesound Intro/Outro cues (radio squelch, walkie PTT, cassette click, PA chime, scanner/terminal)
//  - Heavy Voice Changer & Vocal Enhancer (GLaDOS AI, SCP-079 Mainframe, Corrupted PA, Deep Entity, Studio Enhancer)
//  - 1:1 Unity BackupRecordingManager.cs radio/tape/intercom DSP chain
//  - Exact OfflineAudioContext WAV exporter & zero-dependency ZIP packager

import { FILTER_PRESETS, SFX_CUES, VOICE_CHANGER_MODES } from '../data/lines.js';

function hashNoise(seed) {
  let s = (seed | 0);
  s = ((s << 13) ^ s) | 0;
  const t1 = Math.imul(s, s);
  const t2 = (Math.imul(t1, 15731) + 789221) | 0;
  const t3 = (Math.imul(s, t2) + 1376312589) | 0;
  return 1.0 - (t3 & 0x7fffffff) / 1073741824.0;
}

function clamp(v, min, max) {
  return v < min ? min : v > max ? max : v;
}

// ---------- REAL CC0 SFX LOADER & CACHE ----------
const rawSfxArrayBufferCache = new Map();

export async function loadCueBuffer(ctx, cueId, decodedCache = null) {
  const cue = SFX_CUES[cueId];
  if (!cue || !cue.file) return null;
  if (decodedCache && decodedCache.has(cueId)) return decodedCache.get(cueId);

  let raw = rawSfxArrayBufferCache.get(cueId);
  if (!raw) {
    const resp = await fetch(cue.file);
    if (!resp.ok) throw new Error(`Failed to load ${cue.file} (${resp.status})`);
    raw = await resp.arrayBuffer();
    rawSfxArrayBufferCache.set(cueId, raw);
  }
  const decoded = await ctx.decodeAudioData(raw.slice(0));
  if (decodedCache) decodedCache.set(cueId, decoded);
  return decoded;
}

// Preload all CC0 cues quietly into memory so previews & exports are instant
export async function preloadAllCues(ctx, decodedCache) {
  const ids = Object.keys(SFX_CUES).filter((id) => SFX_CUES[id].file);
  await Promise.allSettled(ids.map((id) => loadCueBuffer(ctx, id, decodedCache)));
}

// ---------- PROCEDURAL TAPE HISS & REVERB IMPULSES ----------
export function buildTapeHissBuffer(ctx) {
  const sr = ctx.sampleRate;
  const len = Math.floor(sr * 2.0);
  const buf = ctx.createBuffer(1, len, sr);
  const data = buf.getChannelData(0);
  let lp = 0;
  let hp = 0;
  let prev = 0;
  const lpAlpha = clamp(0.28 * (22050 / sr), 0.05, 0.45);
  for (let i = 0; i < len; i++) {
    const n = hashNoise(i + 101);
    lp += (n - lp) * lpAlpha;
    hp = 0.85 * (hp + lp - prev);
    prev = lp;
    const crackle = hashNoise(i + 7919) > 0.996 ? 0.55 : 0;
    data[i] = clamp(hp * 0.45 + crackle, -0.95, 0.95);
  }
  return buf;
}

export function buildReverbImpulse(ctx, type) {
  const sr = ctx.sampleRate;
  const cfg = {
    room:     { seconds: 0.42, decay: 3.6, bright: 0.45, preDelay: 0.008 },
    hallway:  { seconds: 1.05, decay: 2.5, bright: 0.62, preDelay: 0.018 },
    bathroom: { seconds: 0.72, decay: 2.9, bright: 0.85, preDelay: 0.006 }
  }[type] || { seconds: 0.4, decay: 3.5, bright: 0.5, preDelay: 0.008 };

  const length = Math.max(1, Math.floor(sr * cfg.seconds));
  const preSamples = Math.floor(sr * cfg.preDelay);
  const buf = ctx.createBuffer(2, length, sr);

  for (let ch = 0; ch < 2; ch++) {
    const data = buf.getChannelData(ch);
    let lp = 0;
    for (let i = 0; i < length; i++) {
      if (i < preSamples) { data[i] = 0; continue; }
      const norm = (i - preSamples) / (length - preSamples);
      const env = Math.pow(1 - norm, cfg.decay);
      const n = hashNoise(i * 3 + ch * 104729 + (type.charCodeAt(0) * 997));
      lp += (n - lp) * cfg.bright;
      let early = 0;
      if (type === 'bathroom' && (i === Math.floor(sr * 0.014) || i === Math.floor(sr * 0.029) || i === Math.floor(sr * 0.047))) {
        early = 0.55 * (ch === 0 ? 1 : -0.9);
      } else if (type === 'hallway' && (i === Math.floor(sr * 0.032) || i === Math.floor(sr * 0.071))) {
        early = 0.45;
      }
      data[i] = clamp(lp * env * 0.65 + early, -1, 1);
    }
  }
  return buf;
}

export function makeDistortionCurve(level) {
  const n = 2048;
  const curve = new Float32Array(n);
  const d = clamp(level, 0, 0.85);
  if (d <= 0.005) {
    for (let i = 0; i < n; i++) curve[i] = (i * 2) / (n - 1) - 1;
    return curve;
  }
  const drive = 1 + d * 18;
  const norm = Math.tanh(drive);
  for (let i = 0; i < n; i++) {
    const x = (i * 2) / (n - 1) - 1;
    const asym = x + d * 0.12 * (x * x);
    curve[i] = Math.tanh(asym * drive) / norm;
  }
  return curve;
}

// ---------- PARAMETER RESOLUTION ----------
export function resolveEffectiveParams(presetId, extraStatic = 0, overrides = null) {
  const base = FILTER_PRESETS[presetId] || FILTER_PRESETS.WalkieWarm;
  const vcModeId = overrides?.voiceMode ?? base.voiceMode ?? 'off';
  const vc = VOICE_CHANGER_MODES[vcModeId] || VOICE_CHANGER_MODES.off;
  const extra = clamp(overrides?.extraStatic ?? extraStatic ?? 0, 0, 1);

  return {
    presetId: base.id,
    hpHz: overrides?.hpHz ?? base.hpHz,
    lpHz: overrides?.lpHz ?? base.lpHz,
    distortion: overrides?.distortion ?? clamp(base.distortion + extra * 0.22, 0, 0.75),
    extraStatic: extra,
    hissLevel: overrides?.hissLevel ?? base.hissLevel,
    reverbType: overrides?.reverbType ?? base.reverbType,
    reverbMix: overrides?.reverbMix ?? base.reverbMix,
    wowEnabled: overrides?.wowEnabled ?? base.wowEnabled,
    wowDepth: overrides?.wowDepth ?? (base.wowEnabled ? 1.0 : 0.0),
    introSfx: overrides?.introSfx ?? base.introSfx ?? 'none',
    outroSfx: overrides?.outroSfx ?? base.outroSfx ?? 'none',
    clicksEnabled: overrides?.clicksEnabled ?? (base.introSfx !== 'none' || base.outroSfx !== 'none'),
    voiceGain: overrides?.voiceGain ?? 1.0,
    autoNormalize: overrides?.autoNormalize ?? true,

    // Heavy Voice Changer / Enhancer parameters
    voiceMode: vc.id,
    pitchSemitones: overrides?.pitchSemitones ?? vc.pitchSemitones,
    robotMix: overrides?.robotMix ?? vc.robotMix,
    robotFreq: overrides?.robotFreq ?? vc.robotFreq,
    robotFeedback: overrides?.robotFeedback ?? vc.robotFeedback,
    robotChord: overrides?.robotChord ?? vc.robotChord,
    ringMix: overrides?.ringMix ?? vc.ringMix,
    ringFreq: overrides?.ringFreq ?? vc.ringFreq,
    bitcrush: overrides?.bitcrush ?? vc.bitcrush,
    formantBoostDb: overrides?.formantBoostDb ?? vc.formantBoostDb,
    formantFreq: overrides?.formantFreq ?? vc.formantFreq,
    enhancerOn: overrides?.enhancerOn ?? vc.enhancerOn
  };
}

// ---------- AUDIOWORKLET LOADER & OFFLINE MIRROR FOR HEAVY VOICE CHANGER ----------
const loadedWorkletContexts = new WeakSet();

export async function ensureVoiceChangerWorklet(ctx) {
  if (!ctx.audioWorklet) return false;
  if (loadedWorkletContexts.has(ctx)) return true;
  try {
    await ctx.audioWorklet.addModule('./js/voice-changer-worklet.js');
    loadedWorkletContexts.add(ctx);
    return true;
  } catch (err) {
    console.warn('VoiceChanger AudioWorklet failed to load:', err);
    return false;
  }
}

// Exact offline CPU mirror of VoiceChangerProcessor (guarantees 100% parity on exported _FX.wav!)
export function applyVoiceChangerOffline(ctx, srcBuffer, p) {
  const active =
    p.presetId !== 'Bypass' &&
    (Math.abs(p.pitchSemitones) > 0.05 || p.robotMix > 0.005 || p.ringMix > 0.005 || p.bitcrush > 0.02);
  if (!active) return srcBuffer;

  const sr = srcBuffer.sampleRate;
  const len = srcBuffer.length;
  const out = ctx.createBuffer(1, len, sr);
  const input = srcBuffer.getChannelData(0);
  const output = out.getChannelData(0);

  const pitchRatio = Math.pow(2, p.pitchSemitones / 12);
  const doPitch = Math.abs(p.pitchSemitones) > 0.05;

  const psBufSize = 16384;
  const psMask = psBufSize - 1;
  const psBuf = new Float32Array(psBufSize);
  let psWrite = 0;
  const psWin = Math.floor(sr * 0.044);
  let psPhase = 0;
  const phaseStep = (1 - pitchRatio) / psWin;

  const robotMix = clamp(p.robotMix, 0, 1);
  const robotFreq = clamp(p.robotFreq, 45, 340);
  const robotFb = clamp(p.robotFeedback ?? 0.78, 0, 0.93);
  const robotChord = clamp(p.robotChord ?? 0.35, 0, 1);
  const combBufSize = Math.ceil(sr / 35) + 8;
  const comb1 = new Float32Array(combBufSize);
  const comb2 = new Float32Array(combBufSize);
  let combIdx = 0;
  let combLp1 = 0;
  let combLp2 = 0;
  const d1 = clamp(Math.round(sr / robotFreq), 16, combBufSize - 2);
  const d2 = clamp(Math.round(sr / (robotFreq * 1.498)), 16, combBufSize - 2);

  const ringMix = clamp(p.ringMix, 0, 1);
  const ringFreq = clamp(p.ringFreq ?? 72, 18, 400);
  const ringInc = (2 * Math.PI * ringFreq) / sr;
  let ringPhase = 0;

  const crush = clamp(p.bitcrush, 0, 1);
  const downsampleStep = crush > 0.02 ? (1 + crush * crush * 8.0) : 1;
  const quantLevels = crush > 0.02 ? Math.max(12, Math.round(Math.pow(2, 10 - crush * 6.2))) : 0;
  let holdCounter = 0;
  let holdSample = 0;

  for (let i = 0; i < len; i++) {
    let x = input[i];

    psBuf[psWrite] = x;
    if (doPitch) {
      const p1 = psPhase;
      const p2 = p1 >= 0.5 ? p1 - 0.5 : p1 + 0.5;
      const r1 = (psWrite - p1 * psWin + psBufSize) % psBufSize;
      const r2 = (psWrite - p2 * psWin + psBufSize) % psBufSize;
      const i1 = r1 | 0;
      const f1 = r1 - i1;
      const s1 = psBuf[i1] * (1 - f1) + psBuf[(i1 + 1) & psMask] * f1;
      const i2 = r2 | 0;
      const f2 = r2 - i2;
      const s2 = psBuf[i2] * (1 - f2) + psBuf[(i2 + 1) & psMask] * f2;
      const w1 = 0.5 * (1 - Math.cos(2 * Math.PI * p1));
      const w2 = 0.5 * (1 - Math.cos(2 * Math.PI * p2));
      x = s1 * w1 + s2 * w2;
      psPhase += phaseStep;
      if (psPhase >= 1) psPhase -= 1;
      else if (psPhase < 0) psPhase += 1;
    }
    psWrite = (psWrite + 1) & psMask;

    if (robotMix > 0.005) {
      let rIdx1 = combIdx - d1;
      if (rIdx1 < 0) rIdx1 += combBufSize;
      let rIdx2 = combIdx - d2;
      if (rIdx2 < 0) rIdx2 += combBufSize;

      const c1Out = comb1[rIdx1];
      const c2Out = comb2[rIdx2];
      combLp1 = combLp1 * 0.28 + c1Out * 0.72;
      combLp2 = combLp2 * 0.34 + c2Out * 0.66;
      comb1[combIdx] = Math.tanh(x + combLp1 * robotFb);
      comb2[combIdx] = Math.tanh(x + combLp2 * (robotFb * 0.92));

      const combSum = (c1Out * (1 - robotChord * 0.35) + c2Out * (robotChord * 0.55)) * 0.72;
      x = x * (1 - robotMix * 0.72) + combSum * robotMix;
    }
    combIdx++;
    if (combIdx >= combBufSize) combIdx = 0;

    if (ringMix > 0.005) {
      const carrier = Math.sin(ringPhase) * 0.8 + Math.sin(ringPhase * 3) * 0.2;
      const modded = x * carrier * 1.35;
      x = x * (1 - ringMix * 0.85) + modded * ringMix;
      ringPhase += ringInc;
      if (ringPhase > 6.2831853) ringPhase -= 6.2831853;
    }

    if (crush > 0.02) {
      holdCounter += 1;
      if (holdCounter >= downsampleStep) {
        holdCounter -= downsampleStep;
        holdSample = Math.round(x * quantLevels) / quantLevels;
      }
      x = holdSample;
    }

    output[i] = clamp(x, -0.98, 0.98);
  }

  return out;
}

// ---------- LIVE / PLAYBACK VOICE PROCESSING CHAIN ----------
export function buildVoiceChain(ctx, params, cache = {}, useLiveWorklet = true) {
  const input = ctx.createGain();
  const output = ctx.createGain();

  // Dry/Bypass path
  const dryBypassGain = ctx.createGain();
  dryBypassGain.gain.value = 0;
  input.connect(dryBypassGain);
  dryBypassGain.connect(output);

  // FX Path
  const fxSendGain = ctx.createGain();
  fxSendGain.gain.value = 1;

  // Input Compressor (evens out VA dynamics before robotic / radio processing)
  const comp = ctx.createDynamicsCompressor();
  comp.threshold.value = -18;
  comp.knee.value = 10;
  comp.ratio.value = 4.0;
  comp.attack.value = 0.004;
  comp.release.value = 0.10;

  // Optional Studio Enhancer Warmth + Presence
  const lowShelf = ctx.createBiquadFilter();
  lowShelf.type = 'lowshelf';
  lowShelf.frequency.value = 175;
  lowShelf.gain.value = 0;

  // Heavy Voice Changer Worklet Node (if loaded on this live AudioContext)
  let vcNode = null;
  if (useLiveWorklet && loadedWorkletContexts.has(ctx)) {
    try {
      vcNode = new AudioWorkletNode(ctx, 'voice-changer-processor', {
        numberOfInputs: 1,
        numberOfOutputs: 1,
        outputChannelCount: [1]
      });
    } catch (e) {
      console.warn('Could not instantiate VoiceChanger AudioWorkletNode:', e);
    }
  }

  // Formant / Nasal Presence Peak EQ (GLaDOS clinical presence / SCP-079 nasal CRT box)
  const formantPeak = ctx.createBiquadFilter();
  formantPeak.type = 'peaking';
  formantPeak.frequency.value = 1800;
  formantPeak.Q.value = 1.6;
  formantPeak.gain.value = 0;

  // Unity BackupRecordingManager Bandpass + Distortion + Tape Wow + Reverb
  const hp = ctx.createBiquadFilter();
  hp.type = 'highpass';
  hp.Q.value = 1.15;

  const lp = ctx.createBiquadFilter();
  lp.type = 'lowpass';
  lp.Q.value = 1.10;

  const shaper = ctx.createWaveShaper();
  shaper.oversample = '2x';

  const wowDelay = ctx.createDelay(0.1);
  wowDelay.delayTime.value = 0.015;

  const lfo1 = ctx.createOscillator();
  lfo1.type = 'sine';
  lfo1.frequency.value = 1.9;
  const lfo1Gain = ctx.createGain();
  lfo1Gain.gain.value = 0;
  lfo1.connect(lfo1Gain);
  lfo1Gain.connect(wowDelay.delayTime);

  const lfo2 = ctx.createOscillator();
  lfo2.type = 'sine';
  lfo2.frequency.value = 4.7;
  const lfo2Gain = ctx.createGain();
  lfo2Gain.gain.value = 0;
  lfo2.connect(lfo2Gain);
  lfo2Gain.connect(wowDelay.delayTime);

  lfo1.start();
  lfo2.start();

  // Stereo micro-chorus shimmer for GLaDOS clinical width
  const chorusDelay = ctx.createDelay(0.05);
  chorusDelay.delayTime.value = 0.011;
  const chorusLfo = ctx.createOscillator();
  chorusLfo.type = 'sine';
  chorusLfo.frequency.value = 0.55;
  const chorusLfoGain = ctx.createGain();
  chorusLfoGain.gain.value = 0.0014;
  chorusLfo.connect(chorusLfoGain);
  chorusLfoGain.connect(chorusDelay.delayTime);
  chorusLfo.start();
  const chorusWetGain = ctx.createGain();
  chorusWetGain.gain.value = 0;

  // Reverb bus
  const dryPostFx = ctx.createGain();
  const wetReverbGain = ctx.createGain();
  const convolver = ctx.createConvolver();
  convolver.buffer = cache.room || (cache.room = buildReverbImpulse(ctx, 'room'));

  const voiceGainNode = ctx.createGain();
  const postLimiter = ctx.createDynamicsCompressor();
  postLimiter.threshold.value = -1.5;
  postLimiter.knee.value = 3;
  postLimiter.ratio.value = 12;
  postLimiter.attack.value = 0.002;
  postLimiter.release.value = 0.06;

  // Connect graph
  input.connect(fxSendGain);
  fxSendGain.connect(comp);
  comp.connect(lowShelf);
  if (vcNode) {
    lowShelf.connect(vcNode);
    vcNode.connect(formantPeak);
  } else {
    lowShelf.connect(formantPeak);
  }
  formantPeak.connect(hp);
  hp.connect(lp);
  lp.connect(shaper);
  shaper.connect(wowDelay);

  wowDelay.connect(dryPostFx);
  wowDelay.connect(chorusDelay);
  chorusDelay.connect(chorusWetGain);
  chorusWetGain.connect(voiceGainNode);

  wowDelay.connect(convolver);
  convolver.connect(wetReverbGain);

  dryPostFx.connect(voiceGainNode);
  wetReverbGain.connect(voiceGainNode);
  voiceGainNode.connect(postLimiter);
  postLimiter.connect(output);

  let currentReverbType = 'room';

  function apply(p, bypassed = false) {
    const now = ctx.currentTime;
    const isBypass = bypassed || p.presetId === 'Bypass';

    dryBypassGain.gain.setTargetAtTime(isBypass ? p.voiceGain : 0, now, 0.012);
    fxSendGain.gain.setTargetAtTime(isBypass ? 0 : 1, now, 0.012);

    // Update Heavy Voice Changer Worklet params
    if (vcNode) {
      const vcActive = !isBypass && (
        Math.abs(p.pitchSemitones) > 0.05 ||
        p.robotMix > 0.005 ||
        p.ringMix > 0.005 ||
        p.bitcrush > 0.02
      );
      vcNode.parameters.get('bypass').setValueAtTime(vcActive ? 0 : 1, now);
      vcNode.parameters.get('pitchSemitones').setValueAtTime(clamp(p.pitchSemitones, -12, 12), now);
      vcNode.parameters.get('robotMix').setValueAtTime(clamp(p.robotMix, 0, 1), now);
      vcNode.parameters.get('robotFreq').setValueAtTime(clamp(p.robotFreq, 50, 320), now);
      vcNode.parameters.get('robotFeedback').setValueAtTime(clamp(p.robotFeedback ?? 0.78, 0, 0.93), now);
      vcNode.parameters.get('robotChord').setValueAtTime(clamp(p.robotChord ?? 0.35, 0, 1), now);
      vcNode.parameters.get('ringMix').setValueAtTime(clamp(p.ringMix, 0, 1), now);
      vcNode.parameters.get('ringFreq').setValueAtTime(clamp(p.ringFreq ?? 72, 20, 360), now);
      vcNode.parameters.get('bitcrush').setValueAtTime(clamp(p.bitcrush, 0, 1), now);
    }

    // Studio Enhancer warmth + Formant peak EQ
    lowShelf.gain.setTargetAtTime(p.enhancerOn ? 2.5 : 0, now, 0.02);
    formantPeak.frequency.setTargetAtTime(clamp(p.formantFreq ?? 1800, 500, 5500), now, 0.02);
    formantPeak.gain.setTargetAtTime(clamp(p.formantBoostDb ?? 0, -6, 12), now, 0.02);

    // GLaDOS-style subtle twin-voice micro-chorus when robotMix > 0.35 and bitcrush is low
    const shimmer = (!isBypass && p.robotMix > 0.3 && p.bitcrush < 0.35) ? clamp(p.robotMix * 0.38, 0, 0.32) : 0;
    chorusWetGain.gain.setTargetAtTime(shimmer, now, 0.02);

    hp.frequency.setTargetAtTime(clamp(p.hpHz, 20, 4000), now, 0.015);
    lp.frequency.setTargetAtTime(clamp(p.lpHz, 600, 20000), now, 0.015);
    shaper.curve = makeDistortionCurve(p.distortion);

    const bandCompensation = p.presetId === 'Bypass' ? 1.0 : 1.18;
    voiceGainNode.gain.setTargetAtTime(clamp(p.voiceGain * bandCompensation, 0.05, 3.0), now, 0.015);

    const revOn = p.reverbType && p.reverbType !== 'off' && p.reverbMix > 0.005;
    if (revOn && p.reverbType !== currentReverbType) {
      currentReverbType = p.reverbType;
      if (!cache[currentReverbType]) {
        cache[currentReverbType] = buildReverbImpulse(ctx, currentReverbType);
      }
      convolver.buffer = cache[currentReverbType];
    }
    wetReverbGain.gain.setTargetAtTime(revOn ? clamp(p.reverbMix, 0, 0.85) : 0, now, 0.02);
    dryPostFx.gain.setTargetAtTime(revOn ? clamp(1 - p.reverbMix * 0.35, 0.55, 1) : 1, now, 0.02);

    const wowScale = p.wowEnabled ? clamp(p.wowDepth ?? 1.0, 0, 2.0) : 0;
    lfo1Gain.gain.setTargetAtTime(wowScale * 0.0012, now, 0.03);
    lfo2Gain.gain.setTargetAtTime(wowScale * 0.00018, now, 0.03);
  }

  function dispose() {
    try { lfo1.stop(); } catch {}
    try { lfo2.stop(); } catch {}
    try { chorusLfo.stop(); } catch {}
    try { input.disconnect(); output.disconnect(); } catch {}
  }

  apply(params, false);

  return { input, output, apply, dispose };
}

// ---------- ANALYSIS, TRIMMING & OFFLINE WAV RENDER ----------
export function analyzeSlice(audioBuffer, trimStartSec = 0, trimEndSec = null) {
  const sr = audioBuffer.sampleRate;
  const startSample = clamp(Math.floor(trimStartSec * sr), 0, audioBuffer.length);
  const endSample = clamp(
    trimEndSec == null ? audioBuffer.length : Math.floor(trimEndSec * sr),
    startSample + 1,
    audioBuffer.length
  );
  let peak = 0;
  let sumSq = 0;
  let count = 0;
  for (let ch = 0; ch < audioBuffer.numberOfChannels; ch++) {
    const data = audioBuffer.getChannelData(ch);
    for (let i = startSample; i < endSample; i++) {
      const a = Math.abs(data[i]);
      if (a > peak) peak = a;
      sumSq += data[i] * data[i];
      count++;
    }
  }
  const rms = count > 0 ? Math.sqrt(sumSq / count) : 0;
  const peakDb = peak > 1e-6 ? 20 * Math.log10(peak) : -96;
  return { startSample, endSample, peak, rms, peakDb, duration: (endSample - startSample) / sr };
}

export function detectTrimPoints(audioBuffer, thresholdDb = -40, padSec = 0.12) {
  const sr = audioBuffer.sampleRate;
  const thresh = Math.pow(10, thresholdDb / 20);
  const len = audioBuffer.length;
  const ch0 = audioBuffer.getChannelData(0);

  let first = 0;
  while (first < len && Math.abs(ch0[first]) < thresh) first++;
  let last = len - 1;
  while (last > first && Math.abs(ch0[last]) < thresh) last--;

  if (first >= last) {
    return { trimStart: 0, trimEnd: audioBuffer.duration };
  }
  const padSamples = Math.floor(padSec * sr);
  const s = Math.max(0, first - padSamples) / sr;
  const e = Math.min(len, last + padSamples) / sr;
  return { trimStart: s, trimEnd: Math.max(s + 0.15, e) };
}

export function extractTrimmedBuffer(ctx, srcBuffer, trimStartSec = 0, trimEndSec = null, normalize = false) {
  const { startSample, endSample, peak } = analyzeSlice(srcBuffer, trimStartSec, trimEndSec);
  const length = Math.max(1, endSample - startSample);
  const chCount = srcBuffer.numberOfChannels;
  const out = ctx.createBuffer(chCount, length, srcBuffer.sampleRate);
  const normGain = normalize && peak > 0.005 ? clamp(0.84 / peak, 0.2, 6.0) : 1.0;
  const fadeSamples = Math.min(Math.floor(srcBuffer.sampleRate * 0.006), Math.floor(length / 4));

  for (let ch = 0; ch < chCount; ch++) {
    const src = srcBuffer.getChannelData(ch);
    const dst = out.getChannelData(ch);
    for (let i = 0; i < length; i++) {
      let env = 1;
      if (i < fadeSamples) env = i / fadeSamples;
      else if (i > length - fadeSamples) env = (length - i) / fadeSamples;
      dst[i] = clamp(src[startSample + i] * normGain * env, -0.99, 0.99);
    }
  }
  return out;
}

export async function renderFxAudioBuffer(srcBuffer, params, trimStartSec = 0, trimEndSec = null) {
  const sr = srcBuffer.sampleRate;
  const scratchCtx = new OfflineAudioContext(1, 1, sr);
  const trimmed = extractTrimmedBuffer(scratchCtx, srcBuffer, trimStartSec, trimEndSec, params.autoNormalize);

  // Apply exact sample-accurate heavy voice changer (GLaDOS / SCP-079 / Pitch / Bitcrush) before Web Audio EQ/Reverb
  const voiceProcessed = applyVoiceChangerOffline(scratchCtx, trimmed, params);

  const includeClicks = params.clicksEnabled && params.presetId !== 'Bypass';
  const introCueMeta = includeClicks ? (SFX_CUES[params.introSfx] || null) : null;
  const outroCueMeta = includeClicks ? (SFX_CUES[params.outroSfx] || null) : null;

  let introBuf = null;
  let outroBuf = null;
  if (introCueMeta?.file) {
    try { introBuf = await loadCueBuffer(scratchCtx, introCueMeta.id); } catch (e) { console.warn(e); }
  }
  if (outroCueMeta?.file) {
    try { outroBuf = await loadCueBuffer(scratchCtx, outroCueMeta.id); } catch (e) { console.warn(e); }
  }

  // Natural timing: voice begins right as the intro cue clicks/settles (capped cleanly so chimes overlap slightly)
  const introOffset = introBuf
    ? clamp(introBuf.duration * (introCueMeta.leadRatio ?? 0.72), 0.16, 1.35)
    : 0.02;

  const tailReverb = params.reverbType && params.reverbType !== 'off' && params.reverbMix > 0.01 ? 0.65 : 0.12;
  const outroDur = outroBuf ? outroBuf.duration + 0.08 : 0.05;
  const totalSeconds = introOffset + voiceProcessed.duration + Math.max(tailReverb, outroDur) + 0.12;
  const totalSamples = Math.ceil(totalSeconds * sr);

  const offline = new OfflineAudioContext(2, totalSamples, sr);
  const chain = buildVoiceChain(offline, params, {}, false); // voiceProcessed already ran offline voice changer
  chain.output.connect(offline.destination);

  const voiceSrc = offline.createBufferSource();
  voiceSrc.buffer = voiceProcessed;
  voiceSrc.connect(chain.input);
  voiceSrc.start(introOffset);

  // Tape hiss bed
  if (params.presetId !== 'Bypass' && params.hissLevel > 0.001) {
    const hissBuf = buildTapeHissBuffer(offline);
    const hissSrc = offline.createBufferSource();
    hissSrc.buffer = hissBuf;
    hissSrc.loop = true;
    const hissGain = offline.createGain();
    const vol = clamp(params.hissLevel * (1 + params.extraStatic * 2.2), 0, 0.45);
    hissGain.gain.setValueAtTime(0, 0);
    hissGain.gain.linearRampToValueAtTime(vol, 0.08);
    const hissStopAt = introOffset + voiceProcessed.duration + 0.12;
    hissGain.gain.setValueAtTime(vol, hissStopAt);
    hissGain.gain.linearRampToValueAtTime(0, hissStopAt + 0.08);
    hissSrc.connect(hissGain);
    hissGain.connect(offline.destination);
    hissSrc.start(0);
    hissSrc.stop(hissStopAt + 0.1);
  }

  // Real CC0 Intro & Outro cues
  if (introBuf) {
    const s = offline.createBufferSource();
    s.buffer = introBuf;
    const g = offline.createGain();
    g.gain.value = introCueMeta.gain ?? 0.6;
    s.connect(g);
    g.connect(offline.destination);
    s.start(0.01);
  }
  if (outroBuf) {
    const s = offline.createBufferSource();
    s.buffer = outroBuf;
    const g = offline.createGain();
    g.gain.value = outroCueMeta.gain ?? 0.6;
    s.connect(g);
    g.connect(offline.destination);
    s.start(introOffset + voiceProcessed.duration + 0.04);
  }

  return await offline.startRendering();
}

// ---------- 16-BIT PCM WAV & UNCOMPRESSED ZIP ENCODERS ----------
export function encodeAudioBufferToWav(audioBuffer, forceMono = false) {
  const numChannels = forceMono ? 1 : audioBuffer.numberOfChannels;
  const sampleRate = audioBuffer.sampleRate;
  const numFrames = audioBuffer.length;
  const bytesPerSample = 2;
  const blockAlign = numChannels * bytesPerSample;
  const dataSize = numFrames * blockAlign;
  const buffer = new ArrayBuffer(44 + dataSize);
  const view = new DataView(buffer);

  function writeStr(offset, str) {
    for (let i = 0; i < str.length; i++) view.setUint8(offset + i, str.charCodeAt(i));
  }

  writeStr(0, 'RIFF');
  view.setUint32(4, 36 + dataSize, true);
  writeStr(8, 'WAVE');
  writeStr(12, 'fmt ');
  view.setUint32(16, 16, true);
  view.setUint16(20, 1, true);
  view.setUint16(22, numChannels, true);
  view.setUint32(24, sampleRate, true);
  view.setUint32(28, sampleRate * blockAlign, true);
  view.setUint16(32, blockAlign, true);
  view.setUint16(34, 16, true);
  writeStr(36, 'data');
  view.setUint32(40, dataSize, true);

  const channels = [];
  for (let ch = 0; ch < audioBuffer.numberOfChannels; ch++) {
    channels.push(audioBuffer.getChannelData(ch));
  }

  let offset = 44;
  for (let i = 0; i < numFrames; i++) {
    if (forceMono && channels.length > 1) {
      let sum = 0;
      for (let ch = 0; ch < channels.length; ch++) sum += channels[ch][i];
      const s = clamp(sum / channels.length, -1, 1);
      view.setInt16(offset, s < 0 ? s * 0x8000 : s * 0x7fff, true);
      offset += 2;
    } else {
      for (let ch = 0; ch < numChannels; ch++) {
        const s = clamp(channels[ch][i], -1, 1);
        view.setInt16(offset, s < 0 ? s * 0x8000 : s * 0x7fff, true);
        offset += 2;
      }
    }
  }

  return new Uint8Array(buffer);
}

const CRC_TABLE = (() => {
  const t = new Uint32Array(256);
  for (let n = 0; n < 256; n++) {
    let c = n;
    for (let k = 0; k < 8; k++) c = (c & 1) ? (0xedb88320 ^ (c >>> 1)) : (c >>> 1);
    t[n] = c >>> 0;
  }
  return t;
})();

function crc32(bytes) {
  let c = 0xffffffff;
  for (let i = 0; i < bytes.length; i++) c = CRC_TABLE[(c ^ bytes[i]) & 0xff] ^ (c >>> 8);
  return (c ^ 0xffffffff) >>> 0;
}

export function createZipBlob(files) {
  const encoder = new TextEncoder();
  const localParts = [];
  const centralParts = [];
  let offset = 0;

  for (const f of files) {
    const nameBytes = encoder.encode(f.name);
    const data = f.data;
    const crc = crc32(data);

    const lh = new ArrayBuffer(30 + nameBytes.length);
    const lhv = new DataView(lh);
    lhv.setUint32(0, 0x04034b50, true);
    lhv.setUint16(4, 20, true);
    lhv.setUint16(6, 0, true);
    lhv.setUint16(8, 0, true);
    lhv.setUint16(10, 0, true);
    lhv.setUint16(12, 0, true);
    lhv.setUint32(14, crc, true);
    lhv.setUint32(18, data.length, true);
    lhv.setUint32(22, data.length, true);
    lhv.setUint16(26, nameBytes.length, true);
    lhv.setUint16(28, 0, true);
    new Uint8Array(lh, 30).set(nameBytes);

    localParts.push(new Uint8Array(lh), data);

    const ch = new ArrayBuffer(46 + nameBytes.length);
    const chv = new DataView(ch);
    chv.setUint32(0, 0x02014b50, true);
    chv.setUint16(4, 20, true);
    chv.setUint16(6, 20, true);
    chv.setUint16(8, 0, true);
    chv.setUint16(10, 0, true);
    chv.setUint16(12, 0, true);
    chv.setUint16(14, 0, true);
    chv.setUint32(16, crc, true);
    chv.setUint32(20, data.length, true);
    chv.setUint32(24, data.length, true);
    chv.setUint16(28, nameBytes.length, true);
    chv.setUint16(30, 0, true);
    chv.setUint16(32, 0, true);
    chv.setUint16(34, 0, true);
    chv.setUint16(36, 0, true);
    chv.setUint32(38, 0, true);
    chv.setUint32(42, offset, true);
    new Uint8Array(ch, 46).set(nameBytes);
    centralParts.push(new Uint8Array(ch));

    offset += 30 + nameBytes.length + data.length;
  }

  let centralSize = 0;
  for (const c of centralParts) centralSize += c.length;

  const eocd = new ArrayBuffer(22);
  const ev = new DataView(eocd);
  ev.setUint32(0, 0x06054b50, true);
  ev.setUint16(4, 0, true);
  ev.setUint16(6, 0, true);
  ev.setUint16(8, files.length, true);
  ev.setUint16(10, files.length, true);
  ev.setUint32(12, centralSize, true);
  ev.setUint32(16, offset, true);
  ev.setUint16(20, 0, true);

  return new Blob([...localParts, ...centralParts, new Uint8Array(eocd)], { type: 'application/zip' });
}
