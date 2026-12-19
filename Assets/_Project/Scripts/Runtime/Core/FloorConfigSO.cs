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

        [Header("Lighting & Darkness")]
        public Color ambientLitColor = new Color(0.24f, 0.27f, 0.34f, 1f);
        public Color ambientDarkColor = new Color(0.032f, 0.042f, 0.062f, 1f);
        public float moonlightIntensity = 0.42f;
        public float flashlightIntensity = 36f;
        public float flashlightRange = 22f;
        public float flashlightSpotAngle = 56f;

        [Header("Fog Flood-Fill Threat")]
        [Tooltip("Cells per second the fog wave advances through open corridors.")]
        public float fogSpreadSpeed = 2.5f;
        [Tooltip("Seconds a closed door holds back advancing fog before it seeps through.")]
        public float closedDoorDelaySeconds = 2.5f;
        [Tooltip("Total cumulative seconds inside fog before death (no recovery until floor end).")]
        public float fogDrainSecondsToDeath = 4.0f;
        [Tooltip("Distinct pale cold tint so fog reads clearly against dark ambient rooms.")]
        public Color fogBodyColor = new Color(0.26f, 0.36f, 0.39f, 0.88f);
        public Color fogEdgeColor = new Color(0.46f, 0.62f, 0.64f, 0.95f);

        [Header("Elevator")]
        public float elevatorDoorCloseDuration = 1.4f;

        [Header("HUD")]
        public float switchHudRevealSeconds = 2.3f;

        [Header("Future Story / Rule Hooks")]
        public bool spawnMonstersAtStart = false;
        public string[] activeRuleIds;
    }
}
