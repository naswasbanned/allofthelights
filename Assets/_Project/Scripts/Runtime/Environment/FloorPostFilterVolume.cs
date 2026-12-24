using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace AllOfTheLights
{
    /// <summary>
    /// Runtime-only per-floor post-processing filter overlay with NATIVE dual-Volume smooth crossfading.
    /// Uses two global URP Volumes (_fromVolume priority 5.0, _toVolume priority 5.1) so URP smoothly
    /// interpolates EVERY override (Tonemapping, WhiteBalance, ColorAdjustments, FilmGrain, Bloom,
    /// Vignette, LiftGammaGain, ShadowsMidtonesHighlights, ColorCurves) during elevator transitions.
    /// Never mutates serialized VolumeProfile assets on disk.
    /// </summary>
    public class FloorPostFilterVolume : MonoBehaviour
    {
        private class VolumeSlot
        {
            public Volume volume;
            public VolumeProfile profile;
            public Tonemapping tonemap;
            public WhiteBalance whiteBal;
            public ColorAdjustments colorAdj;
            public FilmGrain grain;
            public Bloom bloom;
            public Vignette vignette;
            public LiftGammaGain lgg;
            public ShadowsMidtonesHighlights smh;
            public ColorCurves curves;
            public FloorPostFilterPreset preset = FloorPostFilterPreset.None;
        }

        private VolumeSlot _slotFrom;
        private VolumeSlot _slotTo;
        private Coroutine _transitionRoutine;

        public FloorPostFilterPreset ActivePreset { get; private set; } = FloorPostFilterPreset.None;
        public bool IsTransitioning => _transitionRoutine != null;

        private VolumeSlot CreateSlot(string objName, float priority)
        {
            var go = new GameObject(objName);
            go.transform.SetParent(transform, false);
            var vol = go.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = priority;
            vol.weight = 0f;

            var prof = ScriptableObject.CreateInstance<VolumeProfile>();
            prof.name = $"Runtime_{objName}_Profile";
            vol.sharedProfile = prof;

            return new VolumeSlot
            {
                volume = vol,
                profile = prof,
                tonemap = prof.Add<Tonemapping>(true),
                whiteBal = prof.Add<WhiteBalance>(true),
                colorAdj = prof.Add<ColorAdjustments>(true),
                grain = prof.Add<FilmGrain>(true),
                bloom = prof.Add<Bloom>(true),
                vignette = prof.Add<Vignette>(true),
                lgg = prof.Add<LiftGammaGain>(true),
                smh = prof.Add<ShadowsMidtonesHighlights>(true),
                curves = prof.Add<ColorCurves>(true),
                preset = FloorPostFilterPreset.None
            };
        }

        private void EnsureVolumes()
        {
            if (_slotFrom == null) _slotFrom = CreateSlot("FloorPostFilter_FromVolume", 5.00f);
            if (_slotTo == null) _slotTo = CreateSlot("FloorPostFilter_ToVolume", 5.10f);
        }

        public void ApplyPreset(FloorPostFilterPreset preset)
        {
            EnsureVolumes();
            if (_transitionRoutine != null)
            {
                StopCoroutine(_transitionRoutine);
                _transitionRoutine = null;
            }
            ActivePreset = preset;

            // Put target directly into _slotFrom (weight 1 unless None), hide _slotTo
            PopulateSlot(_slotFrom, preset);
            _slotFrom.volume.weight = (preset == FloorPostFilterPreset.None) ? 0f : 1f;
            _slotTo.volume.weight = 0f;
            _slotTo.preset = FloorPostFilterPreset.None;
        }

        /// <summary>
        /// Smoothly crossfades from the currently active filter preset into <paramref name="targetPreset"/>
        /// over <paramref name="duration"/> seconds (used inside the Elevator during floor transitions).
        /// </summary>
        public void TransitionToPreset(FloorPostFilterPreset targetPreset, float duration)
        {
            EnsureVolumes();
            if (duration <= 0.05f || (ActivePreset == targetPreset && _transitionRoutine == null))
            {
                ApplyPreset(targetPreset);
                return;
            }

            // If a previous blend is partway done, promote the current destination to _slotFrom cleanly
            if (_transitionRoutine != null)
            {
                StopCoroutine(_transitionRoutine);
                _transitionRoutine = null;
                if (_slotTo.volume.weight >= 0.5f)
                {
                    PopulateSlot(_slotFrom, _slotTo.preset);
                    _slotFrom.volume.weight = (_slotTo.preset == FloorPostFilterPreset.None) ? 0f : 1f;
                }
            }

            ActivePreset = targetPreset;
            PopulateSlot(_slotTo, targetPreset);

            // Handle transitioning TO None cleanly by fading _slotFrom down to 0
            if (targetPreset == FloorPostFilterPreset.None)
            {
                _slotTo.volume.weight = 0f;
                _transitionRoutine = StartCoroutine(FadeFromToNoneRoutine(duration));
                return;
            }

            // Ensure _slotFrom holds previous state cleanly (weight 1 if active, 0 if coming from None)
            _slotFrom.volume.weight = (_slotFrom.preset == FloorPostFilterPreset.None) ? 0f : 1f;
            _slotTo.volume.weight = 0f;
            _transitionRoutine = StartCoroutine(CrossfadeRoutine(duration));
        }

        private IEnumerator CrossfadeRoutine(float duration)
        {
            float t = 0f;
            while (t < duration)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / duration);
                float eased = u * u * (3f - 2f * u);
                _slotTo.volume.weight = eased;
                yield return null;
            }
            // Finalize cleanly into _slotFrom so next transition starts seamlessly
            PopulateSlot(_slotFrom, _slotTo.preset);
            _slotFrom.volume.weight = (_slotFrom.preset == FloorPostFilterPreset.None) ? 0f : 1f;
            _slotTo.volume.weight = 0f;
            _slotTo.preset = FloorPostFilterPreset.None;
            _transitionRoutine = null;
        }

        private IEnumerator FadeFromToNoneRoutine(float duration)
        {
            float startW = _slotFrom.volume.weight;
            float t = 0f;
            while (t < duration)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / duration);
                float eased = u * u * (3f - 2f * u);
                _slotFrom.volume.weight = Mathf.Lerp(startW, 0f, eased);
                yield return null;
            }
            _slotFrom.preset = FloorPostFilterPreset.None;
            _slotFrom.volume.weight = 0f;
            _slotTo.volume.weight = 0f;
            _transitionRoutine = null;
        }

        private void ResetNeutralOverrides(VolumeSlot s)
        {
            s.tonemap.mode.Override(TonemappingMode.ACES);
            s.whiteBal.temperature.Override(0f);
            s.whiteBal.tint.Override(0f);
            s.colorAdj.postExposure.Override(0f);
            s.colorAdj.contrast.Override(10f);
            s.colorAdj.saturation.Override(-5f);
            s.colorAdj.colorFilter.Override(Color.white);
            s.grain.type.Override(FilmGrainLookup.Thin1);
            s.grain.intensity.Override(0.14f);
            s.grain.response.Override(0.8f);
            s.bloom.threshold.Override(1.05f);
            s.bloom.intensity.Override(0.38f);
            s.bloom.scatter.Override(0.62f);
            s.bloom.tint.Override(Color.white);
            s.bloom.clamp.Override(65472f);
            s.vignette.color.Override(new Color(0.05f, 0.05f, 0.05f));
            s.vignette.intensity.Override(0.24f);
            s.vignette.smoothness.Override(0.45f);
            s.lgg.lift.Override(new Vector4(1f, 1f, 1f, 0f));
            s.lgg.gamma.Override(new Vector4(1f, 1f, 1f, 0f));
            s.lgg.gain.Override(new Vector4(1f, 1f, 1f, 0f));
            s.smh.shadows.Override(new Vector4(1f, 1f, 1f, 0f));
            s.smh.midtones.Override(new Vector4(1f, 1f, 1f, 0f));
            s.smh.highlights.Override(new Vector4(1f, 1f, 1f, 0f));
            s.curves.hueVsSat.overrideState = false;
            s.curves.hueVsHue.overrideState = false;
        }

        private void PopulateSlot(VolumeSlot s, FloorPostFilterPreset preset)
        {
            s.preset = preset;
            ResetNeutralOverrides(s);

            if (preset == FloorPostFilterPreset.None)
                return;

            switch (preset)
            {
                case FloorPostFilterPreset.BackroomsGrainy:
                    s.colorAdj.postExposure.Override(0.10f);
                    s.colorAdj.contrast.Override(12f);
                    s.colorAdj.saturation.Override(-6f);
                    s.colorAdj.colorFilter.Override(new Color(1.00f, 0.99f, 0.90f));
                    s.grain.type.Override(FilmGrainLookup.Medium2);
                    s.grain.intensity.Override(0.44f);
                    s.grain.response.Override(0.65f);
                    s.bloom.threshold.Override(0.95f);
                    s.bloom.intensity.Override(0.48f);
                    s.bloom.scatter.Override(0.66f);
                    s.vignette.color.Override(new Color(0.08f, 0.08f, 0.03f));
                    s.vignette.intensity.Override(0.28f);
                    s.vignette.smoothness.Override(0.50f);
                    s.lgg.lift.Override(new Vector4(1.00f, 1.00f, 0.96f, 0.00f));
                    s.lgg.gamma.Override(new Vector4(1.00f, 1.00f, 0.98f, 0.00f));
                    s.lgg.gain.Override(new Vector4(1.02f, 1.01f, 0.96f, 0.01f));
                    break;

                case FloorPostFilterPreset.SuburbanNostalgic:
                    s.colorAdj.postExposure.Override(0.48f);
                    s.colorAdj.contrast.Override(5f);
                    s.colorAdj.saturation.Override(20f);
                    s.colorAdj.colorFilter.Override(new Color(1.00f, 0.96f, 0.87f));
                    s.grain.type.Override(FilmGrainLookup.Thin1);
                    s.grain.intensity.Override(0.18f);
                    s.grain.response.Override(0.75f);
                    s.bloom.threshold.Override(0.82f);
                    s.bloom.intensity.Override(0.60f);
                    s.bloom.scatter.Override(0.72f);
                    s.vignette.color.Override(new Color(0.10f, 0.10f, 0.06f));
                    s.vignette.intensity.Override(0.18f);
                    s.vignette.smoothness.Override(0.58f);
                    s.lgg.lift.Override(new Vector4(1.02f, 1.02f, 0.96f, 0.04f));
                    s.lgg.gamma.Override(new Vector4(1.02f, 1.01f, 0.95f, 0.02f));
                    s.lgg.gain.Override(new Vector4(1.04f, 1.02f, 0.94f, 0.03f));
                    break;

                case FloorPostFilterPreset.PoolroomsShinyBlue:
                    s.tonemap.mode.Override(TonemappingMode.Neutral);
                    s.whiteBal.temperature.Override(6f);
                    s.whiteBal.tint.Override(0f);

                    s.colorAdj.postExposure.Override(0.12f);
                    s.colorAdj.contrast.Override(16f);
                    s.colorAdj.saturation.Override(4f);
                    s.colorAdj.colorFilter.Override(Color.white);

                    s.smh.shadows.Override(new Vector4(1.00f, 0.99f, 0.97f, 0.00f));
                    s.smh.midtones.Override(new Vector4(1.00f, 1.00f, 0.99f, 0.00f));
                    s.smh.highlights.Override(new Vector4(1.01f, 1.00f, 0.97f, -0.02f));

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
                    s.curves.hueVsSat.Override(hueSat);

                    var hueShift = new TextureCurve(new[]
                    {
                        new Keyframe(0.00f, 0.50f),
                        new Keyframe(0.44f, 0.50f),
                        new Keyframe(0.56f, 0.44f),
                        new Keyframe(0.64f, 0.45f),
                        new Keyframe(0.74f, 0.50f),
                        new Keyframe(1.00f, 0.50f)
                    }, 0.5f, true, new Vector2(0f, 1f));
                    s.curves.hueVsHue.Override(hueShift);

                    s.bloom.threshold.Override(1.05f);
                    s.bloom.intensity.Override(0.28f);
                    s.bloom.scatter.Override(0.58f);
                    s.bloom.tint.Override(ArtPalette.PoolCausticsWarm);
                    s.bloom.clamp.Override(4.5f);

                    s.vignette.color.Override(new Color(0.08f, 0.08f, 0.07f));
                    s.vignette.intensity.Override(0.14f);
                    s.vignette.smoothness.Override(0.62f);

                    s.grain.type.Override(FilmGrainLookup.Thin1);
                    s.grain.intensity.Override(0.02f);
                    s.grain.response.Override(0.85f);
                    break;

                case FloorPostFilterPreset.BrutalistSwitchCanyon:
                    s.tonemap.mode.Override(TonemappingMode.ACES);
                    s.whiteBal.temperature.Override(-6f);
                    s.whiteBal.tint.Override(4f);
                    s.colorAdj.postExposure.Override(0.06f);
                    s.colorAdj.contrast.Override(20f);
                    s.colorAdj.saturation.Override(-14f);
                    s.colorAdj.colorFilter.Override(new Color(0.98f, 0.99f, 1.00f));
                    s.bloom.threshold.Override(0.95f);
                    s.bloom.intensity.Override(0.42f);
                    s.bloom.scatter.Override(0.64f);
                    s.bloom.tint.Override(new Color(1.00f, 0.88f, 0.65f));
                    s.vignette.color.Override(new Color(0.04f, 0.05f, 0.06f));
                    s.vignette.intensity.Override(0.32f);
                    s.vignette.smoothness.Override(0.50f);
                    s.grain.type.Override(FilmGrainLookup.Medium1);
                    s.grain.intensity.Override(0.24f);
                    s.grain.response.Override(0.75f);
                    break;

                case FloorPostFilterPreset.CavePlayground:
                    s.tonemap.mode.Override(TonemappingMode.ACES);
                    s.whiteBal.temperature.Override(-3f);
                    s.whiteBal.tint.Override(-2f);
                    s.colorAdj.postExposure.Override(0.24f);
                    s.colorAdj.contrast.Override(14f);
                    s.colorAdj.saturation.Override(6f);
                    s.colorAdj.colorFilter.Override(new Color(0.97f, 0.98f, 1.00f));
                    s.smh.shadows.Override(new Vector4(0.96f, 0.98f, 1.02f, 0.02f));
                    s.smh.midtones.Override(new Vector4(1.00f, 0.99f, 0.97f, 0.00f));
                    s.smh.highlights.Override(new Vector4(1.02f, 0.98f, 0.92f, -0.02f));
                    s.bloom.threshold.Override(0.95f);
                    s.bloom.intensity.Override(0.38f);
                    s.bloom.scatter.Override(0.64f);
                    s.bloom.tint.Override(new Color(1.00f, 0.93f, 0.75f));
                    s.vignette.color.Override(new Color(0.03f, 0.04f, 0.06f));
                    s.vignette.intensity.Override(0.32f);
                    s.vignette.smoothness.Override(0.56f);
                    s.grain.type.Override(FilmGrainLookup.Thin2);
                    s.grain.intensity.Override(0.20f);
                    s.grain.response.Override(0.76f);
                    break;

                case FloorPostFilterPreset.DeadMallPastel:
                    s.tonemap.mode.Override(TonemappingMode.Neutral);
                    s.whiteBal.temperature.Override(5f);
                    s.whiteBal.tint.Override(4f);
                    s.colorAdj.postExposure.Override(0.06f);
                    s.colorAdj.contrast.Override(12f);
                    s.colorAdj.saturation.Override(8f);
                    s.colorAdj.colorFilter.Override(new Color(1.00f, 0.98f, 0.99f));
                    s.smh.shadows.Override(new Vector4(0.98f, 0.98f, 1.00f, 0.00f));
                    s.smh.midtones.Override(new Vector4(1.00f, 0.99f, 0.99f, 0.00f));
                    s.smh.highlights.Override(new Vector4(1.01f, 0.99f, 0.97f, -0.03f));
                    s.bloom.threshold.Override(1.00f);
                    s.bloom.intensity.Override(0.32f);
                    s.bloom.scatter.Override(0.64f);
                    s.bloom.tint.Override(new Color(1.00f, 0.94f, 0.97f));
                    s.vignette.color.Override(new Color(0.09f, 0.08f, 0.10f));
                    s.vignette.intensity.Override(0.18f);
                    s.vignette.smoothness.Override(0.62f);
                    s.grain.type.Override(FilmGrainLookup.Thin1);
                    s.grain.intensity.Override(0.12f);
                    s.grain.response.Override(0.82f);
                    break;

                case FloorPostFilterPreset.CrimsonWaitingRoom:
                    s.tonemap.mode.Override(TonemappingMode.ACES);
                    s.whiteBal.temperature.Override(6f);
                    s.whiteBal.tint.Override(6f);
                    s.colorAdj.postExposure.Override(0.22f);
                    s.colorAdj.contrast.Override(16f);
                    s.colorAdj.saturation.Override(4f);
                    s.colorAdj.colorFilter.Override(new Color(1.00f, 0.93f, 0.93f));
                    s.smh.shadows.Override(new Vector4(1.00f, 0.94f, 0.94f, 0.01f));
                    s.smh.midtones.Override(new Vector4(1.02f, 0.97f, 0.96f, 0.00f));
                    s.smh.highlights.Override(new Vector4(1.01f, 0.97f, 0.92f, -0.04f));
                    s.bloom.threshold.Override(0.95f);
                    s.bloom.intensity.Override(0.36f);
                    s.bloom.scatter.Override(0.66f);
                    s.bloom.tint.Override(new Color(1.00f, 0.44f, 0.40f));
                    s.vignette.color.Override(new Color(0.10f, 0.01f, 0.02f));
                    s.vignette.intensity.Override(0.32f);
                    s.vignette.smoothness.Override(0.56f);
                    s.grain.type.Override(FilmGrainLookup.Thin2);
                    s.grain.intensity.Override(0.16f);
                    s.grain.response.Override(0.76f);
                    break;

                case FloorPostFilterPreset.InfiniteWhiteAtrium:
                    s.tonemap.mode.Override(TonemappingMode.Neutral);
                    s.whiteBal.temperature.Override(-2f);
                    s.whiteBal.tint.Override(0f);
                    s.colorAdj.postExposure.Override(0.28f);
                    s.colorAdj.contrast.Override(6f);
                    s.colorAdj.saturation.Override(-22f);
                    s.colorAdj.colorFilter.Override(Color.white);
                    s.bloom.threshold.Override(0.88f);
                    s.bloom.intensity.Override(0.45f);
                    s.bloom.scatter.Override(0.72f);
                    s.bloom.tint.Override(new Color(0.98f, 0.99f, 1.00f));
                    s.vignette.color.Override(new Color(0.88f, 0.90f, 0.92f));
                    s.vignette.intensity.Override(0.10f);
                    s.vignette.smoothness.Override(0.68f);
                    s.grain.type.Override(FilmGrainLookup.Thin1);
                    s.grain.intensity.Override(0.03f);
                    s.grain.response.Override(0.90f);
                    break;
            }
        }

        private void OnDestroy()
        {
            if (_slotFrom != null && _slotFrom.profile != null) Destroy(_slotFrom.profile);
            if (_slotTo != null && _slotTo.profile != null) Destroy(_slotTo.profile);
        }
    }
}
