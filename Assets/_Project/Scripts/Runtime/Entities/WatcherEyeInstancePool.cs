using UnityEngine;
using UnityEngine.Rendering;

namespace AllOfTheLights
{
    /// <summary>
    /// Shared GPU-instanced 2D almond-eye renderer used by BOTH:
    /// - Part A: WatcherIntroRoom (up to 300 eyes in ONE Graphics.DrawMeshInstanced draw call!)
    /// - Part B: WatcherGroup (6-8 roaming eyes on Act 3 floors after Floor 10)
    /// ZERO runtime Instantiate, ZERO per-eye GameObjects/Animators, ZERO lights, ZERO shadows!
    /// Always rendered strictly on Layer 0 (Default) & Main Camera (never ViewmodelCamera).
    /// </summary>
    public class WatcherEyeInstancePool
    {
        public struct EyeData
        {
            public Vector3 position;
            public Vector3 surfaceNormal;
            public float width;
            public float rollDeg;
            public float billboardBlend; // 0 = flush on wall/ceiling, 1 = face camera

            public float openStartTime;
            public float openDuration;
            public float closeDelay;
            public float closeDuration;
            public float closeElapsed;
            public bool isClosing;
            public bool isSlamClose;

            public float visibility;     // 0..1 smooth fade/open
            public float blinkTimer;     // -1 idle, >=0 mid blink
            public float nextBlinkTime;
            public float blinkIntervalMin;
            public float blinkIntervalMax;
            public float blinkDuration;

            public Vector2 pupilOffset;
            public Vector2 saccadeOffset;
            public float nextSaccadeTime;
        }

        private const int HardCap = 300;
        private readonly EyeData[] _eyes;
        private readonly Matrix4x4[] _matrices;
        private readonly Vector4[] _pupilArr;
        private readonly float[] _blinkArr;
        private readonly float[] _alphaArr;
        private readonly float[] _emissionArr;
        private readonly MaterialPropertyBlock _mpb;

        private readonly int _capacity;
        private int _activeCount;

        private static readonly int PupilOffsetId = Shader.PropertyToID("_PupilOffset");
        private static readonly int BlinkId = Shader.PropertyToID("_Blink");
        private static readonly int AlphaId = Shader.PropertyToID("_Alpha");
        private static readonly int EmissionScaleId = Shader.PropertyToID("_EmissionScale");

        public int ActiveCount => _activeCount;
        public int Capacity => _capacity;
        public EyeData[] Eyes => _eyes;

        public WatcherEyeInstancePool(int capacity = HardCap)
        {
            _capacity = Mathf.Clamp(capacity, 1, HardCap);
            _eyes = new EyeData[_capacity];
            _matrices = new Matrix4x4[_capacity];
            _pupilArr = new Vector4[_capacity];
            _blinkArr = new float[_capacity];
            _alphaArr = new float[_capacity];
            _emissionArr = new float[_capacity];
            _mpb = new MaterialPropertyBlock();
        }

        public void Clear()
        {
            _activeCount = 0;
        }

        public int AddEye(
            Vector3 position,
            Vector3 surfaceNormal,
            float widthMeters,
            float rollDeg,
            float billboardBlend,
            float openStartTime,
            float openDuration,
            float startVisibility = 0f,
            float blinkMin = 2.8f,
            float blinkMax = 7.8f,
            float blinkDur = 0.20f)
        {
            if (_activeCount >= _capacity) return -1;
            int idx = _activeCount++;
            _eyes[idx] = new EyeData
            {
                position = position,
                surfaceNormal = surfaceNormal.sqrMagnitude > 0.001f ? surfaceNormal.normalized : Vector3.forward,
                width = Mathf.Max(0.18f, widthMeters),
                rollDeg = rollDeg,
                billboardBlend = Mathf.Clamp01(billboardBlend),
                openStartTime = openStartTime,
                openDuration = Mathf.Max(0.08f, openDuration),
                closeDelay = 0f,
                closeDuration = 0.35f,
                isClosing = false,
                visibility = Mathf.Clamp01(startVisibility),
                blinkTimer = -1f,
                nextBlinkTime = Random.Range(0.9f, blinkMax),
                blinkIntervalMin = blinkMin,
                blinkIntervalMax = blinkMax,
                blinkDuration = blinkDur,
                pupilOffset = Vector2.zero,
                saccadeOffset = Vector2.zero,
                nextSaccadeTime = Random.Range(0.4f, 3.8f)
            };
            return idx;
        }

        public void TriggerSlamCloseAll(float slamDuration)
        {
            float d = Mathf.Max(0.16f, slamDuration);
            for (int i = 0; i < _activeCount; i++)
            {
                _eyes[i].isClosing = true;
                _eyes[i].isSlamClose = true;
                _eyes[i].closeDelay = 0f;
                _eyes[i].closeElapsed = 0f;
                _eyes[i].closeDuration = d;
            }
        }

        public void TriggerStaggeredClose(float staggerMin, float staggerMax, float closeDuration)
        {
            // Fisher-Yates shuffle order in-place via temporary small index array
            int n = _activeCount;
            if (n == 0) return;
            int[] order = new int[n];
            for (int i = 0; i < n; i++) order[i] = i;
            for (int i = n - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (order[i], order[j]) = (order[j], order[i]);
            }
            float acc = 0f;
            float dur = Mathf.Max(0.15f, closeDuration);
            for (int k = 0; k < n; k++)
            {
                int idx = order[k];
                if (!_eyes[idx].isClosing)
                {
                    _eyes[idx].isClosing = true;
                    _eyes[idx].closeDelay = acc;
                    _eyes[idx].closeDuration = dur;
                }
                acc += Random.Range(staggerMin, staggerMax);
            }
        }

        public bool AreAllClosed()
        {
            for (int i = 0; i < _activeCount; i++)
                if (_eyes[i].visibility > 0.01f) return false;
            return true;
        }

        public int CountOpenOrOpening()
        {
            int c = 0;
            for (int i = 0; i < _activeCount; i++)
                if (_eyes[i].visibility > 0.02f) c++;
            return c;
        }

        public int CountFullyOpen()
        {
            int c = 0;
            for (int i = 0; i < _activeCount; i++)
                if (_eyes[i].visibility >= 0.85f && !_eyes[i].isClosing) c++;
            return c;
        }

        public void ForceAllOpenImmediate()
        {
            for (int i = 0; i < _activeCount; i++)
            {
                _eyes[i].isClosing = false;
                _eyes[i].visibility = 1f;
                _eyes[i].blinkTimer = -1f;
            }
        }

        /// <summary>
        /// Steps animation and submits ONE single Graphics.DrawMeshInstanced call to mainCam on Layer 0.
        /// </summary>
        public void UpdateAndDraw(
            Mesh quadMesh,
            Material instancedMat,
            Camera mainCam,
            float dt,
            float elapsedSinceStart,
            float maxPupilDeg,
            float baseEmission,
            float fadeStartDist,
            float fadeEndDist,
            float lookSpeed = 6.0f,
            float minDistFade = 0.40f)
        {
            if (_activeCount <= 0 || quadMesh == null || instancedMat == null || mainCam == null) return;

            if (!instancedMat.enableInstancing) instancedMat.enableInstancing = true;

            Vector3 camPos = mainCam.transform.position;
            float maxSin = Mathf.Sin(Mathf.Clamp(maxPupilDeg, 8f, 65f) * Mathf.Deg2Rad);
            int drawCount = 0;
            float now = Time.time;

            for (int i = 0; i < _activeCount; i++)
            {
                ref var e = ref _eyes[i];

                // 1. Open / Close state machine
                float blinkWeight = 0f;
                float alphaWeight = 0f;
                if (e.isClosing)
                {
                    if (e.closeDelay > 0f)
                    {
                        e.closeDelay -= dt;
                        alphaWeight = e.visibility * e.visibility * (3f - 2f * e.visibility);
                    }
                    else if (e.isSlamClose)
                    {
                        // Explicit simultaneous eyelid slam-shut: eyelids visibly close 0->1 while staying FULLY opaque until shut!
                        e.closeElapsed += dt;
                        float p = Mathf.Clamp01(e.closeElapsed / e.closeDuration);
                        blinkWeight = Mathf.Pow(p, 0.72f);
                        alphaWeight = p < 0.80f ? 1.0f : Mathf.Clamp01(1.0f - (p - 0.80f) / 0.20f);
                        e.visibility = 1.0f - p;
                    }
                    else
                    {
                        e.visibility = Mathf.MoveTowards(e.visibility, 0f, dt / e.closeDuration);
                        float sv = e.visibility * e.visibility * (3f - 2f * e.visibility);
                        blinkWeight = 1f - sv;
                        alphaWeight = sv;
                    }
                }
                else
                {
                    if (elapsedSinceStart >= e.openStartTime)
                    {
                        float tOpen = Mathf.Clamp01((elapsedSinceStart - e.openStartTime) / e.openDuration);
                        e.visibility = Mathf.Max(e.visibility, tOpen * tOpen * (3f - 2f * tOpen));
                    }

                    // Gentle slow async blinking only once mostly open
                    if (e.visibility > 0.7f)
                    {
                        if (e.blinkTimer >= 0f)
                        {
                            e.blinkTimer += dt;
                            float half = Mathf.Max(0.06f, e.blinkDuration * 0.5f);
                            float hold = 0.04f;
                            if (e.blinkTimer < half)
                                blinkWeight = Mathf.Clamp01(e.blinkTimer / half);
                            else if (e.blinkTimer < half + hold)
                                blinkWeight = 1f;
                            else if (e.blinkTimer < half * 2f + hold)
                                blinkWeight = 1f - Mathf.Clamp01((e.blinkTimer - half - hold) / half);
                            else
                            {
                                blinkWeight = 0f;
                                e.blinkTimer = -1f;
                            }
                        }
                        else if (now >= e.nextBlinkTime)
                        {
                            e.blinkTimer = 0f;
                            e.nextBlinkTime = now + Random.Range(e.blinkIntervalMin, e.blinkIntervalMax);
                        }
                    }

                    float sv = e.visibility * e.visibility * (3f - 2f * e.visibility);
                    blinkWeight = Mathf.Max(blinkWeight, 1f - sv);
                    alphaWeight = sv;
                }

                // Skip invisible instances entirely for GPU fill-rate savings!
                if (alphaWeight <= 0.004f && e.visibility <= 0.004f) continue;

                // 2. Compute rotation (wall-hugging or soft camera-facing billboard)
                Vector3 toCam = camPos - e.position;
                float dist = toCam.magnitude;
                Vector3 lookDir = e.surfaceNormal;
                if (e.billboardBlend > 0.001f && dist > 0.05f)
                {
                    Vector3 flatToCam = toCam;
                    flatToCam.y *= 0.35f;
                    if (flatToCam.sqrMagnitude > 0.001f)
                        lookDir = Vector3.Slerp(e.surfaceNormal, flatToCam.normalized, e.billboardBlend).normalized;
                }

                Vector3 upRef = Mathf.Abs(lookDir.y) > 0.85f ? Vector3.forward : Vector3.up;
                // Unity Quad front normal is -Z -> LookRotation(-lookDir) faces player!
                Quaternion rot = Quaternion.LookRotation(-lookDir, upRef) * Quaternion.Euler(0f, 0f, e.rollDeg);

                // 3. Smooth clamped pupil tracking in eye-local UV space + micro-saccades
                if (!e.isClosing && now >= e.nextSaccadeTime)
                {
                    e.saccadeOffset = new Vector2(Random.Range(-0.07f, 0.07f), Random.Range(-0.05f, 0.05f));
                    e.nextSaccadeTime = now + Random.Range(1.6f, 4.5f);
                }
                if (dist > 0.05f)
                {
                    Vector3 localDir = Quaternion.Inverse(rot) * (toCam / dist);
                    // Unity Quad faces -Z with UV (1,0) at local +X -> +localDir.x shifts pupil RIGHT toward viewer's right!
                    Vector2 desired = new Vector2(
                        Mathf.Clamp(localDir.x / Mathf.Max(0.1f, maxSin), -1f, 1f),
                        Mathf.Clamp(localDir.y / Mathf.Max(0.1f, maxSin), -1f, 1f)
                    ) * 0.88f + e.saccadeOffset;
                    e.pupilOffset = Vector2.Lerp(e.pupilOffset, desired, dt * lookSpeed);
                }

                // 4. Distance fade & smooth shader params
                float distFade = 1f - Mathf.InverseLerp(fadeStartDist, fadeEndDist, dist);
                distFade = Mathf.Lerp(minDistFade, 1.0f, distFade);

                _matrices[drawCount] = Matrix4x4.TRS(e.position, rot, new Vector3(e.width, e.width * 0.50f, 1f));
                _pupilArr[drawCount] = new Vector4(e.pupilOffset.x, e.pupilOffset.y, 0f, 0f);
                _blinkArr[drawCount] = blinkWeight;
                _alphaArr[drawCount] = alphaWeight;
                _emissionArr[drawCount] = distFade * baseEmission;
                drawCount++;
            }

            if (drawCount <= 0) return;

            _mpb.Clear();
            _mpb.SetVectorArray(PupilOffsetId, _pupilArr);
            _mpb.SetFloatArray(BlinkId, _blinkArr);
            _mpb.SetFloatArray(AlphaId, _alphaArr);
            _mpb.SetFloatArray(EmissionScaleId, _emissionArr);

            // Drawn strictly on Layer 0 (Default) & Main Camera (ViewmodelCamera Layer 8 NEVER sees this!)
            Graphics.DrawMeshInstanced(
                quadMesh,
                0,
                instancedMat,
                _matrices,
                drawCount,
                _mpb,
                ShadowCastingMode.Off,
                false,
                0,
                mainCam);
        }
    }
}
