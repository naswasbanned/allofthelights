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
        [SerializeField] private float emitForwardOffset = 0.65f;
        [SerializeField] private bool isFloorVent = false;
        [SerializeField] private Color activeWarningColor = ArtPalette.SignalDanger * 2.8f;

        private MaterialPropertyBlock _mpb;
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private static Material _sharedPlumeMaterial;
        private bool _active;

        public bool IsFloorVent => isFloorVent;

        public void Configure(Light warnLight, Renderer stripRenderer, ParticleSystem plume = null, bool floorVent = false)
        {
            warningLight = warnLight;
            warningStripRenderer = stripRenderer;
            smokePlume = plume;
            isFloorVent = floorVent;
        }

        public Vector3 GetEmitWorldPosition()
        {
            if (isFloorVent)
                return transform.position + Vector3.up * 0.18f;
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
                    smokePlume.Emit(26); // Immediate visible burst right on switch-off frame even from far across the floor!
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
            plumeGo.transform.localPosition = isFloorVent ? new Vector3(0f, 0.08f, 0f) : new Vector3(0f, -0.04f, 0.12f);
            plumeGo.transform.localRotation = isFloorVent ? Quaternion.Euler(-90f, 0f, 0f) : Quaternion.identity;

            smokePlume = plumeGo.AddComponent<ParticleSystem>();
            smokePlume.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = smokePlume.main;
            main.playOnAwake = false;
            main.loop = true;
            main.startLifetime = isFloorVent ? new ParticleSystem.MinMaxCurve(2.8f, 4.4f) : new ParticleSystem.MinMaxCurve(2.4f, 3.8f);
            main.startSpeed = isFloorVent ? new ParticleSystem.MinMaxCurve(0.65f, 1.35f) : new ParticleSystem.MinMaxCurve(1.4f, 2.7f);
            main.startSize = isFloorVent ? new ParticleSystem.MinMaxCurve(0.95f, 2.1f) : new ParticleSystem.MinMaxCurve(0.85f, 1.65f);
            main.startColor = new Color(0.24f, 0.29f, 0.31f, 0.88f); // Visible dark slate smoke silhouette even in dark rooms from afar!
            main.gravityModifier = isFloorVent ? 0.14f : 0.22f; // Floor smoke bubbles gently upward then pools low along the ground!
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 220;

            var emission = smokePlume.emission;
            emission.rateOverTime = isFloorVent ? 64f : 58f;

            var shape = smokePlume.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = isFloorVent ? new Vector3(1.15f, 1.15f, 0.10f) : new Vector3(0.76f, 0.66f, 0.10f);

            var sizeOverLifetime = smokePlume.sizeOverLifetime;
            sizeOverLifetime.enabled = true;
            sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.75f, 1f, 2.35f));

            var colorOverLifetime = smokePlume.colorOverLifetime;
            colorOverLifetime.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(new Color(0.26f, 0.31f, 0.33f), 0f), new GradientColorKey(ArtPalette.FogBody, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.82f, 0.10f), new GradientAlphaKey(0.62f, 0.68f), new GradientAlphaKey(0f, 1f) }
            );
            colorOverLifetime.color = grad;

            var psRenderer = plumeGo.GetComponent<ParticleSystemRenderer>();
            psRenderer.renderMode = ParticleSystemRenderMode.Billboard;
            psRenderer.sharedMaterial = GetOrCreatePlumeMaterial();
        }

        private static Material GetOrCreatePlumeMaterial()
        {
            if (_sharedPlumeMaterial != null) return _sharedPlumeMaterial;

            // Load real serialized material asset from Resources so standalone builds NEVER strip
            // URP Particles/Unlit (fixes magenta smoke & ArgumentNullException in Player.log!).
            Material resMat = Resources.Load<Material>("Materials/Mat_FogVentPlume");
            if (resMat != null)
            {
                _sharedPlumeMaterial = resMat;
                if (_sharedPlumeMaterial.mainTexture == null)
                    _sharedPlumeMaterial.mainTexture = BuildSoftRadialSmokeTexture();
                return _sharedPlumeMaterial;
            }

            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader == null) shader = Shader.Find("Particles/Standard Unlit");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            if (shader == null)
            {
                Debug.LogWarning("[FogVent] No particle shader available; smoke plume disabled.");
                return null;
            }

            _sharedPlumeMaterial = new Material(shader);
            _sharedPlumeMaterial.SetFloat("_Surface", 1f);
            _sharedPlumeMaterial.SetFloat("_Blend", 0f);
            _sharedPlumeMaterial.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            _sharedPlumeMaterial.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            _sharedPlumeMaterial.SetInt("_ZWrite", 0);
            _sharedPlumeMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            _sharedPlumeMaterial.mainTexture = BuildSoftRadialSmokeTexture();
            return _sharedPlumeMaterial;
        }

        private static Texture2D BuildSoftRadialSmokeTexture()
        {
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
            return tex;
        }
    }
}
