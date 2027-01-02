using UnityEngine;
using AllOfTheLights;

namespace AllOfTheLights.Entities
{
    /// <summary>
    /// One-shot (non-looping) controller for the colossal 8-legged Giant Watcher outside
    /// Floor 18 (The Outer Lobby)'s soaring East Glass Curtain Wall:
    ///   1. Enters Top -> Bottom (legs drop onto exterior glass rim, head lowers in).
    ///   2. Sees throughout the room (sweeps North -> Center -> South -> Center with live eye tracking).
    ///   3. Releases grip & plunges downward into the golden abyss (never loops).
    /// Features realistic through-glass LPF muffling, moving 3D audio on Body_CTRL (fades naturally
    /// into depth as it falls to Y=-50m), non-invasive RoomAcoustics.Echo integration, distance-scaled
    /// camera impact shake, and falling dust debris along the top exterior glass rim.
    /// </summary>
    public class Act4OuterLobbyWatcherController : MonoBehaviour
    {
        [Header("Animator & One-Shot Clip")]
        [SerializeField] private Animator animator;
        [SerializeField] private string sequenceStateName = "OuterLobbyPeekJump";

        [Header("One-Shot Trigger & Pacing")]
        [SerializeField] private bool waitForPlayerAdvance = true;
        [SerializeField] private float triggerMinX = 14.0f;
        [SerializeField] private float startDelay = 0.45f;
        [SerializeField] private float playbackSpeed = 0.92f;

        [Header("Live Player Eye Tracking During Room Scan")]
        [SerializeField] private Transform eyeAimBone;
        [SerializeField] private float eyeTrackWeight = 0.45f;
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
        [SerializeField] private AudioClip metalStressClip;

        [Header("Optional Future Finalized Audio Slots (Drag-and-Drop Ready)")]
        [SerializeField] private AudioClip optionalTitanGroanClip;
        [SerializeField] private AudioClip optionalGlassStressClip;
        [SerializeField] private AudioClip optionalBlinkSquelchClip;

        [Header("3D Realism (Through-Glass Attenuation) & Camera Shake")]
        [SerializeField] private float masterAudioScale = 1.0f;
        [SerializeField] private float dropShakeMax = 0.028f;
        [SerializeField] private float arrivalShakeMax = 0.020f;
        [SerializeField] private Vector3 glassRimDebrisWorldPos = new Vector3(78.7f, 11.6f, 1.0f);

        private enum Phase { WaitingTrigger, Delay, PlayingOnce, Finished }
        private Phase _phase = Phase.WaitingTrigger;

        private Renderer[] _renderers;
        private Transform _bodyCtrl;
        private AudioSource _impactSource;
        private AudioLowPassFilter _impactLpf;
        private AudioSource _detailSource;
        private AudioLowPassFilter _detailLpf;
        private ParticleSystem _debrisPs;

        private float _timer;
        private bool _manualPreviewHold;
        private Quaternion _eyeTrackOffset = Quaternion.identity;

        // One-shot beat flags (aligned to 310-frame OuterLobbyPeekJump timeline)
        private bool _cueLegsDrop;
        private bool _cueHeadArrive;
        private bool _cueSweepNorth;
        private bool _cueBlinkCenter;
        private bool _cueSweepSouth;
        private bool _cueReleaseGrip;
        private bool _cueFallWhoosh;

        private void Awake()
        {
            var f15Ctrl = GetComponent<Act4GiantWatcherController>();
            if (f15Ctrl != null) f15Ctrl.enabled = false;

            if (animator == null)
                animator = GetComponent<Animator>() ?? GetComponentInChildren<Animator>();

            if (eyeAimBone == null)
                eyeAimBone = FindDeepChild(transform, "Eye_Main_Aim");

            _bodyCtrl = FindDeepChild(transform, "Body_CTRL") ?? transform;

            _renderers = GetComponentsInChildren<Renderer>(true);
            foreach (var r in _renderers)
            {
                if (r is SkinnedMeshRenderer smr) smr.updateWhenOffscreen = true;
            }

            BuildSpatialAudioRig();
            BuildGlassRimDebrisVfx();
        }

        private void BuildSpatialAudioRig()
        {
            // Emitter 1: Sub-Bass & Structural Impact (penetrates LobbyEast_Glass + shakes stone hall + feeds RoomAcoustics!)
            var impGo = new GameObject("GW_LobbyImpactAudio3D");
            impGo.transform.SetParent(_bodyCtrl, false);
            impGo.transform.localPosition = Vector3.zero;
            _impactSource = impGo.AddComponent<AudioSource>();
            _impactSource.playOnAwake = false;
            _impactSource.loop = false;
            _impactSource.spatialBlend = 0.68f;
            _impactSource.spread = 52f;
            _impactSource.dopplerLevel = 0.25f;
            _impactSource.rolloffMode = AudioRolloffMode.Logarithmic;
            _impactSource.minDistance = 20f;
            _impactSource.maxDistance = 155f;
            _impactSource.reverbZoneMix = 1.0f;
            _impactLpf = impGo.AddComponent<AudioLowPassFilter>();
            _impactLpf.cutoffFrequency = 2600f;

            // Emitter 2: Exterior Detail layer (heavily muffled through thick East Glass Curtain Wall -> authentic "outside" depth!)
            var detGo = new GameObject("GW_LobbyDetailAudio3D");
            detGo.transform.SetParent(_bodyCtrl, false);
            detGo.transform.localPosition = Vector3.zero;
            _detailSource = detGo.AddComponent<AudioSource>();
            _detailSource.playOnAwake = false;
            _detailSource.loop = false;
            _detailSource.spatialBlend = 0.94f;
            _detailSource.spread = 20f;
            _detailSource.dopplerLevel = 0.55f; // Audible downward pitch drop as it plunges past Y=0 -> -50m!
            _detailSource.rolloffMode = AudioRolloffMode.Logarithmic;
            _detailSource.minDistance = 12f;
            _detailSource.maxDistance = 115f;
            _detailSource.reverbZoneMix = 1.0f;
            _detailLpf = detGo.AddComponent<AudioLowPassFilter>();
            _detailLpf.cutoffFrequency = 2200f;
        }

        private void BuildGlassRimDebrisVfx()
        {
            var go = new GameObject("GW_GlassRimDebrisVFX");
            go.transform.SetParent(transform, false);
            go.transform.position = glassRimDebrisWorldPos;

            _debrisPs = go.AddComponent<ParticleSystem>();
            _debrisPs.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = _debrisPs.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 2.4f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.4f, 2.6f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, 3.8f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.35f, 1.35f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.85f, 0.74f, 0.55f, 0.48f),
                new Color(0.55f, 0.46f, 0.34f, 0.62f));
            main.gravityModifier = 0.55f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 44;

            var emission = _debrisPs.emission;
            emission.enabled = true;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 28) });

            var shape = _debrisPs.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(1.2f, 0.6f, 22.0f);

            var colOverLife = _debrisPs.colorOverLifetime;
            colOverLife.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0.75f, 0f), new GradientAlphaKey(0.45f, 0.5f), new GradientAlphaKey(0f, 1f) });
            colOverLife.color = grad;

            var pr = go.GetComponent<ParticleSystemRenderer>();
            Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default");
            var mat = new Material(sh);
            mat.SetTexture("_BaseMap", CreateSoftDustTexture());
            mat.SetColor("_BaseColor", new Color(0.86f, 0.76f, 0.58f, 0.70f));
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
            _phase = waitForPlayerAdvance ? Phase.WaitingTrigger : Phase.Delay;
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
            _cueLegsDrop = false;
            _cueHeadArrive = false;
            _cueSweepNorth = false;
            _cueBlinkCenter = false;
            _cueSweepSouth = false;
            _cueReleaseGrip = false;
            _cueFallWhoosh = false;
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
                    UpdateThroughGlassAcoustics();
                    var st = animator.GetCurrentAnimatorStateInfo(0);
                    float nt = st.normalizedTime;

                    // 1. Giant legs drop onto exterior glass rim from above (0.10): slam + steel creak + shake + dust!
                    if (!_cueLegsDrop && nt >= 0.10f)
                    {
                        _cueLegsDrop = true;
                        PlayImpact(impactSlamClip, 0.85f, 0.72f, sendEcho: true);
                        PlayDetail(metalStressClip != null ? metalStressClip : structureCreakClip, 0.58f, 0.76f, sendEcho: true);
                        TriggerDistanceShake(dropShakeMax, 0.36f);
                        if (_debrisPs != null)
                        {
                            _debrisPs.transform.position = glassRimDebrisWorldPos;
                            _debrisPs.Play(true);
                        }
                    }

                    // 2. Colossal head arrives low in glass & snaps eye open (0.23): deep breath + arrival thud
                    if (!_cueHeadArrive && nt >= 0.23f)
                    {
                        _cueHeadArrive = true;
                        PlayDetail(breathClip, 0.65f, 0.80f, sendEcho: false);
                        PlayImpact(heavyCrashClip, 0.45f, 0.66f, sendEcho: true);
                        if (optionalTitanGroanClip != null)
                            PlayImpact(optionalTitanGroanClip, 0.62f, 0.82f, sendEcho: true);
                        TriggerDistanceShake(arrivalShakeMax, 0.28f);
                    }

                    // 3. Peeking North aisle (0.33): glass/structure flexing under giant legs
                    if (!_cueSweepNorth && nt >= 0.33f)
                    {
                        _cueSweepNorth = true;
                        PlayDetail(optionalGlassStressClip != null ? optionalGlassStressClip : clawScrapeClip, 0.48f, 0.82f, sendEcho: true);
                    }

                    // 4. Slow blink mid-sweep through center (0.51)
                    if (!_cueBlinkCenter && nt >= 0.51f)
                    {
                        _cueBlinkCenter = true;
                        if (optionalBlinkSquelchClip != null)
                            PlayDetail(optionalBlinkSquelchClip, 0.34f, 0.84f, sendEcho: false);
                        PlayDetail(structureCreakClip, 0.42f, 0.74f, sendEcho: false);
                    }

                    // 5. Sweeping South aisle (0.58): creak & claw scrape across outer glass
                    if (!_cueSweepSouth && nt >= 0.58f)
                    {
                        _cueSweepSouth = true;
                        PlayDetail(optionalGlassStressClip != null ? optionalGlassStressClip : metalStressClip, 0.46f, 0.78f, sendEcho: true);
                    }

                    // 6. Leaning back & releasing grip off the building (0.76): unhook creak + dust puff
                    if (!_cueReleaseGrip && nt >= 0.76f)
                    {
                        _cueReleaseGrip = true;
                        PlayDetail(clawScrapeClip, 0.54f, 0.88f, sendEcho: true);
                        PlayDetail(metalStressClip, 0.44f, 0.84f, sendEcho: false);
                        if (_debrisPs != null)
                        {
                            _debrisPs.transform.position = glassRimDebrisWorldPos;
                            _debrisPs.Play(true);
                        }
                    }

                    // 7. Freefall plunge straight down into the golden abyss (0.83): whoosh rushing downward away from glass!
                    if (!_cueFallWhoosh && nt >= 0.83f)
                    {
                        _cueFallWhoosh = true;
                        PlayDetail(windWhooshClip, 0.78f, 0.70f, sendEcho: false);
                        PlayDetail(windSwellClip, 0.52f, 0.80f, sendEcho: false);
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

        private void UpdateThroughGlassAcoustics()
        {
            Camera cam = Camera.main;
            if (cam == null || _bodyCtrl == null) return;

            Vector3 pos = _bodyCtrl.position;
            float dist = Vector3.Distance(cam.transform.position, pos);
            // Thick East Glass Curtain Wall muffles treble (~2.4kHz ceiling), and falling below Y=0 into the abyss
            // progressively deepens occlusion down to ~500Hz so the fall feels genuinely deep & distant!
            float distT = Mathf.InverseLerp(12f, 95f, dist);
            float abyssDepthT = pos.y < 1.0f ? Mathf.Clamp01((1.0f - pos.y) / 38f) : 0f;
            float roofOcclusionT = pos.y > 13.0f ? Mathf.Clamp01((pos.y - 13.0f) / 16f) : 0f;
            float totalOcclusion = Mathf.Clamp01(distT * 0.65f + abyssDepthT * 0.75f + roofOcclusionT * 0.55f);

            if (_detailLpf != null)
                _detailLpf.cutoffFrequency = Mathf.Lerp(2600f, 520f, totalOcclusion);
            if (_impactLpf != null)
                _impactLpf.cutoffFrequency = Mathf.Lerp(3200f, 650f, totalOcclusion * 0.85f);
        }

        private void PlayImpact(AudioClip clip, float volume, float pitch, bool sendEcho)
        {
            if (clip == null || _impactSource == null) return;
            float vol = Mathf.Clamp01(volume * masterAudioScale);
            _impactSource.pitch = pitch;
            _impactSource.PlayOneShot(clip, vol);
            if (sendEcho && _bodyCtrl != null)
            {
                // Bounce echo from just inside the glass wall so RoomAcoustics casts cleanly across the 92m stone hall!
                Vector3 insideGlass = new Vector3(76.5f, Mathf.Clamp(_bodyCtrl.position.y, 1.5f, 10.5f), Mathf.Clamp(_bodyCtrl.position.z, -14f, 16f));
                RoomAcoustics.Echo(clip, insideGlass, vol * 0.62f, pitch);
            }
        }

        private void PlayDetail(AudioClip clip, float volume, float pitch, bool sendEcho)
        {
            if (clip == null || _detailSource == null) return;
            float vol = Mathf.Clamp01(volume * masterAudioScale);
            _detailSource.pitch = pitch;
            _detailSource.PlayOneShot(clip, vol);
            if (sendEcho && _bodyCtrl != null)
            {
                Vector3 insideGlass = new Vector3(76.5f, Mathf.Clamp(_bodyCtrl.position.y, 1.5f, 10.5f), Mathf.Clamp(_bodyCtrl.position.z, -14f, 16f));
                RoomAcoustics.Echo(clip, insideGlass, vol * 0.42f, pitch);
            }
        }

        private void TriggerDistanceShake(float maxIntensity, float duration)
        {
            var glm = GameLoopManager.Instance;
            var player = glm != null ? glm.Player : null;
            if (player == null || _bodyCtrl == null) return;

            float dist = Vector3.Distance(player.transform.position, _bodyCtrl.position);
            // Closer to the East glass -> heavier floor tremor; far down the 92m hall -> subtle deep vibration
            float factor = Mathf.Lerp(1.0f, 0.28f, Mathf.InverseLerp(14f, 88f, dist));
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

            float norm = animator != null ? animator.GetCurrentAnimatorStateInfo(0).normalizedTime : 0.35f;
            bool inScanWindow = _manualPreviewHold || (norm >= 0.20f && norm <= 0.74f);
            float w = inScanWindow ? eyeTrackWeight : 0f;

            Quaternion targetOffset = Quaternion.identity;
            if (w > 0.001f)
            {
                Vector3 localDir = eyeAimBone.InverseTransformDirection(toPlayer.normalized);
                float yaw = Mathf.Clamp(Mathf.Atan2(localDir.x, Mathf.Max(0.2f, -localDir.z)) * Mathf.Rad2Deg, -eyeMaxAngleDeg, eyeMaxAngleDeg);
                float pitch = Mathf.Clamp(Mathf.Asin(Mathf.Clamp(localDir.y, -1f, 1f)) * Mathf.Rad2Deg, -eyeMaxAngleDeg * 0.7f, eyeMaxAngleDeg * 0.7f);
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
            if (_renderers == null)
                _renderers = GetComponentsInChildren<Renderer>(true);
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
