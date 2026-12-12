using System;
using System.Collections.Generic;
using System.IO;
using Catalog;
using Planta;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Catalog.EditorTools
{
    /// <summary>
    /// Prepara os assets iniciais do catálogo usando os FBX que já existem no projeto.
    /// Acesse por VR Catalog > Create Initial Catalog Setup.
    /// </summary>
    public static class CatalogMenuSetupEditor
    {
        private const string FurnitureFolder = "Assets/Prefabs/Furniture";
        private const string CatalogFolder = "Assets/Catalog";
        private const string CatalogAssetPath = CatalogFolder + "/CatalogDefinition.asset";

        [MenuItem("VR Catalog/Create Initial Catalog Setup")]
        public static void CreateInitialSetup()
        {
            EnsureFolder("Assets", "Prefabs");
            EnsureFolder("Assets/Prefabs", "Furniture");
            EnsureFolder("Assets", "Catalog");
            EnsureFolder("Assets", "UI");
            EnsureFolder("Assets/UI", "Previews");
            EnsureFolder("Assets/UI/Previews", "Furniture");
            EnsureFolder("Assets/UI/Previews", "Blueprints");

            GameObject chair = CreateFurniturePrefab(
                "Assets/Models/Cadeira_Jantar.fbx",
                FurnitureFolder + "/Cadeira_Jantar.prefab",
                "Cadeira de Jantar",
                "3D Warehouse (Exemplo)",
                "55 x 52 x 82 cm",
                "R$ 890,00",
                "Modelo de cadeira para composição do ambiente.");

            GameObject bed = CreateFurniturePrefab(
                "Assets/Models/cama.fbx",
                FurnitureFolder + "/cama.prefab",
                "Cama",
                "",
                "203 x 65 x 93 cm",
                "",
                "Modelo de cama para composição do ambiente.");

            CatalogDefinition definition = AssetDatabase.LoadAssetAtPath<CatalogDefinition>(CatalogAssetPath);
            if (definition == null)
            {
                definition = ScriptableObject.CreateInstance<CatalogDefinition>();
                AssetDatabase.CreateAsset(definition, CatalogAssetPath);
            }

            definition.furniture = new[]
            {
                new FurnitureCatalogEntry
                {
                    id = "chair",
                    displayName = "Cadeira de Jantar",
                    furniturePrefab = chair,
                    previewSprite = FindSprite("Assets/UI/Previews/Furniture", "cadeira_jantar")
                },
                new FurnitureCatalogEntry
                {
                    id = "bed",
                    displayName = "Cama",
                    furniturePrefab = bed,
                    previewSprite = FindSprite("Assets/UI/Previews/Furniture", "cama")
                }
            };

            definition.blueprints = new[]
            {
                new BlueprintCatalogEntry
                {
                    id = "planta_teste",
                    displayName = "Planta de Teste",
                    jsonAsset = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/StreamingAssets/planta_teste.json"),
                    jsonPath = "Assets/StreamingAssets/planta_teste.json",
                    previewSprite = FindSprite("Assets/UI/Previews/Blueprints", "planta_teste")
                },
                new BlueprintCatalogEntry
                {
                    id = "casa_moderna_duplex_vr",
                    displayName = "Casa Moderna Duplex VR",
                    jsonAsset = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/StreamingAssets/casa_moderna_duplex_vr.json"),
                    jsonPath = "Assets/StreamingAssets/casa_moderna_duplex_vr.json",
                    previewSprite = FindSprite("Assets/UI/Previews/Blueprints", "casa_moderna_duplex_vr")
                },
                new BlueprintCatalogEntry
                {
                    id = "villa_contemporanea_3_niveis",
                    displayName = "Villa Contemporânea 3 Níveis",
                    jsonAsset = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/StreamingAssets/villa_contemporanea_3_niveis.json"),
                    jsonPath = "Assets/StreamingAssets/villa_contemporanea_3_niveis.json",
                    previewSprite = FindSprite("Assets/UI/Previews/Blueprints", "villa_contemporanea_3_niveis")
                },
                new BlueprintCatalogEntry
                {
                    id = "mansao_contemporanea_3_niveis",
                    displayName = "Mansão Contemporânea 3 Níveis",
                    jsonAsset = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/StreamingAssets/mansao_contemporanea_3_niveis.json"),
                    jsonPath = "Assets/StreamingAssets/mansao_contemporanea_3_niveis.json",
                    previewSprite = FindSprite("Assets/UI/Previews/Blueprints", "mansao_contemporanea_3_niveis")
                }
            };

            definition.structures = new[]
            {
                new StructureCatalogEntry
                {
                    id = "solid_wall",
                    displayName = "Parede",
                    elementType = PlantaElementType.SolidWall,
                    material = "plaster_white",
                    placementSurface = PlacementOrientationFlags.None,
                    defaultLength = 3f,
                    defaultWidth = 0.15f,
                    defaultHeight = 2.8f
                },
                new StructureCatalogEntry
                {
                    id = "half_wall",
                    displayName = "Meia-parede / Ilha",
                    elementType = PlantaElementType.HalfWall,
                    material = "granite_black",
                    placementSurface = PlacementOrientationFlags.Both,
                    defaultLength = 2.5f,
                    defaultWidth = 0.6f,
                    defaultHeight = 1.05f
                },
                new StructureCatalogEntry
                {
                    id = "column",
                    displayName = "Pilar",
                    elementType = PlantaElementType.Column,
                    material = "concrete_exposed",
                    placementSurface = PlacementOrientationFlags.Both,
                    defaultLength = 0.3f,
                    defaultWidth = 0.3f,
                    defaultHeight = 2.8f
                },
                new StructureCatalogEntry
                {
                    id = "floor",
                    displayName = "Piso / Laje",
                    elementType = PlantaElementType.Floor,
                    material = "porcelain_concrete",
                    placementSurface = PlacementOrientationFlags.Horizontal,
                    defaultLength = 3f,
                    defaultWidth = 3f,
                    defaultHeight = 0.2f
                }
            };

            EditorUtility.SetDirty(definition);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            EditorUtility.DisplayDialog(
                "Catálogo criado",
                "Prefabs e CatalogDefinition foram criados.\n\n" +
                "Se os previews ainda não estiverem importados, coloque-os em:\n" +
                "Assets/UI/Previews/Furniture\n" +
                "Assets/UI/Previews/Blueprints",
                "OK");
        }

        [MenuItem("VR Catalog/Add Catalog Menu To Current Scene")]
        public static void AddMenuToCurrentScene()
        {
            CatalogDefinition definition = AssetDatabase.LoadAssetAtPath<CatalogDefinition>(CatalogAssetPath);
            if (definition == null)
            {
                EditorUtility.DisplayDialog("Catálogo ausente", "Execute primeiro VR Catalog > Create Initial Catalog Setup.", "OK");
                return;
            }

            GameObject menuObject = GameObject.Find("VR Catalog Menu");
            if (menuObject == null)
            {
                menuObject = new GameObject("VR Catalog Menu");
                Undo.RegisterCreatedObjectUndo(menuObject, "Adicionar VR Catalog Menu");
            }

            CatalogMenuController menu = menuObject.GetComponent<CatalogMenuController>();
            if (menu == null) menu = Undo.AddComponent<CatalogMenuController>(menuObject);
            menu.catalog = definition;
            menu.autoCreateInterface = true;

            BlueprintRuntimeController runtime = menuObject.GetComponent<BlueprintRuntimeController>();
            if (runtime == null) runtime = Undo.AddComponent<BlueprintRuntimeController>(menuObject);
            runtime.builder = UnityEngine.Object.FindFirstObjectByType<PlantaBuilder>();

            CatalogPlacementRay ray = menuObject.GetComponent<CatalogPlacementRay>();
            if (ray == null) ray = Undo.AddComponent<CatalogPlacementRay>(menuObject);
            ray.rayOrigin = FindLeftHandTransform();
            ray.fallbackCamera = Camera.main;

            EditorUtility.SetDirty(menuObject);
            EditorSceneManager.MarkSceneDirty(menuObject.scene);
            Selection.activeGameObject = menuObject;

            EditorUtility.DisplayDialog(
                "Menu adicionado",
                "O menu VR será criado automaticamente ao entrar em Play.\n\n" +
                "Verifique se o Ray Origin foi encontrado e se o XR Origin possui o controller esquerdo configurado.",
                "OK");
        }

        private static GameObject CreateFurniturePrefab(string modelPath, string prefabPath, string name, string brand, string dimensions, string price, string description)
        {
            GameObject modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            if (modelAsset == null)
            {
                Debug.LogWarning("[CatalogMenuSetup] Modelo não encontrado: " + modelPath);
                return null;
            }

            GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (existing != null) return existing;

            GameObject root = new GameObject(name);
            GameObject visual = (GameObject)PrefabUtility.InstantiatePrefab(modelAsset);
            visual.transform.SetParent(root.transform, false);

            Bounds bounds = CalculateBounds(visual);
            BoxCollider collider = root.AddComponent<BoxCollider>();
            collider.center = root.transform.InverseTransformPoint(bounds.center);
            collider.size = bounds.size;

            Rigidbody body = root.AddComponent<Rigidbody>();
            body.useGravity = true;
            body.isKinematic = false;
            body.linearDamping = 4f;
            body.angularDamping = 4f;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            body.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;

            FurnitureData data = root.AddComponent<FurnitureData>();
            data.furnitureName = name;
            data.brand = string.IsNullOrEmpty(brand) ? "Marca / Designer" : brand;
            data.dimensions = dimensions;
            data.price = string.IsNullOrEmpty(price) ? "R$ 0,00" : price;
            data.description = description;

            FloorSnapConstraint snap = root.AddComponent<FloorSnapConstraint>();
            snap.floorY = 0f;

            AddGrabAndEvents(root, data, snap);
            root.transform.position = new Vector3(0f, -bounds.min.y, 0f);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        private static void AddGrabAndEvents(GameObject root, FurnitureData data, FloorSnapConstraint snap)
        {
            Type grabType = FindType("UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable");
            if (grabType == null) return;

            Component grab = root.AddComponent(grabType);
            PropertyInfoSet(grab, grabType, "movementType", "VelocityTracking");
            PropertyInfoSet(grab, grabType, "throwOnDetach", false);

            var entered = grabType.GetProperty("selectEntered")?.GetValue(grab) as UnityEngine.Events.UnityEventBase;
            var exited = grabType.GetProperty("selectExited")?.GetValue(grab) as UnityEngine.Events.UnityEventBase;
            if (entered != null) UnityEventTools.AddVoidPersistentListener(entered, data.OpenInfoCard);
            if (exited != null) UnityEventTools.AddVoidPersistentListener(exited, snap.SnapToFloor);
        }

        private static void PropertyInfoSet(Component component, Type type, string propertyName, object value)
        {
            var property = type.GetProperty(propertyName);
            if (property == null || !property.CanWrite) return;
            if (property.PropertyType.IsEnum) property.SetValue(component, Enum.Parse(property.PropertyType, value.ToString()));
            else if (property.PropertyType == typeof(bool)) property.SetValue(component, value);
        }

        private static Bounds CalculateBounds(GameObject root)
        {
            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) return new Bounds(Vector3.zero, Vector3.one);

            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
            return bounds;
        }

        private static Sprite FindSprite(string folder, string stem)
        {
            string[] guids = AssetDatabase.FindAssets(stem + " t:Sprite", new[] { folder });
            if (guids.Length == 0)
            {
                Debug.LogWarning("[CatalogMenuSetup] Preview não encontrado para: " + stem + " em " + folder);
                return null;
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(AssetDatabase.GUIDToAssetPath(guids[0]));
        }

        private static Transform FindLeftHandTransform()
        {
            foreach (Transform candidate in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
            {
                string lower = candidate.name.ToLowerInvariant();
                if (lower.Contains("left") && (lower.Contains("hand") || lower.Contains("controller"))) return candidate;
            }
            return null;
        }

        private static void EnsureFolder(string parent, string child)
        {
            string path = parent + "/" + child;
            if (!AssetDatabase.IsValidFolder(path)) AssetDatabase.CreateFolder(parent, child);
        }

        private static Type FindType(string fullName)
        {
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type type = assembly.GetType(fullName);
                if (type != null) return type;
            }
            return null;
        }
    }
}
