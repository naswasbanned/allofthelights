using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace AllOfTheLights.EditorTools
{
    /// <summary>
    /// Makes every "*_MoonSpot" window light agree with one moon (see WindowMoonlight) and puts a dark night sky behind the glass, so the light has a visible origin.
    /// Used by the floor builder for new windows and by the menu for floors that already exist. Safe to run again.
    /// </summary>
    public static class WindowMoonSync
    {
        private const string FloorDir = "Assets/_Project/Prefabs/Floors";
        private const string MatDir = "Assets/_Project/Materials";
        private const string SkyTex = "Assets/_Project/Textures/Tex_NightSky_Window.png";
        private const float MoonDistance = 6.5f, BaseIntensity = 7.8f;   // the floor config replaces the base, the gain stays

        [MenuItem("All of the Lights/Polish/Sync Window Moonlight (One Moon)")]
        public static void Menu() { Debug.Log("[WindowMoon] " + SyncAllFloors()); }

        public static string SyncAllFloors()
        {
            if (Application.isPlaying) return "stop Play Mode first";
            var done = new List<string>();
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { FloorDir }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (asset == null || !asset.GetComponentsInChildren<Light>(true).Any(l => l.name.EndsWith("_MoonSpot"))) continue;
                var root = PrefabUtility.LoadPrefabContents(path);
                int n = 0;
                foreach (var light in root.GetComponentsInChildren<Light>(true).Where(l => l.name.EndsWith("_MoonSpot")).ToArray())
                {
                    string window = light.name.Substring(0, light.name.Length - "_MoonSpot".Length);
                    var glass = root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == window + "_Glass");
                    if (glass == null) { Debug.LogWarning("[WindowMoon] no glass for " + light.name + " in " + path); continue; }
                    bool alongX = glass.lossyScale.x > glass.lossyScale.z;
                    // first run: the old light points straight into the room. Later runs: the sky quad remembers which side is outside
                    var sky = glass.parent.Find(window + "_NightSky");
                    Vector3 into = sky != null ? -sky.forward : Vector3.ProjectOnPlane(light.transform.forward, Vector3.up);
                    into = alongX ? new Vector3(0f, 0f, Mathf.Sign(into.z)) : new Vector3(Mathf.Sign(into.x), 0f, 0f);
                    Apply(light, glass.position, alongX ? glass.lossyScale.x : glass.lossyScale.z, into, glass.parent, window);
                    n++;
                }
                PrefabUtility.SaveAsPrefabAsset(root, path);
                PrefabUtility.UnloadPrefabContents(root);
                done.Add(System.IO.Path.GetFileNameWithoutExtension(path) + ":" + n);
            }
            AssetDatabase.SaveAssets();
            return string.Join(" ", done);
        }

        /// <summary>Aims one window light. "into" points from the window into the room.</summary>
        public static void Apply(Light light, Vector3 glassCentre, float width, Vector3 into, Transform parent, string window)
        {
            const float Height = 1.6f;
            bool moon = WindowMoonlight.SeesMoon(into);
            float gain;
            if (moon)
            {
                // far away and narrow: the patch on the floor has the shape of the window and all patches in the building are parallel
                light.transform.SetPositionAndRotation(glassCentre - WindowMoonlight.MoonTravel * MoonDistance, Quaternion.LookRotation(WindowMoonlight.MoonTravel));
                // wide enough for the furthest corner of the window, so the round edge of the cone never shows on the floor
                Vector3 across = Vector3.Cross(Vector3.up, into).normalized * (width * 0.5f), up = Vector3.up * (Height * 0.5f), from = light.transform.position;
                float angle = 0f;
                foreach (Vector3 corner in new[] { across + up, across - up, -across + up, -across - up })
                    angle = Mathf.Max(angle, Vector3.Angle(WindowMoonlight.MoonTravel, glassCentre + corner - from));
                angle = Mathf.Clamp(angle * 2f + 8f, 20f, 110f);
                LightingStandards.ApplyZeroLeakSpot(light, ArtPalette.LightMoon, BaseIntensity * 7.5f, 18f, angle, angle * 0.95f, LightShadows.Soft, UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierMedium);
                gain = 7.5f;
            }
            else
            {
                // no moon on this side: only the sky, soft, dim and mostly downwards
                light.transform.SetPositionAndRotation(glassCentre + Vector3.up * 0.75f - into * 1.1f, Quaternion.LookRotation((into * 0.8f + Vector3.down).normalized));
                LightingStandards.ApplyZeroLeakSpot(light, Color.Lerp(ArtPalette.LightMoon, new Color(0.36f, 0.46f, 0.66f), 0.6f), BaseIntensity * 0.55f, 9f, 125f, 20f, LightShadows.Soft, UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierMedium);
                gain = 0.55f;
            }
            if (!light.TryGetComponent(out WindowMoonlight data)) data = light.gameObject.AddComponent<WindowMoonlight>();
            data.gain = gain;

            var old = parent.Find(window + "_NightSky");
            var sky = old != null ? old.gameObject : GameObject.CreatePrimitive(PrimitiveType.Quad);
            sky.name = window + "_NightSky";
            if (sky.TryGetComponent(out Collider c)) Object.DestroyImmediate(c);
            sky.transform.SetParent(parent, false);
            sky.transform.SetPositionAndRotation(glassCentre - into * 0.24f, Quaternion.LookRotation(-into));
            sky.transform.localScale = new Vector3(width + 0.5f, Height + 0.5f, 1f);
            var r = sky.GetComponent<MeshRenderer>();
            r.sharedMaterial = SkyMaterial(moon); r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }

        private static Material SkyMaterial(bool moon)
        {
            string path = MatDir + (moon ? "/Mat_NightSky_MoonSide.mat" : "/Mat_NightSky_DarkSide.mat");
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m != null) return m;
            m = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(SkyTex));
            m.SetColor("_BaseColor", moon ? Color.white : new Color(0.55f, 0.58f, 0.64f));
            AssetDatabase.CreateAsset(m, path);
            return m;
        }
    }
}
