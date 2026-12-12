using System;
using UnityEngine;

namespace Catalog
{
    [Serializable]
    public class FurnitureCatalogEntry
    {
        public string id;
        public string displayName;
        public Sprite previewSprite;
        public GameObject furniturePrefab;
    }

    [Serializable]
    public class BlueprintCatalogEntry
    {
        public string id;
        public string displayName;
        public Sprite previewSprite;
        public TextAsset jsonAsset;
        [Tooltip("Opcional: caminho para o JSON, por exemplo Assets/StreamingAssets/planta_teste.json")]
        public string jsonPath;
    }

    /// <summary>
    /// Catálogo de itens exibidos pelo menu VR.
    /// Crie em Assets > Create > VR Catalog > Catalog Definition.
    /// </summary>
    [CreateAssetMenu(fileName = "CatalogDefinition", menuName = "VR Catalog/Catalog Definition")]
    public class CatalogDefinition : ScriptableObject
    {
        public FurnitureCatalogEntry[] furniture = Array.Empty<FurnitureCatalogEntry>();
        public BlueprintCatalogEntry[] blueprints = Array.Empty<BlueprintCatalogEntry>();
        public StructureCatalogEntry[] structures = Array.Empty<StructureCatalogEntry>();
    }
}
