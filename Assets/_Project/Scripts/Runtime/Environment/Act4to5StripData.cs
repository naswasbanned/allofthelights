using UnityEngine;

namespace AllOfTheLights
{
    /// <summary>
    /// Stores precomputed average RGB slice colors for the Act 4->5 vertical scroll strip
    /// so the cabin sweep light matches the strip seamlessly without CPU texture reads.
    /// </summary>
    [CreateAssetMenu(fileName = "Act4to5StripData", menuName = "All of the Lights/Act 4-5 Strip Data")]
    public class Act4to5StripData : ScriptableObject
    {
        public string[] orderedFileNames;
        public Color[] sliceAverageColors;

        public Color SampleColor(float scrollV)
        {
            if (sliceAverageColors == null || sliceAverageColors.Length == 0)
                return new Color(0.55f, 0.58f, 0.62f, 1f);

            int count = sliceAverageColors.Length;
            float f = Mathf.Repeat(1f - Mathf.Repeat(scrollV, 1f), 1f) * count;
            int i0 = Mathf.FloorToInt(f) % count;
            int i1 = (i0 + 1) % count;
            float t = f - Mathf.Floor(f);
            return Color.Lerp(sliceAverageColors[i0], sliceAverageColors[i1], t);
        }
    }
}
