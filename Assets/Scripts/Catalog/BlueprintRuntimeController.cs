using UnityEngine;
using Planta;

namespace Catalog
{
    /// <summary>
    /// Gera a planta confirmada pelo catálogo e posiciona o objeto raiz no mundo.
    /// </summary>
    public class BlueprintRuntimeController : MonoBehaviour
    {
        public PlantaBuilder builder;
        public bool keepPlayerSpawnDisabled = true;
        public bool createBuilderIfMissing = true;

        private Transform _currentRoot;

        private void Awake()
        {
            EnsureBuilder();
        }

        public Transform CurrentRoot => _currentRoot;

        public bool Commit(TextAsset jsonAsset, Vector3 position, float rotationY)
        {
            return Commit(jsonAsset != null ? jsonAsset.text : null, position, rotationY);
        }

        public bool Commit(string jsonText, Vector3 position, float rotationY)
        {
            if (!EnsureBuilder())
            {
                Debug.LogError("[BlueprintRuntimeController] PlantaBuilder não configurado.");
                return false;
            }

            if (string.IsNullOrWhiteSpace(jsonText))
            {
                Debug.LogError("[BlueprintRuntimeController] JSON da planta não configurado.");
                return false;
            }

            bool previousApplySpawn = builder.applyPlayerSpawn;
            bool previousClear = builder.clearBeforeBuild;

            try
            {
                if (keepPlayerSpawnDisabled) builder.applyPlayerSpawn = false;
                builder.clearBeforeBuild = true;
                builder.BuildFromJson(jsonText);
            }
            finally
            {
                builder.applyPlayerSpawn = previousApplySpawn;
                builder.clearBeforeBuild = previousClear;
            }

            _currentRoot = builder.GeneratedRoot;
            if (_currentRoot == null)
            {
                Debug.LogError("[BlueprintRuntimeController] O PlantaBuilder não gerou uma raiz.");
                return false;
            }

            _currentRoot.SetPositionAndRotation(position, Quaternion.Euler(0f, rotationY, 0f));
            builder.RefreshGeneratedPhysics();
            Physics.SyncTransforms();
            return true;
        }

        public void ClearCurrent()
        {
            if (builder == null) return;
            builder.ClearGenerated();
            _currentRoot = null;
        }

        private bool EnsureBuilder()
        {
            if (builder != null) return true;

            builder = FindFirstObjectByType<PlantaBuilder>();
            if (builder != null) return true;
            if (!createBuilderIfMissing) return false;

            GameObject builderObject = new GameObject("Blueprint Runtime Builder");
            builder = builderObject.AddComponent<PlantaBuilder>();
            builder.applyPlayerSpawn = false;
            builder.buildOnStart = false;
            return builder != null;
        }
    }
}
