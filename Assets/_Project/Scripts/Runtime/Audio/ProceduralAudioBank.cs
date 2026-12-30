using UnityEngine;

namespace AllOfTheLights
{
    public enum FootstepSurface
    {
        Tile,
        Carpet,
        Concrete,
        Grass,
        Wood,
        Water,
        DeepWater,
        Metal
    }

    /// <summary>
    /// Generates lightweight procedural placeholder SFX at runtime so the greybox core loop
    /// has immediate spatial horror feedback without requiring external audio assets.
    /// </summary>
    public static class ProceduralAudioBank
    {
        private const int SampleRate = 22050;
        private static bool _initialized;

        private static AudioClip _switchOffClip;
        private static AudioClip _flashlightOnClip;
        private static AudioClip _flashlightOffClip;
        private static AudioClip _doorOpenClip;
        private static AudioClip _doorCloseClip;
        private static AudioClip _lockedRattleClip;
        private static AudioClip _footstepClip;
        private static AudioClip _ventAlarmClip;
        private static AudioClip _elevatorDingClip;
        private static AudioClip _elevatorLockedClip;
        private static AudioClip _elevatorDoorsClip;
        private static AudioClip _fogLoopClip;
        private static AudioClip _heartbeatClip;
        private static AudioClip _doorSeepClip;
        private static AudioClip _elevatorRideLoopClip;
        private static AudioClip _intercomChimeClip;
        private static AudioClip _elevatorButtonClickClip;
        private static AudioClip _elevatorPanelExpandClip;
        private static AudioClip _elevatorAlarmClip;
        private static AudioClip _watcherBreathClip;
        private static AudioClip _watcherSpiralCueClip;
        private static AudioClip _watcherIntroSwarmClip;
        private static AudioClip _watcherBoltUnlockClip;
        private static AudioClip _elevatorSlamCrackClip;
        private static AudioClip _cableCreakLoopClip;
        private static AudioClip _shaftWindRoarLoopClip;
        private static AudioClip _fallImpactThudClip;
        private static AudioClip _wakeUpBreathClip;
        private static AudioClip _fluorescentHumLoopClip;
        private static AudioClip _neckSnapCrackClip;
        private static AudioClip _weepingMoveLoopClip;
        private static AudioClip _weepingFreezeLockClip;
        private static AudioClip _weepingStartScrapeClip;

        // Optional real recorded SFX overrides (registered by GameLoopManager at Awake)
        private static AudioClip[] _customFootsteps;
        private static int _lastFootstepIndex = -1;
        private static AudioClip _customDoorClip;
        private static AudioClip _customGasReleaseClip;
        private static AudioClip _customPowerDownClip;
        private static AudioClip _customElevatorDingClip;
        private static AudioClip _customElevatorRideLoopClip;
        private static AudioClip _customFogHissLoopClip;
        private static AudioClip _customQuietOfficeLoopClip;
        private static AudioClip _customHeartbeatLoopClip;
        private static AudioClip _customElevatorDoorsClip;
        private static AudioClip _customElevatorSlamCrackClip;
        private static AudioClip _customCableCreakLoopClip;
        private static AudioClip _customShaftWindRoarLoopClip;
        private static AudioClip _customFallImpactThudClip;
        private static AudioClip _customWakeUpBreathClip;
        private static AudioClip _customEarRingLoopClip;
        private static AudioClip _customFluorescentHumLoopClip;
        private static AudioClip _customFallWhooshClip;
        private static AudioClip _customElevRailLoopClip;
        private static AudioClip _customRailScrapeClip;
        private static AudioClip _customDisturbingVoicesClip;
        private static AudioClip _customWatcherBreathClip;
        private static AudioClip _customDistantKnockClip;
        private static AudioClip _customJumpscareStingClip;
        private static AudioClip _customLockedRattleClip;
        private static AudioClip _customElevButtonClickClip;
        private static AudioClip _customElevLockedBuzzClip;
        private static AudioClip _customPanelExpandMechClip;
        private static AudioClip _customElevAlarmClip;
        private static AudioClip _customWatcherSwarmClip;
        private static AudioClip _customDoorSeepClip;
        private static AudioClip _customBoltUnlockClip;
        private static AudioClip _customSwitchPullDragClip;
        private static AudioClip _customWeepingStepClip;
        private static AudioClip _customDoorCrashClip;
        private static AudioClip _customWeepingNeckSnapClip;
        private static AudioClip _doorOpenSlice;
        private static AudioClip _doorCloseSlice;

        private static readonly System.Collections.Generic.Dictionary<FootstepSurface, AudioClip[]> _surfaceStepSlices =
            new System.Collections.Generic.Dictionary<FootstepSurface, AudioClip[]>();
        private static readonly System.Collections.Generic.Dictionary<FootstepSurface, int> _lastSurfaceStepIdx =
            new System.Collections.Generic.Dictionary<FootstepSurface, int>();

        public static void RegisterCustomClips(
            AudioClip[] footsteps,
            AudioClip doorClip,
            AudioClip gasReleaseClip,
            AudioClip powerDownClip = null,
            AudioClip elevatorDingClip = null,
            AudioClip elevatorRideLoopClip = null,
            AudioClip fogHissLoopClip = null,
            AudioClip quietOfficeLoopClip = null,
            AudioClip heartbeatLoopClip = null,
            AudioClip elevatorDoorsClip = null,
            AudioClip elevatorSlamCrackClip = null,
            AudioClip cableCreakLoopClip = null,
            AudioClip shaftWindRoarLoopClip = null,
            AudioClip fallImpactThudClip = null,
            AudioClip wakeUpBreathClip = null,
            AudioClip earRingLoopClip = null,
            AudioClip fluorescentHumLoopClip = null,
            AudioClip fallWhooshClip = null,
            AudioClip elevRailLoopClip = null,
            AudioClip railScrapeClip = null)
        {
            _customFootsteps = footsteps;
            _lastFootstepIndex = -1;
            _customDoorClip = doorClip;
            _doorOpenSlice = null;
            _doorCloseSlice = null;
            TrySplitDoorClip(doorClip);
            _customGasReleaseClip = gasReleaseClip;
            _customPowerDownClip = powerDownClip;
            _customElevatorDingClip = elevatorDingClip;
            _customElevatorRideLoopClip = elevatorRideLoopClip;
            _customFogHissLoopClip = fogHissLoopClip;
            _customQuietOfficeLoopClip = quietOfficeLoopClip;
            _customHeartbeatLoopClip = heartbeatLoopClip;
            _customElevatorDoorsClip = elevatorDoorsClip;
            _customElevatorSlamCrackClip = elevatorSlamCrackClip;
            _customCableCreakLoopClip = cableCreakLoopClip;
            _customShaftWindRoarLoopClip = shaftWindRoarLoopClip;
            _customFallImpactThudClip = fallImpactThudClip;
            _customWakeUpBreathClip = wakeUpBreathClip;
            _customEarRingLoopClip = earRingLoopClip;
            _customFluorescentHumLoopClip = fluorescentHumLoopClip;
            _customFallWhooshClip = fallWhooshClip;
            _customElevRailLoopClip = elevRailLoopClip;
            _customRailScrapeClip = railScrapeClip;
        }

        public static void RegisterExtraAudio(
            AudioClip deepWaterStepClip,
            AudioClip disturbingVoicesClip,
            AudioClip watcherBreathClip = null,
            AudioClip distantKnockClip = null)
        {
            if (deepWaterStepClip != null)
                TrySliceAndStore(FootstepSurface.DeepWater, deepWaterStepClip, 0.48f, 0.020f, maxSlices: 4);
            if (disturbingVoicesClip != null)
                _customDisturbingVoicesClip = disturbingVoicesClip;
            if (watcherBreathClip != null)
                _customWatcherBreathClip = watcherBreathClip;
            if (distantKnockClip != null)
                _customDistantKnockClip = distantKnockClip;
        }

        public static void PlayDisturbingVoices(Vector3 pos, float volume = 0.85f)
        {
            if (_customDisturbingVoicesClip != null)
                Play3D(_customDisturbingVoicesClip, pos, Mathf.Clamp01(volume), Random.Range(0.95f, 1.05f), 22f);
        }

        public static void RegisterMoreSfx(
            AudioClip jumpscareSting,
            AudioClip lockedDoorRattle,
            AudioClip elevButtonClick,
            AudioClip elevLockedBuzz,
            AudioClip panelExpandMech,
            AudioClip elevAlarm,
            AudioClip watcherSwarm)
        {
            _customJumpscareStingClip  = TrimClipOnset(jumpscareSting,   "JumpscareStingTrim",   maxDurSec: 5.5f, onsetFrac: 0.14f, targetPeak: 0.92f);
            _customLockedRattleClip    = TrimClipOnset(lockedDoorRattle, "LockedRattleTrim",     maxDurSec: 1.35f, onsetFrac: 0.16f, targetPeak: 0.85f);
            _customElevButtonClickClip = TrimClipOnset(elevButtonClick,  "ElevButtonClickTrim",  maxDurSec: 0.45f, onsetFrac: 0.18f, targetPeak: 0.85f);
            _customElevLockedBuzzClip  = TrimClipOnset(elevLockedBuzz,   "ElevLockedBuzzTrim",   maxDurSec: 0.50f, onsetFrac: 0.15f, targetPeak: 0.82f);
            _customPanelExpandMechClip = TrimClipOnset(panelExpandMech,  "PanelExpandMechTrim",  maxDurSec: 1.90f, onsetFrac: 0.14f, targetPeak: 0.88f);
            _customElevAlarmClip       = TrimClipOnset(elevAlarm,        "ElevAlarmBurstTrim",   maxDurSec: 4.20f, onsetFrac: 0.15f, targetPeak: 0.80f);
            _customWatcherSwarmClip    = watcherSwarm;
        }

        public static void RegisterMicroSfx(
            AudioClip doorSeep,
            AudioClip boltUnlock,
            AudioClip switchPullDrag,
            AudioClip weepingStep = null,
            AudioClip doorCrash = null,
            AudioClip weepingNeckSnap = null)
        {
            _customDoorSeepClip        = TrimClipOnset(doorSeep,        "DoorSeepTrim",        maxDurSec: 1.40f, onsetFrac: 0.12f, targetPeak: 0.72f);
            _customBoltUnlockClip      = TrimClipOnset(boltUnlock,      "BoltUnlockTrim",      maxDurSec: 1.10f, onsetFrac: 0.14f, targetPeak: 0.86f);
            _customSwitchPullDragClip  = TrimClipOnset(switchPullDrag,  "SwitchPullDragTrim",  maxDurSec: 0.65f, onsetFrac: 0.14f, targetPeak: 0.84f);
            _customWeepingStepClip     = TrimClipOnset(weepingStep,     "WeepingStepTrim",     maxDurSec: 6.00f, onsetFrac: 0.08f, targetPeak: 0.90f);
            _customDoorCrashClip       = TrimClipOnset(doorCrash,       "DoorCrashTrim",       maxDurSec: 3.50f, onsetFrac: 0.10f, targetPeak: 0.95f);
            _customWeepingNeckSnapClip = TrimClipOnset(weepingNeckSnap, "WeepingNeckSnapTrim", maxDurSec: 2.50f, onsetFrac: 0.10f, targetPeak: 0.96f);
        }

        private static AudioClip TrimClipOnset(AudioClip src, string clipName, float maxDurSec, float onsetFrac, float targetPeak)
        {
            if (src == null || src.loadState == AudioDataLoadState.Failed) return src;
            try
            {
                int ch = Mathf.Max(1, src.channels);
                int sr = src.frequency;
                int total = src.samples;
                int readFrames = Mathf.Min(total, Mathf.RoundToInt(sr * (maxDurSec + 2.0f)));
                float[] raw = new float[readFrames * ch];
                if (!src.GetData(raw, 0)) return src;
                int endFrame = Mathf.Min(readFrames, Mathf.RoundToInt(sr * maxDurSec) + sr / 2);
                var trimmed = ExtractMonoTrimmed(raw, ch, sr, 0, endFrame, clipName, onsetFrac, targetPeak);
                return trimmed != null ? trimmed : src;
            }
            catch (System.Exception)
            {
                return src;
            }
        }

        public static void PlayJumpscareSting(Vector3 pos, float volume = 0.95f)
        {
            if (_customJumpscareStingClip != null)
                Play3D(_customJumpscareStingClip, pos, Mathf.Clamp01(volume), Random.Range(0.97f, 1.03f), 32f);
            else
                PlayPowerDown(pos, volume);
        }

        public static void PlayDistantKnock(Vector3 pos, float volume = 0.55f)
        {
            if (_customDistantKnockClip != null)
                Play3D(_customDistantKnockClip, pos, Mathf.Clamp01(volume), Random.Range(0.86f, 0.98f), 26f);
        }

        public static void PlayWeepingGlideScrape(Vector3 pos, float volume = 0.28f)
        {
            if (_customSwitchPullDragClip != null)
                Play3D(_customSwitchPullDragClip, pos, Mathf.Clamp01(volume), Random.Range(0.76f, 0.92f), 18f);
            else
            {
                if (_weepingStartScrapeClip == null) _weepingStartScrapeClip = GenerateWeepingStartScrapeClip();
                Play3D(_weepingStartScrapeClip, pos, Mathf.Clamp01(volume), Random.Range(0.92f, 1.08f), 18f);
            }
        }

        public static AudioClip GetWeepingMoveLoopClip()
        {
            if (_customWeepingStepClip != null)
                return _customWeepingStepClip;
            if (_weepingMoveLoopClip == null)
                _weepingMoveLoopClip = GenerateWeepingMoveLoopClip();
            return _weepingMoveLoopClip;
        }

        public static void PlayWeepingFreezeLock(Vector3 pos, float volume = 0.68f)
        {
            if (_weepingFreezeLockClip == null)
                _weepingFreezeLockClip = GenerateWeepingFreezeLockClip();
            Play3D(_weepingFreezeLockClip, pos, Mathf.Clamp01(volume), Random.Range(0.94f, 1.06f), 22f);
        }

        public static void PlayDoorImpactCrash(Vector3 pos, float volume = 0.85f)
        {
            if (_customDoorCrashClip != null)
            {
                Play3D(_customDoorCrashClip, pos, Mathf.Clamp01(volume), Random.Range(0.95f, 1.03f), 26f);
                // Layer subtle heavy steel-door slam punch underneath Freesound #244421!
                var crack = ElevatorSlamCrackClip;
                if (crack != null) Play3D(crack, pos, Mathf.Clamp01(volume * 0.42f), 0.88f, 22f);
                return;
            }
            var thud = FallImpactThudClip;
            if (thud != null) Play3D(thud, pos, Mathf.Clamp01(volume), 0.92f, 22f);
            var fallbackCrack = ElevatorSlamCrackClip;
            if (fallbackCrack != null) Play3D(fallbackCrack, pos, Mathf.Clamp01(volume * 0.65f), 0.88f, 22f);
        }

        /// <summary>
        /// Cue #1 (Hybrid Agile Tap + Dry Brass Hinge Creak + Ceramic Whisper):
        /// Loopable spatial audio while Weeping Angel stalks in the dark — designed for 0ms hard-cut on freeze!
        /// </summary>
        private static AudioClip GenerateWeepingMoveLoopClip()
        {
            int sr = SampleRate;
            float dur = 1.60f; // 8 brisk porcelain-tip strides over 1.6s (agile ~5 steps/sec!)
            int len = Mathf.RoundToInt(sr * dur);
            float[] data = new float[len];
            var rng = new System.Random(7331);

            float[] tapTimes = { 0.04f, 0.23f, 0.43f, 0.62f, 0.84f, 1.03f, 1.24f, 1.43f };
            float[] tapFreqs = { 2150f, 1890f, 2280f, 1940f, 2080f, 1850f, 2310f, 1980f };
            float[] tapAmps  = { 0.82f, 0.68f, 0.88f, 0.72f, 0.85f, 0.70f, 0.90f, 0.74f };

            float lp = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)sr;
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = lp * 0.78f + white * 0.22f;
                float hp = white - lp;

                // 1. Continuous faint dry ceramic-on-concrete whisper bed
                float bed = hp * 0.075f * (0.75f + 0.25f * Mathf.Sin(t * 2f * Mathf.PI * 2.5f));

                // 2. Crisp agile porcelain/slate pointed-foot hard taps
                float taps = 0f;
                for (int k = 0; k < tapTimes.Length; k++)
                {
                    float dt = t - tapTimes[k];
                    if (dt < 0f) dt += dur;
                    if (dt < 0.09f)
                    {
                        float env = Mathf.Exp(-dt * 68f);
                        float click = (Mathf.Sin(dt * 2f * Mathf.PI * tapFreqs[k]) * 0.48f
                                     + Mathf.Sin(dt * 2f * Mathf.PI * (tapFreqs[k] * 1.63f)) * 0.26f
                                     + hp * 0.55f) * env * tapAmps[k];
                        float heel = Mathf.Sin(dt * 2f * Mathf.PI * 290f) * Mathf.Exp(-dt * 45f) * 0.24f * tapAmps[k];
                        taps += click + heel;
                    }
                }

                // 3. Subtle dry metallic brass-hinge creak bursts twice per loop
                float creak = 0f;
                float[] creakStarts = { 0.16f, 0.96f };
                for (int c = 0; c < creakStarts.Length; c++)
                {
                    float dt = t - creakStarts[c];
                    if (dt >= 0f && dt < 0.22f)
                    {
                        float env = Mathf.Sin((dt / 0.22f) * Mathf.PI);
                        float f = Mathf.Lerp(920f, 1340f, dt / 0.22f) + Mathf.Sin(dt * 95f) * 55f;
                        creak += (Mathf.Sin(dt * 2f * Mathf.PI * f) * 0.16f + Mathf.Sin(dt * 2f * Mathf.PI * f * 2.12f) * 0.09f) * env;
                    }
                }

                data[i] = Mathf.Clamp((bed + taps * 0.72f + creak) * 0.85f, -0.96f, 0.96f);
            }

            var clip = AudioClip.Create("SFX_WeepingMoveLoop", len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>
        /// Cue #2 (0ms Hard-Cut Mechanical Lock Click):
        /// Crisp porcelain-and-brass latch "KLAK!" when flashlight/light freezes her mid-stride.
        /// </summary>
        private static AudioClip GenerateWeepingFreezeLockClip()
        {
            int sr = SampleRate;
            int len = Mathf.RoundToInt(sr * 0.26f);
            float[] data = new float[len];
            var rng = new System.Random(9091);

            float lp = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)sr;
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = lp * 0.58f + white * 0.42f;
                float hp = white - lp;

                // Dual sharp mechanical ceramic/brass detent lock transients (0ms + 24ms)
                float e1 = Mathf.Exp(-t * 95f);
                float e2 = t >= 0.024f ? Mathf.Exp(-(t - 0.024f) * 72f) * 0.65f : 0f;

                float ceramicClack = (hp * 0.62f + Mathf.Sin(t * 2f * Mathf.PI * 1680f) * 0.38f) * (e1 + e2);
                // Short tarnished-brass harmonic ping tail
                float brassPing = (Mathf.Sin(t * 2f * Mathf.PI * 2620f) * 0.22f + Mathf.Sin(t * 2f * Mathf.PI * 3890f) * 0.12f) * Mathf.Exp(-t * 26f);
                float bodyStop = Mathf.Sin(t * 2f * Mathf.PI * 185f) * Mathf.Exp(-t * 36f) * 0.32f;

                data[i] = Mathf.Clamp((ceramicClack + brassPing + bodyStop) * 0.88f, -0.96f, 0.96f);
            }

            var clip = AudioClip.Create("SFX_WeepingFreezeLock", len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip GenerateWeepingStartScrapeClip()
        {
            int sr = SampleRate;
            int len = Mathf.RoundToInt(sr * 0.34f);
            float[] data = new float[len];
            var rng = new System.Random(4242);
            float lp = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)sr;
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = lp * 0.72f + white * 0.28f;
                float bp = lp * 0.65f + (white - lp) * 0.35f;
                float env = Mathf.Sin(Mathf.Clamp01(t / 0.34f) * Mathf.PI);
                float grit = Mathf.Sin(t * 2f * Mathf.PI * Mathf.Lerp(540f, 380f, t / 0.34f)) * 0.25f;
                data[i] = Mathf.Clamp((bp * 0.75f + grit) * env * 0.80f, -0.95f, 0.95f);
            }
            var clip = AudioClip.Create("SFX_WeepingStartScrape", len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        public static void PlayNeckSnapCrack(Vector3 pos, float volume = 1.0f)
        {
            if (_customWeepingNeckSnapClip != null)
            {
                Play3D(_customWeepingNeckSnapClip, pos, Mathf.Clamp01(volume), Random.Range(0.96f, 1.04f), 22f);
                return;
            }
            if (_neckSnapCrackClip == null)
                _neckSnapCrackClip = GenerateNeckSnapCrackClip();
            Play3D(_neckSnapCrackClip, pos, Mathf.Clamp01(volume), Random.Range(0.96f, 1.04f), 20f);
        }

        private static AudioClip GenerateNeckSnapCrackClip()
        {
            int sr = SampleRate;
            int len = Mathf.RoundToInt(sr * 0.42f);
            float[] data = new float[len];
            var rng = new System.Random(1337);

            // Multi-transient dry bone/ceramic "kretek-CRACK!" snap + sub-bass impact thud
            float[] burstTimes = { 0.008f, 0.042f, 0.068f, 0.115f };
            float[] burstAmps  = { 0.55f,  1.00f,  0.82f,  0.40f  };
            float[] burstDec   = { 95f,    52f,    68f,    80f    };

            float lp = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)sr;
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = lp * 0.62f + white * 0.38f;
                float hp = white - lp;

                float env = 0f;
                for (int b = 0; b < burstTimes.Length; b++)
                {
                    float dt = t - burstTimes[b];
                    if (dt >= 0f)
                        env += burstAmps[b] * Mathf.Exp(-dt * burstDec[b]);
                }

                // Dry brittle snap (mid-high crunch + sharp resonant pop) + visceral low thump
                float crunch = (hp * 0.72f + Mathf.Sin(t * 2f * Mathf.PI * 1450f) * 0.28f) * env;
                float thud = Mathf.Sin(t * 2f * Mathf.PI * Mathf.Lerp(140f, 48f, Mathf.Clamp01(t / 0.18f))) * Mathf.Exp(-t * 18f) * 0.65f;
                data[i] = Mathf.Clamp((crunch + thud) * 0.92f, -0.98f, 0.98f);
            }

            var clip = AudioClip.Create("SFX_WeepingNeckSnap", len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static void TrySplitDoorClip(AudioClip src)
        {
            // Ryding #125958 is ~2.90s:
            //   0.00-0.37s = quiet sleeve rustle (MUST trim so open feels 0ms responsive!)
            //   0.38-0.85s = crisp wooden door handle latch + open
            //   1.88-2.70s = crisp wooden door close
            if (src == null || src.loadState == AudioDataLoadState.Failed || src.length < 2.0f) return;
            try
            {
                int ch = Mathf.Max(1, src.channels);
                int sr = src.frequency;
                int total = src.samples;
                float[] raw = new float[total * ch];
                if (!src.GetData(raw, 0)) return;

                int openStart  = Mathf.Clamp(Mathf.RoundToInt(sr * 0.35f), 0, total / 2);
                int openEnd    = Mathf.Clamp(Mathf.RoundToInt(sr * 0.92f), openStart + sr / 4, total / 2);
                int closeStart = Mathf.Clamp(Mathf.RoundToInt(sr * 1.45f), total / 2, total - sr / 3);

                _doorOpenSlice  = ExtractMonoTrimmed(raw, ch, sr, openStart, openEnd, "DoorOpenSlice", onsetFrac: 0.24f, targetPeak: 0.72f);
                _doorCloseSlice = ExtractMonoTrimmed(raw, ch, sr, closeStart, total, "DoorCloseSlice", onsetFrac: 0.06f, targetPeak: 0.85f);
            }
            catch (System.Exception)
            {
                _doorOpenSlice = null;
                _doorCloseSlice = null;
            }
        }

        private static AudioClip ExtractMonoTrimmed(float[] raw, int ch, int sr, int startFrame, int endFrame, string clipName, float onsetFrac = 0.08f, float targetPeak = 0.80f)
        {
            int len = endFrame - startFrame;
            if (len < 1024) return null;
            float[] mono = new float[len];
            float peak = 0.0001f;
            for (int i = 0; i < len; i++)
            {
                float sum = 0f;
                int b = (startFrame + i) * ch;
                for (int c = 0; c < ch; c++) sum += raw[b + c];
                mono[i] = sum / ch;
                float a = Mathf.Abs(mono[i]);
                if (a > peak) peak = a;
            }
            float thresh = peak * onsetFrac;
            int s = 0;
            while (s < len - 1 && Mathf.Abs(mono[s]) < thresh) s++;
            s = Mathf.Max(0, s - sr / 140); // ~7ms snappy pre-roll (instant response!)
            int e = len - 1;
            while (e > s + 1024 && Mathf.Abs(mono[e]) < peak * 0.02f) e--;
            e = Mathf.Min(len - 1, e + sr / 25); // 40ms natural tail
            int outLen = e - s + 1;
            if (outLen < 1024) return null;
            float[] dst = new float[outLen];
            float normGain = Mathf.Clamp(targetPeak / peak, 0.5f, 2.6f);
            for (int i = 0; i < outLen; i++)
                dst[i] = Mathf.Clamp(mono[s + i] * normGain, -0.98f, 0.98f);
            int fadeIn = Mathf.Min(sr / 200, outLen / 10);  // 5ms click-free attack
            int fadeOut = Mathf.Min(sr / 30, outLen / 6);   // 33ms smooth release
            for (int i = 0; i < fadeIn; i++) dst[i] *= i / (float)fadeIn;
            for (int i = 0; i < fadeOut; i++) dst[outLen - 1 - i] *= i / (float)fadeOut;
            var clip = AudioClip.Create(clipName, outLen, 1, sr, false);
            clip.SetData(dst, 0);
            return clip;
        }

        public static void RegisterSurfaceFootsteps(
            AudioClip carpetClip,
            AudioClip concreteClip,
            AudioClip grassClip,
            AudioClip woodClip,
            AudioClip waterClip,
            AudioClip metalClip)
        {
            _surfaceStepSlices.Clear();
            _lastSurfaceStepIdx.Clear();
            TrySliceAndStore(FootstepSurface.Carpet, carpetClip, 0.34f, 0.014f, maxSlices: 4);
            TrySliceAndStore(FootstepSurface.Concrete, concreteClip, 0.30f, 0.025f, maxSlices: 4);
            TrySliceAndStore(FootstepSurface.Grass, grassClip, 0.36f, 0.018f, maxSlices: 4);
            TrySliceAndStore(FootstepSurface.Wood, woodClip, 0.30f, 0.025f, maxSlices: 4);
            // User-selected EminYILDIRIM 619849: strictly focus on the first 3 water footsteps!
            TrySliceAndStore(FootstepSurface.Water, waterClip, 0.42f, 0.022f, maxSlices: 3);
            TrySliceAndStore(FootstepSurface.Metal, metalClip, 0.30f, 0.025f, maxSlices: 4);
        }

        private static void TrySliceAndStore(FootstepSurface surface, AudioClip src, float sliceDur, float minRmsThresh, int maxSlices = 4)
        {
            if (src == null || src.loadState == AudioDataLoadState.Failed) return;
            try
            {
                int ch = Mathf.Max(1, src.channels);
                int sr = src.frequency;
                int totalFrames = src.samples;
                if (totalFrames < sr / 4) return;
                // Only read up to first 16 seconds so slicing is instant (<10ms at startup!)
                int readFrames = Mathf.Min(totalFrames, sr * 16);
                float[] raw = new float[readFrames * ch];
                if (!src.GetData(raw, 0)) return;

                float[] mono = new float[readFrames];
                float maxAbs = 0.0001f;
                for (int i = 0; i < readFrames; i++)
                {
                    float sum = 0f;
                    int b = i * ch;
                    for (int c = 0; c < ch; c++) sum += raw[b + c];
                    float m = sum / ch;
                    mono[i] = m;
                    float a = Mathf.Abs(m);
                    if (a > maxAbs) maxAbs = a;
                }

                int hop = Mathf.Max(1, sr / 100); // 10ms window
                int sliceFrames = Mathf.Clamp(Mathf.RoundToInt(sr * sliceDur), sr / 10, readFrames);
                int minGap = Mathf.RoundToInt(sr * 0.45f);
                var list = new System.Collections.Generic.List<AudioClip>(maxSlices);

                for (int pass = 0; pass < 2 && list.Count == 0; pass++)
                {
                    float mult = pass == 0 ? 0.25f : 0.14f;
                    float floorT = pass == 0 ? minRmsThresh : minRmsThresh * 0.5f;
                    float thresh = Mathf.Max(floorT, maxAbs * mult);
                    int idx = Mathf.RoundToInt(sr * 0.03f);
                    while (idx + sliceFrames < readFrames && list.Count < maxSlices)
                    {
                        int winEnd = Mathf.Min(readFrames, idx + hop);
                        float winPeak = 0f;
                        int peakAt = idx;
                        for (int j = idx; j < winEnd; j++)
                        {
                            float a = Mathf.Abs(mono[j]);
                            if (a > winPeak) { winPeak = a; peakAt = j; }
                        }
                        if (winPeak >= thresh)
                        {
                            int start = Mathf.Max(0, peakAt - Mathf.RoundToInt(sr * 0.025f));
                            int len = Mathf.Min(sliceFrames, readFrames - start);
                            float[] seg = new float[len];
                            int fadeIn = Mathf.Max(1, Mathf.RoundToInt(sr * 0.008f));
                            int fadeOut = Mathf.Max(1, Mathf.RoundToInt(sr * 0.055f));
                            float norm = 0.85f / maxAbs;
                            for (int k = 0; k < len; k++)
                            {
                                float env = 1f;
                                if (k < fadeIn) env = k / (float)fadeIn;
                                else if (k > len - fadeOut) env = (len - k) / (float)fadeOut;
                                seg[k] = Mathf.Clamp(mono[start + k] * norm * env, -1f, 1f);
                            }
                            var c = AudioClip.Create($"{src.name}_Step{list.Count + 1}", len, 1, sr, false);
                            c.SetData(seg, 0);
                            list.Add(c);
                            idx = peakAt + minGap;
                        }
                        else
                        {
                            idx += hop;
                        }
                    }
                }
                if (list.Count > 0)
                    _surfaceStepSlices[surface] = list.ToArray();
            }
            catch (System.Exception)
            {
                // Keep fallback safe if streaming/compressed read fails
            }
        }

        public static AudioClip FogLoopClip { get { EnsureInit(); return _customFogHissLoopClip != null ? _customFogHissLoopClip : _fogLoopClip; } }
        public static AudioClip HeartbeatClip { get { EnsureInit(); return _customHeartbeatLoopClip != null ? _customHeartbeatLoopClip : _heartbeatClip; } }
        public static AudioClip ElevatorRideLoopClip { get { EnsureInit(); return _customElevatorRideLoopClip != null ? _customElevatorRideLoopClip : _elevatorRideLoopClip; } }
        public static AudioClip ElevatorDingClip { get { EnsureInit(); return _customElevatorDingClip != null ? _customElevatorDingClip : _elevatorDingClip; } }
        public static AudioClip QuietOfficeLoopClip { get { EnsureInit(); return _customQuietOfficeLoopClip; } }
        public static AudioClip WatcherBreathClip { get { EnsureInit(); return _customWatcherBreathClip != null ? _customWatcherBreathClip : _watcherBreathClip; } }
        public static AudioClip WatcherSpiralCueClip { get { EnsureInit(); return _customWatcherSwarmClip != null ? _customWatcherSwarmClip : _watcherSpiralCueClip; } }
        public static AudioClip WatcherIntroSwarmClip { get { EnsureInit(); return _customWatcherSwarmClip != null ? _customWatcherSwarmClip : _watcherIntroSwarmClip; } }
        public static AudioClip WatcherBoltUnlockClip { get { EnsureInit(); return _watcherBoltUnlockClip; } }
        public static AudioClip ElevatorSlamCrackClip { get { EnsureInit(); return _customElevatorSlamCrackClip != null ? _customElevatorSlamCrackClip : _elevatorSlamCrackClip; } }
        public static AudioClip CableCreakLoopClip { get { EnsureInit(); return _customCableCreakLoopClip != null ? _customCableCreakLoopClip : _cableCreakLoopClip; } }
        public static AudioClip ShaftWindRoarLoopClip { get { EnsureInit(); return _customShaftWindRoarLoopClip != null ? _customShaftWindRoarLoopClip : _shaftWindRoarLoopClip; } }
        public static AudioClip FallImpactThudClip { get { EnsureInit(); return _customFallImpactThudClip != null ? _customFallImpactThudClip : _fallImpactThudClip; } }
        public static AudioClip WakeUpBreathClip { get { EnsureInit(); return _customWakeUpBreathClip != null ? _customWakeUpBreathClip : _wakeUpBreathClip; } }
        public static AudioClip EarRingLoopClip { get { EnsureInit(); return _customEarRingLoopClip; } }
        public static AudioClip FluorescentHumLoopClip { get { EnsureInit(); return _customFluorescentHumLoopClip != null ? _customFluorescentHumLoopClip : _fluorescentHumLoopClip; } }
        public static AudioClip FallWhooshClip { get { EnsureInit(); return _customFallWhooshClip; } }
        public static AudioClip ElevRailLoopClip { get { EnsureInit(); return _customElevRailLoopClip; } }
        public static AudioClip RailScrapeClip { get { EnsureInit(); return _customRailScrapeClip; } }

        private static void EnsureInit()
        {
            if (_initialized) return;
            _initialized = true;

            _switchOffClip = BuildSwitchClip();
            _flashlightOnClip = BuildClickClip(0.06f, 1650f, 900f);
            _flashlightOffClip = BuildClickClip(0.055f, 1150f, 620f);
            _doorOpenClip = BuildDoorClip(true);
            _doorCloseClip = BuildDoorClip(false);
            _lockedRattleClip = BuildLockedClip();
            _footstepClip = BuildFootstepClip();
            _ventAlarmClip = BuildVentAlarmClip();
            _elevatorDingClip = BuildElevatorDingClip();
            _elevatorLockedClip = BuildElevatorLockedClip();
            _elevatorDoorsClip = BuildElevatorDoorMotorClip();
            _fogLoopClip = BuildFogLoopClip();
            _heartbeatClip = BuildHeartbeatClip();
            _doorSeepClip = BuildDoorSeepClip();
            _elevatorRideLoopClip = BuildElevatorRideLoopClip();
            _intercomChimeClip = BuildIntercomChimeClip();
            _elevatorButtonClickClip = BuildElevatorButtonClickClip();
            _elevatorPanelExpandClip = BuildElevatorPanelExpandClip();
            _elevatorAlarmClip = BuildElevatorAlarmClip();
            _watcherBreathClip = BuildWatcherBreathClip();
            _watcherSpiralCueClip = BuildWatcherSpiralCueClip();
            _watcherIntroSwarmClip = BuildWatcherIntroSwarmClip();
            _watcherBoltUnlockClip = BuildWatcherBoltUnlockClip();
            _elevatorSlamCrackClip = BuildElevatorSlamCrackClip();
            _cableCreakLoopClip = BuildCableCreakLoopClip();
            _shaftWindRoarLoopClip = BuildShaftWindRoarLoopClip();
            _fallImpactThudClip = BuildFallImpactThudClip();
            _wakeUpBreathClip = BuildWakeUpBreathClip();
            _fluorescentHumLoopClip = BuildFluorescentHumLoopClip();
        }

        private static readonly System.Collections.Generic.Dictionary<AudioClip, AudioClip> _singleClicks = new System.Collections.Generic.Dictionary<AudioClip, AudioClip>();

        /// <summary>
        /// SFX_SwitchToggle_371372 holds two clicks 0.7 s apart (on, then off), which sounded like a cheap echo. Keeps only the first click of any switch recording.
        /// </summary>
        private static AudioClip SingleClick(AudioClip src)
        {
            if (src == null) return null;
            if (_singleClicks.TryGetValue(src, out AudioClip known) && known != null) return known;
            AudioClip result = src;
            if (src.length > 0.45f && src.loadState != AudioDataLoadState.Loaded && src.loadState != AudioDataLoadState.Failed)
            {
                src.LoadAudioData();
                return null;                 // not in memory yet: the built-in click plays this once
            }
            if (src.length > 0.45f && src.length < 6f && src.loadState == AudioDataLoadState.Loaded)
            {
                int ch = Mathf.Max(1, src.channels), sr = src.frequency, frames = src.samples, hop = Mathf.Max(1, sr / 250);
                var raw = new float[frames * ch];
                if (src.GetData(raw, 0))
                {
                    var level = new float[frames / hop];
                    float peak = 0.0001f;
                    for (int w = 0; w < level.Length; w++)
                    {
                        for (int k = w * hop * ch; k < (w + 1) * hop * ch; k++) level[w] = Mathf.Max(level[w], Mathf.Abs(raw[k]));
                        peak = Mathf.Max(peak, level[w]);
                    }
                    int first = System.Array.FindIndex(level, v => v > peak * 0.22f), second = level.Length;
                    for (int w = first + 45; w < level.Length; w++) if (level[w] > peak * 0.22f) { second = w; break; }      // at least 0.18 s later: another click
                    int start = Mathf.Max(0, first * hop - sr / 120), end = Mathf.Min(frames, Mathf.Min((second - 8) * hop, start + sr / 2)), length = end - start;
                    if (first >= 0 && length > sr / 50)
                    {
                        var one = new float[length * ch];
                        int fade = Mathf.Min(length, sr / 20);
                        for (int k = 0; k < one.Length; k++) one[k] = raw[start * ch + k] * Mathf.Clamp01((length - k / ch) / (float)fade);
                        result = AudioClip.Create(src.name + "_Single", length, ch, sr, false);
                        result.SetData(one, 0);
                    }
                }
            }
            _singleClicks[src] = result;
            return result;
        }

        public static void PlaySwitchOff(Vector3 pos, AudioClip overrideClip = null)
        {
            overrideClip = SingleClick(overrideClip);
            if (overrideClip != null)
                Play3D(overrideClip, pos, 0.90f, Random.Range(0.96f, 1.04f), 16f);
            else
                Play3D(_switchOffClip, pos, 0.72f, Random.Range(0.95f, 1.05f), 14f);
        }
        public static void PlayFlashlightClick(Vector3 pos, bool on, AudioClip overrideClip = null)
        {
            if (overrideClip != null)
                Play3D(overrideClip, pos, 0.78f, on ? 1.04f : 0.94f, 6f);
            else
                Play3D(on ? _flashlightOnClip : _flashlightOffClip, pos, 0.5f, 1f, 6f);
        }
        public static void PlayDoor(Vector3 pos, bool opening)
        {
            AudioClip chosen = opening ? _doorOpenSlice : _doorCloseSlice;
            if (chosen != null)
            {
                float pitch = opening ? Random.Range(0.97f, 1.05f) : Random.Range(0.93f, 1.01f);
                Play3D(chosen, pos, opening ? 0.82f : 0.86f, pitch, 18f);
            }
            else if (_customDoorClip != null)
            {
                float pitch = opening ? Random.Range(1.00f, 1.07f) : Random.Range(0.88f, 0.94f);
                Play3D(_customDoorClip, pos, opening ? 0.78f : 0.85f, pitch, 18f);
            }
            else
            {
                Play3D(opening ? _doorOpenClip : _doorCloseClip, pos, 0.65f, Random.Range(0.94f, 1.06f), 16f);
            }
        }
        public static void PlayLockedRattle(Vector3 pos)
        {
            if (_customLockedRattleClip != null)
                Play3D(_customLockedRattleClip, pos, 0.78f, Random.Range(0.95f, 1.05f), 16f);
            else
                Play3D(_lockedRattleClip, pos, 0.6f, Random.Range(0.96f, 1.04f), 12f);
        }
        public static void PlayFootstep(Vector3 pos, float volume, float pitch)
            => PlayFootstepOnSurface(pos, volume, pitch, FootstepSurface.Tile);

        public static void PlayFootstepOnSurface(Vector3 pos, float volume, float pitch, FootstepSurface surface)
        {
            if (surface != FootstepSurface.Tile && _surfaceStepSlices.TryGetValue(surface, out var slices) && slices != null && slices.Length > 0)
            {
                _lastSurfaceStepIdx.TryGetValue(surface, out int prev);
                int idx = Random.Range(0, slices.Length);
                if (slices.Length > 1 && idx == prev) idx = (idx + 1) % slices.Length;
                _lastSurfaceStepIdx[surface] = idx;
                float gain = (surface == FootstepSurface.Water || surface == FootstepSurface.DeepWater) ? 1.45f : (surface == FootstepSurface.Carpet ? 0.90f : 1.18f);
                Play3D(slices[idx], pos, Mathf.Clamp01(volume * gain), pitch * Random.Range(0.93f, 1.07f), (surface == FootstepSurface.Water || surface == FootstepSurface.DeepWater) ? 14f : 11f);
                return;
            }
            if (_customFootsteps != null && _customFootsteps.Length > 0)
            {
                int idx = Random.Range(0, _customFootsteps.Length);
                if (_customFootsteps.Length > 1 && idx == _lastFootstepIndex)
                    idx = (idx + 1) % _customFootsteps.Length;
                _lastFootstepIndex = idx;
                AudioClip chosen = _customFootsteps[idx];
                if (chosen != null)
                {
                    Play3D(chosen, pos, Mathf.Clamp01(volume * 1.15f), pitch * Random.Range(0.93f, 1.07f), 11f);
                    return;
                }
            }
            Play3D(_footstepClip, pos, volume, pitch * Random.Range(0.92f, 1.08f), 10f);
        }
        public static void PlayVentRelease(Vector3 pos)
        {
            if (_customGasReleaseClip != null)
                Play3D(_customGasReleaseClip, pos, 0.95f, Random.Range(0.96f, 1.04f), 48f);
            else
                Play3D(_ventAlarmClip, pos, 0.9f, 1f, 45f);
        }
        public static void PlayPowerDown(Vector3 pos, float volume = 0.78f)
        {
            if (_customPowerDownClip != null)
                Play3D(_customPowerDownClip, pos, volume, Random.Range(0.96f, 1.02f), 32f);
        }
        public static void PlayElevatorDing(Vector3 pos)
        {
            if (_customElevatorDingClip != null)
                Play3D(_customElevatorDingClip, pos, 0.85f, 1f, 38f);
            else
                Play3D(_elevatorDingClip, pos, 0.85f, 1f, 38f);
        }
        public static void PlayElevatorLocked(Vector3 pos)
        {
            if (_customElevLockedBuzzClip != null)
                Play3D(_customElevLockedBuzzClip, pos, 0.68f, Random.Range(0.97f, 1.03f), 14f);
            else
                Play3D(_elevatorLockedClip, pos, 0.6f, 1f, 12f);
        }
        public static void PlayElevatorDoors(Vector3 pos)
        {
            if (_customElevatorDoorsClip != null)
                Play3D(_customElevatorDoorsClip, pos, 0.72f, Random.Range(0.96f, 1.04f), 20f);
            else
                Play3D(_elevatorDoorsClip, pos, 0.7f, 1f, 20f);
        }
        public static void PlayDoorSeep(Vector3 pos)
        {
            if (_customDoorSeepClip != null)
                Play3D(_customDoorSeepClip, pos, 0.56f, Random.Range(0.92f, 1.08f), 18f);
            else
                Play3D(_doorSeepClip, pos, 0.45f, Random.Range(0.92f, 1.08f), 18f);
        }
        public static void PlayElevatorButtonClick(Vector3 pos, bool heavy = false)
        {
            if (_customElevButtonClickClip != null)
                Play3D(_customElevButtonClickClip, pos, heavy ? 0.85f : 0.70f, heavy ? 0.86f : Random.Range(0.97f, 1.04f), 10f);
            else
                Play3D(_elevatorButtonClickClip, pos, heavy ? 0.85f : 0.65f, heavy ? 0.80f : Random.Range(0.97f, 1.04f), 10f);
        }
        public static void PlayElevatorPanelExpand(Vector3 pos)
        {
            if (_customPanelExpandMechClip != null)
                Play3D(_customPanelExpandMechClip, pos, 0.86f, Random.Range(0.95f, 1.03f), 18f);
            else
                Play3D(_elevatorPanelExpandClip, pos, 0.88f, 1f, 16f);
        }
        public static void PlayElevatorAlarm(Vector3 pos)
        {
            if (_customElevAlarmClip != null)
                Play3D(_customElevAlarmClip, pos, 0.58f, 1f, 20f);
            else
                Play3D(_elevatorAlarmClip, pos, 0.45f, 1f, 12f);
        }

        public static void PlayIntercomChime()
        {
            EnsureInit();
            if (_intercomChimeClip == null) return;
            var go = new GameObject("SFX_IntercomChime");
            var src = go.AddComponent<AudioSource>();
            src.clip = _intercomChimeClip;
            src.volume = 0.45f * GameSettingsManager.SfxVolumeScale;
            src.spatialBlend = 0f;
            src.Play();
            Object.Destroy(go, _intercomChimeClip.length + 0.1f);
        }

        private static void Play3D(AudioClip clip, Vector3 pos, float volume, float pitch, float maxDist)
        {
            EnsureInit();
            if (clip == null) return;

            var go = new GameObject($"SFX_{clip.name}");
            go.transform.position = pos;
            var src = go.AddComponent<AudioSource>();
            src.clip = clip;
            src.volume = volume * GameSettingsManager.SfxVolumeScale;
            src.pitch = pitch;
            src.spatialBlend = 0.85f;
            src.minDistance = 1.5f;
            src.maxDistance = maxDist;
            src.rolloffMode = AudioRolloffMode.Logarithmic;
            src.Play();
            Object.Destroy(go, clip.length / Mathf.Max(0.1f, pitch) + 0.1f);
            if (maxDist >= 10f) RoomAcoustics.Echo(clip, pos, src.volume, pitch);
        }

        private static AudioClip CreateClip(string name, float duration, System.Func<float, float, float> sampleFn)
        {
            int count = Mathf.Max(1, Mathf.RoundToInt(SampleRate * duration));
            float[] data = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float u = i / (float)count;
                data[i] = Mathf.Clamp(sampleFn(t, u), -1f, 1f);
            }

            var clip = AudioClip.Create(name, count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static float Noise(int seed)
        {
            seed = (seed << 13) ^ seed;
            return 1.0f - ((seed * (seed * seed * 15731 + 789221) + 1376312589) & 0x7fffffff) / 1073741824.0f;
        }

        private static AudioClip BuildSwitchClip()
        {
            return CreateClip("SwitchOff", 0.24f, (t, u) =>
            {
                // Sharp mechanical breaker clunk + short electrical power-down buzz
                float clunk = Mathf.Exp(-t * 55f) * (Mathf.Sin(2f * Mathf.PI * 320f * t) * 0.6f + Noise((int)(t * SampleRate)) * 0.5f);
                float buzz = t > 0.02f ? Mathf.Exp(-(t - 0.02f) * 18f) * Mathf.Sin(2f * Mathf.PI * (120f - t * 180f) * t) * 0.35f : 0f;
                return clunk + buzz;
            });
        }

        private static AudioClip BuildClickClip(float dur, float f1, float f2)
        {
            return CreateClip("Click", dur, (t, u) =>
            {
                float env = Mathf.Exp(-t * 95f);
                float tone = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(f1, f2, u) * t) * 0.55f;
                float snap = Noise((int)(t * SampleRate) + 17) * 0.45f;
                return env * (tone + snap);
            });
        }

        private static AudioClip BuildDoorClip(bool opening)
        {
            return CreateClip(opening ? "DoorOpen" : "DoorClose", 0.38f, (t, u) =>
            {
                float latch = Mathf.Exp(-t * 45f) * Noise((int)(t * SampleRate) + 33) * 0.5f;
                float freq = opening ? Mathf.Lerp(170f, 250f, u) : Mathf.Lerp(210f, 110f, u);
                float creak = Mathf.Sin(2f * Mathf.PI * freq * t) * Mathf.Sin(Mathf.PI * u) * 0.22f;
                float thud = (!opening && t > 0.26f)
                    ? Mathf.Exp(-(t - 0.26f) * 40f) * Mathf.Sin(2f * Mathf.PI * 82f * t) * 0.75f
                    : 0f;
                return latch + creak + thud;
            });
        }

        private static AudioClip BuildLockedClip()
        {
            return CreateClip("LockedRattle", 0.26f, (t, u) =>
            {
                float p1 = Mathf.Exp(-t * 50f);
                float p2 = t > 0.11f ? Mathf.Exp(-(t - 0.11f) * 55f) : 0f;
                float metal = Mathf.Sin(2f * Mathf.PI * 480f * t) * 0.35f + Noise((int)(t * SampleRate) + 91) * 0.4f;
                return (p1 + p2 * 0.8f) * metal;
            });
        }

        private static AudioClip BuildFootstepClip()
        {
            return CreateClip("Footstep", 0.11f, (t, u) =>
            {
                float env = Mathf.Exp(-t * 36f);
                float low = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(115f, 55f, u) * t) * 0.65f;
                float scuff = Noise((int)(t * SampleRate) + 5) * 0.35f * Mathf.Exp(-t * 55f);
                return env * (low + scuff);
            });
        }

        private static AudioClip BuildVentAlarmClip()
        {
            return CreateClip("VentRelease", 2.2f, (t, u) =>
            {
                // Heavy breaker slam + ominous low metallic vent groan + rushing pressurized hiss
                float slam = Mathf.Exp(-t * 14f) * Mathf.Sin(2f * Mathf.PI * 58f * t) * 0.85f;
                float hissEnv = Mathf.SmoothStep(0f, 1f, Mathf.Min(1f, t / 0.25f)) * (1f - u * 0.55f);
                float hiss = Noise((int)(t * SampleRate) + 409) * 0.34f * hissEnv;
                float drone = Mathf.Sin(2f * Mathf.PI * 72f * t) * 0.28f * hissEnv
                            + Mathf.Sin(2f * Mathf.PI * 108f * t) * 0.14f * hissEnv;
                return slam + hiss + drone;
            });
        }

        private static AudioClip BuildElevatorDingClip()
        {
            return CreateClip("ElevatorDing", 1.15f, (t, u) =>
            {
                float env = Mathf.Exp(-t * 3.6f);
                float bell = Mathf.Sin(2f * Mathf.PI * 880f * t) * 0.55f
                           + Mathf.Sin(2f * Mathf.PI * 1760f * t) * 0.22f * Mathf.Exp(-t * 6f);
                return env * bell;
            });
        }

        private static AudioClip BuildElevatorLockedClip()
        {
            return CreateClip("ElevatorLocked", 0.28f, (t, u) =>
            {
                float gate = (t < 0.10f || (t > 0.14f && t < 0.25f)) ? 1f : 0f;
                return gate * Mathf.Sin(2f * Mathf.PI * 165f * t) * 0.45f;
            });
        }

        private static AudioClip BuildElevatorDoorMotorClip()
        {
            return CreateClip("ElevatorDoors", 1.35f, (t, u) =>
            {
                float env = Mathf.Sin(Mathf.PI * u);
                float motor = Mathf.Sin(2f * Mathf.PI * 95f * t) * 0.26f + Noise((int)(t * SampleRate) + 77) * 0.16f;
                float clunk = t > 1.2f ? Mathf.Exp(-(t - 1.2f) * 40f) * Mathf.Sin(2f * Mathf.PI * 75f * t) * 0.7f : 0f;
                return env * motor + clunk;
            });
        }

        private static AudioClip BuildFogLoopClip()
        {
            return CreateClip("FogLoop", 2.0f, (t, u) =>
            {
                int idx = (int)(t * SampleRate);
                float raw = (Noise(idx) + Noise(idx + 1) + Noise(idx + 2)) * 0.33f;
                float rumble = Mathf.Sin(2f * Mathf.PI * 46f * t) * 0.24f + Mathf.Sin(2f * Mathf.PI * 69f * t) * 0.12f;
                return raw * 0.22f + rumble;
            });
        }

        private static AudioClip BuildHeartbeatClip()
        {
            return CreateClip("Heartbeat", 0.75f, (t, u) =>
            {
                float b1 = Mathf.Exp(-t * 24f) * Mathf.Sin(2f * Mathf.PI * 52f * t);
                float b2 = t > 0.18f ? Mathf.Exp(-(t - 0.18f) * 28f) * Mathf.Sin(2f * Mathf.PI * 44f * (t - 0.18f)) * 0.75f : 0f;
                return (b1 + b2) * 0.8f;
            });
        }

        private static AudioClip BuildDoorSeepClip()
        {
            return CreateClip("DoorSeep", 0.55f, (t, u) =>
            {
                float env = Mathf.Sin(Mathf.PI * u);
                return env * Noise((int)(t * SampleRate) + 511) * 0.28f;
            });
        }

        private static AudioClip BuildElevatorRideLoopClip()
        {
            return CreateClip("ElevatorRideLoop", 2.0f, (t, u) =>
            {
                int idx = (int)(t * SampleRate);
                float rumble = Mathf.Sin(2f * Mathf.PI * 48f * t) * 0.28f + Mathf.Sin(2f * Mathf.PI * 72f * t) * 0.14f;
                float hum = Mathf.Sin(2f * Mathf.PI * 110f * t) * 0.08f;
                float rail = (Noise(idx) + Noise(idx + 3)) * 0.09f;
                return rumble + hum + rail;
            });
        }

        private static AudioClip BuildIntercomChimeClip()
        {
            // Clean dual-tone hotel PA chime (C5 -> E5 -> subtle radio pop)
            return CreateClip("IntercomChime", 0.55f, (t, u) =>
            {
                float tone1 = t < 0.22f ? Mathf.Exp(-t * 10f) * Mathf.Sin(2f * Mathf.PI * 523.25f * t) * 0.5f : 0f;
                float t2 = t - 0.16f;
                float tone2 = t2 >= 0f ? Mathf.Exp(-t2 * 7.5f) * Mathf.Sin(2f * Mathf.PI * 659.25f * t2) * 0.48f : 0f;
                return tone1 + tone2;
            });
        }

        private static AudioClip BuildElevatorButtonClickClip()
        {
            // Tactile metallic relay snap (crisp microswitch click + tiny solenoid thud)
            return CreateClip("ElevatorButtonClick", 0.085f, (t, u) =>
            {
                float snap = Mathf.Exp(-t * 140f) * (Mathf.Sin(2f * Mathf.PI * 1950f * t) * 0.48f + Noise((int)(t * SampleRate) + 21) * 0.52f);
                float body = t > 0.008f ? Mathf.Exp(-(t - 0.008f) * 65f) * Mathf.Sin(2f * Mathf.PI * 290f * t) * 0.45f : 0f;
                return snap + body;
            });
        }

        private static AudioClip BuildElevatorPanelExpandClip()
        {
            // Heavy mechanical panel clank + eerie electrical buzz when a hidden story button pops into existence
            return CreateClip("ElevatorPanelExpand", 0.72f, (t, u) =>
            {
                float clank = Mathf.Exp(-t * 22f) * (Mathf.Sin(2f * Mathf.PI * 140f * t) * 0.75f + Noise((int)(t * SampleRate) + 313) * 0.55f);
                float scrape = t > 0.04f && t < 0.28f ? Mathf.Sin(Mathf.PI * ((t - 0.04f) / 0.24f)) * Noise((int)(t * SampleRate) + 89) * 0.28f : 0f;
                float buzz = t > 0.14f ? Mathf.Exp(-(t - 0.14f) * 5.2f) * (Mathf.Sin(2f * Mathf.PI * 118f * t) * 0.28f + Mathf.Sin(2f * Mathf.PI * 236f * t) * 0.14f) : 0f;
                return clank + scrape + buzz;
            });
        }

        private static AudioClip BuildElevatorAlarmClip()
        {
            // Brief muffled vintage brass elevator bell rattle
            return CreateClip("ElevatorAlarm", 0.45f, (t, u) =>
            {
                float mod = Mathf.Abs(Mathf.Sin(2f * Mathf.PI * 16f * t));
                float env = (1f - u * 0.75f) * mod;
                return env * (Mathf.Sin(2f * Mathf.PI * 1120f * t) * 0.45f + Mathf.Sin(2f * Mathf.PI * 2240f * t) * 0.2f);
            });
        }

        private static AudioClip BuildWatcherBreathClip()
        {
            // Placeholder for AUD-16: ultra-subtle airy dark breathing / hollow low hum loop (4.0s)
            return CreateClip("WatcherBreath_Placeholder", 4.0f, (t, u) =>
            {
                float breathCycle = 0.5f - 0.5f * Mathf.Cos(2f * Mathf.PI * u);
                float env = 0.22f + 0.78f * Mathf.Pow(breathCycle, 1.4f);
                int idx = (int)(t * SampleRate);
                float air = (Noise(idx) + Noise(idx + 7) + Noise(idx + 19)) * 0.14f;
                float lowHum = Mathf.Sin(2f * Mathf.PI * 52f * t) * 0.18f + Mathf.Sin(2f * Mathf.PI * 78f * t) * 0.08f;
                return env * (air + lowHum);
            });
        }

        private static AudioClip BuildWatcherSpiralCueClip()
        {
            // Placeholder for AUD-17 (retired Spiral Intro cue, kept for asset compatibility)
            return CreateClip("WatcherSpiralCue_Placeholder", 1.35f, (t, u) =>
            {
                float strike = Mathf.Exp(-t * 16f) * (Mathf.Sin(2f * Mathf.PI * 192f * t) * 0.55f + Mathf.Sin(2f * Mathf.PI * 311f * t) * 0.28f);
                float ring = Mathf.Exp(-t * 3.8f) * (Mathf.Sin(2f * Mathf.PI * 468f * t) * 0.18f + Mathf.Sin(2f * Mathf.PI * 702f * t) * 0.09f);
                float scrape = (t > 0.01f && t < 0.24f) ? Mathf.Exp(-(t - 0.01f) * 14f) * Noise((int)(t * SampleRate) + 73) * 0.22f : 0f;
                return strike + ring + scrape;
            });
        }

        private static AudioClip BuildWatcherIntroSwarmClip()
        {
            // Placeholder for AUD-18: layered eerie low breathing / hollow room chorus loop (6.0s)
            return CreateClip("WatcherIntroSwarm_Placeholder", 6.0f, (t, u) =>
            {
                float slowA = 0.35f + 0.65f * Mathf.Pow(0.5f - 0.5f * Mathf.Cos(2f * Mathf.PI * u), 1.3f);
                float slowB = 0.35f + 0.65f * Mathf.Pow(0.5f - 0.5f * Mathf.Cos(2f * Mathf.PI * (u * 2f + 0.37f)), 1.6f);
                int idx = (int)(t * SampleRate);
                float whisper = (Noise(idx) + Noise(idx + 11) + Noise(idx + 23) + Noise(idx + 41)) * 0.095f;
                float sub = Mathf.Sin(2f * Mathf.PI * 44f * t) * 0.16f + Mathf.Sin(2f * Mathf.PI * 66f * t) * 0.09f + Mathf.Sin(2f * Mathf.PI * 89f * t) * 0.05f;
                return (whisper * slowB) + (sub * slowA);
            });
        }

        private static AudioClip BuildWatcherBoltUnlockClip()
        {
            // Placeholder for AUD-19: single crisp heavy steel deadbolt slide unlock (0.72s, non-jumpscare)
            return CreateClip("WatcherBoltUnlock_Placeholder", 0.72f, (t, u) =>
            {
                float slide = t < 0.16f ? Mathf.Sin(Mathf.PI * (t / 0.16f)) * (Noise((int)(t * SampleRate) + 17) * 0.30f + Mathf.Sin(2f * Mathf.PI * 680f * t) * 0.12f) : 0f;
                float clunk = t >= 0.14f ? Mathf.Exp(-(t - 0.14f) * 28f) * (Mathf.Sin(2f * Mathf.PI * 220f * (t - 0.14f)) * 0.68f + Mathf.Sin(2f * Mathf.PI * 520f * (t - 0.14f)) * 0.30f + Noise((int)(t * SampleRate) + 59) * 0.25f) : 0f;
                float latch = t >= 0.28f ? Mathf.Exp(-(t - 0.28f) * 42f) * Mathf.Sin(2f * Mathf.PI * 890f * (t - 0.28f)) * 0.24f : 0f;
                return slide + clunk + latch;
            });
        }

        public static void PlayBoltUnlock(Vector3 pos, float volume = 0.75f)
        {
            EnsureInit();
            var clip = _customBoltUnlockClip != null ? _customBoltUnlockClip : _watcherBoltUnlockClip;
            Play3D(clip, pos, volume, Random.Range(0.96f, 1.03f), 16f);
        }

        private static AudioClip _switchPullDragClip;

        /// <summary>
        /// Act 3 Floor 12 & 13 PulledLightSwitch: gritty plaster/metal scrape as an unseen force yanks the switch along the wall.
        /// </summary>
        public static void PlaySwitchPullDrag(Vector3 pos, float volume = 0.62f)
        {
            EnsureInit();
            if (_customSwitchPullDragClip != null)
            {
                Play3D(_customSwitchPullDragClip, pos, Mathf.Clamp01(volume * 1.18f), Random.Range(0.93f, 1.08f), 15f);
                return;
            }
            if (_switchPullDragClip == null)
            {
                float lp = 0f;
                _switchPullDragClip = CreateClip("SwitchPullDrag", 0.32f, (t, u) =>
                {
                    float env = Mathf.Sin(Mathf.PI * Mathf.Clamp01(u)) * (0.65f + 0.35f * Mathf.Sin(2f * Mathf.PI * 19f * t));
                    float n = Noise((int)(t * SampleRate) + 409);
                    lp += (n - lp) * 0.24f;
                    float rasp = (n - lp) * 0.55f + lp * 0.25f;
                    float squeak = Mathf.Sin(2f * Mathf.PI * (420f + 190f * u) * t) * 0.14f;
                    float jerk = t < 0.045f ? Mathf.Exp(-t * 65f) * Mathf.Sin(2f * Mathf.PI * 165f * t) * 0.50f : 0f;
                    return (rasp + squeak) * env + jerk;
                });
            }
            Play3D(_switchPullDragClip, pos, volume, Random.Range(0.94f, 1.08f), 14f);
        }

        private static AudioClip BuildElevatorSlamCrackClip()
        {
            // Placeholder for AUD-20: heavy steel elevator door jolt & stop slam (1.1s)
            return CreateClip("ElevatorSlamCrack_Placeholder", 1.1f, (t, u) =>
            {
                float slam = Mathf.Exp(-t * 14f) * (Mathf.Sin(2f * Mathf.PI * 68f * t) * 0.78f + Mathf.Sin(2f * Mathf.PI * 142f * t) * 0.35f + Noise((int)(t * SampleRate) + 19) * 0.45f);
                float ring = Mathf.Exp(-t * 4.2f) * (Mathf.Sin(2f * Mathf.PI * 310f * t) * 0.16f + Mathf.Sin(2f * Mathf.PI * 485f * t) * 0.08f);
                return slam + ring;
            });
        }

        private static AudioClip BuildCableCreakLoopClip()
        {
            // Placeholder for AUD-21: tense metallic cable groan/creak loop (3.6s)
            return CreateClip("CableCreakLoop_Placeholder", 3.6f, (t, u) =>
            {
                float swell = Mathf.Sin(u * Mathf.PI * 2f) * 0.5f + 0.5f;
                float mod = 0.35f + 0.65f * swell;
                float freq = 105f + 38f * Mathf.Sin(2f * Mathf.PI * u) + 16f * Mathf.Sin(2f * Mathf.PI * 3f * u);
                float groan = Mathf.Sin(2f * Mathf.PI * freq * t) * 0.30f + Mathf.Sin(2f * Mathf.PI * freq * 2.04f * t) * 0.14f;
                float rasp = Noise((int)(t * SampleRate) + 83) * 0.10f * Mathf.Sin(2f * Mathf.PI * 2f * u);
                return (groan + rasp) * mod;
            });
        }

        private static AudioClip BuildShaftWindRoarLoopClip()
        {
            // Placeholder for AUD-22: rushing elevator shaft wind roar & low rumble loop (4.0s)
            float lp = 0f, lp2 = 0f;
            return CreateClip("ShaftWindRoarLoop_Placeholder", 4.0f, (t, u) =>
            {
                float x = Noise((int)(t * SampleRate) + 211);
                lp += (x - lp) * 0.08f;
                lp2 += (lp - lp2) * 0.12f;
                float sub = Mathf.Sin(2f * Mathf.PI * 42f * t) * 0.36f + Mathf.Sin(2f * Mathf.PI * 63f * t) * 0.18f;
                return lp2 * 1.45f + sub;
            });
        }

        private static AudioClip BuildFallImpactThudClip()
        {
            // Placeholder for AUD-23: heavy muffled low-pass impact thud (1.4s, non-jumpscare)
            return CreateClip("FallImpactThud_Placeholder", 1.4f, (t, u) =>
            {
                float body = Mathf.Exp(-t * 5.8f) * Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(78f, 31f, Mathf.Clamp01(t * 2.2f)) * t) * 0.92f;
                float debris = Mathf.Exp(-t * 11f) * Noise((int)(t * SampleRate) + 419) * 0.30f;
                return body + debris;
            });
        }

        private static AudioClip BuildWakeUpBreathClip()
        {
            // Placeholder for AUD-24: quiet strained wake-up breath inhale/exhale (3.8s)
            float lp = 0f;
            return CreateClip("WakeUpBreath_Placeholder", 3.8f, (t, u) =>
            {
                float inh = (u > 0.08f && u < 0.42f) ? Mathf.Sin(Mathf.PI * (u - 0.08f) / 0.34f) : 0f;
                float exh = (u > 0.50f && u < 0.92f) ? Mathf.Sin(Mathf.PI * (u - 0.50f) / 0.42f) * 0.78f : 0f;
                lp += (Noise((int)(t * SampleRate) + 607) - lp) * 0.16f;
                return lp * 1.3f * (inh + exh);
            });
        }

        private static AudioClip BuildFluorescentHumLoopClip()
        {
            // Placeholder for AUD-25: gentle 60Hz/120Hz yellow fluorescent ballast hum (4.0s loop)
            return CreateClip("FluorescentHumLoop_Placeholder", 4.0f, (t, u) =>
            {
                float h60 = Mathf.Sin(2f * Mathf.PI * 60f * t) * 0.22f;
                float h120 = Mathf.Sin(2f * Mathf.PI * 120f * t) * 0.14f;
                float h180 = Mathf.Sin(2f * Mathf.PI * 180f * t) * 0.06f;
                float air = Noise((int)(t * SampleRate) + 991) * 0.035f;
                return h60 + h120 + h180 + air;
            });
        }
    }
}
