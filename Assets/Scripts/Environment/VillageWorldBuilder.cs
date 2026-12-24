using System.Collections.Generic;
using BharatOpenWorld.Core;
using UnityEngine;

namespace BharatOpenWorld.Environment
{
    /// <summary>
    /// Constructs the playable Indian village vertical slice: terrain mesh, river + water plane,
    /// concrete bridge, asphalt & dirt roads with lane markings, Indian architecture, farms, props, and vegetation.
    /// </summary>
    public class VillageWorldBuilder
    {
        private readonly MaterialLibrary _mats;
        private readonly Transform _worldRoot;
        private readonly List<Renderer> _streetLampBulbs = new List<Renderer>();
        private readonly List<Light> _streetLampLights = new List<Light>();

        public List<Light> StreetLampLights => _streetLampLights;
        public List<Renderer> StreetLampBulbs => _streetLampBulbs;
        public VillageLayoutData Layout { get; private set; }

        public VillageWorldBuilder(MaterialLibrary mats, Transform worldRoot)
        {
            _mats = mats;
            _worldRoot = worldRoot;
        }

        public VillageLayoutData BuildVillage(int seed = 1947, WorldChunkManager chunkManager = null)
        {
            Layout = VillageLayoutGenerator.Generate(seed);

            BuildTerrainMesh();
            BuildRiverWater();
            BuildRoads();
            BuildBridge();
            BuildFarms();

            var buildingsRoot = CreateChild("Buildings", _worldRoot);
            for (int i = 0; i < Layout.Buildings.Count; i++)
            {
                BuildStructure(Layout.Buildings[i], buildingsRoot);
            }

            var treesRoot = CreateChild("Vegetation", _worldRoot);
            for (int i = 0; i < Layout.Trees.Count; i++)
            {
                var t = BuildTree(Layout.Trees[i], treesRoot);
                if (chunkManager != null && t != null)
                    chunkManager.RegisterObject(t);
            }

            var propsRoot = CreateChild("Props", _worldRoot);
            for (int i = 0; i < Layout.Props.Count; i++)
            {
                var p = BuildProp(Layout.Props[i], propsRoot);
                if (chunkManager != null && p != null && (Layout.Props[i].Kind == "Bush" || Layout.Props[i].Kind == "Boulder"))
                    chunkManager.RegisterObject(p);
            }

            BuildBoundaryMarkers();
            return Layout;
        }

        private Transform CreateChild(string name, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go.transform;
        }

        private void BuildTerrainMesh()
        {
            const int res = 96; // Mobile-friendly ~18k triangles total with smooth hills & riverbank.
            float size = GameConstants.WorldHalfSize * 2f;
            float half = GameConstants.WorldHalfSize;

            var verts = new Vector3[(res + 1) * (res + 1)];
            var uvs = new Vector2[verts.Length];
            var colors = new Color[verts.Length];
            var tris = new int[res * res * 6];

            Color villageSoil = new Color(0.60f, 0.49f, 0.35f);
            Color grassLush = new Color(0.32f, 0.48f, 0.21f);
            Color grassDry = new Color(0.46f, 0.47f, 0.24f);
            Color hillRock = new Color(0.48f, 0.42f, 0.34f);
            Color riverSand = new Color(0.62f, 0.54f, 0.39f);
            Color farmSoil = new Color(0.36f, 0.27f, 0.17f);

            for (int z = 0; z <= res; z++)
            {
                float vz = (float)z / res;
                float wz = vz * size - half;
                for (int x = 0; x <= res; x++)
                {
                    float vx = (float)x / res;
                    float wx = vx * size - half;
                    float wy = WorldTerrainMath.SampleHeight(wx, wz);
                    int idx = z * (res + 1) + x;
                    verts[idx] = new Vector3(wx, wy, wz);
                    uvs[idx] = new Vector2(vx, vz);

                    BiomeKind biome = WorldTerrainMath.ClassifyBiome(wx, wz);
                    Color c;
                    switch (biome)
                    {
                        case BiomeKind.VillageGround:
                            c = Color.Lerp(villageSoil, grassDry, Mathf.Clamp01(Mathf.PerlinNoise(wx * 0.08f, wz * 0.08f) * 0.7f));
                            break;
                        case BiomeKind.AsphaltRoad:
                        case BiomeKind.DirtRoad:
                            c = villageSoil;
                            break;
                        case BiomeKind.RiverBed:
                            c = riverSand;
                            break;
                        case BiomeKind.FarmCrop:
                            c = farmSoil;
                            break;
                        case BiomeKind.HillSlope:
                            float rockT = Mathf.Clamp01((wy - 4f) / 14f);
                            c = Color.Lerp(grassDry, hillRock, rockT);
                            break;
                        default:
                            c = Color.Lerp(grassDry, grassLush, Mathf.Clamp01(Mathf.PerlinNoise(wx * 0.05f + 10f, wz * 0.05f + 10f)));
                            break;
                    }
                    colors[idx] = c;
                }
            }

            int ti = 0;
            for (int z = 0; z < res; z++)
            {
                for (int x = 0; x < res; x++)
                {
                    int bl = z * (res + 1) + x;
                    int br = bl + 1;
                    int tl = bl + res + 1;
                    int tr = tl + 1;
                    tris[ti++] = bl;
                    tris[ti++] = tl;
                    tris[ti++] = br;
                    tris[ti++] = br;
                    tris[ti++] = tl;
                    tris[ti++] = tr;
                }
            }

            var mesh = new Mesh { name = "IndianVillage_TerrainMesh" };
            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.colors = colors;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            var terrainGo = new GameObject("Terrain_Main");
            terrainGo.transform.SetParent(_worldRoot, false);
            terrainGo.layer = GameConstants.GroundLayer;
            terrainGo.isStatic = true;

            var mf = terrainGo.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            var mr = terrainGo.AddComponent<MeshRenderer>();
            mr.sharedMaterial = _mats.CreateTerrainVertexColorMaterial();
            var mc = terrainGo.AddComponent<MeshCollider>();
            mc.sharedMesh = mesh;
        }

        private void BuildRiverWater()
        {
            const int segsX = 48;
            float half = GameConstants.WorldHalfSize;
            float w = WorldTerrainMath.RiverHalfWidth * 2.25f;

            var verts = new Vector3[(segsX + 1) * 2];
            var uvs = new Vector2[verts.Length];
            var tris = new int[segsX * 6];

            for (int i = 0; i <= segsX; i++)
            {
                float t = (float)i / segsX;
                float x = Mathf.Lerp(-half, half, t);
                float cz = WorldTerrainMath.GetRiverCenterZ(x);
                verts[i * 2] = new Vector3(x, WorldTerrainMath.WaterLevelY, cz - w * 0.5f);
                verts[i * 2 + 1] = new Vector3(x, WorldTerrainMath.WaterLevelY, cz + w * 0.5f);
                uvs[i * 2] = new Vector2(t * 14f, 0f);
                uvs[i * 2 + 1] = new Vector2(t * 14f, 1f);
            }

            int ti = 0;
            for (int i = 0; i < segsX; i++)
            {
                int a = i * 2;
                tris[ti++] = a;
                tris[ti++] = a + 1;
                tris[ti++] = a + 2;
                tris[ti++] = a + 2;
                tris[ti++] = a + 1;
                tris[ti++] = a + 3;
            }

            var mesh = new Mesh { name = "River_WaterMesh" };
            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateNormals();

            var go = new GameObject("River_Water");
            go.transform.SetParent(_worldRoot, false);
            go.layer = GameConstants.WaterLayer;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = _mats.GetOrCreateLit(
                "Mat_RiverWater",
                new Color(0.11f, 0.36f, 0.44f, 0.78f),
                0.88f,
                0.08f,
                null,
                _mats.Textures.WaterNormal,
                new Vector2(6f, 2f),
                true);
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        private void BuildRoads()
        {
            var roadsRoot = CreateChild("Roads", _worldRoot);
            var asphaltMat = _mats.GetOrCreateLit(
                "Mat_AsphaltRoad",
                Color.white,
                0.16f,
                0f,
                _mats.Textures.AsphaltAlbedo,
                _mats.Textures.AsphaltNormal,
                new Vector2(1f, 18f));
            var dirtMat = _mats.GetOrCreateLit(
                "Mat_DirtRoad",
                Color.white,
                0.05f,
                0f,
                _mats.Textures.DirtRoadAlbedo,
                null,
                new Vector2(1f, 14f));
            var laneMat = _mats.GetOrCreateUnlit("Mat_LaneMarking", new Color(0.95f, 0.92f, 0.80f));

            // N-S main highway split around the bridge so the river channel stays unobstructed visually.
            float bridgeMinZ = Layout.BridgeCenter.Z - Layout.BridgeLength * 0.5f;
            float bridgeMaxZ = Layout.BridgeCenter.Z + Layout.BridgeLength * 0.5f;

            CreateRoadRibbon("Road_NS_North", roadsRoot, new Vector3(0f, 0f, bridgeMaxZ), new Vector3(0f, 0f, 142f), WorldTerrainMath.RoadHalfWidthMain * 2f, 0.06f, asphaltMat, true, laneMat);
            CreateRoadRibbon("Road_NS_South", roadsRoot, new Vector3(0f, 0f, -142f), new Vector3(0f, 0f, bridgeMinZ), WorldTerrainMath.RoadHalfWidthMain * 2f, 0.06f, asphaltMat, true, laneMat);

            // E-W village chowk road.
            CreateRoadRibbon("Road_EW_West", roadsRoot, new Vector3(-118f, 0f, 0f), new Vector3(-4.5f, 0f, 0f), WorldTerrainMath.RoadHalfWidthCross * 2f, 0.055f, asphaltMat, true, laneMat);
            CreateRoadRibbon("Road_EW_East", roadsRoot, new Vector3(4.5f, 0f, 0f), new Vector3(118f, 0f, 0f), WorldTerrainMath.RoadHalfWidthCross * 2f, 0.055f, asphaltMat, true, laneMat);

            // Rectangular farm dirt loop road.
            CreateRoadRibbon("DirtLoop_West", roadsRoot, new Vector3(-48f, 0f, -34f), new Vector3(-48f, 0f, 48f), WorldTerrainMath.RoadHalfWidthDirt * 2f, 0.045f, dirtMat, false, null);
            CreateRoadRibbon("DirtLoop_East", roadsRoot, new Vector3(48f, 0f, -34f), new Vector3(48f, 0f, 48f), WorldTerrainMath.RoadHalfWidthDirt * 2f, 0.045f, dirtMat, false, null);
            CreateRoadRibbon("DirtLoop_North", roadsRoot, new Vector3(-48f, 0f, 48f), new Vector3(48f, 0f, 48f), WorldTerrainMath.RoadHalfWidthDirt * 2f, 0.045f, dirtMat, false, null);
            CreateRoadRibbon("DirtLoop_South", roadsRoot, new Vector3(-48f, 0f, -34f), new Vector3(48f, 0f, -34f), WorldTerrainMath.RoadHalfWidthDirt * 2f, 0.045f, dirtMat, false, null);
        }

        private void CreateRoadRibbon(string name, Transform parent, Vector3 start, Vector3 end, float width, float yOffset, Material mat, bool addMarkings, Material laneMat)
        {
            Vector3 delta = end - start;
            float length = delta.magnitude;
            if (length < 1f) return;
            Vector3 fwd = delta / length;
            Vector3 right = Vector3.Cross(Vector3.up, fwd).normalized;
            int segs = Mathf.Max(4, Mathf.CeilToInt(length / 5.5f));

            var verts = new Vector3[(segs + 1) * 2];
            var uvs = new Vector2[verts.Length];
            var tris = new int[segs * 6];

            for (int i = 0; i <= segs; i++)
            {
                float t = (float)i / segs;
                Vector3 center = Vector3.Lerp(start, end, t);
                center.y = WorldTerrainMath.SampleHeight(center.x, center.z) + yOffset;
                verts[i * 2] = center - right * (width * 0.5f);
                verts[i * 2 + 1] = center + right * (width * 0.5f);
                uvs[i * 2] = new Vector2(0f, t);
                uvs[i * 2 + 1] = new Vector2(1f, t);
            }

            int ti = 0;
            for (int i = 0; i < segs; i++)
            {
                int a = i * 2;
                tris[ti++] = a;
                tris[ti++] = a + 2;
                tris[ti++] = a + 1;
                tris[ti++] = a + 1;
                tris[ti++] = a + 2;
                tris[ti++] = a + 3;
            }

            var mesh = new Mesh { name = name };
            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateNormals();

            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.layer = GameConstants.GroundLayer;
            go.isStatic = true;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            go.AddComponent<MeshCollider>().sharedMesh = mesh;

            if (addMarkings && laneMat != null)
            {
                int dashCount = Mathf.FloorToInt(length / 7.5f);
                for (int d = 1; d < dashCount; d++)
                {
                    float dist = d * 7.5f;
                    Vector3 pos = start + fwd * dist;
                    // Skip central chowk box so intersection looks clean.
                    if (Mathf.Abs(pos.x) < 5.5f && Mathf.Abs(pos.z) < 5.5f) continue;
                    pos.y = WorldTerrainMath.SampleHeight(pos.x, pos.z) + yOffset + 0.015f;
                    var dash = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    dash.name = "Dash";
                    dash.transform.SetParent(go.transform, false);
                    dash.transform.position = pos;
                    dash.transform.rotation = Quaternion.LookRotation(fwd, Vector3.up);
                    dash.transform.localScale = new Vector3(0.18f, 0.02f, 3.1f);
                    dash.GetComponent<MeshRenderer>().sharedMaterial = laneMat;
                    dash.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    Object.DestroyImmediate(dash.GetComponent<Collider>());
                }
            }
        }

        private void BuildBridge()
        {
            var bridge = CreateChild("VillageBridge", _worldRoot);
            bridge.position = new Vector3(Layout.BridgeCenter.X, Layout.BridgeCenter.Y, Layout.BridgeCenter.Z);

            var concreteMat = _mats.GetOrCreateLit("Mat_BridgeConcrete", new Color(0.68f, 0.65f, 0.59f), 0.12f, 0f, null, _mats.Textures.StuccoNormal);
            var asphaltMat = _mats.GetOrCreateLit("Mat_BridgeAsphalt", Color.white, 0.18f, 0f, _mats.Textures.AsphaltAlbedo, _mats.Textures.AsphaltNormal, new Vector2(1f, 4f));
            var yellowRail = _mats.GetOrCreateLit("Mat_BridgeYellow", new Color(0.88f, 0.69f, 0.12f), 0.2f);

            float len = Layout.BridgeLength;
            float wid = Layout.BridgeWidth;

            CreateBox("Deck", bridge, new Vector3(0f, -0.25f, 0f), new Vector3(wid, 0.5f, len), asphaltMat, true);
            CreateBox("Curb_L", bridge, new Vector3(-wid * 0.5f + 0.35f, 0.22f, 0f), new Vector3(0.7f, 0.48f, len), concreteMat, true);
            CreateBox("Curb_R", bridge, new Vector3(wid * 0.5f - 0.35f, 0.22f, 0f), new Vector3(0.7f, 0.48f, len), concreteMat, true);
            CreateBox("RailTop_L", bridge, new Vector3(-wid * 0.5f + 0.3f, 0.96f, 0f), new Vector3(0.28f, 0.26f, len), yellowRail, true);
            CreateBox("RailTop_R", bridge, new Vector3(wid * 0.5f - 0.3f, 0.96f, 0f), new Vector3(0.28f, 0.26f, len), yellowRail, true);

            // Gentle sloped approach ramps connect bridge deck smoothly to river bank asphalt roads.
            var rampN = CreateBox("Ramp_North", bridge, new Vector3(0f, -0.45f, len * 0.5f + 2.4f), new Vector3(wid, 0.4f, 5.2f), asphaltMat, true);
            rampN.transform.localRotation = Quaternion.Euler(4.6f, 0f, 0f);
            var rampS = CreateBox("Ramp_South", bridge, new Vector3(0f, -0.45f, -len * 0.5f - 2.4f), new Vector3(wid, 0.4f, 5.2f), asphaltMat, true);
            rampS.transform.localRotation = Quaternion.Euler(-4.6f, 0f, 0f);

            // Concrete piers descending into riverbed.
            for (int z = -1; z <= 1; z++)
            {
                float pz = z * (len * 0.28f);
                CreateBox($"Pier_L_{z}", bridge, new Vector3(-wid * 0.36f, -2.4f, pz), new Vector3(1.1f, 4.2f, 1.4f), concreteMat, true);
                CreateBox($"Pier_R_{z}", bridge, new Vector3(wid * 0.36f, -2.4f, pz), new Vector3(1.1f, 4.2f, 1.4f), concreteMat, true);
            }
        }

        private void BuildFarms()
        {
            var farmsRoot = CreateChild("AgriculturalFarms", _worldRoot);
            var mustardMat = _mats.GetOrCreateLit("Mat_Crop_Mustard", new Color(0.86f, 0.72f, 0.12f), 0.1f, 0f, _mats.Textures.FoliageAlbedo, null, new Vector2(4f, 4f));
            var wheatMat = _mats.GetOrCreateLit("Mat_Crop_Wheat", new Color(0.78f, 0.65f, 0.28f), 0.1f, 0f, _mats.Textures.FoliageAlbedo, null, new Vector2(4f, 4f));
            var sugarMat = _mats.GetOrCreateLit("Mat_Crop_Sugarcane", new Color(0.24f, 0.50f, 0.18f), 0.12f, 0f, _mats.Textures.FoliageAlbedo, null, new Vector2(4f, 4f));
            var bundMat = _mats.GetOrCreateLit("Mat_FarmBund", new Color(0.45f, 0.34f, 0.22f), 0.05f);

            for (int i = 0; i < Layout.Farms.Count; i++)
            {
                var f = Layout.Farms[i];
                var group = CreateChild($"Farm_{f.CropKind}_{i}", farmsRoot);
                float baseY = WorldTerrainMath.SampleHeight(f.Center.X, f.Center.Z);
                group.position = new Vector3(f.Center.X, baseY, f.Center.Z);

                Material cropMat = f.CropKind == "Mustard" ? mustardMat : (f.CropKind == "Wheat" ? wheatMat : sugarMat);
                float cropH = f.CropKind == "Sugarcane" ? 1.5f : 0.72f;

                int rows = 4;
                float rowDepth = (f.Depth - 2.4f) / rows;
                for (int r = 0; r < rows; r++)
                {
                    float rz = -f.Depth * 0.5f + 1.2f + rowDepth * (r + 0.5f);
                    CreateBox($"CropRow_{r}", group, new Vector3(0f, cropH * 0.5f, rz), new Vector3(f.Width - 1.8f, cropH, rowDepth * 0.76f), cropMat, false);
                }

                // Low mud bund edges around each agricultural plot.
                CreateBox("BundN", group, new Vector3(0f, 0.15f, f.Depth * 0.5f), new Vector3(f.Width, 0.32f, 0.6f), bundMat, true);
                CreateBox("BundS", group, new Vector3(0f, 0.15f, -f.Depth * 0.5f), new Vector3(f.Width, 0.32f, 0.6f), bundMat, true);
            }
        }

        private void BuildStructure(BuildingPlacement b, Transform parent)
        {
            var root = CreateChild(b.Name, parent);
            root.position = new Vector3(b.Position.X, b.Position.Y, b.Position.Z);
            root.rotation = Quaternion.Euler(0f, b.YawDeg, 0f);
            root.gameObject.layer = GameConstants.EnvironmentLayer;

            float w = b.Footprint.X;
            float h = b.Footprint.Y;
            float d = b.Footprint.Z;

            var woodMat = _mats.GetOrCreateLit("Mat_WoodDoor", new Color(0.36f, 0.22f, 0.12f), 0.18f);
            var winMat = _mats.GetOrCreateLit("Mat_WindowDark", new Color(0.11f, 0.17f, 0.22f), 0.72f, 0.15f);
            var parapetMat = _mats.GetOrCreateLit("Mat_TrimCream", new Color(0.86f, 0.82f, 0.73f), 0.1f);
            var awningMat = _mats.GetOrCreateLit("Mat_AwningStriped", Color.white, 0.08f, 0f, _mats.Textures.AwningStripedAlbedo, null, new Vector2(3f, 1f));
            var tankBlueMat = _mats.GetOrCreateLit("Mat_SintexBlue", new Color(0.10f, 0.44f, 0.78f), 0.42f);
            var brickMat = _mats.GetOrCreateLit("Mat_Brick", Color.white, 0.08f, 0f, _mats.Textures.BrickAlbedo, null, new Vector2(3f, 1.5f));
            var steelMat = _mats.GetOrCreateLit("Mat_CorrugatedMetal", new Color(0.56f, 0.60f, 0.64f), 0.45f, 0.65f);

            switch (b.Kind)
            {
                case BuildingKind.PetrolPump:
                {
                    var orangeMat = _mats.GetOrCreateLit("Mat_PumpOrange", new Color(0.90f, 0.36f, 0.08f), 0.35f);
                    var blueMat = _mats.GetOrCreateLit("Mat_PumpBlue", new Color(0.09f, 0.27f, 0.62f), 0.35f);
                    CreateBox("Slab", root, new Vector3(0f, 0.12f, 0f), new Vector3(w, 0.24f, d), parapetMat, true);
                    CreateBox("Canopy", root, new Vector3(0f, h - 0.55f, 0f), new Vector3(w, 0.85f, d), blueMat, true);
                    CreateBox("CanopyTrim", root, new Vector3(0f, h - 0.1f, 0f), new Vector3(w + 0.15f, 0.35f, d + 0.15f), orangeMat, false);
                    // 4 canopy steel columns.
                    float px = w * 0.36f, pz = d * 0.34f;
                    CreateBox("Col1", root, new Vector3(-px, h * 0.45f, -pz), new Vector3(0.42f, h - 0.9f, 0.42f), parapetMat, true);
                    CreateBox("Col2", root, new Vector3(px, h * 0.45f, -pz), new Vector3(0.42f, h - 0.9f, 0.42f), parapetMat, true);
                    CreateBox("Col3", root, new Vector3(-px, h * 0.45f, pz), new Vector3(0.42f, h - 0.9f, 0.42f), parapetMat, true);
                    CreateBox("Col4", root, new Vector3(px, h * 0.45f, pz), new Vector3(0.42f, h - 0.9f, 0.42f), parapetMat, true);
                    // Two fuel dispenser islands.
                    CreateBox("FuelPump1", root, new Vector3(-2.1f, 0.95f, 0f), new Vector3(0.9f, 1.85f, 0.65f), orangeMat, true);
                    CreateBox("FuelPump2", root, new Vector3(2.1f, 0.95f, 0f), new Vector3(0.9f, 1.85f, 0.65f), orangeMat, true);
                    CreateBox("Office", root, new Vector3(0f, 1.6f, -d * 0.38f), new Vector3(5.0f, 3.2f, 2.2f), parapetMat, true);
                    break;
                }
                case BuildingKind.VillageMandir:
                {
                    var saffronMat = _mats.GetOrCreateLit("Mat_MandirSaffron", new Color(0.90f, 0.48f, 0.14f), 0.16f);
                    var whiteMarble = _mats.GetOrCreateLit("Mat_MandirMarble", new Color(0.95f, 0.92f, 0.86f), 0.32f);
                    var goldMat = _mats.GetOrCreateLit("Mat_MandirGold", new Color(0.94f, 0.74f, 0.18f), 0.78f, 0.85f);
                    CreateBox("Plinth", root, new Vector3(0f, 0.4f, 0f), new Vector3(w, 0.8f, d), whiteMarble, true);
                    CreateBox("Sanctum", root, new Vector3(0f, 2.4f, -0.4f), new Vector3(w * 0.68f, 3.2f, d * 0.66f), whiteMarble, true);
                    CreateBox("Door", root, new Vector3(0f, 1.9f, d * 0.33f - 0.35f), new Vector3(1.6f, 2.2f, 0.25f), woodMat, false);
                    // Stepped Shikhara spire.
                    CreateBox("Spire1", root, new Vector3(0f, 4.5f, -0.4f), new Vector3(4.0f, 1.2f, 4.0f), saffronMat, false);
                    CreateBox("Spire2", root, new Vector3(0f, 5.7f, -0.4f), new Vector3(3.0f, 1.3f, 3.0f), whiteMarble, false);
                    CreateBox("Spire3", root, new Vector3(0f, 6.9f, -0.4f), new Vector3(2.0f, 1.2f, 2.0f), saffronMat, false);
                    CreateBox("Spire4", root, new Vector3(0f, 7.9f, -0.4f), new Vector3(1.1f, 1.0f, 1.1f), saffronMat, false);
                    var kalash = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    kalash.transform.SetParent(root, false);
                    kalash.transform.localPosition = new Vector3(0f, 8.7f, -0.4f);
                    kalash.transform.localScale = new Vector3(0.55f, 0.8f, 0.55f);
                    kalash.GetComponent<MeshRenderer>().sharedMaterial = goldMat;
                    Object.DestroyImmediate(kalash.GetComponent<Collider>());
                    break;
                }
                case BuildingKind.ChaiTapri:
                {
                    CreateBox("Platform", root, new Vector3(0f, 0.14f, 0f), new Vector3(w, 0.28f, d), brickMat, true);
                    CreateBox("BackWall", root, new Vector3(0f, h * 0.5f, -d * 0.42f), new Vector3(w, h, 0.3f), parapetMat, true);
                    CreateBox("Counter", root, new Vector3(0f, 0.68f, d * 0.2f), new Vector3(w * 0.85f, 0.88f, 0.85f), woodMat, true);
                    CreateBox("Roof", root, new Vector3(0f, h + 0.1f, 0.2f), new Vector3(w + 0.6f, 0.22f, d + 1.2f), awningMat, false);
                    CreateBox("PostL", root, new Vector3(-w * 0.44f, h * 0.5f, d * 0.42f), new Vector3(0.18f, h, 0.18f), woodMat, true);
                    CreateBox("PostR", root, new Vector3(w * 0.44f, h * 0.5f, d * 0.42f), new Vector3(0.18f, h, 0.18f), woodMat, true);
                    // Roadside wooden bench.
                    CreateBox("Bench", root, new Vector3(0f, 0.4f, d * 0.72f), new Vector3(2.8f, 0.12f, 0.55f), woodMat, true);
                    break;
                }
                case BuildingKind.AutoWorkshop:
                {
                    CreateBox("MainHall", root, new Vector3(0f, h * 0.5f, -0.3f), new Vector3(w, h, d * 0.85f), brickMat, true);
                    CreateBox("Roof", root, new Vector3(0f, h + 0.18f, 0.2f), new Vector3(w + 0.8f, 0.28f, d + 1.0f), steelMat, false);
                    CreateBox("Shutter", root, new Vector3(0f, 1.65f, d * 0.43f - 0.3f), new Vector3(4.6f, 3.1f, 0.2f), steelMat, false);
                    CreateBox("Sign", root, new Vector3(0f, h - 0.35f, d * 0.46f - 0.15f), new Vector3(w * 0.85f, 0.85f, 0.25f), _mats.GetOrCreateLit("Mat_SignGreen", new Color(0.12f, 0.45f, 0.22f), 0.2f), false);
                    break;
                }
                default:
                {
                    Color wallCol;
                    switch (b.Kind)
                    {
                        case BuildingKind.VillageHousePastelBlue: wallCol = new Color(0.56f, 0.75f, 0.84f); break;
                        case BuildingKind.VillageHouseCream: wallCol = new Color(0.91f, 0.86f, 0.75f); break;
                        case BuildingKind.VillageHouseOchre: wallCol = new Color(0.86f, 0.68f, 0.38f); break;
                        case BuildingKind.KiranaShop: wallCol = new Color(0.85f, 0.83f, 0.76f); break;
                        case BuildingKind.PanchayatSchool: wallCol = new Color(0.93f, 0.89f, 0.78f); break;
                        default: wallCol = new Color(0.76f, 0.46f, 0.34f); break; // Terracotta
                    }
                    var wallMat = _mats.GetOrCreateLit($"Mat_Wall_{b.Kind}", wallCol, 0.12f, 0f, null, _mats.Textures.StuccoNormal);

                    CreateBox("Plinth", root, new Vector3(0f, 0.22f, 0f), new Vector3(w + 0.5f, 0.44f, d + 0.8f), brickMat, true);
                    CreateBox("Body", root, new Vector3(0f, h * 0.5f + 0.2f, 0f), new Vector3(w, h, d), wallMat, true);
                    // Flat concrete roof with iconic Indian rooftop parapet walls.
                    CreateBox("ParapetN", root, new Vector3(0f, h + 0.55f, d * 0.5f - 0.18f), new Vector3(w, 0.7f, 0.32f), parapetMat, false);
                    CreateBox("ParapetS", root, new Vector3(0f, h + 0.55f, -d * 0.5f + 0.18f), new Vector3(w, 0.7f, 0.32f), parapetMat, false);
                    CreateBox("ParapetL", root, new Vector3(-w * 0.5f + 0.18f, h + 0.55f, 0f), new Vector3(0.32f, 0.7f, d), parapetMat, false);
                    CreateBox("ParapetR", root, new Vector3(w * 0.5f - 0.18f, h + 0.55f, 0f), new Vector3(0.32f, 0.7f, d), parapetMat, false);

                    // Front door & veranda sunshade overhang (chhajja).
                    CreateBox("Door", root, new Vector3(0f, 1.45f, d * 0.5f + 0.06f), new Vector3(1.35f, 2.2f, 0.14f), woodMat, false);
                    CreateBox("Chhajja", root, new Vector3(0f, 2.8f, d * 0.5f + 0.55f), new Vector3(w * 0.8f, 0.16f, 1.1f), parapetMat, false);

                    if (b.Kind == BuildingKind.KiranaShop)
                    {
                        CreateBox("Awning", root, new Vector3(0f, 2.6f, d * 0.5f + 1.0f), new Vector3(w * 0.92f, 0.12f, 1.8f), awningMat, false);
                        CreateBox("ShopSign", root, new Vector3(0f, 3.65f, d * 0.5f + 0.18f), new Vector3(w * 0.75f, 0.95f, 0.18f), _mats.GetOrCreateLit("Mat_KiranaSign", new Color(0.84f, 0.22f, 0.14f), 0.22f), false);
                    }

                    // Recessed dark windows.
                    CreateBox("WinL", root, new Vector3(-w * 0.28f, 1.9f, d * 0.5f + 0.06f), new Vector3(1.1f, 1.05f, 0.12f), winMat, false);
                    CreateBox("WinR", root, new Vector3(w * 0.28f, 1.9f, d * 0.5f + 0.06f), new Vector3(1.1f, 1.05f, 0.12f), winMat, false);
                    if (h > 5.5f)
                    {
                        CreateBox("Win2L", root, new Vector3(-w * 0.26f, 4.9f, d * 0.5f + 0.06f), new Vector3(1.1f, 1.05f, 0.12f), winMat, false);
                        CreateBox("Win2R", root, new Vector3(w * 0.26f, 4.9f, d * 0.5f + 0.06f), new Vector3(1.1f, 1.05f, 0.12f), winMat, false);
                    }

                    if (b.HasWaterTank)
                    {
                        var tank = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                        tank.name = "RooftopWaterTank";
                        tank.transform.SetParent(root, false);
                        tank.transform.localPosition = new Vector3(-w * 0.26f, h + 1.05f, -d * 0.22f);
                        tank.transform.localScale = new Vector3(1.1f, 0.72f, 1.1f);
                        tank.GetComponent<MeshRenderer>().sharedMaterial = tankBlueMat;
                        Object.DestroyImmediate(tank.GetComponent<Collider>());
                    }
                    break;
                }
            }
        }

        private GameObject BuildTree(TreePlacement t, Transform parent)
        {
            var go = new GameObject($"Tree_{t.Kind}");
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(t.Position.X, t.Position.Y, t.Position.Z);
            go.transform.rotation = Quaternion.Euler(0f, t.YawDeg, 0f);
            go.transform.localScale = Vector3.one * t.Scale;
            go.layer = GameConstants.EnvironmentLayer;

            var barkMat = _mats.GetOrCreateLit("Mat_Bark", Color.white, 0.06f, 0f, _mats.Textures.BarkAlbedo);
            var leafCol = t.Kind == TreeKind.Mango
                ? new Color(0.22f, 0.43f, 0.16f)
                : (t.Kind == TreeKind.CoconutPalm ? new Color(0.28f, 0.50f, 0.18f) : new Color(0.25f, 0.45f, 0.18f));
            var leafMat = _mats.GetOrCreateLit($"Mat_Leaf_{t.Kind}", leafCol, 0.08f, 0f, _mats.Textures.FoliageAlbedo);

            if (t.Kind == TreeKind.CoconutPalm)
            {
                var trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                trunk.transform.SetParent(go.transform, false);
                trunk.transform.localPosition = new Vector3(0f, 3.8f, 0f);
                trunk.transform.localRotation = Quaternion.Euler(5f, 0f, 0f);
                trunk.transform.localScale = new Vector3(0.42f, 3.9f, 0.42f);
                trunk.GetComponent<MeshRenderer>().sharedMaterial = barkMat;

                for (int i = 0; i < 6; i++)
                {
                    var frond = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    frond.transform.SetParent(go.transform, false);
                    float ang = i * 60f;
                    frond.transform.localPosition = new Vector3(Mathf.Sin(ang * Mathf.Deg2Rad) * 1.4f, 7.35f, Mathf.Cos(ang * Mathf.Deg2Rad) * 1.4f + 0.35f);
                    frond.transform.localRotation = Quaternion.Euler(26f, ang, 0f);
                    frond.transform.localScale = new Vector3(0.68f, 0.12f, 3.2f);
                    frond.GetComponent<MeshRenderer>().sharedMaterial = leafMat;
                    Object.DestroyImmediate(frond.GetComponent<Collider>());
                }
            }
            else
            {
                float trunkH = t.Kind == TreeKind.Banyan ? 2.6f : 2.3f;
                float trunkR = t.Kind == TreeKind.Banyan ? 1.15f : 0.56f;
                var trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                trunk.transform.SetParent(go.transform, false);
                trunk.transform.localPosition = new Vector3(0f, trunkH, 0f);
                trunk.transform.localScale = new Vector3(trunkR, trunkH, trunkR);
                trunk.GetComponent<MeshRenderer>().sharedMaterial = barkMat;

                float canopyScale = t.Kind == TreeKind.Banyan ? 5.6f : (t.Kind == TreeKind.Mango ? 3.8f : 4.2f);
                var crown1 = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                crown1.transform.SetParent(go.transform, false);
                crown1.transform.localPosition = new Vector3(0f, trunkH * 2f + 0.8f, 0f);
                crown1.transform.localScale = new Vector3(canopyScale, canopyScale * 0.62f, canopyScale);
                crown1.GetComponent<MeshRenderer>().sharedMaterial = leafMat;
                Object.DestroyImmediate(crown1.GetComponent<Collider>());

                var crown2 = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                crown2.transform.SetParent(go.transform, false);
                crown2.transform.localPosition = new Vector3(canopyScale * 0.25f, trunkH * 2f + 1.3f, canopyScale * 0.18f);
                crown2.transform.localScale = new Vector3(canopyScale * 0.68f, canopyScale * 0.55f, canopyScale * 0.68f);
                crown2.GetComponent<MeshRenderer>().sharedMaterial = leafMat;
                Object.DestroyImmediate(crown2.GetComponent<Collider>());

                if (t.Kind == TreeKind.Banyan)
                {
                    // Iconic aerial prop roots hanging around Banyan beside village Mandir.
                    for (int r = 0; r < 5; r++)
                    {
                        float a = r * 72f * Mathf.Deg2Rad;
                        var root = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                        root.transform.SetParent(go.transform, false);
                        root.transform.localPosition = new Vector3(Mathf.Sin(a) * 2.2f, 2.2f, Mathf.Cos(a) * 2.2f);
                        root.transform.localScale = new Vector3(0.18f, 2.2f, 0.18f);
                        root.GetComponent<MeshRenderer>().sharedMaterial = barkMat;
                        Object.DestroyImmediate(root.GetComponent<Collider>());
                    }
                }
            }

            // Simple LOD group culls distant trees gracefully on MediaTek Dimensity GPUs.
            var lodGroup = go.AddComponent<LODGroup>();
            var renderers = go.GetComponentsInChildren<Renderer>();
            lodGroup.SetLODs(new[]
            {
                new LOD(0.03f, renderers)
            });
            lodGroup.RecalculateBounds();
            return go;
        }

        private GameObject BuildProp(PropPlacement p, Transform parent)
        {
            var go = new GameObject($"Prop_{p.Kind}");
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(p.Position.X, p.Position.Y, p.Position.Z);
            go.transform.rotation = Quaternion.Euler(0f, p.YawDeg, 0f);
            go.transform.localScale = Vector3.one * p.Scale;

            switch (p.Kind)
            {
                case "StreetLight":
                {
                    var poleMat = _mats.GetOrCreateLit("Mat_LampPole", new Color(0.32f, 0.34f, 0.36f), 0.35f, 0.7f);
                    var bulbMat = _mats.GetOrCreateLit("Mat_LampBulb", new Color(1f, 0.94f, 0.76f), 0.2f, 0f, null, null, null, false, new Color(1f, 0.85f, 0.55f) * 1.4f);
                    CreateBox("Pole", go.transform, new Vector3(0f, 3.2f, 0f), new Vector3(0.18f, 6.4f, 0.18f), poleMat, true);
                    CreateBox("Arm", go.transform, new Vector3(0f, 6.2f, 0.85f), new Vector3(0.14f, 0.14f, 1.8f), poleMat, false);
                    var bulb = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    bulb.transform.SetParent(go.transform, false);
                    bulb.transform.localPosition = new Vector3(0f, 6.08f, 1.55f);
                    bulb.transform.localScale = new Vector3(0.32f, 0.14f, 0.52f);
                    var br = bulb.GetComponent<MeshRenderer>();
                    br.sharedMaterial = bulbMat;
                    Object.DestroyImmediate(bulb.GetComponent<Collider>());
                    _streetLampBulbs.Add(br);

                    // Add a lightweight point light only for every other street lamp (mobile GPU budget).
                    if (_streetLampLights.Count < 6)
                    {
                        var lgo = new GameObject("LampLight");
                        lgo.transform.SetParent(go.transform, false);
                        lgo.transform.localPosition = new Vector3(0f, 5.7f, 1.55f);
                        var light = lgo.AddComponent<Light>();
                        light.type = LightType.Point;
                        light.range = 18f;
                        light.intensity = 2.6f;
                        light.color = new Color(1f, 0.84f, 0.58f);
                        light.shadows = LightShadows.None;
                        light.enabled = false;
                        _streetLampLights.Add(light);
                    }
                    break;
                }
                case "ElectricPole":
                {
                    var concrete = _mats.GetOrCreateLit("Mat_ConcretePole", new Color(0.58f, 0.57f, 0.54f), 0.1f);
                    CreateBox("Pole", go.transform, new Vector3(0f, 3.6f, 0f), new Vector3(0.24f, 7.2f, 0.24f), concrete, true);
                    CreateBox("CrossArm", go.transform, new Vector3(0f, 6.6f, 0f), new Vector3(0.14f, 0.14f, 1.9f), concrete, false);
                    break;
                }
                case "RoadSign":
                {
                    var poleMat = _mats.GetOrCreateLit("Mat_SignPole", new Color(0.35f, 0.35f, 0.38f), 0.3f, 0.6f);
                    var boardMat = _mats.GetOrCreateLit("Mat_HighwayGreen", new Color(0.08f, 0.42f, 0.22f), 0.25f);
                    CreateBox("Pole", go.transform, new Vector3(0f, 1.4f, 0f), new Vector3(0.12f, 2.8f, 0.12f), poleMat, true);
                    CreateBox("Board", go.transform, new Vector3(0f, 2.65f, 0f), new Vector3(1.5f, 0.85f, 0.08f), boardMat, false);
                    break;
                }
                case "Milestone":
                {
                    var whiteMat = _mats.GetOrCreateLit("Mat_MilestoneWhite", new Color(0.92f, 0.92f, 0.89f), 0.1f);
                    var yellowTop = _mats.GetOrCreateLit("Mat_MilestoneYellow", new Color(0.93f, 0.72f, 0.10f), 0.15f);
                    CreateBox("Base", go.transform, new Vector3(0f, 0.38f, 0f), new Vector3(0.62f, 0.76f, 0.32f), whiteMat, true);
                    CreateBox("Top", go.transform, new Vector3(0f, 0.88f, 0f), new Vector3(0.62f, 0.28f, 0.32f), yellowTop, false);
                    break;
                }
                case "Boulder":
                {
                    var rockMat = _mats.GetOrCreateLit("Mat_Boulder", new Color(0.46f, 0.42f, 0.37f), 0.08f, 0f, null, _mats.Textures.AsphaltNormal);
                    var rock = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    rock.transform.SetParent(go.transform, false);
                    rock.transform.localPosition = new Vector3(0f, 0.45f, 0f);
                    rock.transform.localScale = new Vector3(1.6f, 1.0f, 1.3f);
                    rock.GetComponent<MeshRenderer>().sharedMaterial = rockMat;
                    break;
                }
                case "Bush":
                {
                    var bushMat = _mats.GetOrCreateLit("Mat_Bush", new Color(0.24f, 0.42f, 0.16f), 0.05f, 0f, _mats.Textures.FoliageAlbedo);
                    var bush = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    bush.transform.SetParent(go.transform, false);
                    bush.transform.localPosition = new Vector3(0f, 0.45f, 0f);
                    bush.transform.localScale = new Vector3(1.45f, 0.95f, 1.35f);
                    bush.GetComponent<MeshRenderer>().sharedMaterial = bushMat;
                    Object.DestroyImmediate(bush.GetComponent<Collider>());
                    break;
                }
            }
            return go;
        }

        private void BuildBoundaryMarkers()
        {
            // Keep player visually framed by subtle perimeter dirt berm markers.
            var root = CreateChild("BoundaryMarkers", _worldRoot);
            var barMat = _mats.GetOrCreateLit("Mat_BoundaryBar", new Color(0.68f, 0.24f, 0.16f), 0.1f);
            float e = GameConstants.WorldHalfSize - 10f;
            float[] endZ = { -e, e };
            for (int i = 0; i < endZ.Length; i++)
            {
                float y = WorldTerrainMath.SampleHeight(0f, endZ[i]);
                CreateBox($"RoadEndBarrier_{i}", root, new Vector3(0f, y + 0.65f, endZ[i]), new Vector3(9.6f, 1.3f, 0.7f), barMat, true);
            }
        }

        private static GameObject CreateBox(string name, Transform parent, Vector3 localPos, Vector3 localScale, Material mat, bool keepCollider)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            if (!keepCollider) Object.DestroyImmediate(go.GetComponent<Collider>());
            go.isStatic = true;
            return go;
        }
    }
}
