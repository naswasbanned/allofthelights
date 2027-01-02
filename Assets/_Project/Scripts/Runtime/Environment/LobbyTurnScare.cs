using System.Collections.Generic;
using UnityEngine;

namespace AllOfTheLights
{
    /// <summary>
    /// Jumpscare at the end of Act 2 (Lobby?). When the exit has turned to brick the power fails: about a second of real darkness and silence, with nothing in front of the player.
    /// The figure is only there once the player turns around, at eye level, right in their face. It is gone after half a second and the lift opens.
    /// Whoever keeps staring at the bricks hears steps coming closer from behind; the lift never stays locked, and the figure still waits for the turn.
    /// Floor9BrickLobbyTwist starts it, reads Power for its lamps and unlocks the lift when Released is true.
    /// </summary>
    public class LobbyTurnScare : MonoBehaviour
    {
        [SerializeField] private float darkSeconds = 1.05f;
        [Tooltip("Same length as the scream in scareClip, which stops dead when the figure disappears.")]
        [SerializeField] private float faceSeconds = 0.72f;
        [Tooltip("Measured to the feet; the pose leans back, so the face is about 0.12 m further away.")]
        [SerializeField] private float startDistance = 1.15f, faceDistance = 0.30f;
        [Tooltip("Height of the figure's eyes above its feet, unscaled.")]
        [SerializeField] private float eyeHeight = 1.47f;
        [SerializeField] private float releaseWithoutTurnAfter = 8f;
        [Header("Sound")]
        [Tooltip("Scream, impact and neck crack in one, followed by ringing ears and two heartbeats. Played straight into the ears, not from a spot in the room.")]
        [SerializeField] private AudioClip scareClip;
        [Range(0f, 1f)] [SerializeField] private float scareVolume = 0.85f;
        [Tooltip("One breath right behind the player while it is dark.")]
        [SerializeField] private AudioClip breathClip;
        [Range(0f, 1f)] [SerializeField] private float breathVolume = 0.32f;

        private enum Step { Idle, Dark, Armed, Face, Black, Return, Done }
        private Step _step = Step.Idle;
        private float _t, _sinceDark, _nextLure, _lastYaw, _yawSpeed, _faceYaw;
        private int _lure;
        private bool _torchWasOn, _cracked, _breathed;
        private Transform _figure;
        private Light[] _torchLamps;
        private LobbyChase _chase;
        private bool _again;
        private System.Action _vanished;
        private readonly List<AudioSource> _muted = new List<AudioSource>();

        /// <summary>0 = power cut, 1 = lamps as usual.</summary>
        public float Power { get; private set; } = 1f;
        public bool Started => _step != Step.Idle;
        public bool Released { get; private set; }
        public string State => _step.ToString();

        public void Begin(GameObject figure)
        {
            if (_step != Step.Idle) return;
            var game = GameLoopManager.Instance;
            _figure = figure != null ? figure.transform : null;
            if (_figure == null || game == null || game.Player == null || game.Player.PlayerCamera == null) { _step = Step.Done; Released = true; return; }

            Vector3 lamp = game.Player.transform.position + Vector3.up * 2.9f;
            Silence();
            ProceduralAudioBank.PlayWeepingFreezeLock(lamp, 0.85f);          // the breaker, then nothing
            _torchWasOn = game.Flashlight != null && game.Flashlight.IsOn;
            if (_torchWasOn) game.Flashlight.SetState(false, silent: true);
            Power = 0f;
            _lastYaw = game.Player.PlayerCamera.transform.eulerAngles.y;
            _nextLure = 3.2f;
            Go(Step.Dark);
        }

        /// <summary>The same face once more, when the chase has caught the player. "vanished" is called when it disappears, in the dark.</summary>
        public void FaceAgain(System.Action vanished)
        {
            var game = GameLoopManager.Instance;
            _again = true; _vanished = vanished; _torchWasOn = false; _cracked = false;
            Appear(game, game.Player.PlayerCamera.transform);
        }

        private void Go(Step next) { _step = next; _t = 0f; }

        private void LateUpdate()
        {
            if (_step == Step.Idle || _step == Step.Done) return;
            var game = GameLoopManager.Instance;
            if (game == null || game.Player == null || game.Player.PlayerCamera == null) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;                                            // paused
            _t += dt; _sinceDark += dt;

            Transform cam = game.Player.PlayerCamera.transform;
            float yaw = cam.eulerAngles.y;
            _yawSpeed = Mathf.Lerp(_yawSpeed, Mathf.DeltaAngle(_lastYaw, yaw) / dt, 0.5f);
            _lastYaw = yaw;

            switch (_step)
            {
                case Step.Dark:
                    if (_t >= darkSeconds) Go(Step.Armed);
                    break;

                case Step.Armed:
                    if (LiftIsSafe(game)) { Finish(); break; }
                    float pitch = Mathf.DeltaAngle(0f, cam.eulerAngles.x);
                    float east = Mathf.Sin(yaw * Mathf.Deg2Rad);             // 1 = facing the bricks (+X), -1 = facing the lift
                    bool turned = east < -0.55f || (east < 0.2f && Mathf.Abs(_yawSpeed) < 160f);     // wait for a quick turn to come round
                    if (turned && Mathf.Abs(pitch) < 42f) { Appear(game, cam); break; }
                    if (!_breathed && _sinceDark >= 1.5f) { _breathed = true; Breathe(cam); }
                    if (_sinceDark >= _nextLure) Lure(cam);
                    if (_sinceDark >= releaseWithoutTurnAfter) { Unmute(); Released = true; Power = Mathf.MoveTowards(Power, 0.45f, dt * 0.6f); }
                    break;

                case Step.Face:
                    Hold(cam);
                    DimTorch(game);
                    if (scareClip == null && !_cracked && _t > 0.24f) { _cracked = true; ProceduralAudioBank.PlayNeckSnapCrack(cam.position, 0.9f); }
                    if (_t >= faceSeconds)
                    {
                        _figure.gameObject.SetActive(false);
                        game.Flashlight?.SetState(false, silent: true);
                        Go(Step.Black);
                        if (_again) { var done = _vanished; _vanished = null; done?.Invoke(); }
                        else { _chase = GetComponent<LobbyChase>(); if (_chase != null) _chase.Stretch(this, _figure); }     // nobody sees the hall grow
                    }
                    break;

                case Step.Black:
                    if (_t < 0.45f) break;
                    if (_again) { Unmute(); Power = 1f; Go(Step.Done); break; }
                    if (_torchWasOn && game.Flashlight != null && !game.Flashlight.IsOn) game.Flashlight.SetState(true, silent: true);
                    Unmute();
                    if (Released) FindFirstObjectByType<ElevatorController>()?.SetThroughWallHighlight(true);
                    Released = true;
                    Go(Step.Return);
                    break;

                case Step.Return:                                            // the lamps struggle back
                    float u = Mathf.Clamp01(_t / (_chase != null && _chase.Running ? 0.75f : 1.6f));     // quicker when the long hall has to be seen
                    Power = u >= 1f ? 1f : u * Mathf.Lerp(0.35f + 0.65f * Mathf.PerlinNoise(_t * 7f, 3.1f), 1f, u);
                    if (u >= 1f) Finish();
                    break;
            }
        }

        private void Appear(GameLoopManager game, Transform cam)
        {
            Go(Step.Face);
            Power = 0f;
            Silence();
            FindFirstObjectByType<ElevatorController>()?.SetThroughWallHighlight(false);     // its outline would shine through the figure
            _faceYaw = cam.eulerAngles.y + Mathf.Clamp(_yawSpeed * 0.05f, -20f, 20f);     // a little ahead of the turn: the player swings into it
            _figure.gameObject.SetActive(true);
            foreach (var own in _figure.GetComponentsInChildren<Collider>(true))         // only there so that the torch dims at close range
                foreach (var body in game.Player.GetComponentsInChildren<Collider>(true)) Physics.IgnoreCollision(own, body);
            Hold(cam);
            game.Flashlight?.SetState(true, silent: true);                   // the only light on its face
            game.Flashlight?.SnapToFollowTargetNow();
            _torchLamps = game.Flashlight != null ? game.Flashlight.GetComponentsInChildren<Light>() : new Light[0];
            game.Player.PlayJumpscareJolt();
            if (scareClip != null) Play(scareClip, scareVolume, cam.position, flat: true);
            else { ProceduralAudioBank.PlayJumpscareSting(cam.position, 1f); ProceduralAudioBank.PlayDoorImpactCrash(cam.position, 0.9f); }
        }

        // Lunges from arm's length to nose to nose and stays in view, whatever the player does with the mouse
        private void Hold(Transform cam)
        {
            float lunge = 1f - Mathf.Pow(1f - Mathf.Clamp01(_t / 0.10f), 3f);
            float off = Mathf.DeltaAngle(cam.eulerAngles.y, _faceYaw) * Mathf.Exp(-Time.deltaTime * 14f);
            _faceYaw = cam.eulerAngles.y + Mathf.Clamp(off, -13f, 13f);      // never leaves the view, however fast the mouse
            Vector3 ahead = Quaternion.Euler(0f, _faceYaw, 0f) * Vector3.forward;
            float shake = Mathf.Clamp01(_t / 0.1f), snap = _t > 0.24f ? 1f - Mathf.Pow(1f - Mathf.Clamp01((_t - 0.24f) / 0.06f), 2f) : 0f;
            float s = _figure.localScale.y;
            Vector3 at = cam.position + ahead * Mathf.Lerp(startDistance, faceDistance, lunge);
            at.y = cam.position.y - eyeHeight * s + Mathf.Sin(_t * 71f) * 0.012f * shake;
            at += Vector3.Cross(Vector3.up, ahead) * (Mathf.Sin(_t * 93f) * 0.014f * shake);
            // the head jerks to one side: rolled around its own eyes, not around the feet
            Quaternion turn = Quaternion.LookRotation(-ahead, Vector3.up) * Quaternion.Euler(0f, 0f, Mathf.Lerp(-3f, 17f, snap));
            Vector3 eyes = at + Vector3.up * (eyeHeight * s);
            _figure.SetPositionAndRotation(eyes - turn * Vector3.up * (eyeHeight * s), turn);
        }

        // At this distance the full beam burns the face out to plain white and the black half disappears. FlashlightController sets the intensity anew every frame.
        private void DimTorch(GameLoopManager game)
        {
            if (game.Flashlight == null || !game.Flashlight.IsOn) return;
            float k = Mathf.Lerp(0.7f, 0.05f, Mathf.Clamp01(_t / 0.08f));
            foreach (var lamp in _torchLamps) if (lamp != null) lamp.intensity *= k;
        }

        private void Breathe(Transform cam)
        {
            if (breathClip != null) Play(breathClip, breathVolume, cam.position - cam.forward * 0.35f + cam.right * 0.18f, flat: false);
        }

        private static void Play(AudioClip clip, float volume, Vector3 at, bool flat)
        {
            var go = new GameObject("ScareSound");
            go.transform.position = at;
            var s = go.AddComponent<AudioSource>();
            s.clip = clip; s.volume = volume * GameSettingsManager.SfxVolumeScale; s.priority = 0;
            s.spatialBlend = flat ? 0f : 1f; s.minDistance = 0.4f; s.bypassReverbZones = true;     // at the ear: no room around it
            s.Play();
            Destroy(go, clip.length + 0.2f);
        }

        private void Lure(Transform cam)
        {
            Vector3 behind = -cam.forward; behind.y = 0f; behind.Normalize();
            Vector3 from = cam.position + behind * Mathf.Max(1.1f, 4.2f - _lure * 1.1f) + Vector3.down * 1.4f;
            ProceduralAudioBank.PlayFootstep(from, Mathf.Min(0.34f, 0.12f + _lure * 0.045f), 0.72f);
            _lure++;
            _nextLure = _sinceDark + (_lure % 2 == 1 ? 0.55f : 1.3f);
        }

        private static bool LiftIsSafe(GameLoopManager game)
        {
            var lift = FindFirstObjectByType<ElevatorController>();
            return lift != null && lift.IsInsideSafeZone(game.Player.transform.position);
        }

        // Hum, room tone and leftovers of earlier sounds stop dead. Voice recordings keep playing.
        private void Silence()
        {
            foreach (var s in FindObjectsByType<AudioSource>(FindObjectsSortMode.None))
                if (!s.mute && (s.loop || s.gameObject.name.StartsWith("SFX_"))) { s.mute = true; _muted.Add(s); }
        }

        private void Unmute()
        {
            foreach (var s in _muted) if (s != null) s.mute = false;
            _muted.Clear();
        }

        private void Finish()
        {
            Unmute();
            if (_figure != null && _step != Step.Return) _figure.gameObject.SetActive(false);      // by now it may already be running
            Power = 1f; Released = true;
            Go(Step.Done);
        }

        private void OnDisable()
        {
            Unmute();
            if (_step == Step.Face) GameLoopManager.Instance?.Flashlight?.SetState(_torchWasOn, silent: true);
        }
    }
}
