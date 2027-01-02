using UnityEngine;

namespace AllOfTheLights
{
    /// <summary>
    /// What is left of the thing at the end of Act 2 (LobbyChase): its forearm, torn off by the climbing lift. It rides along on the cabin floor.
    /// It never moves while anybody can see it. On the next floor, while the player is away, it turns over and gets up on its fingers below the buttons. One floor later it is gone, and only the scratches to the doors are left.
    /// ElevatorController asks for the right state on every floor (KeepFor), so a loaded game shows it too.
    /// </summary>
    public class LiftArm : MonoBehaviour
    {
        private const string Prefab = "Act2/LiftArm";
        private const float Away = 7f;

        [SerializeField] private ChaseHand hand;
        [Tooltip("Splinters next to the place where it fell.")]
        [SerializeField] private GameObject splinters;
        [SerializeField] private GameObject scratches;
        [SerializeField] private AudioClip fall;

        private enum State { Falling, Lying, Standing, Gone }
        private State _state;
        private bool _changes;
        private float _t, _twitch = -1f;
        private Vector3 _from; private Quaternion _fromTurn;
        private ElevatorController _lift;

        public string Now => _state.ToString();

        // in the lift's space: doors at x = 1.4, buttons at (1.16, 1.5, -1.26)
        private static readonly Vector3 LyingAt = new Vector3(0.62f, 0.052f, 0.16f), StandingAt = new Vector3(0.86f, 0.205f, -1.02f);
        private static Quaternion LyingTurn => PalmUp(new Vector3(-0.80f, 0f, -0.60f));
        private static Quaternion StandingTurn => PalmDown(new Vector3(0.86f, 0f, -0.50f)) * Quaternion.Euler(0f, 0f, 13f);

        // the hand points along its own -X and closes along +Z
        private static Quaternion PalmUp(Vector3 fingers) => Quaternion.LookRotation(Vector3.up, Vector3.Cross(Vector3.up, -fingers.normalized));
        private static Quaternion PalmDown(Vector3 fingers) => Quaternion.LookRotation(Vector3.down, Vector3.Cross(Vector3.down, -fingers.normalized));

        private static LiftArm On(ElevatorController lift)
        {
            var arm = lift.GetComponentInChildren<LiftArm>(true);
            if (arm != null) return arm;
            var prefab = Resources.Load<GameObject>(Prefab);
            if (prefab == null) { Debug.LogWarning($"[LiftArm] Resources/{Prefab} is missing."); return null; }
            arm = Instantiate(prefab, lift.transform, false).GetComponent<LiftArm>();
            arm.name = "LiftArm"; arm._lift = lift;
            return arm;
        }

        /// <summary>It has just been torn off, at this place, and falls.</summary>
        public static LiftArm Drop(ElevatorController lift, Vector3 at, Quaternion turn)
        {
            var arm = On(lift);
            if (arm == null) return null;
            arm.Set(State.Falling, false);
            arm.hand.transform.SetPositionAndRotation(at, turn);
            arm._from = arm.hand.transform.localPosition; arm._fromTurn = arm.hand.transform.localRotation;
            return arm;
        }

        /// <summary>Called for every floor.</summary>
        public static void KeepFor(ElevatorController lift, int floorIndex)
        {
            var game = GameLoopManager.Instance;
            if (lift == null || game == null || game.FloorSequence == null || floorIndex < 0) return;
            int first = -1, last = -1;
            for (int i = 0; i < game.FloorSequence.Count; i++)
            {
                var f = game.FloorSequence[i];
                if (f == null) continue;
                if (f.floorId == "lobby_return") first = i + 1;
                if (f.floorId == "floor_19") last = i;                       // the lift does not survive that one
            }
            if (first < 1 || floorIndex < first || floorIndex > last)
            {
                var old = lift.GetComponentInChildren<LiftArm>(true);
                if (old != null) { old.transform.SetParent(null); Destroy(old.gameObject); }
                return;
            }
            var arm = On(lift);
            if (arm == null) return;
            arm.Set(floorIndex == first ? State.Lying : floorIndex == first + 1 ? State.Standing : State.Gone, floorIndex <= first + 1);
        }

        private void Set(State state, bool changes)
        {
            _state = state; _changes = changes; _t = 0f; _twitch = -1f;
            hand.gameObject.SetActive(state != State.Gone);
            splinters.SetActive(state != State.Falling);
            scratches.SetActive(state == State.Gone);
            if (state == State.Lying) Lie();
            if (state != State.Standing) return;
            hand.transform.localPosition = StandingAt; hand.transform.localRotation = StandingTurn;
            hand.Still(new[] { 50f, 47f, 49f, 54f }, new[] { 30f, 34f, 31f, 26f }, 34f);
        }

        private void Lie(float closed = 0f)
        {
            hand.transform.localPosition = LyingAt; hand.transform.localRotation = LyingTurn;
            hand.Still(new[] { 40f + 22f * closed, 52f + 18f * closed, 60f + 14f * closed, 66f + 12f * closed }, new[] { 30f + 26f * closed, 38f + 22f * closed, 42f + 20f * closed, 46f + 18f * closed }, 20f + 20f * closed);
        }

        /// <summary>The fingers close once, one after the other.</summary>
        public void Twitch() { if (_state == State.Lying) _twitch = 0f; }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (_state == State.Falling)
            {
                _t += dt;
                const float Down = 0.30f;
                float u = Mathf.Clamp01(_t / Down), bounce = _t < Down ? 0f : Mathf.Abs(Mathf.Sin((_t - Down) * 17f)) * 0.055f * Mathf.Exp(-(_t - Down) * 9f);
                Vector3 at = Vector3.Lerp(_from, LyingAt, u); at.y = Mathf.Lerp(_from.y, LyingAt.y, u * u) + bounce;
                Lie();
                hand.transform.localPosition = at; hand.transform.localRotation = Quaternion.Slerp(_fromTurn, LyingTurn, u) * Quaternion.Euler(0f, 0f, 60f * bounce / 0.055f * 0.2f);
                if (_t - dt < Down && _t >= Down) { splinters.SetActive(true); Sound(0.9f, 1f); }
                if (_t > Down + 0.7f) { _state = State.Lying; Lie(); }
                return;
            }
            if (_twitch >= 0f)
            {
                float was = _twitch; _twitch += dt;
                float[] k = new float[4];
                for (int i = 0; i < 4; i++)
                {
                    float start = (3 - i) * 0.13f;                           // little finger first
                    k[i] = Mathf.SmoothStep(0f, 1f, (_twitch - start) / 0.09f);
                    if (was < start + 0.06f && _twitch >= start + 0.06f) hand.Tap(0.55f, 0.9f + 0.06f * i);
                }
                hand.Still(new[] { 40f + 30f * k[0], 52f + 24f * k[1], 60f + 18f * k[2], 66f + 14f * k[3] }, new[] { 30f + 30f * k[0], 38f + 26f * k[1], 42f + 22f * k[2], 46f + 20f * k[3] }, 20f + 24f * k[0]);
                if (_twitch > 0.8f) _twitch = -1f;
            }
            if (!_changes || _lift == null) return;
            var game = GameLoopManager.Instance;
            if (game == null || game.Player == null || game.CurrentPhase == FloorPhase.Riding) return;
            Transform cam = game.Player.PlayerCamera.transform;
            Vector3 to = _lift.transform.position + Vector3.up - cam.position;
            if (to.magnitude < Away || Vector3.Dot(cam.forward, to.normalized) > 0.1f) return;
            Set(_state == State.Lying ? State.Standing : State.Gone, false);
        }

        private void Sound(float volume, float pitch)
        {
            if (fall == null) return;
            var go = new GameObject("LiftArmSound"); go.transform.position = hand.transform.position;
            var s = go.AddComponent<AudioSource>(); s.clip = fall; s.volume = volume * GameSettingsManager.SfxVolumeScale; s.pitch = pitch; s.spatialBlend = 0.4f; s.minDistance = 2f; s.bypassReverbZones = true; s.Play();
            Destroy(go, fall.length + 0.2f);
        }
    }
}
