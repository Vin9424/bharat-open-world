package com.bharatstudio.openworld;

import java.util.ArrayList;
import java.util.List;
import java.util.Random;

/**
 * Deterministic Indian village layout generator matching the Unity vertical slice:
 * houses with Sintex rooftop tanks, chai tapri, kirana store, petrol pump, mandir shrine,
 * panchayat school, auto workshop, mustard/wheat/sugarcane farms, lamps, milestones, and dense trees.
 */
public final class VillageLayout {
    public static final int BLD_TERRACOTTA = 0;
    public static final int BLD_PASTEL_BLUE = 1;
    public static final int BLD_CREAM = 2;
    public static final int BLD_OCHRE = 3;
    public static final int BLD_KIRANA = 4;
    public static final int BLD_CHAI = 5;
    public static final int BLD_PETROL = 6;
    public static final int BLD_MANDIR = 7;
    public static final int BLD_SCHOOL = 8;
    public static final int BLD_WORKSHOP = 9;

    public static final int TREE_NEEM = 0;
    public static final int TREE_MANGO = 1;
    public static final int TREE_PALM = 2;
    public static final int TREE_BANYAN = 3;

    public static final class Building {
        public final String name;
        public final int kind;
        public final float x, y, z, yawDeg, w, h, d;
        public final boolean hasTank;

        public Building(String name, int kind, float x, float z, float yawDeg, float w, float h, float d, boolean hasTank) {
            this.name = name;
            this.kind = kind;
            this.x = x;
            this.y = WorldTerrainMath.sampleTerrainHeight(x, z);
            this.z = z;
            this.yawDeg = yawDeg;
            this.w = w;
            this.h = h;
            this.d = d;
            this.hasTank = hasTank;
        }
    }

    public static final class Tree {
        public final int kind;
        public final float x, y, z, scale, yawDeg;

        public Tree(int kind, float x, float z, float scale, float yawDeg) {
            this.kind = kind;
            this.x = x;
            this.y = WorldTerrainMath.sampleTerrainHeight(x, z);
            this.z = z;
            this.scale = scale;
            this.yawDeg = yawDeg;
        }
    }

    public static final class Prop {
        public final String kind;
        public final float x, y, z, yawDeg, scale;

        public Prop(String kind, float x, float z, float yawDeg, float scale) {
            this.kind = kind;
            this.x = x;
            this.y = WorldTerrainMath.sampleTerrainHeight(x, z);
            this.z = z;
            this.yawDeg = yawDeg;
            this.scale = scale;
        }
    }

    public static final class FarmPlot {
        public final String crop;
        public final float x, y, z, w, d;

        public FarmPlot(String crop, float x, float z, float w, float d) {
            this.crop = crop;
            this.x = x;
            this.y = WorldTerrainMath.sampleTerrainHeight(x, z);
            this.z = z;
            this.w = w;
            this.d = d;
        }
    }

    public final float playerSpawnX = -7.2f;
    public final float playerSpawnZ = -10.5f;
    public final float playerSpawnYawDeg = 22f;
    public final float vehicleSpawnX = 2.2f;
    public final float vehicleSpawnZ = -4.5f;
    public final float vehicleSpawnYawDeg = 0f;

    public final float bridgeCenterZ = WorldTerrainMath.getBridgeCenterZ();
    public final float bridgeLen = WorldTerrainMath.getBridgeHalfLength() * 2f;
    public final float bridgeWidth = WorldTerrainMath.ROAD_HALF_WIDTH_MAIN * 2f + 1.8f;

    public final List<Building> buildings = new ArrayList<>();
    public final List<Tree> trees = new ArrayList<>();
    public final List<Prop> props = new ArrayList<>();
    public final List<FarmPlot> farms = new ArrayList<>();

    public static VillageLayout generate(int seed) {
        VillageLayout l = new VillageLayout();
        Random rng = new Random(seed);

        l.buildings.add(new Building("ChaiTapri", BLD_CHAI, -11.5f, 11.5f, 180f, 5.2f, 3.2f, 4.0f, false));
        l.buildings.add(new Building("KiranaStore", BLD_KIRANA, 13.0f, 12.0f, 180f, 8.2f, 4.2f, 6.4f, true));
        l.buildings.add(new Building("PetrolPump", BLD_PETROL, 18.0f, 31.0f, -90f, 12.5f, 5.4f, 10.0f, false));
        l.buildings.add(new Building("AutoWorkshop", BLD_WORKSHOP, -17.5f, 30.0f, 90f, 9.6f, 4.6f, 7.2f, true));
        l.buildings.add(new Building("VillageMandir", BLD_MANDIR, -15.5f, -14.0f, 90f, 7.5f, 9.2f, 7.5f, false));
        l.buildings.add(new Building("PanchayatSchool", BLD_SCHOOL, 27.0f, -14.5f, -90f, 12.0f, 4.8f, 7.8f, true));

        l.buildings.add(new Building("House1", BLD_TERRACOTTA, -27.5f, 12.5f, 180f, 8.4f, 4.2f, 7.2f, true));
        l.buildings.add(new Building("House2", BLD_PASTEL_BLUE, 30.5f, 13.0f, 180f, 8.0f, 6.8f, 7.0f, true));
        l.buildings.add(new Building("House3", BLD_CREAM, -31.5f, -13.0f, 0f, 8.6f, 4.4f, 7.4f, true));
        l.buildings.add(new Building("House4", BLD_OCHRE, 14.5f, -21.0f, 0f, 7.8f, 4.1f, 6.8f, false));
        l.buildings.add(new Building("House5", BLD_TERRACOTTA, -32.0f, 35.0f, 90f, 7.8f, 4.0f, 6.6f, true));
        l.buildings.add(new Building("House6", BLD_PASTEL_BLUE, 34.5f, 36.0f, -90f, 8.2f, 4.3f, 6.8f, true));
        l.buildings.add(new Building("House7", BLD_CREAM, -15.5f, 62.0f, 90f, 8.4f, 4.2f, 7.0f, true));
        l.buildings.add(new Building("House8", BLD_OCHRE, 17.0f, 68.0f, -90f, 8.8f, 6.6f, 7.4f, true));

        l.farms.add(new FarmPlot("Mustard", 74f, 26f, 32f, 24f));
        l.farms.add(new FarmPlot("Wheat", 74f, 54f, 32f, 24f));
        l.farms.add(new FarmPlot("Sugarcane", -74f, 24f, 32f, 22f));
        l.farms.add(new FarmPlot("Mustard", -74f, 50f, 32f, 22f));

        for (float z = -32f; z <= 88f; z += 20f) {
            if (Math.abs(z) < 7f) continue;
            l.props.add(new Prop("StreetLight", 6.0f, z, -90f, 1f));
            l.props.add(new Prop("ElectricPole", -6.2f, z + 10f, 90f, 1f));
        }
        for (float x = -44f; x <= 44f; x += 22f) {
            if (Math.abs(x) < 10f) continue;
            l.props.add(new Prop("StreetLight", x, 5.4f, 180f, 1f));
        }
        l.props.add(new Prop("RoadSign", 5.8f, 8.5f, 180f, 1f));
        l.props.add(new Prop("RoadSign", -5.8f, -24f, 0f, 1f));
        l.props.add(new Prop("Milestone", 5.6f, 45f, 180f, 1f));
        l.props.add(new Prop("Milestone", -5.6f, -38f, 0f, 1f));

        l.trees.add(new Tree(TREE_BANYAN, -12.5f, -24f, 1.25f, 35f));

        int attempts = 0;
        while (l.trees.size() < 120 && attempts < 1400) {
            attempts++;
            float x = rng.nextFloat() * 270f - 135f;
            float z = rng.nextFloat() * 270f - 135f;
            if (l.isBlocked(x, z, 3.4f)) continue;
            float rd = WorldTerrainMath.distanceToRiverCenter(x, z);
            if (rd < WorldTerrainMath.RIVER_HALF_WIDTH + 0.6f) continue;

            int kind = rd < WorldTerrainMath.RIVER_HALF_WIDTH + 13f ? TREE_PALM
                    : (rng.nextFloat() < 0.55f ? TREE_NEEM : (rng.nextFloat() < 0.85f ? TREE_MANGO : TREE_PALM));
            l.trees.add(new Tree(kind, x, z, 0.82f + rng.nextFloat() * 0.55f, rng.nextFloat() * 360f));
        }

        for (int i = 0; i < 80; i++) {
            float x = rng.nextFloat() * 230f - 115f;
            float z = rng.nextFloat() * 230f - 115f;
            if (l.isBlocked(x, z, 2.0f)) continue;
            if (WorldTerrainMath.distanceToRiverCenter(x, z) < WorldTerrainMath.RIVER_HALF_WIDTH) continue;
            float y = WorldTerrainMath.sampleTerrainHeight(x, z);
            String pk = (i % 3 == 0 && (y > 1.2f || WorldTerrainMath.distanceToRiverCenter(x, z) < WorldTerrainMath.RIVER_HALF_WIDTH + 6f))
                    ? "Boulder" : "Bush";
            l.props.add(new Prop(pk, x, z, rng.nextFloat() * 360f, 0.7f + rng.nextFloat() * 0.85f));
        }

        return l;
    }

    public boolean isBlocked(float x, float z, float pad) {
        if (WorldTerrainMath.distanceToMainAsphaltRoad(x, z) < WorldTerrainMath.ROAD_HALF_WIDTH_MAIN + 2.8f + pad * 0.4f) return true;
        if (WorldTerrainMath.distanceToDirtLoopRoad(x, z) < WorldTerrainMath.ROAD_HALF_WIDTH_DIRT + 1.8f) return true;
        if (WorldTerrainMath.isInFarmPlot(x, z)) return true;
        if (Math.abs(x) < 12f && Math.abs(z) < 12f) return true;
        if (Math.hypot(x - playerSpawnX, z - playerSpawnZ) < 5f) return true;
        if (Math.hypot(x - vehicleSpawnX, z - vehicleSpawnZ) < 6f) return true;
        for (int i = 0; i < buildings.size(); i++) {
            Building b = buildings.get(i);
            float hw = Math.max(b.w, b.d) * 0.55f + pad;
            if (Math.abs(x - b.x) < hw && Math.abs(z - b.z) < hw) return true;
        }
        return false;
    }
}
