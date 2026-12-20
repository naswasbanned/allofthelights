using UnityEngine;

namespace AllOfTheLights
{
    public enum NarratorTrigger
    {
        FloorStart,
        FirstSwitch,
        HalfSwitches,
        LastSwitch,
        FogRelease,
        ClosedDoorBlock,
        ElevatorLocked,
        ElevatorRideStart,
        ElevatorEscape,
        PlayerDeath,
        RouteCheese,
        SwitchMoved,
        PlayerInFog,
        MonsterSpotted,
        UncannyDiscovery,
        BrickWallReveal
    }

    public enum NarratorStage
    {
        Helpful = 1,
        FunnyWitty = 2,
        ReactiveTaunting = 3,
        PersonalHostile = 4
    }

    /// <summary>
    /// Event-driven intercom voice line matching the Story & Narrator Google Sheet schema.
    /// </summary>
    [CreateAssetMenu(fileName = "NarratorLine", menuName = "All of the Lights/Narrator Line")]
    public class NarratorLineSO : ScriptableObject
    {
        public string lineId = "NAR-001";
        [Tooltip("Leave empty to allow on any floor, or set floorId (e.g. lobby, floor_1, floor_2).")]
        public string floorIdFilter = "";
        public NarratorTrigger trigger = NarratorTrigger.FloorStart;
        public NarratorStage stage = NarratorStage.Helpful;

        [TextArea(2, 4)]
        public string subtitleText;
        public float delaySeconds = 1.0f;
        public float displayDuration = 4.5f;
        public bool playOncePerFloor = true;

        [Header("Future Voice Acting Hook")]
        public AudioClip voiceClip;
    }
}
