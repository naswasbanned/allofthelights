using System.Collections.Generic;
using UnityEngine;

namespace AllOfTheLights
{
    /// <summary>
    /// Four jointed mannequin fingers and a thumb. They snap shut on the player at the lift doors (LobbyChase); torn off, the same hand lies in the cabin (LiftArm).
    /// Origin: where the fingers bend. -X is where they point, +Z is where they close to.
    /// </summary>
    public class ChaseHand : MonoBehaviour
    {
        [Tooltip("One per finger, slides in from outside.")]
        [SerializeField] private List<Transform> fingers = new List<Transform>();
        [Tooltip("Second and third joint of each finger.")]
        [SerializeField] private List<Transform> knuckles = new List<Transform>(), tips = new List<Transform>();
        [SerializeField] private Transform thumb;
        [SerializeField] private AudioClip tap;
        [SerializeField] private float reach = 0.24f, between = 0.10f;
        [Tooltip("Where the arm ends, in the hand's own space.")]
        [SerializeField] private Vector3 wrist = new Vector3(0.20f, 0f, 0.03f);

        private readonly List<Vector3> _rest = new List<Vector3>();
        private float _t; private int _landed; private bool _grab;

        public Vector3 Wrist => transform.TransformPoint(wrist);
        public int Fingers => fingers.Count;

        /// <summary>grab: all fingers at once and wide open first, without sliding in from behind a door.</summary>
        public void Show(bool on, bool grab = false)
        {
            if (_rest.Count == 0) foreach (var f in fingers) _rest.Add(f.localPosition);
            _t = 0f; _landed = 0; _grab = grab; gameObject.SetActive(on);
            if (on) Pose(0f);
        }

        /// <summary>A fixed pose: second and third joint of every finger, and the thumb, in degrees.</summary>
        public void Still(float[] second, float[] third, float thumbTurn)
        {
            for (int i = 0; i < fingers.Count; i++) { knuckles[i].localRotation = Quaternion.Euler(0f, second[i], 0f); tips[i].localRotation = Quaternion.Euler(0f, third[i], 0f); }
            if (thumb != null) thumb.localRotation = Quaternion.Euler(0f, thumbTurn, -30f);
        }

        public void Tap(float volume, float pitch)
        {
            if (tap == null) return;
            var go = new GameObject("FingerTap"); go.transform.position = transform.position;
            var s = go.AddComponent<AudioSource>(); s.clip = tap; s.volume = volume * GameSettingsManager.SfxVolumeScale; s.spatialBlend = 0.5f; s.minDistance = 2f; s.bypassReverbZones = true; s.pitch = pitch; s.Play();
            Destroy(go, 0.6f);
        }

        /// <summary>strain 0..1: the fingers dig in and tremble.</summary>
        public void Tick(float dt, float strain) { _t += dt; Pose(strain); }

        private void Pose(float strain)
        {
            for (int i = 0; i < fingers.Count; i++)
            {
                int order = fingers.Count - 1 - i;                          // little finger first
                float t = _grab ? _t : _t - order * between;
                float inside = _grab ? 1f : Mathf.SmoothStep(0f, 1f, t / 0.13f), curl = Mathf.Clamp01((t - (_grab ? 0.16f : 0.10f)) / 0.07f); curl *= curl;
                fingers[i].localPosition = _rest[i] + Vector3.right * (reach * (1f - inside));
                float shiver = strain * Mathf.Sin(Time.time * (61f + 7f * i) + i) * 2.2f, bend = curl, spread = _grab ? -26f : -4f;
                knuckles[i].localRotation = Quaternion.Euler(0f, Mathf.Lerp(spread, _grab ? 78f : 90f, bend) + shiver, 0f);
                tips[i].localRotation = Quaternion.Euler(0f, Mathf.Lerp(_grab ? 22f : -6f, (_grab ? 46f : 16f) + 12f * strain, bend), 0f);
                // the thumb closes from the other side and is the last to let go
                if (i == 0 && thumb != null) thumb.localRotation = Quaternion.Euler(0f, Mathf.Lerp(-8f, _grab ? 52f : 24f, bend), Mathf.Lerp(-52f, _grab ? -14f : -38f, bend));
                if (curl < 1f || _landed > order || (_grab && _landed > 0)) continue;
                if (!_grab && _landed != order) continue;
                _landed++;
                Tap(0.8f, 0.92f + 0.05f * order);
            }
        }
    }
}
