#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace AllOfTheLights
{
    /// <summary>
    /// Dev / Editor-only In-Game Floor Preview & Debug Switcher.
    /// Toggle anytime during Play Mode with [F1] or [`] (Backquote).
    /// Allows instant floor jumping, quick reload, flashlight toggle, and one-click Escape/Fog preview
    /// while staying completely compiled out of final release builds.
    /// </summary>
    public class InGameFloorPreviewTool : MonoBehaviour
    {
        private bool _isOpen;
        private Texture2D _panelTex;
        private Texture2D _btnNormalTex;
        private Texture2D _btnActiveTex;
        private GUIStyle _panelStyle;
        private GUIStyle _headerStyle;
        private GUIStyle _labelStyle;
        private GUIStyle _badgeStyle;
        private GUIStyle _btnStyle;
        private GUIStyle _btnActiveStyle;
        private float _fpsSmooth = 60f;
        private Vector2 _scroll;

        public bool IsOpen => _isOpen;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoAttachIfNeeded()
        {
            if (GameLoopManager.Instance == null) return;
            if (FindFirstObjectByType<InGameFloorPreviewTool>() != null) return;
            GameLoopManager.Instance.gameObject.AddComponent<InGameFloorPreviewTool>();
        }

        private void OnDestroy()
        {
            if (_panelTex != null) Destroy(_panelTex);
            if (_btnNormalTex != null) Destroy(_btnNormalTex);
            if (_btnActiveTex != null) Destroy(_btnActiveTex);
        }

        private void Update()
        {
            _fpsSmooth = Mathf.Lerp(_fpsSmooth, 1f / Mathf.Max(0.0001f, Time.unscaledDeltaTime), 0.12f);

            var kb = Keyboard.current;
            if (kb == null) return;

            if (kb.f1Key.wasPressedThisFrame || kb.backquoteKey.wasPressedThisFrame)
            {
                SetOpen(!_isOpen);
                return;
            }

            if (!_isOpen) return;

            // Quick keyboard jump while panel is open: [0]=Lobby, [1..9]=Floor index
            var glm = GameLoopManager.Instance;
            if (glm != null && glm.FloorSequence != null)
            {
                if (kb.digit0Key.wasPressedThisFrame && glm.FloorSequence.Count > 0) JumpTo(0);
                else if (kb.digit1Key.wasPressedThisFrame && glm.FloorSequence.Count > 1) JumpTo(1);
                else if (kb.digit2Key.wasPressedThisFrame && glm.FloorSequence.Count > 2) JumpTo(2);
                else if (kb.digit3Key.wasPressedThisFrame && glm.FloorSequence.Count > 3) JumpTo(3);
                else if (kb.digit4Key.wasPressedThisFrame && glm.FloorSequence.Count > 4) JumpTo(4);
                else if (kb.digit5Key.wasPressedThisFrame && glm.FloorSequence.Count > 5) JumpTo(5);
                else if (kb.escapeKey.wasPressedThisFrame) SetOpen(false);
            }
        }

        public void SetOpen(bool open)
        {
            _isOpen = open;
            var glm = GameLoopManager.Instance;
            bool inEndScreen = glm != null && (glm.CurrentPhase == FloorPhase.Dead || glm.CurrentPhase == FloorPhase.Escaped);

            if (_isOpen)
            {
                glm?.Player?.SetInputEnabled(false);
                glm?.Interactor?.SetInteractionEnabled(false);
                PlayerController.LockCursor(false);
            }
            else if (!inEndScreen)
            {
                glm?.Player?.SetInputEnabled(true);
                glm?.Interactor?.SetInteractionEnabled(true);
                PlayerController.LockCursor(true);
            }
        }

        private void JumpTo(int index)
        {
            GameLoopManager.Instance?.JumpToFloorPreview(index, keepCursorUnlocked: _isOpen);
        }

        private void EnsureStyles()
        {
            if (_panelStyle != null) return;

            _panelTex = MakeTex(new Color(ArtPalette.AmbientDarkGround.r, ArtPalette.AmbientDarkGround.g, ArtPalette.AmbientDarkGround.b, 0.90f));
            _btnNormalTex = MakeTex(new Color(ArtPalette.WallTrimCharcoal.r, ArtPalette.WallTrimCharcoal.g, ArtPalette.WallTrimCharcoal.b, 0.92f));
            _btnActiveTex = MakeTex(new Color(ArtPalette.SignalSafeExit.r * 0.45f, ArtPalette.SignalSafeExit.g * 0.45f, ArtPalette.SignalSafeExit.b * 0.45f, 0.95f));

            _panelStyle = new GUIStyle(GUI.skin.box)
            {
                normal = { background = _panelTex },
                padding = new RectOffset(14, 14, 12, 12)
            };

            _headerStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 14,
                fontStyle = FontStyle.Bold,
                normal = { textColor = ArtPalette.UiTextPrimary }
            };

            _labelStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 12,
                normal = { textColor = ArtPalette.UiTextMuted }
            };

            _badgeStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 12,
                alignment = TextAnchor.LowerRight,
                normal = { textColor = new Color(ArtPalette.UiTextPrimary.r, ArtPalette.UiTextPrimary.g, ArtPalette.UiTextPrimary.b, 0.42f) }
            };

            _btnStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 12,
                fixedHeight = 28f,
                normal = { background = _btnNormalTex, textColor = ArtPalette.UiTextPrimary },
                hover = { background = _btnActiveTex, textColor = ArtPalette.UiTextPrimary },
                active = { background = _btnActiveTex, textColor = ArtPalette.UiTextPrimary }
            };

            _btnActiveStyle = new GUIStyle(_btnStyle)
            {
                fontStyle = FontStyle.Bold,
                normal = { background = _btnActiveTex, textColor = ArtPalette.UiTextPrimary }
            };
        }

        private static Texture2D MakeTex(Color col)
        {
            var tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            tex.SetPixel(0, 0, col);
            tex.Apply();
            return tex;
        }

        private void OnGUI()
        {
            var glm = GameLoopManager.Instance;
            if (glm == null) return;

            EnsureStyles();

            // Subtle corner hint when closed so dev always knows the hotkey
            if (!_isOpen)
            {
                GUI.Label(new Rect(Screen.width - 170f, Screen.height - 28f, 156f, 22f), "[F1] Floor Preview", _badgeStyle);
                return;
            }

            float panelW = 310f;
            float panelH = Mathf.Min(Screen.height - 40f, 470f);
            var panelRect = new Rect(18f, 18f, panelW, panelH);

            GUILayout.BeginArea(panelRect, _panelStyle);

            // Title row
            GUILayout.BeginHorizontal();
            GUILayout.Label("IN-GAME FLOOR PREVIEW", _headerStyle);
            if (GUILayout.Button("Close [F1]", _btnStyle, GUILayout.Width(82f)))
                SetOpen(false);
            GUILayout.EndHorizontal();

            // Live status summary
            var cur = glm.CurrentFloor;
            string floorName = cur != null ? $"[{cur.floorDisplayCode}] {cur.floorTitle}" : "None";
            string fogState = glm.FogSystem != null && glm.FogSystem.IsActive
                ? $"ACTIVE ({glm.FogSystem.FloodedCellCount} cells)"
                : "OFF";
            GUILayout.Label($"Floor: {floorName}   |   {_fpsSmooth:F0} FPS", _labelStyle);
            GUILayout.Label($"Phase: {glm.CurrentPhase}   |   Switches: {glm.SwitchedOffCount}/{glm.TotalSwitches}   |   Fog: {fogState}", _labelStyle);

            GUILayout.Space(8f);
            GUILayout.Label("Jump To Floor (keys 0-9 while open):", _labelStyle);

            IReadOnlyList<FloorDefinitionSO> seq = glm.FloorSequence;
            _scroll = GUILayout.BeginScrollView(_scroll, GUILayout.MaxHeight(190f));
            if (seq != null)
            {
                for (int i = 0; i < seq.Count; i++)
                {
                    var def = seq[i];
                    if (def == null) continue;
                    bool isCurrent = i == glm.CurrentFloorIndex;
                    string tag = def.enableFog ? " (Fog)" : (def.isSafeLobby ? " (Safe)" : " (Tutorial)");
                    string caption = $"{i}: [{def.floorDisplayCode}] {def.floorTitle}{tag}";
                    if (GUILayout.Button(caption, isCurrent ? _btnActiveStyle : _btnStyle))
                        JumpTo(i);
                }
            }
            GUILayout.EndScrollView();

            GUILayout.Space(8f);
            GUILayout.BeginHorizontal();
            GUI.enabled = seq != null && glm.CurrentFloorIndex > 0;
            if (GUILayout.Button("< Prev", _btnStyle))
                JumpTo(glm.CurrentFloorIndex - 1);
            GUI.enabled = seq != null && glm.CurrentFloorIndex + 1 < seq.Count;
            if (GUILayout.Button("Next >", _btnStyle))
                JumpTo(glm.CurrentFloorIndex + 1);
            GUI.enabled = true;
            GUILayout.EndHorizontal();

            GUILayout.Space(8f);
            GUILayout.Label("Quick Preview Tools:", _labelStyle);
            if (GUILayout.Button("Reload Current Floor", _btnStyle))
                JumpTo(glm.CurrentFloorIndex);

            if (GUILayout.Button("Trigger Last Switch (Escape / Fog)", _btnStyle))
            {
                glm.TriggerAllSwitchesForPreview();
                SetOpen(false);
            }

            bool flashOn = glm.Flashlight != null && glm.Flashlight.IsOn;
            if (GUILayout.Button(flashOn ? "Flashlight: ON  [Toggle]" : "Flashlight: OFF  [Toggle]", _btnStyle))
                glm.Flashlight?.SetState(!flashOn, silent: false);

            GUILayout.Space(6f);
            GUILayout.Label("Tip: Press [F1] or [`] to resume walking.", _labelStyle);
            GUILayout.EndArea();
        }
    }
}
#endif
