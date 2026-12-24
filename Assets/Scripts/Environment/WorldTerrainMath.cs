using BharatOpenWorld.Core;

namespace BharatOpenWorld.Environment
{
    public enum BiomeKind
    {
        VillageGround = 0,
        AsphaltRoad = 1,
        DirtRoad = 2,
        GrassField = 3,
        FarmCrop = 4,
        HillSlope = 5,
        RiverBed = 6
    }

    /// <summary>
    /// Deterministic pure C# heightfield and road-flattening math for the Indian village vertical slice.
    /// Guarantees flat, flush foundations inside the village and along road corridors while rising into scenic hills.
    /// </summary>
    public static class WorldTerrainMath
    {
        public const float WaterLevelY = -1.6f;
        public const float RoadHalfWidthMain = 4.5f;   // 9m two-lane village asphalt highway
        public const float RoadHalfWidthCross = 3.8f;  // 7.6m crossroad
        public const float RoadHalfWidthDirt = 2.6f;   // 5.2m dirt loop road
        public const float RiverCenterZ = -58f;
        public const float RiverHalfWidth = 9.5f;

        /// <summary>
        /// Distance to nearest asphalt main road centerline (N-S road at X=0, E-W road at Z=0).
        /// </summary>
        public static float DistanceToMainAsphaltRoad(float x, float z)
        {
            // N-S highway runs along X=0 from Z=-145 to +145.
            float dNS = MathUtil.Abs(x);
            if (z < -145f) dNS = MathUtil.Sqrt(x * x + (z + 145f) * (z + 145f));
            else if (z > 145f) dNS = MathUtil.Sqrt(x * x + (z - 145f) * (z - 145f));

            // E-W village road runs along Z=0 from X=-120 to +120.
            float dEW = MathUtil.Abs(z);
            if (x < -120f) dEW = MathUtil.Sqrt((x + 120f) * (x + 120f) + z * z);
            else if (x > 120f) dEW = MathUtil.Sqrt((x - 120f) * (x - 120f) + z * z);

            return MathUtil.Min(dNS, dEW);
        }

        /// <summary>
        /// Distance to rectangular village/farm dirt loop road connecting fields around the settlement.
        /// </summary>
        public static float DistanceToDirtLoopRoad(float x, float z)
        {
            // Dirt loop: X in [-48, 48], Z in [-34, 48].
            float minX = -48f, maxX = 48f, minZ = -34f, maxZ = 48f;

            float dLeft = DistanceToSegment(x, z, minX, minZ, minX, maxZ);
            float dRight = DistanceToSegment(x, z, maxX, minZ, maxX, maxZ);
            float dBottom = DistanceToSegment(x, z, minX, minZ, maxX, minZ);
            float dTop = DistanceToSegment(x, z, minX, maxZ, maxX, maxZ);
            return MathUtil.Min(MathUtil.Min(dLeft, dRight), MathUtil.Min(dBottom, dTop));
        }

        public static float GetRiverCenterZ(float x)
        {
            return RiverCenterZ + (float)System.Math.Sin(x * 0.032) * 8.5f + (float)System.Math.Cos(x * 0.015) * 3.0f;
        }

        public static float DistanceToRiverCenter(float x, float z)
        {
            return MathUtil.Abs(z - GetRiverCenterZ(x));
        }

        public static bool IsOnBridge(float x, float z)
        {
            float riverZ = GetRiverCenterZ(x);
            return MathUtil.Abs(x) <= RoadHalfWidthMain + 1.8f && MathUtil.Abs(z - riverZ) <= RiverHalfWidth + 6.5f;
        }

        /// <summary>
        /// Samples continuous terrain height in world meters.
        /// </summary>
        public static float SampleHeight(float x, float z)
        {
            float distOrigin = MathUtil.Sqrt(x * x + z * z);

            // Base gentle countryside undulation outside central village basin.
            float undulation =
                (float)System.Math.Sin(x * 0.025 + 0.4) * (float)System.Math.Cos(z * 0.022 - 0.3) * 1.4f +
                (float)System.Math.Sin(x * 0.06 - z * 0.05) * 0.45f;

            // Keep central village & farms very flat (radius 58m flat, blending out to 95m).
            float flatBlend = MathUtil.SmoothStep(56f, 102f, distOrigin);
            float height = undulation * flatBlend;

            // Scenic surrounding hills/mountains ring (Aravalli / Deccan inspired ridge).
            float hillStart = 96f;
            float hillBlend = MathUtil.SmoothStep(hillStart, 165f, distOrigin);
            float ridgeNoise =
                0.55f +
                0.30f * (float)System.Math.Sin(x * 0.038 + z * 0.021) +
                0.22f * (float)System.Math.Cos(x * 0.027 - z * 0.044) +
                0.15f * (float)System.Math.Sin(x * 0.08 + z * 0.06);
            float hillHeight = hillBlend * hillBlend * 24f * MathUtil.Clamp(ridgeNoise, 0.25f, 1.35f);
            height += hillHeight;

            // Flatten the N-S and E-W asphalt highway corridors smoothly so cars drive smoothly.
            float dMain = DistanceToMainAsphaltRoad(x, z);
            if (dMain < RoadHalfWidthMain + 8f)
            {
                float roadMask = 1f - MathUtil.SmoothStep(RoadHalfWidthMain + 1.2f, RoadHalfWidthMain + 8f, dMain);
                // Outside river bank, roads stay cleanly near y=0 (gently climbing near far hills).
                float farClimb = MathUtil.SmoothStep(110f, 160f, MathUtil.Abs(z)) * 2.5f;
                height = MathUtil.Lerp(height, farClimb, roadMask);
            }

            // Carve shallow river channel across the south side.
            float riverDist = DistanceToRiverCenter(x, z);
            if (riverDist < RiverHalfWidth + 10f)
            {
                float bankMask = 1f - MathUtil.SmoothStep(RiverHalfWidth - 1.5f, RiverHalfWidth + 10f, riverDist);
                float bedTarget = -3.4f + (riverDist / (RiverHalfWidth + 10f)) * 0.7f;
                // Keep bridge abutment high on road X=0 (bridge deck spans over the carved riverbed).
                height = MathUtil.Lerp(height, bedTarget, bankMask);
            }

            // Flatten dirt loop corridor gently.
            float dDirt = DistanceToDirtLoopRoad(x, z);
            if (dDirt < RoadHalfWidthDirt + 4.5f && riverDist > RiverHalfWidth + 3f)
            {
                float dirtMask = 1f - MathUtil.SmoothStep(RoadHalfWidthDirt + 0.5f, RoadHalfWidthDirt + 4.5f, dDirt);
                height = MathUtil.Lerp(height, 0f, dirtMask * 0.9f);
            }

            return height;
        }

        public static BiomeKind ClassifyBiome(float x, float z)
        {
            float riverDist = DistanceToRiverCenter(x, z);
            float dMain = DistanceToMainAsphaltRoad(x, z);
            if (dMain <= RoadHalfWidthMain) return BiomeKind.AsphaltRoad;

            if (riverDist <= RiverHalfWidth + 1.5f) return BiomeKind.RiverBed;

            if (DistanceToDirtLoopRoad(x, z) <= RoadHalfWidthDirt) return BiomeKind.DirtRoad;

            // Agricultural field plots in NE and NW outer village quadrants.
            if (IsInFarmPlot(x, z)) return BiomeKind.FarmCrop;

            float h = SampleHeight(x, z);
            if (h > 4.2f) return BiomeKind.HillSlope;

            if (MathUtil.Abs(x) < 42f && z > -28f && z < 42f) return BiomeKind.VillageGround;

            return BiomeKind.GrassField;
        }

        public static bool IsInFarmPlot(float x, float z)
        {
            bool eastFarm = x >= 56f && x <= 96f && z >= 12f && z <= 68f;
            bool westFarm = x >= -96f && x <= -56f && z >= 12f && z <= 62f;
            return eastFarm || westFarm;
        }

        public static float DistanceToSegment(float px, float py, float ax, float ay, float bx, float by)
        {
            float abx = bx - ax;
            float aby = by - ay;
            float apx = px - ax;
            float apy = py - ay;
            float denom = abx * abx + aby * aby;
            float t = denom > 1e-6f ? MathUtil.Clamp01((apx * abx + apy * aby) / denom) : 0f;
            float cx = ax + abx * t;
            float cy = ay + aby * t;
            float dx = px - cx;
            float dy = py - cy;
            return MathUtil.Sqrt(dx * dx + dy * dy);
        }
    }
}
