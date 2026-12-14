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
        private const string TextureCatalogAssetPath = CatalogFolder + "/TextureCatalog.asset";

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

            CreateTextureCatalog();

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
            menu.textureCatalog = AssetDatabase.LoadAssetAtPath<TextureCatalog>(TextureCatalogAssetPath);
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

        /// <summary>
        /// Varre uma pasta escolhida em busca de modelos (FBX/OBJ), gera um prefab de
        /// catálogo para cada um em Assets/Prefabs/Furniture e adiciona as novas
        /// entradas ao CatalogDefinition sem apagar as existentes.
        /// </summary>
        [MenuItem("VR Catalog/Import Furniture Models From Folder")]
        public static void ImportFurnitureFromFolder()
        {
            string absoluteFolder = EditorUtility.OpenFolderPanel(
                "Escolha a pasta com os modelos (FBX/OBJ)", Application.dataPath + "/Models", "");
            if (string.IsNullOrEmpty(absoluteFolder)) return;

            string projectRoot = Directory.GetParent(Application.dataPath).FullName.Replace('\\', '/');
            string normalized = absoluteFolder.Replace('\\', '/');
            if (!normalized.StartsWith(projectRoot + "/Assets"))
            {
                EditorUtility.DisplayDialog(
                    "Pasta inválida",
                    "Escolha uma pasta dentro de Assets/ do projeto atual.",
                    "OK");
                return;
            }

            string relativeFolder = "Assets" + normalized.Substring((projectRoot + "/Assets").Length);

            EnsureFolder("Assets", "Prefabs");
            EnsureFolder("Assets/Prefabs", "Furniture");
            EnsureFolder("Assets", "Catalog");

            CatalogDefinition definition = AssetDatabase.LoadAssetAtPath<CatalogDefinition>(CatalogAssetPath);
            if (definition == null)
            {
                definition = ScriptableObject.CreateInstance<CatalogDefinition>();
                AssetDatabase.CreateAsset(definition, CatalogAssetPath);
            }

            string[] modelGuids = AssetDatabase.FindAssets("t:Model", new[] { relativeFolder });
            var newEntries = new List<FurnitureCatalogEntry>();
            int created = 0;
            int skipped = 0;

            foreach (string guid in modelGuids)
            {
                string modelPath = AssetDatabase.GUIDToAssetPath(guid);
                string extension = Path.GetExtension(modelPath).ToLowerInvariant();
                if (extension != ".fbx" && extension != ".obj" && extension != ".blend") continue;

                string stem = Path.GetFileNameWithoutExtension(modelPath);
                string displayName = PrettifyName(stem);
                string id = MakeId(stem);
                string prefabPath = FurnitureFolder + "/" + stem + ".prefab";

                bool prefabExisted = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) != null;

                GameObject prefab = CreateFurniturePrefab(
                    modelPath,
                    prefabPath,
                    displayName,
                    "Projeto Importado",
                    "",
                    "",
                    "Modelo importado de " + stem + ".");

                if (prefab == null)
                {
                    skipped++;
                    continue;
                }

                if (prefabExisted) skipped++; else created++;

                newEntries.Add(new FurnitureCatalogEntry
                {
                    id = id,
                    displayName = displayName,
                    furniturePrefab = prefab,
                    previewSprite = FindSprite("Assets/UI/Previews/Furniture", stem)
                });
            }

            int added = MergeFurnitureEntries(definition, newEntries);

            EditorUtility.SetDirty(definition);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            EditorUtility.DisplayDialog(
                "Importação concluída",
                $"Pasta: {relativeFolder}\n\n" +
                $"Modelos encontrados: {modelGuids.Length}\n" +
                $"Prefabs novos: {created}\n" +
                $"Prefabs já existentes (reaproveitados): {skipped}\n" +
                $"Novas entradas no catálogo: {added}",
                "OK");
        }

        /// <summary>
        /// Adiciona as entradas novas ao array de móveis do catálogo, ignorando
        /// as que já existem (mesmo id). Retorna quantas foram adicionadas.
        /// </summary>
        private static int MergeFurnitureEntries(CatalogDefinition definition, List<FurnitureCatalogEntry> newEntries)
        {
            var existing = new List<FurnitureCatalogEntry>();
            if (definition.furniture != null) existing.AddRange(definition.furniture);

            var ids = new HashSet<string>();
            foreach (var entry in existing)
            {
                if (entry != null && !string.IsNullOrEmpty(entry.id)) ids.Add(entry.id);
            }

            int added = 0;
            foreach (var entry in newEntries)
            {
                if (entry == null || string.IsNullOrEmpty(entry.id)) continue;
                if (ids.Contains(entry.id)) continue;
                existing.Add(entry);
                ids.Add(entry.id);
                added++;
            }

            definition.furniture = existing.ToArray();
            return added;
        }

        private static string MakeId(string stem)
        {
            string lower = stem.ToLowerInvariant().Trim();
            var builder = new System.Text.StringBuilder(lower.Length);
            foreach (char c in lower)
            {
                if (char.IsLetterOrDigit(c)) builder.Append(c);
                else if (c == ' ' || c == '-' || c == '_') builder.Append('_');
            }
            string id = builder.ToString().Trim('_');
            while (id.Contains("__")) id = id.Replace("__", "_");
            return string.IsNullOrEmpty(id) ? "item" : id;
        }

        private static string PrettifyName(string stem)
        {
            string clean = stem.Replace('_', ' ').Trim();
            while (clean.Contains("  ")) clean = clean.Replace("  ", " ");
            if (clean.Length == 0) return "Móvel";
            return char.ToUpperInvariant(clean[0]) + clean.Substring(1);
        }

        private static void CreateTextureCatalog()
        {
            TextureCatalog catalog = AssetDatabase.LoadAssetAtPath<TextureCatalog>(TextureCatalogAssetPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<TextureCatalog>();
                AssetDatabase.CreateAsset(catalog, TextureCatalogAssetPath);
            }

            var entries = new List<TextureCatalogEntry>();

            // Azulejos e revestimentos da cozinha (imagens que já existem no projeto).
            entries.Add(MakeTextureEntry(
                "Azulejo Azul Royal", "azulejo_azul_royal",
                "Assets/Models/Cozinha/cozinha - paredes/Magreb_Royal_Blue_Kit_Ceramic_Tiles_1_SKO_32K1.jpg",
                3f));
            entries.Add(MakeTextureEntry(
                "Azulejo Branco Liverpool", "azulejo_branco_liverpool",
                "Assets/Models/Cozinha/cozinha - paredes/PORTOBELLO___LIVERPOOL_WHITE_7X24_4___COMP_02.png",
                4f));
            entries.Add(MakeTextureEntry(
                "Porcelanato Calacatta", "porcelanato_calacata",
                "Assets/Models/Cozinha/cozinha - piso/porcelanato_calacata.jpg",
                1f));
            entries.Add(MakeTextureEntry(
                "Granito Branco Niágara", "granito_branco_niagara",
                "Assets/Models/Cozinha/Itens/Cozinha - moveis - bancada alta e cuba/granito_branco_niagara.jpg",
                1.2f));

            // Texturas adicionais (madeira, tecidos) importadas para Assets/Textures.
            entries.Add(MakeTextureEntry(
                "Madeira Fina", "madeira_fina",
                "Assets/Textures/CURA_WoodFine24_COL_3K.jpg",
                1.5f));
            entries.Add(MakeTextureEntry(
                "Tecido Tweed", "tecido_tweed",
                "Assets/Textures/CURA_Tweed_001_COLOR.jpg",
                2f));
            entries.Add(MakeTextureEntry(
                "Tecido Carpete", "tecido_carpete",
                "Assets/Textures/CURA_FabricCarpet001_COL_VAR2_3K.jpg",
                1.5f));

            // Presets de cor sólida que já existem na PlantaMaterialLibrary.
            entries.Add(MakeColorEntry("Gesso Branco", "plaster_white", new Color(0.92f, 0.92f, 0.90f)));
            entries.Add(MakeColorEntry("Tijolo Aparente", "brick_exposed", new Color(0.60f, 0.30f, 0.22f)));
            entries.Add(MakeColorEntry("Madeira Parquet", "wood_parquet", new Color(0.55f, 0.37f, 0.20f)));
            entries.Add(MakeColorEntry("Concreto", "concrete", new Color(0.60f, 0.60f, 0.62f)));
            entries.Add(MakeColorEntry("Concreto Aparente", "concrete_exposed", new Color(0.48f, 0.48f, 0.46f)));
            entries.Add(MakeColorEntry("Granito Preto", "granite_black", new Color(0.08f, 0.09f, 0.10f)));
            entries.Add(MakeColorEntry("Mármore Preto", "marble_black", new Color(0.06f, 0.06f, 0.07f)));
            entries.Add(MakeColorEntry("Porcelanato Concreto", "porcelain_concrete", new Color(0.72f, 0.74f, 0.73f)));
            entries.Add(MakeColorEntry("Pedra Travertino", "stone_travertine", new Color(0.70f, 0.59f, 0.43f)));
            entries.Add(MakeColorEntry("Carvalho", "wood_oak", new Color(0.62f, 0.42f, 0.22f)));

            catalog.textures = entries.ToArray();
            EditorUtility.SetDirty(catalog);
        }

        private static TextureCatalogEntry MakeTextureEntry(string displayName, string materialName, string texturePath, float tilingPerMeter)
        {
            Texture2D texture = ConfigureRepeatableTexture(texturePath);
            if (texture == null)
            {
                Debug.LogWarning("[CatalogMenuSetup] Textura não encontrada: " + texturePath);
            }
            return new TextureCatalogEntry
            {
                displayName = displayName,
                materialName = materialName,
                texture = texture,
                baseColor = Color.white,
                tilingPerMeter = tilingPerMeter,
                previewSprite = null
            };
        }

        private static TextureCatalogEntry MakeColorEntry(string displayName, string materialName, Color color)
        {
            return new TextureCatalogEntry
            {
                displayName = displayName,
                materialName = materialName,
                texture = null,
                baseColor = color,
                tilingPerMeter = 1f
            };
        }

        /// <summary>
        /// Garante que a imagem seja importada como Texture (não Sprite) e com
        /// wrapMode Repeat, para que os azulejos possam repetir corretamente.
        /// </summary>
        private static Texture2D ConfigureRepeatableTexture(string path)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null)
            {
                bool changed = false;
                if (importer.textureType != TextureImporterType.Default)
                {
                    importer.textureType = TextureImporterType.Default;
                    changed = true;
                }
                if (importer.wrapMode != TextureWrapMode.Repeat)
                {
                    importer.wrapMode = TextureWrapMode.Repeat;
                    changed = true;
                }
                if (changed)
                {
                    importer.SaveAndReimport();
                }
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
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
