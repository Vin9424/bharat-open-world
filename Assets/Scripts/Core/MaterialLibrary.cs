using System.Collections.Generic;
using UnityEngine;

namespace BharatOpenWorld.Core
{
    /// <summary>
    /// URP-safe PBR material cache enabling GPU instancing across vegetation, village architecture,
    /// roads, water, and vehicle surfaces. Falls back gracefully if a shader is stripped.
    /// </summary>
    public class MaterialLibrary
    {
        private readonly Shader _litShader;
        private readonly Shader _unlitShader;
        private readonly Dictionary<string, Material> _cache = new Dictionary<string, Material>();
        public ProceduralTextureFactory Textures { get; }

        public MaterialLibrary()
        {
            Textures = new ProceduralTextureFactory();
            _litShader = Shader.Find("Universal Render Pipeline/Lit")
                ?? Shader.Find("Universal Render Pipeline/Simple Lit")
                ?? Shader.Find("Standard")
                ?? Shader.Find("Diffuse");
            _unlitShader = Shader.Find("Universal Render Pipeline/Unlit")
                ?? Shader.Find("Unlit/Color")
                ?? _litShader;
        }

        public Material GetOrCreateLit(
            string key,
            Color baseColor,
            float smoothness = 0.25f,
            float metallic = 0f,
            Texture2D mainTex = null,
            Texture2D normalMap = null,
            Vector2? tiling = null,
            bool transparent = false,
            Color? emission = null)
        {
            if (_cache.TryGetValue(key, out var existing) && existing != null)
                return existing;

            var mat = new Material(_litShader) { name = key, enableInstancing = true };

            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", baseColor);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", baseColor);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smoothness);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);

            if (mainTex != null)
            {
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", mainTex);
                if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", mainTex);
                if (tiling.HasValue)
                {
                    if (mat.HasProperty("_BaseMap")) mat.SetTextureScale("_BaseMap", tiling.Value);
                    if (mat.HasProperty("_MainTex")) mat.SetTextureScale("_MainTex", tiling.Value);
                }
            }

            if (normalMap != null && mat.HasProperty("_BumpMap"))
            {
                mat.SetTexture("_BumpMap", normalMap);
                mat.EnableKeyword("_NORMALMAP");
                if (mat.HasProperty("_BumpScale")) mat.SetFloat("_BumpScale", 0.65f);
            }

            if (transparent)
            {
                if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
                if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
                if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
                if (mat.HasProperty("_SrcBlend")) mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                if (mat.HasProperty("_DstBlend")) mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.renderQueue = 3000;
            }

            if (emission.HasValue && emission.Value.maxColorComponent > 0.001f)
            {
                mat.EnableKeyword("_EMISSION");
                if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", emission.Value);
            }

            _cache[key] = mat;
            return mat;
        }

        public Material GetOrCreateUnlit(string key, Color color)
        {
            if (_cache.TryGetValue(key, out var existing) && existing != null)
                return existing;

            var mat = new Material(_unlitShader) { name = key, enableInstancing = true };
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            _cache[key] = mat;
            return mat;
        }

        public Material CreateTerrainVertexColorMaterial(string key = "Terrain_Village")
        {
            if (_cache.TryGetValue(key, out var existing) && existing != null)
                return existing;

            // Use URP Lit / Vertex-friendly shader or Sprites/Diffuse fallback so terrain vertex colors always read cleanly.
            var shader = Shader.Find("BharatOpenWorld/VertexColorLit")
                ?? Shader.Find("Universal Render Pipeline/Particles/Lit")
                ?? _litShader;
            var mat = new Material(shader) { name = key, enableInstancing = true };
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", Color.white);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.08f);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0f);
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", Textures.GrassAlbedo);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", Textures.GrassAlbedo);
            if (mat.HasProperty("_BaseMap")) mat.SetTextureScale("_BaseMap", new Vector2(22f, 22f));
            _cache[key] = mat;
            return mat;
        }

        public void Dispose()
        {
            foreach (var kv in _cache)
            {
                if (kv.Value != null) Object.Destroy(kv.Value);
            }
            _cache.Clear();
            Textures.Dispose();
        }
    }
}
