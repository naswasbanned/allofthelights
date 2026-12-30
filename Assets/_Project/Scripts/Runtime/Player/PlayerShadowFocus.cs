using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace AllOfTheLights
{
    /// <summary>
    /// The ceiling lamps are very wide (150-160 degrees), so one 512 px shadow map has to cover a whole room and the player's shadow becomes a smear.
    /// Only the few lamps closest to the player get a 1024 px map and a tighter filter, every other lamp keeps its own settings:
    /// a readable shadow for the price of three more medium maps, far inside the 4096 atlas. Added by PlayerBodyController, nothing to set up.
    /// </summary>
    public class PlayerShadowFocus : MonoBehaviour
    {
        private const int Lamps = 3;
        private const float KeepBonus = 0.8f;      // metres: a chosen lamp is not dropped for one that is only just closer

        private struct Changed { public int tier; public SoftShadowQuality quality; }

        private static readonly FieldInfo Tier = typeof(UniversalAdditionalLightData).GetField("m_AdditionalLightsShadowResolutionTier", BindingFlags.NonPublic | BindingFlags.Instance);

        private readonly Dictionary<UniversalAdditionalLightData, Changed> _changed = new Dictionary<UniversalAdditionalLightData, Changed>();
        private readonly List<KeyValuePair<float, UniversalAdditionalLightData>> _near = new List<KeyValuePair<float, UniversalAdditionalLightData>>();
        private readonly List<UniversalAdditionalLightData> _drop = new List<UniversalAdditionalLightData>();
        private Light[] _lights = System.Array.Empty<Light>();
        private float _nextList, _nextPick;

        private void OnDisable()
        {
            foreach (var c in _changed) Restore(c.Key, c.Value);
            _changed.Clear();
        }

        private void Update()
        {
            if (Tier == null || Time.unscaledTime < _nextPick) return;
            _nextPick = Time.unscaledTime + 0.2f;
            if (Time.unscaledTime >= _nextList)
            {
                _nextList = Time.unscaledTime + 1.5f;
                _lights = FindObjectsByType<Light>(FindObjectsSortMode.None);
            }
            Vector3 here = transform.position + Vector3.up;
            _near.Clear();
            foreach (Light l in _lights)
            {
                if (l == null || !l.isActiveAndEnabled || l.type != LightType.Spot || l.shadows != LightShadows.Soft || l.spotAngle < 90f) continue;
                float d = Vector3.Distance(l.transform.position, here);
                if (d > l.range || !l.TryGetComponent(out UniversalAdditionalLightData data)) continue;
                if (_changed.ContainsKey(data)) d -= KeepBonus;
                _near.Add(new KeyValuePair<float, UniversalAdditionalLightData>(d, data));
            }
            _near.Sort((a, b) => a.Key.CompareTo(b.Key));
            if (_near.Count > Lamps) _near.RemoveRange(Lamps, _near.Count - Lamps);

            _drop.Clear();
            foreach (var c in _changed) if (c.Key == null || !Chosen(c.Key)) _drop.Add(c.Key);
            foreach (var d in _drop) { if (d != null) Restore(d, _changed[d]); _changed.Remove(d); }
            foreach (var n in _near)
            {
                if (_changed.ContainsKey(n.Value)) continue;
                _changed[n.Value] = new Changed { tier = (int)Tier.GetValue(n.Value), quality = n.Value.softShadowQuality };
                Tier.SetValue(n.Value, UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierHigh);
                n.Value.softShadowQuality = SoftShadowQuality.Medium;
            }
        }

        private bool Chosen(UniversalAdditionalLightData data)
        {
            foreach (var n in _near) if (n.Value == data) return true;
            return false;
        }

        private static void Restore(UniversalAdditionalLightData data, Changed was)
        {
            if (data == null) return;
            Tier.SetValue(data, was.tier); data.softShadowQuality = was.quality;
        }
    }
}
