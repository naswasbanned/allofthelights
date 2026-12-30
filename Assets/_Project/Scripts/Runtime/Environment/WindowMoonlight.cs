using UnityEngine;

namespace AllOfTheLights
{
    /// <summary>
    /// Light that falls through a window at night. The whole building shares ONE moon: windows on its side get a clear, window-shaped patch that slants
    /// the same way everywhere, windows on the other sides only a dim glow from the sky. Set up by "All of the Lights/Polish/Sync Window Moonlight".
    /// </summary>
    [RequireComponent(typeof(Light))]
    public class WindowMoonlight : MonoBehaviour
    {
        /// <summary>The way the moonlight travels: from high in the south-east, 30 degrees above the horizon.</summary>
        public static readonly Vector3 MoonTravel = new Vector3(-0.60f, -0.50f, 0.62f).normalized;

        [Tooltip("The floor's moonlight intensity is multiplied by this: the moon stands further away from the window than the glow.")]
        public float gain = 1f;

        /// <summary>True when the moon can shine into a window that faces the room in this direction.</summary>
        public static bool SeesMoon(Vector3 intoRoom) => Vector3.Dot(MoonTravel, intoRoom.normalized) > 0.25f;
    }
}
