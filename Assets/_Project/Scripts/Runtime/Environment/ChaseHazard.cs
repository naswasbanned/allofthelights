using UnityEngine;

namespace AllOfTheLights
{
    /// <summary>
    /// A piece of furniture that gets in the way during the chase (LobbyChase): it sweeps across the corridor, falls over, or keeps sliding to and fro.
    /// It always shakes and creaks for a moment first, and it always leaves one side free. The scrape is a loop that is as loud and as fast as the furniture is at that moment.
    /// </summary>
    public class ChaseHazard : MonoBehaviour
    {
        public enum Move { Slide, Topple, Sway }

        [SerializeField] private Move move;
        [Tooltip("Starts when the player is this far away, in metres along the way.")]
        [SerializeField] private float ahead = 9.5f;
        [SerializeField] private float warning = 0.32f;
        [Tooltip("Slide, Topple: time it takes. Sway: one full swing.")]
        [SerializeField] private float seconds = 0.9f;
        [Tooltip("Slide: where it ends up, from where it stands. Sway: as far as this to both sides.")]
        [SerializeField] private Vector3 travel;
        [Tooltip("Topple: axis and degrees around this object's own origin, which sits at the foot of the furniture.")]
        [SerializeField] private Vector3 axis = Vector3.right;
        [SerializeField] private float degrees = 88f;
        [Tooltip("scrape: loop while it slides. rattle: it starts to shake. groan: it tips over.")]
        [SerializeField] private AudioClip scrape, rattle, groan, crash;
        [SerializeField] private Collider body;

        private Vector3 _home, _before; private Quaternion _homeTurn;
        private float _t = -1f; private bool _done;
        private AudioSource _slide; private int _ticked; private float _loud;

        public float At { get; set; }                                        // metres along the way, set by LobbyChase
        public bool Moving => _t >= warning && !_done;
        public Vector3 Velocity { get; private set; }
        public float SideOffset => transform.localPosition.x - _home.x + transform.localPosition.z - _home.z;

        public void Remember() { _home = transform.localPosition; _homeTurn = transform.localRotation; _before = transform.position; }

        public void Rewind() { _t = -1f; _done = false; Velocity = Vector3.zero; transform.localPosition = _home; transform.localRotation = _homeTurn; _before = transform.position; }

        /// <summary>Returns true in the frame in which it comes to rest with a crash.</summary>
        public bool Tick(float playerAt, float dt)
        {
            if (_t < 0f)
            {
                if (playerAt < At - ahead || playerAt > At + 3f) return false;
                _t = 0f;
                Play(rattle, 0.9f);
                if (move == Move.Topple) Play(groan, 0.8f);
            }
            if (_done) { Velocity = Vector3.zero; return false; }
            _t += dt;
            bool landed = false;
            if (_t < warning)
            {
                float a = Mathf.Sin(_t * 95f);
                transform.localPosition = _home + new Vector3(a, 0f, Mathf.Cos(_t * 83f)) * 0.012f;
                transform.localRotation = _homeTurn * Quaternion.AngleAxis(a * 0.8f, Vector3.up);
                return false;
            }
            float u = (_t - warning) / Mathf.Max(0.05f, seconds);
            switch (move)
            {
                case Move.Slide:
                    float k = Mathf.Clamp01(u); k = k * k * (3f - 2f * k);
                    transform.localPosition = _home + travel * k;
                    transform.localRotation = _homeTurn * Quaternion.AngleAxis(Mathf.Sin(u * Mathf.PI) * 7f, Vector3.up);
                    landed = u >= 1f;
                    break;
                case Move.Topple:
                    float fall = Mathf.Pow(Mathf.Clamp01(u), 2.3f), rest = u > 1f ? Mathf.Abs(Mathf.Sin((u - 1f) * 9f)) * 0.05f * Mathf.Exp(-(u - 1f) * 6f) : 0f;
                    transform.localPosition = _home;
                    transform.localRotation = _homeTurn * Quaternion.AngleAxis(degrees * (fall - rest), axis);
                    landed = u >= 1f && u - dt / Mathf.Max(0.05f, seconds) < 1f;
                    if (u > 1.9f) _done = true;
                    break;
                default:
                    transform.localPosition = _home + travel * Mathf.Sin(u * Mathf.PI * 2f);
                    transform.localRotation = _homeTurn * Quaternion.AngleAxis(Mathf.Cos(u * Mathf.PI * 2f) * 6f, Vector3.up);
                    if (playerAt > At + 9f) _done = true;
                    break;
            }
            Velocity = (transform.position - _before) / dt; _before = transform.position;
            if (move != Move.Topple) Scrape(landed ? 0f : Velocity.magnitude);
            if (landed) { Play(crash, 1f); if (move == Move.Slide) _done = true; }
            return landed;
        }

        /// <summary>Is the player being hit? "push" says which way.</summary>
        public bool Hits(Vector3 feet, float radius, out Vector3 push)
        {
            push = Vector3.zero;
            if (body == null || !Moving) return false;
            for (int i = 0; i < 3; i++)
            {
                Vector3 p = feet + Vector3.up * (0.35f + 0.6f * i), q = body.ClosestPoint(p);
                if ((q - p).sqrMagnitude > radius * radius) continue;
                Vector3 off = feet - transform.position; off.y = 0f;
                switch (move)
                {
                    case Move.Topple: push = transform.TransformDirection(Vector3.Cross(axis, Vector3.up)); break;
                    case Move.Sway:
                        push = travel * Mathf.Sign(Vector3.Dot(off, travel));          // slid off the nearer end
                        // it bounces back: otherwise it would pin somebody against the wall
                        if (Vector3.Dot(Velocity, off) > 0f) _t = warning + seconds * Mathf.Repeat(0.5f - (_t - warning) / seconds, 1f);
                        break;
                    default:                                                            // swept along and out past the nearer side, never squeezed
                        Vector3 across = Vector3.Cross(Vector3.up, travel).normalized;
                        push = Velocity.normalized * 0.7f + across * Mathf.Sign(Vector3.Dot(off, across));
                        break;
                }
                push.y = 0f;
                if (push.sqrMagnitude < 0.01f) push = p - q;
                push.y = 0f; push.Normalize();
                return true;
            }
            return false;
        }

        private void Scrape(float speed)
        {
            _ticked = Time.frameCount;
            if (_slide == null)
            {
                if (scrape == null) return;
                _slide = gameObject.AddComponent<AudioSource>();
                _slide.clip = scrape; _slide.loop = true; _slide.playOnAwake = false; _slide.spatialBlend = 0.9f; _slide.minDistance = 3.5f; _slide.maxDistance = 45f; _slide.priority = 24;
            }
            float k = Mathf.Clamp01(speed / 2.2f);
            _loud = Mathf.MoveTowards(_loud, speed < 0.05f ? 0f : Mathf.Pow(k, 0.55f), Time.deltaTime * 9f);
            _slide.pitch = Mathf.Lerp(0.80f, 1.06f, k);
            _slide.volume = _loud * GameSettingsManager.SfxVolumeScale;
            if (_loud > 0f && !_slide.isPlaying) { _slide.time = Random.Range(0f, scrape.length * 0.9f); _slide.Play(); }
        }

        // the run is over, or the game is paused: nobody moves it any more
        private void Update()
        {
            if (_slide == null || !_slide.isPlaying || Time.frameCount <= _ticked + 1) return;
            _loud = Mathf.MoveTowards(_loud, 0f, Time.unscaledDeltaTime * 8f);
            _slide.volume = _loud * GameSettingsManager.SfxVolumeScale;
            if (_loud <= 0f) _slide.Stop();
        }

        private void Play(AudioClip clip, float volume)
        {
            if (clip == null) return;
            var go = new GameObject("ChaseHazardSound");
            go.transform.position = transform.position + Vector3.up;
            var s = go.AddComponent<AudioSource>();
            s.clip = clip; s.volume = volume * GameSettingsManager.SfxVolumeScale; s.spatialBlend = 0.9f; s.minDistance = 3.5f; s.maxDistance = 45f; s.priority = 24; s.pitch = Random.Range(0.93f, 1.06f);
            s.Play();
            Destroy(go, clip.length / 0.9f + 0.2f);
        }
    }
}
