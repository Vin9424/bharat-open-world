using System.Collections.Generic;
using UnityEngine;

namespace BharatOpenWorld.Core
{
    /// <summary>
    /// Generates compact Android-friendly procedural PBR albedo and normal textures at runtime
    /// so the vertical slice looks rich and grounded immediately without missing external texture assets.
    /// </summary>
    public class ProceduralTextureFactory
    {
        private readonly List<Texture2D> _createdTextures = new List<Texture2D>();

        public Texture2D AsphaltAlbedo { get; private set; }
        public Texture2D AsphaltNormal { get; private set; }
        public Texture2D DirtRoadAlbedo { get; private set; }
        public Texture2D GrassAlbedo { get; private set; }
        public Texture2D StuccoNormal { get; private set; }
        public Texture2D BrickAlbedo { get; private set; }
        public Texture2D AwningStripedAlbedo { get; private set; }
        public Texture2D TireTreadAlbedo { get; private set; }
        public Texture2D WaterNormal { get; private set; }
        public Texture2D FoliageAlbedo { get; private set; }
        public Texture2D BarkAlbedo { get; private set; }

        public ProceduralTextureFactory()
        {
            AsphaltAlbedo = CreateAsphaltTexture(256);
            AsphaltNormal = CreateHeightNoiseNormalMap(128, 1.35f, 11, 21f);
            DirtRoadAlbedo = CreateDirtTexture(256);
            GrassAlbedo = CreateGrassTexture(256);
            StuccoNormal = CreateHeightNoiseNormalMap(128, 0.85f, 37, 14f);
            BrickAlbedo = CreateBrickTexture(128);
            AwningStripedAlbedo = CreateStripedAwningTexture(128, new Color(0.84f, 0.24f, 0.16f), new Color(0.95f, 0.90f, 0.78f));
            TireTreadAlbedo = CreateTireTreadTexture(128);
            WaterNormal = CreateWaveNormalMap(128);
            FoliageAlbedo = CreateFoliageTexture(128);
            BarkAlbedo = CreateBarkTexture(128);
        }

        private Texture2D Register(Texture2D tex)
        {
            _createdTextures.Add(tex);
            return tex;
        }

        public void Dispose()
        {
            for (int i = 0; i < _createdTextures.Count; i++)
            {
                if (_createdTextures[i] != null)
                    Object.Destroy(_createdTextures[i]);
            }
            _createdTextures.Clear();
        }

        private static float Hash2D(int x, int y, int seed)
        {
            unchecked
            {
                int n = x * 374761393 + y * 668265263 + seed * 1442695041;
                n = (n ^ (n >> 13)) * 1274126177;
                n = n ^ (n >> 16);
                return (n & 0x7fffffff) / (float)0x7fffffff;
            }
        }

        private static float ValueNoise(float x, float y, int seed)
        {
            int ix = Mathf.FloorToInt(x);
            int iy = Mathf.FloorToInt(y);
            float fx = x - ix;
            float fy = y - iy;
            fx = fx * fx * (3f - 2f * fx);
            fy = fy * fy * (3f - 2f * fy);

            float a = Hash2D(ix, iy, seed);
            float b = Hash2D(ix + 1, iy, seed);
            float c = Hash2D(ix, iy + 1, seed);
            float d = Hash2D(ix + 1, iy + 1, seed);
            return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
        }

        private Texture2D CreateAsphaltTexture(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.filterMode = FilterMode.Bilinear;
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = (float)x / size;
                    float v = (float)y / size;
                    float grain = Hash2D(x, y, 7) * 0.10f;
                    float macro = ValueNoise(u * 6f, v * 6f, 13) * 0.12f;
                    float dustEdge = Mathf.Pow(Mathf.Abs(u - 0.5f) * 2f, 3.2f);
                    float baseVal = 0.21f + grain + macro;
                    Color c = new Color(baseVal, baseVal * 0.99f, baseVal * 1.02f, 1f);
                    // Dusty Indian roadside shoulders along asphalt edges.
                    Color dust = new Color(0.56f, 0.45f, 0.32f, 1f);
                    c = Color.Lerp(c, dust, dustEdge * 0.55f);
                    pixels[y * size + x] = c;
                }
            }
            tex.SetPixels(pixels);
            tex.Apply(true, true);
            return Register(tex);
        }

        private Texture2D CreateDirtTexture(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            tex.wrapMode = TextureWrapMode.Repeat;
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = (float)x / size;
                    float v = (float)y / size;
                    float n1 = ValueNoise(u * 10f, v * 10f, 19);
                    float n2 = Hash2D(x, y, 23);
                    float rut = Mathf.Exp(-Mathf.Pow((u - 0.28f) * 7f, 2f)) + Mathf.Exp(-Mathf.Pow((u - 0.72f) * 7f, 2f));
                    Color lightSoil = new Color(0.66f, 0.50f, 0.33f, 1f);
                    Color darkRut = new Color(0.47f, 0.34f, 0.22f, 1f);
                    Color c = Color.Lerp(darkRut, lightSoil, Mathf.Clamp01(n1 * 0.75f + n2 * 0.25f));
                    c = Color.Lerp(c, darkRut, rut * 0.28f);
                    pixels[y * size + x] = c;
                }
            }
            tex.SetPixels(pixels);
            tex.Apply(true, true);
            return Register(tex);
        }

        private Texture2D CreateGrassTexture(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            tex.wrapMode = TextureWrapMode.Repeat;
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = (float)x / size;
                    float v = (float)y / size;
                    float n = ValueNoise(u * 12f, v * 12f, 31) * 0.65f + ValueNoise(u * 28f, v * 28f, 41) * 0.35f;
                    Color dryGrass = new Color(0.44f, 0.48f, 0.24f, 1f);
                    Color lushGrass = new Color(0.28f, 0.43f, 0.18f, 1f);
                    pixels[y * size + x] = Color.Lerp(dryGrass, lushGrass, n);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply(true, true);
            return Register(tex);
        }

        private Texture2D CreateBrickTexture(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            tex.wrapMode = TextureWrapMode.Repeat;
            var pixels = new Color[size * size];
            int brickH = size / 8;
            int brickW = size / 4;
            for (int y = 0; y < size; y++)
            {
                int row = y / brickH;
                int offset = (row % 2) * (brickW / 2);
                for (int x = 0; x < size; x++)
                {
                    int localY = y % brickH;
                    int localX = (x + offset) % brickW;
                    bool mortar = localY < 2 || localX < 2;
                    if (mortar)
                    {
                        pixels[y * size + x] = new Color(0.68f, 0.64f, 0.56f, 1f);
                    }
                    else
                    {
                        float tint = Hash2D((x + offset) / brickW, row, 53) * 0.14f;
                        pixels[y * size + x] = new Color(0.64f + tint, 0.31f + tint * 0.5f, 0.20f + tint * 0.3f, 1f);
                    }
                }
            }
            tex.SetPixels(pixels);
            tex.Apply(true, true);
            return Register(tex);
        }

        private Texture2D CreateStripedAwningTexture(int size, Color a, Color b)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            tex.wrapMode = TextureWrapMode.Repeat;
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool stripe = ((x / (size / 8)) % 2) == 0;
                    float clothNoise = (Hash2D(x, y, 71) - 0.5f) * 0.05f;
                    Color baseCol = stripe ? a : b;
                    pixels[y * size + x] = new Color(
                        Mathf.Clamp01(baseCol.r + clothNoise),
                        Mathf.Clamp01(baseCol.g + clothNoise),
                        Mathf.Clamp01(baseCol.b + clothNoise), 1f);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply(true, true);
            return Register(tex);
        }

        private Texture2D CreateTireTreadTexture(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            tex.wrapMode = TextureWrapMode.Repeat;
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool groove = ((y / 8) % 2 == 0 && (x % 16 < 5)) || (x > size / 2 - 3 && x < size / 2 + 3);
                    float v = groove ? 0.07f : 0.14f + Hash2D(x, y, 89) * 0.03f;
                    pixels[y * size + x] = new Color(v, v, v, 1f);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply(true, true);
            return Register(tex);
        }

        private Texture2D CreateFoliageTexture(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            tex.wrapMode = TextureWrapMode.Repeat;
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = (float)x / size;
                    float v = (float)y / size;
                    float n = ValueNoise(u * 14f, v * 14f, 101) * 0.6f + Hash2D(x, y, 103) * 0.4f;
                    pixels[y * size + x] = Color.Lerp(new Color(0.14f, 0.29f, 0.11f), new Color(0.28f, 0.46f, 0.17f), n);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply(true, true);
            return Register(tex);
        }

        private Texture2D CreateBarkTexture(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            tex.wrapMode = TextureWrapMode.Repeat;
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = (float)x / size;
                    float v = (float)y / size;
                    float streak = ValueNoise(u * 22f, v * 5f, 109);
                    pixels[y * size + x] = Color.Lerp(new Color(0.24f, 0.17f, 0.12f), new Color(0.38f, 0.29f, 0.21f), streak);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply(true, true);
            return Register(tex);
        }

        private Texture2D CreateHeightNoiseNormalMap(int size, float strength, int seed, float freq)
        {
            var heights = new float[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    heights[y * size + x] = ValueNoise((float)x / size * freq, (float)y / size * freq, seed) * 0.7f + Hash2D(x, y, seed + 5) * 0.3f;

            return HeightsToNormalMap(heights, size, strength);
        }

        private Texture2D CreateWaveNormalMap(int size)
        {
            var heights = new float[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = (float)x / size * Mathf.PI * 2f;
                    float v = (float)y / size * Mathf.PI * 2f;
                    heights[y * size + x] =
                        Mathf.Sin(u * 3f + Mathf.Cos(v * 2f)) * 0.35f +
                        Mathf.Cos(v * 4f - u * 2f) * 0.25f +
                        ValueNoise((float)x / size * 10f, (float)y / size * 10f, 131) * 0.4f;
                }
            }
            return HeightsToNormalMap(heights, size, 1.8f);
        }

        private Texture2D HeightsToNormalMap(float[] heights, int size, float strength)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true, true);
            tex.wrapMode = TextureWrapMode.Repeat;
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                int ym = (y - 1 + size) % size;
                int yp = (y + 1) % size;
                for (int x = 0; x < size; x++)
                {
                    int xm = (x - 1 + size) % size;
                    int xp = (x + 1) % size;
                    float dx = (heights[y * size + xp] - heights[y * size + xm]) * strength;
                    float dy = (heights[yp * size + x] - heights[ym * size + x]) * strength;
                    Vector3 n = new Vector3(-dx, -dy, 1f).normalized;
                    pixels[y * size + x] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply(true, true);
            return Register(tex);
        }
    }
}
