// All of the Lights — Real-Time Heavy Voice Changer AudioWorklet
// Implements:
//  1) Dual-head Hann-windowed granular Pitch Shifter (-12 .. +12 semitones)
//  2) Tuned Dual-Harmonic Metallic Comb Resonator (GLaDOS robotic chord / SCP-079 tube resonance)
//  3) Carrier Ring Modulator (metallic / hostile AI grit)
//  4) Sample-Rate Decimator & Bitcrusher (authentic 1980s SCP-079 8-bit CRT speech crunch)

class VoiceChangerProcessor extends AudioWorkletProcessor {
  static get parameterDescriptors() {
    return [
      { name: 'bypass', defaultValue: 1, minValue: 0, maxValue: 1, automationRate: 'k-rate' },
      { name: 'pitchSemitones', defaultValue: 0, minValue: -12, maxValue: 12, automationRate: 'k-rate' },
      { name: 'robotMix', defaultValue: 0, minValue: 0, maxValue: 1, automationRate: 'k-rate' },
      { name: 'robotFreq', defaultValue: 145, minValue: 50, maxValue: 320, automationRate: 'k-rate' },
      { name: 'robotFeedback', defaultValue: 0.78, minValue: 0, maxValue: 0.94, automationRate: 'k-rate' },
      { name: 'robotChord', defaultValue: 0.35, minValue: 0, maxValue: 1, automationRate: 'k-rate' },
      { name: 'ringMix', defaultValue: 0, minValue: 0, maxValue: 1, automationRate: 'k-rate' },
      { name: 'ringFreq', defaultValue: 72, minValue: 20, maxValue: 360, automationRate: 'k-rate' },
      { name: 'bitcrush', defaultValue: 0, minValue: 0, maxValue: 1, automationRate: 'k-rate' }
    ];
  }

  constructor() {
    super();
    const sr = sampleRate;

    // Granular pitch-shifter circular buffer
    this.psBufSize = 16384;
    this.psBuf = new Float32Array(this.psBufSize);
    this.psWrite = 0;
    this.psWin = Math.floor(sr * 0.044); // 44ms smooth voice grain
    this.psPhase = 0;

    // Dual tuned metallic comb resonator buffers (root f0 + harmonic fifth 1.498*f0)
    this.combBufSize = Math.ceil(sr / 35) + 8;
    this.comb1 = new Float32Array(this.combBufSize);
    this.comb2 = new Float32Array(this.combBufSize);
    this.combIdx = 0;
    this.combLp1 = 0;
    this.combLp2 = 0;

    // Ring-mod oscillator phase
    this.ringPhase = 0;

    // Sample-rate decimator state
    this.holdCounter = 0;
    this.holdSample = 0;
  }

  process(inputs, outputs, parameters) {
    const input = inputs[0]?.[0];
    const output = outputs[0]?.[0];
    if (!output) return true;
    if (!input) {
      output.fill(0);
      return true;
    }

    const bypass = parameters.bypass[0] >= 0.5;
    if (bypass) {
      output.set(input);
      return true;
    }

    const sr = sampleRate;
    const pitchSt = parameters.pitchSemitones[0];
    const pitchRatio = Math.pow(2, pitchSt / 12);
    const doPitch = Math.abs(pitchSt) > 0.05;

    const robotMix = parameters.robotMix[0];
    const robotFreq = Math.max(45, Math.min(340, parameters.robotFreq[0]));
    const robotFb = Math.max(0, Math.min(0.93, parameters.robotFeedback[0]));
    const robotChord = parameters.robotChord[0];

    const ringMix = parameters.ringMix[0];
    const ringFreq = Math.max(18, Math.min(400, parameters.ringFreq[0]));
    const ringInc = (2 * Math.PI * ringFreq) / sr;

    const crush = parameters.bitcrush[0];
    // Map crush [0..1] -> downsample step [1..9] (~48kHz down to ~5.3kHz) & bit steps [1024..14]
    const downsampleStep = crush > 0.02 ? (1 + crush * crush * 8.0) : 1;
    const quantLevels = crush > 0.02 ? Math.max(12, Math.round(Math.pow(2, 10 - crush * 6.2))) : 0;

    const d1 = Math.max(16, Math.min(this.combBufSize - 2, Math.round(sr / robotFreq)));
    const d2 = Math.max(16, Math.min(this.combBufSize - 2, Math.round(sr / (robotFreq * 1.498))));

    const psBuf = this.psBuf;
    const psMask = this.psBufSize - 1;
    const psWin = this.psWin;
    const phaseStep = (1 - pitchRatio) / psWin;

    for (let i = 0; i < input.length; i++) {
      let x = input[i];

      // 1) Granular Pitch Shifter (2 overlapping Hann-windowed read heads)
      psBuf[this.psWrite] = x;
      if (doPitch) {
        const p1 = this.psPhase;
        const p2 = p1 >= 0.5 ? p1 - 0.5 : p1 + 0.5;

        const delay1 = p1 * psWin;
        const delay2 = p2 * psWin;

        const r1 = (this.psWrite - delay1 + this.psBufSize) % this.psBufSize;
        const r2 = (this.psWrite - delay2 + this.psBufSize) % this.psBufSize;
        const i1 = r1 | 0;
        const f1 = r1 - i1;
        const s1 = psBuf[i1] * (1 - f1) + psBuf[(i1 + 1) & psMask] * f1;

        const i2 = r2 | 0;
        const f2 = r2 - i2;
        const s2 = psBuf[i2] * (1 - f2) + psBuf[(i2 + 1) & psMask] * f2;

        // Hann window sum = 1.0 when 0.5 phase apart
        const w1 = 0.5 * (1 - Math.cos(2 * Math.PI * p1));
        const w2 = 0.5 * (1 - Math.cos(2 * Math.PI * p2));
        x = s1 * w1 + s2 * w2;

        this.psPhase += phaseStep;
        if (this.psPhase >= 1) this.psPhase -= 1;
        else if (this.psPhase < 0) this.psPhase += 1;
      }
      this.psWrite = (this.psWrite + 1) & psMask;

      // 2) Dual Tuned Metallic Comb Resonator (GLaDOS vocal-chord lock / SCP-079 metallic pipe)
      if (robotMix > 0.005) {
        let rIdx1 = this.combIdx - d1;
        if (rIdx1 < 0) rIdx1 += this.combBufSize;
        let rIdx2 = this.combIdx - d2;
        if (rIdx2 < 0) rIdx2 += this.combBufSize;

        const c1Out = this.comb1[rIdx1];
        const c2Out = this.comb2[rIdx2];

        // Gentle damping LP in feedback loop so metallic sheen stays silky, never runaway screech
        this.combLp1 = this.combLp1 * 0.28 + c1Out * 0.72;
        this.combLp2 = this.combLp2 * 0.34 + c2Out * 0.66;

        this.comb1[this.combIdx] = Math.tanh(x + this.combLp1 * robotFb);
        this.comb2[this.combIdx] = Math.tanh(x + this.combLp2 * (robotFb * 0.92));

        const combSum = (c1Out * (1 - robotChord * 0.35) + c2Out * (robotChord * 0.55)) * 0.72;
        x = x * (1 - robotMix * 0.72) + combSum * robotMix;
      } else {
        this.comb1[this.combIdx] = 0;
        this.comb2[this.combIdx] = 0;
      }
      this.combIdx++;
      if (this.combIdx >= this.combBufSize) this.combIdx = 0;

      // 3) Carrier Ring Modulator (sine + touch of odd harmonic for hostile AI grit)
      if (ringMix > 0.005) {
        const carrier = Math.sin(this.ringPhase) * 0.8 + Math.sin(this.ringPhase * 3) * 0.2;
        const modded = x * carrier * 1.35;
        x = x * (1 - ringMix * 0.85) + modded * ringMix;
        this.ringPhase += ringInc;
        if (this.ringPhase > 6.2831853) this.ringPhase -= 6.2831853;
      }

      // 4) Sample-Rate Decimation + Bitcrushing (SCP-079 8-bit CRT speech)
      if (crush > 0.02) {
        this.holdCounter += 1;
        if (this.holdCounter >= downsampleStep) {
          this.holdCounter -= downsampleStep;
          const q = Math.round(x * quantLevels) / quantLevels;
          this.holdSample = q;
        }
        x = this.holdSample;
      }

      output[i] = Math.max(-0.98, Math.min(0.98, x));
    }

    return true;
  }
}

registerProcessor('voice-changer-processor', VoiceChangerProcessor);
