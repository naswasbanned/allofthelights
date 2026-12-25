using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace AllOfTheLights
{
    /// <summary>
    /// Per-floor runtime graphics tier controller (Low = Matte, Recommended = Real-Time PBR, Best = Baked GI).
    /// Attached to floor prefabs (starting with Act 5 batch F20-F27) so switching graphics tier in the Escape/Main Menu
    /// instantly transforms materials, reflections, bounce fill lights, ambient mood, and post-processing!
    /// </summary>
    public class FloorGraphicsTierProfile : MonoBehaviour
    {
        [Header("Ambient Mood Overrides")]
        public bool overrideAmbientOnHighTiers = true;
        public Color lowAmbientSky     = new Color(0.68f, 0.70f, 0.70f);
        public Color lowAmbientEquator = new Color(0.56f, 0.58f, 0.58f);
        public Color lowAmbientGround  = new Color(0.46f, 0.48f, 0.48f);

        public Color recAmbientSky     = new Color(0.32f, 0.35f, 0.34f);
        public Color recAmbientEquator = new Color(0.24f, 0.27f, 0.26f);
        public Color recAmbientGround  = new Color(0.16f, 0.22f, 0.21f);

        public Color bestAmbientSky     = new Color(0.16f, 0.18f, 0.18f);
        public Color bestAmbientEquator = new Color(0.12f, 0.14f, 0.14f);
        public Color bestAmbientGround  = new Color(0.08f, 0.11f, 0.11f);

        [Header("PBR Surface Scaling")]
        [Tooltip("Multiplier applied to non-emissive surface smoothness on Recommended (clamped <= 0.88).")]
        public float highTierSmoothnessBoost = 1.45f;
        [Tooltip("Minimum smoothness floor for reflective surfaces on Recommended (use 0.36-0.44 for weathered/industrial floors, 0.58+ for glossy rooms).")]
        public float minReflectiveSmoothness = 0.58f;
        [Tooltip("Maximum smoothness cap on Low (Matte) tier.")]
        public float lowTierMaxSmoothness = 0.16f;
        [Tooltip("If true, reduces flat ceiling fake emission on Recommended so real lights sculpt depth.")]
        public bool dampenFakePlasterEmissionOnHighTiers = true;

        private struct MatSlotState
        {
            public Material runtimeMat;
            public float origSmoothness;
            public float origBumpScale;
            public Color origEmission;
            public bool hadEmission;
            public bool isReflectiveCandidate;
            public bool isDampConcreteFloor;
            public bool isCleanCorporateFloor;
            public bool isPlasterCeil;
            public bool isWater;
            public float origWaterReflect;
            public float origWaterSpec;
        }

        private readonly List<MatSlotState> _materials = new List<MatSlotState>();
        private ReflectionProbe[] _probes;
        private float[] _origProbeIntensities;
        private AccentFillLight[] _accents;
        private Volume[] _floorVolumes;
        private PoolroomsPlanarReflection _planar;
        private bool _cached;
        private bool _isFloorDark;
        [System.NonSerialized] public bool allowEditorPreviewCloning;

        private void Awake()
        {
            CacheFloorObjects();
        }

        private void OnEnable()
        {
            GameSettingsManager.OnGraphicsTierChanged += ApplyTier;
            var gm = GameSettingsManager.Instance;
            ApplyTier(gm != null ? gm.QualityTier : GraphicsQualityTier.Recommended);
        }

        private void OnDisable()
        {
            GameSettingsManager.OnGraphicsTierChanged -= ApplyTier;
        }

        private void CacheFloorObjects()
        {
            if (_cached) return;
            _cached = true;

            _probes = GetComponentsInChildren<ReflectionProbe>(true);
            _origProbeIntensities = new float[_probes.Length];
            for (int i = 0; i < _probes.Length; i++)
                _origProbeIntensities[i] = _probes[i] != null ? _probes[i].intensity : 0.72f;
            _accents = GetComponentsInChildren<AccentFillLight>(true);
            _floorVolumes = GetComponentsInChildren<Volume>(true);
            _planar = GetComponentInChildren<PoolroomsPlanarReflection>(true);

            // Create non-destructive per-instance material clones ONLY in Play Mode (or explicit temp preview scene) so disk .mat assets stay clean!
            if (!Application.isPlaying && !allowEditorPreviewCloning) return;

            var cloneMap = new Dictionary<Material, Material>();
            foreach (var mr in GetComponentsInChildren<MeshRenderer>(true))
            {
                var shared = mr.sharedMaterials;
                bool swapped = false;
                for (int i = 0; i < shared.Length; i++)
                {
                    var orig = shared[i];
                    if (orig == null) continue;
                    string n = orig.name.ToLowerInvariant();
                    if (n.Contains("sky") || n.Contains("sign") || n.Contains("bulb") || n.Contains("neon") ||
                        n.Contains("led") || n.Contains("switch") || n.Contains("screen") || n.Contains("glass") ||
                        n.Contains("chalk") || n.Contains("mural") || n.Contains("balloon") ||
                        n.Contains("morph") || n.Contains("brickreveal"))
                        continue;

                    if (!cloneMap.TryGetValue(orig, out var cloned))
                    {
                        cloned = new Material(orig);
                        cloned.name = orig.name + "_TierInst";
                        cloneMap[orig] = cloned;

                        bool isWater = n.Contains("water") && cloned.HasProperty("_ReflectStrength");
                        bool isPlaster = n.Contains("plasterceil");
                        bool isDampConcreteFloor = n.Contains("floor_act2") || n.Contains("tilesdirty");
                        bool isCleanCorporateFloor = n == "mat_floor";
                        bool isMatteFabricOrWall = n.Contains("carpet") || n.Contains("rug") || n.Contains("fabric") ||
                                                   n.Contains("cloth") || n.Contains("leather") || n.Contains("sofa") ||
                                                   n.Contains("felt") || n.Contains("velvet") || n.Contains("plaster") ||
                                                   n.Contains("concrete") || n.Contains("brick") || n.Contains("dirt") ||
                                                   n.Contains("soil") || n.Contains("bark") || n.Contains("grass") ||
                                                   n.Contains("moss") || n.Contains("wall") || n.Contains("wood") ||
                                                   n.Contains("mahogany") || n.Contains("wallpaper") || n.Contains("ceiling") ||
                                                   n.Contains("paver") || n.Contains("plaza") || n.Contains("asphalt") ||
                                                   n.Contains("gravel") || n.Contains("stone") || n.Contains("slate") ||
                                                   n.Contains("rooftop") || n.Contains("sidewalk") || n.Contains("hazard") ||
                                                   n.Contains("grating") || n.Contains("walkway") || n.Contains("paper") ||
                                                   n.Contains("cardboard") || n.Contains("drywall") || n.Contains("rust") ||
                                                   n.Contains("plank") || n.Contains("trim") || n.Contains("brutalist") ||
                                                   n.Contains("abyss") || n.Contains("parapet");
                        bool isReflective = !isWater && !isPlaster && !isMatteFabricOrWall &&
                                            (isDampConcreteFloor || isCleanCorporateFloor ||
                                             n.Contains("tile") || n.Contains("marble") || n.Contains("terrazzo") ||
                                             n.Contains("gold") || n.Contains("brass") || n.Contains("chrome") ||
                                             n.Contains("steel") || n.Contains("metal") ||
                                             n.Contains("puddle") || n.Contains("wet") || n.Contains("terra") ||
                                             n.Contains("basin") || n.Contains("ceramic") || n.Contains("porcelain") ||
                                             n.Contains("lacquer"));

                        var st = new MatSlotState
                        {
                            runtimeMat = cloned,
                            origSmoothness = cloned.HasProperty("_Smoothness") ? cloned.GetFloat("_Smoothness") : 0.25f,
                            origBumpScale = cloned.HasProperty("_BumpScale") ? cloned.GetFloat("_BumpScale") : 1.0f,
                            hadEmission = cloned.IsKeywordEnabled("_EMISSION"),
                            origEmission = cloned.HasProperty("_EmissionColor") ? cloned.GetColor("_EmissionColor") : Color.black,
                            isReflectiveCandidate = isReflective,
                            isDampConcreteFloor = isDampConcreteFloor,
                            isCleanCorporateFloor = isCleanCorporateFloor,
                            isPlasterCeil = isPlaster,
                            isWater = isWater,
                            origWaterReflect = isWater ? cloned.GetFloat("_ReflectStrength") : 0f,
                            origWaterSpec = isWater ? cloned.GetFloat("_SpecularStrength") : 0f
                        };
                        _materials.Add(st);
                    }
                    shared[i] = cloned;
                    swapped = true;
                }
                if (swapped) mr.sharedMaterials = shared;
            }
        }

        public bool TryGetTierAmbient(GraphicsQualityTier tier, out Color sky, out Color eq, out Color gnd)
        {
            if (!overrideAmbientOnHighTiers)
            {
                sky = eq = gnd = Color.black;
                return false;
            }
            if (tier == GraphicsQualityTier.Low)
            {
                sky = lowAmbientSky; eq = lowAmbientEquator; gnd = lowAmbientGround;
            }
            else
            {
                sky = recAmbientSky; eq = recAmbientEquator; gnd = recAmbientGround;
            }
            return true;
        }

        public void SetFloorDark(bool isDark)
        {
            _isFloorDark = isDark;
            if (!_cached) CacheFloorObjects();
            var gm = GameSettingsManager.Instance;
            bool isLow = (gm != null ? gm.QualityTier : GraphicsQualityTier.Recommended) == GraphicsQualityTier.Low;
            if (_probes != null)
            {
                for (int i = 0; i < _probes.Length; i++)
                {
                    var rp = _probes[i];
                    if (rp == null) continue;
                    float baseInt = (_origProbeIntensities != null && i < _origProbeIntensities.Length) ? _origProbeIntensities[i] : 0.72f;
                    rp.intensity = isDark ? baseInt * 0.12f : baseInt;
                }
            }
            if (Application.isPlaying && !isLow)
                RenderSettings.reflectionIntensity = isDark ? 0.10f : 0.72f;
        }

        public void ApplyTier(GraphicsQualityTier tier)
        {
            CacheFloorObjects();

            bool isLow = tier == GraphicsQualityTier.Low;

            // 1. Reflection Probes & Planar Water Reflections
            if (_probes != null)
            {
                for (int i = 0; i < _probes.Length; i++)
                {
                    var rp = _probes[i];
                    if (rp == null) continue;
                    float baseInt = (_origProbeIntensities != null && i < _origProbeIntensities.Length) ? _origProbeIntensities[i] : 0.72f;
                    rp.intensity = _isFloorDark ? baseInt * 0.12f : baseInt;
                    rp.enabled = !isLow;
                    if (!isLow && rp.enabled && rp.gameObject.activeInHierarchy && rp.mode == ReflectionProbeMode.Realtime && Application.isPlaying)
                        rp.RenderProbe();
                }
            }
            if (_planar != null)
                _planar.enabled = !isLow;

            // 2. Accent / Bounce Fill Lights
            if (_accents != null)
            {
                foreach (var a in _accents)
                    if (a != null) a.ApplyTier(tier);
            }

            // 3. Per-Floor Post-Processing Volumes
            if (_floorVolumes != null)
            {
                foreach (var v in _floorVolumes)
                    if (v != null) v.enabled = !isLow;
            }

            // 4. Material PBR Scaling (Low = Matte, Recommended/Best = Wet/Glossy PBR!)
            for (int i = 0; i < _materials.Count; i++)
            {
                var st = _materials[i];
                var m = st.runtimeMat;
                if (m == null) continue;

                if (st.isWater)
                {
                    m.SetFloat("_ReflectStrength", isLow ? 0.12f : Mathf.Max(st.origWaterReflect, 0.62f));
                    m.SetFloat("_SpecularStrength", isLow ? 0.20f : Mathf.Max(st.origWaterSpec, 0.90f));
                    continue;
                }

                if (st.isPlasterCeil && dampenFakePlasterEmissionOnHighTiers)
                {
                    if (isLow)
                    {
                        if (st.hadEmission) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", st.origEmission); }
                    }
                    else
                    {
                        m.EnableKeyword("_EMISSION");
                        m.SetColor("_EmissionColor", st.origEmission * 0.22f);
                    }
                }

                if (m.HasProperty("_Smoothness"))
                {
                    if (isLow)
                    {
                        m.SetFloat("_Smoothness", Mathf.Min(st.origSmoothness, lowTierMaxSmoothness));
                        if (m.HasProperty("_EnvironmentReflections")) m.SetFloat("_EnvironmentReflections", 0f);
                        m.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
                    }
                    else if (st.isReflectiveCandidate)
                    {
                        float targetSmooth = st.isDampConcreteFloor
                            ? Mathf.Clamp(Mathf.Max(st.origSmoothness * highTierSmoothnessBoost, 0.34f), 0.30f, 0.42f)
                            : st.isCleanCorporateFloor
                                ? Mathf.Clamp(Mathf.Max(st.origSmoothness * highTierSmoothnessBoost, 0.42f), 0.38f, 0.48f)
                                : Mathf.Clamp(Mathf.Max(st.origSmoothness * highTierSmoothnessBoost, minReflectiveSmoothness), 0.34f, 0.88f);
                        m.SetFloat("_Smoothness", targetSmooth);
                        if (m.HasProperty("_BumpScale")) m.SetFloat("_BumpScale", Mathf.Min(st.origBumpScale * 1.15f, 1.45f));
                        if (m.HasProperty("_EnvironmentReflections")) m.SetFloat("_EnvironmentReflections", 1f);
                        m.DisableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
                    }
                    else
                    {
                        m.SetFloat("_Smoothness", st.origSmoothness);
                        if (m.HasProperty("_EnvironmentReflections")) m.SetFloat("_EnvironmentReflections", 1f);
                        m.DisableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
                    }
                }
            }

            // 5. Ambient lighting depth scaling (Low = matte, Recommended = real-time PBR!)
            // Guard against overriding dark-phase ambient if all switches are already off.
            if (overrideAmbientOnHighTiers && !_isFloorDark && (Application.isPlaying || allowEditorPreviewCloning))
            {
                RenderSettings.reflectionIntensity = isLow ? 0f : 0.72f;
                RenderSettings.ambientMode = AmbientMode.Trilight;
                if (isLow)
                {
                    RenderSettings.ambientSkyColor = lowAmbientSky;
                    RenderSettings.ambientEquatorColor = lowAmbientEquator;
                    RenderSettings.ambientGroundColor = lowAmbientGround;
                }
                else
                {
                    RenderSettings.ambientSkyColor = recAmbientSky;
                    RenderSettings.ambientEquatorColor = recAmbientEquator;
                    RenderSettings.ambientGroundColor = recAmbientGround;
                }
                if (Application.isPlaying)
                    DynamicGI.UpdateEnvironment();
            }
        }
    }
}
