using System;
using UnityEngine;

namespace Catalog
{
    /// <summary>
    /// Uma opção de textura/material aplicável a estruturas da planta na aba Editar.
    /// </summary>
    [Serializable]
    public class TextureCatalogEntry
    {
        [Tooltip("Nome exibido no card do catálogo de texturas")]
        public string displayName = "Textura";

        [Tooltip("Nome interno do material gravado no JSON/data do elemento (ex: azulejo_azul_royal)")]
        public string materialName = "material";

        [Tooltip("Textura aplicada ao material. Deixe vazio para usar apenas a cor.")]
        public Texture2D texture;

        [Tooltip("Cor base ou tingimento. Usada diretamente quando não há textura.")]
        public Color baseColor = Color.white;

        [Tooltip("Imagem opcional exibida no card. Se vazio, mostra só o nome.")]
        public Sprite previewSprite;

        [Tooltip("Repetições da textura por metro da superfície. Azulejo pequeno usa valor alto; porcelanato grande usa valor baixo.")]
        public float tilingPerMeter = 1f;

        [Tooltip("Marque para peças translúcidas (ex: vidro).")]
        public bool transparent = false;
    }

    /// <summary>
    /// Lista de texturas disponíveis para aplicar a estruturas.
    /// Crie em Assets > Create > VR Catalog > Texture Catalog.
    /// </summary>
    [CreateAssetMenu(fileName = "TextureCatalog", menuName = "VR Catalog/Texture Catalog")]
    public class TextureCatalog : ScriptableObject
    {
        public TextureCatalogEntry[] textures = Array.Empty<TextureCatalogEntry>();
    }
}
