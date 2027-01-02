using UnityEngine;
using UnityEngine.Rendering;

namespace AllOfTheLights
{
    public enum CleansingDimensionStage
    {
        PreAct4Indoor,
        Act4UncannyDimension,
        PostAct4Act5AndCleansing
    }

    /// <summary>
    /// Runtime controller for Act 6 · F2 (The Cleansing Memory Corridor):
    ///   - Drives the Uncanny Act 4 Pocket Dimension:
    ///       * Z < 117m : Only Entry + Act 1–3 visible (Act 4 & Act 5 hidden).
    ///       * 117m..171m: Crossing out of F13 Exit Stairs hides BOTH Act 1–3 behind you AND Act 5 ahead of you,
    ///                     leaving only Act 4 (F14–F19) suspended in infinite golden-dawn sky with a lone freestanding
    ///                     portal at the edge of F19 Helipad!
    ///       * Z >= 171m : Stepping through the freestanding Helipad portal hides Act 4 completely and reveals
    ///                     all 8 Act 5 floors (F20–F27) + the Pure-White Cleansing Chamber!
    ///   - Plays Limbus's nostalgic lore narration (LIM-02 -> LIM-05) smoothly as the player walks straight forward.
    /// </summary>
    public class Act6CleansingCorridorController : MonoBehaviour
    {
        [Header("Non-Euclidean Dimension Groups")]
        [SerializeField] private GameObject groupPreAct4;
        [SerializeField] private GameObject groupAct4Dimension;
        [SerializeField] private GameObject groupPostAct4;

        [Header("Dimension Thresholds (Local Z along straight walkway)")]
        [SerializeField] private float act4EnterZ = 117.0f;
        [SerializeField] private float act5EnterZ = 171.0f;
        [SerializeField] private float cleansingEnterZ = 235.0f;
        [SerializeField] private float cleansingRingZ = 240.5f;

        [Header("Optional Audio")]
        [SerializeField] private AudioClip dimensionShiftClip;
        [SerializeField] private AudioClip cleansingChimeClip;

        public CleansingDimensionStage CurrentStage { get; private set; } = CleansingDimensionStage.PreAct4Indoor;
        public bool IsPreAct4Visible => groupPreAct4 != null && groupPreAct4.activeSelf;
        public bool IsAct4Visible => groupAct4Dimension != null && groupAct4Dimension.activeSelf;
        public bool IsPostAct4Visible => groupPostAct4 != null && groupPostAct4.activeSelf;
        public bool CleansingReached { get; private set; }

        private int _dialogueIndex = -1;
        private float _subtitleClearAt = -1f;
        private bool _inCleansingMood;
        private CameraClearFlags _origClearFlags = CameraClearFlags.Skybox;
        private Color _origBgColor = Color.black;
        private float _origFarClip = 380f;
        private bool _savedCamState;

        private struct LoreBeat
        {
            public float zTrigger;
            public string speaker;
            public string line;
            public Color dotColor;
            public float duration;
        }

        private static readonly LoreBeat[] LoreBeats =
        {
            new LoreBeat
            {
                zTrigger = 2.0f,
                speaker = "LIMBUS  ·  RECORDER",
                line = "A broken breaker. So they sent one guy at midnight to flip every switch by hand. You really didn't question that?",
                dotColor = new Color(0.84f, 0.92f, 1.00f, 1f),
                duration = 7.0f
            },
            new LoreBeat
            {
                zTrigger = 20.0f,
                speaker = "LIMBUS  ·  RECORDER",
                line = "This isn't the office. You walked into the heads of everyone who worked here.",
                dotColor = new Color(0.84f, 0.92f, 1.00f, 1f),
                duration = 6.5f
            },
            new LoreBeat
            {
                zTrigger = 56.0f,
                speaker = "LIMBUS  ·  RECORDER",
                line = "I built the switches to hold it steady. Every one you killed stayed dark. The smoke just kept it that way.",
                dotColor = new Color(0.84f, 0.92f, 1.00f, 1f),
                duration = 7.2f
            },
            new LoreBeat
            {
                zTrigger = 121.0f,
                speaker = "LIMBUS  ·  RECORDER",
                line = "Every door you opened broke the wall a little wider. Look behind you — there's nothing holding it up anymore.",
                dotColor = new Color(1.00f, 0.86f, 0.62f, 1f),
                duration = 7.2f
            },
            new LoreBeat
            {
                zTrigger = 175.0f,
                speaker = "LIMBUS  ·  RECORDER",
                line = "Those broken floors downstairs? That's both halves tearing at each other. You opened the door for them. Now they want what's outside.",
                dotColor = new Color(0.84f, 0.92f, 1.00f, 1f),
                duration = 8.0f
            },
            new LoreBeat
            {
                zTrigger = 236.5f,
                speaker = "LIMBUS",
                line = "I can't fight them. And upstairs won't let you in like this. Hold still. I'll take it off you. ...Go look.",
                dotColor = new Color(0.98f, 0.99f, 1.00f, 1f),
                duration = 9.0f
            }
        };

        public void Configure(GameObject preAct4, GameObject act4Dim, GameObject postAct4, AudioClip shiftClip, AudioClip chimeClip)
        {
            groupPreAct4 = preAct4;
            groupAct4Dimension = act4Dim;
            groupPostAct4 = postAct4;
            dimensionShiftClip = shiftClip;
            cleansingChimeClip = chimeClip;
        }

        private void Awake()
        {
            ApplyStage(CleansingDimensionStage.PreAct4Indoor, playAudio: false);
        }

        private void OnDisable()
        {
            RestoreCameraClear();
            if (CoreLoopHUD.Instance != null)
                CoreLoopHUD.Instance.HideCutsceneSubtitle();
        }

        private void Update()
        {
            var glm = GameLoopManager.Instance;
            var player = glm != null ? glm.Player : null;
            if (player == null) return;

            float z = transform.InverseTransformPoint(player.transform.position).z;

            // 1. Evaluate Uncanny Act 4 Pocket Dimension state transitions
            if (CurrentStage == CleansingDimensionStage.PreAct4Indoor && z >= act4EnterZ)
            {
                ApplyStage(CleansingDimensionStage.Act4UncannyDimension, playAudio: true);
            }
            else if (CurrentStage == CleansingDimensionStage.Act4UncannyDimension && z >= act5EnterZ)
            {
                ApplyStage(CleansingDimensionStage.PostAct4Act5AndCleansing, playAudio: true);
            }
            else if (CurrentStage == CleansingDimensionStage.Act4UncannyDimension && (!RenderSettings.fog || RenderSettings.fogMode != FogMode.ExponentialSquared))
            {
                // Keep golden Act 4 distance fog active even across graphics tier switches
                RenderSettings.fog = true;
                RenderSettings.fogMode = FogMode.ExponentialSquared;
                RenderSettings.fogColor = new Color(0.8431f, 0.7255f, 0.5255f, 1f);
                RenderSettings.fogDensity = 0.0175f;
            }

            // 2. Smoothly brighten ambient when entering Pure-White Cleansing Sanctuary
            if (CurrentStage == CleansingDimensionStage.PostAct4Act5AndCleansing)
            {
                bool nowCleansing = z >= cleansingEnterZ;
                if (nowCleansing != _inCleansingMood)
                {
                    _inCleansingMood = nowCleansing;
                    ApplyPostAct4Lighting(nowCleansing);
                }

                if (!CleansingReached && z >= cleansingRingZ)
                {
                    CleansingReached = true;
                    player.TriggerCameraImpactShake(0.012f, 0.35f);
                    PlayAudio(cleansingChimeClip, player.transform.position, 0.65f, 1.05f);
                }
            }

            // 3. Linear Nostalgic Lore Dialogue Milestones (LIM-02 -> LIM-05; skip if Cleansing Cutscene took over!)
            if (player.IsInCutscene) return;
            int next = _dialogueIndex + 1;
            if (next < LoreBeats.Length && z >= LoreBeats[next].zTrigger)
            {
                _dialogueIndex = next;
                var beat = LoreBeats[next];
                if (CoreLoopHUD.Instance != null)
                    CoreLoopHUD.Instance.ShowCutsceneSubtitle(beat.speaker, beat.line, beat.dotColor);
                _subtitleClearAt = Time.time + beat.duration;
            }

            if (_subtitleClearAt > 0f && Time.time >= _subtitleClearAt)
            {
                _subtitleClearAt = -1f;
                if (CoreLoopHUD.Instance != null)
                    CoreLoopHUD.Instance.HideCutsceneSubtitle();
            }
        }

        public void ApplyStage(CleansingDimensionStage stage, bool playAudio = false)
        {
            CurrentStage = stage;
            _inCleansingMood = false;

            if (groupPreAct4 != null) groupPreAct4.SetActive(stage == CleansingDimensionStage.PreAct4Indoor);
            if (groupAct4Dimension != null) groupAct4Dimension.SetActive(stage == CleansingDimensionStage.Act4UncannyDimension);
            if (groupPostAct4 != null) groupPostAct4.SetActive(stage == CleansingDimensionStage.PostAct4Act5AndCleansing);

            if (stage == CleansingDimensionStage.PreAct4Indoor)
            {
                RenderSettings.ambientMode = AmbientMode.Trilight;
                RenderSettings.ambientSkyColor     = new Color(0.58f, 0.60f, 0.64f);
                RenderSettings.ambientEquatorColor = new Color(0.46f, 0.47f, 0.50f);
                RenderSettings.ambientGroundColor  = new Color(0.32f, 0.33f, 0.36f);
                RenderSettings.fog = true;
                RenderSettings.fogMode = FogMode.Linear;
                RenderSettings.fogColor = new Color(0.18f, 0.21f, 0.26f);
                RenderSettings.fogStartDistance = 30f;
                RenderSettings.fogEndDistance = 105f;
                SetCameraSkyColor(new Color(0.18f, 0.21f, 0.26f));
            }
            else if (stage == CleansingDimensionStage.Act4UncannyDimension)
            {
                // Authentic Act 4 Golden-Dawn ExponentialSquared Distance Fog (matches OutdoorDistanceFogController.goldenPreset!)
                // Wraps tall Kenney skyscrapers smoothly in warm golden haze and completely hides the abyss below!
                Color goldenFog = new Color(0.8431f, 0.7255f, 0.5255f, 1f); // #D7B986 (real Act 4 Golden Horizon Mist)
                RenderSettings.ambientMode = AmbientMode.Trilight;
                RenderSettings.ambientSkyColor     = new Color(0.9490f, 0.8235f, 0.6431f);
                RenderSettings.ambientEquatorColor = new Color(0.7882f, 0.6510f, 0.5098f);
                RenderSettings.ambientGroundColor  = new Color(0.5569f, 0.4588f, 0.3765f);
                RenderSettings.fog = true;
                RenderSettings.fogMode = FogMode.ExponentialSquared;
                RenderSettings.fogColor = goldenFog;
                RenderSettings.fogDensity = 0.0175f;
                SetCameraSkyColor(goldenFog, farClipOverride: 155f);
            }
            else
            {
                ApplyPostAct4Lighting(false);
            }

            if (playAudio && dimensionShiftClip != null)
            {
                var p = GameLoopManager.Instance != null ? GameLoopManager.Instance.Player : null;
                Vector3 pos = p != null ? p.transform.position : transform.position;
                PlayAudio(dimensionShiftClip, pos, 0.48f, stage == CleansingDimensionStage.Act4UncannyDimension ? 0.92f : 0.78f);
            }
        }

        private void ApplyPostAct4Lighting(bool pureWhiteCleansing)
        {
            RenderSettings.ambientMode = AmbientMode.Trilight;
            if (pureWhiteCleansing)
            {
                RenderSettings.ambientSkyColor     = new Color(0.95f, 0.96f, 0.98f);
                RenderSettings.ambientEquatorColor = new Color(0.88f, 0.90f, 0.93f);
                RenderSettings.ambientGroundColor  = new Color(0.80f, 0.83f, 0.86f);
                RenderSettings.fog = true;
                RenderSettings.fogMode = FogMode.Linear;
                RenderSettings.fogColor = new Color(0.96f, 0.97f, 0.99f);
                RenderSettings.fogStartDistance = 20f;
                RenderSettings.fogEndDistance = 90f;
                SetCameraSkyColor(new Color(0.96f, 0.97f, 0.99f));
            }
            else
            {
                RenderSettings.ambientSkyColor     = new Color(0.52f, 0.52f, 0.54f);
                RenderSettings.ambientEquatorColor = new Color(0.40f, 0.40f, 0.42f);
                RenderSettings.ambientGroundColor  = new Color(0.28f, 0.28f, 0.30f);
                RenderSettings.fog = true;
                RenderSettings.fogMode = FogMode.Linear;
                RenderSettings.fogColor = new Color(0.18f, 0.19f, 0.22f);
                RenderSettings.fogStartDistance = 28f;
                RenderSettings.fogEndDistance = 96f;
                SetCameraSkyColor(new Color(0.18f, 0.19f, 0.22f));
            }
        }

        private void SetCameraSkyColor(Color color, float farClipOverride = -1f)
        {
            var glm = GameLoopManager.Instance;
            var cam = glm != null && glm.Player != null ? glm.Player.PlayerCamera : Camera.main;
            if (cam == null) return;
            if (!_savedCamState)
            {
                _origClearFlags = cam.clearFlags;
                _origBgColor = cam.backgroundColor;
                _origFarClip = cam.farClipPlane;
                _savedCamState = true;
            }
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = color;
            cam.farClipPlane = farClipOverride > 10f ? farClipOverride : _origFarClip;
        }

        private void RestoreCameraClear()
        {
            if (!_savedCamState) return;
            var glm = GameLoopManager.Instance;
            var cam = glm != null && glm.Player != null ? glm.Player.PlayerCamera : Camera.main;
            if (cam != null)
            {
                cam.clearFlags = _origClearFlags;
                cam.backgroundColor = _origBgColor;
                cam.farClipPlane = _origFarClip;
            }
            _savedCamState = false;
        }

        private static void PlayAudio(AudioClip clip, Vector3 pos, float volume, float pitch)
        {
            if (clip == null) return;
            var go = new GameObject("Act6_CleansingSFX");
            go.transform.position = pos;
            var src = go.AddComponent<AudioSource>();
            src.clip = clip;
            src.volume = volume;
            src.pitch = pitch;
            src.spatialBlend = 0.25f;
            src.Play();
            Destroy(go, clip.length / Mathf.Max(0.1f, pitch) + 0.1f);
        }
    }
}
