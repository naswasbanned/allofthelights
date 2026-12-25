using System.Collections.Generic;
using UnityEngine;

namespace AllOfTheLights
{
    public enum GuardExpression { Netral, Waspada, Takut, Kaget, Marah, Lelah }

    /// <summary>
    /// Drives the full-body guard's face: FACS-style expression presets, random blinks,
    /// small eye movements (saccades) with optional look-at, and forehead / frown wrinkles.
    /// </summary>
    [DisallowMultipleComponent]
    public class GuardFaceController : MonoBehaviour
    {
        public SkinnedMeshRenderer face;
        [Tooltip("Optional: low-detail head used at a distance. Must have the same blend shapes in the same order.")]
        public SkinnedMeshRenderer faceFar;
        public Transform head;
        public Transform eyeLeft;
        public Transform eyeRight;
        public Texture wrinkleBrowUp;
        public Texture wrinkleFrown;

        [Header("Expression")]
        public GuardExpression expression = GuardExpression.Waspada;
        [Range(0f, 1f)] public float strength = 1f;
        [Min(0.02f)] public float blendTime = 0.22f;

        [Header("Life")]
        public bool autoBlink = true;
        public Vector2 blinkInterval = new Vector2(2.2f, 5.5f);
        public bool autoGaze = true;
        [Range(0f, 15f)] public float gazeWander = 6f;
        [Tooltip("Optional: eyes follow this target (clamped to a natural range).")]
        public Transform lookTarget;

        private const float BlinkClose = 0.07f, BlinkHold = 0.04f, BlinkOpen = 0.13f;
        private static readonly int DetailNormalId = Shader.PropertyToID("_DetailNormalMap");
        private static readonly int DetailScaleId = Shader.PropertyToID("_DetailNormalMapScale");

        private readonly struct Preset
        {
            public readonly GuardExpression Id;
            public readonly (string key, float value)[] Values;
            public Preset(GuardExpression id, params (string, float)[] values) { Id = id; Values = values; }
        }

        private static readonly Preset[] Presets =
        {
            new Preset(GuardExpression.Netral, ("AU04_BrowDown_L", 0.1f), ("AU04_BrowDown_R", 0.06f), ("AU07_LidTight_L", 0.08f), ("AU07_LidTight_R", 0.12f), ("AU24_LipPress", 0.1f)),
            new Preset(GuardExpression.Waspada, ("AU04_BrowDown_L", 0.48f), ("AU04_BrowDown_R", 0.36f), ("AU01_InnerBrowUp_L", 0.18f), ("AU01_InnerBrowUp_R", 0.1f), ("AU07_LidTight_L", 0.1f), ("AU07_LidTight_R", 0.2f), ("AU38_NostrilFlare_L", 0.35f), ("AU38_NostrilFlare_R", 0.35f), ("AU24_LipPress", 0.3f), ("AU15_CornersDown", 0.14f)),
            new Preset(GuardExpression.Takut, ("AU01_InnerBrowUp_L", 1.2f), ("AU01_InnerBrowUp_R", 1.1f), ("AU02_OuterBrowUp_L", 0.18f), ("AU02_OuterBrowUp_R", 0.12f), ("AU04_BrowDown_L", 0.3f), ("AU04_BrowDown_R", 0.34f), ("AU05_UpperLidUp_L", 0.95f), ("AU05_UpperLidUp_R", 0.85f), ("AU38_NostrilFlare_L", 0.6f), ("AU38_NostrilFlare_R", 0.6f), ("AU20_LipStretch", 0.55f), ("AU26_JawOpen", 0.26f), ("AU25_LipsPart", 0.45f), ("AU21_NeckTight", 0.5f)),
            new Preset(GuardExpression.Kaget, ("AU01_InnerBrowUp_L", 0.9f), ("AU01_InnerBrowUp_R", 0.85f), ("AU02_OuterBrowUp_L", 1f), ("AU02_OuterBrowUp_R", 0.9f), ("AU05_UpperLidUp_L", 0.75f), ("AU05_UpperLidUp_R", 0.7f), ("AU26_JawOpen", 0.55f), ("AU25_LipsPart", 0.3f)),
            new Preset(GuardExpression.Marah, ("AU04_BrowDown_L", 1f), ("AU04_BrowDown_R", 0.95f), ("AU05_UpperLidUp_L", 0.35f), ("AU05_UpperLidUp_R", 0.3f), ("AU07_LidTight_L", 0.45f), ("AU07_LidTight_R", 0.5f), ("AU09_NoseWrinkle_L", 0.45f), ("AU09_NoseWrinkle_R", 0.35f), ("AU38_NostrilFlare_L", 0.7f), ("AU38_NostrilFlare_R", 0.7f), ("AU24_LipPress", 0.75f), ("AU15_CornersDown", 0.25f)),
            new Preset(GuardExpression.Lelah, ("AU01_InnerBrowUp_L", 0.4f), ("AU01_InnerBrowUp_R", 0.28f), ("AU43_Blink_L", 0.34f), ("AU43_Blink_R", 0.4f), ("AU15_CornersDown", 0.3f), ("AU25_LipsPart", 0.25f)),
        };

        private readonly Dictionary<string, int> _index = new Dictionary<string, int>();
        private float[] _current, _target;
        private int _skinSlot = -1, _skinSlotFar = -1, _blinkL = -1, _blinkR = -1, _lidUpL = -1, _lidUpR = -1;
        private Quaternion _restL, _restR;
        private Vector3 _headUp, _headRight, _headForward;
        private MaterialPropertyBlock _block;
        private float _nextBlink, _blinkStart = -10f, _nextGaze;
        private Vector2 _gaze, _gazeTarget;
        private bool _ready;

        public void SetExpression(GuardExpression next, float weight = 1f) { expression = next; strength = Mathf.Clamp01(weight); }

        private void Awake() { Init(); }

        private void Init()
        {
            if (_ready || face == null || face.sharedMesh == null) return;
            Mesh mesh = face.sharedMesh;
            _index.Clear();
            for (int i = 0; i < mesh.blendShapeCount; i++)
            {
                string n = mesh.GetBlendShapeName(i);
                int dot = n.LastIndexOf('.');
                _index[dot >= 0 ? n.Substring(dot + 1) : n] = i;
            }
            _current = new float[mesh.blendShapeCount];
            _target = new float[mesh.blendShapeCount];
            _blinkL = Find("AU43_Blink_L"); _blinkR = Find("AU43_Blink_R");
            _lidUpL = Find("AU05_UpperLidUp_L"); _lidUpR = Find("AU05_UpperLidUp_R");
            Material[] mats = face.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
                if (mats[i] != null && mats[i].name.Contains("Skin_Head")) _skinSlot = i;
            if (faceFar != null)
            {
                mats = faceFar.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                    if (mats[i] != null && mats[i].name.Contains("Skin_Head")) _skinSlotFar = i;
            }
            if (eyeLeft != null) _restL = eyeLeft.localRotation;
            if (eyeRight != null) _restR = eyeRight.localRotation;
            if (head != null)
            {
                _headUp = head.InverseTransformDirection(transform.up);
                _headRight = head.InverseTransformDirection(transform.right);
                _headForward = head.InverseTransformDirection(transform.forward);
            }
            _block = new MaterialPropertyBlock();
            _nextBlink = Time.time + Random.Range(blinkInterval.x, blinkInterval.y);
            _ready = true;
        }

        private int Find(string key) { return _index.TryGetValue(key, out int i) ? i : -1; }

        private void BuildTarget()
        {
            System.Array.Clear(_target, 0, _target.Length);
            for (int p = 0; p < Presets.Length; p++)
            {
                if (Presets[p].Id != expression) continue;
                var values = Presets[p].Values;
                for (int i = 0; i < values.Length; i++)
                    if (_index.TryGetValue(values[i].key, out int k)) _target[k] = values[i].value * strength;
            }
        }

        private void LateUpdate()
        {
            Init();
            if (!_ready) return;
            BuildTarget();
            float k = 1f - Mathf.Exp(-Time.deltaTime * 3f / blendTime);
            for (int i = 0; i < _current.Length; i++) _current[i] = Mathf.Lerp(_current[i], _target[i], k);
            float blink = autoBlink ? Blink() : 0f;
            // nobody is looking: keep the timers running but skip the mesh work
            if (!face.isVisible && (faceFar == null || !faceFar.isVisible)) return;
            Apply(blink);
            UpdateGaze();
        }

        private float Blink()
        {
            if (Time.time >= _nextBlink)
            {
                _blinkStart = Time.time;
                // people sometimes blink twice in a row
                _nextBlink = Time.time + (Random.value < 0.15f ? 0.38f : Random.Range(blinkInterval.x, blinkInterval.y));
            }
            float t = Time.time - _blinkStart;
            if (t < BlinkClose) return t / BlinkClose;
            t -= BlinkClose + BlinkHold;
            if (t < 0f) return 1f;
            return t < BlinkOpen ? 1f - Mathf.SmoothStep(0f, 1f, t / BlinkOpen) : 0f;
        }

        private void Apply(float blink)
        {
            for (int i = 0; i < _current.Length; i++)
            {
                float v = _current[i];
                if (i == _blinkL || i == _blinkR) v = Mathf.Max(v, blink);
                else if (i == _lidUpL || i == _lidUpR) v *= 1f - blink;
                face.SetBlendShapeWeight(i, v * 100f);
                if (faceFar != null) faceFar.SetBlendShapeWeight(i, v * 100f);
            }
            if (_skinSlot < 0 || wrinkleBrowUp == null || wrinkleFrown == null) return;
            float up = (Value("AU01_InnerBrowUp_L") + Value("AU01_InnerBrowUp_R") + Value("AU02_OuterBrowUp_L") + Value("AU02_OuterBrowUp_R")) * 0.25f;
            float frown = (Value("AU04_BrowDown_L") + Value("AU04_BrowDown_R")) * 0.5f;
            bool useUp = up >= frown;
            _block.SetTexture(DetailNormalId, useUp ? wrinkleBrowUp : wrinkleFrown);
            _block.SetFloat(DetailScaleId, Mathf.Min(2f, (useUp ? up : frown) * 1.8f));
            face.SetPropertyBlock(_block, _skinSlot);
            if (faceFar != null && _skinSlotFar >= 0) faceFar.SetPropertyBlock(_block, _skinSlotFar);
        }

        private float Value(string key) { return _index.TryGetValue(key, out int i) ? _current[i] : 0f; }

        private void UpdateGaze()
        {
            if (head == null || eyeLeft == null || eyeRight == null) return;
            if (lookTarget != null)
            {
                Vector3 mid = (eyeLeft.position + eyeRight.position) * 0.5f;
                Vector3 local = head.InverseTransformDirection((lookTarget.position - mid).normalized);
                float f = Vector3.Dot(local, _headForward);
                _gazeTarget = new Vector2(Mathf.Atan2(Vector3.Dot(local, _headRight), f), Mathf.Atan2(Vector3.Dot(local, _headUp), f)) * Mathf.Rad2Deg;
                _gazeTarget.x = Mathf.Clamp(_gazeTarget.x, -28f, 28f);
                _gazeTarget.y = Mathf.Clamp(_gazeTarget.y, -16f, 14f);
            }
            else if (autoGaze && Time.time >= _nextGaze)
            {
                _gazeTarget = new Vector2(Random.Range(-1f, 1f), Random.Range(-0.35f, 0.35f)) * gazeWander;
                _nextGaze = Time.time + Random.Range(0.7f, 2.6f);
            }
            else if (!autoGaze) _gazeTarget = Vector2.zero;
            _gaze = Vector2.Lerp(_gaze, _gazeTarget, 1f - Mathf.Exp(-Time.deltaTime * 28f));
            RotateEye(eyeLeft, _restL);
            RotateEye(eyeRight, _restR);
        }

        private void RotateEye(Transform eye, Quaternion rest)
        {
            eye.localRotation = rest;
            Quaternion turn = Quaternion.AngleAxis(_gaze.x, head.TransformDirection(_headUp)) * Quaternion.AngleAxis(-_gaze.y, head.TransformDirection(_headRight));
            eye.rotation = turn * eye.rotation;
        }

        /// <summary>Shows an expression at once, without Play Mode (editor captures and tests).</summary>
        public void ApplyImmediate(GuardExpression next, float blink = 0f)
        {
            _ready = false;
            Init();
            if (!_ready) return;
            expression = next;
            BuildTarget();
            System.Array.Copy(_target, _current, _target.Length);
            Apply(blink);
        }
    }
}
