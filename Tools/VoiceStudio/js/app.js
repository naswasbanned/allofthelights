// All of the Lights — VA Voice Studio Application
// Zero-dependency Web Audio recorder + Heavy Voice Changer (GLaDOS / SCP-079)
// + Real CC0 Radio/Tape/PA Cue Library + lossless 16-bit WAV & ZIP export.

import { SPEAKERS, FILTER_PRESETS, SFX_CUES, VOICE_CHANGER_MODES, RECORDING_LINES } from '../data/lines.js';
import {
  loadCueBuffer,
  preloadAllCues,
  buildTapeHissBuffer,
  ensureVoiceChangerWorklet,
  resolveEffectiveParams,
  buildVoiceChain,
  analyzeSlice,
  detectTrimPoints,
  extractTrimmedBuffer,
  renderFxAudioBuffer,
  encodeAudioBufferToWav,
  createZipBlob
} from './dsp.js';
import { saveTake, deleteTake, getAllTakes, saveMeta, loadMeta } from './storage.js';

// ---------- STATE ----------
const state = {
  lines: [...RECORDING_LINES],
  activeSpeakerFilter: 'ALL',
  searchQuery: '',
  selectedLineId: RECORDING_LINES[1].id,
  takesByLine: new Map(),
  lineOverrides: {},
  scriptEdits: {},

  // AudioContext & Mic
  audioCtx: null,
  dspCache: {},
  cueBufferCache: new Map(),
  hissBuffer: null,
  workletReadyPromise: null,

  micStream: null,
  micSource: null,
  micAnalyser: null,
  monitorChain: null,
  monitorHissSrc: null,
  monitorHissGain: null,
  liveMonitorEnabled: false,

  // Recording state
  isRecording: false,
  recStartTime: 0,
  recChunks: [],
  recNode: null,
  recWorkletUrl: null,
  recSampleRate: 48000,
  recTimerHandle: null,
  peakHold: 0,
  peakHoldTime: 0,
  clipped: false,

  // Active take playback
  playingTakeId: null,
  playMode: 'fx',
  playNodes: null,
  playStartCtxTime: 0,
  playStartOffset: 0,
  playDuration: 0,
  playRaf: null
};

// ---------- DOM REFS ----------
const $ = (id) => document.getElementById(id);

const els = {
  globalLed: $('globalLed'),
  progressSummary: $('progressSummary'),
  micSelect: $('micSelect'),
  btnEnableMic: $('btnEnableMic'),
  chkLiveMonitor: $('chkLiveMonitor'),
  btnExportZipRaw: $('btnExportZipRaw'),
  btnExportZipFx: $('btnExportZipFx'),

  speakerTabs: $('speakerTabs'),
  searchLines: $('searchLines'),
  lineList: $('lineList'),
  btnAddCustomLine: $('btnAddCustomLine'),

  activeLineId: $('activeLineId'),
  activeSpeakerBadge: $('activeSpeakerBadge'),
  activeActBadge: $('activeActBadge'),
  activeFilterBadge: $('activeFilterBadge'),
  activeVoiceBadge: $('activeVoiceBadge'),
  activeLineTitle: $('activeLineTitle'),
  btnPrevLine: $('btnPrevLine'),
  btnNextLine: $('btnNextLine'),

  activeDirection: $('activeDirection'),
  btnTtsPreview: $('btnTtsPreview'),
  btnEditScript: $('btnEditScript'),
  teleprompterView: $('teleprompterView'),
  teleprompterEdit: $('teleprompterEdit'),
  targetFilename: $('targetFilename'),
  characterArcNote: $('characterArcNote'),

  recorderDeck: $('recorderDeck'),
  scopeCanvas: $('scopeCanvas'),
  dbReadout: $('dbReadout'),
  vuFill: $('vuFill'),
  vuPeak: $('vuPeak'),
  micStatusText: $('micStatusText'),
  clipBadge: $('clipBadge'),
  btnRecord: $('btnRecord'),
  recordBtnLabel: $('recordBtnLabel'),
  recTimer: $('recTimer'),
  chkCountdown: $('chkCountdown'),
  chkNoiseSuppression: $('chkNoiseSuppression'),
  fileImportInput: $('fileImportInput'),
  countdownOverlay: $('countdownOverlay'),
  countdownNumber: $('countdownNumber'),

  takesCount: $('takesCount'),
  takesList: $('takesList'),

  presetSelect: $('presetSelect'),
  presetDesc: $('presetDesc'),

  // Heavy Voice Changer
  quickAiPills: $('quickAiPills'),
  voiceModeSelect: $('voiceModeSelect'),
  voiceModeDesc: $('voiceModeDesc'),
  slPitchSt: $('slPitchSt'),
  valPitchSt: $('valPitchSt'),
  slRobotMix: $('slRobotMix'),
  valRobotMix: $('valRobotMix'),
  slRobotFreq: $('slRobotFreq'),
  valRobotFreq: $('valRobotFreq'),
  slBitcrush: $('slBitcrush'),
  valBitcrush: $('valBitcrush'),
  slRingMix: $('slRingMix'),
  valRingMix: $('valRingMix'),
  slFormantDb: $('slFormantDb'),
  valFormantDb: $('valFormantDb'),

  // Real CC0 Cues
  chkClicksEnabled: $('chkClicksEnabled'),
  introSfxSelect: $('introSfxSelect'),
  outroSfxSelect: $('outroSfxSelect'),
  btnPreviewIntro: $('btnPreviewIntro'),
  btnPreviewOutro: $('btnPreviewOutro'),

  // Radio/Tape DSP
  slHpHz: $('slHpHz'),
  valHpHz: $('valHpHz'),
  slLpHz: $('slLpHz'),
  valLpHz: $('valLpHz'),
  slDistortion: $('slDistortion'),
  valDistortion: $('valDistortion'),
  slExtraStatic: $('slExtraStatic'),
  valExtraStatic: $('valExtraStatic'),
  slHissLevel: $('slHissLevel'),
  valHissLevel: $('valHissLevel'),
  reverbTypeSelect: $('reverbTypeSelect'),
  slReverbMix: $('slReverbMix'),
  valReverbMix: $('valReverbMix'),
  chkWowEnabled: $('chkWowEnabled'),
  wowDepthRow: $('wowDepthRow'),
  slWowDepth: $('slWowDepth'),
  valWowDepth: $('valWowDepth'),
  chkAutoNormalize: $('chkAutoNormalize'),
  slVoiceGain: $('slVoiceGain'),
  valVoiceGain: $('valVoiceGain'),
  btnResetPreset: $('btnResetPreset'),
  btnCopyUnitySpec: $('btnCopyUnitySpec'),

  customModal: $('customModal'),
  customSpeaker: $('customSpeaker'),
  customTitle: $('customTitle'),
  customScript: $('customScript'),
  btnCloseModal: $('btnCloseModal'),
  btnCancelCustom: $('btnCancelCustom'),
  btnCreateCustom: $('btnCreateCustom'),
  toast: $('toast')
};

// ---------- HELPERS ----------
let toastTimer = null;
function showToast(msg, ms = 2600) {
  els.toast.textContent = msg;
  els.toast.classList.remove('hidden');
  clearTimeout(toastTimer);
  toastTimer = setTimeout(() => els.toast.classList.add('hidden'), ms);
}

function fmtTime(sec) {
  const s = Math.max(0, sec);
  const mins = Math.floor(s / 60);
  const rem = s % 60;
  return `${String(mins).padStart(2, '0')}:${rem.toFixed(1).padStart(4, '0')}`;
}

function escapeHtml(str) {
  return String(str).replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;');
}

function renderCueText(text) {
  const safe = escapeHtml(text || '(Freestyle take — no script text)');
  return safe.replace(/\[([^\]]+)\]/g, '<span class="cue-tag">[$1]</span>');
}

function getSelectedLine() {
  return state.lines.find((l) => l.id === state.selectedLineId) || state.lines[0];
}

function getLineParams(line) {
  const ov = state.lineOverrides[line.id] || null;
  const presetId = ov?.presetId || line.filterPreset;
  return resolveEffectiveParams(presetId, line.extraStatic, ov);
}

function ensureAudioContext() {
  if (!state.audioCtx) {
    const AudioCtx = window.AudioContext || window.webkitAudioContext;
    state.audioCtx = new AudioCtx();
    state.hissBuffer = buildTapeHissBuffer(state.audioCtx);
    state.workletReadyPromise = ensureVoiceChangerWorklet(state.audioCtx);
    preloadAllCues(state.audioCtx, state.cueBufferCache);
  }
  if (state.audioCtx.state === 'suspended') {
    state.audioCtx.resume();
  }
  return state.audioCtx;
}

async function ensureAudioReady() {
  const ctx = ensureAudioContext();
  if (state.workletReadyPromise) {
    await state.workletReadyPromise;
  }
  return ctx;
}

// ---------- MICROPHONE & LIVE MONITOR ----------
async function refreshMicList() {
  if (!navigator.mediaDevices?.enumerateDevices) return;
  const devices = await navigator.mediaDevices.enumerateDevices();
  const inputs = devices.filter((d) => d.kind === 'audioinput');
  const current = els.micSelect.value;
  els.micSelect.innerHTML = '';
  if (inputs.length === 0) {
    els.micSelect.innerHTML = '<option value="">No Microphone Found</option>';
    return;
  }
  inputs.forEach((d, idx) => {
    const opt = document.createElement('option');
    opt.value = d.deviceId;
    opt.textContent = d.label || `Microphone ${idx + 1}`;
    els.micSelect.appendChild(opt);
  });
  if (inputs.some((d) => d.deviceId === current)) {
    els.micSelect.value = current;
  }
}

async function initMicrophone() {
  if (!navigator.mediaDevices?.getUserMedia) {
    showToast('Microphone API unavailable — open via http://localhost or HTTPS.', 4500);
    return false;
  }

  teardownMic();
  const ctx = await ensureAudioReady();
  const useNs = els.chkNoiseSuppression.checked;
  const deviceId = els.micSelect.value;

  try {
    const audioConstraints = {
      echoCancellation: false,
      autoGainControl: false,
      noiseSuppression: useNs,
      channelCount: 1
    };
    if (deviceId) audioConstraints.deviceId = { exact: deviceId };

    state.micStream = await navigator.mediaDevices.getUserMedia({ audio: audioConstraints });
    await refreshMicList();

    state.micSource = ctx.createMediaStreamSource(state.micStream);
    state.micAnalyser = ctx.createAnalyser();
    state.micAnalyser.fftSize = 1024;
    state.micAnalyser.smoothingTimeConstant = 0.25;
    state.micSource.connect(state.micAnalyser);

    els.micStatusText.textContent = `Mic live (${ctx.sampleRate} Hz${useNs ? ' · Noise Filter ON' : ' · Studio Raw'})`;
    els.btnEnableMic.textContent = 'Mic Active';
    els.btnEnableMic.classList.add('btn-emerald');
    els.btnEnableMic.classList.remove('btn-outline');

    if (state.liveMonitorEnabled) {
      await connectLiveMonitor();
    }
    return true;
  } catch (err) {
    console.error(err);
    els.micStatusText.textContent = `Mic error: ${err.message || err.name}`;
    showToast(`Could not access microphone: ${err.message || err.name}`, 4000);
    return false;
  }
}

function teardownMic() {
  disconnectLiveMonitor();
  if (state.micSource) {
    try { state.micSource.disconnect(); } catch {}
    state.micSource = null;
  }
  if (state.micStream) {
    state.micStream.getTracks().forEach((t) => t.stop());
    state.micStream = null;
  }
  state.micAnalyser = null;
}

async function connectLiveMonitor() {
  disconnectLiveMonitor();
  if (!state.micSource) return;
  const ctx = await ensureAudioReady();
  const params = getLineParams(getSelectedLine());
  state.monitorChain = buildVoiceChain(ctx, params, state.dspCache, true);
  state.micSource.connect(state.monitorChain.input);
  state.monitorChain.output.connect(ctx.destination);

  const hiss = ctx.createBufferSource();
  hiss.buffer = state.hissBuffer;
  hiss.loop = true;
  const hg = ctx.createGain();
  hg.gain.value = (params.presetId === 'Bypass' || params.hissLevel <= 0.001)
    ? 0
    : Math.min(0.35, params.hissLevel * (1 + params.extraStatic * 2.2) * 0.65);
  hiss.connect(hg);
  hg.connect(ctx.destination);
  hiss.start();
  state.monitorHissSrc = hiss;
  state.monitorHissGain = hg;
}

function disconnectLiveMonitor() {
  if (state.monitorHissSrc) {
    try { state.monitorHissSrc.stop(); state.monitorHissSrc.disconnect(); } catch {}
    state.monitorHissSrc = null;
    state.monitorHissGain = null;
  }
  if (state.monitorChain) {
    try { state.micSource?.disconnect(state.monitorChain.input); } catch {}
    state.monitorChain.dispose();
    state.monitorChain = null;
  }
}

function updateLiveDspParams() {
  const params = getLineParams(getSelectedLine());
  if (state.monitorChain) {
    state.monitorChain.apply(params, false);
    if (state.monitorHissGain && state.audioCtx) {
      const vol = params.presetId === 'Bypass' ? 0 : Math.min(0.35, params.hissLevel * (1 + params.extraStatic * 2.2) * 0.65);
      state.monitorHissGain.gain.setTargetAtTime(vol, state.audioCtx.currentTime, 0.03);
    }
  }
  if (state.playNodes?.chain) {
    const isRaw = state.playMode === 'raw';
    state.playNodes.chain.apply(params, isRaw);
    if (state.playNodes.hissGain && state.audioCtx) {
      const vol = (isRaw || params.presetId === 'Bypass') ? 0 : Math.min(0.45, params.hissLevel * (1 + params.extraStatic * 2.2));
      state.playNodes.hissGain.gain.setTargetAtTime(vol, state.audioCtx.currentTime, 0.025);
    }
  }
}

// ---------- LOSSLESS PCM RECORDING ----------
async function createPcmRecorderNode(ctx) {
  if (ctx.audioWorklet) {
    try {
      if (!state.recWorkletUrl) {
        const code = `
          class PcmCaptureProcessor extends AudioWorkletProcessor {
            process(inputs) {
              const input = inputs[0];
              if (input && input[0] && input[0].length > 0) {
                this.port.postMessage(new Float32Array(input[0]));
              }
              return true;
            }
          }
          registerProcessor('pcm-capture-processor', PcmCaptureProcessor);
        `;
        state.recWorkletUrl = URL.createObjectURL(new Blob([code], { type: 'application/javascript' }));
        await ctx.audioWorklet.addModule(state.recWorkletUrl);
      }
      const node = new AudioWorkletNode(ctx, 'pcm-capture-processor');
      node.port.onmessage = (e) => {
        if (state.isRecording) state.recChunks.push(e.data);
      };
      return node;
    } catch (err) {
      console.warn('AudioWorklet fallback to ScriptProcessor:', err);
    }
  }

  const proc = ctx.createScriptProcessor(4096, 1, 1);
  proc.onaudioprocess = (e) => {
    if (!state.isRecording) return;
    state.recChunks.push(new Float32Array(e.inputBuffer.getChannelData(0)));
  };
  return proc;
}

async function startRecording() {
  stopTakePlayback();
  if (!state.micStream) {
    const ok = await initMicrophone();
    if (!ok) return;
  }

  if (els.chkCountdown.checked) {
    await runCountdown();
  }

  const ctx = await ensureAudioReady();
  state.recChunks = [];
  state.recSampleRate = ctx.sampleRate;
  state.clipped = false;
  els.clipBadge.classList.remove('clipped');

  state.recNode = await createPcmRecorderNode(ctx);
  state.micSource.connect(state.recNode);
  const silentSink = ctx.createGain();
  silentSink.gain.value = 0;
  state.recNode.connect(silentSink);
  silentSink.connect(ctx.destination);
  state.recNode._silentSink = silentSink;

  state.isRecording = true;
  state.recStartTime = performance.now();

  els.btnRecord.classList.add('recording');
  els.recordBtnLabel.textContent = 'STOP';
  els.recorderDeck.classList.add('recording');
  els.globalLed.classList.add('recording');

  clearInterval(state.recTimerHandle);
  state.recTimerHandle = setInterval(() => {
    const sec = (performance.now() - state.recStartTime) / 1000;
    els.recTimer.textContent = fmtTime(sec);
  }, 50);
}

async function stopRecording() {
  if (!state.isRecording) return;
  state.isRecording = false;
  clearInterval(state.recTimerHandle);

  if (state.recNode) {
    try { state.micSource?.disconnect(state.recNode); } catch {}
    try { state.recNode.disconnect(); } catch {}
    try { state.recNode._silentSink?.disconnect(); } catch {}
    state.recNode = null;
  }

  els.btnRecord.classList.remove('recording');
  els.recordBtnLabel.textContent = 'RECORD';
  els.recorderDeck.classList.remove('recording');
  els.globalLed.classList.remove('recording');

  const chunks = state.recChunks;
  state.recChunks = [];

  let totalLen = 0;
  for (const c of chunks) totalLen += c.length;
  if (totalLen < state.recSampleRate * 0.15) {
    showToast('Recording too short — discarded.');
    els.recTimer.textContent = '00:00.0';
    return;
  }

  const ctx = ensureAudioContext();
  const audioBuffer = ctx.createBuffer(1, totalLen, state.recSampleRate);
  const channel = audioBuffer.getChannelData(0);
  let offset = 0;
  for (const c of chunks) {
    channel.set(c, offset);
    offset += c.length;
  }

  await addTakeFromBuffer(getSelectedLine(), audioBuffer, 'Mic Take');
  els.recTimer.textContent = '00:00.0';
}

function runCountdown() {
  return new Promise((resolve) => {
    els.countdownOverlay.classList.remove('hidden');
    let n = 3;
    els.countdownNumber.textContent = String(n);
    const tick = setInterval(() => {
      n--;
      if (n <= 0) {
        clearInterval(tick);
        els.countdownOverlay.classList.add('hidden');
        resolve();
      } else {
        els.countdownNumber.textContent = String(n);
      }
    }, 650);
  });
}

async function addTakeFromBuffer(line, audioBuffer, sourceLabel = 'Mic Take') {
  const existing = state.takesByLine.get(line.id) || [];
  const takeNum = existing.length + 1;
  const trim = detectTrimPoints(audioBuffer, -42, 0.12);
  const stats = analyzeSlice(audioBuffer, trim.trimStart, trim.trimEnd);
  const wavBytes = encodeAudioBufferToWav(audioBuffer, false);

  const take = {
    id: `${line.id}_${Date.now()}_${Math.random().toString(36).slice(2, 6)}`,
    lineId: line.id,
    label: `${sourceLabel} #${takeNum}`,
    createdAt: Date.now(),
    starred: existing.length === 0,
    trimStart: trim.trimStart,
    trimEnd: trim.trimEnd,
    peakDb: stats.peakDb,
    duration: audioBuffer.duration,
    wavBuffer: wavBytes.buffer,
    audioBuffer
  };

  existing.unshift(take);
  state.takesByLine.set(line.id, existing);

  await saveTake({
    id: take.id, lineId: take.lineId, label: take.label, createdAt: take.createdAt,
    starred: take.starred, trimStart: take.trimStart, trimEnd: take.trimEnd, wavBuffer: take.wavBuffer
  });

  renderLineList();
  renderTakes();
  updateProgressSummary();
  showToast(`Saved ${take.label} (${fmtTime(take.trimEnd - take.trimStart)})`);
}

// ---------- PLAYBACK (REAL CC0 CUES + LIVE A/B + LIVE VOICE CHANGER) ----------
function stopTakePlayback() {
  if (state.playRaf) {
    cancelAnimationFrame(state.playRaf);
    state.playRaf = null;
  }
  if (state.playNodes) {
    try { state.playNodes.voiceSrc?.stop(); } catch {}
    try { state.playNodes.hissSrc?.stop(); } catch {}
    try { state.playNodes.introSrc?.stop(); } catch {}
    try { state.playNodes.outroSrc?.stop(); } catch {}
    state.playNodes.chain?.dispose();
    state.playNodes = null;
  }
  const prevId = state.playingTakeId;
  state.playingTakeId = null;
  if (prevId) renderTakes();
}

async function previewCueSfx(cueId) {
  const cue = SFX_CUES[cueId];
  if (!cue || !cue.file) {
    showToast('Cue set to None (Silent)');
    return;
  }
  try {
    const ctx = await ensureAudioReady();
    const buf = await loadCueBuffer(ctx, cueId, state.cueBufferCache);
    if (!buf) return;
    const src = ctx.createBufferSource();
    src.buffer = buf;
    const g = ctx.createGain();
    g.gain.value = cue.gain ?? 0.65;
    src.connect(g);
    g.connect(ctx.destination);
    src.start();
  } catch (err) {
    showToast(`Cue preview error: ${err.message || err}`);
  }
}

async function playTake(take, mode = state.playMode, startOffsetInTrim = 0) {
  stopTakePlayback();
  const ctx = await ensureAudioReady();
  const line = getSelectedLine();
  const params = getLineParams(line);
  state.playMode = mode;

  const isRaw = mode === 'raw';
  const trimmed = extractTrimmedBuffer(ctx, take.audioBuffer, take.trimStart, take.trimEnd, params.autoNormalize);
  const clampedOffset = Math.min(Math.max(0, startOffsetInTrim), Math.max(0, trimmed.duration - 0.05));
  const remaining = Math.max(0.05, trimmed.duration - clampedOffset);

  const includeClicks = !isRaw && params.clicksEnabled && params.presetId !== 'Bypass' && clampedOffset < 0.02;
  const introCue = includeClicks ? (SFX_CUES[params.introSfx] || null) : null;
  const outroCue = (!isRaw && params.clicksEnabled && params.presetId !== 'Bypass') ? (SFX_CUES[params.outroSfx] || null) : null;

  let introBuf = null;
  let outroBuf = null;
  if (introCue?.file) {
    try { introBuf = await loadCueBuffer(ctx, introCue.id, state.cueBufferCache); } catch {}
  }
  if (outroCue?.file) {
    try { outroBuf = await loadCueBuffer(ctx, outroCue.id, state.cueBufferCache); } catch {}
  }

  const introDelay = introBuf
    ? Math.min(1.35, Math.max(0.16, introBuf.duration * (introCue.leadRatio ?? 0.72)))
    : 0.01;
  const now = ctx.currentTime;

  const chain = buildVoiceChain(ctx, params, state.dspCache, true);
  chain.apply(params, isRaw);
  chain.output.connect(ctx.destination);

  const voiceSrc = ctx.createBufferSource();
  voiceSrc.buffer = trimmed;
  voiceSrc.connect(chain.input);
  voiceSrc.start(now + introDelay, clampedOffset);

  const hissSrc = ctx.createBufferSource();
  hissSrc.buffer = state.hissBuffer;
  hissSrc.loop = true;
  const hissGain = ctx.createGain();
  const hissVol = (isRaw || params.presetId === 'Bypass') ? 0 : Math.min(0.45, params.hissLevel * (1 + params.extraStatic * 2.2));
  hissGain.gain.setValueAtTime(hissVol, now);
  hissSrc.connect(hissGain);
  hissGain.connect(ctx.destination);
  hissSrc.start(now);
  hissSrc.stop(now + introDelay + remaining + 0.12);

  let introSrc = null;
  let outroSrc = null;
  if (introBuf) {
    introSrc = ctx.createBufferSource();
    introSrc.buffer = introBuf;
    const g = ctx.createGain();
    g.gain.value = introCue.gain ?? 0.62;
    introSrc.connect(g);
    g.connect(ctx.destination);
    introSrc.start(now);
  }
  if (outroBuf) {
    outroSrc = ctx.createBufferSource();
    outroSrc.buffer = outroBuf;
    const g = ctx.createGain();
    g.gain.value = outroCue.gain ?? 0.60;
    outroSrc.connect(g);
    g.connect(ctx.destination);
    outroSrc.start(now + introDelay + remaining + 0.04);
  }

  state.playingTakeId = take.id;
  state.playNodes = { voiceSrc, hissSrc, hissGain, introSrc, outroSrc, chain };
  state.playStartCtxTime = now + introDelay;
  state.playStartOffset = clampedOffset;
  state.playDuration = trimmed.duration;

  const outroTailMs = outroBuf ? Math.round(outroBuf.duration * 1000) + 120 : 220;
  voiceSrc.onended = () => {
    if (state.playingTakeId === take.id) {
      setTimeout(() => {
        if (state.playingTakeId === take.id) stopTakePlayback();
      }, outroTailMs);
    }
  };

  renderTakes();
  animateTakePlayhead(take);
}

function animateTakePlayhead(take) {
  const tick = () => {
    if (state.playingTakeId !== take.id || !state.audioCtx) return;
    const canvas = document.querySelector(`canvas[data-wave-id="${take.id}"]`);
    if (canvas) {
      const elapsed = Math.max(0, state.audioCtx.currentTime - state.playStartCtxTime);
      const posSec = take.trimStart + state.playStartOffset + elapsed;
      drawTakeWaveform(canvas, take, posSec);
    }
    state.playRaf = requestAnimationFrame(tick);
  };
  state.playRaf = requestAnimationFrame(tick);
}

// ---------- EXPORT WAV & ZIP ----------
function triggerDownload(blob, filename) {
  const url = URL.createObjectURL(blob);
  const a = document.createElement('a');
  a.href = url;
  a.download = filename;
  document.body.appendChild(a);
  a.click();
  document.body.removeChild(a);
  setTimeout(() => URL.revokeObjectURL(url), 3000);
}

async function exportSingleTake(take, mode) {
  const line = getSelectedLine();
  const params = getLineParams(line);
  const baseName = line.fileName || line.id.replace(/[^a-zA-Z0-9_-]/g, '_');

  if (mode === 'raw') {
    const ctx = ensureAudioContext();
    const trimmed = extractTrimmedBuffer(ctx, take.audioBuffer, take.trimStart, take.trimEnd, params.autoNormalize);
    const wav = encodeAudioBufferToWav(trimmed, true);
    triggerDownload(new Blob([wav], { type: 'audio/wav' }), `${baseName}.wav`);
    showToast(`Exported clean Unity WAV: ${baseName}.wav`);
  } else {
    showToast('Rendering FX WAV (Voice Changer + Real CC0 Cues)...');
    const rendered = await renderFxAudioBuffer(take.audioBuffer, params, take.trimStart, take.trimEnd);
    const wav = encodeAudioBufferToWav(rendered, false);
    triggerDownload(new Blob([wav], { type: 'audio/wav' }), `${baseName}_FX.wav`);
    showToast(`Exported processed FX WAV: ${baseName}_FX.wav`);
  }
}

async function exportBatchZip(mode) {
  const files = [];
  const ctx = ensureAudioContext();

  for (const line of state.lines) {
    const takes = state.takesByLine.get(line.id) || [];
    if (takes.length === 0) continue;
    const chosen = takes.find((t) => t.starred) || takes[0];
    const params = getLineParams(line);
    const baseName = line.fileName || line.id.replace(/[^a-zA-Z0-9_-]/g, '_');

    if (mode === 'raw') {
      const trimmed = extractTrimmedBuffer(ctx, chosen.audioBuffer, chosen.trimStart, chosen.trimEnd, params.autoNormalize);
      const wav = encodeAudioBufferToWav(trimmed, true);
      files.push({ name: `${baseName}.wav`, data: wav });
    } else {
      const rendered = await renderFxAudioBuffer(chosen.audioBuffer, params, chosen.trimStart, chosen.trimEnd);
      const wav = encodeAudioBufferToWav(rendered, false);
      files.push({ name: `${baseName}_FX.wav`, data: wav });
    }
  }

  if (files.length === 0) {
    showToast('No recorded takes to export yet!');
    return;
  }

  showToast(`Packaging ${files.length} WAV file(s)...`);
  const zipBlob = createZipBlob(files);
  const suffix = mode === 'raw' ? 'RAW_ForUnity' : 'BAKED_FX';
  triggerDownload(zipBlob, `AOTL_VoiceTakes_${suffix}.zip`);
  showToast(`Downloaded ${files.length} WAVs in ZIP!`);
}

// ---------- UI RENDERING ----------
function renderSpeakerTabs() {
  const counts = { ALL: state.lines.length };
  for (const key of Object.keys(SPEAKERS)) counts[key] = 0;
  for (const l of state.lines) counts[l.speaker] = (counts[l.speaker] || 0) + 1;

  const tabs = [
    { id: 'ALL', label: `All (${counts.ALL})`, color: '#8b9bae' },
    ...Object.values(SPEAKERS).map((sp) => ({
      id: sp.id,
      label: `${sp.shortName} (${counts[sp.id] || 0})`,
      color: sp.color
    }))
  ];

  els.speakerTabs.innerHTML = '';
  for (const t of tabs) {
    const btn = document.createElement('button');
    btn.className = `speaker-tab${state.activeSpeakerFilter === t.id ? ' active' : ''}`;
    btn.innerHTML = `<span class="dot" style="background:${t.color}"></span>${t.label}`;
    btn.onclick = () => {
      state.activeSpeakerFilter = t.id;
      renderSpeakerTabs();
      renderLineList();
    };
    els.speakerTabs.appendChild(btn);
  }
}

function getFilteredLines() {
  const q = state.searchQuery.trim().toLowerCase();
  return state.lines.filter((l) => {
    if (state.activeSpeakerFilter !== 'ALL' && l.speaker !== state.activeSpeakerFilter) return false;
    if (!q) return true;
    const text = (state.scriptEdits[l.id] ?? l.subtitle).toLowerCase();
    return (
      l.id.toLowerCase().includes(q) ||
      l.title.toLowerCase().includes(q) ||
      l.unlockFloorId.toLowerCase().includes(q) ||
      text.includes(q)
    );
  });
}

function renderLineList() {
  const filtered = getFilteredLines();
  els.lineList.innerHTML = '';

  for (const line of filtered) {
    const sp = SPEAKERS[line.speaker] || SPEAKERS.Engineer1;
    const takes = state.takesByLine.get(line.id) || [];
    const hasTakes = takes.length > 0;
    const params = getLineParams(line);
    const preset = FILTER_PRESETS[params.presetId] || FILTER_PRESETS.WalkieWarm;

    const div = document.createElement('div');
    div.className = `line-item${line.id === state.selectedLineId ? ' active' : ''}`;
    div.innerHTML = `
      <div class="line-item-top">
        <span class="line-item-id" style="color:${sp.color}">${escapeHtml(line.id)}</span>
        <span class="line-item-status${hasTakes ? ' done' : ''}">
          ${hasTakes ? `★ ${takes.length} take${takes.length > 1 ? 's' : ''}` : 'No take'}
        </span>
      </div>
      <div class="line-item-title">${escapeHtml(line.title)}</div>
      <div class="line-item-sub">
        <span>${escapeHtml(sp.shortName)} · ${escapeHtml(line.act)}</span>
        <span>${escapeHtml(preset.label)}</span>
      </div>
    `;
    div.onclick = () => selectLine(line.id);
    els.lineList.appendChild(div);
  }
}

function selectLine(lineId) {
  stopTakePlayback();
  state.selectedLineId = lineId;
  els.teleprompterEdit.classList.add('hidden');
  els.teleprompterView.classList.remove('hidden');
  els.btnEditScript.textContent = 'Edit Script';
  renderLineList();
  renderActiveStage();
  renderFxRack();
  renderTakes();
  updateLiveDspParams();
}

function renderActiveStage() {
  const line = getSelectedLine();
  const sp = SPEAKERS[line.speaker] || SPEAKERS.Engineer1;
  const params = getLineParams(line);
  const preset = FILTER_PRESETS[params.presetId] || FILTER_PRESETS.WalkieWarm;
  const vc = VOICE_CHANGER_MODES[params.voiceMode] || VOICE_CHANGER_MODES.off;
  const scriptText = state.scriptEdits[line.id] ?? line.subtitle;

  els.activeLineId.textContent = line.id;
  els.activeSpeakerBadge.textContent = sp.name;
  els.activeSpeakerBadge.style.color = sp.color;
  els.activeSpeakerBadge.style.borderColor = `${sp.color}55`;
  els.activeSpeakerBadge.style.background = `${sp.color}1a`;

  els.activeActBadge.textContent = `${line.act} · ${line.unlockFloorId}`;
  els.activeFilterBadge.textContent = preset.label;

  if (vc.id !== 'off') {
    els.activeVoiceBadge.textContent = vc.label.split('·')[0].trim();
    els.activeVoiceBadge.classList.remove('hidden');
  } else {
    els.activeVoiceBadge.classList.add('hidden');
  }

  els.activeLineTitle.textContent = line.title;
  els.activeDirection.textContent = `Direction: ${line.cueNote || sp.direction}`;
  els.teleprompterView.innerHTML = renderCueText(scriptText);
  els.teleprompterEdit.value = scriptText;
  els.targetFilename.textContent = `${line.fileName}.wav`;
  els.characterArcNote.textContent = sp.role;
}

function renderFxRack() {
  const line = getSelectedLine();
  const p = getLineParams(line);
  const preset = FILTER_PRESETS[p.presetId] || FILTER_PRESETS.WalkieWarm;
  const vc = VOICE_CHANGER_MODES[p.voiceMode] || VOICE_CHANGER_MODES.off;

  els.presetSelect.value = p.presetId;
  els.presetDesc.textContent = preset.description;

  // Heavy Voice Changer controls
  els.voiceModeSelect.value = p.voiceMode;
  els.voiceModeDesc.textContent = vc.description;
  els.quickAiPills.querySelectorAll('.ai-pill').forEach((btn) => {
    btn.classList.toggle('active', btn.dataset.vc === p.voiceMode);
  });

  els.slPitchSt.value = p.pitchSemitones;
  els.valPitchSt.textContent = `${p.pitchSemitones > 0 ? '+' : ''}${p.pitchSemitones.toFixed(1)} st`;

  els.slRobotMix.value = p.robotMix;
  els.valRobotMix.textContent = `${Math.round(p.robotMix * 100)}%`;

  els.slRobotFreq.value = p.robotFreq;
  els.valRobotFreq.textContent = `${Math.round(p.robotFreq)} Hz`;

  els.slBitcrush.value = p.bitcrush;
  els.valBitcrush.textContent = `${Math.round(p.bitcrush * 100)}%`;

  els.slRingMix.value = p.ringMix;
  els.valRingMix.textContent = `${Math.round(p.ringMix * 100)}%`;

  els.slFormantDb.value = p.formantBoostDb;
  els.valFormantDb.textContent = `${p.formantBoostDb > 0 ? '+' : ''}${p.formantBoostDb.toFixed(1)} dB`;

  // Real CC0 Cues
  els.chkClicksEnabled.checked = !!p.clicksEnabled;
  els.introSfxSelect.value = p.introSfx || 'none';
  els.outroSfxSelect.value = p.outroSfx || 'none';

  // Radio / Tape DSP
  els.slHpHz.value = p.hpHz;
  els.valHpHz.textContent = `${Math.round(p.hpHz)} Hz`;

  els.slLpHz.value = p.lpHz;
  els.valLpHz.textContent = `${Math.round(p.lpHz)} Hz`;

  els.slDistortion.value = p.distortion;
  els.valDistortion.textContent = p.distortion.toFixed(2);

  els.slExtraStatic.value = p.extraStatic;
  els.valExtraStatic.textContent = p.extraStatic.toFixed(2);

  els.slHissLevel.value = p.hissLevel;
  els.valHissLevel.textContent = p.hissLevel.toFixed(3);

  els.reverbTypeSelect.value = p.reverbType || 'off';
  els.slReverbMix.value = p.reverbMix;
  els.valReverbMix.textContent = `${Math.round(p.reverbMix * 100)}%`;

  els.chkWowEnabled.checked = !!p.wowEnabled;
  els.wowDepthRow.style.opacity = p.wowEnabled ? '1' : '0.45';
  els.slWowDepth.value = p.wowDepth;
  els.valWowDepth.textContent = `${p.wowDepth.toFixed(2)}x`;

  els.chkAutoNormalize.checked = !!p.autoNormalize;
  els.slVoiceGain.value = p.voiceGain;
  els.valVoiceGain.textContent = `${p.voiceGain.toFixed(2)}x`;

  els.activeFilterBadge.textContent = preset.label;
  if (vc.id !== 'off') {
    els.activeVoiceBadge.textContent = vc.label.split('·')[0].trim();
    els.activeVoiceBadge.classList.remove('hidden');
  } else {
    els.activeVoiceBadge.classList.add('hidden');
  }
}

function setLineOverride(patch) {
  const line = getSelectedLine();
  const current = state.lineOverrides[line.id] || {};
  state.lineOverrides[line.id] = { ...current, ...patch };
  renderFxRack();
  renderLineList();
  updateLiveDspParams();
}

function applyVoiceChangerMode(modeId) {
  const vc = VOICE_CHANGER_MODES[modeId] || VOICE_CHANGER_MODES.off;
  setLineOverride({
    voiceMode: vc.id,
    pitchSemitones: vc.pitchSemitones,
    robotMix: vc.robotMix,
    robotFreq: vc.robotFreq,
    robotFeedback: vc.robotFeedback,
    robotChord: vc.robotChord,
    ringMix: vc.ringMix,
    ringFreq: vc.ringFreq,
    bitcrush: vc.bitcrush,
    formantBoostDb: vc.formantBoostDb,
    formantFreq: vc.formantFreq,
    enhancerOn: vc.enhancerOn
  });
}

function drawTakeWaveform(canvas, take, playheadSec = null) {
  const ctx2d = canvas.getContext('2d');
  const w = canvas.width;
  const h = canvas.height;
  ctx2d.clearRect(0, 0, w, h);

  ctx2d.fillStyle = '#0a0d11';
  ctx2d.fillRect(0, 0, w, h);

  const data = take.audioBuffer.getChannelData(0);
  const dur = take.audioBuffer.duration;
  const trimStartX = (take.trimStart / dur) * w;
  const trimEndX = (take.trimEnd / dur) * w;

  ctx2d.fillStyle = 'rgba(229, 57, 53, 0.14)';
  ctx2d.fillRect(0, 0, trimStartX, h);
  ctx2d.fillRect(trimEndX, 0, w - trimEndX, h);

  ctx2d.strokeStyle = '#1f2936';
  ctx2d.beginPath();
  ctx2d.moveTo(0, h / 2);
  ctx2d.lineTo(w, h / 2);
  ctx2d.stroke();

  const step = Math.max(1, Math.floor(data.length / w));
  const mid = h / 2;
  for (let x = 0; x < w; x++) {
    let min = 1;
    let max = -1;
    const startIdx = x * step;
    for (let i = 0; i < step && startIdx + i < data.length; i++) {
      const v = data[startIdx + i];
      if (v < min) min = v;
      if (v > max) max = v;
    }
    const inTrim = x >= trimStartX && x <= trimEndX;
    ctx2d.fillStyle = inTrim ? '#00e676' : '#3a4a5b';
    const yTop = mid - max * mid * 0.92;
    const yBot = mid - min * mid * 0.92;
    ctx2d.fillRect(x, yTop, 1, Math.max(1.5, yBot - yTop));
  }

  ctx2d.fillStyle = '#f5a623';
  ctx2d.fillRect(trimStartX, 0, 2, h);
  ctx2d.fillRect(trimEndX - 2, 0, 2, h);

  if (playheadSec != null) {
    const px = Math.min(w - 1, Math.max(0, (playheadSec / dur) * w));
    ctx2d.fillStyle = '#ffffff';
    ctx2d.fillRect(px, 0, 2, h);
  }
}

function renderTakes() {
  const line = getSelectedLine();
  const takes = state.takesByLine.get(line.id) || [];
  els.takesCount.textContent = String(takes.length);

  if (takes.length === 0) {
    els.takesList.innerHTML = `<div class="empty-takes">No takes recorded yet. Press <strong>RECORD</strong> (or key <code>R</code>) or drop a WAV/MP3 file here.</div>`;
    return;
  }

  els.takesList.innerHTML = '';
  for (const take of takes) {
    const isPlaying = state.playingTakeId === take.id;
    const trimDur = Math.max(0.05, take.trimEnd - take.trimStart);
    const card = document.createElement('div');
    card.className = `take-card${take.starred ? ' starred' : ''}`;

    card.innerHTML = `
      <div class="take-top">
        <div class="take-title-row">
          <button class="btn-star${take.starred ? ' starred' : ''}" title="Star best take for this line">${take.starred ? '★' : '☆'}</button>
          <div>
            <div class="take-name">${escapeHtml(take.label)}</div>
            <div class="take-meta">${fmtTime(trimDur)} trimmed (raw ${fmtTime(take.duration)}) · peak ${take.peakDb.toFixed(1)} dB</div>
          </div>
        </div>
        <div class="take-actions">
          <button class="btn ${isPlaying ? 'btn-amber' : 'btn-emerald'} btn-xs" data-act="play">${isPlaying ? '■ Stop' : '▶ Play'}</button>
          <div class="ab-group" title="Toggle between Full FX + Voice Changer and Clean Raw voice (works live while playing!)">
            <button class="ab-btn${state.playMode === 'fx' ? ' active-fx' : ''}" data-ab="fx">FX</button>
            <button class="ab-btn${state.playMode === 'raw' ? ' active-raw' : ''}" data-ab="raw">RAW</button>
          </div>
          <button class="btn btn-outline btn-xs" data-act="dl-raw" title="Download clean 16-bit WAV">RAW .wav</button>
          <button class="btn btn-outline btn-xs" data-act="dl-fx" title="Render & download 16-bit WAV with Voice Changer + Radio FX + real CC0 cues baked in">FX .wav</button>
          <button class="btn btn-danger btn-xs" data-act="del" title="Delete take">✕</button>
        </div>
      </div>
      <canvas class="wave-canvas" data-wave-id="${take.id}" width="720" height="58"></canvas>
      <div class="trim-row">
        <div class="trim-control">
          <label>Start</label>
          <input type="range" data-trim="start" min="0" max="${take.duration.toFixed(2)}" step="0.02" value="${take.trimStart.toFixed(2)}" />
          <span>${take.trimStart.toFixed(2)}s</span>
        </div>
        <div class="trim-control">
          <label>End</label>
          <input type="range" data-trim="end" min="0" max="${take.duration.toFixed(2)}" step="0.02" value="${take.trimEnd.toFixed(2)}" />
          <span>${take.trimEnd.toFixed(2)}s</span>
        </div>
        <button class="btn btn-ghost btn-xs" data-act="autotrim" title="Auto-trim leading & trailing silence">Auto-Trim</button>
      </div>
    `;

    card.querySelector('.btn-star').onclick = async () => {
      for (const t of takes) {
        t.starred = t.id === take.id;
        await saveTake({
          id: t.id, lineId: t.lineId, label: t.label, createdAt: t.createdAt,
          starred: t.starred, trimStart: t.trimStart, trimEnd: t.trimEnd, wavBuffer: t.wavBuffer
        });
      }
      renderTakes();
      renderLineList();
    };

    card.querySelector('[data-act="play"]').onclick = () => {
      if (state.playingTakeId === take.id) stopTakePlayback();
      else playTake(take, state.playMode, 0);
    };

    card.querySelectorAll('[data-ab]').forEach((ab) => {
      ab.onclick = () => {
        state.playMode = ab.dataset.ab;
        if (state.playingTakeId === take.id) {
          updateLiveDspParams();
          card.querySelectorAll('[data-ab]').forEach((b) => {
            b.classList.toggle('active-fx', b.dataset.ab === 'fx' && state.playMode === 'fx');
            b.classList.toggle('active-raw', b.dataset.ab === 'raw' && state.playMode === 'raw');
          });
        } else {
          renderTakes();
        }
      };
    });

    card.querySelector('[data-act="dl-raw"]').onclick = () => exportSingleTake(take, 'raw');
    card.querySelector('[data-act="dl-fx"]').onclick = () => exportSingleTake(take, 'fx');
    card.querySelector('[data-act="del"]').onclick = async () => {
      if (state.playingTakeId === take.id) stopTakePlayback();
      await deleteTake(take.id);
      const next = takes.filter((t) => t.id !== take.id);
      if (next.length > 0 && !next.some((t) => t.starred)) next[0].starred = true;
      state.takesByLine.set(line.id, next);
      renderTakes();
      renderLineList();
      updateProgressSummary();
    };

    const canvas = card.querySelector('.wave-canvas');
    drawTakeWaveform(canvas, take);
    canvas.onclick = (e) => {
      const rect = canvas.getBoundingClientRect();
      const ratio = (e.clientX - rect.left) / rect.width;
      const clickSec = ratio * take.duration;
      const offsetInTrim = Math.max(0, clickSec - take.trimStart);
      playTake(take, state.playMode, offsetInTrim);
    };

    const slStart = card.querySelector('[data-trim="start"]');
    const slEnd = card.querySelector('[data-trim="end"]');
    const startSpan = slStart.nextElementSibling;
    const endSpan = slEnd.nextElementSibling;

    const persistTrim = async () => {
      const stats = analyzeSlice(take.audioBuffer, take.trimStart, take.trimEnd);
      take.peakDb = stats.peakDb;
      await saveTake({
        id: take.id, lineId: take.lineId, label: take.label, createdAt: take.createdAt,
        starred: take.starred, trimStart: take.trimStart, trimEnd: take.trimEnd, wavBuffer: take.wavBuffer
      });
    };

    slStart.oninput = () => {
      take.trimStart = Math.min(parseFloat(slStart.value), take.trimEnd - 0.15);
      slStart.value = take.trimStart.toFixed(2);
      startSpan.textContent = `${take.trimStart.toFixed(2)}s`;
      drawTakeWaveform(canvas, take);
    };
    slStart.onchange = persistTrim;

    slEnd.oninput = () => {
      take.trimEnd = Math.max(parseFloat(slEnd.value), take.trimStart + 0.15);
      slEnd.value = take.trimEnd.toFixed(2);
      endSpan.textContent = `${take.trimEnd.toFixed(2)}s`;
      drawTakeWaveform(canvas, take);
    };
    slEnd.onchange = persistTrim;

    card.querySelector('[data-act="autotrim"]').onclick = async () => {
      const t = detectTrimPoints(take.audioBuffer, -40, 0.12);
      take.trimStart = t.trimStart;
      take.trimEnd = t.trimEnd;
      await persistTrim();
      renderTakes();
      showToast('Auto-trimmed silence');
    };

    els.takesList.appendChild(card);
  }
}

function updateProgressSummary() {
  let recordedLines = 0;
  for (const line of state.lines) {
    if ((state.takesByLine.get(line.id) || []).length > 0) recordedLines++;
  }
  els.progressSummary.textContent = `${recordedLines} / ${state.lines.length} lines recorded · Real CC0 Cues + GLaDOS / SCP-079 DSP`;
}

// ---------- LIVE OSCILLOSCOPE + VU METER LOOP ----------
function startMeterLoop() {
  const canvas = els.scopeCanvas;
  const ctx2d = canvas.getContext('2d');
  const buf = new Float32Array(1024);

  const frame = () => {
    const w = canvas.width;
    const h = canvas.height;
    ctx2d.fillStyle = '#0a0d11';
    ctx2d.fillRect(0, 0, w, h);

    ctx2d.strokeStyle = '#1b242f';
    ctx2d.lineWidth = 1;
    ctx2d.beginPath();
    ctx2d.moveTo(0, h / 2);
    ctx2d.lineTo(w, h / 2);
    ctx2d.stroke();

    if (state.micAnalyser) {
      state.micAnalyser.getFloatTimeDomainData(buf);
      let peak = 0;
      for (let i = 0; i < buf.length; i++) {
        const a = Math.abs(buf[i]);
        if (a > peak) peak = a;
      }

      const db = peak > 1e-5 ? 20 * Math.log10(peak) : -96;
      const pct = Math.min(100, Math.max(0, ((db + 54) / 54) * 100));
      els.vuFill.style.width = `${pct.toFixed(1)}%`;
      els.dbReadout.textContent = db < -72 ? '-∞ dB' : `${db.toFixed(1)} dB`;

      const now = performance.now();
      if (pct >= state.peakHold || now - state.peakHoldTime > 1200) {
        state.peakHold = pct;
        state.peakHoldTime = now;
      }
      els.vuPeak.style.left = `${state.peakHold.toFixed(1)}%`;

      if (peak >= 0.98) {
        state.clipped = true;
        els.clipBadge.classList.add('clipped');
      }

      ctx2d.strokeStyle = state.isRecording ? '#ff5252' : '#00e676';
      ctx2d.lineWidth = 1.75;
      ctx2d.beginPath();
      const sliceW = w / buf.length;
      for (let i = 0; i < buf.length; i++) {
        const y = h / 2 - buf[i] * (h * 0.45);
        if (i === 0) ctx2d.moveTo(0, y);
        else ctx2d.lineTo(i * sliceW, y);
      }
      ctx2d.stroke();
    } else {
      els.vuFill.style.width = '0%';
      els.dbReadout.textContent = '-∞ dB';
    }

    requestAnimationFrame(frame);
  };
  requestAnimationFrame(frame);
}

// ---------- IMPORT AUDIO FILE ----------
async function handleAudioImport(file) {
  if (!file) return;
  try {
    const ctx = ensureAudioContext();
    const arrayBuf = await file.arrayBuffer();
    const decoded = await ctx.decodeAudioData(arrayBuf.slice(0));
    const label = file.name.replace(/\.[^.]+$/, '').slice(0, 24);
    await addTakeFromBuffer(getSelectedLine(), decoded, `Import (${label})`);
  } catch (err) {
    console.error(err);
    showToast(`Could not decode audio file: ${err.message || err}`);
  }
}

// ---------- INIT & EVENTS ----------
function populateStaticSelects() {
  els.presetSelect.innerHTML = '';
  for (const p of Object.values(FILTER_PRESETS)) {
    const opt = document.createElement('option');
    opt.value = p.id;
    opt.textContent = p.label;
    els.presetSelect.appendChild(opt);
  }

  els.voiceModeSelect.innerHTML = '';
  for (const vc of Object.values(VOICE_CHANGER_MODES)) {
    const opt = document.createElement('option');
    opt.value = vc.id;
    opt.textContent = vc.label;
    els.voiceModeSelect.appendChild(opt);
  }

  const fillCueSelect = (sel) => {
    sel.innerHTML = '';
    for (const c of Object.values(SFX_CUES)) {
      const opt = document.createElement('option');
      opt.value = c.id;
      opt.textContent = c.label;
      sel.appendChild(opt);
    }
  };
  fillCueSelect(els.introSfxSelect);
  fillCueSelect(els.outroSfxSelect);

  els.customSpeaker.innerHTML = '';
  for (const sp of Object.values(SPEAKERS)) {
    const opt = document.createElement('option');
    opt.value = sp.id;
    opt.textContent = `${sp.name} (${sp.role})`;
    els.customSpeaker.appendChild(opt);
  }
}

function wireEvents() {
  els.btnEnableMic.onclick = () => initMicrophone();
  els.micSelect.onchange = () => { if (state.micStream) initMicrophone(); };
  els.chkNoiseSuppression.onchange = () => { if (state.micStream) initMicrophone(); };

  els.chkLiveMonitor.onchange = async () => {
    state.liveMonitorEnabled = els.chkLiveMonitor.checked;
    if (state.liveMonitorEnabled) {
      if (!state.micStream) {
        const ok = await initMicrophone();
        if (!ok) {
          els.chkLiveMonitor.checked = false;
          state.liveMonitorEnabled = false;
          return;
        }
      } else {
        await connectLiveMonitor();
      }
      showToast('Live FX Monitor ON — wear headphones to prevent feedback!');
    } else {
      disconnectLiveMonitor();
    }
  };

  els.btnRecord.onclick = () => {
    if (state.isRecording) stopRecording();
    else startRecording();
  };

  els.searchLines.oninput = () => {
    state.searchQuery = els.searchLines.value;
    renderLineList();
  };

  els.btnPrevLine.onclick = () => stepLine(-1);
  els.btnNextLine.onclick = () => stepLine(1);

  els.btnEditScript.onclick = async () => {
    const line = getSelectedLine();
    const editing = !els.teleprompterEdit.classList.contains('hidden');
    if (editing) {
      const val = els.teleprompterEdit.value.trim();
      state.scriptEdits[line.id] = val;
      await saveMeta('scriptEdits', state.scriptEdits);
      els.teleprompterEdit.classList.add('hidden');
      els.teleprompterView.classList.remove('hidden');
      els.btnEditScript.textContent = 'Edit Script';
      renderActiveStage();
      showToast('Script saved locally');
    } else {
      els.teleprompterView.classList.add('hidden');
      els.teleprompterEdit.classList.remove('hidden');
      els.teleprompterEdit.focus();
      els.btnEditScript.textContent = 'Save Script';
    }
  };

  els.btnTtsPreview.onclick = () => {
    if (!('speechSynthesis' in window)) {
      showToast('Browser TTS not supported here.');
      return;
    }
    window.speechSynthesis.cancel();
    const line = getSelectedLine();
    const raw = (state.scriptEdits[line.id] ?? line.subtitle).replace(/\[[^\]]+\]/g, '...');
    const utt = new SpeechSynthesisUtterance(raw);
    utt.rate = line.speaker === 'NarratorDispatchTTS' ? 0.96 : 1.0;
    utt.pitch = line.speaker === 'NarratorDispatchTTS' ? 0.85 : 1.0;
    window.speechSynthesis.speak(utt);
    showToast('Playing browser TTS pacing preview...');
  };

  els.fileImportInput.onchange = (e) => {
    const file = e.target.files?.[0];
    if (file) handleAudioImport(file);
    e.target.value = '';
  };

  els.recorderDeck.ondragover = (e) => {
    e.preventDefault();
    els.recorderDeck.classList.add('drag-over');
  };
  els.recorderDeck.ondragleave = () => els.recorderDeck.classList.remove('drag-over');
  els.recorderDeck.ondrop = (e) => {
    e.preventDefault();
    els.recorderDeck.classList.remove('drag-over');
    const file = e.dataTransfer?.files?.[0];
    if (file) handleAudioImport(file);
  };

  // Channel Preset select
  els.presetSelect.onchange = () => {
    const presetId = els.presetSelect.value;
    const p = FILTER_PRESETS[presetId];
    const vc = VOICE_CHANGER_MODES[p.voiceMode || 'off'] || VOICE_CHANGER_MODES.off;
    const line = getSelectedLine();
    const extra = line.extraStatic ?? 0;
    state.lineOverrides[line.id] = {
      presetId,
      hpHz: p.hpHz,
      lpHz: p.lpHz,
      distortion: Math.min(0.75, p.distortion + extra * 0.22),
      extraStatic: extra,
      hissLevel: p.hissLevel,
      reverbType: p.reverbType,
      reverbMix: p.reverbMix,
      wowEnabled: p.wowEnabled,
      wowDepth: p.wowEnabled ? 1.0 : 0.0,
      introSfx: p.introSfx,
      outroSfx: p.outroSfx,
      clicksEnabled: p.introSfx !== 'none' || p.outroSfx !== 'none',
      voiceMode: vc.id,
      pitchSemitones: vc.pitchSemitones,
      robotMix: vc.robotMix,
      robotFreq: vc.robotFreq,
      robotFeedback: vc.robotFeedback,
      robotChord: vc.robotChord,
      ringMix: vc.ringMix,
      ringFreq: vc.ringFreq,
      bitcrush: vc.bitcrush,
      formantBoostDb: vc.formantBoostDb,
      formantFreq: vc.formantFreq,
      enhancerOn: vc.enhancerOn
    };
    renderFxRack();
    renderLineList();
    updateLiveDspParams();
  };

  // Heavy Voice Changer quick pills & dropdown & sliders
  els.quickAiPills.querySelectorAll('.ai-pill').forEach((btn) => {
    btn.onclick = () => {
      applyVoiceChangerMode(btn.dataset.vc);
      showToast(`Voice Changer: ${VOICE_CHANGER_MODES[btn.dataset.vc].label}`);
    };
  });
  els.voiceModeSelect.onchange = () => applyVoiceChangerMode(els.voiceModeSelect.value);
  els.slPitchSt.oninput = () => setLineOverride({ pitchSemitones: parseFloat(els.slPitchSt.value) });
  els.slRobotMix.oninput = () => setLineOverride({ robotMix: parseFloat(els.slRobotMix.value) });
  els.slRobotFreq.oninput = () => setLineOverride({ robotFreq: parseFloat(els.slRobotFreq.value) });
  els.slBitcrush.oninput = () => setLineOverride({ bitcrush: parseFloat(els.slBitcrush.value) });
  els.slRingMix.oninput = () => setLineOverride({ ringMix: parseFloat(els.slRingMix.value) });
  els.slFormantDb.oninput = () => setLineOverride({ formantBoostDb: parseFloat(els.slFormantDb.value) });

  // Real CC0 Cues
  els.chkClicksEnabled.onchange = () => setLineOverride({ clicksEnabled: els.chkClicksEnabled.checked });
  els.introSfxSelect.onchange = () => {
    setLineOverride({ introSfx: els.introSfxSelect.value, clicksEnabled: true });
    previewCueSfx(els.introSfxSelect.value);
  };
  els.outroSfxSelect.onchange = () => {
    setLineOverride({ outroSfx: els.outroSfxSelect.value, clicksEnabled: true });
    previewCueSfx(els.outroSfxSelect.value);
  };
  els.btnPreviewIntro.onclick = () => previewCueSfx(els.introSfxSelect.value);
  els.btnPreviewOutro.onclick = () => previewCueSfx(els.outroSfxSelect.value);

  // Radio / Tape sliders
  els.slHpHz.oninput = () => setLineOverride({ hpHz: parseFloat(els.slHpHz.value) });
  els.slLpHz.oninput = () => setLineOverride({ lpHz: parseFloat(els.slLpHz.value) });
  els.slDistortion.oninput = () => setLineOverride({ distortion: parseFloat(els.slDistortion.value) });
  els.slExtraStatic.oninput = () => setLineOverride({ extraStatic: parseFloat(els.slExtraStatic.value) });
  els.slHissLevel.oninput = () => setLineOverride({ hissLevel: parseFloat(els.slHissLevel.value) });
  els.reverbTypeSelect.onchange = () => {
    const rt = els.reverbTypeSelect.value;
    const mix = rt === 'off' ? 0 : Math.max(0.22, parseFloat(els.slReverbMix.value));
    setLineOverride({ reverbType: rt, reverbMix: mix });
  };
  els.slReverbMix.oninput = () => setLineOverride({ reverbMix: parseFloat(els.slReverbMix.value) });
  els.chkWowEnabled.onchange = () => {
    const on = els.chkWowEnabled.checked;
    setLineOverride({ wowEnabled: on, wowDepth: on ? Math.max(0.8, parseFloat(els.slWowDepth.value) || 1.0) : 0 });
  };
  els.slWowDepth.oninput = () => setLineOverride({ wowDepth: parseFloat(els.slWowDepth.value), wowEnabled: parseFloat(els.slWowDepth.value) > 0 });
  els.chkAutoNormalize.onchange = () => setLineOverride({ autoNormalize: els.chkAutoNormalize.checked });
  els.slVoiceGain.oninput = () => setLineOverride({ voiceGain: parseFloat(els.slVoiceGain.value) });

  els.btnResetPreset.onclick = () => {
    const line = getSelectedLine();
    delete state.lineOverrides[line.id];
    renderFxRack();
    renderLineList();
    updateLiveDspParams();
    showToast('Reset FX to line default');
  };

  els.btnCopyUnitySpec.onclick = async () => {
    const p = getLineParams(getSelectedLine());
    const reverbEnum = { off: 'AudioReverbPreset.Off', room: 'AudioReverbPreset.Room', hallway: 'AudioReverbPreset.Hallway', bathroom: 'AudioReverbPreset.Bathroom' }[p.reverbType] || 'AudioReverbPreset.Off';
    const snippet = `SetDsp(hpHz: ${Math.round(p.hpHz)}f, lpHz: ${Math.round(p.lpHz)}f, dist: ${p.distortion.toFixed(2)}f, reverb: ${reverbEnum}, reverbOn: ${p.reverbType !== 'off'}); // voiceMode=${p.voiceMode}, intro=${p.introSfx}, outro=${p.outroSfx}`;
    try {
      await navigator.clipboard.writeText(snippet);
      showToast('Copied Unity preset spec to clipboard!');
    } catch {
      showToast(snippet, 5000);
    }
  };

  els.btnExportZipRaw.onclick = () => exportBatchZip('raw');
  els.btnExportZipFx.onclick = () => exportBatchZip('fx');

  const closeModal = () => els.customModal.classList.add('hidden');
  els.btnAddCustomLine.onclick = () => {
    els.customTitle.value = '';
    els.customScript.value = '';
    els.customModal.classList.remove('hidden');
    els.customTitle.focus();
  };
  els.btnCloseModal.onclick = closeModal;
  els.btnCancelCustom.onclick = closeModal;
  els.btnCreateCustom.onclick = async () => {
    const spId = els.customSpeaker.value;
    const sp = SPEAKERS[spId] || SPEAKERS.Engineer1;
    const customCount = state.lines.filter((l) => l.custom).length + 1;
    const id = `CUSTOM-${String(customCount).padStart(2, '0')}`;
    const title = els.customTitle.value.trim() || `Freestyle · ${sp.shortName}`;
    const subtitle = els.customScript.value.trim() || 'Freestyle voice test line.';
    const newLine = {
      id,
      fileName: `REC_Custom_${String(customCount).padStart(2, '0')}_${spId}`,
      title,
      act: 'Custom',
      unlockFloorId: 'custom',
      speaker: spId,
      filterPreset: sp.defaultPreset,
      extraStatic: 0.08,
      cueNote: sp.direction,
      subtitle,
      custom: true
    };
    state.lines.push(newLine);
    await saveMeta('customLines', state.lines.filter((l) => l.custom));
    closeModal();
    renderSpeakerTabs();
    selectLine(newLine.id);
    updateProgressSummary();
    showToast(`Added ${id}`);
  };

  window.addEventListener('keydown', (e) => {
    const tag = document.activeElement?.tagName;
    if (tag === 'INPUT' || tag === 'TEXTAREA' || tag === 'SELECT') return;
    if (e.key === 'r' || e.key === 'R') {
      e.preventDefault();
      if (state.isRecording) stopRecording();
      else startRecording();
    } else if (e.key === ' ' && !state.isRecording) {
      const takes = state.takesByLine.get(getSelectedLine().id) || [];
      if (takes.length > 0) {
        e.preventDefault();
        const chosen = takes.find((t) => t.starred) || takes[0];
        if (state.playingTakeId) stopTakePlayback();
        else playTake(chosen, state.playMode, 0);
      }
    } else if (e.altKey && e.key === 'ArrowUp') {
      e.preventDefault();
      stepLine(-1);
    } else if (e.altKey && e.key === 'ArrowDown') {
      e.preventDefault();
      stepLine(1);
    }
  });
}

function stepLine(delta) {
  const list = getFilteredLines();
  if (list.length === 0) return;
  const idx = list.findIndex((l) => l.id === state.selectedLineId);
  const nextIdx = (idx + delta + list.length) % list.length;
  selectLine(list[nextIdx].id);
}

async function hydrateFromStorage() {
  try {
    const customLines = await loadMeta('customLines', []);
    if (Array.isArray(customLines) && customLines.length > 0) {
      state.lines = [...RECORDING_LINES, ...customLines];
    }
    const edits = await loadMeta('scriptEdits', {});
    if (edits && typeof edits === 'object') {
      state.scriptEdits = edits;
    }

    const savedTakes = await getAllTakes();
    if (savedTakes.length > 0) {
      const ctx = ensureAudioContext();
      for (const rec of savedTakes) {
        try {
          const decoded = await ctx.decodeAudioData(rec.wavBuffer.slice(0));
          const stats = analyzeSlice(decoded, rec.trimStart, rec.trimEnd);
          const take = {
            ...rec,
            duration: decoded.duration,
            peakDb: stats.peakDb,
            audioBuffer: decoded
          };
          const arr = state.takesByLine.get(rec.lineId) || [];
          arr.push(take);
          state.takesByLine.set(rec.lineId, arr);
        } catch (err) {
          console.warn('Skipping unreadable stored take', rec.id, err);
        }
      }
      for (const arr of state.takesByLine.values()) {
        arr.sort((a, b) => b.createdAt - a.createdAt);
      }
    }
  } catch (err) {
    console.warn('IndexedDB load warning:', err);
  }
}

async function bootstrap() {
  populateStaticSelects();
  wireEvents();
  await hydrateFromStorage();
  await refreshMicList();
  renderSpeakerTabs();
  selectLine(state.selectedLineId);
  updateProgressSummary();
  startMeterLoop();
}

bootstrap();
