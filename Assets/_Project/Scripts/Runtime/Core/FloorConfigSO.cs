using UnityEngine;

namespace AllOfTheLights
{
    [CreateAssetMenu(fileName = "FloorConfig", menuName = "All of the Lights/Floor Config")]
    public class FloorConfigSO : ScriptableObject
    {
        [Header("Identity")]
        public string presetName = "Act1_Floor3";
        [TextArea(2, 4)]
        public string description = "Tense Floor 3 pace: noticeable fog wave closing toward the elevator.";

        [Header("Player Movement")]
        public float walkSpeed = 3.5f;
        public float sprintSpeed = 6.3f;
        public float crouchSpeed = 1.9f;
        public float mouseSensitivity = 0.14f;
        public float standHeight = 1.8f;
        public float crouchHeight = 1.05f;
        public float standCameraY = 1.62f;
        public float crouchCameraY = 0.90f;

        [Header("Lighting & Trilight Gradient Darkness")]
        public Color ambientLitSky = ArtPalette.AmbientLitSky;
        public Color ambientLitEquator = ArtPalette.AmbientLitEquator;
        public Color ambientLitGround = ArtPalette.AmbientLitGround;

        public Color ambientDarkSky = ArtPalette.AmbientDarkSky;
        public Color ambientDarkEquator = ArtPalette.AmbientDarkEquator;
        public Color ambientDarkGround = ArtPalette.AmbientDarkGround;

        public float moonlightIntensity = 6.2f;
        public float flashlightIntensity = 42f;
        public float flashlightRange = 24f;
        public float flashlightSpotAngle = 60f;

        [Header("Fog Flood-Fill Threat")]
        [Tooltip("Cells per second the fog wave advances through open corridors.")]
        public float fogSpreadSpeed = 2.1f;
        [Tooltip("Seconds a closed door holds back advancing fog before it seeps through.")]
        public float closedDoorDelaySeconds = 2.5f;
        [Tooltip("Total cumulative seconds inside fog before death (no recovery until floor end).")]
        public float fogDrainSecondsToDeath = 4.0f;
        [Tooltip("Distinct pale cold tint so fog reads clearly against dark indigo ambient rooms.")]
        public Color fogBodyColor = ArtPalette.FogBody;
        public Color fogEdgeColor = ArtPalette.FogEdge;

        [Header("Elevator")]
        public float elevatorDoorCloseDuration = 1.4f;

        [Header("HUD")]
        public float switchHudRevealSeconds = 2.3f;

        [Header("Future Story / Rule Hooks")]
        public bool spawnMonstersAtStart = false;
        public string[] activeRuleIds;
    }
}
