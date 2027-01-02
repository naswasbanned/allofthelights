using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace AllOfTheLights.Demos
{
    /// <summary>
    /// Interactive 360-degree Inspector for the Trio: Limbus, Lux, and Nox (Idle + One-Handed Spell Animations).
    /// Uses Unity's New Input System (activeInputHandler = 1).
    /// Controls:
    /// - C or HUD buttons: Switch Character (Limbus / Lux / Nox / All 3 Trio Lineup)
    /// - Left-Click Drag / A-D / Arrow Keys: Orbit 360° around character(s)
    /// - Mouse Scroll / W-S: Zoom in/out (full body -> close-up inspection)
    /// - Right-Click Drag / Q-E: Raise/Lower focus height (feet -> hips -> chest -> head)
    /// - 1: Idle (Armature|Idle_Loop)
    /// - 2: Spell Enter (Armature|Spell_Simple_Enter)
    /// - 3: Spell Idle (Armature|Spell_Simple_Idle_Loop)
    /// - 4: Spell Shoot (Armature|Spell_Simple_Shoot)
    /// - 5: Spell Exit (Armature|Spell_Simple_Exit)
    /// - 6: Full Spell Sequence (Enter -> Spell Idle -> Shoot -> Exit -> Idle)
    /// - T: Replay current clip from frame 0
    /// - Space: Pause / Resume on any frame
    /// - R: Toggle smooth Auto-Turntable 360° spin
    /// - L: Toggle Suit / Porcelain Body
    /// - F: Reset camera view
    /// </summary>
    public class LimbusTestOrbitCamera : MonoBehaviour
    {
        private enum InspectMode
        {
            Idle,
            SpellEnter,
            SpellIdle,
            SpellShoot,
            SpellExit,
            FullSequence
        }

        private enum TrioView
        {
            Limbus,
            Lux,
            Nox,
            AllThree
        }

        [Header("Target")]
        public Transform target;
        public Animator targetAnimator;

        [Header("Trio Characters")]
        public GameObject limbusCharacter;
        public GameObject luxCharacter;
        public GameObject noxCharacter;

        [Header("Orbit Defaults")]
        public float yaw = 18f;
        public float pitch = 6f;
        public float distance = 3.85f;
        public float targetHeight = 1.06f;

        [Header("Auto Spin")]
        public bool autoSpin = false;
        public float autoSpinSpeed = 28f;

        [Header("Playback")]
        public float playbackSpeed = 1.0f;
        public bool repeatOneShots = true;

        private bool _paused = false;
        private int _layerMode = 0; // 0=Full Suit, 1=Clothes Hidden (Porcelain Body)
        private InspectMode _mode = InspectMode.Idle;
        private TrioView _trioView = TrioView.Limbus;
        private string _animLabel = "1: Idle (Loop)";
        private float _oneShotHoldTimer = 0f;
        private float _seqTimer = 0f;
        private int _seqPhase = 0;

        private readonly List<Animator> _activeAnimators = new List<Animator>();
        private readonly List<GameObject> _suitMeshes = new List<GameObject>();

        private void Start()
        {
            if (limbusCharacter == null) limbusCharacter = GameObject.Find("Limbus_Trio");
            if (luxCharacter == null)    luxCharacter    = FindInactiveOrActive("Lux_Trio");
            if (noxCharacter == null)    noxCharacter    = FindInactiveOrActive("Nox_Trio");

            SelectCharacter(TrioView.Limbus);
            SelectMode(InspectMode.Idle);
            ApplyCameraTransform();
        }

        private static GameObject FindInactiveOrActive(string name)
        {
            foreach (var root in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
                if (root.name == name) return root;
            return GameObject.Find(name);
        }

        public void SelectCharacterByName(string who)
        {
            switch (who)
            {
                case "Limbus":   SelectCharacter(TrioView.Limbus); break;
                case "Lux":      SelectCharacter(TrioView.Lux); break;
                case "Nox":      SelectCharacter(TrioView.Nox); break;
                case "AllThree":
                case "Trio":     SelectCharacter(TrioView.AllThree); break;
                default:         SelectCharacter(TrioView.Limbus); break;
            }
        }

        private void SelectCharacter(TrioView view)
        {
            _trioView = view;
            _activeAnimators.Clear();
            _suitMeshes.Clear();

            void ConfigureChar(GameObject go, bool active, Vector3 pos)
            {
                if (go == null) return;
                go.SetActive(active);
                if (!active) return;
                go.transform.position = pos;
                go.transform.rotation = Quaternion.identity;
                var a = go.GetComponent<Animator>();
                if (a != null) _activeAnimators.Add(a);
                foreach (var r in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    string n = r.name;
                    if (n.Contains("TailoredSuit") || n.Contains("ShirtCollarFill") || n.Contains("LapelPin") || n.Contains("Layer4"))
                    {
                        _suitMeshes.Add(r.gameObject);
                        r.gameObject.SetActive(_layerMode == 0);
                    }
                }
            }

            if (view == TrioView.Limbus)
            {
                ConfigureChar(limbusCharacter, true,  Vector3.zero);
                ConfigureChar(luxCharacter,    false, Vector3.zero);
                ConfigureChar(noxCharacter,    false, Vector3.zero);
                if (limbusCharacter != null) target = limbusCharacter.transform;
            }
            else if (view == TrioView.Lux)
            {
                ConfigureChar(limbusCharacter, false, Vector3.zero);
                ConfigureChar(luxCharacter,    true,  Vector3.zero);
                ConfigureChar(noxCharacter,    false, Vector3.zero);
                if (luxCharacter != null) target = luxCharacter.transform;
            }
            else if (view == TrioView.Nox)
            {
                ConfigureChar(limbusCharacter, false, Vector3.zero);
                ConfigureChar(luxCharacter,    false, Vector3.zero);
                ConfigureChar(noxCharacter,    true,  Vector3.zero);
                if (noxCharacter != null) target = noxCharacter.transform;
            }
            else // AllThree lineup!
            {
                ConfigureChar(luxCharacter,    true, new Vector3(-1.35f, 0f, 0f));
                ConfigureChar(limbusCharacter, true, new Vector3( 0.00f, 0f, 0f));
                ConfigureChar(noxCharacter,    true, new Vector3( 1.35f, 0f, 0f));
                if (limbusCharacter != null) target = limbusCharacter.transform;
                if (distance < 4.5f) distance = 5.10f;
            }

            targetAnimator = _activeAnimators.Count > 0 ? _activeAnimators[0] : null;
            SelectMode(_mode);
            ApplyCameraTransform();
        }

        private void CycleCharacter()
        {
            int next = ((int)_trioView + 1) % 4;
            SelectCharacter((TrioView)next);
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            var mouse = Mouse.current;
            var kb = Keyboard.current;

            if (mouse != null)
            {
                Vector2 delta = mouse.delta.ReadValue();
                if (mouse.leftButton.isPressed)
                {
                    autoSpin = false;
                    yaw += delta.x * 0.35f;
                    pitch = Mathf.Clamp(pitch - delta.y * 0.25f, -35f, 65f);
                }
                if (mouse.rightButton.isPressed || mouse.middleButton.isPressed)
                {
                    targetHeight = Mathf.Clamp(targetHeight - delta.y * 0.0035f, 0.15f, 2.05f);
                }
                float scroll = mouse.scroll.ReadValue().y;
                if (Mathf.Abs(scroll) > 0.01f)
                {
                    distance = Mathf.Clamp(distance - scroll * 0.0022f, 0.85f, 8.0f);
                }
            }

            if (kb != null)
            {
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed)  { autoSpin = false; yaw -= 85f * dt; }
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) { autoSpin = false; yaw += 85f * dt; }
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed)    distance = Mathf.Clamp(distance - 2.2f * dt, 0.85f, 8.0f);
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed)  distance = Mathf.Clamp(distance + 2.2f * dt, 0.85f, 8.0f);
                if (kb.qKey.isPressed) targetHeight = Mathf.Clamp(targetHeight - 0.9f * dt, 0.15f, 2.05f);
                if (kb.eKey.isPressed) targetHeight = Mathf.Clamp(targetHeight + 0.9f * dt, 0.15f, 2.05f);

                if (kb.cKey.wasPressedThisFrame) CycleCharacter();
                if (kb.rKey.wasPressedThisFrame) autoSpin = !autoSpin;
                if (kb.spaceKey.wasPressedThisFrame) TogglePause();
                if (kb.tKey.wasPressedThisFrame) ReplayCurrent();
                if (kb.digit1Key.wasPressedThisFrame) SelectMode(InspectMode.Idle);
                if (kb.digit2Key.wasPressedThisFrame) SelectMode(InspectMode.SpellEnter);
                if (kb.digit3Key.wasPressedThisFrame) SelectMode(InspectMode.SpellIdle);
                if (kb.digit4Key.wasPressedThisFrame) SelectMode(InspectMode.SpellShoot);
                if (kb.digit5Key.wasPressedThisFrame) SelectMode(InspectMode.SpellExit);
                if (kb.digit6Key.wasPressedThisFrame) SelectMode(InspectMode.FullSequence);
                if (kb.lKey.wasPressedThisFrame) CycleLayers();
                if (kb.fKey.wasPressedThisFrame) ResetView();
            }

            if (autoSpin)
                yaw += autoSpinSpeed * dt;

            UpdateAnimationPlayback(dt);
            ApplyCameraTransform();
        }

        private void UpdateAnimationPlayback(float dt)
        {
            if (_activeAnimators.Count == 0 || _paused) return;

            if (_mode == InspectMode.FullSequence)
            {
                _seqTimer += dt * playbackSpeed;
                if (_seqPhase == 0 && _seqTimer >= 2.65f)
                {
                    foreach (var a in _activeAnimators) if (a != null) a.SetTrigger("CastShoot");
                    _seqPhase = 1;
                }
                else if (_seqPhase == 1 && _seqTimer >= 3.85f)
                {
                    foreach (var a in _activeAnimators) if (a != null) a.SetBool("IsCasting", false);
                    _seqPhase = 2;
                }
                else if (_seqPhase == 2 && _seqTimer >= 5.70f)
                {
                    StartFullSequence();
                }
                return;
            }

            if (repeatOneShots && (_mode == InspectMode.SpellEnter || _mode == InspectMode.SpellShoot || _mode == InspectMode.SpellExit))
            {
                var lead = _activeAnimators[0];
                if (lead == null) return;
                var st = lead.GetCurrentAnimatorStateInfo(0);
                if (!lead.IsInTransition(0) && st.normalizedTime >= 0.99f)
                {
                    _oneShotHoldTimer += dt;
                    if (_oneShotHoldTimer >= 0.35f)
                    {
                        _oneShotHoldTimer = 0f;
                        PlayStateDirectly(GetStateName(_mode));
                    }
                }
            }
        }

        private string GetStateName(InspectMode m)
        {
            switch (m)
            {
                case InspectMode.Idle:       return "Idle";
                case InspectMode.SpellEnter: return "Spell_Simple_Enter";
                case InspectMode.SpellIdle:  return "Spell_Simple_Idle";
                case InspectMode.SpellShoot: return "Spell_Simple_Shoot";
                case InspectMode.SpellExit:  return "Spell_Simple_Exit";
                default:                     return "Idle";
            }
        }

        public void SelectPresetByName(string preset)
        {
            switch (preset)
            {
                case "Idle":        SelectMode(InspectMode.Idle); break;
                case "SpellEnter":  SelectMode(InspectMode.SpellEnter); break;
                case "SpellIdle":   SelectMode(InspectMode.SpellIdle); break;
                case "SpellShoot":  SelectMode(InspectMode.SpellShoot); break;
                case "SpellExit":   SelectMode(InspectMode.SpellExit); break;
                case "Sequence":    SelectMode(InspectMode.FullSequence); break;
                default:            SelectMode(InspectMode.Idle); break;
            }
        }

        private void SelectMode(InspectMode mode)
        {
            _mode = mode;
            _oneShotHoldTimer = 0f;
            if (_activeAnimators.Count == 0) return;

            foreach (var a in _activeAnimators)
            {
                if (a == null) continue;
                a.ResetTrigger("CastShoot");
                a.speed = _paused ? 0f : playbackSpeed;
            }

            if (mode == InspectMode.FullSequence)
            {
                _animLabel = "Full Spell Sequence";
                StartFullSequence();
                return;
            }

            switch (mode)
            {
                case InspectMode.Idle:       _animLabel = "1: Idle (Loop)"; break;
                case InspectMode.SpellEnter: _animLabel = "2: Spell 1H — Enter"; break;
                case InspectMode.SpellIdle:  _animLabel = "3: Spell 1H — Idle (Loop)"; break;
                case InspectMode.SpellShoot: _animLabel = "4: Spell 1H — Shoot"; break;
                case InspectMode.SpellExit:  _animLabel = "5: Spell 1H — Exit"; break;
            }

            foreach (var a in _activeAnimators)
            {
                if (a == null) continue;
                a.SetBool("InspectHold", true);
                a.SetBool("IsCasting", false);
            }
            PlayStateDirectly(GetStateName(mode));
        }

        private void StartFullSequence()
        {
            _seqTimer = 0f;
            _seqPhase = 0;
            foreach (var a in _activeAnimators)
            {
                if (a == null) continue;
                a.SetBool("InspectHold", false);
                a.ResetTrigger("CastShoot");
                a.Play("Idle", 0, 0f);
                a.SetBool("IsCasting", true);
            }
        }

        private void PlayStateDirectly(string stateName)
        {
            foreach (var a in _activeAnimators)
            {
                if (a == null) continue;
                a.Play(stateName, 0, 0f);
                a.Update(0f);
            }
        }

        private void ReplayCurrent() => SelectMode(_mode);

        private void SetSpeed(float spd)
        {
            playbackSpeed = spd;
            if (!_paused)
                foreach (var a in _activeAnimators) if (a != null) a.speed = playbackSpeed;
        }

        public void SetYawPitchDistanceHeight(float newYaw, float newPitch, float newDistance, float newHeight)
        {
            autoSpin = false;
            yaw = newYaw;
            pitch = newPitch;
            distance = newDistance;
            targetHeight = newHeight;
            ApplyCameraTransform();
        }

        private void ApplyCameraTransform()
        {
            Vector3 pivot = (target != null ? target.position : Vector3.zero) + Vector3.up * targetHeight;
            Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);
            transform.position = pivot + rot * new Vector3(0f, 0f, distance);
            transform.LookAt(pivot);
        }

        private void TogglePause()
        {
            _paused = !_paused;
            foreach (var a in _activeAnimators) if (a != null) a.speed = _paused ? 0f : playbackSpeed;
        }

        private void CycleLayers()
        {
            _layerMode = (_layerMode == 0) ? 1 : 0;
            bool showSuit = (_layerMode == 0);
            foreach (var go in _suitMeshes)
                if (go != null) go.SetActive(showSuit);
        }

        private void ResetView()
        {
            autoSpin = false;
            yaw = 18f;
            pitch = 6f;
            distance = _trioView == TrioView.AllThree ? 5.10f : 3.85f;
            targetHeight = 1.06f;
        }

        private void OnGUI()
        {
            var boxStyle = new GUIStyle(GUI.skin.box) { alignment = TextAnchor.UpperLeft, fontSize = 13 };
            string layerName = _layerMode == 0 ? "Full Tailored Suit" : "Porcelain Body";
            string whoLabel = _trioView == TrioView.AllThree ? "All 3 Trio" : _trioView.ToString();

            GUILayout.BeginArea(new Rect(14, 14, 425, 330), boxStyle);
            GUILayout.Label($"<b>Trio 360° Inspector</b>  [{whoLabel} · {_animLabel}{(_paused ? " — PAUSED" : "")}]");
            GUILayout.Label("• <b>Left-Drag / A,D</b>: Orbit   • <b>Scroll / W,S</b>: Zoom   • <b>C</b>: Switch Trio");
            GUILayout.Label("• <b>Right-Drag / Q,E</b>: Height   • <b>Space</b>: Pause   • <b>T</b>: Replay");
            GUILayout.Label($"• <b>Layer:</b> {layerName}   • <b>Speed:</b> {playbackSpeed:0.##}x");
            GUILayout.Space(5);

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Limbus"))      { SelectCharacter(TrioView.Limbus); distance = 3.85f; }
            if (GUILayout.Button("Lux"))         { SelectCharacter(TrioView.Lux);    distance = 3.85f; }
            if (GUILayout.Button("Nox"))         { SelectCharacter(TrioView.Nox);    distance = 3.85f; }
            if (GUILayout.Button("All 3 Trio"))  { SelectCharacter(TrioView.AllThree); distance = 5.10f; }
            GUILayout.EndHorizontal();

            GUILayout.Space(4);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("1: Idle"))        SelectMode(InspectMode.Idle);
            if (GUILayout.Button("2: Spell Enter")) SelectMode(InspectMode.SpellEnter);
            if (GUILayout.Button("3: Spell Idle"))  SelectMode(InspectMode.SpellIdle);
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("4: Spell Shoot"))   SelectMode(InspectMode.SpellShoot);
            if (GUILayout.Button("5: Spell Exit"))    SelectMode(InspectMode.SpellExit);
            if (GUILayout.Button("6: Full Sequence")) SelectMode(InspectMode.FullSequence);
            GUILayout.EndHorizontal();

            GUILayout.Space(4);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("0.25x")) SetSpeed(0.25f);
            if (GUILayout.Button("0.5x"))  SetSpeed(0.5f);
            if (GUILayout.Button("1.0x"))  SetSpeed(1.0f);
            if (GUILayout.Button(repeatOneShots ? "Repeat 1-Shot: ON" : "Repeat 1-Shot: OFF")) repeatOneShots = !repeatOneShots;
            if (GUILayout.Button("Replay (T)")) ReplayCurrent();
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            if (GUILayout.Button(autoSpin ? "Stop 360° Spin (R)" : "Auto 360° Spin (R)")) autoSpin = !autoSpin;
            if (GUILayout.Button(_paused ? "Resume (Space)" : "Pause (Space)")) TogglePause();
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Toggle Suit (L)")) CycleLayers();
            if (GUILayout.Button("Focus Neck/Tie")) SetYawPitchDistanceHeight(38f, 6f, 0.90f, 1.72f);
            if (GUILayout.Button("Focus Waist")) SetYawPitchDistanceHeight(14f, 4f, 1.55f, 0.98f);
            if (GUILayout.Button("Reset (F)")) ResetView();
            GUILayout.EndHorizontal();

            GUILayout.EndArea();
        }
    }
}
