package com.bharatstudio.openworld;

/**
 * Deterministic terrain heightfield, river carving, road corridors, bridge clearance,
 * and biome classification for the native Android Indian village vertical slice.
 */
public final class WorldTerrainMath {
    public static final float WORLD_HALF_SIZE = 155f;
    public static final float WATER_LEVEL_Y = -1.6f;
    public static final float ROAD_HALF_WIDTH_MAIN = 4.5f;
    public static final float ROAD_HALF_WIDTH_CROSS = 3.8f;
    public static final float ROAD_HALF_WIDTH_DIRT = 2.6f;
    public static final float RIVER_CENTER_Z = -58f;
    public static final float RIVER_HALF_WIDTH = 9.5f;

    public static final int BIOME_VILLAGE = 0;
    public static final int BIOME_ASPHALT = 1;
    public static final int BIOME_DIRT = 2;
    public static final int BIOME_GRASS = 3;
    public static final int BIOME_FARM = 4;
    public static final int BIOME_HILL = 5;
    public static final int BIOME_RIVER = 6;

    private WorldTerrainMath() {}

    public static float clamp(float v, float lo, float hi) {
        return v < lo ? lo : (v > hi ? hi : v);
    }

    public static float clamp01(float v) {
        return clamp(v, 0f, 1f);
    }

    public static float lerp(float a, float b, float t) {
        return a + (b - a) * clamp01(t);
    }

    public static float smoothStep(float e0, float e1, float x) {
        float t = clamp01((x - e0) / (e1 - e0));
        return t * t * (3f - 2f * t);
    }

    public static float distanceToSegment(float px, float py, float ax, float ay, float bx, float by) {
        float abx = bx - ax, aby = by - ay;
        float denom = abx * abx + aby * aby;
        float t = denom > 1e-6f ? clamp01(((px - ax) * abx + (py - ay) * aby) / denom) : 0f;
        float dx = px - (ax + abx * t);
        float dy = py - (ay + aby * t);
        return (float) Math.sqrt(dx * dx + dy * dy);
    }

    public static float distanceToMainAsphaltRoad(float x, float z) {
        float dNS = Math.abs(x);
        if (z < -140f) dNS = (float) Math.hypot(x, z + 140f);
        else if (z > 140f) dNS = (float) Math.hypot(x, z - 140f);

        float dEW = Math.abs(z);
        if (x < -118f) dEW = (float) Math.hypot(x + 118f, z);
        else if (x > 118f) dEW = (float) Math.hypot(x - 118f, z);
        return Math.min(dNS, dEW);
    }

    public static float distanceToDirtLoopRoad(float x, float z) {
        float minX = -48f, maxX = 48f, minZ = -34f, maxZ = 48f;
        float dL = distanceToSegment(x, z, minX, minZ, minX, maxZ);
        float dR = distanceToSegment(x, z, maxX, minZ, maxX, maxZ);
        float dB = distanceToSegment(x, z, minX, minZ, maxX, minZ);
        float dT = distanceToSegment(x, z, minX, maxZ, maxX, maxZ);
        return Math.min(Math.min(dL, dR), Math.min(dB, dT));
    }

    public static float getRiverCenterZ(float x) {
        return RIVER_CENTER_Z + (float) Math.sin(x * 0.032) * 8.5f + (float) Math.cos(x * 0.015) * 3.0f;
    }

    public static float getBridgeCenterZ() {
        return getRiverCenterZ(0f);
    }

    public static float getBridgeHalfLength() {
        return RIVER_HALF_WIDTH + 6.5f;
    }

    public static float distanceToRiverCenter(float x, float z) {
        return Math.abs(z - getRiverCenterZ(x));
    }

    public static boolean isOnBridge(float x, float z) {
        return Math.abs(x) <= ROAD_HALF_WIDTH_MAIN + 1.0f
                && Math.abs(z - getBridgeCenterZ()) <= getBridgeHalfLength() + 4.8f;
    }

    public static boolean isInFarmPlot(float x, float z) {
        return (x >= 56f && x <= 96f && z >= 12f && z <= 68f)
                || (x >= -96f && x <= -56f && z >= 12f && z <= 62f);
    }

    public static float sampleTerrainHeight(float x, float z) {
        float distOrigin = (float) Math.hypot(x, z);
        float undulation = (float) (Math.sin(x * 0.025 + 0.4) * Math.cos(z * 0.022 - 0.3) * 1.4
                + Math.sin(x * 0.06 - z * 0.05) * 0.45);
        float flatBlend = smoothStep(56f, 102f, distOrigin);
        float h = undulation * flatBlend;

        float hillBlend = smoothStep(96f, 155f, distOrigin);
        float ridge = 0.55f
                + 0.30f * (float) Math.sin(x * 0.038 + z * 0.021)
                + 0.22f * (float) Math.cos(x * 0.027 - z * 0.044)
                + 0.15f * (float) Math.sin(x * 0.08 + z * 0.06);
        h += hillBlend * hillBlend * 22f * clamp(ridge, 0.25f, 1.35f);

        float dMain = distanceToMainAsphaltRoad(x, z);
        if (dMain < ROAD_HALF_WIDTH_MAIN + 8f) {
            float mask = 1f - smoothStep(ROAD_HALF_WIDTH_MAIN + 1.2f, ROAD_HALF_WIDTH_MAIN + 8f, dMain);
            float farClimb = smoothStep(110f, 155f, Math.abs(z)) * 2.0f;
            h = lerp(h, farClimb, mask);
        }

        float riverDist = distanceToRiverCenter(x, z);
        if (riverDist < RIVER_HALF_WIDTH + 10f) {
            float bank = 1f - smoothStep(RIVER_HALF_WIDTH - 1.5f, RIVER_HALF_WIDTH + 10f, riverDist);
            float bed = -3.4f + (riverDist / (RIVER_HALF_WIDTH + 10f)) * 0.7f;
            h = lerp(h, bed, bank);
        }

        float dDirt = distanceToDirtLoopRoad(x, z);
        if (dDirt < ROAD_HALF_WIDTH_DIRT + 4.5f && riverDist > RIVER_HALF_WIDTH + 3f) {
            float dm = 1f - smoothStep(ROAD_HALF_WIDTH_DIRT + 0.5f, ROAD_HALF_WIDTH_DIRT + 4.5f, dDirt);
            h = lerp(h, 0f, dm * 0.9f);
        }
        return h;
    }

    /**
     * Walkable/drivable surface height including bridge deck and smooth approach ramps.
     */
    public static float sampleSurfaceHeight(float x, float z) {
        float terrainY = sampleTerrainHeight(x, z);
        if (Math.abs(x) <= ROAD_HALF_WIDTH_MAIN + 1.0f) {
            float cz = getBridgeCenterZ();
            float halfLen = getBridgeHalfLength();
            float dz = Math.abs(z - cz);
            if (dz <= halfLen) {
                return Math.max(terrainY, 0.25f);
            } else if (dz <= halfLen + 5.0f) {
                float t = 1f - (dz - halfLen) / 5.0f;
                return Math.max(terrainY, lerp(terrainY, 0.25f, t));
            }
        }
        return terrainY;
    }

    public static int classifyBiome(float x, float z) {
        if (distanceToMainAsphaltRoad(x, z) <= ROAD_HALF_WIDTH_MAIN) return BIOME_ASPHALT;
        if (distanceToRiverCenter(x, z) <= RIVER_HALF_WIDTH + 1.5f) return BIOME_RIVER;
        if (distanceToDirtLoopRoad(x, z) <= ROAD_HALF_WIDTH_DIRT) return BIOME_DIRT;
        if (isInFarmPlot(x, z)) return BIOME_FARM;
        if (sampleTerrainHeight(x, z) > 4.2f) return BIOME_HILL;
        if (Math.abs(x) < 42f && z > -28f && z < 42f) return BIOME_VILLAGE;
        return BIOME_GRASS;
    }
}
