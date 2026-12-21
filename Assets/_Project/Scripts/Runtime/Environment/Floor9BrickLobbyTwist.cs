using System.Collections.Generic;
using UnityEngine;

namespace AllOfTheLights
{
    /// <summary>
    /// Act 2 Climax Setpiece (User's Floor 9 Dev Note):
    /// Player arrives back in what looks like the warm Hotel Lobby. As they walk East away from the
    /// elevator toward the main glass entrance, the lighting/ambience progressively twists eerie & dark,
    /// and once they approach the main exit, the glass facade slams into SOLID BRICKS — forcing them
    /// back into the elevator!
    /// </summary>
    public class Floor9BrickLobbyTwist : MonoBehaviour
    {
        [SerializeField] private List<GameObject> glassFacadeObjects = new List<GameObject>();
        [SerializeField] private List<GameObject> brickReplacementObjects = new List<GameObject>();
        [SerializeField] private List<Light> lobbyLights = new List<Light>();
        [SerializeField] private float twistStartX = -9.5f;
        [SerializeField] private float brickTriggerX = 0.6f;

        private readonly List<float> _baseIntensities = new List<float>();
        private readonly List<Color> _baseColors = new List<Color>();
        private bool _bricksTriggered;
        private float _twistFactor;

        public bool BricksTriggered => _bricksTriggered;

        public void Configure(List<GameObject> glassObjs, List<GameObject> brickObjs, List<Light> lights)
        {
            glassFacadeObjects = glassObjs ?? new List<GameObject>();
            brickReplacementObjects = brickObjs ?? new List<GameObject>();
            lobbyLights = lights ?? new List<Light>();
        }

        private void Awake()
        {
            _baseIntensities.Clear();
            _baseColors.Clear();
            foreach (var l in lobbyLights)
            {
                _baseIntensities.Add(l != null ? l.intensity : 18f);
                _baseColors.Add(l != null ? l.color : ArtPalette.LightOffice);
            }

            foreach (var g in glassFacadeObjects)
                if (g != null) g.SetActive(true);
            foreach (var b in brickReplacementObjects)
                if (b != null) b.SetActive(false);
        }

        private void Start()
        {
            // Keep elevator locked until player walks out toward the main exit and discovers the brick wall trap!
            var elev = FindFirstObjectByType<ElevatorController>();
            elev?.PrepareForFloor("L", unlockedAtStart: false, currentFloorIndex: 10);
        }

        private void Update()
        {
            var glm = GameLoopManager.Instance;
            if (glm == null || glm.Player == null) return;

            float px = glm.Player.transform.position.x;
            float desiredTwist = _bricksTriggered
                ? 1f
                : Mathf.Clamp01(Mathf.InverseLerp(twistStartX, brickTriggerX, px));

            _twistFactor = Mathf.MoveTowards(_twistFactor, desiredTwist, Time.deltaTime * (_bricksTriggered ? 2.4f : 0.9f));

            // Progressively twist lobby lights & ambient from warm hotel -> eerie crimson-green uncanny dread (still clearly readable!)
            for (int i = 0; i < lobbyLights.Count; i++)
            {
                var l = lobbyLights[i];
                if (l == null) continue;
                Color twisted = Color.Lerp(ArtPalette.LightUncannyGreen, ArtPalette.SignalDanger, 0.48f);
                l.color = Color.Lerp(_baseColors[i], twisted, _twistFactor);
                float flicker = _twistFactor > 0.35f
                    ? (0.82f + 0.18f * Mathf.Sin(Time.time * (8f + i * 3.1f)))
                    : 1f;
                l.intensity = _baseIntensities[i] * Mathf.Lerp(1f, 0.62f, _twistFactor) * flicker;
            }

            if (_twistFactor > 0.05f)
            {
                RenderSettings.ambientSkyColor = Color.Lerp(ArtPalette.AmbientLitSky, new Color(0.16f, 0.10f, 0.11f), _twistFactor);
                RenderSettings.ambientEquatorColor = Color.Lerp(ArtPalette.AmbientLitEquator, new Color(0.11f, 0.07f, 0.08f), _twistFactor);
                RenderSettings.ambientGroundColor = Color.Lerp(ArtPalette.AmbientLitGround, new Color(0.05f, 0.03f, 0.04f), _twistFactor);
            }

            // Trigger brick-wall seal once player walks deep toward the main hotel exit!
            if (!_bricksTriggered && px >= brickTriggerX)
            {
                _bricksTriggered = true;
                foreach (var g in glassFacadeObjects)
                    if (g != null) g.SetActive(false);
                foreach (var b in brickReplacementObjects)
                    if (b != null) b.SetActive(true);

                ProceduralAudioBank.PlayLockedRattle(new Vector3(6f, 1.5f, -6f));
                var elev = FindFirstObjectByType<ElevatorController>();
                elev?.UnlockEscape();
                glm.Narrator?.Trigger(NarratorTrigger.BrickWallReveal);
            }
        }
    }
}
