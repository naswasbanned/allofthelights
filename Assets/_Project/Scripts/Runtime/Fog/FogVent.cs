using UnityEngine;

namespace AllOfTheLights
{
    /// <summary>
    /// Marks a physical hijacked ventilation shaft where the flood-fill fog wave originates.
    /// Emits a visible smoke plume from its louvers and flashes its warning beacon when activated.
    /// </summary>
    public class FogVent : MonoBehaviour
    {
        [SerializeField] private Light warningLight;
        [SerializeField] private Renderer warningStripRenderer;
        [SerializeField] private ParticleSystem smokePlume;
        [SerializeField] private float emitForwardOffset = 0.75f;
        [SerializeField] private Color activeWarningColor = ArtPalette.SignalDanger * 2.8f;

        private MaterialPropertyBlock _mpb;
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private static Material _sharedPlumeMaterial;
        private bool _active;

        public void Configure(Light warnLight, Renderer stripRenderer, ParticleSystem plume = null)
        {
            warningLight = warnLight;
            warningStripRenderer = stripRenderer;
            smokePlume = plume;
        }

        public Vector3 GetEmitWorldPosition()
        {
            return transform.position + transform.forward * emitForwardOffset;
        }

        private void Awake()
        {
            _mpb = new MaterialPropertyBlock();
            EnsureSmokePlume();
            SetActive(false);
        }

        private void Update()
        {
            if (!_active || warningLight == null) return;
            warningLight.intensity = 2.4f + 1.6f * Mathf.Abs(Mathf.Sin(Time.time * 5.2f));
        }

        public void SetActive(bool active)
        {
            _active = active;
            if (warningLight != null)
                warningLight.enabled = active;

            if (warningStripRenderer != null)
            {
                if (_mpb == null) _mpb = new MaterialPropertyBlock();
                warningStripRenderer.GetPropertyBlock(_mpb);
                _mpb.SetColor(EmissionColorId, active ? activeWarningColor : Color.black);
                warningStripRenderer.SetPropertyBlock(_mpb);
            }

            if (smokePlume != null)
            {
                if (active)
                {
                    smokePlume.Clear();
                    smokePlume.Play();
                }
                else
                {
                    smokePlume.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                }
            }

            if (active)
                ProceduralAudioBank.PlayVentRelease(transform.position);
        }

        private void EnsureSmokePlume()
        {
            if (smokePlume != null) return;

            var plumeGo = new GameObject("VentSmokePlume");
            plumeGo.transform.SetParent(transform, false);
            plumeGo.transform.localPosition = new Vector3(0f, -0.05f, 0.16f);
            plumeGo.transform.localRotation = Quaternion.identity;

            smokePlume = plumeGo.AddComponent<ParticleSystem>();
            smokePlume.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = smokePlume.main;
            main.playOnAwake = false;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.8f, 2.8f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.0f, 1.9f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.65f, 1.25f);
            main.startColor = ArtPalette.FogPlumeStart;
            main.gravityModifier = 0.28f; // Heavy dark smoke spills downward out of the vent!
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 120;

            var emission = smokePlume.emission;
            emission.rateOverTime = 34f;

            var shape = smokePlume.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(1.15f, 0.45f, 0.12f);

            var sizeOverLifetime = smokePlume.sizeOverLifetime;
            sizeOverLifetime.enabled = true;
            sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.65f, 1f, 2.1f));

            var colorOverLifetime = smokePlume.colorOverLifetime;
            colorOverLifetime.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(ArtPalette.FogEdge, 0f), new GradientColorKey(ArtPalette.FogBody, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.62f, 0.15f), new GradientAlphaKey(0.45f, 0.7f), new GradientAlphaKey(0f, 1f) }
            );
            colorOverLifetime.color = grad;

            var psRenderer = plumeGo.GetComponent<ParticleSystemRenderer>();
            psRenderer.renderMode = ParticleSystemRenderMode.Billboard;
            psRenderer.sharedMaterial = GetOrCreatePlumeMaterial();
        }

        private static Material GetOrCreatePlumeMaterial()
        {
            if (_sharedPlumeMaterial != null) return _sharedPlumeMaterial;

            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader == null) shader = Shader.Find("Particles/Standard Unlit");
            _sharedPlumeMaterial = new Material(shader);
            _sharedPlumeMaterial.SetFloat("_Surface", 1f);
            _sharedPlumeMaterial.SetFloat("_Blend", 0f);
            _sharedPlumeMaterial.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            _sharedPlumeMaterial.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            _sharedPlumeMaterial.SetInt("_ZWrite", 0);
            _sharedPlumeMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");

            // Soft radial smoke texture
            const int sz = 64;
            var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            for (int y = 0; y < sz; y++)
            {
                for (int x = 0; x < sz; x++)
                {
                    float nx = (x / (float)(sz - 1)) * 2f - 1f;
                    float ny = (y / (float)(sz - 1)) * 2f - 1f;
                    float d = Mathf.Sqrt(nx * nx + ny * ny);
                    float a = Mathf.Pow(Mathf.Clamp01(1f - d), 1.8f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            _sharedPlumeMaterial.mainTexture = tex;
            return _sharedPlumeMaterial;
        }
    }
}
