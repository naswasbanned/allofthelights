using UnityEngine;
using AllOfTheLights;

namespace AllOfTheLights.Entities
{
    /// <summary>
    /// One-shot (non-looping) controller for the colossal Act 4 Giant Watcher outside
    /// Floor 15 (Shattered Observatory).
    /// Features realistic 3D bone-attached spatial audio with distance-based atmospheric LPF,
    /// RoomAcoustics.Echo integration (non-invasive), distance-scaled camera impact shake,
    /// and a lightweight concrete-dust debris burst when slamming into KenneyTower_01_Near.
    /// </summary>
    public class Act4GiantWatcherController : MonoBehaviour
    {
        [Header("Animator & Unified One-Shot Clip")]
        [SerializeField] private Animator animator;
        [SerializeField] private string sequenceStateName = "ClimbJumpVanish";

        [Header("One-Shot Trigger & Pacing")]
        [Tooltip("Wait until the player walks out of the elevator onto the Observatory sky-neck (X > triggerMinX) before starting the one-shot.")]
        [SerializeField] private bool waitForPlayerExitElevator = true;
        [SerializeField] private float triggerMinX = -5.5f;
        [SerializeField] private float startDelay = 0.6f;
        [SerializeField] private float playbackSpeed = 0.90f;

        [Header("Live Player Eye Tracking")]
        [SerializeField] private Transform eyeAimBone;
        [SerializeField] private float eyeTrackWeight = 0.50f;
        [SerializeField] private float eyeMaxAngleDeg = 18f;
        [SerializeField] private float eyeTrackSmooth = 3.5f;

        [Header("Synced 3D Audio (Existing Project SFX — Ready Out of Box)")]
        [SerializeField] private AudioClip breathClip;
        [SerializeField] private AudioClip impactSlamClip;
        [SerializeField] private AudioClip heavyCrashClip;
        [SerializeField] private AudioClip windWhooshClip;
        [SerializeField] private AudioClip windSwellClip;
        [SerializeField] private AudioClip structureCreakClip;
        [SerializeField] private AudioClip clawScrapeClip;

        [Header("Optional Future Finalized Audio Slots (Drag-and-Drop Ready)")]
        [SerializeField] private AudioClip optionalTitanGroanClip;
        [SerializeField] private AudioClip optionalBlinkSquelchClip;

        [Header("3D Realism & Camera Shake Tuning")]
        [SerializeField] private float masterAudioScale = 1.0f;
        [SerializeField] private float impactShakeMax = 0.032f;
        [SerializeField] private float launchShakeMax = 0.014f;
        [SerializeField] private Vector3 landingDebrisWorldPos = new Vector3(68.8f, 22.0f, 32.0f);

        private enum Phase { WaitingTrigger, Delay, PlayingOnce, Finished }
        private Phase _phase = Phase.WaitingTrigger;
        private float _timer;

        // One-shot beat flags
        private bool _cueClimbCreak;
        private bool _cueBreath;
        private bool _cueLeapWhoosh;
        private bool _cueTowerSlam;
        private bool _cueCrawlScrape1;
        private bool _cueCrawlScrape2;

        private Quaternion _eyeTrackOffset = Quaternion.identity;
        private bool _manualPreviewHold;
        private Renderer[] _renderers;

        // Moving 3D audio emitters attached to Body_CTRL so sound moves across the 49m skyline leap!
        private Transform _bodyCtrl;
        private AudioSource _impactSource;
        private AudioLowPassFilter _impactLpf;
        private AudioSource _detailSource;
        private AudioLowPassFilter _detailLpf;
        private ParticleSystem _debrisPs;

        private void Awake()
        {
            if (GetComponent<Act4OuterLobbyWatcherController>() != null)
            {
                enabled = false;
                return;
            }
            if (animator == null)
                animator = GetComponent<Animator>() ?? GetComponentInChildren<Animator>();

            if (eyeAimBone == null)
                eyeAimBone = FindDeepChild(transform, "Eye_Main_Aim");

            _bodyCtrl = FindDeepChild(transform, "Body_CTRL") ?? transform;

            _renderers = GetComponentsInChildren<Renderer>(true);
            foreach (var smr in GetComponentsInChildren<SkinnedMeshRenderer>(true))
                smr.updateWhenOffscreen = true;

            BuildSpatialAudioRig();
            BuildDebrisParticleSystem();
        }

        private void BuildSpatialAudioRig()
        {
            // Emitter 1: Colossal Sub-Bass & Impact layer (carries far across open skyline + feeds RoomAcoustics reverb)
            var impGo = new GameObject("GW_ImpactAudio3D");
            impGo.transform.SetParent(_bodyCtrl, false);
            impGo.transform.localPosition = Vector3.zero;
            _impactSource = impGo.AddComponent<AudioSource>();
            _impactSource.playOnAwake = false;
            _impactSource.loop = false;
            _impactSource.spatialBlend = 0.72f;
            _impactSource.spread = 48f;
            _impactSource.dopplerLevel = 0.25f;
            _impactSource.rolloffMode = AudioRolloffMode.Logarithmic;
            _impactSource.minDistance = 26f;
            _impactSource.maxDistance = 190f;
            _impactSource.reverbZoneMix = 1.0f;
            _impactLpf = impGo.AddComponent<AudioLowPassFilter>();
            _impactLpf.cutoffFrequency = 4200f;

            // Emitter 2: Directional Detail layer (breath, creaks, claw scrapes, wind rush — tighter range + stronger air absorption)
            var detGo = new GameObject("GW_DetailAudio3D");
            detGo.transform.SetParent(_bodyCtrl, false);
            detGo.transform.localPosition = Vector3.zero;
            _detailSource = detGo.AddComponent<AudioSource>();
            _detailSource.playOnAwake = false;
            _detailSource.loop = false;
            _detailSource.spatialBlend = 0.94f;
            _detailSource.spread = 24f;
            _detailSource.dopplerLevel = 0.45f;
            _detailSource.rolloffMode = AudioRolloffMode.Logarithmic;
            _detailSource.minDistance = 16f;
            _detailSource.maxDistance = 135f;
            _detailSource.reverbZoneMix = 1.0f;
            _detailLpf = detGo.AddComponent<AudioLowPassFilter>();
            _detailLpf.cutoffFrequency = 6000f;
        }

        private void BuildDebrisParticleSystem()
        {
            var go = new GameObject("GW_LandingDebrisVFX");
            go.transform.SetParent(transform, false);
            go.transform.position = landingDebrisWorldPos;

            _debrisPs = go.AddComponent<ParticleSystem>();
            _debrisPs.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = _debrisPs.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 2.6f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.4f, 2.8f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.8f, 6.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.45f, 1.85f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.68f, 0.72f, 0.76f, 0.45f),
                new Color(0.42f, 0.46f, 0.50f, 0.60f));
            main.gravityModifier = 0.45f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 48;

            var emission = _debrisPs.emission;
            emission.enabled = true;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 34) });

            var shape = _debrisPs.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(1.5f, 12.0f, 14.0f);

            var colOverLife = _debrisPs.colorOverLifetime;
            colOverLife.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0.75f, 0f), new GradientAlphaKey(0.45f, 0.45f), new GradientAlphaKey(0f, 1f) });
            colOverLife.color = grad;

            var pr = go.GetComponent<ParticleSystemRenderer>();
            Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default");
            var mat = new Material(sh);
            mat.SetTexture("_BaseMap", CreateSoftDustTexture());
            mat.SetColor("_BaseColor", new Color(0.75f, 0.78f, 0.80f, 0.72f));
            mat.SetFloat("_Surface", 1f);
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            pr.sharedMaterial = mat;
            pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            pr.receiveShadows = false;
        }

        private static Texture2D CreateSoftDustTexture()
        {
            const int s = 64;
            var t = new Texture2D(s, s, TextureFormat.RGBA32, false);
            t.wrapMode = TextureWrapMode.Clamp;
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float dx = (x + 0.5f) / s * 2f - 1f;
                float dy = (y + 0.5f) / s * 2f - 1f;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01(1f - r);
                a = a * a * (3f - 2f * a);
                t.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
            t.Apply();
            return t;
        }

        private void OnEnable()
        {
            _manualPreviewHold = false;
            ResetCues();
            _eyeTrackOffset = Quaternion.identity;
            _phase = waitForPlayerExitElevator ? Phase.WaitingTrigger : Phase.Delay;
            _timer = Mathf.Max(0f, startDelay);

            SetRenderersVisible(false);
            if (animator != null)
            {
                animator.enabled = true;
                animator.speed = 0f;
                animator.Play(sequenceStateName, 0, 0f);
                animator.Update(0f);
            }
        }

        private void ResetCues()
        {
            _cueClimbCreak = false;
            _cueBreath = false;
            _cueLeapWhoosh = false;
            _cueTowerSlam = false;
            _cueCrawlScrape1 = false;
            _cueCrawlScrape2 = false;
        }

        private void Update()
        {
            if (_manualPreviewHold || animator == null || _phase == Phase.Finished) return;

            switch (_phase)
            {
                case Phase.WaitingTrigger:
                {
                    Camera cam = Camera.main;
                    if (cam == null || cam.transform.position.x > triggerMinX)
                    {
                        _phase = Phase.Delay;
                        _timer = Mathf.Max(0f, startDelay);
                    }
                    break;
                }

                case Phase.Delay:
                    _timer -= Time.deltaTime;
                    if (_timer <= 0f)
                        StartOneShot();
                    break;

                case Phase.PlayingOnce:
                {
                    UpdateDistanceAcoustics();
                    var st = animator.GetCurrentAnimatorStateInfo(0);
                    float nt = st.normalizedTime;

                    // 1. Climbing up between North towers (0.10): distant structural metal groan
                    if (!_cueClimbCreak && nt >= 0.10f)
                    {
                        _cueClimbCreak = true;
                        PlayDetail(structureCreakClip, 0.42f, 0.78f, sendEcho: false);
                        if (optionalTitanGroanClip != null)
                            PlayImpact(optionalTitanGroanClip, 0.55f, 0.85f, sendEcho: true);
                    }

                    // 2. Perched Stare (0.24): colossal breath + subtle rumble
                    if (!_cueBreath && nt >= 0.24f)
                    {
                        _cueBreath = true;
                        PlayDetail(breathClip, 0.58f, 0.84f, sendEcho: false);
                        if (optionalBlinkSquelchClip != null)
                            PlayDetail(optionalBlinkSquelchClip, 0.26f, 0.85f, sendEcho: false);
                    }

                    // 3. Colossal 49m Leap Push-Off (0.46): wind whoosh + push-off thud + micro-shake
                    if (!_cueLeapWhoosh && nt >= 0.46f)
                    {
                        _cueLeapWhoosh = true;
                        PlayDetail(windWhooshClip, 0.72f, 0.74f, sendEcho: false);
                        PlayDetail(windSwellClip, 0.48f, 0.86f, sendEcho: false);
                        PlayImpact(impactSlamClip, 0.45f, 0.82f, sendEcho: true);
                        TriggerDistanceShake(launchShakeMax, 0.26f);
                    }

                    // 4. Heavy Slam onto KenneyTower_01_Near (0.57): massive impact + crash + camera shake + dust burst!
                    if (!_cueTowerSlam && nt >= 0.57f)
                    {
                        _cueTowerSlam = true;
                        PlayImpact(impactSlamClip, 0.92f, 0.68f, sendEcho: true);
                        PlayImpact(heavyCrashClip, 0.62f, 0.64f, sendEcho: true);
                        PlayDetail(structureCreakClip, 0.55f, 0.72f, sendEcho: false);
                        TriggerDistanceShake(impactShakeMax, 0.44f);
                        if (_debrisPs != null)
                        {
                            _debrisPs.transform.position = landingDebrisWorldPos;
                            _debrisPs.Play(true);
                        }
                    }

                    // 5. Wrapping SW Corner (0.71): heavy chitin/steel scrape + distant breath
                    if (!_cueCrawlScrape1 && nt >= 0.71f)
                    {
                        _cueCrawlScrape1 = true;
                        PlayDetail(clawScrapeClip, 0.50f, 0.76f, sendEcho: true);
                    }

                    // 6. Peeling trailing legs off corner behind tower (0.83): fading distant creak
                    if (!_cueCrawlScrape2 && nt >= 0.83f)
                    {
                        _cueCrawlScrape2 = true;
                        PlayDetail(clawScrapeClip, 0.36f, 0.70f, sendEcho: false);
                    }

                    if (nt >= 0.995f)
                    {
                        _phase = Phase.Finished;
                        animator.speed = 0f;
                        animator.enabled = false;
                        SetRenderersVisible(false);
                    }
                    break;
                }
            }
        }

        private void UpdateDistanceAcoustics()
        {
            Camera cam = Camera.main;
            if (cam == null || _bodyCtrl == null) return;

            Vector3 pos = _bodyCtrl.position;
            float dist = Vector3.Distance(cam.transform.position, pos);
            // Air naturally absorbs high frequencies over long outdoor skyline distances + vertical depth
            float depthPenalty = pos.y < 0f ? Mathf.Clamp01(-pos.y / 35f) : 0f;
            float distT = Mathf.InverseLerp(18f, 115f, dist);

            if (_detailLpf != null)
                _detailLpf.cutoffFrequency = Mathf.Lerp(9500f, 1100f, Mathf.Clamp01(distT + depthPenalty * 0.55f));
            if (_impactLpf != null)
                _impactLpf.cutoffFrequency = Mathf.Lerp(5200f, 850f, Mathf.Clamp01(distT * 0.85f + depthPenalty * 0.5f));
        }

        private void PlayImpact(AudioClip clip, float volume, float pitch, bool sendEcho)
        {
            if (clip == null || _impactSource == null) return;
            float vol = Mathf.Clamp01(volume * masterAudioScale);
            _impactSource.pitch = pitch;
            _impactSource.PlayOneShot(clip, vol);
            if (sendEcho && _bodyCtrl != null)
                RoomAcoustics.Echo(clip, _bodyCtrl.position, vol * 0.55f, pitch);
        }

        private void PlayDetail(AudioClip clip, float volume, float pitch, bool sendEcho)
        {
            if (clip == null || _detailSource == null) return;
            float vol = Mathf.Clamp01(volume * masterAudioScale);
            _detailSource.pitch = pitch;
            _detailSource.PlayOneShot(clip, vol);
            if (sendEcho && _bodyCtrl != null)
                RoomAcoustics.Echo(clip, _bodyCtrl.position, vol * 0.45f, pitch);
        }

        private void TriggerDistanceShake(float maxIntensity, float duration)
        {
            var glm = GameLoopManager.Instance;
            var player = glm != null ? glm.Player : null;
            if (player == null || _bodyCtrl == null) return;

            float dist = Vector3.Distance(player.transform.position, _bodyCtrl.position);
            // Realistic distance falloff: full punch near ~25m, softer deep tremor at ~85m
            float factor = Mathf.Lerp(1.0f, 0.32f, Mathf.InverseLerp(22f, 95f, dist));
            player.TriggerCameraImpactShake(maxIntensity * factor, duration);
        }

        private void LateUpdate()
        {
            if (eyeAimBone == null || eyeTrackWeight <= 0.001f) return;
            if (_phase != Phase.PlayingOnce && !_manualPreviewHold) return;

            Camera cam = Camera.main;
            if (cam == null) return;

            Vector3 toPlayer = cam.transform.position - eyeAimBone.position;
            if (toPlayer.sqrMagnitude < 1f) return;

            float norm = animator != null ? animator.GetCurrentAnimatorStateInfo(0).normalizedTime : 0.3f;
            bool inStareWindow = _manualPreviewHold || (norm >= 0.16f && norm <= 0.38f) || (norm >= 0.57f && norm <= 0.76f);
            float w = inStareWindow ? eyeTrackWeight : 0f;

            Quaternion targetOffset = Quaternion.identity;
            if (w > 0.001f)
            {
                Vector3 localDir = eyeAimBone.InverseTransformDirection(toPlayer.normalized);
                float yaw = Mathf.Clamp(Mathf.Atan2(localDir.x, Mathf.Max(0.2f, -localDir.z)) * Mathf.Rad2Deg, -eyeMaxAngleDeg, eyeMaxAngleDeg);
                float pitch = Mathf.Clamp(Mathf.Asin(Mathf.Clamp(localDir.y, -1f, 1f)) * Mathf.Rad2Deg, -eyeMaxAngleDeg * 0.75f, eyeMaxAngleDeg * 0.75f);
                targetOffset = Quaternion.Euler(pitch * w, yaw * w, 0f);
            }

            _eyeTrackOffset = Quaternion.Slerp(_eyeTrackOffset, targetOffset, Time.deltaTime * eyeTrackSmooth);
            eyeAimBone.localRotation = eyeAimBone.localRotation * _eyeTrackOffset;
        }

        private void StartOneShot()
        {
            _phase = Phase.PlayingOnce;
            ResetCues();
            SetRenderersVisible(true);
            animator.enabled = true;
            animator.speed = playbackSpeed;
            animator.Play(sequenceStateName, 0, 0f);
            animator.Update(0f);
        }

        private void SetRenderersVisible(bool visible)
        {
            if (_renderers == null) return;
            for (int i = 0; i < _renderers.Length; i++)
                if (_renderers[i] != null) _renderers[i].enabled = visible;
        }

        public void SetPreviewPose(float normalizedTime, bool holdPaused = true)
        {
            if (animator == null)
                animator = GetComponent<Animator>() ?? GetComponentInChildren<Animator>();
            if (animator == null) return;

            _manualPreviewHold = holdPaused;
            SetRenderersVisible(true);
            animator.enabled = true;
            animator.Play(sequenceStateName, 0, Mathf.Clamp01(normalizedTime));
            animator.Update(0f);
            animator.speed = holdPaused ? 0f : playbackSpeed;
        }

        private static Transform FindDeepChild(Transform parent, string targetName)
        {
            foreach (Transform c in parent)
            {
                if (c.name == targetName) return c;
                var found = FindDeepChild(c, targetName);
                if (found != null) return found;
            }
            return null;
        }
    }
}
