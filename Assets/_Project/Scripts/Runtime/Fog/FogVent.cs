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
            warningLight.intensity = 3.2f + 2.0f * Mathf.Abs(Mathf.Sin(Time.time * 5.2f));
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
            main.startLifetime = new ParticleSystem.MinMaxCurve(2.4f, 3.6f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.65f, 1.35f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.85f, 1.55f);
            main.startColor = ArtPalette.FogPlumeStart;
            main.gravityModifier = 0.36f; // Heavy dark smoke spills gently downward out of the vent!
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 120;

            var emission = smokePlume.emission;
            emission.rateOverTime = 28f;

            var shape = smokePlume.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(1.22f, 0.42f, 0.14f);

            var sizeOverLifetime = smokePlume.sizeOverLifetime;
            sizeOverLifetime.enabled = true;
            sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.65f, 1f, 2.3f));

            var colorOverLifetime = smokePlume.colorOverLifetime;
            colorOverLifetime.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(ArtPalette.FogEdge, 0f), new GradientColorKey(ArtPalette.FogBody, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.42f, 0.18f), new GradientAlphaKey(0.32f, 0.72f), new GradientAlphaKey(0f, 1f) }
            );
            colorOverLifetime.color = grad;

            var psRenderer = plumeGo.GetComponent<ParticleSystemRenderer>();
            psRenderer.renderMode = ParticleSystemRenderMode.Billboard;
            psRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            psRenderer.receiveShadows = false;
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
            _sharedPlumeMaterial.SetFloat("_AlphaClip", 0f);
            _sharedPlumeMaterial.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            _sharedPlumeMaterial.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            _sharedPlumeMaterial.SetInt("_SrcBlendAlpha", (int)UnityEngine.Rendering.BlendMode.One);
            _sharedPlumeMaterial.SetInt("_DstBlendAlpha", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            _sharedPlumeMaterial.SetInt("_ZWrite", 0);
            _sharedPlumeMaterial.SetColor("_BaseColor", Color.white);
            _sharedPlumeMaterial.DisableKeyword("_ALPHATEST_ON");
            _sharedPlumeMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            _sharedPlumeMaterial.EnableKeyword("_ALPHAPREMULTIPLY_ON");
            _sharedPlumeMaterial.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;

            // Ultra-soft radial Gaussian smoke puff texture (zero hard quad edges!)
            const int sz = 64;
            var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            for (int y = 0; y < sz; y++)
            {
                for (int x = 0; x < sz; x++)
                {
                    float nx = (x / (float)(sz - 1)) * 2f - 1f;
                    float ny = (y / (float)(sz - 1)) * 2f - 1f;
                    float r2 = nx * nx + ny * ny;
                    float a = Mathf.Exp(-r2 * 4.5f) * Mathf.Clamp01(1f - Mathf.Sqrt(r2));
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            _sharedPlumeMaterial.SetTexture("_BaseMap", tex);
            _sharedPlumeMaterial.mainTexture = tex;
            return _sharedPlumeMaterial;
        }
    }
}
