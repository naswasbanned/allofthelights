using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace AllOfTheLights
{
    /// <summary>
    /// Real planar reflection renderer for Act 5 Poolrooms calm water (URP Forward+ safe).
    /// Renders a single shared half-res mirror camera clipped obliquely at waterY = -0.05m so
    /// cylindrical cream columns, curved walls, vaults, and stainless ladders reflect crisply in water!
    /// Cleans up completely when Floor 23 unloads (zero cost on all other floors).
    /// </summary>
    public class PoolroomsPlanarReflection : MonoBehaviour
    {
        [SerializeField] private float waterWorldY = -0.05f;
        [SerializeField] private int textureWidth = 640;
        [SerializeField] private int textureHeight = 360;
        [SerializeField] private float clipPlaneOffset = 0.04f;
        [SerializeField] private Renderer[] waterRenderersToHide;

        private Camera _reflCam;
        private RenderTexture _reflRT;
        private static bool _isRendering;

        private static readonly int PlanarTexID = Shader.PropertyToID("_PoolPlanarReflectionTex");
        private static readonly int PlanarEnabledID = Shader.PropertyToID("_PoolPlanarEnabled");

        private void OnEnable()
        {
            EnsureResources();
            RenderPipelineManager.beginCameraRendering += OnBeginCameraRendering;
        }

        private void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= OnBeginCameraRendering;
            Shader.SetGlobalFloat(PlanarEnabledID, 0f);
            Shader.SetGlobalTexture(PlanarTexID, null);
        }

        private void OnDestroy()
        {
            RenderPipelineManager.beginCameraRendering -= OnBeginCameraRendering;
            Shader.SetGlobalFloat(PlanarEnabledID, 0f);
            Shader.SetGlobalTexture(PlanarTexID, null);
            if (_reflRT != null) { _reflRT.Release(); Destroy(_reflRT); _reflRT = null; }
            if (_reflCam != null) { Destroy(_reflCam.gameObject); _reflCam = null; }
        }

        public void SetWaterRenderers(Renderer[] renderers) => waterRenderersToHide = renderers;
        public void SetWaterWorldY(float y) => waterWorldY = y;

        private void EnsureResources()
        {
            if (_reflRT == null)
            {
                _reflRT = new RenderTexture(Mathf.Max(256, textureWidth), Mathf.Max(144, textureHeight), 16, RenderTextureFormat.ARGBHalf)
                {
                    name = "Poolrooms_PlanarReflectionRT",
                    useMipMap = true,
                    autoGenerateMips = true,
                    filterMode = FilterMode.Bilinear,
                    wrapMode = TextureWrapMode.Clamp
                };
                _reflRT.Create();
            }
            if (_reflCam == null)
            {
                var go = new GameObject("Poolrooms_PlanarReflCam") { hideFlags = HideFlags.HideAndDontSave };
                go.transform.SetParent(transform, false);
                _reflCam = go.AddComponent<Camera>();
                _reflCam.enabled = false;
                _reflCam.allowHDR = true;
                _reflCam.allowMSAA = false;
                _reflCam.useOcclusionCulling = false;
                var uac = _reflCam.GetUniversalAdditionalCameraData();
                uac.renderPostProcessing = false;
                uac.renderShadows = true;
                uac.requiresColorOption = CameraOverrideOption.Off;
                uac.requiresDepthOption = CameraOverrideOption.Off;
            }
        }

        private void OnBeginCameraRendering(ScriptableRenderContext ctx, Camera cam)
        {
            if (_isRendering || cam == null || cam == _reflCam) return;
            if (cam.cameraType != CameraType.Game) return;
            if (cam.CompareTag("MainCamera") == false && cam.name != "Main Camera") return;

            RenderReflectionNow(cam, ctx);
        }

        /// <summary>Safe explicit trigger for Editor verification captures.</summary>
        public void ForceRenderForCamera(Camera srcCam)
        {
            if (srcCam == null || _isRendering) return;
            EnsureResources();
            _isRendering = true;
            try
            {
                SetupMirrorCamera(srcCam);
                SetWaterVisibility(false);
                bool prevInvert = GL.invertCulling;
                GL.invertCulling = true;
                _reflCam.Render();
                GL.invertCulling = prevInvert;
                SetWaterVisibility(true);
                Shader.SetGlobalTexture(PlanarTexID, _reflRT);
                Shader.SetGlobalFloat(PlanarEnabledID, 1f);
            }
            finally
            {
                SetWaterVisibility(true);
                _isRendering = false;
            }
        }

        private void RenderReflectionNow(Camera srcCam, ScriptableRenderContext ctx)
        {
            EnsureResources();
            _isRendering = true;
            try
            {
                SetupMirrorCamera(srcCam);
                SetWaterVisibility(false);
                bool prevInvert = GL.invertCulling;
                GL.invertCulling = true;
                var req = new UniversalRenderPipeline.SingleCameraRequest { destination = _reflRT };
                if (RenderPipeline.SupportsRenderRequest(_reflCam, req))
                    RenderPipeline.SubmitRenderRequest(_reflCam, req);
                GL.invertCulling = prevInvert;
                Shader.SetGlobalTexture(PlanarTexID, _reflRT);
                Shader.SetGlobalFloat(PlanarEnabledID, 1f);
            }
            finally
            {
                SetWaterVisibility(true);
                _isRendering = false;
            }
        }

        private void SetWaterVisibility(bool visible)
        {
            if (waterRenderersToHide == null) return;
            for (int i = 0; i < waterRenderersToHide.Length; i++)
                if (waterRenderersToHide[i] != null) waterRenderersToHide[i].enabled = visible;
        }

        private void SetupMirrorCamera(Camera src)
        {
            _reflCam.CopyFrom(src);
            _reflCam.targetTexture = _reflRT;
            _reflCam.cullingMask = src.cullingMask & ~(1 << LayerMask.NameToLayer("UI"));

            float d = -waterWorldY;
            Vector4 plane = new Vector4(0f, 1f, 0f, d);
            Matrix4x4 refl = CalculateReflectionMatrix(plane);

            Vector3 pos = src.transform.position;
            pos.y = 2f * waterWorldY - pos.y;
            Vector3 fwd = src.transform.forward; fwd.y = -fwd.y;
            Vector3 up = src.transform.up; up.y = -up.y;

            _reflCam.transform.position = pos;
            _reflCam.transform.rotation = Quaternion.LookRotation(fwd, up);
            _reflCam.worldToCameraMatrix = src.worldToCameraMatrix * refl;

            Vector4 clipPlane = CameraSpacePlane(_reflCam, new Vector3(0f, waterWorldY, 0f), Vector3.up, 1.0f);
            _reflCam.projectionMatrix = src.CalculateObliqueMatrix(clipPlane);
        }

        private Vector4 CameraSpacePlane(Camera cam, Vector3 pos, Vector3 normal, float sideSign)
        {
            Vector3 offsetPos = pos + normal * clipPlaneOffset;
            Matrix4x4 m = cam.worldToCameraMatrix;
            Vector3 cpos = m.MultiplyPoint(offsetPos);
            Vector3 cnormal = m.MultiplyVector(normal).normalized * sideSign;
            return new Vector4(cnormal.x, cnormal.y, cnormal.z, -Vector3.Dot(cpos, cnormal));
        }

        private static Matrix4x4 CalculateReflectionMatrix(Vector4 plane)
        {
            Matrix4x4 m = Matrix4x4.identity;
            m.m00 = 1f - 2f * plane.x * plane.x; m.m01 = -2f * plane.x * plane.y; m.m02 = -2f * plane.x * plane.z; m.m03 = -2f * plane.w * plane.x;
            m.m10 = -2f * plane.y * plane.x;     m.m11 = 1f - 2f * plane.y * plane.y; m.m12 = -2f * plane.y * plane.z; m.m13 = -2f * plane.w * plane.y;
            m.m20 = -2f * plane.z * plane.x;     m.m21 = -2f * plane.z * plane.y; m.m22 = 1f - 2f * plane.z * plane.z; m.m23 = -2f * plane.w * plane.z;
            m.m30 = 0f; m.m31 = 0f; m.m32 = 0f; m.m33 = 1f;
            return m;
        }
    }
}
