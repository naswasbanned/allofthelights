using System.Collections.Generic;
using UnityEngine;

namespace AllOfTheLights.Editor
{
    public enum PoolChapterType
    {
        Ch01_ArrivalVestibule = 1,
        Ch02_GrandPoolHall = 2,
        Ch03_ArchedColonnade = 3,
        Ch04_LockerCorridor = 4,
        Ch05_ShallowFloodedAtrium = 5,
        Ch06_DrainedBasin = 6,
        Ch07_UnderwaterTunnel = 7,
        Ch08_SteamSaunaRooms = 8,
        Ch09_MezzanineCatwalk = 9,
        Ch10_PillarForestExit = 10
    }

    public enum PoolFloorStyle
    {
        CleanTile,
        WarmTile,
        WadingTile,
        DrainedBasin,
        IndustrialTile,
        CatwalkDeck
    }

    /// <summary>
    /// Single editable data row driving the entire Floor 23 "Serpentine Journey" layout.
    /// Edit this table and run "All of the Lights -> Rebuild Floor 23 (Serpentine Journey)" to reshape the map!
    /// </summary>
    public readonly struct SerpentineWaypoint
    {
        public readonly Vector2 XZ;
        public readonly float FloorY;
        public readonly float Width;
        public readonly float CeilH;
        public readonly PoolChapterType Chapter;
        public readonly PoolFloorStyle FloorStyle;
        public readonly bool EnclosedWalls;
        public readonly bool WaterGuardL;
        public readonly bool WaterGuardR;

        public SerpentineWaypoint(float x, float z, float y, float width, float ceilH,
            PoolChapterType ch, PoolFloorStyle style, bool enclosed, bool guardL = false, bool guardR = false)
        {
            XZ = new Vector2(x, z);
            FloorY = y;
            Width = width;
            CeilH = ceilH;
            Chapter = ch;
            FloorStyle = style;
            EnclosedWalls = enclosed;
            WaterGuardL = guardL;
            WaterGuardR = guardR;
        }
    }

    public readonly struct SerpentineSample
    {
        public readonly Vector3 Pos;
        public readonly Vector3 Tangent;
        public readonly Vector3 Right;
        public readonly float ArcS;
        public readonly float Width;
        public readonly float CeilH;
        public readonly PoolChapterType Chapter;
        public readonly PoolFloorStyle FloorStyle;
        public readonly bool EnclosedWalls;
        public readonly bool WaterGuardL;
        public readonly bool WaterGuardR;

        public SerpentineSample(Vector3 pos, Vector3 tan, float s, float w, float h,
            PoolChapterType ch, PoolFloorStyle st, bool enc, bool gL, bool gR)
        {
            Pos = pos;
            Tangent = tan.normalized;
            Right = Vector3.Cross(Vector3.up, Tangent).normalized;
            ArcS = s;
            Width = w;
            CeilH = h;
            Chapter = ch;
            FloorStyle = st;
            EnclosedWalls = enc;
            WaterGuardL = gL;
            WaterGuardR = gR;
        }
    }

    /// <summary>
    /// Authoritative data-driven centerline table for Floor 23 "Serpentine Journey" (~615 m, 10 chapters, 8+ hairpin turns).
    /// Changing coordinates/widths/heights here procedurally rebuilds floors, walls, ceilings, water guards, arches & landmarks.
    /// </summary>
    public static class PoolSerpentineLayout
    {
        public static readonly Vector3 EntryElevatorPos = new Vector3(-76.0f, 0.0f, -14.50f);
        public const float EntryElevatorYaw = -90f; // opens +Z North at Z = -13.0
        public static readonly Vector3 SpawnPos = new Vector3(-76.0f, 0.05f, -10.50f);
        public const float SpawnYaw = 0f;

        // ExitLift at far NW behind sealed Ch 10 Z=84 + Z=105 walls, opening West (-X) into 10m alcove!
        public static readonly Vector3 ExitElevatorPos = new Vector3(-43.50f, 0.0f, 108.0f);
        public const float ExitElevatorYaw = 180f; // opens -X West at X = -45.0

        /// <summary>
        /// Editable 10-chapter serpentine control table.
        /// Every straight/corner segment is auto-subdivided into smooth walkable ribbons + stairs where FloorY changes.
        /// </summary>
        public static readonly SerpentineWaypoint[] Waypoints = new[]
        {
            // Ch 1: Arrival Vestibule (~26m, orthogonal low 3.0m compression -> opens East into Grand Pool Hall!)
            new SerpentineWaypoint(-76f, -12.6f, 0.00f, 4.2f, 3.0f, PoolChapterType.Ch01_ArrivalVestibule, PoolFloorStyle.WarmTile, true),
            new SerpentineWaypoint(-76f,   0.0f, 0.00f, 4.2f, 3.0f, PoolChapterType.Ch01_ArrivalVestibule, PoolFloorStyle.WarmTile, true),
            new SerpentineWaypoint(-64f,   0.0f, 0.00f, 4.2f, 3.2f, PoolChapterType.Ch01_ArrivalVestibule, PoolFloorStyle.WarmTile, true),

            // Ch 2: Grand Pool Hall (~78m, monumental 10.6m release, uniform 8.0m curved open-water deck!)
            new SerpentineWaypoint(-58f,   0.0f, 0.00f, 8.0f, 10.6f, PoolChapterType.Ch02_GrandPoolHall, PoolFloorStyle.CleanTile, false, true, true),
            new SerpentineWaypoint(-34f,   4.0f, 0.00f, 8.0f, 10.6f, PoolChapterType.Ch02_GrandPoolHall, PoolFloorStyle.CleanTile, false, true, true),
            new SerpentineWaypoint( -4f,   6.0f, 0.00f, 8.0f, 10.6f, PoolChapterType.Ch02_GrandPoolHall, PoolFloorStyle.CleanTile, false, true, true),
            new SerpentineWaypoint( 16f,  12.0f, 0.00f, 8.0f, 10.6f, PoolChapterType.Ch02_GrandPoolHall, PoolFloorStyle.CleanTile, false, true, true),

            // Hairpin #1 -> Ch 3: Arched Colonnade Causeway (~68m, uniform 4.8m narrow arched bridge over deep water!)
            new SerpentineWaypoint( 16f,  26.0f, 0.00f, 4.8f, 10.6f, PoolChapterType.Ch03_ArchedColonnade, PoolFloorStyle.CleanTile, false, true, true),
            new SerpentineWaypoint(-14f,  28.0f, 0.00f, 4.8f, 10.6f, PoolChapterType.Ch03_ArchedColonnade, PoolFloorStyle.CleanTile, false, true, true),
            new SerpentineWaypoint(-44f,  26.0f, 0.00f, 4.8f, 10.6f, PoolChapterType.Ch03_ArchedColonnade, PoolFloorStyle.CleanTile, false, true, true),

            // Hairpin #2 -> Ch 4: Locker Winding Corridor (~56m, orthogonal low 3.0m compression, lockers, Switch #1!)
            new SerpentineWaypoint(-58f,  26.0f, 0.00f, 4.0f, 3.0f, PoolChapterType.Ch04_LockerCorridor, PoolFloorStyle.WarmTile, true),
            new SerpentineWaypoint(-58f,  42.0f, 0.00f, 4.0f, 3.0f, PoolChapterType.Ch04_LockerCorridor, PoolFloorStyle.WarmTile, true),
            new SerpentineWaypoint(-36.8f, 42.0f, 0.00f, 4.0f, 3.0f, PoolChapterType.Ch04_LockerCorridor, PoolFloorStyle.WarmTile, true),
            new SerpentineWaypoint(-36.8f, 54.0f, 0.00f, 4.0f, 3.2f, PoolChapterType.Ch04_LockerCorridor, PoolFloorStyle.WarmTile, true),

            // Ch 5: Shallow Flooded Atrium (~80m, 10.6m skylight release, uniform 9.6m ankle-deep wading floor Y=-0.22m!)
            new SerpentineWaypoint(-26f,  54.0f, -0.22f, 9.6f, 10.6f, PoolChapterType.Ch05_ShallowFloodedAtrium, PoolFloorStyle.WadingTile, false, true, true),
            new SerpentineWaypoint( 14f,  56.0f, -0.22f, 9.6f, 10.6f, PoolChapterType.Ch05_ShallowFloodedAtrium, PoolFloorStyle.WadingTile, false, true, true),
            new SerpentineWaypoint( 46f,  54.0f, -0.22f, 9.6f, 10.6f, PoolChapterType.Ch05_ShallowFloodedAtrium, PoolFloorStyle.WadingTile, false, true, true),

            // Hairpin #3 -> Ch 6: Descent into the Drained Basin (~58m, cardinal entry -> straight South stairs to Y=-2.20m dry basin, Trace #3!)
            new SerpentineWaypoint( 54f,  54.0f,  0.00f, 6.8f, 10.6f, PoolChapterType.Ch06_DrainedBasin, PoolFloorStyle.DrainedBasin, true),
            new SerpentineWaypoint( 54f,  46.0f,  0.00f, 6.8f, 10.6f, PoolChapterType.Ch06_DrainedBasin, PoolFloorStyle.DrainedBasin, true),
            new SerpentineWaypoint( 54f,  34.0f, -2.20f, 6.8f, 10.6f, PoolChapterType.Ch06_DrainedBasin, PoolFloorStyle.DrainedBasin, true),
            new SerpentineWaypoint( 54f,  22.0f, -2.20f, 6.8f, 10.6f, PoolChapterType.Ch06_DrainedBasin, PoolFloorStyle.DrainedBasin, true),
            new SerpentineWaypoint( 34f,  22.0f, -2.20f, 6.8f, 10.6f, PoolChapterType.Ch06_DrainedBasin, PoolFloorStyle.DrainedBasin, true),

            // Hairpin #4 -> Ch 7: Under-Water Service Tunnel (~46m, orthogonal Y=-2.20m, watertight underwater viewing glass, Switch #2!)
            new SerpentineWaypoint( 34f,   4.0f, -2.20f, 4.0f, 3.2f, PoolChapterType.Ch07_UnderwaterTunnel, PoolFloorStyle.IndustrialTile, true),
            new SerpentineWaypoint( 62f,   4.0f, -2.20f, 4.0f, 3.2f, PoolChapterType.Ch07_UnderwaterTunnel, PoolFloorStyle.IndustrialTile, true),

            // Hairpin #5 -> Ch 8: Steam & Sauna Tile Rooms (~64m, strictly orthogonal mosaic bays + straight North stair climb Y=-2.20->0!)
            new SerpentineWaypoint( 72f,   4.0f, -2.20f, 4.2f, 3.4f, PoolChapterType.Ch08_SteamSaunaRooms, PoolFloorStyle.WarmTile, true),
            new SerpentineWaypoint( 72f,  22.0f,  0.00f, 4.2f, 3.4f, PoolChapterType.Ch08_SteamSaunaRooms, PoolFloorStyle.WarmTile, true),
            new SerpentineWaypoint( 72f,  46.0f,  0.00f, 4.4f, 3.4f, PoolChapterType.Ch08_SteamSaunaRooms, PoolFloorStyle.WarmTile, true),
            new SerpentineWaypoint( 72f,  72.0f,  0.00f, 4.4f, 3.4f, PoolChapterType.Ch08_SteamSaunaRooms, PoolFloorStyle.WarmTile, true),
            new SerpentineWaypoint( 68f,  72.0f,  0.00f, 4.4f, 3.4f, PoolChapterType.Ch08_SteamSaunaRooms, PoolFloorStyle.WarmTile, true),

            // Hairpin #6 -> Ch 9: Mezzanine Catwalk (~90m, strictly cardinal West stair climb along Z=72 -> supported Y=+6.0m catwalk -> cardinal North descent!)
            new SerpentineWaypoint( 62f,  72.0f,  0.00f, 4.2f, 10.6f, PoolChapterType.Ch09_MezzanineCatwalk, PoolFloorStyle.CatwalkDeck, false, true, true),
            new SerpentineWaypoint( 42f,  72.0f,  6.00f, 4.2f, 4.6f,  PoolChapterType.Ch09_MezzanineCatwalk, PoolFloorStyle.CatwalkDeck, false, true, true),
            new SerpentineWaypoint(  6f,  72.0f,  6.00f, 4.2f, 4.6f,  PoolChapterType.Ch09_MezzanineCatwalk, PoolFloorStyle.CatwalkDeck, false, true, true),
            new SerpentineWaypoint(-20f,  72.0f,  6.00f, 4.2f, 4.6f,  PoolChapterType.Ch09_MezzanineCatwalk, PoolFloorStyle.CatwalkDeck, false, true, true),
            new SerpentineWaypoint(-20f,  76.0f,  6.00f, 4.2f, 4.6f,  PoolChapterType.Ch09_MezzanineCatwalk, PoolFloorStyle.CatwalkDeck, false, true, true),

            // Hairpin #7 -> Ch 10: Pillar Forest & Hidden Exit (~92m, cardinal North descent through Z=84 portal -> Pillar Forest -> sealed 10m Exit Alcove!)
            new SerpentineWaypoint(-20f,  92.0f,  0.00f, 4.8f, 8.6f, PoolChapterType.Ch10_PillarForestExit, PoolFloorStyle.CleanTile, true),
            new SerpentineWaypoint(-62f,  92.0f,  0.00f, 9.0f, 8.6f, PoolChapterType.Ch10_PillarForestExit, PoolFloorStyle.CleanTile, true),
            new SerpentineWaypoint(-62f, 102.0f,  0.00f, 4.8f, 4.0f, PoolChapterType.Ch10_PillarForestExit, PoolFloorStyle.CleanTile, true),
            new SerpentineWaypoint(-54.5f,102.0f, 0.00f, 4.2f, 3.6f, PoolChapterType.Ch10_PillarForestExit, PoolFloorStyle.CleanTile, true),
            new SerpentineWaypoint(-54.5f,108.0f, 0.00f, 4.2f, 3.4f, PoolChapterType.Ch10_PillarForestExit, PoolFloorStyle.CleanTile, true),
            new SerpentineWaypoint(-45.5f,108.0f, 0.00f, 4.2f, 3.4f, PoolChapterType.Ch10_PillarForestExit, PoolFloorStyle.CleanTile, true),
        };

        /// <summary>
        /// Subdivides Waypoints into uniform arc-length samples (~2.0m spacing) with exact tangents & chapter metadata.
        /// </summary>
        public static List<SerpentineSample> SampleCenterline(float targetStep = 2.0f)
        {
            var list = new List<SerpentineSample>();
            float arc = 0f;
            for (int i = 0; i < Waypoints.Length - 1; i++)
            {
                var a = Waypoints[i];
                var b = Waypoints[i + 1];
                Vector3 pa = new Vector3(a.XZ.x, a.FloorY, a.XZ.y);
                Vector3 pb = new Vector3(b.XZ.x, b.FloorY, b.XZ.y);
                float segLen = Vector3.Distance(pa, pb);
                int steps = Mathf.Max(1, Mathf.CeilToInt(segLen / targetStep));
                Vector3 tan = (pb - pa);
                tan.y = 0f;
                if (tan.sqrMagnitude < 0.0001f) tan = Vector3.forward;
                tan.Normalize();

                int startS = (i == 0) ? 0 : 1;
                for (int s = startS; s <= steps; s++)
                {
                    float t = s / (float)steps;
                    Vector3 p = Vector3.Lerp(pa, pb, t);
                    float w = Mathf.Lerp(a.Width, b.Width, t);
                    float h = Mathf.Lerp(a.CeilH, b.CeilH, t);
                    var ch = (t < 0.5f) ? a.Chapter : b.Chapter;
                    var st = (t < 0.5f) ? a.FloorStyle : b.FloorStyle;
                    bool enc = (t < 0.5f) ? a.EnclosedWalls : b.EnclosedWalls;
                    bool gL = (t < 0.5f) ? a.WaterGuardL : b.WaterGuardL;
                    bool gR = (t < 0.5f) ? a.WaterGuardR : b.WaterGuardR;
                    if (list.Count > 0) arc += Vector3.Distance(list[list.Count - 1].Pos, p);
                    list.Add(new SerpentineSample(p, tan, arc, w, h, ch, st, enc, gL, gR));
                }
            }
            return list;
        }

        public static (float totalLen, float straightDist, float ratio, int turns120, Dictionary<PoolChapterType, float> chLens) ComputeMetrics()
        {
            var chLens = new Dictionary<PoolChapterType, float>();
            float total = 0f;
            for (int i = 0; i < Waypoints.Length - 1; i++)
            {
                var a = Waypoints[i];
                var b = Waypoints[i + 1];
                float d = Vector3.Distance(new Vector3(a.XZ.x, a.FloorY, a.XZ.y), new Vector3(b.XZ.x, b.FloorY, b.XZ.y));
                total += d;
                var ch = b.Chapter;
                if (!chLens.ContainsKey(ch)) chLens[ch] = 0f;
                chLens[ch] += d;
            }
            // Count macro hairpin/switchback reversals >= 120 deg by merging near-collinear legs (<45 deg)
            // and detecting reversals >= 120 deg across consecutive legs or 1-connector U-turns!
            var legs = new List<Vector2>();
            for (int i = 0; i < Waypoints.Length - 1; i++)
            {
                Vector2 seg = Waypoints[i + 1].XZ - Waypoints[i].XZ;
                if (seg.magnitude < 2f) continue;
                if (legs.Count > 0 && Vector2.Angle(legs[legs.Count - 1], seg) < 42f)
                    legs[legs.Count - 1] += seg;
                else
                    legs.Add(seg);
            }
            int turns120 = 0;
            for (int k = 0; k < legs.Count - 1; k++)
            {
                if (legs[k].magnitude < 7f) continue;
                if (Vector2.Angle(legs[k], legs[k + 1]) >= 120f)
                {
                    turns120++;
                }
                else if (k + 2 < legs.Count && legs[k + 1].magnitude <= 68f && legs[k + 2].magnitude >= 7f
                         && Vector2.Angle(legs[k], legs[k + 2]) >= 120f)
                {
                    turns120++;
                    k++;
                }
                else if (k + 3 < legs.Count && legs[k + 1].magnitude <= 20f && legs[k + 2].magnitude <= 20f
                         && legs[k + 3].magnitude >= 7f && Vector2.Angle(legs[k], legs[k + 3]) >= 120f)
                {
                    turns120++;
                    k += 2;
                }
            }
            float straight = Vector3.Distance(SpawnPos, ExitElevatorPos);
            return (total, straight, straight > 0.1f ? total / straight : 0f, turns120, chLens);
        }
    }
}
