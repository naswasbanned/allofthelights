using System.Collections.Generic;
using UnityEngine;

namespace AllOfTheLights
{
    /// <summary>
    /// Placed on the root of each floor layout prefab so the persistent GameLoopManager & FogFloodFillSystem
    /// can cleanly discover and swap floor elements during elevator rides with zero stale references.
    /// </summary>
    public class FloorInstanceRoot : MonoBehaviour
    {
        [SerializeField] private List<LightSwitch> switches = new List<LightSwitch>();
        [SerializeField] private List<DoorController> doors = new List<DoorController>();
        [SerializeField] private List<FogVent> fogVents = new List<FogVent>();
        [SerializeField] private List<ExitSignController> exitSigns = new List<ExitSignController>();
        [SerializeField] private List<Light> moonlightLights = new List<Light>();
        [SerializeField] private Transform customSpawnPoint;

        public List<LightSwitch> Switches => switches;
        public List<DoorController> Doors => doors;
        public List<FogVent> FogVents => fogVents;
        public List<ExitSignController> ExitSigns => exitSigns;
        public List<Light> MoonlightLights => moonlightLights;
        public Transform CustomSpawnPoint => customSpawnPoint;

        public void SetReferences(
            List<LightSwitch> switchList,
            List<DoorController> doorList,
            List<FogVent> ventList,
            List<ExitSignController> signList,
            List<Light> moonLights,
            Transform spawn = null)
        {
            switches = switchList ?? new List<LightSwitch>();
            doors = doorList ?? new List<DoorController>();
            fogVents = ventList ?? new List<FogVent>();
            exitSigns = signList ?? new List<ExitSignController>();
            moonlightLights = moonLights ?? new List<Light>();
            customSpawnPoint = spawn;
        }

        public void AutoCollectIfEmpty()
        {
            if (switches.Count == 0) switches.AddRange(GetComponentsInChildren<LightSwitch>(true));
            if (doors.Count == 0) doors.AddRange(GetComponentsInChildren<DoorController>(true));
            if (fogVents.Count == 0) fogVents.AddRange(GetComponentsInChildren<FogVent>(true));
            if (exitSigns.Count == 0) exitSigns.AddRange(GetComponentsInChildren<ExitSignController>(true));
        }
    }
}
