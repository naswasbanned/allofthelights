using System.Collections.Generic;
using UnityEngine;

namespace AllOfTheLights
{
    /// <summary>
    /// Real room acoustics for the whole game. A few times a second it measures the space around the listener with rays (size, ceiling, how open it is) and works out
    /// how long sound lingers there, so an elevator cabin, an office, a stairwell and a turbine hall all sound different without anything placed in the floors.
    /// In very large hard rooms single sounds also come back from the far walls, late and dull, from the direction of that wall.
    /// Starts by itself; the only thing to tune is the material table below. Music, narrator and other 2D sound stays dry.
    /// </summary>
    public class RoomAcoustics : MonoBehaviour
    {
        /// <summary>What a floor is made of. Absorb: share of sound swallowed per bounce (0.04 tiles, 0.4 carpet). Bright: how long treble survives.
        /// Wet: louder / softer reverb in dB. Echo: 0..1, strength of the separate echo from far walls.</summary>
        private readonly struct Material
        {
            public readonly float Absorb, Bright, Wet, Echo;
            public Material(float absorb, float bright, float wet, float echo) { Absorb = absorb; Bright = bright; Wet = wet; Echo = echo; }
        }

        private static readonly Material Office = new Material(0.17f, 0.55f, -2f, 0f);

        private static readonly Dictionary<string, Material> Floors = new Dictionary<string, Material>
        {
            // Act 1: clean, furnished offices. Hardly noticeable, so that later floors stand out
            { "lobby",        new Material(0.20f, 0.60f, -2f, 0f) },
            { "floor_1",      Office }, { "floor_2", Office }, { "floor_3", Office },
            { "floor_4",      new Material(0.27f, 0.45f, -3f, 0f) },     // records room: paper swallows sound
            // Act 2: emptier and harder
            { "floor_5",      new Material(0.10f, 0.65f,  1f, 0f) },     // tall bare corridor
            { "floor_6",      new Material(0.13f, 0.60f,  0f, 0f) },
            { "floor_7",      new Material(0.10f, 0.50f,  1f, 0f) },     // pillar hall
            { "floor_8",      new Material(0.11f, 0.55f,  1f, 0f) },
            { "floor_9",      new Material(0.13f, 0.50f,  0f, 0f) },
            { "lobby_return", new Material(0.09f, 0.70f,  2f, 0f) },     // looks like the lobby, sounds hollow
            // Act 3: raw concrete
            { "floor_10",     new Material(0.08f, 0.55f,  1f, 0.45f) },
            { "floor_11",     new Material(0.08f, 0.85f,  1f, 0.35f) },  // cages: metallic
            { "floor_12",     new Material(0.08f, 0.50f,  2f, 0f) },
            { "floor_13",     new Material(0.06f, 0.60f,  3f, 0.55f) },  // exit stairs and the shaft below them
            // Act 4: huge spaces, some of them outdoors
            { "floor_14",     new Material(0.16f, 0.50f, -1f, 1.00f) },
            { "floor_15",     new Material(0.11f, 0.80f,  1f, 0.55f) },  // glass rotunda
            { "floor_16",     new Material(0.20f, 0.45f, -4f, 0.60f) },
            { "floor_17",     new Material(0.13f, 0.55f,  3f, 1.00f) },  // turbine hall
            { "floor_18",     new Material(0.12f, 0.65f,  2f, 0.80f) },  // colonnade
            { "floor_19",     new Material(0.22f, 0.40f, -5f, 0.35f) },
            // Act 5
            { "floor_20",     new Material(0.42f, 0.30f, -5f, 0f) },     // old carpet: unnaturally dead
            { "floor_21",     new Material(0.12f, 0.50f,  1f, 0.55f) },  // a suburb inside a warehouse
            { "floor_22",     new Material(0.08f, 0.60f,  0f, 0.90f) },  // switch canyon
            { "floor_23",     new Material(0.05f, 0.75f,  2f, 0.40f) },  // poolrooms: tiles and water
            { "floor_24",     new Material(0.08f, 0.45f,  1f, 0.70f) },  // cave
            { "floor_25",     new Material(0.32f, 0.45f, -3f, 0f) },     // casino: carpet and velvet
            { "floor_26",     new Material(0.36f, 0.30f, -4f, 0f) },     // red room: muffled
            { "floor_27",     new Material(0.08f, 0.75f,  0f, 0.60f) },  // endless white hall
        };

        public static RoomAcoustics Instance { get; private set; }

        /// <summary>Last measurement, for tests and tuning.</summary>
        public float DecaySeconds { get; private set; }
        public float RoomVolume { get; private set; }
        public float Openness { get; private set; }

        private const int Around = 16;
        private const float Far = 70f, SoundSpeed = 343f;
        private const float EchoFrom = 13f;          // closer walls answer too quickly to be heard as an echo, they belong to the reverb
        private const int MaxEchoes = 24;

        private readonly float[] _wall = new float[Around];
        private readonly Vector3[] _wallPoint = new Vector3[Around];
        private readonly bool[] _hit = new bool[Around];
        private readonly List<int> _order = new List<int>(Around);
        private AudioReverbZone _zone;
        private Transform _ear;
        private int _mask, _alive;
        private float _nextMeasure, _nextSweep, _nearest = 3f, _mean = 4f;
        private Material _material = Office;
        private float _decay = 0.6f, _late = -900f, _early = -1500f, _bright = 0.55f, _preDelay = 0.01f;
        private float _toDecay = 0.6f, _toLate = -900f, _toEarly = -1500f, _toPreDelay = 0.01f;
        private bool _first = true;
        private GameObject _preparedFloor;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Begin()
        {
            if (Instance != null || FindFirstObjectByType<GameLoopManager>() == null) return;
            new GameObject("RoomAcoustics").AddComponent<RoomAcoustics>();
        }

        private void Awake()
        {
            Instance = this;
            _mask = Physics.DefaultRaycastLayers;
            foreach (string own in new[] { "Player", "Viewmodel" }) { int l = LayerMask.NameToLayer(own); if (l >= 0) _mask &= ~(1 << l); }
            _zone = gameObject.AddComponent<AudioReverbZone>();
            _zone.minDistance = 900f; _zone.maxDistance = 1000f;      // always around the listener
            _zone.reverbPreset = AudioReverbPreset.User;
            Apply();
        }

        private void OnDestroy() { if (Instance == this) Instance = null; }

        private void Update()
        {
            if (_ear == null)
            {
                var listener = FindFirstObjectByType<AudioListener>();
                if (listener == null) return;
                _ear = listener.transform;
            }
            transform.position = _ear.position;
            if (Time.unscaledTime >= _nextMeasure) { _nextMeasure = Time.unscaledTime + 0.25f; Measure(); }
            if (Time.unscaledTime >= _nextSweep) { _nextSweep = Time.unscaledTime + 1f; KeepFlatSoundDry(); }
            // walking through a door changes the room within about half a second, never with a jump
            float k = _first ? 1f : 1f - Mathf.Exp(-Time.unscaledDeltaTime * 4f);
            _first = false;
            _decay = Mathf.Lerp(_decay, _toDecay, k); _late = Mathf.Lerp(_late, _toLate, k); _early = Mathf.Lerp(_early, _toEarly, k);
            _bright = Mathf.Lerp(_bright, _material.Bright, k); _preDelay = Mathf.Lerp(_preDelay, _toPreDelay, k);
            Apply();
        }

        private void Measure()
        {
            var game = GameLoopManager.Instance;
            string id = game != null && game.CurrentFloor != null ? game.CurrentFloor.floorId : null;
            if (id == null || !Floors.TryGetValue(id, out _material)) _material = Office;

            // switch recordings must be in memory before the first press, otherwise they cannot be cut to a single click in time
            if (game != null && game.ActiveFloorRoot != null && _preparedFloor != game.ActiveFloorRoot.gameObject)
            {
                _preparedFloor = game.ActiveFloorRoot.gameObject;
                foreach (var s in _preparedFloor.GetComponentsInChildren<LightSwitch>(true))
                    if (s.SwitchToggleClip != null && s.SwitchToggleClip.loadState == AudioDataLoadState.Unloaded) s.SwitchToggleClip.LoadAudioData();
            }

            Vector3 ear = _ear.position;
            int open = 0; float sum = 0f; _nearest = Far;
            for (int i = 0; i < Around; i++)
            {
                float a = i * Mathf.PI * 2f / Around;
                Vector3 dir = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
                _hit[i] = Physics.Raycast(ear, dir, out RaycastHit h, Far, _mask, QueryTriggerInteraction.Ignore);
                _wall[i] = _hit[i] ? Mathf.Max(0.3f, h.distance) : Far;
                _wallPoint[i] = _hit[i] ? h.point : ear + dir * Far;
                if (!_hit[i]) open++;
                sum += Mathf.Min(_wall[i], 40f); _nearest = Mathf.Min(_nearest, _wall[i]);
            }
            _mean = sum / Around;
            bool roof = Physics.Raycast(ear, Vector3.up, out RaycastHit up, Far, _mask, QueryTriggerInteraction.Ignore);
            float below = Physics.Raycast(ear, Vector3.down, out RaycastHit down, Far, _mask, QueryTriggerInteraction.Ignore) ? down.distance : 20f;
            float height = below + (roof ? up.distance : 14f);

            // floor plan as a polygon through the wall points, then Sabine: seconds = 0.161 * volume / absorbed area
            float area = 0f, edge = 0f, step = Mathf.PI * 2f / Around;
            for (int i = 0; i < Around; i++)
            {
                float a = Mathf.Min(_wall[i], 45f), b = Mathf.Min(_wall[(i + 1) % Around], 45f);
                area += 0.5f * a * b * Mathf.Sin(step);
                edge += Mathf.Sqrt(a * a + b * b - 2f * a * b * Mathf.Cos(step));
            }
            float volume = Mathf.Max(3f, area * height), walls = edge * height;
            float lost = area * (roof ? _material.Absorb : 1f) + area * _material.Absorb + walls * Mathf.Lerp(_material.Absorb, 1f, open / (float)Around);
            RoomVolume = volume; Openness = (open + (roof ? 0 : 6)) / (Around + 6f);
            DecaySeconds = _toDecay = Mathf.Clamp(0.161f * volume / Mathf.Max(0.5f, lost), 0.18f, 6.5f);

            // small rooms: short and quiet. Big hard rooms: long and loud
            float size = Mathf.InverseLerp(Mathf.Log(0.25f), Mathf.Log(4f), Mathf.Log(_toDecay));
            _toLate = Mathf.Clamp(Mathf.Lerp(-1500f, -150f, Mathf.Pow(size, 0.75f)) + _material.Wet * 80f - Openness * 900f, -6000f, 150f);
            _toEarly = Mathf.Clamp(Mathf.Lerp(-900f, -1300f, size) + _material.Wet * 60f - Openness * 700f, -6000f, 600f);
            _toPreDelay = Mathf.Clamp(_mean / SoundSpeed, 0.004f, 0.09f);
        }

        private void Apply()
        {
            _zone.room = -1000;
            _zone.roomHF = Mathf.RoundToInt(Mathf.Lerp(-1600f, -100f, _bright));
            _zone.roomLF = 0;
            _zone.decayTime = Mathf.Clamp(_decay, 0.1f, 20f);
            _zone.decayHFRatio = Mathf.Clamp(_bright, 0.1f, 2f);
            _zone.reflections = Mathf.RoundToInt(_early);
            _zone.reflectionsDelay = Mathf.Clamp(_nearest * 2f / SoundSpeed, 0.002f, 0.05f);
            _zone.reverb = Mathf.RoundToInt(_late);
            _zone.reverbDelay = _preDelay;
            _zone.HFReference = 5000f; _zone.LFReference = 250f;
            _zone.diffusion = 100f; _zone.density = 100f;
        }

        // Narrator, recordings, music and room tone are not in the room. Loops that are (lamps, fog) would turn into mud with full reverb.
        private static void KeepFlatSoundDry()
        {
            foreach (var s in FindObjectsByType<AudioSource>(FindObjectsSortMode.None))
            {
                if (s.spatialBlend < 0.15f) { if (s.loop || s.clip == null || s.clip.length > 1.5f) s.bypassReverbZones = true; }
                else if (s.loop && s.reverbZoneMix > 0.99f) s.reverbZoneMix = 0.45f;
            }
        }

        /// <summary>Called for every single sound in the world. In a large hard room it comes back from up to three far walls.</summary>
        public static void Echo(AudioClip clip, Vector3 from, float volume, float pitch)
        {
            var me = Instance;
            if (me == null || me._ear == null || me._material.Echo <= 0f || clip == null || clip.length > 4f || volume < 0.03f) return;
            me._order.Clear();
            for (int i = 0; i < Around; i++) if (me._hit[i] && me._wall[i] >= EchoFrom) me._order.Add(i);
            me._order.Sort((a, b) => me._wall[a].CompareTo(me._wall[b]));
            int used = 0; int first = -99, second = -99;
            foreach (int i in me._order)
            {
                if (used >= 3 || me._alive >= MaxEchoes) break;
                if (Apart(i, first) < 3 || Apart(i, second) < 3) continue;           // from clearly different sides
                Vector3 wall = me._wallPoint[i], ear = me._ear.position;
                float path = Vector3.Distance(from, wall) + Vector3.Distance(wall, ear) - Vector3.Distance(from, ear);
                float delay = path / SoundSpeed;
                if (delay < 0.07f) continue;
                float gain = me._material.Echo * 0.42f * Mathf.Pow(EchoFrom / Mathf.Max(EchoFrom, me._wall[i]), 0.7f) * (1f - 0.25f * used);
                me.Bounce(clip, wall, volume * gain, pitch, delay, me._wall[i]);
                // two parallel walls throw it back once more
                if (used == 0 && me._material.Echo >= 0.7f) me.Bounce(clip, ear * 2f - wall, volume * gain * 0.5f, pitch, delay * 2.1f, me._wall[i] * 1.8f);
                if (used == 0) first = i; else second = i;
                used++;
            }
        }

        private static int Apart(int a, int b) { if (b < 0) return 99; int d = Mathf.Abs(a - b) % Around; return Mathf.Min(d, Around - d); }

        private void Bounce(AudioClip clip, Vector3 at, float volume, float pitch, float delay, float distance)
        {
            if (volume < 0.006f) return;
            var go = new GameObject("SFX_Echo");
            go.transform.position = at;
            var s = go.AddComponent<AudioSource>();
            s.clip = clip; s.volume = volume; s.pitch = pitch * 0.995f; s.spatialBlend = 0.8f; s.spread = 70f; s.priority = 200;
            s.minDistance = Mathf.Max(2f, distance * 1.1f); s.maxDistance = distance * 3f;    // the loss on the way is already in the volume
            s.reverbZoneMix = 1.05f;
            // each metre and each wall takes treble away: without this an echo sounds like the same click twice
            go.AddComponent<AudioLowPassFilter>().cutoffFrequency = Mathf.Lerp(2600f, 900f, Mathf.InverseLerp(EchoFrom, 60f, distance));
            s.PlayDelayed(delay);
            _alive++;
            StartCoroutine(Finish(go, delay + clip.length / Mathf.Max(0.1f, pitch) + 0.15f));
        }

        private System.Collections.IEnumerator Finish(GameObject go, float after)
        {
            yield return new WaitForSeconds(after);
            _alive--;
            if (go != null) Destroy(go);
        }
    }
}
