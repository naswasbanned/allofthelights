using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace AllOfTheLights
{
    /// <summary>
    /// Floor 777 — Grand Casino 4-Standing-Switch Slot Sequence Puzzle.
    /// - Randomizes a 4-switch activation order each session and writes subtle diegetic clues
    ///   onto the Roulette VIP Scoreboard (Zone 3) and West VIP Poker Table plaque (Zone 4).
    /// - Player activates all 4 standing switches in their chosen order.
    /// - After the 4th switch is flipped, all 3 colossal 3D reel drums spin:
    ///     * Correct order -> drums lock on 7-7-7, jackpot chime + gold flash, unlocks Exit Elevator!
    ///     * Wrong order   -> drums lock on ZONK, buzzer + red flash, resets all 4 switches to ON!
    /// - Also manages the looping CC BY 4.0 casino floor ambience audio.
    /// </summary>
    public class CasinoSlotPuzzleController : MonoBehaviour
    {
        [Header("4 Standing Switches (Left -> Right)")]
        [SerializeField] private LightSwitch[] switches = new LightSwitch[4];

        [Header("3 Giant 3D Slot Reel Drums")]
        [SerializeField] private Transform[] reelDrums = new Transform[3];
        [SerializeField] private Renderer paylineRenderer;

        [Header("Diegetic Paper Note Clue (Printed directly onto flat paper texture!)")]
        [SerializeField] private Renderer cluePaperRenderer;

        [Header("Audio")]
        [SerializeField] private AudioClip casinoAmbienceClip;
        [SerializeField] private AudioClip slotSpinClip;
        [SerializeField] private AudioClip jackpotWinClip;
        [SerializeField] private AudioClip coinPayoutClip;
        [SerializeField] private AudioClip zonkBuzzerClip;
        [SerializeField, Range(0f, 1f)] private float ambienceVolume = 0.34f;

        [Header("Drum Spin Angles (Local X Degrees)")]
        [SerializeField] private float winAngleX = 0f;     // Center "7" face
        [SerializeField] private float zonkAngleX = 72f;   // Bold "ZONK" face
        [SerializeField] private float idleAngleX = -32f;  // Slightly offset idle before spinning

        private readonly int[] _secretOrder = new int[4];
        private readonly List<int> _enteredOrder = new List<int>(4);
        private Quaternion[] _drumBaseRotations;
        private bool _isSpinning;
        private bool _solved;
        private AudioSource _ambienceSource;
        private AudioSource _sfxSource;
        private AudioSource _spinSource;
        private AudioClip _tickClip;
        private AudioClip _jackpotClip;
        private AudioClip _zonkClip;
        private MaterialPropertyBlock _paylineMpb;
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        public string SecretOrderLabel =>
            $"{_secretOrder[0] + 1} · {_secretOrder[1] + 1} · {_secretOrder[2] + 1} · {_secretOrder[3] + 1}";

        private void Awake()
        {
            _paylineMpb = new MaterialPropertyBlock();
            GenerateSecretOrder();
            CacheDrumBaseRotations();
            BuildProceduralSlotAudio();
            SetupAmbienceAudio();
        }

        private void OnEnable()
        {
            if (switches == null) return;
            for (int i = 0; i < switches.Length; i++)
            {
                if (switches[i] == null) continue;
                switches[i].OnInteractedOverride -= HandleSwitchPressed;
                switches[i].OnInteractedOverride += HandleSwitchPressed;
                switches[i].SetCustomPrompt("[E] Activate Slot Switch");
            }
        }

        private void OnDisable()
        {
            if (switches != null)
            {
                for (int i = 0; i < switches.Length; i++)
                {
                    if (switches[i] != null)
                        switches[i].OnInteractedOverride -= HandleSwitchPressed;
                }
            }
            if (_ambienceSource != null) _ambienceSource.Stop();
        }

        private void Start()
        {
            UpdateClueTexts();
            SetAllDrumsAngle(idleAngleX);
            SetPaylineColor(new Color(1.0f, 0.18f, 0.64f, 1f), 4.5f);
            if (_ambienceSource != null && casinoAmbienceClip != null)
                _ambienceSource.Play();
        }

        private void GenerateSecretOrder()
        {
            int[] pool = { 0, 1, 2, 3 };
            // Fisher-Yates shuffle; avoid trivial 0,1,2,3
            for (int attempt = 0; attempt < 8; attempt++)
            {
                for (int i = pool.Length - 1; i > 0; i--)
                {
                    int j = Random.Range(0, i + 1);
                    (pool[i], pool[j]) = (pool[j], pool[i]);
                }
                if (!(pool[0] == 0 && pool[1] == 1 && pool[2] == 2 && pool[3] == 3))
                    break;
            }
            for (int i = 0; i < 4; i++) _secretOrder[i] = pool[i];
        }

        private void CacheDrumBaseRotations()
        {
            if (reelDrums == null) return;
            _drumBaseRotations = new Quaternion[reelDrums.Length];
            for (int i = 0; i < reelDrums.Length; i++)
            {
                _drumBaseRotations[i] = reelDrums[i] != null ? reelDrums[i].localRotation : Quaternion.identity;
            }
        }

        private void UpdateClueTexts()
        {
            if (cluePaperRenderer == null) return;
            var tex = GeneratePaperNoteTexture(_secretOrder);
            var mat = cluePaperRenderer.material;
            if (mat != null)
            {
                mat.SetTexture("_BaseMap", tex);
                mat.SetColor("_BaseColor", Color.white);
                mat.SetFloat("_Smoothness", 0.08f);
                mat.DisableKeyword("_EMISSION");
            }
        }

        private static Texture2D GeneratePaperNoteTexture(int[] order)
        {
            const int w = 256;
            const int h = 128;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, true);
            Color paperBase = new Color(0.91f, 0.86f, 0.75f, 1f);
            Color borderCol = new Color(0.76f, 0.69f, 0.56f, 1f);
            Color inkCol = new Color(0.14f, 0.09f, 0.08f, 1f);

            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float edge = Mathf.Min(Mathf.Min(x, w - 1 - x), Mathf.Min(y, h - 1 - y));
                    float grain = (Mathf.PerlinNoise(x * 0.14f, y * 0.14f) - 0.5f) * 0.04f;
                    Color c = edge < 4f ? borderCol : paperBase;
                    px[y * w + x] = new Color(
                        Mathf.Clamp01(c.r + grain),
                        Mathf.Clamp01(c.g + grain),
                        Mathf.Clamp01(c.b + grain), 1f);
                }
            }

            // Crisp bold ink 7-segment / block bitmap digits (1..4) printed FLAT into the paper pixels!
            for (int i = 0; i < 4 && i < order.Length; i++)
            {
                int digit = order[i] + 1;
                int dx = 22 + i * 56;
                DrawInkDigit(px, w, h, dx, 24, 34, 80, digit, inkCol);
            }

            tex.SetPixels(px);
            tex.Apply(true, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            return tex;
        }

        private static void DrawInkDigit(Color[] px, int w, int h, int x0, int y0, int dw, int dh, int digit, Color ink)
        {
            const int t = 7;
            void Fill(int rx, int ry, int rw, int rh)
            {
                for (int yy = Mathf.Max(0, ry); yy < Mathf.Min(h, ry + rh); yy++)
                    for (int xx = Mathf.Max(0, rx); xx < Mathf.Min(w, rx + rw); xx++)
                        px[yy * w + xx] = ink;
            }
            int mid = y0 + (dh - t) / 2;
            switch (digit)
            {
                case 1:
                    Fill(x0 + dw / 2 - t / 2, y0, t, dh);
                    Fill(x0 + dw / 2 - 10, y0 + dh - t, 14, t);
                    Fill(x0 + dw / 2 - 10, y0, 20, t);
                    break;
                case 2:
                    Fill(x0, y0 + dh - t, dw, t);
                    Fill(x0 + dw - t, mid, t, dh / 2);
                    Fill(x0, mid, dw, t);
                    Fill(x0, y0, t, dh / 2 + 2);
                    Fill(x0, y0, dw, t);
                    break;
                case 3:
                    Fill(x0, y0 + dh - t, dw, t);
                    Fill(x0 + dw - t, y0, t, dh);
                    Fill(x0 + 4, mid, dw - 4, t);
                    Fill(x0, y0, dw, t);
                    break;
                case 4:
                    Fill(x0, mid, t, dh / 2 + 2);
                    Fill(x0, mid, dw, t);
                    Fill(x0 + dw - t, y0, t, dh);
                    break;
            }
        }

        private void HandleSwitchPressed(LightSwitch sw)
        {
            if (_solved || _isSpinning || sw == null) return;

            int idx = -1;
            for (int i = 0; i < switches.Length; i++)
            {
                if (switches[i] == sw) { idx = i; break; }
            }
            if (idx < 0 || _enteredOrder.Contains(idx)) return;

            _enteredOrder.Add(idx);
            if (_sfxSource != null && _tickClip != null)
                _sfxSource.PlayOneShot(_tickClip, 0.65f);

            if (_enteredOrder.Count >= switches.Length)
            {
                bool isCorrect = true;
                for (int i = 0; i < 4; i++)
                {
                    if (_enteredOrder[i] != _secretOrder[i])
                    {
                        isCorrect = false;
                        break;
                    }
                }
                StartCoroutine(SpinAndResolveRoutine(isCorrect));
            }
        }

        private IEnumerator SpinAndResolveRoutine(bool isWin)
        {
            _isSpinning = true;
            SetSwitchesLocked(true);

            float[] stopTimes = { 1.15f, 1.65f, 2.15f };
            float[] angles = { idleAngleX, idleAngleX, idleAngleX };
            bool[] locked = { false, false, false };
            float targetAngle = isWin ? winAngleX : zonkAngleX;

            float elapsed = 0f;
            float nextTick = 0f;

            // Play real CC0 slot machine wheel-spin recording loudly & cleanly right from t=0!
            if (_spinSource != null && slotSpinClip != null)
            {
                _spinSource.clip = slotSpinClip;
                _spinSource.time = 0f;
                _spinSource.volume = 0.88f;
                _spinSource.Play();
            }

            while (elapsed < stopTimes[2] + 0.12f)
            {
                float dt = Time.deltaTime;
                elapsed += dt;

                if (slotSpinClip == null && elapsed >= nextTick && elapsed < stopTimes[2])
                {
                    nextTick = elapsed + 0.085f;
                    if (_sfxSource != null && _tickClip != null)
                        _sfxSource.PlayOneShot(_tickClip, 0.42f);
                }

                for (int i = 0; i < reelDrums.Length && i < 3; i++)
                {
                    if (reelDrums[i] == null) continue;
                    if (elapsed < stopTimes[i])
                    {
                        angles[i] += (760f + i * 95f) * dt;
                        SetDrumAngle(i, angles[i]);
                    }
                    else if (!locked[i])
                    {
                        locked[i] = true;
                        SetDrumAngle(i, targetAngle);
                        if (_sfxSource != null && _tickClip != null)
                            _sfxSource.PlayOneShot(_tickClip, 0.85f);
                    }
                }

                yield return null;
            }

            // Stop spin loop cleanly right as the 3rd drum locks onto 7-7-7 or ZONK!
            if (_spinSource != null && _spinSource.isPlaying)
                _spinSource.Stop();

            // Brief dramatic beat after drum #3 locks before revealing Jackpot / ZONK audio
            yield return new WaitForSeconds(0.18f);

            if (isWin)
            {
                _solved = true;
                SetPaylineColor(new Color(1.0f, 0.85f, 0.25f, 1f), 8.5f);
                if (_sfxSource != null)
                {
                    var winClip = jackpotWinClip != null ? jackpotWinClip : _jackpotClip;
                    if (winClip != null) _sfxSource.PlayOneShot(winClip, 0.92f);
                    if (coinPayoutClip != null) StartCoroutine(PlayDelayedOneShot(coinPayoutClip, 0.35f, 0.72f));
                }

                // Notify GameLoopManager for all 4 switches so Floor 777 completes & Exit Elevator unlocks!
                if (GameLoopManager.Instance != null)
                {
                    for (int i = 0; i < switches.Length; i++)
                    {
                        if (switches[i] != null)
                            GameLoopManager.Instance.NotifySwitchTurnedOff(switches[i]);
                    }
                }
                _isSpinning = false;
                yield break;
            }

            // WRONG COMBINATION -> ZONK!
            SetPaylineColor(new Color(1.0f, 0.12f, 0.10f, 1f), 7.5f);
            if (_sfxSource != null)
            {
                var buzz = zonkBuzzerClip != null ? zonkBuzzerClip : _zonkClip;
                if (buzz != null) _sfxSource.PlayOneShot(buzz, 0.88f);
            }

            yield return new WaitForSeconds(1.35f);

            // Reset all 4 standing switches back to ON so player can try again from start!
            _enteredOrder.Clear();
            SetPaylineColor(new Color(1.0f, 0.18f, 0.64f, 1f), 4.5f);
            for (int i = 0; i < switches.Length; i++)
            {
                if (switches[i] != null)
                    switches[i].ResetToOn();
            }
            SetSwitchesLocked(false);
            _isSpinning = false;
        }

        private IEnumerator PlayDelayedOneShot(AudioClip clip, float delay, float volume)
        {
            yield return new WaitForSeconds(delay);
            if (_sfxSource != null && clip != null)
                _sfxSource.PlayOneShot(clip, volume);
        }

        private void SetSwitchesLocked(bool locked)
        {
            if (switches == null) return;
            for (int i = 0; i < switches.Length; i++)
            {
                if (switches[i] != null)
                    switches[i].SetInteractLocked(locked);
            }
        }

        private void SetAllDrumsAngle(float degX)
        {
            if (reelDrums == null) return;
            for (int i = 0; i < reelDrums.Length; i++)
                SetDrumAngle(i, degX);
        }

        private void SetDrumAngle(int idx, float degX)
        {
            if (reelDrums == null || idx < 0 || idx >= reelDrums.Length || reelDrums[idx] == null) return;
            Quaternion baseRot = (_drumBaseRotations != null && idx < _drumBaseRotations.Length)
                ? _drumBaseRotations[idx]
                : Quaternion.identity;
            reelDrums[idx].localRotation = baseRot * Quaternion.Euler(degX, 0f, 0f);
        }

        private void SetPaylineColor(Color col, float emitIntensity)
        {
            if (paylineRenderer == null) return;
            if (_paylineMpb == null) _paylineMpb = new MaterialPropertyBlock();
            paylineRenderer.GetPropertyBlock(_paylineMpb);
            _paylineMpb.SetColor(BaseColorId, col);
            _paylineMpb.SetColor(EmissionColorId, col * emitIntensity);
            paylineRenderer.SetPropertyBlock(_paylineMpb);
        }

        private void SetupAmbienceAudio()
        {
            _ambienceSource = gameObject.AddComponent<AudioSource>();
            _ambienceSource.clip = casinoAmbienceClip;
            _ambienceSource.loop = true;
            _ambienceSource.playOnAwake = false;
            _ambienceSource.spatialBlend = 0f;

            _sfxSource = gameObject.AddComponent<AudioSource>();
            _sfxSource.playOnAwake = false;
            _sfxSource.spatialBlend = 0f;

            _spinSource = gameObject.AddComponent<AudioSource>();
            _spinSource.playOnAwake = false;
            _spinSource.loop = true;
            _spinSource.spatialBlend = 0f;

            RefreshAudioVolumes();
            GameSettingsManager.OnSettingsApplied -= RefreshAudioVolumes;
            GameSettingsManager.OnSettingsApplied += RefreshAudioVolumes;
        }

        private void OnDestroy()
        {
            GameSettingsManager.OnSettingsApplied -= RefreshAudioVolumes;
        }

        private void RefreshAudioVolumes()
        {
            if (_ambienceSource != null) _ambienceSource.volume = ambienceVolume * GameSettingsManager.AmbienceVolumeScale;
            if (_sfxSource != null) _sfxSource.volume = 0.85f * GameSettingsManager.SfxVolumeScale;
            if (_spinSource != null) _spinSource.volume = 0.68f * GameSettingsManager.SfxVolumeScale;
        }

        private void BuildProceduralSlotAudio()
        {
            // Short crisp mechanical reel click
            _tickClip = CreateToneClip("CasinoSlotTick", 0.045f, (t, dur) =>
            {
                float env = Mathf.Exp(-t * 95f);
                return (Mathf.Sin(2f * Mathf.PI * 1150f * t) * 0.6f + Mathf.Sin(2f * Mathf.PI * 2400f * t) * 0.4f) * env;
            });

            // Celebratory 7-7-7 major-9th arpeggio jackpot chime
            float[] notes = { 523.25f, 659.25f, 783.99f, 1046.50f, 1318.51f };
            _jackpotClip = CreateToneClip("CasinoJackpot777", 1.35f, (t, dur) =>
            {
                float s = 0f;
                for (int i = 0; i < notes.Length; i++)
                {
                    float start = i * 0.09f;
                    if (t < start) continue;
                    float lt = t - start;
                    float env = Mathf.Exp(-lt * 3.2f) * Mathf.Clamp01(lt * 80f);
                    s += Mathf.Sin(2f * Mathf.PI * notes[i] * lt) * env * 0.28f;
                }
                return Mathf.Clamp(s, -0.95f, 0.95f);
            });

            // Low dissonant ZONK game-show buzzer
            _zonkClip = CreateToneClip("CasinoZonkBuzzer", 0.72f, (t, dur) =>
            {
                float env = Mathf.Clamp01(t * 45f) * Mathf.Clamp01((dur - t) * 8f);
                float a = Mathf.Sign(Mathf.Sin(2f * Mathf.PI * 118f * t));
                float b = Mathf.Sign(Mathf.Sin(2f * Mathf.PI * 127f * t));
                return (a * 0.45f + b * 0.45f) * 0.42f * env;
            });
        }

        private static AudioClip CreateToneClip(string clipName, float duration, System.Func<float, float, float> sampleFn)
        {
            const int sr = 22050;
            int count = Mathf.Max(1, Mathf.RoundToInt(sr * duration));
            var data = new float[count];
            for (int i = 0; i < count; i++)
                data[i] = sampleFn(i / (float)sr, duration);
            var clip = AudioClip.Create(clipName, count, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
