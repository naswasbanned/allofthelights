using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace AllOfTheLights
{
    /// <summary>
    /// Minimal horror HUD built cleanly at runtime with built-in font (zero missing TMP dependencies):
    /// - Tiny center reticle + interaction prompt
    /// - Switch counter (X / N) hidden by default, revealed briefly ONLY when flipping a switch
    /// - Quiet [F] Flashlight hint if dark and flashlight is still OFF
    /// - Cold fog-drain vignette overlay (cumulative, no recovery)
    /// - Win / Death overlay with instant [R] Restart
    /// </summary>
    public class CoreLoopHUD : MonoBehaviour
    {
        private Canvas _canvas;
        private Font _font;

        private Image _reticle;
        private Text _promptText;

        private CanvasGroup _switchCounterGroup;
        private Text _switchCounterText;
        private Coroutine _switchFadeRoutine;

        private CanvasGroup _flashlightHintGroup;
        private Image _fogVignetteImage;
        private float _currentDrainNormalized = 1f;
        private bool _currentlyInFog;

        private GameObject _endScreenRoot;
        private Text _endTitleText;
        private Text _endSubtitleText;
        private Text _endStatsText;

        private void Start()
        {
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            BuildUI();
            BindEvents();
        }

        private void OnDestroy()
        {
            UnbindEvents();
        }

        private void BindEvents()
        {
            var glm = GameLoopManager.Instance;
            if (glm == null) return;

            glm.OnSwitchFlipped += HandleSwitchFlipped;
            glm.OnPlayerDrainChanged += HandleDrainChanged;
            glm.OnPhaseChanged += HandlePhaseChanged;

            if (glm.Interactor != null)
                glm.Interactor.OnPromptChanged += HandlePromptChanged;
        }

        private void UnbindEvents()
        {
            var glm = GameLoopManager.Instance;
            if (glm == null) return;

            glm.OnSwitchFlipped -= HandleSwitchFlipped;
            glm.OnPlayerDrainChanged -= HandleDrainChanged;
            glm.OnPhaseChanged -= HandlePhaseChanged;

            if (glm.Interactor != null)
                glm.Interactor.OnPromptChanged -= HandlePromptChanged;
        }

        private void Update()
        {
            UpdateFogVignette();
            UpdateFlashlightHint();
        }

        private void HandlePromptChanged(string prompt, bool canInteract)
        {
            if (_promptText != null)
                _promptText.text = prompt;

            if (_reticle != null)
            {
                bool active = !string.IsNullOrEmpty(prompt) && canInteract;
                _reticle.rectTransform.sizeDelta = active ? new Vector2(8f, 8f) : new Vector2(4f, 4f);
                _reticle.color = active ? ArtPalette.SignalSafeExit : ArtPalette.UiReticleIdle;
            }
        }

        private void HandleSwitchFlipped(int switchedOff, int total)
        {
            if (_switchCounterText != null)
            {
                _switchCounterText.text = $"{switchedOff} / {total}";
                _switchCounterText.color = switchedOff >= total
                    ? ArtPalette.SignalDanger
                    : ArtPalette.UiTextPrimary;
            }

            if (_switchFadeRoutine != null)
                StopCoroutine(_switchFadeRoutine);

            float holdDuration = GameLoopManager.Instance?.Config != null
                ? GameLoopManager.Instance.Config.switchHudRevealSeconds
                : 2.3f;
            _switchFadeRoutine = StartCoroutine(RevealSwitchCounterRoutine(holdDuration));
        }

        private IEnumerator RevealSwitchCounterRoutine(float holdSeconds)
        {
            // Fade in crisp
            yield return FadeCanvasGroup(_switchCounterGroup, _switchCounterGroup.alpha, 1f, 0.18f);
            yield return new WaitForSeconds(holdSeconds);
            // Fade out cleanly so normal exploration stays HUD-free
            yield return FadeCanvasGroup(_switchCounterGroup, 1f, 0f, 0.55f);
        }

        private static IEnumerator FadeCanvasGroup(CanvasGroup group, float from, float to, float duration)
        {
            if (group == null) yield break;
            float t = 0f;
            while (t < duration)
            {
                t += Time.deltaTime;
                group.alpha = Mathf.Lerp(from, to, Mathf.Clamp01(t / duration));
                yield return null;
            }
            group.alpha = to;
        }

        private void HandleDrainChanged(float normalizedHealth, bool inFog)
        {
            _currentDrainNormalized = normalizedHealth;
            _currentlyInFog = inFog;
        }

        private void UpdateFogVignette()
        {
            if (_fogVignetteImage == null) return;

            float damage = 1f - _currentDrainNormalized;
            float pulse = _currentlyInFog ? (0.16f + 0.12f * Mathf.Sin(Time.time * 7.5f)) : 0f;
            float targetAlpha = Mathf.Clamp01(damage * 0.88f + pulse);

            Color c = Color.Lerp(ArtPalette.UiVignetteFogLight, ArtPalette.UiVignetteFogDeep, damage * 0.75f);
            c.a = targetAlpha;

            _fogVignetteImage.color = Color.Lerp(_fogVignetteImage.color, c, Time.deltaTime * 8f);
        }

        private void UpdateFlashlightHint()
        {
            if (_flashlightHintGroup == null) return;
            var glm = GameLoopManager.Instance;
            if (glm == null) return;

            bool shouldShow = glm.CurrentPhase == FloorPhase.Escape &&
                              glm.Flashlight != null &&
                              !glm.Flashlight.IsOn;

            float target = shouldShow ? 0.75f : 0f;
            _flashlightHintGroup.alpha = Mathf.MoveTowards(_flashlightHintGroup.alpha, target, Time.deltaTime * 2.5f);
        }

        private void HandlePhaseChanged(FloorPhase phase)
        {
            if (phase != FloorPhase.Escaped && phase != FloorPhase.Dead)
                return;

            if (_endScreenRoot == null) return;
            _endScreenRoot.SetActive(true);
            if (_promptText != null) _promptText.text = string.Empty;
            if (_reticle != null) _reticle.enabled = false;

            var glm = GameLoopManager.Instance;
            string preset = glm?.Config != null ? glm.Config.presetName : "Default";
            float totalTime = glm != null ? glm.ElapsedTime : 0f;
            float escapeTime = glm != null ? glm.EscapeDuration : 0f;
            float remainDrain = glm?.FogSystem != null ? glm.FogSystem.RemainingDrainSeconds : 0f;

            if (phase == FloorPhase.Escaped)
            {
                _endTitleText.text = "FLOOR CLEARED";
                _endTitleText.color = ArtPalette.SignalSafeExit;
                _endSubtitleText.text = "The elevator doors close just in time.";
            }
            else
            {
                _endTitleText.text = "CONSUMED BY THE FOG";
                _endTitleText.color = ArtPalette.SignalDanger;
                _endSubtitleText.text = "The darkness inside the building took you.";
            }

            _endStatsText.text =
                $"Preset: {preset}\n" +
                $"Switches: {glm?.SwitchedOffCount ?? 0} / {glm?.TotalSwitches ?? 0}\n" +
                $"Floor Time: {totalTime:F1}s   |   Escape Sprint: {escapeTime:F1}s\n" +
                $"Remaining Breath: {remainDrain:F1}s\n\n" +
                "Press [R] to Restart Floor";
        }

        private void BuildUI()
        {
            var canvasGo = new GameObject("CoreLoopHUD_Canvas");
            canvasGo.transform.SetParent(transform, false);

            _canvas = canvasGo.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 50;

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            canvasGo.AddComponent<GraphicRaycaster>();

            // 1. Fullscreen Fog Drain Vignette (behind text)
            _fogVignetteImage = CreateImage("FogVignette", canvasGo.transform);
            StretchFull(_fogVignetteImage.rectTransform);
            _fogVignetteImage.sprite = CreateVignetteSprite();
            _fogVignetteImage.color = new Color(ArtPalette.UiVignetteFogLight.r, ArtPalette.UiVignetteFogLight.g, ArtPalette.UiVignetteFogLight.b, 0f);
            _fogVignetteImage.raycastTarget = false;

            // 2. Center Reticle
            _reticle = CreateImage("Reticle", canvasGo.transform);
            _reticle.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            _reticle.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            _reticle.rectTransform.sizeDelta = new Vector2(4f, 4f);
            _reticle.color = ArtPalette.UiReticleIdle;
            _reticle.raycastTarget = false;

            // 3. Interaction Prompt (below reticle)
            _promptText = CreateText("InteractPrompt", canvasGo.transform, 24, TextAnchor.UpperCenter);
            _promptText.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            _promptText.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            _promptText.rectTransform.anchoredPosition = new Vector2(0f, -44f);
            _promptText.rectTransform.sizeDelta = new Vector2(680f, 48f);
            _promptText.color = ArtPalette.UiTextPrimary;

            // 4. Minimal Switch Counter (top-right, hidden until switch flip)
            var counterObj = new GameObject("SwitchCounter", typeof(RectTransform), typeof(CanvasGroup));
            counterObj.transform.SetParent(canvasGo.transform, false);
            var counterRt = counterObj.GetComponent<RectTransform>();
            counterRt.anchorMin = new Vector2(1f, 1f);
            counterRt.anchorMax = new Vector2(1f, 1f);
            counterRt.pivot = new Vector2(1f, 1f);
            counterRt.anchoredPosition = new Vector2(-46f, -38f);
            counterRt.sizeDelta = new Vector2(220f, 64f);

            _switchCounterGroup = counterObj.GetComponent<CanvasGroup>();
            _switchCounterGroup.alpha = 0f;

            _switchCounterText = CreateText("CounterLabel", counterObj.transform, 38, TextAnchor.MiddleRight);
            StretchFull(_switchCounterText.rectTransform);
            _switchCounterText.text = "0 / 6";

            // 5. Quiet Flashlight Hint (bottom-center, only if dark & still OFF)
            var hintObj = new GameObject("FlashlightHint", typeof(RectTransform), typeof(CanvasGroup));
            hintObj.transform.SetParent(canvasGo.transform, false);
            var hintRt = hintObj.GetComponent<RectTransform>();
            hintRt.anchorMin = new Vector2(0.5f, 0f);
            hintRt.anchorMax = new Vector2(0.5f, 0f);
            hintRt.pivot = new Vector2(0.5f, 0f);
            hintRt.anchoredPosition = new Vector2(0f, 54f);
            hintRt.sizeDelta = new Vector2(360f, 38f);

            _flashlightHintGroup = hintObj.GetComponent<CanvasGroup>();
            _flashlightHintGroup.alpha = 0f;

            var hintText = CreateText("HintLabel", hintObj.transform, 22, TextAnchor.MiddleCenter);
            StretchFull(hintText.rectTransform);
            hintText.text = "[F] Flashlight";
            hintText.color = ArtPalette.UiTextMuted;

            // 6. End Screen Overlay (hidden until Escaped / Dead)
            BuildEndScreen(canvasGo.transform);
        }

        private void BuildEndScreen(Transform parent)
        {
            _endScreenRoot = new GameObject("EndScreen", typeof(RectTransform), typeof(Image));
            _endScreenRoot.transform.SetParent(parent, false);
            var bg = _endScreenRoot.GetComponent<Image>();
            bg.color = ArtPalette.UiBackdropEnd;
            StretchFull(bg.rectTransform);

            _endTitleText = CreateText("EndTitle", _endScreenRoot.transform, 58, TextAnchor.MiddleCenter);
            _endTitleText.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            _endTitleText.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            _endTitleText.rectTransform.anchoredPosition = new Vector2(0f, 120f);
            _endTitleText.rectTransform.sizeDelta = new Vector2(960f, 80f);
            _endTitleText.fontStyle = FontStyle.Bold;

            _endSubtitleText = CreateText("EndSubtitle", _endScreenRoot.transform, 26, TextAnchor.MiddleCenter);
            _endSubtitleText.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            _endSubtitleText.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            _endSubtitleText.rectTransform.anchoredPosition = new Vector2(0f, 52f);
            _endSubtitleText.rectTransform.sizeDelta = new Vector2(900f, 44f);
            _endSubtitleText.color = ArtPalette.UiTextMuted;

            _endStatsText = CreateText("EndStats", _endScreenRoot.transform, 24, TextAnchor.MiddleCenter);
            _endStatsText.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            _endStatsText.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            _endStatsText.rectTransform.anchoredPosition = new Vector2(0f, -85f);
            _endStatsText.rectTransform.sizeDelta = new Vector2(900f, 220f);
            _endStatsText.lineSpacing = 1.35f;
            _endStatsText.color = ArtPalette.UiTextPrimary;

            _endScreenRoot.SetActive(false);
        }

        private Image CreateImage(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            return go.GetComponent<Image>();
        }

        private Text CreateText(string name, Transform parent, int fontSize, TextAnchor alignment)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var text = go.GetComponent<Text>();
            text.font = _font;
            text.fontSize = fontSize;
            text.alignment = alignment;
            text.color = ArtPalette.UiTextPrimary;
            text.raycastTarget = false;

            var shadow = go.AddComponent<Shadow>();
            shadow.effectColor = new Color(ArtPalette.AmbientDarkGround.r, ArtPalette.AmbientDarkGround.g, ArtPalette.AmbientDarkGround.b, 0.82f);
            shadow.effectDistance = new Vector2(1.5f, -1.5f);
            return text;
        }

        private static void StretchFull(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static Sprite CreateVignetteSprite()
        {
            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x / (float)(size - 1)) * 2f - 1f;
                    float ny = (y / (float)(size - 1)) * 2f - 1f;
                    float dist = Mathf.Sqrt(nx * nx + ny * ny);
                    float alpha = Mathf.SmoothStep(0.35f, 1.35f, dist);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }
    }
}
