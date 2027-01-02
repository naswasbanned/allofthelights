using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace AllOfTheLights
{
    /// <summary>
    /// The run back to the lift at the end of Act 2. While it is dark after the jumpscare (LobbyTurnScare) the west wall of the Lobby? is swapped for a lobby that
    /// goes on and on, each copy a little more wrong, and the lift is moved to its end. Bricks close the straight way in front of the player: round the corner, past the doors, then a last stretch in the dark.
    /// One rule for everything that stands there: it only ever moves while the lights are out or nobody is looking.
    /// The lamps die one after another from behind, and the mannequin is a little closer each time. Sprinting is always enough, walking is not. Caught: the face again, and the run starts over (not the floor).
    /// Furniture gets in the way: some of it sweeps across, some falls over (ChaseHazard). Being hit costs time, not the run.
    /// In the lift it is right behind, as fast as before. The doors close, and it gets both hands between them. The button makes the motor push, it forces them open again: whoever does not press has it in the cabin, and the run starts over.
    /// With the doors nearly shut on its fingers everything goes quiet. Then one hand lets go of the door and pulls the player up to its face. Nothing helps against that, until the lift starts to climb: the figure stays on its floor,
    /// its arm does not fit through the doors any more and breaks off. The doors shut, and the arm rides along (LiftArm).
    /// The lift itself goes back to its usual place when the next floor loads (ElevatorController.ConfigureRelocationForFloor).
    /// </summary>
    public class LobbyChase : MonoBehaviour
    {
        [Header("Built by Act2FloorBuilder.AddLobbyChase")]
        [SerializeField] private GameObject corridor;
        [SerializeField] private List<GameObject> hiddenByCorridor = new List<GameObject>();
        [Tooltip("Middle of the way, from the bricked-up exit to the lift.")]
        [SerializeField] private List<Vector3> way = new List<Vector3>();
        [SerializeField] private Vector3 liftSpot;
        [SerializeField] private List<Light> lamps = new List<Light>();
        [SerializeField] private List<Renderer> fixtures = new List<Renderer>();
        [Tooltip("Metres along the way for each lamp. -1: bait behind the bricks.")]
        [SerializeField] private List<float> lampAt = new List<float>();
        [SerializeField] private GameObject doorBlocker;
        [Tooltip("Dying lamplight on the figure, so that a look back always shows it.")]
        [SerializeField] private Light figureLight;
        [Tooltip("Red emergency lights, the only ones in the last stretch.")]
        [SerializeField] private List<Light> emergencyLights = new List<Light>();
        [SerializeField] private List<Renderer> emergencyLenses = new List<Renderer>();
        [Tooltip("Rows of bricks in their closed position. They shoot in from both sides.")]
        [SerializeField] private List<Transform> brickRows = new List<Transform>();
        [SerializeField] private GameObject brickBlocker;
        [SerializeField] private Transform fallingLamp;
        [SerializeField] private int fallingLampIndex = -1;
        [Tooltip("Mannequins along the way. They turn to the player when a lamp blinks or nobody is looking.")]
        [SerializeField] private List<Transform> watchers = new List<Transform>();
        [Tooltip("Locked doors that are shaken from the other side.")]
        [SerializeField] private List<Transform> shakenDoors = new List<Transform>();

        [SerializeField] private List<ChaseHazard> hazards = new List<ChaseHazard>();
        [Tooltip("hand: holds the far door, then the player. doorHand: holds the door next to the buttons.")]
        [SerializeField] private ChaseHand hand, doorHand;
        [SerializeField] private ChaseGrabber grabber;
        [SerializeField] private Font promptFont;

        [Header("Tuning")]
        [Tooltip("Its normal speed. The player walks 3.5 and sprints 6.3.")]
        [SerializeField] private float speed = 5.2f;
        [Tooltip("It never falls back further than this (metres).")]
        [SerializeField] private float longestGap = 8f;
        [Tooltip("It never gets closer than this to somebody who keeps sprinting.")]
        [SerializeField] private float closestGap = 3.2f;
        [SerializeField] private float headStart = 1.5f;
        [Tooltip("The bricks start closing when the player is this far from them.")]
        [SerializeField] private float bricksAhead = 10.5f;

        [Tooltip("How far one press of the button drives the doors together while it holds them (1 = shut).")]
        [SerializeField] private float perPress = 0.060f;
        [Tooltip("How fast it forces them open again, per second.")]
        [SerializeField] private float force = 0.080f;

        [Header("Sound")]
        [SerializeField] private AudioClip chaseLoop;
        [SerializeField] private AudioClip lampPop;
        [SerializeField] private AudioClip doorShut;
        [SerializeField] private AudioClip brickSlam;
        [SerializeField] private AudioClip lampCrash;
        [SerializeField] private AudioClip doorBang;
        [SerializeField] private AudioClip tugLoop;
        [SerializeField] private AudioClip bump;
        [Tooltip("Runs only while the doors move, so that the silence afterwards is one.")]
        [SerializeField] private AudioClip doorSlide;
        [SerializeField] private AudioClip doorStall;
        [SerializeField] private AudioClip armSnap;
        [Range(0f, 1f)] [SerializeField] private float loopVolume = 0.62f;
        [Range(0f, 1f)] [SerializeField] private float bangVolume = 0.8f;

        private enum Step { Idle, Ready, Run, Caught, Closing, Silence, Pulled, Torn, Hush, Done }
        private Step _step = Step.Idle;

        private const float StartX = 1.5f, LaneZ = -6f, CatchDistance = 1.05f, WinkReach = 5.5f, FallTime = 0.42f;

        private LobbyTurnScare _scare;
        private ElevatorController _lift;
        private LiftArm _arm;
        private Transform _figure;
        private GameObject _lunge, _walk, _still;
        private AudioSource _loop;
        private Vector3 _figureAt;
        private float _glow, _cone, _inner; private Vector3 _size;
        private float _t, _monster, _shown, _nextMove, _blink, _playerSpeed, _lastRan, _ran, _at, _doors, _seen, _cabin, _dark, _wink, _winkAt, _bricks = -1f, _fall = -1f, _boost, _nextCode;
        private int _pose, _caught;
        private bool _finalDark, _shut;
        private float _mercy, _stumble, _near, _rush, _flicker, _sincePress, _want, _heldFor, _bite, _drop, _fromYaw, _fromPitch, _fromDoors; private int _presses; private bool _queued, _held, _twitched, _free; private Vector3 _fromAt, _handFrom; private Quaternion _handTurn;
        private AudioSource _strain, _motor, _slide; private InputAction _tap; private ChaseHoldPrompt _prompt; private PlayerInteractor _interactor; private ElevatorButton _button; private ElevatorButtonState _buttonWas;
        private readonly List<float> _base = new List<float>(), _lengths = new List<float>(), _red = new List<float>(), _trailAt = new List<float>();
        private readonly List<Vector3> _trail = new List<Vector3>(), _rowAt = new List<Vector3>();      // the player's own steps: it follows them round every corner and every desk
        private readonly HashSet<int> _popped = new HashSet<int>(), _winked = new HashSet<int>(), _shaken = new HashSet<int>();
        private readonly List<float> _watcherAt = new List<float>(), _doorShake = new List<float>();
        private readonly List<Quaternion> _watcherTurn = new List<Quaternion>();
        private Vector3 _fallFrom; private Quaternion _fallTurn;
        private MaterialPropertyBlock _mpb;

        public string State => _step.ToString();
        public bool Running => _step != Step.Idle && _step != Step.Done;
        public float Gap => _ran - _monster;
        public int TimesCaught => _caught;
        public float Seconds { get; private set; }
        public int Presses => _presses;
        public float Near => _near;
        public bool Stumbling => _stumble > 0f;
        public IReadOnlyList<ChaseHazard> Hazards => hazards;

        /// <summary>Ambient light: the hall gets darker while the lamps go.</summary>
        public float Ambient => _step < Step.Ready ? 1f : _finalDark || _step >= Step.Closing ? 0.10f : 0.9f;

        private void Awake()
        {
            foreach (var l in lamps) _base.Add(l != null ? l.intensity : 20f);
            foreach (var r in brickRows) _rowAt.Add(r.localPosition);
            float sum = 0f;
            for (int i = 0; i < way.Count; i++) { if (i > 0) sum += Vector3.Distance(way[i - 1], way[i]); _lengths.Add(sum); }
            foreach (var w in watchers) { _watcherAt.Add(Along(w.position)); _watcherTurn.Add(w.rotation); }
            foreach (var _ in shakenDoors) _doorShake.Add(0f);
            foreach (var h in hazards) { h.At = Along(h.transform.position); h.Remember(); }
            if (hand != null) hand.Show(false);
            if (doorHand != null) doorHand.Show(false);
            if (fallingLamp != null) { _fallFrom = fallingLamp.localPosition; _fallTurn = fallingLamp.localRotation; }
            if (figureLight != null) { _glow = figureLight.intensity; _cone = figureLight.spotAngle; _inner = figureLight.innerSpotAngle; figureLight.enabled = false; }
            foreach (var l in emergencyLights) { _red.Add(l.intensity); l.enabled = false; }
            if (corridor != null) corridor.SetActive(false);
            if (doorBlocker != null) doorBlocker.SetActive(false);
        }

        // metres along the way for a place near it
        private float Along(Vector3 p)
        {
            float best = float.MaxValue, at = 0f; p.y = 0f;
            for (int i = 1; i < way.Count; i++)
            {
                Vector3 a = way[i - 1], d = way[i] - a; float len = d.magnitude, k = Mathf.Clamp(Vector3.Dot(p - a, d / len), 0f, len), off = (p - a - d / len * k).sqrMagnitude;
                if (off < best) { best = off; at = _lengths[i - 1] + k; }
            }
            return at;
        }

        /// <summary>Called in complete darkness, right after the face has disappeared.</summary>
        public void Stretch(LobbyTurnScare scare, Transform figure)
        {
            if (_step != Step.Idle) return;
            var game = GameLoopManager.Instance;
            _scare = scare; _figure = figure; _lift = FindFirstObjectByType<ElevatorController>();
            if (corridor == null || way.Count < 2 || _figure == null || game == null || game.Player == null || _lift == null || _lift.IsInsideSafeZone(game.Player.transform.position)) { _step = Step.Done; return; }

            foreach (var g in hiddenByCorridor) if (g != null) g.SetActive(false);
            corridor.SetActive(true);
            _lift.transform.position = transform.TransformPoint(liftSpot);
            _size = _figure.localScale;
            _lunge = Child("Visual_Lunge"); _walk = Child("Visual_Weeping"); _still = Child("Visual_Still");

            _loop = gameObject.AddComponent<AudioSource>();
            _loop.clip = chaseLoop; _loop.loop = true; _loop.playOnAwake = false; _loop.spatialBlend = 0f; _loop.volume = 0f; _loop.bypassReverbZones = true; _loop.priority = 10;

            // not with the back against the bricks: that is where it will be standing
            Vector3 p = game.Player.transform.position;
            game.Player.Teleport(new Vector3(Mathf.Min(p.x, StartX), p.y, Mathf.Clamp(p.z, -9f, -3f)), game.Player.transform.eulerAngles.y, game.Player.CurrentPitch);
            Physics.SyncTransforms();
            Restart();
        }

        private GameObject Child(string childName) { var c = _figure.Find(childName); return c != null ? c.gameObject : null; }

        private void Pose(GameObject visual)
        {
            if (visual == null) visual = _lunge;
            foreach (var v in new[] { _lunge, _walk, _still }) if (v != null) v.SetActive(v == visual);
        }

        private void Restart()
        {
            var game = GameLoopManager.Instance;
            _nextMove = 0f; _blink = 0f; _wink = 0f; _seen = 0f; _playerSpeed = 0f; _dark = 0f; _boost = 0f; _mercy = 0f; _finalDark = false; Seconds = 0f;
            _trail.Clear(); _trailAt.Clear();
            Stumble(game, 0f);
            Vector3 p = game.Player.transform.position; p.y = 0f;
            _trail.Add(way[0]); _trailAt.Add(0f);
            _trail.Add(p); _trailAt.Add(Flat(way[0], p));
            _ran = _lastRan = _trailAt[1]; _at = Along(p); _monster = 0f;
            _figure.gameObject.SetActive(false); _figure.localScale = _size;
            if (doorBlocker != null) doorBlocker.SetActive(false);
            Go(Step.Ready);

            _shown = 0f; _popped.Clear(); _winked.Clear(); _shaken.Clear();
            _bricks = -1f; _fall = -1f;
            for (int i = 0; i < brickRows.Count; i++) { brickRows[i].gameObject.SetActive(false); brickRows[i].localPosition = _rowAt[i]; }
            if (brickBlocker != null) brickBlocker.SetActive(false);
            if (fallingLamp != null) { fallingLamp.localPosition = _fallFrom; fallingLamp.localRotation = _fallTurn; lamps[fallingLampIndex].transform.position = fallingLamp.position + Vector3.down * 0.10f; }
            for (int i = 0; i < watchers.Count; i++) watchers[i].rotation = _watcherTurn[i];
            foreach (var h in hazards) h.Rewind();
        }

        private void Go(Step next) { _step = next; _t = 0f; }

        /// <summary>0..1 for a lamp of the hall. The bricked-up exit is where the way begins.</summary>
        public float LampPower(float lampX) => Power(Mathf.Max(0f, way.Count > 0 ? way[0].x - lampX : 0f));

        private float Power(float at)
        {
            if (_step == Step.Idle) return 1f;
            if (_finalDark || _step >= Step.Closing) return 0f;
            if (_step == Step.Ready) return 1f;
            if (_step == Step.Caught) return at < _shown - 1.4f ? 0f : 1f;
            if (at < _shown - 1.4f) return 0f;                               // it stands in the last light there is: looking back always shows it
            if (_wink > 0f && Mathf.Abs(at - _winkAt) < WinkReach) return 0.03f;
            if (_blink > 0f && at < _shown + 9f) return 0.06f;
            return at < _shown + 5f ? Mathf.Lerp(0.55f, 1.15f, Mathf.Clamp01(Mathf.PerlinNoise(Time.time * 11f, at))) : 1f;
        }

        private void Update()
        {
            if (_step == Step.Idle || _step == Step.Done) return;
            var game = GameLoopManager.Instance;
            float dt = Time.deltaTime;
            if (game == null || game.Player == null || dt <= 0f) return;
            _t += dt; _blink = Mathf.Max(0f, _blink - dt); _dark = Mathf.Max(0f, _dark - dt); _boost = Mathf.Max(0f, _boost - dt);
            Vector3 p = game.Player.transform.position;
            Transform cam = game.Player.PlayerCamera.transform;
            _at = Along(p);
            if (_step == Step.Ready || _step == Step.Run) Follow(p, dt);

            switch (_step)
            {
                case Step.Ready:
                    _lift.SetThroughWallHighlight(false);                    // it would give the corner away
                    if (_t >= headStart) { Show(p); ProceduralAudioBank.PlayNeckSnapCrack(_figureAt + Vector3.up * 1.5f, 0.9f); if (_loop.clip != null) _loop.Play(); Go(Step.Run); }
                    break;
                case Step.Run: Run(game, p, dt); break;
                case Step.Closing: Closing(game, p, dt); break;
                case Step.Silence: Silence(game, p, dt); break;
                case Step.Pulled: Pulled(game); break;
                case Step.Torn: Torn(game); break;
                case Step.Hush: Hush(game, dt); break;
            }

            if (_step == Step.Ready || _step == Step.Run) { Bricks(game, dt); CeilingLamp(game, p, dt); Doors(p, dt); Furniture(game, p, dt); }
            Watchers(game, p, cam, dt);
            Numbers(dt);

            float wanted = _step == Step.Closing ? loopVolume : _step == Step.Run ? loopVolume * Mathf.Lerp(1f, 0.55f, Mathf.InverseLerp(2.5f, longestGap, Gap)) * Mathf.Clamp01(_t / 0.5f + 0.4f) : 0f;
            if (_loop != null)
            {
                _loop.volume = Mathf.MoveTowards(_loop.volume, wanted * GameSettingsManager.SfxVolumeScale, dt * (wanted > 0f ? 1.2f : 2.4f));
                _loop.pitch = _finalDark ? 1.12f : 1f;
                if (wanted <= 0f && _loop.volume <= 0.001f && _loop.isPlaying && _step != Step.Ready) _loop.Stop();
            }
            if (_slide != null && _slide.isPlaying && (_held || _step != Step.Closing)) { _slide.volume = Mathf.MoveTowards(_slide.volume, 0f, dt * 5f); if (_slide.volume <= 0f) _slide.Stop(); }
            Lamps(); Emergency();
            if (figureLight != null)
            {
                bool gap = _step >= Step.Closing && _step <= Step.Torn;
                figureLight.enabled = (_figure.gameObject.activeSelf || (grabber != null && grabber.gameObject.activeSelf)) && (gap ? _dark <= 0f && _blink <= 0f : _step == Step.Run && _blink <= 0f);
                figureLight.intensity = _glow * (_step >= Step.Silence || _held ? 0.42f * Mathf.Lerp(0.8f, 1f, Mathf.PerlinNoise(Time.time * 7f, 6.1f)) : gap ? 2.2f : _finalDark ? 0.4f : Mathf.Lerp(0.6f, 1f, Mathf.Clamp01(Mathf.PerlinNoise(Time.time * 13f, 2.7f))));
            }
        }

        // ------------------------------------------------------------------ the run
        private static float Flat(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;

        private void Follow(Vector3 p, float dt)
        {
            int last = _trail.Count - 1;
            p.y = 0f;
            if (Flat(_trail[last], p) > 0.25f)
            {
                // back on an older part of the trail: the loop in between does not count as distance
                for (int i = 0; i < last; i++)
                    if (_trailAt[i] >= _monster && _trailAt[last] - _trailAt[i] > 1.6f && Flat(_trail[i], p) < 0.7f) { _trail.RemoveRange(i + 1, last - i); _trailAt.RemoveRange(i + 1, last - i); last = i; break; }
                _trail.Add(p); _trailAt.Add(_trailAt[last] + Flat(_trail[last], p)); last++;
            }
            _ran = _trailAt[last] + Flat(_trail[last], p);
            _playerSpeed = Mathf.Lerp(_playerSpeed, Mathf.Clamp((_ran - _lastRan) / dt, -8f, 8f), 1f - Mathf.Exp(-dt * 8f));
            _lastRan = _ran;
        }

        private Vector3 OnTrail(float at)
        {
            for (int i = _trail.Count - 1; i > 0; i--)
                if (_trailAt[i - 1] <= at) return Vector3.Lerp(_trail[i - 1], _trail[i], Mathf.InverseLerp(_trailAt[i - 1], _trailAt[i], at));
            return _trail[0];
        }

        private void Run(GameLoopManager game, Vector3 p, float dt)
        {
            Seconds += dt;
            if (_lift.IsInsideSafeZone(p)) { Arrive(game); return; }

            float ease = _caught >= 3 ? 0.88f : 1f;                          // third try: a little slower, nobody should get stuck here
            float gap = Gap, v = _t < 1.8f ? 1.1f : speed * ease;
            if (gap > longestGap) v = Mathf.Max(v, Mathf.Min(8f, _playerSpeed + 1.6f));
            bool sprinting = game.Player.IsSprinting && _playerSpeed > 4f;
            if (_finalDark && sprinting && gap > closestGap + 0.6f) v = Mathf.Max(v, _playerSpeed + 0.8f);
            if (sprinting && gap < closestGap) v = Mathf.Min(v, _playerSpeed - 0.2f);
            // one blow costs the lead, not the run: for a moment after it the thing holds back. A second one soon after is another matter
            _mercy -= dt;
            if (_mercy > 3.5f) v = gap > 2.4f ? Mathf.Min(v, 3.4f) : Mathf.Min(v, Mathf.Max(0f, _playerSpeed));
            _monster += v * dt;

            if (!_finalDark && _at > _lengths[_lengths.Count - 2] - 2.2f)    // the last corner
            {
                _finalDark = true;
                ProceduralAudioBank.PlayPowerDown(p + Vector3.up * 2.5f, 0.9f);
                game.Player.TriggerCameraImpactShake(0.015f, 0.35f);
            }

            _nextMove -= dt;
            if (_nextMove <= 0f)
            {
                _nextMove = Mathf.Lerp(0.26f, 0.46f, Mathf.InverseLerp(2.5f, longestGap, gap));
                _blink = 0.07f;
                Show(p);
                ProceduralAudioBank.PlayFootstep(_figureAt, Mathf.Lerp(0.95f, 0.5f, Mathf.InverseLerp(2f, longestGap, gap)), 0.62f);
            }

            if (Gap < CatchDistance || Flat(OnTrail(_monster), p) < CatchDistance) Catch(game);
        }

        // Puts the figure where it has got to. It turns to the player and changes its pose; nobody sees it move
        private void Show(Vector3 player)
        {
            _pose++;
            _figureAt = OnTrail(_monster);
            _shown = Mathf.Max(_shown, Along(_figureAt));
            Vector3 to = player - _figureAt; to.y = 0f;
            if (to.sqrMagnitude < 0.01f) to = Vector3.left;
            Pose(Gap < 4f || _pose % 3 == 0 ? _lunge : _pose % 3 == 1 ? _still : _walk);
            _figure.SetPositionAndRotation(_figureAt, Quaternion.LookRotation(to) * Quaternion.Euler(0f, (_pose * 47 % 17) - 8f, (_pose * 31 % 13) - 6f));
            _figure.gameObject.SetActive(true);
            Spot(_figureAt + to.normalized * 1.5f + Vector3.up * 2.9f, _figureAt + Vector3.up * 1.0f);
        }

        private void Spot(Vector3 from, Vector3 at, bool narrow = false)
        {
            if (figureLight == null) return;
            figureLight.transform.SetPositionAndRotation(from, Quaternion.LookRotation(at - from));
            figureLight.spotAngle = narrow ? 80f : _cone; figureLight.innerSpotAngle = narrow ? 30f : _inner;
        }

        private void Lamps()
        {
            if (_mpb == null) _mpb = new MaterialPropertyBlock();
            Color tint = Color.Lerp(new Color(0.76f, 0.80f, 0.79f), ArtPalette.SignalDanger, 0.24f);
            for (int i = 0; i < fixtures.Count; i++)
            {
                bool bait = lampAt[i] < 0f, fallen = i == fallingLampIndex && _fall >= 0f;
                float k = (bait ? (_bricks < 0f && _step <= Step.Run && !_finalDark ? 1f : 0f) : Power(lampAt[i])) * (_scare != null ? _scare.Power : 1f);
                if (!bait && !fallen && lamps[i] != null && _step == Step.Run && !_finalDark && lampAt[i] < _shown - 1.4f && _popped.Add(i))
                {
                    Play(lampPop, 0.9f, lamps[i].transform.position, true);
                    GameLoopManager.Instance.Player.TriggerCameraImpactShake(0.006f, 0.2f);
                }
                float glass = k;
                if (fallen)                                                  // still burning on the way down, one flash on the floor, then the tube gives up
                {
                    k = _fall < FallTime ? 0.75f + 0.6f * Mathf.PerlinNoise(_fall * 40f, 4.4f) : _fall < FallTime + 0.06f ? 2.2f : 0f;
                    glass = _fall < FallTime + 0.06f ? 1.2f : _fall < FallTime + 0.9f && Mathf.PerlinNoise(_fall * 31f, 9.1f) > 0.45f ? 0.55f : 0f;
                    lamps[i].transform.position = fallingLamp.position + Vector3.down * 0.06f + Vector3.up * (_fall < FallTime ? 0f : 0.5f);
                }
                if (_boost > 0f && !bait && _bricks >= 0f && lampAt[i] > _lengths[1] - 1f && lampAt[i] < _lengths[1] + 8f) k *= 1.5f;      // the only way left lights up
                if (!fallen) glass = k;
                if (lamps[i] != null)
                {
                    lamps[i].color = tint;
                    lamps[i].intensity = _base[i] * k;
                    lamps[i].enabled = k > 0.01f && Mathf.Abs((bait ? _lengths[1] : lampAt[i]) - _at) < 34f;     // further away the glowing panel is enough
                }
                if (fixtures[i] != null)
                {
                    fixtures[i].GetPropertyBlock(_mpb);
                    _mpb.SetColor("_BaseColor", tint * Mathf.Lerp(0.06f, 1f, glass));
                    _mpb.SetColor("_EmissionColor", tint * (1.35f * glass));
                    fixtures[i].SetPropertyBlock(_mpb);
                }
            }
        }

        private void Emergency()
        {
            // come on with the darkness, pulse slowly, and die when the doors start to close
            for (int i = 0; i < emergencyLights.Count; i++)
            {
                float k = _finalDark && (_step == Step.Run || _step == Step.Ready) ? 0.75f + 0.25f * Mathf.Sin(Time.time * 5.2f + i * 1.9f) : 0f;
                emergencyLights[i].enabled = k > 0f; emergencyLights[i].intensity = _red[i] * k;
                emergencyLenses[i].GetPropertyBlock(_mpb);
                _mpb.SetColor("_BaseColor", new Color(0.5f, 0.05f, 0.03f) * Mathf.Lerp(0.15f, 1f, k)); _mpb.SetColor("_EmissionColor", new Color(3.2f, 0.28f, 0.16f) * k);
                emergencyLenses[i].SetPropertyBlock(_mpb);
            }
        }

        // the straight way closes, row after row
        private void Bricks(GameLoopManager game, float dt)
        {
            if (brickRows.Count == 0) return;
            if (_bricks < 0f)
            {
                if (_step != Step.Run || _at < _lengths[1] + 2.6f - bricksAhead) return;
                _bricks = 0f; _boost = 1.6f;
                if (brickBlocker != null) brickBlocker.SetActive(true);
                Play(brickSlam, 1f, transform.TransformPoint(_rowAt[_rowAt.Count / 2]), true);
                game.Player.TriggerCameraImpactShake(0.028f, 0.75f);
            }
            if (_bricks > 1f) return;
            _bricks += dt;
            for (int i = 0; i < brickRows.Count; i++)
            {
                float u = Mathf.Clamp01((_bricks - i * 0.055f) / 0.16f);
                brickRows[i].gameObject.SetActive(u > 0f);
                brickRows[i].localPosition = _rowAt[i] + Vector3.forward * ((i % 2 == 0 ? 1f : -1f) * 5.4f * (1f - u * u));
            }
        }

        private void CeilingLamp(GameLoopManager game, Vector3 p, float dt)
        {
            if (fallingLamp == null || fallingLampIndex < 0) return;
            if (_fall < 0f)
            {
                if (_step != Step.Run || _at < lampAt[fallingLampIndex] - 6.4f) return;
                _fall = 0f;
                Play(lampCrash, 1f, fallingLamp.position + Vector3.down * 1.5f, true);
            }
            if (_fall > 1.2f) return;
            const float Down = FallTime;
            bool above = _fall < Down;
            _fall += dt;
            float drop = Mathf.Clamp01(_fall / Down), bounce = above && _fall < Down ? 0f : Mathf.Abs(Mathf.Sin((_fall - Down) * 18f)) * 0.16f * Mathf.Exp(-(_fall - Down) * 7f);
            fallingLamp.localPosition = Vector3.Lerp(_fallFrom, new Vector3(_fallFrom.x + 0.95f, 0.07f, _fallFrom.z + 0.3f), drop * drop) + Vector3.up * bounce;
            fallingLamp.localRotation = _fallTurn * Quaternion.Euler(Mathf.Sin(drop * Mathf.PI) * 38f, 31f * drop, Mathf.Lerp(0f, 4f, drop));
            if (above && _fall >= Down) game.Player.TriggerCameraImpactShake(0.03f, 0.45f);
        }

        private void Furniture(GameLoopManager game, Vector3 p, float dt)
        {
            if (_stumble > 0f) { _stumble -= dt; if (_stumble <= 0f) Stumble(game, 0f); }
            if (_step != Step.Run) return;
            foreach (var h in hazards)
            {
                if (h.Tick(_at, dt)) game.Player.TriggerCameraImpactShake(0.022f * Mathf.InverseLerp(14f, 3f, Mathf.Abs(h.At - _at)), 0.4f);
                if (!h.Hits(p, 0.50f, out Vector3 push)) continue;
                var body = game.Player.GetComponent<CharacterController>();
                if (body != null && body.enabled) body.Move(push * (Mathf.Max(2.5f, h.Velocity.magnitude) * dt));
                if (_stumble > 0f) continue;
                Stumble(game, 0.55f);
                if (_mercy <= 0f) _mercy = 6f;
                Play(bump, 0.9f, p + Vector3.up, false);
                game.Player.TriggerCameraImpactShake(0.05f, 0.5f);
            }
        }

        private void Stumble(GameLoopManager game, float seconds) { _stumble = seconds; game.Player.SetMoveSpeedMultiplier(seconds > 0f ? 0.42f : 1f); }

        private void Doors(Vector3 p, float dt)
        {
            for (int i = 0; i < shakenDoors.Count; i++)
            {
                if (_step == Step.Run && Flat(shakenDoors[i].position, p) < 4.6f && _shaken.Add(i)) { _doorShake[i] = 0.85f; ProceduralAudioBank.PlayLockedRattle(shakenDoors[i].position + Vector3.up * 1.1f); }
                if (_doorShake[i] <= 0f) continue;
                _doorShake[i] = Mathf.Max(0f, _doorShake[i] - dt);
                float a = _doorShake[i] > 0f ? Mathf.Abs(Mathf.Sin(_doorShake[i] * 41f)) * 2.6f : 0f;
                shakenDoors[i].localRotation = Quaternion.Euler(0f, a, 0f);
            }
        }

        private void Watchers(GameLoopManager game, Vector3 p, Transform cam, float dt)
        {
            bool dark = _wink > 0f;
            _wink = Mathf.Max(0f, _wink - dt);
            for (int i = 0; i < watchers.Count; i++)
            {
                float ahead = _watcherAt[i] - _at;
                if (_step == Step.Run && !_finalDark && ahead > 0f && ahead < 6.5f && _wink <= 0f && !_winked.Contains(i))
                {
                    _wink = 0.13f; _winkAt = _watcherAt[i];
                    for (int j = 0; j < watchers.Count; j++) if (Mathf.Abs(_watcherAt[j] - _winkAt) < WinkReach) _winked.Add(j);
                    ProceduralAudioBank.PlayNeckSnapCrack(watchers[i].position + Vector3.up * 1.5f, 0.55f);
                }
                if (ahead > 14f || ahead < -16f) continue;
                Vector3 to = watchers[i].position - cam.position;
                bool unseen = Vector3.Dot(cam.forward, to.normalized) < 0.45f && _winked.Contains(i), winking = (dark || _wink > 0f) && _wink < 0.09f && Mathf.Abs(_watcherAt[i] - _winkAt) < WinkReach;
                if (!unseen && !winking && !(_step >= Step.Closing && _dark > 0f)) continue;
                _winked.Add(i);
                Vector3 look = p - watchers[i].position; look.y = 0f;
                if (look.sqrMagnitude > 0.04f) watchers[i].rotation = Quaternion.LookRotation(look);
            }
        }

        // from here on the lift does not say where it is
        private void Numbers(float dt)
        {
            _nextCode -= dt;
            if (_nextCode > 0f || _lift.IsTransitioning && _step < Step.Closing) return;
            _nextCode = 0.25f;
            _lift.SetFloorDisplay("?", ArtPalette.SignalDanger);
        }

        // ------------------------------------------------------------------ caught
        private void Catch(GameLoopManager game)
        {
            _caught++;
            Go(Step.Caught);
            if (_loop != null) _loop.Stop();
            Stumble(game, 0f);
            Pose(_lunge);
            game.Player.Teleport(game.Player.transform.position, game.Player.transform.eulerAngles.y, 0f);      // eyes level, or the face is above the picture (the player may be looking down at the buttons)
            _scare.FaceAgain(() => StartCoroutine(Again(game)));
        }

        private System.Collections.IEnumerator Again(GameLoopManager game)
        {
            game.Player.SetInputEnabled(false);
            var hud = CoreLoopHUD.Instance;
            if (hud != null) yield return hud.FadeScreenRoutine(1f, 0.08f);
            yield return new WaitForSeconds(0.55f);
            LeaveLift(game);
            game.Player.Teleport(new Vector3(StartX, 0.05f, LaneZ), 270f, 0f);
            Physics.SyncTransforms();
            Restart();
            game.Player.SetInputEnabled(true);
            if (hud != null) yield return hud.FadeScreenRoutine(0f, 0.45f);
        }

        // ------------------------------------------------------------------ the lift
        private bool _inLift;

        private void Arrive(GameLoopManager game)
        {
            Go(Step.Closing);
            _inLift = true;
            _doors = 0f; _seen = 0f; _presses = 0; _queued = false; _held = false; _bite = 0f; _twitched = false; _free = false; _shut = false; _sincePress = 9f; _drop = 0f; _flicker = 0f;
            if (doorBlocker != null) doorBlocker.SetActive(true);
            _lift.SetTransitionLock(true);
            if (game.Flashlight != null && game.Flashlight.IsOn) game.Flashlight.SetState(false, silent: false);
            _cabin = _lift.CabinLight != null ? _lift.CabinLight.intensity : 0f;
            // where it was: it has to do the same way as the player. About two seconds, whatever the lead
            _near = Mathf.Clamp(Gap - 0.3f, 2.6f, 6.5f); _rush = _near / Mathf.Clamp(_near / 3.4f, 1.35f, 1.9f);
            if (_slide == null) { _slide = gameObject.AddComponent<AudioSource>(); _slide.clip = doorSlide; _slide.playOnAwake = false; _slide.spatialBlend = 0f; _slide.bypassReverbZones = true; _slide.priority = 20; }
            _slide.volume = 0.62f * GameSettingsManager.SfxVolumeScale; if (_slide.clip != null) { _slide.time = 0.5f; _slide.Play(); }

            if (_prompt == null) _prompt = ChaseHoldPrompt.Create(transform, promptFont);
            _prompt.Show(true); _prompt.Aim(false);
            if (_tap == null)
            {
                string key = GameSettingsManager.Instance != null ? GameSettingsManager.Instance.GetBindingPath(ControlAction.Interact) : null;
                _tap = new InputAction("ChaseDoorButton", InputActionType.Button);
                _tap.AddBinding(string.IsNullOrEmpty(key) ? "<Keyboard>/e" : key); _tap.AddBinding("<Mouse>/leftButton"); _tap.AddBinding("<Gamepad>/buttonSouth"); _tap.AddBinding("<Gamepad>/buttonWest");
            }
            _tap.Enable();
            _interactor = game.Player.GetComponentInChildren<PlayerInteractor>();
            if (_interactor != null) _interactor.SetInteractionEnabled(false);      // the lift is locked for everything else, and its prompts would only confuse
            _button = null;
            if (_lift.ButtonPanel != null) foreach (var b in _lift.ButtonPanel.ServiceButtons) if (b != null && b.Role == ElevatorButtonRole.DoorClose) _button = b;
            if (_button != null) { _buttonWas = _button.State; _button.SetButtonState(ElevatorButtonState.TargetAnomaly); }
        }

        // everything in the cabin as it was: before the run starts over, or when the floor is left in the middle of it
        private void LeaveLift(GameLoopManager game)
        {
            if (!_inLift) return;
            _inLift = false;
            _tap?.Disable();
            if (_prompt != null) _prompt.Show(false);
            if (_interactor != null) _interactor.SetInteractionEnabled(true);
            if (_button != null) _button.SetButtonState(_buttonWas);
            if (_strain != null) _strain.Stop();
            if (hand != null) hand.Show(false);
            if (doorHand != null) doorHand.Show(false);
            if (grabber != null) grabber.gameObject.SetActive(false);
            if (corridor != null) { var c = corridor.transform.localPosition; c.y = 0f; corridor.transform.localPosition = c; }
            if (_step != Step.Done) { Cabin(1f); SetDoors(0f); if (_lift != null) _lift.SetTransitionLock(false); if (_motor != null) _motor.Stop(); if (_slide != null) _slide.Stop(); }
            if (game == null || game.Player == null) return;
            game.Player.ClearCutsceneAdditiveFX();
            if (_step == Step.Pulled || _step == Step.Torn || (_step == Step.Hush && !_free)) game.Player.SetInputEnabled(true);
        }

        // anywhere on the button panel will do: nobody aims well now
        private bool AimsAtPanel(Transform cam)
        {
            Vector3 from = _lift.transform.InverseTransformPoint(cam.position), dir = _lift.transform.InverseTransformDirection(cam.forward);
            if (dir.x < 0.05f) return false;
            float k = (1.17f - from.x) / dir.x;
            Vector3 at = from + dir * k;
            return k > 0f && k < 3f && at.y > 1.00f && at.y < 1.96f && at.z > -1.56f && at.z < -0.98f;
        }

        // out of the doorway while the doors close
        private void NudgeInside(GameLoopManager game, Vector3 p, float dt)
        {
            if (_lift.transform.InverseTransformPoint(p).x < 0.80f) return;
            var body = game.Player.GetComponent<CharacterController>();
            if (body != null && body.enabled) body.Move(Vector3.left * (2.2f * dt));
        }

        // It is right behind: no slower and no further away than in the corridor. Between two blinks it has moved again
        private void Rush(Vector3 player)
        {
            _blink = 0.07f;
            Pose(_near < 2.2f || ++_pose % 2 == 0 ? _lunge : _walk);
            Vector3 at = _lift.transform.TransformPoint(new Vector3(1.85f + Mathf.Max(0f, _near), 0f, 0f)), to = player - at; to.y = 0f;
            _figure.SetPositionAndRotation(at, Quaternion.LookRotation(to.sqrMagnitude > 0.01f ? to : Vector3.left) * Quaternion.Euler(0f, (_pose * 47 % 17) - 8f, (_pose * 31 % 13) - 6f));
            _figure.gameObject.SetActive(true);
            Spot(at + Vector3.left * 1.1f + Vector3.up * 2.95f, at + Vector3.up * 1.15f);
            ProceduralAudioBank.PlayFootstep(at, 0.95f, 0.62f);
        }

        // Lights out for a moment
        private void Flicker(float seconds) { _dark = Mathf.Max(_dark, seconds); ProceduralAudioBank.PlayWeepingFreezeLock(_lift.transform.position + Vector3.up * 2.8f, 0.3f); }

        private void Closing(GameLoopManager game, Vector3 p, float dt)
        {
            Transform cam = game.Player.PlayerCamera.transform;
            NudgeInside(game, p, dt);
            _sincePress += dt; _bite *= Mathf.Exp(-dt * 7f);

            bool aims = AimsAtPanel(cam), pressed = false;
            _prompt.Aim(aims);
            if (_tap.WasPressedThisFrame() && aims && !GameSettingsManager.IsGamePaused) { _queued = true; _prompt.Pressed(); }
            if (_queued && _sincePress > 0.28f) { pressed = true; Press(game); }

            if (!_held)
            {
                // the doors close like any lift's, and would make it if nobody were in the way
                SetDoors(Mathf.Min(0.60f, _doors + dt * 0.27f + (pressed ? 0.02f : 0f)));
                Cabin(0.85f + 0.15f * Mathf.PerlinNoise(Time.time * 9f, 1.3f));
                _near -= _rush * dt; _flicker -= dt;
                if (_flicker <= 0f) { _flicker = 0.25f; Rush(p); }
                if (_near <= 0.15f || _doors >= 0.60f) SeizeDoors(game);
                return;
            }

            // the motor against its arms: every press drives the doors onto its hands, and it forces them open again
            _heldFor += dt;
            if (pressed)
            {
                _want = Mathf.Min(0.84f, _want + perPress); _bite = 1f;
                Play(doorStall, 0.75f, _lift.transform.TransformPoint(new Vector3(1.4f, 1.3f, 0f)), false, Random.Range(0.94f, 1.08f));
                game.Player.TriggerCameraImpactShake(0.014f, 0.25f);
            }
            _want -= force * (_caught >= 2 ? 0.75f : 1f) * Mathf.Clamp01((_heldFor - 0.7f) * 1.5f) * dt;
            SetDoors(Mathf.MoveTowards(_doors, _want + 0.008f * Mathf.Sin(_heldFor * 43f), dt * 1.5f));
            Cabin(Mathf.PerlinNoise(Time.time * 13f, 1.3f) < 0.34f ? 0.30f : 0.80f);
            float danger = Mathf.InverseLerp(0.62f, 0.14f, _doors);
            Bend(cam, 6f + 14f * danger, danger);
            DoorHand(doorHand, 0, 1.47f, dt, 0.5f + 0.5f * danger); DoorHand(hand, 1, 1.28f, dt, 0.5f + 0.5f * danger);
            _strain.volume = (0.35f + 0.4f * danger) * GameSettingsManager.SfxVolumeScale; _strain.pitch = 0.95f + 0.2f * danger;

            if (_want >= 0.80f)
            {
                // everything stops: the doors bite on its fingers, and it only looks
                Go(Step.Silence); _prompt.Show(false); _tap.Disable(); _strain.Stop(); if (_loop != null) _loop.Stop();
                return;
            }
            if (_want > 0.14f) return;
            // it has them open
            _prompt.Show(false); _tap.Disable(); _strain.Stop();
            hand.Show(false); doorHand.Show(false); grabber.gameObject.SetActive(false);
            Cabin(0f);
            Catch(game);
        }

        private void Press(GameLoopManager game)
        {
            _queued = false; _sincePress = 0f; _presses++;
            if (_button != null) _button.AnimatePress(false, false);
            var arms = game.Player.GetComponentInChildren<PlayerViewmodelController>(true);
            if (arms != null) arms.PlayInteract();
        }

        // Both hands round the edges of the doors, one finger after the other
        private void SeizeDoors(GameLoopManager game)
        {
            _held = true; _heldFor = 0f; _want = _doors = Mathf.Clamp(_doors, 0.44f, 0.54f); _near = 0f; _bite = 1f;
            _figure.gameObject.SetActive(false);
            grabber.gameObject.SetActive(true);
            doorHand.Show(true); hand.Show(true);
            if (_strain == null) { _strain = gameObject.AddComponent<AudioSource>(); _strain.clip = tugLoop; _strain.loop = true; _strain.playOnAwake = false; _strain.spatialBlend = 0f; _strain.bypassReverbZones = true; _strain.priority = 10; }
            _strain.volume = 0f; if (_strain.clip != null) _strain.Play();
            Play(doorStall, 1f, _lift.transform.TransformPoint(new Vector3(1.4f, 1.3f, 0f)), false, 0.9f);
            Play(bump, 0.5f, Vector3.zero, false, 1.2f);
            game.Player.TriggerCameraImpactShake(0.035f, 0.4f);
            Flicker(0.08f);
        }

        // side 0: the leaf next to the buttons, 1: the other one. Keeps to the edge of its door, and stays on the floor's height when the lift climbs
        private void DoorHand(ChaseHand which, int side, float height, float dt, float strain)
        {
            Transform l = _lift.transform;
            float edge = side == 0 ? _lift.LeftDoor.localPosition.z + 0.51f : _lift.RightDoor.localPosition.z - 0.51f;
            which.transform.SetPositionAndRotation(l.TransformPoint(new Vector3(1.37f, height - _drop - 0.012f * _bite, edge)), l.rotation * Quaternion.Euler(side == 0 ? 180f : 0f, 0f, 0f));
            which.Tick(dt, Mathf.Max(strain, _bite));
            grabber.Reach(side, which.Wrist, Vector3.down * 0.5f + l.right * 1.6f);
        }

        // The doors are as good as shut, its fingers between them. Nothing moves, nothing can be heard. Then one hand lets go of the door
        private void Silence(GameLoopManager game, Vector3 p, float dt)
        {
            NudgeInside(game, p, dt);
            Transform cam = game.Player.PlayerCamera.transform;
            SetDoors(Mathf.MoveTowards(_doors, 0.80f, dt * 0.8f));
            Cabin(_dark > 0f ? 0f : 0.45f);
            _bite = 0f;
            Bend(cam, 6f + 10f * Mathf.Clamp01(_t / 0.9f), 0f);
            DoorHand(doorHand, 0, 1.47f, dt, 0f); DoorHand(hand, 1, 1.28f, dt, 0f);
            if (_t < 0.95f) return;

            Go(Step.Pulled); _twitched = false;
            _fromAt = game.Player.transform.position; _fromYaw = game.Player.transform.eulerAngles.y; _fromPitch = game.Player.CurrentPitch; _fromDoors = _doors;
            _handFrom = hand.transform.position; _handTurn = hand.transform.rotation;
            game.Player.SetLookOnlyMode(true);
            hand.Show(true, grab: true);
            Play(doorBang, bangVolume, _lift.transform.TransformPoint(new Vector3(1.4f, 1.4f, 0f)), false, 1.25f);
            ProceduralAudioBank.PlayNeckSnapCrack(_lift.transform.TransformPoint(new Vector3(1.2f, 1.4f, 0f)), 1f);
            Play(bump, 0.6f, Vector3.zero, false, 1.3f);
            Cabin(0f);
        }

        // Bent down to the gap, its face in it. "sunk": how far the lift has left it behind
        private void Bend(Transform cam, float roll, float near)
        {
            Transform l = _lift.transform;
            Vector3 feet = l.TransformPoint(new Vector3(Mathf.Lerp(2.16f, 1.90f, near) + 0.05f * _bite, -_drop, Mathf.Lerp(-0.02f, 0.045f, near)));
            grabber.Body(feet, -l.right, Mathf.Lerp(53f, 56f, near), 0f, 2f * Mathf.Sin(Time.time * 3.1f), cam.position, roll);
            Vector3 eyes = grabber.Eyes;
            Spot(eyes + l.TransformVector(new Vector3(-0.30f, 0.44f, 0f)), eyes + l.TransformVector(new Vector3(-0.06f, -0.06f, 0f)), narrow: true);
        }

        // By the vest, just below the face
        private void Grip(Transform cam, float shot, float strain, float lower = 0f)
        {
            Transform l = _lift.transform;
            Vector3 chest = cam.position + l.rotation * new Vector3(0.45f, -0.25f - lower, 0.02f), shoulder = grabber.Shoulder(1), away = (shoulder - chest).normalized;
            Vector3 palm = Vector3.Lerp(_handFrom, chest, shot), close = Vector3.ProjectOnPlane(Vector3.down - away * 0.45f + cam.right * 0.25f, away).normalized;
            hand.transform.SetPositionAndRotation(palm, Quaternion.Slerp(_handTurn, Quaternion.LookRotation(close, Vector3.Cross(close, away)), shot * 1.5f));
            hand.Tick(Time.deltaTime, strain);
            DoorHand(doorHand, 0, 1.47f, Time.deltaTime, strain);
            grabber.Reach(1, hand.Wrist, Vector3.down * 0.8f + l.forward * 0.3f);
        }

        // The player is held: place, direction and height of the camera come from here
        private static void Hold(GameLoopManager game, Vector3 at, float yaw, float pitch, Vector3 offset, float roll, float fov)
        {
            game.Player.Teleport(at, yaw, pitch);
            game.Player.SetCutsceneAdditiveFX(offset, roll, fov);
            Transform cam = game.Player.PlayerCamera.transform;
            cam.localPosition += offset; cam.localRotation = Quaternion.Euler(pitch, 0f, roll);
        }

        private float PitchTo(Transform cam, Vector3 at) { Vector3 to = at - cam.position; return -Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg; }

        // One pull, straight to its face. Then it only looks
        private void Pulled(GameLoopManager game)
        {
            const float Drag = 0.16f, There = 0.62f, Leave = 2.55f;
            Transform cam = game.Player.PlayerCamera.transform, l = _lift.transform;
            float k = Mathf.Clamp01((_t - Drag) / (There - Drag)); k *= k * (1.6f - 0.6f * k);
            float stare = Mathf.Clamp01((_t - There) / (Leave - There));
            SetDoors(Mathf.Lerp(_fromDoors, 0.77f, _t / 0.08f) + (_t > There ? 0.008f * Mathf.Sin(_t * 31f) : 0f));
            Cabin(0f);
            Bend(cam, 4f + 24f * Mathf.SmoothStep(0f, 1f, stare), Mathf.SmoothStep(0f, 1f, stare * 1.25f));
            float shock = Mathf.Exp(-Mathf.Max(0f, _t - There) * 7f) * (_t > There ? 1f : 0f);
            Vector3 at = Vector3.Lerp(_fromAt, l.TransformPoint(new Vector3(0.64f + 0.05f * stare, 0.02f, 0f)), k);
            Hold(game, at, Mathf.LerpAngle(_fromYaw, l.eulerAngles.y + 90f, Mathf.Clamp01(k * 1.5f)), Mathf.Lerp(_fromPitch, PitchTo(cam, grabber.Eyes) + 3f, Mathf.Clamp01(k * 1.5f)),
                new Vector3(Mathf.Sin(_t * 47f), Mathf.Cos(_t * 39f), 0f) * (0.002f + 0.030f * shock), -7f * Mathf.Sin(k * Mathf.PI), -12f * k - 9f * stare);
            Grip(cam, Mathf.SmoothStep(0f, 1f, _t / 0.13f), 0.25f + 0.4f * stare);
            if (!_twitched && _t >= There) { _twitched = true; game.Player.TriggerCameraImpactShake(0.05f, 0.4f); Play(doorBang, bangVolume * 0.8f, Vector3.zero, false, 1.1f); }
            if (_t < Leave) return;

            Go(Step.Torn); _twitched = false; _fromAt = at; _fromPitch = game.Player.CurrentPitch;
            if (_motor == null) { _motor = gameObject.AddComponent<AudioSource>(); _motor.clip = ProceduralAudioBank.ElevatorRideLoopClip; _motor.loop = true; _motor.playOnAwake = false; _motor.spatialBlend = 0f; _motor.bypassReverbZones = true; _motor.priority = 10; }
            _motor.volume = 0.5f * GameSettingsManager.SfxVolumeScale; if (_motor.clip != null) _motor.Play();
            _strain.volume = 0f; if (_strain.clip != null) _strain.Play();
            Play(doorStall, 1f, Vector3.zero, false, 0.8f);
        }

        // The lift climbs, its floor stays below. The hand does not let go, so something has to give
        private void Torn(GameLoopManager game)
        {
            const float Breaks = 0.92f;
            Transform cam = game.Player.PlayerCamera.transform, l = _lift.transform;
            _drop = 0.06f * Mathf.Clamp01(_t / 0.1f) + 0.5f * 0.75f * _t * _t;
            float u = Mathf.Clamp01(_drop / Breaks);
            corridor.transform.localPosition = new Vector3(corridor.transform.localPosition.x, -_drop, corridor.transform.localPosition.z);
            SetDoors(0.77f + 0.07f * u + 0.008f * Mathf.Sin(_t * 53f));
            _lift.SetFloorDisplay("\u25B2 ?", ArtPalette.SignalDanger); _nextCode = 0.3f;
            Cabin(Mathf.PerlinNoise(Time.time * 15f, 3.3f) > 0.55f ? 0.35f : 0.05f);
            Bend(cam, 28f, 1f - 0.5f * u);
            Hold(game, Vector3.Lerp(_fromAt, l.TransformPoint(new Vector3(0.80f, 0.02f, 0f)), u), l.eulerAngles.y + 90f, Mathf.Lerp(_fromPitch, 27f, u * u),
                new Vector3(Mathf.Sin(_t * 61f) * 0.012f, -0.42f * u * u * u + Mathf.Cos(_t * 53f) * 0.012f, 0f), 9f * u, -21f + 25f * u);
            Grip(cam, 1f, 1f, 0.30f * u * u);
            _strain.volume = (0.35f + 0.6f * u) * GameSettingsManager.SfxVolumeScale; _strain.pitch = 0.85f + 0.5f * u;
            if (_drop < Breaks) return;

            _strain.Stop();
            Play(armSnap, 1f, Vector3.zero, false);
            _arm = LiftArm.Drop(_lift, hand.transform.position, hand.transform.rotation);
            hand.Show(false); doorHand.Show(false); grabber.gameObject.SetActive(false); _figure.gameObject.SetActive(false);
            game.Player.TriggerCameraImpactShake(0.06f, 0.5f);
            _fromAt = game.Player.transform.position; _fromPitch = game.Player.CurrentPitch; _fromDoors = _doors;
            Flicker(0.12f); Go(Step.Hush);
        }

        // Shut, straight and silent, on the way up. Only the arm is still here
        private void Hush(GameLoopManager game, float dt)
        {
            SetDoors(Mathf.Lerp(_fromDoors, 1f, _t / 0.16f));
            if (!_shut && _t >= 0.16f) { _shut = true; corridor.SetActive(false); Play(doorShut, 0.55f, _lift.transform.TransformPoint(new Vector3(1.4f, 1.3f, 0f)), false); }
            Cabin(_dark > 0f ? 0f : _t < 1.2f && Mathf.PerlinNoise(_t * 23f, 7.7f) < 0.42f ? 0.2f : 1f);

            const float Up = 1.5f;
            if (_t < Up)
            {
                float back = 1f - Mathf.Pow(1f - Mathf.Clamp01(_t / 0.45f), 2f), rise = Mathf.SmoothStep(0f, 1f, (_t - 0.5f) / (Up - 0.5f));
                Vector3 at = Vector3.Lerp(_fromAt, _lift.transform.TransformPoint(new Vector3(-0.35f, 0.02f, 0f)), back);
                Hold(game, at, _lift.transform.eulerAngles.y + 90f, Mathf.Lerp(_fromPitch, 33f, Mathf.Clamp01(_t / 0.6f)), new Vector3(0f, Mathf.Lerp(-0.42f - 0.35f * back, 0f, rise), 0f), 9f * (1f - rise) * (1f - back * 0.5f), 4f * (1f - rise));
            }
            else if (!_free) { _free = true; game.Player.ClearCutsceneAdditiveFX(); game.Player.SetInputEnabled(true); }
            game.Player.SetRideShake(0.006f);

            if (!_twitched && _t > 2.1f) { _twitched = true; if (_arm != null) _arm.Twitch(); }
            if (_t < 4.2f) return;
            game.Player.SetRideShake(0f);
            Cabin(1f);
            _lift.SetFloorDisplay("?", ArtPalette.SignalDanger);
            Go(Step.Done);
            LeaveLift(game);
            StartCoroutine(MotorOut());                                      // the lift's own sound takes over
            _lift.SetTransitionLock(false);
            _lift.TryTriggerEscape(gameObject);
        }

        private System.Collections.IEnumerator MotorOut()
        {
            float from = _motor != null ? _motor.volume : 0f;
            for (float t = 0f; t < 0.7f && _motor != null; t += Time.deltaTime) { _motor.volume = from * (1f - t / 0.7f); yield return null; }
            if (_motor != null) _motor.Stop();
        }

        private void SetDoors(float closed)
        {
            _doors = Mathf.Clamp01(closed);
            if (_lift == null) return;
            if (_lift.LeftDoor != null) _lift.LeftDoor.localPosition = Vector3.Lerp(_lift.LeftDoorOpenPos, _lift.LeftDoorClosedPos, _doors);
            if (_lift.RightDoor != null) _lift.RightDoor.localPosition = Vector3.Lerp(_lift.RightDoorOpenPos, _lift.RightDoorClosedPos, _doors);
        }

        private void Cabin(float k) { if (_lift != null && _lift.CabinLight != null) _lift.CabinLight.intensity = _cabin * k; }

        private static void Play(AudioClip clip, float volume, Vector3 at, bool inRoom, float pitch = 1f)
        {
            if (clip == null) return;
            var go = new GameObject("ChaseSound");
            go.transform.position = at;
            var s = go.AddComponent<AudioSource>();
            s.clip = clip; s.volume = volume * GameSettingsManager.SfxVolumeScale; s.priority = 20; s.pitch = pitch;
            s.spatialBlend = inRoom ? 0.9f : 0f; s.minDistance = 3f; s.maxDistance = 60f; s.bypassReverbZones = !inRoom;
            s.Play();
            Destroy(go, clip.length / pitch + 0.2f);
        }

        private void OnDisable()
        {
            var g = GameLoopManager.Instance;
            if (_step >= Step.Closing && _step != Step.Done || _inLift) LeaveLift(g);
            if (_stumble > 0f && g != null && g.Player != null) g.Player.SetMoveSpeedMultiplier(1f);
            _tap?.Dispose(); _tap = null;
            if (_step == Step.Caught)
            {
                var hud = CoreLoopHUD.Instance;
                if (hud != null && hud.isActiveAndEnabled) hud.StartCoroutine(hud.FadeScreenRoutine(0f, 0.2f));
                GameLoopManager.Instance?.Player?.SetInputEnabled(true);
            }
            // the floor is being restarted or left through the menu: the corridor vanishes, so the player must not be standing in it
            var game = GameLoopManager.Instance;
            if (_step != Step.Idle && game != null && game.Player != null && game.CurrentPhase != FloorPhase.Riding && game.Player.transform.position.x < -16f)
                game.Player.Teleport(new Vector3(-13f, 0.05f, LaneZ), 90f, 0f);
            _step = Step.Done;
        }
    }
}
