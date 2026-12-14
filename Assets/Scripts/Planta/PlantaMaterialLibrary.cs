using System.Collections.Generic;
using UnityEngine;

namespace Planta
{
    /// <summary>
    /// Resolve os nomes de material do JSON (ex: "plaster_white", "wood_parquet")
    /// para materiais reais da Unity.
    ///
    /// Ordem de resolução:
    /// 1. Mapeamento manual preenchido no Inspector (nome do JSON -> Material).
    /// 2. Materiais já existentes no projeto carregados por Resources (opcional).
    /// 3. Um material gerado em runtime com uma cor padrão associada ao nome.
    ///
    /// Projeto usa Built-in Render Pipeline, então os materiais gerados usam o
    /// shader "Standard".
    /// </summary>
    [System.Serializable]
    public class MaterialMapping
    {
        [Tooltip("Nome exatamente como aparece no campo \"material\" do JSON")]
        public string jsonName;
        public Material material;
    }

    public class PlantaMaterialLibrary : MonoBehaviour
    {
        [Header("Mapeamento manual (nome do JSON -> Material do projeto)")]
        [Tooltip("Arraste aqui os materiais do projeto (ex: Parede_Fosca, Piso_Madeira) e informe o nome usado no JSON")]
        public List<MaterialMapping> mappings = new List<MaterialMapping>();

        [Header("Material usado em paredes de vidro (glass_wall)")]
        public Material glassMaterial;

        private readonly Dictionary<string, Material> _runtimeCache = new Dictionary<string, Material>();

        // Cores padrão para nomes conhecidos da especificação, usadas quando não há
        // um material mapeado manualmente.
        private static readonly Dictionary<string, Color> DefaultColors = new Dictionary<string, Color>
        {
            { "plaster_white", new Color(0.92f, 0.92f, 0.90f) },
            { "brick_exposed", new Color(0.60f, 0.30f, 0.22f) },
            { "wood_parquet",  new Color(0.55f, 0.37f, 0.20f) },
            { "concrete",          new Color(0.60f, 0.60f, 0.62f) },
            { "porcelain_concrete", new Color(0.72f, 0.74f, 0.73f) },
            { "wood_deck",          new Color(0.42f, 0.25f, 0.12f) },
            { "concrete_exposed",   new Color(0.48f, 0.48f, 0.46f) },
            { "stone_facade",       new Color(0.48f, 0.45f, 0.40f) },
            { "granite_black",      new Color(0.08f, 0.09f, 0.10f) },
            { "tempered_glass",     new Color(0.45f, 0.70f, 0.78f, 0.45f) },
            { "wood_oak",             new Color(0.62f, 0.42f, 0.22f) },
            { "polished_concrete",    new Color(0.42f, 0.44f, 0.45f) },
            { "porcelain_travertine", new Color(0.72f, 0.65f, 0.52f) },
            { "stone_slate",          new Color(0.25f, 0.28f, 0.30f) },
            { "concrete_board_formed",new Color(0.38f, 0.39f, 0.37f) },
            { "wood_slats",           new Color(0.50f, 0.28f, 0.12f) },
            { "stone_travertine",     new Color(0.70f, 0.59f, 0.43f) },
            { "marble_black",         new Color(0.06f, 0.06f, 0.07f) },
        };

        /// <summary>
        /// Retorna o material para um nome do JSON. Nunca retorna null.
        /// </summary>
        public Material Resolve(string jsonName)
        {
            if (string.IsNullOrEmpty(jsonName))
            {
                return GetOrCreateRuntime("_default", new Color(0.8f, 0.8f, 0.8f), 1f);
            }

            // 1. Mapeamento manual
            foreach (var m in mappings)
            {
                if (m != null && m.material != null && m.jsonName == jsonName)
                {
                    return m.material;
                }
            }

            // 2. Cor padrão conhecida ou cinza genérico
            Color color = DefaultColors.TryGetValue(jsonName, out var c) ? c : new Color(0.8f, 0.8f, 0.8f);
            return GetOrCreateRuntime(jsonName, color, 1f);
        }

        /// <summary>
        /// Cria (ou reutiliza) um material a partir de uma textura, cor e repetição.
        /// Usado pela aba Editar para aplicar texturas (ex: azulejos) às estruturas.
        /// Quando 'texture' é nulo, resulta em um material de cor sólida.
        /// </summary>
        public Material ResolveTexture(string key, Texture2D texture, Color color, float tiling, bool transparent)
        {
            string cacheKey = "_tex_" + (string.IsNullOrEmpty(key) ? "x" : key) +
                              "_" + tiling.ToString("0.###") + (transparent ? "_t" : "");
            if (_runtimeCache.TryGetValue(cacheKey, out var cached) && cached != null)
            {
                return cached;
            }

            Shader shader = Shader.Find("Standard");
            var mat = new Material(shader) { name = "PlantaMat_" + cacheKey };
            mat.color = color;

            if (texture != null)
            {
                mat.mainTexture = texture;
                mat.mainTextureScale = new Vector2(Mathf.Max(0.01f, tiling), Mathf.Max(0.01f, tiling));
            }

            if (transparent)
            {
                mat.SetFloat("_Mode", 3f);
                mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                mat.SetInt("_ZWrite", 0);
                mat.DisableKeyword("_ALPHATEST_ON");
                mat.EnableKeyword("_ALPHABLEND_ON");
                mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            }

            _runtimeCache[cacheKey] = mat;
            return mat;
        }

        /// <summary>
        /// Ajusta o tiling (mainTextureScale) de um material já texturizado para
        /// manter a proporção real da peça conforme as dimensões da superfície.
        /// </summary>
        public static void ApplyTilingForSurface(Material material, float widthMeters, float heightMeters, float tilingPerMeter)
        {
            if (material == null || material.mainTexture == null) return;
            float u = Mathf.Max(0.01f, widthMeters * tilingPerMeter);
            float v = Mathf.Max(0.01f, heightMeters * tilingPerMeter);
            material.mainTextureScale = new Vector2(u, v);
        }

        /// <summary>
        /// Material transparente para paredes de vidro, respeitando a opacidade do JSON.
        /// </summary>
        public Material ResolveGlass(float opacity)
        {
            if (glassMaterial != null) return glassMaterial;

            string key = "_glass_" + opacity.ToString("0.00");
            return GetOrCreateRuntime(key, new Color(0.6f, 0.8f, 0.95f, Mathf.Clamp01(opacity)), Mathf.Clamp01(opacity));
        }

        private Material GetOrCreateRuntime(string key, Color color, float alpha)
        {
            if (_runtimeCache.TryGetValue(key, out var cached) && cached != null)
            {
                return cached;
            }

            Shader shader = Shader.Find("Standard");
            var mat = new Material(shader) { name = "PlantaMat_" + key };
            mat.color = color;

            bool transparent = alpha < 0.999f;
            if (transparent)
            {
                // Configura o Standard shader para modo Transparente.
                mat.SetFloat("_Mode", 3f);
                mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                mat.SetInt("_ZWrite", 0);
                mat.DisableKeyword("_ALPHATEST_ON");
                mat.EnableKeyword("_ALPHABLEND_ON");
                mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            }

            _runtimeCache[key] = mat;
            return mat;
        }
    }
}
