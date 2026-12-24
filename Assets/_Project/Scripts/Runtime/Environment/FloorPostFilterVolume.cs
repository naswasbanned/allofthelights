using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace AllOfTheLights
{
    /// <summary>
    /// Runtime-only per-floor post-processing filter overlay (priority = 5, above GlobalPostProcessVolume=0,
    /// below Cutscenes=50/80). Never mutates serialized VolumeProfile assets on disk.
    /// </summary>
    public class FloorPostFilterVolume : MonoBehaviour
    {
        private Volume _volume;
        private VolumeProfile _profile;
        private Tonemapping _tonemap;
        private WhiteBalance _whiteBal;
        private ColorAdjustments _colorAdj;
        private FilmGrain _grain;
        private Bloom _bloom;
        private Vignette _vignette;
        private LiftGammaGain _lgg;
        private ShadowsMidtonesHighlights _smh;
        private ColorCurves _curves;

        public FloorPostFilterPreset ActivePreset { get; private set; } = FloorPostFilterPreset.None;

        private void EnsureVolume()
        {
            if (_volume != null) return;
            var go = new GameObject("FloorPostFilter_RuntimeVolume");
            go.transform.SetParent(transform, false);
            _volume = go.AddComponent<Volume>();
            _volume.isGlobal = true;
            _volume.priority = 5f;
            _volume.weight = 0f;

            _profile = ScriptableObject.CreateInstance<VolumeProfile>();
            _profile.name = "Runtime_FloorPostFilterProfile";
            _volume.sharedProfile = _profile;

            _tonemap = _profile.Add<Tonemapping>(true);
            _whiteBal = _profile.Add<WhiteBalance>(true);
            _colorAdj = _profile.Add<ColorAdjustments>(true);
            _grain = _profile.Add<FilmGrain>(true);
            _bloom = _profile.Add<Bloom>(true);
            _vignette = _profile.Add<Vignette>(true);
            _lgg = _profile.Add<LiftGammaGain>(true);
            _smh = _profile.Add<ShadowsMidtonesHighlights>(true);
            _curves = _profile.Add<ColorCurves>(true);
        }

        private void ResetNeutralOverrides()
        {
            _tonemap.mode.Override(TonemappingMode.ACES);
            _whiteBal.temperature.Override(0f);
            _whiteBal.tint.Override(0f);
            _colorAdj.postExposure.Override(0f);
            _colorAdj.contrast.Override(10f);
            _colorAdj.saturation.Override(-5f);
            _colorAdj.colorFilter.Override(Color.white);
            _grain.type.Override(FilmGrainLookup.Thin1);
            _grain.intensity.Override(0.14f);
            _grain.response.Override(0.8f);
            _bloom.threshold.Override(1.05f);
            _bloom.intensity.Override(0.38f);
            _bloom.scatter.Override(0.62f);
            _bloom.tint.Override(Color.white);
            _vignette.color.Override(new Color(0.05f, 0.05f, 0.05f));
            _vignette.intensity.Override(0.24f);
            _vignette.smoothness.Override(0.45f);
            _lgg.lift.Override(new Vector4(1f, 1f, 1f, 0f));
            _lgg.gamma.Override(new Vector4(1f, 1f, 1f, 0f));
            _lgg.gain.Override(new Vector4(1f, 1f, 1f, 0f));
            _smh.shadows.Override(new Vector4(1f, 1f, 1f, 0f));
            _smh.midtones.Override(new Vector4(1f, 1f, 1f, 0f));
            _smh.highlights.Override(new Vector4(1f, 1f, 1f, 0f));
            _curves.hueVsSat.overrideState = false;
            _curves.hueVsHue.overrideState = false;
        }

        public void ApplyPreset(FloorPostFilterPreset preset)
        {
            EnsureVolume();
            ActivePreset = preset;

            if (preset == FloorPostFilterPreset.None)
            {
                _volume.weight = 0f;
                return;
            }

            _volume.weight = 1f;
            ResetNeutralOverrides();

            switch (preset)
            {
                case FloorPostFilterPreset.BackroomsGrainy:
                    _colorAdj.postExposure.Override(0.10f);
                    _colorAdj.contrast.Override(12f);
                    _colorAdj.saturation.Override(-6f);
                    _colorAdj.colorFilter.Override(new Color(1.00f, 0.99f, 0.90f));
                    _grain.type.Override(FilmGrainLookup.Medium2);
                    _grain.intensity.Override(0.44f);
                    _grain.response.Override(0.65f);
                    _bloom.threshold.Override(0.95f);
                    _bloom.intensity.Override(0.48f);
                    _bloom.scatter.Override(0.66f);
                    _vignette.color.Override(new Color(0.08f, 0.08f, 0.03f));
                    _vignette.intensity.Override(0.28f);
                    _vignette.smoothness.Override(0.50f);
                    _lgg.lift.Override(new Vector4(1.00f, 1.00f, 0.96f, 0.00f));
                    _lgg.gamma.Override(new Vector4(1.00f, 1.00f, 0.98f, 0.00f));
                    _lgg.gain.Override(new Vector4(1.02f, 1.01f, 0.96f, 0.01f));
                    break;

                case FloorPostFilterPreset.SuburbanNostalgic:
                    _colorAdj.postExposure.Override(0.48f);
                    _colorAdj.contrast.Override(5f);
                    _colorAdj.saturation.Override(20f);
                    _colorAdj.colorFilter.Override(new Color(1.00f, 0.96f, 0.87f));
                    _grain.type.Override(FilmGrainLookup.Thin1);
                    _grain.intensity.Override(0.18f);
                    _grain.response.Override(0.75f);
                    _bloom.threshold.Override(0.82f);
                    _bloom.intensity.Override(0.60f);
                    _bloom.scatter.Override(0.72f);
                    _vignette.color.Override(new Color(0.10f, 0.10f, 0.06f));
                    _vignette.intensity.Override(0.18f);
                    _vignette.smoothness.Override(0.58f);
                    _lgg.lift.Override(new Vector4(1.02f, 1.02f, 0.96f, 0.04f));
                    _lgg.gamma.Override(new Vector4(1.02f, 1.01f, 0.95f, 0.02f));
                    _lgg.gain.Override(new Vector4(1.04f, 1.02f, 0.94f, 0.03f));
                    break;

                case FloorPostFilterPreset.PoolroomsShinyBlue:
                    // Floor 23 Window-Driven Lighting: crisp sunlit window patches without white clipping (<=3%),
                    // rich warm-ivory shaded areas, and clear bright-vs-dim chapter contrast!
                    _tonemap.mode.Override(TonemappingMode.Neutral);
                    _whiteBal.temperature.Override(6f);
                    _whiteBal.tint.Override(0f);

                    _colorAdj.postExposure.Override(0.12f);
                    _colorAdj.contrast.Override(16f);
                    _colorAdj.saturation.Override(4f);
                    _colorAdj.colorFilter.Override(Color.white);

                    // Clean warm-ivory shadows, neutral midtones, controlled cream highlights (zero blown white)
                    _smh.shadows.Override(new Vector4(1.00f, 0.99f, 0.97f, 0.00f));
                    _smh.midtones.Override(new Vector4(1.00f, 1.00f, 0.99f, 0.00f));
                    _smh.highlights.Override(new Vector4(1.01f, 1.00f, 0.97f, -0.02f));

                    // Color Curves: suppress blue/cyan cast, preserve pure emerald-teal water (~0.45..0.50 = 162..180 deg)
                    var hueSat = new TextureCurve(new[]
                    {
                        new Keyframe(0.00f, 0.50f),
                        new Keyframe(0.38f, 0.50f),
                        new Keyframe(0.47f, 0.78f),
                        new Keyframe(0.56f, 0.24f),
                        new Keyframe(0.66f, 0.14f),
                        new Keyframe(0.76f, 0.46f),
                        new Keyframe(1.00f, 0.50f)
                    }, 0.5f, true, new Vector2(0f, 1f));
                    _curves.hueVsSat.Override(hueSat);

                    var hueShift = new TextureCurve(new[]
                    {
                        new Keyframe(0.00f, 0.50f),
                        new Keyframe(0.44f, 0.50f),
                        new Keyframe(0.56f, 0.44f),
                        new Keyframe(0.64f, 0.45f),
                        new Keyframe(0.74f, 0.50f),
                        new Keyframe(1.00f, 0.50f)
                    }, 0.5f, true, new Vector2(0f, 1f));
                    _curves.hueVsHue.Override(hueShift);

                    _bloom.threshold.Override(1.05f);
                    _bloom.intensity.Override(0.28f);
                    _bloom.scatter.Override(0.58f);
                    _bloom.tint.Override(ArtPalette.PoolCausticsWarm);
                    _bloom.clamp.Override(4.5f);

                    _vignette.color.Override(new Color(0.08f, 0.08f, 0.07f));
                    _vignette.intensity.Override(0.14f);
                    _vignette.smoothness.Override(0.62f);

                    _grain.type.Override(FilmGrainLookup.Thin1);
                    _grain.intensity.Override(0.02f);
                    _grain.response.Override(0.85f);
                    break;
            }
        }

        private void OnDestroy()
        {
            if (_profile != null) Destroy(_profile);
        }
    }
}
