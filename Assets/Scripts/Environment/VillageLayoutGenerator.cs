using System.Collections.Generic;
using BharatOpenWorld.Core;

namespace BharatOpenWorld.Environment
{
    public enum BuildingKind
    {
        VillageHouseTerracotta = 0,
        VillageHousePastelBlue = 1,
        VillageHouseCream = 2,
        VillageHouseOchre = 3,
        KiranaShop = 4,
        ChaiTapri = 5,
        PetrolPump = 6,
        VillageMandir = 7,
        PanchayatSchool = 8,
        AutoWorkshop = 9
    }

    public enum TreeKind
    {
        Neem = 0,
        Mango = 1,
        CoconutPalm = 2,
        Banyan = 3
    }

    public struct BuildingPlacement
    {
        public string Name;
        public BuildingKind Kind;
        public Vec3 Position;
        public float YawDeg;
        public Vec3 Footprint; // Width (X), Height (Y), Depth (Z)
        public bool HasWaterTank;
    }

    public struct TreePlacement
    {
        public TreeKind Kind;
        public Vec3 Position;
        public float Scale;
        public float YawDeg;
    }

    public struct PropPlacement
    {
        public string Kind; // "StreetLight", "Milestone", "RoadSign", "Boulder", "Bush", "ElectricPole", "CompoundWall"
        public Vec3 Position;
        public float YawDeg;
        public float Scale;
    }

    public struct FarmPlotPlacement
    {
        public string CropKind; // "Mustard", "Wheat", "Sugarcane"
        public Vec3 Center;
        public float Width;
        public float Depth;
    }

    public class VillageLayoutData
    {
        public Vec3 PlayerSpawn;
        public float PlayerSpawnYawDeg;
        public Vec3 VehicleSpawn;
        public float VehicleSpawnYawDeg;
        public Vec3 BridgeCenter;
        public float BridgeLength;
        public float BridgeWidth;
        public List<BuildingPlacement> Buildings = new List<BuildingPlacement>();
        public List<TreePlacement> Trees = new List<TreePlacement>();
        public List<PropPlacement> Props = new List<PropPlacement>();
        public List<FarmPlotPlacement> Farms = new List<FarmPlotPlacement>();
    }

    /// <summary>
    /// Deterministic layout generator for the Indian village vertical slice.
    /// Ensures non-overlapping buildings, clear road corridors, bridge alignment, and rich environmental storytelling.
    /// </summary>
    public static class VillageLayoutGenerator
    {
        public static VillageLayoutData Generate(int seed = 1947)
        {
            var data = new VillageLayoutData();
            var rng = new System.Random(seed);

            // Player spawns facing North along the central village chowk with the hero SUV right nearby on the shoulder.
            data.PlayerSpawn = new Vec3(-7.2f, 0.05f, -10.5f);
            data.PlayerSpawnYawDeg = 22f;

            data.VehicleSpawn = new Vec3(2.3f, 0.6f, -5.5f);
            data.VehicleSpawnYawDeg = 0f;

            // Bridge spans the river cleanly along the N-S highway at X=0.
            float bridgeRiverZ = WorldTerrainMath.GetRiverCenterZ(0f);
            data.BridgeCenter = new Vec3(0f, 0.25f, bridgeRiverZ);
            data.BridgeLength = (WorldTerrainMath.RiverHalfWidth + 6.5f) * 2f;
            data.BridgeWidth = WorldTerrainMath.RoadHalfWidthMain * 2f + 1.8f;

            // Hand-composed central village chowk & streetscape so sightlines feel intentional like an open-world studio slice.
            AddBuilding(data, "ChaiTapri_Chowk", BuildingKind.ChaiTapri, -11.5f, 11.5f, 180f, 5.2f, 3.2f, 4.0f, false);
            AddBuilding(data, "KiranaStore_Main", BuildingKind.KiranaShop, 13.0f, 12.0f, 180f, 8.2f, 4.2f, 6.4f, true);
            AddBuilding(data, "PetrolPump_Highway", BuildingKind.PetrolPump, 18.0f, 31.0f, -90f, 12.5f, 5.4f, 10.0f, false);
            AddBuilding(data, "AutoWorkshop_Garage", BuildingKind.AutoWorkshop, -17.5f, 30.0f, 90f, 9.6f, 4.6f, 7.2f, true);

            // Village Mandir near a Banyan tree on the peaceful SW chowk edge.
            AddBuilding(data, "VillageMandir_Shrine", BuildingKind.VillageMandir, -15.5f, -14.0f, 90f, 7.5f, 9.2f, 7.5f, false);

            // Panchayat / Primary School facing the chowk from the east side.
            AddBuilding(data, "PanchayatSchool", BuildingKind.PanchayatSchool, 27.0f, -14.5f, -90f, 12.0f, 4.8f, 7.8f, true);

            // Residential Indian village houses (terracotta, pastel blue, cream, ochre with parapet roofs & Sintex water tanks).
            AddBuilding(data, "House_Terracotta_01", BuildingKind.VillageHouseTerracotta, -27.5f, 12.5f, 180f, 8.4f, 4.2f, 7.2f, true);
            AddBuilding(data, "House_PastelBlue_02", BuildingKind.VillageHousePastelBlue, 30.5f, 13.0f, 180f, 8.0f, 6.8f, 7.0f, true);
            AddBuilding(data, "House_Cream_03", BuildingKind.VillageHouseCream, -31.5f, -13.0f, 0f, 8.6f, 4.4f, 7.4f, true);
            AddBuilding(data, "House_Ochre_04", BuildingKind.VillageHouseOchre, 14.5f, -21.0f, 0f, 7.8f, 4.1f, 6.8f, false);
            AddBuilding(data, "House_Terracotta_05", BuildingKind.VillageHouseTerracotta, -32.0f, 35.0f, 90f, 7.8f, 4.0f, 6.6f, true);
            AddBuilding(data, "House_PastelBlue_06", BuildingKind.VillageHousePastelBlue, 34.5f, 36.0f, -90f, 8.2f, 4.3f, 6.8f, true);
            AddBuilding(data, "House_Cream_07", BuildingKind.VillageHouseCream, -15.5f, 62.0f, 90f, 8.4f, 4.2f, 7.0f, true);
            AddBuilding(data, "House_Ochre_08", BuildingKind.VillageHouseOchre, 17.0f, 68.0f, -90f, 8.8f, 6.6f, 7.4f, true);

            // Agricultural field plots (iconic yellow mustard, golden wheat, lush green sugarcane).
            data.Farms.Add(new FarmPlotPlacement { CropKind = "Mustard", Center = new Vec3(74f, 0f, 26f), Width = 32f, Depth = 24f });
            data.Farms.Add(new FarmPlotPlacement { CropKind = "Wheat", Center = new Vec3(74f, 0f, 54f), Width = 32f, Depth = 24f });
            data.Farms.Add(new FarmPlotPlacement { CropKind = "Sugarcane", Center = new Vec3(-74f, 0f, 24f), Width = 32f, Depth = 22f });
            data.Farms.Add(new FarmPlotPlacement { CropKind = "Mustard", Center = new Vec3(-74f, 0f, 50f), Width = 32f, Depth = 22f });

            // Streetlights along main N-S highway and E-W village road.
            for (float z = -32f; z <= 88f; z += 20f)
            {
                if (MathUtil.Abs(z) < 7f) continue;
                data.Props.Add(new PropPlacement { Kind = "StreetLight", Position = new Vec3(6.0f, WorldTerrainMath.SampleHeight(6.0f, z), z), YawDeg = -90f, Scale = 1f });
                data.Props.Add(new PropPlacement { Kind = "ElectricPole", Position = new Vec3(-6.2f, WorldTerrainMath.SampleHeight(-6.2f, z + 10f), z + 10f), YawDeg = 90f, Scale = 1f });
            }
            for (float x = -44f; x <= 44f; x += 22f)
            {
                if (MathUtil.Abs(x) < 10f) continue;
                data.Props.Add(new PropPlacement { Kind = "StreetLight", Position = new Vec3(x, WorldTerrainMath.SampleHeight(x, 5.4f), 5.4f), YawDeg = 180f, Scale = 1f });
            }

            // Road signs & iconic yellow-white Indian highway milestone stones.
            data.Props.Add(new PropPlacement { Kind = "RoadSign", Position = new Vec3(5.8f, 0f, 8.5f), YawDeg = 180f, Scale = 1f });
            data.Props.Add(new PropPlacement { Kind = "RoadSign", Position = new Vec3(-5.8f, 0f, -24f), YawDeg = 0f, Scale = 1f });
            data.Props.Add(new PropPlacement { Kind = "Milestone", Position = new Vec3(5.6f, 0f, 45f), YawDeg = 180f, Scale = 1f });
            data.Props.Add(new PropPlacement { Kind = "Milestone", Position = new Vec3(-5.6f, 0f, -38f), YawDeg = 0f, Scale = 1f });

            // Hero Banyan tree beside the Mandir.
            data.Trees.Add(new TreePlacement
            {
                Kind = TreeKind.Banyan,
                Position = new Vec3(-12.5f, WorldTerrainMath.SampleHeight(-12.5f, -24f), -24f),
                Scale = 1.25f,
                YawDeg = 35f
            });

            // Scatter Neem/Mango/Coconut palms around river banks, village edges, and hill foothills.
            int attempts = 0;
            int targetTrees = 135;
            while (data.Trees.Count < targetTrees && attempts < 1400)
            {
                attempts++;
                float x = (float)(rng.NextDouble() * 280.0 - 140.0);
                float z = (float)(rng.NextDouble() * 280.0 - 140.0);

                if (IsPositionBlockedForVegetation(data, x, z, 3.2f)) continue;
                float riverDist = WorldTerrainMath.DistanceToRiverCenter(x, z);
                if (riverDist < WorldTerrainMath.RiverHalfWidth + 0.5f) continue;

                TreeKind kind;
                if (riverDist < WorldTerrainMath.RiverHalfWidth + 13f)
                    kind = TreeKind.CoconutPalm;
                else if (rng.NextDouble() < 0.55)
                    kind = TreeKind.Neem;
                else if (rng.NextDouble() < 0.85)
                    kind = TreeKind.Mango;
                else
                    kind = TreeKind.CoconutPalm;

                float y = WorldTerrainMath.SampleHeight(x, z);
                data.Trees.Add(new TreePlacement
                {
                    Kind = kind,
                    Position = new Vec3(x, y, z),
                    Scale = 0.82f + (float)rng.NextDouble() * 0.55f,
                    YawDeg = (float)(rng.NextDouble() * 360.0)
                });
            }

            // Scatter low bushes and roadside boulders for silhouette breakup.
            for (int i = 0; i < 95; i++)
            {
                float x = (float)(rng.NextDouble() * 240.0 - 120.0);
                float z = (float)(rng.NextDouble() * 240.0 - 120.0);
                if (IsPositionBlockedForVegetation(data, x, z, 1.8f)) continue;
                float riverDist = WorldTerrainMath.DistanceToRiverCenter(x, z);
                if (riverDist < WorldTerrainMath.RiverHalfWidth - 0.5f) continue;

                float y = WorldTerrainMath.SampleHeight(x, z);
                string propKind = (i % 3 == 0 && (y > 1.2f || riverDist < WorldTerrainMath.RiverHalfWidth + 6f))
                    ? "Boulder"
                    : "Bush";
                data.Props.Add(new PropPlacement
                {
                    Kind = propKind,
                    Position = new Vec3(x, y, z),
                    YawDeg = (float)(rng.NextDouble() * 360.0),
                    Scale = 0.7f + (float)rng.NextDouble() * 0.85f
                });
            }

            return data;
        }

        private static void AddBuilding(
            VillageLayoutData data,
            string name,
            BuildingKind kind,
            float x,
            float z,
            float yawDeg,
            float width,
            float height,
            float depth,
            bool hasWaterTank)
        {
            float y = WorldTerrainMath.SampleHeight(x, z);
            data.Buildings.Add(new BuildingPlacement
            {
                Name = name,
                Kind = kind,
                Position = new Vec3(x, y, z),
                YawDeg = yawDeg,
                Footprint = new Vec3(width, height, depth),
                HasWaterTank = hasWaterTank
            });
        }

        public static bool IsOverlappingAnyBuilding(VillageLayoutData data, float x, float z, float padding)
        {
            for (int i = 0; i < data.Buildings.Count; i++)
            {
                var b = data.Buildings[i];
                float halfW = MathUtil.Max(b.Footprint.X, b.Footprint.Z) * 0.55f + padding;
                if (MathUtil.Abs(x - b.Position.X) < halfW && MathUtil.Abs(z - b.Position.Z) < halfW)
                    return true;
            }
            return false;
        }

        private static bool IsPositionBlockedForVegetation(VillageLayoutData data, float x, float z, float pad)
        {
            if (WorldTerrainMath.DistanceToMainAsphaltRoad(x, z) < WorldTerrainMath.RoadHalfWidthMain + 2.8f + pad * 0.4f) return true;
            if (WorldTerrainMath.DistanceToDirtLoopRoad(x, z) < WorldTerrainMath.RoadHalfWidthDirt + 1.8f) return true;
            if (WorldTerrainMath.IsInFarmPlot(x, z)) return true;
            if (IsOverlappingAnyBuilding(data, x, z, pad)) return true;
            if (Vec3.DistanceXZ(new Vec3(x, 0, z), data.PlayerSpawn) < 5f) return true;
            if (Vec3.DistanceXZ(new Vec3(x, 0, z), data.VehicleSpawn) < 6f) return true;
            // Keep immediate central chowk open for easy driving turnaround.
            if (MathUtil.Abs(x) < 12f && MathUtil.Abs(z) < 12f) return true;
            return false;
        }
    }
}
