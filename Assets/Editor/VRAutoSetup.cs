using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Catalog;
using Planta;

/// <summary>
/// Script de Editor para automatizar a configuração do Meta Quest e montar a cena VR inicial.
/// Acesse pelo menu superior do Unity: Trabalho RV > 1. Configurar Quest e Cena Inicial.
/// </summary>
public static class VRAutoSetup
{
    [MenuItem("Trabalho RV/1. Configurar Quest e Cena Inicial")]
    public static void RunSetup()
    {
        ConfigurePlayerSettings();
        SetupFloor();
        SetupInteractionManager();
        SetupFurnitureInfoCanvas();

        EditorUtility.DisplayDialog(
            "Configuração Concluída!",
            "As configurações do Meta Quest (IL2CPP, ARM64, Linear, API 32) e a cena inicial (Piso + Painel de Ficha Técnica) foram criadas!\n\n" +
            "Agora clique em: Trabalho RV > 2. Adicionar XR Origin, Simulador e Cadeira.",
            "Entendi!"
        );
    }

    [MenuItem("Trabalho RV/2. Adicionar XR Origin, Simulador e Cadeira")]
    public static void SetupRigAndSampleChair()
    {
        SpawnPrefabIfMissing(
            "Assets/Samples/XR Interaction Toolkit/3.7.0/Starter Assets/Prefabs/XR Origin (XR Rig).prefab",
            "XR Origin (XR Rig)"
        );

        // Remove a câmera padrão antiga se o XR Origin foi adicionado (evita 2 câmeras na cena)
        GameObject oldCam = GameObject.Find("Main Camera");
        if (oldCam != null && oldCam.transform.parent == null)
        {
            Undo.DestroyObjectImmediate(oldCam);
        }

        SpawnPrefabIfMissing(
            "Assets/Samples/XR Interaction Toolkit/3.7.0/XR Device Simulator/XR Device Simulator.prefab",
            "XR Device Simulator"
        );

        SetupSampleChair();

        EditorUtility.DisplayDialog(
            "Cena VR Pronta!",
            "XR Origin, XR Device Simulator e a Cadeira de Jantar interativa foram adicionados na cena.\n\n" +
            "Dica: Se a cadeira parecer gigante ou minúscula, clique em Assets/Models/Cadeira_Jantar.fbx, ajuste 'Scale Factor' na aba Model do Inspector e clique em Apply.\n\n" +
            "Aperte PLAY no Unity para testar!",
            "Vamos testar!"
        );
    }

    private static void SpawnPrefabIfMissing(string assetPath, string objectName)
    {
        if (GameObject.Find(objectName) != null) return;

        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
        if (prefab == null)
        {
            Debug.LogWarning($"[Trabalho RV] Prefab não encontrado em: {assetPath}");
            return;
        }

        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        instance.name = objectName;
        instance.transform.position = Vector3.zero;
        Undo.RegisterCreatedObjectUndo(instance, $"Adicionar {objectName}");
    }

    private static void SetupSampleChair()
    {
        if (GameObject.Find("Cadeira_Jantar_Interativa") != null) return;

        GameObject modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/Cadeira_Jantar.fbx");
        if (modelAsset == null)
        {
            Debug.LogWarning("[Trabalho RV] Modelo Assets/Models/Cadeira_Jantar.fbx não encontrado.");
            return;
        }

        GameObject root = new GameObject("Cadeira_Jantar_Interativa");
        root.transform.position = new Vector3(0f, 0f, 2f);

        GameObject visual = (GameObject)PrefabUtility.InstantiatePrefab(modelAsset);
        visual.transform.SetParent(root.transform, false);

        // Calcula os limites da malha para criar um BoxCollider simples (ideal para Quest)
        Bounds bounds = CalculateHierarchyBounds(visual);
        BoxCollider box = root.AddComponent<BoxCollider>();
        box.center = root.transform.InverseTransformPoint(bounds.center);
        box.size = bounds.size;

        Rigidbody rb = root.AddComponent<Rigidbody>();
        rb.useGravity = true;
        rb.isKinematic = false;
        rb.linearDamping = 4f;
        rb.angularDamping = 4f;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;

        FurnitureData data = root.AddComponent<FurnitureData>();
        data.furnitureName = "Cadeira de Jantar";
        data.brand = "3D Warehouse (Exemplo)";
        data.dimensions = "55 x 52 x 82 cm";
        data.price = "R$ 890,00";
        data.description = "Modelo importado do SketchUp (.skp -> .fbx). Clique para ver informações e segure para mover.";

        FloorSnapConstraint snap = root.AddComponent<FloorSnapConstraint>();
        snap.floorY = 0f;

        Type grabType = FindType("UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable");
        if (grabType != null)
        {
            Component grab = root.AddComponent(grabType);
            var selectEnteredProp = grabType.GetProperty("selectEntered");
            var selectExitedProp = grabType.GetProperty("selectExited");

            if (selectEnteredProp?.GetValue(grab) is UnityEngine.Events.UnityEventBase enterEvent)
            {
                UnityEventTools.AddVoidPersistentListener(enterEvent, data.OpenInfoCard);
            }

            if (selectExitedProp?.GetValue(grab) is UnityEngine.Events.UnityEventBase exitEvent)
            {
                UnityEventTools.AddVoidPersistentListener(exitEvent, snap.SnapToFloor);
            }
        }

        snap.SnapToFloor();
        Undo.RegisterCreatedObjectUndo(root, "Criar Cadeira_Jantar_Interativa");
    }

    [MenuItem("Trabalho RV/3. Transformar Selecionado em Móvel Interativo")]
    public static void ConvertSelectedToFurniture()
    {
        GameObject selected = Selection.activeGameObject;
        if (selected == null)
        {
            EditorUtility.DisplayDialog("Nenhum objeto selecionado", "Clique em um modelo 3D na Hierarchy antes de usar esta opção.", "OK");
            return;
        }

        if (EditorUtility.IsPersistent(selected))
        {
            EditorUtility.DisplayDialog("Objeto está na pasta Project", "Arraste o modelo para dentro da cena (Hierarchy) primeiro, selecione ele na Hierarchy e clique no botão 3 novamente.", "OK");
            return;
        }

        Undo.RegisterFullObjectHierarchyUndo(selected, "Transformar em Móvel Interativo");

        Bounds bounds = CalculateHierarchyBounds(selected);

        if (selected.GetComponent<Collider>() == null)
        {
            BoxCollider box = Undo.AddComponent<BoxCollider>(selected);
            box.center = selected.transform.InverseTransformPoint(bounds.center);
            Vector3 localSize = selected.transform.InverseTransformVector(bounds.size);
            box.size = new Vector3(Mathf.Abs(localSize.x), Mathf.Abs(localSize.y), Mathf.Abs(localSize.z));
        }

        Rigidbody rb = selected.GetComponent<Rigidbody>();
        if (rb == null) rb = Undo.AddComponent<Rigidbody>(selected);
        rb.useGravity = true;
        rb.isKinematic = false;
        rb.linearDamping = 4f;
        rb.angularDamping = 4f;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;

        FurnitureData data = selected.GetComponent<FurnitureData>();
        if (data == null) data = Undo.AddComponent<FurnitureData>(selected);
        if (data.furnitureName == "Nome do Móvel")
        {
            data.furnitureName = selected.name;
        }
        if (data.dimensions == "00 x 00 x 00 cm")
        {
            data.dimensions = $"{bounds.size.x * 100f:F0} x {bounds.size.y * 100f:F0} x {bounds.size.z * 100f:F0} cm";
        }

        FloorSnapConstraint snap = selected.GetComponent<FloorSnapConstraint>();
        if (snap == null) snap = Undo.AddComponent<FloorSnapConstraint>(selected);
        snap.floorY = 0f;

        Type grabType = FindType("UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable");
        if (grabType != null)
        {
            Component grab = selected.GetComponent(grabType);
            if (grab == null) grab = Undo.AddComponent(selected, grabType);

            var movementProp = grabType.GetProperty("movementType");
            if (movementProp != null && movementProp.PropertyType.IsEnum)
            {
                movementProp.SetValue(grab, Enum.Parse(movementProp.PropertyType, "VelocityTracking"));
            }

            var throwProp = grabType.GetProperty("throwOnDetach");
            if (throwProp != null && throwProp.PropertyType == typeof(bool))
            {
                throwProp.SetValue(grab, false);
            }

            var selectEnteredProp = grabType.GetProperty("selectEntered");
            var selectExitedProp = grabType.GetProperty("selectExited");

            if (selectEnteredProp?.GetValue(grab) is UnityEngine.Events.UnityEventBase enterEvent && enterEvent.GetPersistentEventCount() == 0)
            {
                UnityEventTools.AddVoidPersistentListener(enterEvent, data.OpenInfoCard);
            }

            if (selectExitedProp?.GetValue(grab) is UnityEngine.Events.UnityEventBase exitEvent && exitEvent.GetPersistentEventCount() == 0)
            {
                UnityEventTools.AddVoidPersistentListener(exitEvent, snap.SnapToFloor);
            }
        }

        // Alinha no chão usando o bounds calculado no Editor
        float deltaY = 0f - bounds.min.y;
        selected.transform.position += new Vector3(0f, deltaY, 0f);

        string materialSummary = SetupMaterialsAndTexturesForObject(selected);
        string catalogSummary = SavePrefabAndRegisterInCatalog(selected, data);

        EditorUtility.SetDirty(selected);
        PrefabUtility.RecordPrefabInstancePropertyModifications(selected);
        EditorUtility.DisplayDialog(
            "Pronto!",
            $"'{selected.name}' agora é um móvel interativo completo!\n" +
            $"• Dimensões detectadas: {data.dimensions}\n" +
            $"{materialSummary}\n" +
            $"{catalogSummary}",
            "OK"
        );
    }

    private static string SavePrefabAndRegisterInCatalog(GameObject target, FurnitureData data)
    {
        EnsureFolder("Assets/Prefabs");
        EnsureFolder("Assets/Prefabs/Furniture");

        string safeFileName = SanitizeFileName(target.name);
        string prefabPath = $"Assets/Prefabs/Furniture/{safeFileName}.prefab";

        // Se já veio de um Prefab diferente (ex: FBX), desempacota antes para salvar como Prefab próprio em Prefabs/Furniture
        if (PrefabUtility.IsPartOfAnyPrefab(target))
        {
            string existingAssetPath = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(target);
            if (!string.Equals(existingAssetPath, prefabPath, StringComparison.OrdinalIgnoreCase))
            {
                GameObject root = PrefabUtility.GetOutermostPrefabInstanceRoot(target);
                if (root != null)
                {
                    PrefabUtility.UnpackPrefabInstance(root, PrefabUnpackMode.Completely, InteractionMode.UserAction);
                }
            }
        }

        GameObject savedPrefab = PrefabUtility.SaveAsPrefabAssetAndConnect(target, prefabPath, InteractionMode.UserAction);

        const string catalogPath = "Assets/Catalog/CatalogDefinition.asset";
        CatalogDefinition definition = AssetDatabase.LoadAssetAtPath<CatalogDefinition>(catalogPath);
        if (definition == null)
        {
            return $"• Prefab salvo em {prefabPath} (CatalogDefinition não encontrado para cadastro automático).";
        }

        string entryId = safeFileName.ToLowerInvariant().Replace(" ", "_");
        string displayName = string.IsNullOrWhiteSpace(data.furnitureName) ? target.name : data.furnitureName;

        List<FurnitureCatalogEntry> list = definition.furniture != null
            ? new List<FurnitureCatalogEntry>(definition.furniture)
            : new List<FurnitureCatalogEntry>();

        int existingIndex = list.FindIndex(e =>
            e != null && (e.furniturePrefab == savedPrefab || string.Equals(e.id, entryId, StringComparison.OrdinalIgnoreCase)));

        if (existingIndex >= 0)
        {
            list[existingIndex].displayName = displayName;
            list[existingIndex].furniturePrefab = savedPrefab;
        }
        else
        {
            list.Add(new FurnitureCatalogEntry
            {
                id = entryId,
                displayName = displayName,
                furniturePrefab = savedPrefab,
                previewSprite = null
            });
        }

        definition.furniture = list.ToArray();
        EditorUtility.SetDirty(definition);
        AssetDatabase.SaveAssets();

        return $"• Catálogo: '{displayName}' cadastrado em CatalogDefinition (aba FURNITURE).";
    }

    private struct MaterialTextureLinks
    {
        public string albedoTex;
        public string normalTex;
    }

    private static string SetupMaterialsAndTexturesForObject(GameObject target)
    {
        string assetPath = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(target);
        if (string.IsNullOrEmpty(assetPath))
        {
            MeshFilter mf = target.GetComponentInChildren<MeshFilter>(true);
            if (mf != null && mf.sharedMesh != null)
            {
                assetPath = AssetDatabase.GetAssetPath(mf.sharedMesh);
            }
        }

        if (string.IsNullOrEmpty(assetPath) || !assetPath.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase))
        {
            return "• Materiais: modelo não veio de um arquivo .fbx.";
        }

        ModelImporter importer = AssetImporter.GetAtPath(assetPath) as ModelImporter;
        if (importer == null) return "• Materiais: não foi possível ler o ModelImporter.";

        string modelName = Path.GetFileNameWithoutExtension(assetPath);
        string matFolder = $"Assets/Materials/{modelName}";
        string texFolder = $"{matFolder}/Textures";

        EnsureFolder("Assets/Materials");
        EnsureFolder(matFolder);
        EnsureFolder(texFolder);

        // 1. Extrai texturas via Unity e faz fallback direto no binário do .fbx (resolve casos do ImageToStl)
        importer.ExtractTextures(texFolder);
        Dictionary<string, string> texMap = ExtractEmbeddedFbxTextures(assetPath, texFolder);
        AssetDatabase.Refresh();

        // 2. Configura mapas normais (_normal) e indexa todas as texturas da pasta
        foreach (string file in Directory.GetFiles(texFolder))
        {
            if (file.EndsWith(".meta", StringComparison.OrdinalIgnoreCase)) continue;
            string unityTexPath = file.Replace("\\", "/");
            string key = Path.GetFileNameWithoutExtension(unityTexPath);
            texMap[key] = unityTexPath;

            if (key.EndsWith("_normal", StringComparison.OrdinalIgnoreCase))
            {
                TextureImporter texImp = AssetImporter.GetAtPath(unityTexPath) as TextureImporter;
                if (texImp != null && texImp.textureType != TextureImporterType.NormalMap)
                {
                    texImp.textureType = TextureImporterType.NormalMap;
                    texImp.SaveAndReimport();
                }
            }
        }

        // 3. Extrai materiais ainda embutidos no .fbx
        int extractedMats = 0;
        foreach (UnityEngine.Object sub in AssetDatabase.LoadAllAssetsAtPath(assetPath))
        {
            if (sub is Material subMat)
            {
                string safeName = SanitizeFileName(subMat.name);
                string destPath = $"{matFolder}/{safeName}.mat";
                if (!File.Exists(destPath))
                {
                    if (string.IsNullOrEmpty(AssetDatabase.ExtractAsset(subMat, destPath)))
                    {
                        extractedMats++;
                    }
                }
            }
        }

        if (extractedMats > 0)
        {
            AssetDatabase.WriteImportSettingsIfDirty(assetPath);
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            AssetDatabase.Refresh();
        }

        // 4. Lê as conexões Material <-> Texture direto do .fbx e conecta nos materiais da cena
        Dictionary<string, MaterialTextureLinks> fbxLinks = ParseFbxMaterialTextureLinks(assetPath);
        int linkedCount = 0;
        HashSet<Material> processedMats = new HashSet<Material>();

        foreach (Renderer rend in target.GetComponentsInChildren<Renderer>(true))
        {
            foreach (Material mat in rend.sharedMaterials)
            {
                if (mat == null || !processedMats.Add(mat)) continue;

                string normMatName = NormalizeKey(mat.name);
                if (!fbxLinks.TryGetValue(normMatName, out MaterialTextureLinks links))
                {
                    // Tenta casar nomes duplicados como Suede_Dark_Gray1 -> Suede_Dark_Gray
                    string trimmed = normMatName.TrimEnd('0', '1', '2', '3', '4', '5', '6', '7', '8', '9');
                    fbxLinks.TryGetValue(trimmed, out links);
                }

                bool changed = false;
                if (!string.IsNullOrEmpty(links.albedoTex) && texMap.TryGetValue(links.albedoTex, out string albedoPath))
                {
                    Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(albedoPath);
                    if (tex != null && mat.GetTexture("_MainTex") != tex)
                    {
                        mat.SetTexture("_MainTex", tex);
                        mat.SetColor("_Color", Color.white);
                        changed = true;
                    }
                }

                if (!string.IsNullOrEmpty(links.normalTex) && texMap.TryGetValue(links.normalTex, out string normPath))
                {
                    Texture2D normTex = AssetDatabase.LoadAssetAtPath<Texture2D>(normPath);
                    if (normTex != null && mat.GetTexture("_BumpMap") != normTex)
                    {
                        mat.SetTexture("_BumpMap", normTex);
                        mat.EnableKeyword("_NORMALMAP");
                        changed = true;
                    }
                }

                if (changed)
                {
                    EditorUtility.SetDirty(mat);
                    linkedCount++;
                }
            }
        }

        AssetDatabase.SaveAssets();
        return $"• Texturas extraídas: {texMap.Count} | Materiais atualizados: {linkedCount} (pasta {matFolder})";
    }

    private static Dictionary<string, string> ExtractEmbeddedFbxTextures(string fbxAssetPath, string texFolder)
    {
        Dictionary<string, string> result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        byte[] data = File.ReadAllBytes(fbxAssetPath);
        byte[] relPattern = Encoding.ASCII.GetBytes("RelativeFilenameS");
        byte[] contentPattern = Encoding.ASCII.GetBytes("ContentR");

        int pos = 0;
        while ((pos = IndexOfBytes(data, relPattern, pos, data.Length)) >= 0)
        {
            int lenOffset = pos + relPattern.Length;
            if (lenOffset + 4 > data.Length) break;

            int strLen = BitConverter.ToInt32(data, lenOffset);
            int strStart = lenOffset + 4;
            pos = strStart;

            if (strLen <= 0 || strLen > 260 || strStart + strLen > data.Length) continue;

            string relFile = Encoding.UTF8.GetString(data, strStart, strLen);
            string fileName = Path.GetFileName(relFile);
            if (!IsSupportedImage(fileName)) continue;

            int searchLimit = Math.Min(data.Length, strStart + strLen + 512);
            int cPos = IndexOfBytes(data, contentPattern, strStart + strLen, searchLimit);
            if (cPos < 0 || cPos + contentPattern.Length + 4 > data.Length) continue;

            int imgLen = BitConverter.ToInt32(data, cPos + contentPattern.Length);
            int imgStart = cPos + contentPattern.Length + 4;
            if (imgLen <= 16 || imgStart + imgLen > data.Length) continue;

            string outPath = $"{texFolder}/{fileName}";
            if (!File.Exists(outPath))
            {
                byte[] imgBytes = new byte[imgLen];
                Buffer.BlockCopy(data, imgStart, imgBytes, 0, imgLen);
                File.WriteAllBytes(outPath, imgBytes);
            }

            result[Path.GetFileNameWithoutExtension(fileName)] = outPath;
            pos = imgStart + imgLen;
        }

        return result;
    }

    private static Dictionary<string, MaterialTextureLinks> ParseFbxMaterialTextureLinks(string fbxAssetPath)
    {
        Dictionary<string, MaterialTextureLinks> matLinks = new Dictionary<string, MaterialTextureLinks>(StringComparer.OrdinalIgnoreCase);
        byte[] data = File.ReadAllBytes(fbxAssetPath);

        Dictionary<long, string> materialIds = ReadFbxNodeIds(data, "\0\x01Material");
        Dictionary<long, string> textureIds = ReadFbxNodeIds(data, "\0\x01Texture");

        byte[] opPattern = new byte[] { (byte)'S', 0x02, 0x00, 0x00, 0x00, (byte)'O', (byte)'P', (byte)'L' };
        int pos = 0;
        while ((pos = IndexOfBytes(data, opPattern, pos, data.Length)) >= 0)
        {
            if (pos + 30 > data.Length) break;

            long srcId = BitConverter.ToInt64(data, pos + 8);
            if (data[pos + 16] != (byte)'L' || data[pos + 25] != (byte)'S')
            {
                pos += 8;
                continue;
            }

            long dstId = BitConverter.ToInt64(data, pos + 17);
            int propLen = BitConverter.ToInt32(data, pos + 26);
            if (propLen <= 0 || propLen > 128 || pos + 30 + propLen > data.Length)
            {
                pos += 8;
                continue;
            }

            string propName = Encoding.UTF8.GetString(data, pos + 30, propLen);
            if (textureIds.TryGetValue(srcId, out string texName) && materialIds.TryGetValue(dstId, out string matName))
            {
                string key = NormalizeKey(matName);
                matLinks.TryGetValue(key, out MaterialTextureLinks entry);

                if (propName.IndexOf("Diffuse", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    entry.albedoTex = texName;
                }
                else if (propName.IndexOf("Normal", StringComparison.OrdinalIgnoreCase) >= 0 ||
                         propName.IndexOf("Bump", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    entry.normalTex = texName;
                }

                matLinks[key] = entry;
            }

            pos += 30 + propLen;
        }

        return matLinks;
    }

    private static Dictionary<long, string> ReadFbxNodeIds(byte[] data, string typeSuffix)
    {
        Dictionary<long, string> map = new Dictionary<long, string>();
        byte[] suffix = Encoding.ASCII.GetBytes(typeSuffix);
        int pos = 0;

        while ((pos = IndexOfBytes(data, suffix, pos, data.Length)) >= 0)
        {
            int minS = Math.Max(9, pos - 128);
            for (int s = pos - 1; s >= minS; s--)
            {
                if (data[s] == (byte)'S' && data[s - 9] == (byte)'L')
                {
                    int strLen = BitConverter.ToInt32(data, s + 1);
                    if (strLen == (pos + suffix.Length) - (s + 5))
                    {
                        long id = BitConverter.ToInt64(data, s - 8);
                        string name = Encoding.UTF8.GetString(data, s + 5, pos - (s + 5));
                        map[id] = name;
                        break;
                    }
                }
            }
            pos += suffix.Length;
        }

        return map;
    }

    private static int IndexOfBytes(byte[] haystack, byte[] needle, int start, int end)
    {
        int limit = Math.Min(end, haystack.Length) - needle.Length;
        for (int i = start; i <= limit; i++)
        {
            bool match = true;
            for (int j = 0; j < needle.Length; j++)
            {
                if (haystack[i + j] != needle[j])
                {
                    match = false;
                    break;
                }
            }
            if (match) return i;
        }
        return -1;
    }

    private static bool IsSupportedImage(string fileName)
    {
        string ext = Path.GetExtension(fileName);
        return ext.Equals(".png", StringComparison.OrdinalIgnoreCase) ||
               ext.Equals(".jpg", StringComparison.OrdinalIgnoreCase) ||
               ext.Equals(".jpeg", StringComparison.OrdinalIgnoreCase) ||
               ext.Equals(".tga", StringComparison.OrdinalIgnoreCase) ||
               ext.Equals(".bmp", StringComparison.OrdinalIgnoreCase);
    }

    private static string SanitizeFileName(string name)
    {
        return string.Join("_", name.Split(Path.GetInvalidFileNameChars()));
    }

    private static string NormalizeKey(string name)
    {
        return name.Replace("<", "_").Replace(">", "_").Replace(" ", "_").Trim();
    }

    private static void EnsureFolder(string folderPath)
    {
        if (AssetDatabase.IsValidFolder(folderPath)) return;
        string parent = System.IO.Path.GetDirectoryName(folderPath).Replace("\\", "/");
        string folderName = System.IO.Path.GetFileName(folderPath);
        if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, folderName);
    }

    [MenuItem("Trabalho RV/4. Criar Sala Modelo (Paredes, Materiais e Luz)")]
    public static void CreateSampleRoom()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Materials"))
        {
            AssetDatabase.CreateFolder("Assets", "Materials");
        }

        // Materiais simples e leves para Quest
        Material floorMat = CreateOrLoadMaterial("Assets/Materials/Piso_Madeira.mat", new Color(0.72f, 0.56f, 0.40f), 0.35f);
        Material wallMat = CreateOrLoadMaterial("Assets/Materials/Parede_Fosca.mat", new Color(0.92f, 0.90f, 0.87f), 0.08f);

        GameObject floor = GameObject.Find("Piso_Ambiente");
        if (floor != null)
        {
            var r = floor.GetComponent<Renderer>();
            if (r != null) r.sharedMaterial = floorMat;
        }

        if (GameObject.Find("Ambiente_Paredes") == null)
        {
            GameObject room = new GameObject("Ambiente_Paredes");
            Undo.RegisterCreatedObjectUndo(room, "Criar Ambiente_Paredes");

            // Sala 6m x 6m com pé-direito de 2.8m e vão de janela na parede da frente
            CreateWall(room.transform, "Parede_Fundo", new Vector3(0f, 1.4f, 4f), new Vector3(6.3f, 2.8f, 0.15f), wallMat);
            CreateWall(room.transform, "Parede_Esquerda", new Vector3(-3.075f, 1.4f, 1f), new Vector3(0.15f, 2.8f, 6f), wallMat);
            CreateWall(room.transform, "Parede_Direita", new Vector3(3.075f, 1.4f, 1f), new Vector3(0.15f, 2.8f, 6f), wallMat);

            // Parede traseira dividida para deixar uma abertura de porta (1m de largura)
            CreateWall(room.transform, "Parede_Entrada_Esq", new Vector3(-1.8f, 1.4f, -2f), new Vector3(2.7f, 2.8f, 0.15f), wallMat);
            CreateWall(room.transform, "Parede_Entrada_Dir", new Vector3(1.8f, 1.4f, -2f), new Vector3(2.7f, 2.8f, 0.15f), wallMat);
            CreateWall(room.transform, "Parede_Entrada_Topo", new Vector3(0f, 2.45f, -2f), new Vector3(1.1f, 0.7f, 0.15f), wallMat);
        }

        // Luz interna suave
        if (GameObject.Find("Luz_Sala") == null)
        {
            GameObject lightGo = new GameObject("Luz_Sala");
            Light pointLight = lightGo.AddComponent<Light>();
            pointLight.type = LightType.Point;
            pointLight.range = 10f;
            pointLight.intensity = 1.6f;
            pointLight.color = new Color(1f, 0.95f, 0.88f); // Luz quente aconchegante
            lightGo.transform.position = new Vector3(0f, 2.6f, 1f);
            Undo.RegisterCreatedObjectUndo(lightGo, "Criar Luz_Sala");
        }

        // Reflection Probe para reflexos realistas no piso e móveis (leve no Quest)
        if (GameObject.Find("ReflectionProbe_Sala") == null)
        {
            GameObject probeGo = new GameObject("ReflectionProbe_Sala");
            ReflectionProbe probe = probeGo.AddComponent<ReflectionProbe>();
            probe.size = new Vector3(7f, 3.5f, 7f);
            probe.mode = UnityEngine.Rendering.ReflectionProbeMode.Realtime;
            probe.refreshMode = UnityEngine.Rendering.ReflectionProbeRefreshMode.OnAwake;
            probeGo.transform.position = new Vector3(0f, 1.5f, 1f);
            Undo.RegisterCreatedObjectUndo(probeGo, "Criar ReflectionProbe_Sala");
        }

        AssetDatabase.SaveAssets();
        EditorUtility.DisplayDialog(
            "Sala Modelo Criada!",
            "Paredes (6m x 6m), materiais editáveis (em Assets/Materials), luz interna e Reflection Probe foram adicionados!\n\n" +
            "Você pode selecionar qualquer parede na Hierarchy e mover/esticar usando a ferramenta Scale (R) ou Move (W).",
            "Perfeito!"
        );
    }

    private static void CreateWall(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat)
    {
        GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
        wall.name = name;
        wall.transform.SetParent(parent, false);
        wall.transform.position = pos;
        wall.transform.localScale = scale;
        wall.isStatic = true;
        var r = wall.GetComponent<Renderer>();
        if (r != null) r.sharedMaterial = mat;
    }

    private static Material CreateOrLoadMaterial(string path, Color color, float smoothness)
    {
        Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing != null) return existing;

        Shader shader = Shader.Find("Standard");
        Material mat = new Material(shader);
        mat.color = color;
        mat.SetFloat("_Glossiness", smoothness);
        AssetDatabase.CreateAsset(mat, path);
        return mat;
    }

    [MenuItem("Trabalho RV/5. Montar Cozinha (Piso, Paredes e Porta)")]
    public static void SetupKitchenEnvironment()
    {
        string baseFolder = "Assets/Models/Cozinha";
        GameObject floorPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{baseFolder}/cozinha - piso.fbx");
        GameObject wallsPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{baseFolder}/cozinha - paredes.fbx");
        GameObject closedDoorPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{baseFolder}/cozinha - porta fechada.fbx");
        GameObject openDoorPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{baseFolder}/cozinha - porta aberta.fbx");

        if (floorPrefab == null || wallsPrefab == null)
        {
            EditorUtility.DisplayDialog(
                "Arquivos não encontrados",
                "Não encontrei os arquivos da cozinha em Assets/Models/Cozinha/. Aguarde o Unity terminar de importar os modelos e tente novamente.",
                "OK"
            );
            return;
        }

        // Corrige a escala dos 4 FBX (SketchUp salvou em metros mas com UnitScaleFactor=1cm -> Unity reduzia 100x)
        string[] fbxPaths =
        {
            $"{baseFolder}/cozinha - piso.fbx",
            $"{baseFolder}/cozinha - paredes.fbx",
            $"{baseFolder}/cozinha - porta fechada.fbx",
            $"{baseFolder}/cozinha - porta aberta.fbx"
        };
        foreach (string fbxPath in fbxPaths)
        {
            ModelImporter imp = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
            if (imp != null && (imp.useFileScale || Math.Abs(imp.globalScale - 1f) > 0.001f))
            {
                imp.useFileScale = false;
                imp.globalScale = 1f;
                imp.SaveAndReimport();
            }
        }

        // Otimiza texturas grandes das paredes para o Meta Quest (Max Size 1024)
        OptimizeFolderTextures($"{baseFolder}/cozinha - paredes", 1024);

        // Extrai materiais do piso e paredes para poder vincular as texturas das pastas do SketchUp
        ExtractMaterialsToFolder($"{baseFolder}/cozinha - piso.fbx", "Assets/Materials/Cozinha");
        ExtractMaterialsToFolder($"{baseFolder}/cozinha - paredes.fbx", "Assets/Materials/Cozinha");

        GameObject oldRoom = GameObject.Find("Ambiente_Paredes");
        if (oldRoom != null) oldRoom.SetActive(false);

        GameObject existing = GameObject.Find("Cozinha_Ambiente");
        if (existing != null) Undo.DestroyObjectImmediate(existing);

        GameObject kitchenRoot = new GameObject("Cozinha_Ambiente");
        Undo.RegisterCreatedObjectUndo(kitchenRoot, "Montar Cozinha");

        // 1. Piso da Cozinha (MeshCollider + Teletransporte + Superfície para catálogo)
        GameObject floorGo = (GameObject)PrefabUtility.InstantiatePrefab(floorPrefab);
        floorGo.name = "Cozinha_Piso";
        floorGo.transform.SetParent(kitchenRoot.transform, false);
        AddMeshColliders(floorGo, true);
        BindTexturesFromFolder(floorGo, $"{baseFolder}/cozinha - piso");

        Type teleportAreaType = FindType("UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation.TeleportationArea");
        if (teleportAreaType != null) floorGo.AddComponent(teleportAreaType);
        floorGo.AddComponent<PlantaPlacementSurface>();

        // 2. Paredes da Cozinha (MeshCollider sólido, estático)
        GameObject wallsGo = (GameObject)PrefabUtility.InstantiatePrefab(wallsPrefab);
        wallsGo.name = "Cozinha_Paredes";
        wallsGo.transform.SetParent(kitchenRoot.transform, false);
        AddMeshColliders(wallsGo, true);
        BindTexturesFromFolder(wallsGo, $"{baseFolder}/cozinha - paredes");

        // 3. Porta Interativa (começa fechada; clicar alterna entre fechada e aberta)
        if (closedDoorPrefab != null && openDoorPrefab != null)
        {
            GameObject doorRoot = new GameObject("Cozinha_Porta_Interativa");
            doorRoot.transform.SetParent(kitchenRoot.transform, false);

            GameObject closedGo = (GameObject)PrefabUtility.InstantiatePrefab(closedDoorPrefab);
            closedGo.name = "Porta_Fechada";
            closedGo.transform.SetParent(doorRoot.transform, false);
            AddMeshColliders(closedGo, false);

            GameObject openGo = (GameObject)PrefabUtility.InstantiatePrefab(openDoorPrefab);
            openGo.name = "Porta_Aberta";
            openGo.transform.SetParent(doorRoot.transform, false);
            AddMeshColliders(openGo, false);
            openGo.SetActive(false);

            DoorToggle toggle = doorRoot.AddComponent<DoorToggle>();
            toggle.closedDoor = closedGo;
            toggle.openDoor = openGo;
            toggle.isOpen = false;

            Type simpleInteractableType = FindType("UnityEngine.XR.Interaction.Toolkit.Interactables.XRSimpleInteractable");
            if (simpleInteractableType != null)
            {
                // Cada estado da porta precisa do seu próprio XRSimpleInteractable para o XRI registrar os colisores corretamente
                foreach (GameObject doorState in new[] { closedGo, openGo })
                {
                    Component interactable = doorState.AddComponent(simpleInteractableType);
                    var selectEnteredProp = simpleInteractableType.GetProperty("selectEntered");
                    if (selectEnteredProp?.GetValue(interactable) is UnityEngine.Events.UnityEventBase enterEvent)
                    {
                        UnityEventTools.AddVoidPersistentListener(enterEvent, toggle.ToggleDoor);
                    }
                }
            }
        }

        // Centraliza a cozinha em (0, 0, 0) e alinha o piso com Y = 0
        Bounds floorBounds = CalculateHierarchyBounds(floorGo);
        kitchenRoot.transform.position = new Vector3(-floorBounds.center.x, -floorBounds.min.y, -floorBounds.center.z);

        EditorSceneManager.MarkSceneDirty(kitchenRoot.scene);
        Selection.activeGameObject = kitchenRoot;

        EditorUtility.DisplayDialog(
            "Cozinha Montada!",
            "Piso (com teletransporte), Paredes (com colisão e texturas otimizadas para Quest) e Porta Interativa foram adicionados!\n\n" +
            "• A porta começa fechada.\n" +
            "• No Play Mode, aponte para a porta e clique (G ou Trigger) para abrir/fechar!",
            "Testar!"
        );
    }

    private static void AddMeshColliders(GameObject root, bool markStatic)
    {
        foreach (MeshFilter mf in root.GetComponentsInChildren<MeshFilter>(true))
        {
            if (mf.gameObject.GetComponent<Collider>() == null)
            {
                mf.gameObject.AddComponent<MeshCollider>();
            }
            if (markStatic) mf.gameObject.isStatic = true;
        }
    }

    private static void OptimizeFolderTextures(string folderPath, int maxSize)
    {
        if (!AssetDatabase.IsValidFolder(folderPath)) return;
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { folderPath }))
        {
            string texPath = AssetDatabase.GUIDToAssetPath(guid);
            TextureImporter imp = AssetImporter.GetAtPath(texPath) as TextureImporter;
            if (imp != null && imp.maxTextureSize > maxSize)
            {
                imp.maxTextureSize = maxSize;
                imp.SaveAndReimport();
            }
        }
    }

    private static void ExtractMaterialsToFolder(string fbxAssetPath, string matFolder)
    {
        EnsureFolder(matFolder);
        int extracted = 0;
        foreach (UnityEngine.Object sub in AssetDatabase.LoadAllAssetsAtPath(fbxAssetPath))
        {
            if (sub is Material subMat)
            {
                string destPath = $"{matFolder}/{SanitizeFileName(subMat.name)}.mat";
                if (!File.Exists(destPath))
                {
                    if (string.IsNullOrEmpty(AssetDatabase.ExtractAsset(subMat, destPath)))
                    {
                        extracted++;
                    }
                }
            }
        }

        if (extracted > 0)
        {
            AssetDatabase.WriteImportSettingsIfDirty(fbxAssetPath);
            AssetDatabase.ImportAsset(fbxAssetPath, ImportAssetOptions.ForceUpdate);
            AssetDatabase.Refresh();
        }
    }

    private static void BindTexturesFromFolder(GameObject target, string texFolder)
    {
        if (!AssetDatabase.IsValidFolder(texFolder)) return;

        Dictionary<string, Texture2D> texturesByName = new Dictionary<string, Texture2D>(StringComparer.OrdinalIgnoreCase);
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { texFolder }))
        {
            string texPath = AssetDatabase.GUIDToAssetPath(guid);
            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            if (tex != null)
            {
                texturesByName[Path.GetFileNameWithoutExtension(texPath)] = tex;
            }
        }

        if (texturesByName.Count == 0) return;

        foreach (Renderer rend in target.GetComponentsInChildren<Renderer>(true))
        {
            foreach (Material mat in rend.sharedMaterials)
            {
                if (mat == null) continue;
                string key = SanitizeFileName(mat.name);
                if (texturesByName.TryGetValue(key, out Texture2D tex) ||
                    texturesByName.TryGetValue(key.TrimEnd('0', '1', '2', '3', '4', '5', '6', '7', '8', '9'), out tex))
                {
                    mat.SetTexture("_MainTex", tex);
                    mat.SetColor("_Color", Color.white);
                    EditorUtility.SetDirty(mat);
                }
            }
        }

        AssetDatabase.SaveAssets();
    }

    private static Bounds CalculateHierarchyBounds(GameObject go)
    {
        Renderer[] renderers = go.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0)
        {
            return new Bounds(go.transform.position + Vector3.up * 0.45f, new Vector3(0.5f, 0.9f, 0.5f));
        }

        Bounds b = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
        {
            b.Encapsulate(renderers[i].bounds);
        }
        return b;
    }

    private static void ConfigurePlayerSettings()
    {
        PlayerSettings.colorSpace = ColorSpace.Linear;
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.Android.minSdkVersion = (AndroidSdkVersions)32;
        Debug.Log("[Trabalho RV] PlayerSettings configurados para Meta Quest (Linear, IL2CPP, ARM64, API 32).");
    }

    private static void SetupFloor()
    {
        GameObject floor = GameObject.Find("Piso_Ambiente");
        if (floor != null)
        {
            floor.transform.localScale = new Vector3(10f, 1f, 10f); // 30m x 30m
            if (floor.GetComponent<PlantaPlacementSurface>() == null)
            {
                floor.AddComponent<PlantaPlacementSurface>();
            }
            EditorUtility.SetDirty(floor);
            Debug.Log("[Trabalho RV] Piso_Ambiente ampliado para 30m x 30m.");
            return;
        }

        floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
        floor.name = "Piso_Ambiente";
        floor.transform.position = Vector3.zero;
        floor.transform.localScale = new Vector3(3f, 1f, 3f); // 30m x 30m
        floor.AddComponent<PlantaPlacementSurface>();

        Type teleportAreaType = FindType("UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation.TeleportationArea");
        if (teleportAreaType != null)
        {
            floor.AddComponent(teleportAreaType);
        }

        Undo.RegisterCreatedObjectUndo(floor, "Criar Piso_Ambiente");
        Debug.Log("[Trabalho RV] Piso_Ambiente criado na cena.");
    }

    private static void SetupInteractionManager()
    {
        Type managerType = FindType("UnityEngine.XR.Interaction.Toolkit.XRInteractionManager");
        if (managerType == null || UnityEngine.Object.FindFirstObjectByType(managerType) != null) return;

        GameObject go = new GameObject("XR Interaction Manager");
        go.AddComponent(managerType);
        Undo.RegisterCreatedObjectUndo(go, "Criar XR Interaction Manager");
    }

    private static void SetupFurnitureInfoCanvas()
    {
        if (UnityEngine.Object.FindFirstObjectByType<FurnitureInfoUI>() != null) return;

        GameObject canvasGo = new GameObject("FurnitureInfoCanvas");
        Canvas canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;

        RectTransform canvasRect = canvasGo.GetComponent<RectTransform>();
        canvasRect.sizeDelta = new Vector2(520f, 360f);
        canvasRect.localScale = Vector3.one * 0.002f; // ~1m de largura no mundo VR
        canvasGo.transform.position = new Vector3(0f, 1.4f, 2f);

        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.dynamicPixelsPerUnit = 20f;
        canvasGo.AddComponent<GraphicRaycaster>();

        Type trackedRaycaster = FindType("UnityEngine.XR.Interaction.Toolkit.UI.TrackedDeviceGraphicRaycaster");
        if (trackedRaycaster != null)
        {
            canvasGo.AddComponent(trackedRaycaster);
        }

        // Fundo do painel
        GameObject panelGo = new GameObject("Panel");
        panelGo.transform.SetParent(canvasGo.transform, false);
        Image panelImg = panelGo.AddComponent<Image>();
        panelImg.color = new Color(0.09f, 0.11f, 0.14f, 0.92f);

        RectTransform panelRect = panelGo.GetComponent<RectTransform>();
        panelRect.anchorMin = Vector2.zero;
        panelRect.anchorMax = Vector2.one;
        panelRect.offsetMin = Vector2.zero;
        panelRect.offsetMax = Vector2.zero;

        VerticalLayoutGroup layout = panelGo.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(28, 28, 24, 24);
        layout.spacing = 10f;
        layout.childControlHeight = false;
        layout.childControlWidth = true;

        TMP_Text titleText = CreateLabel(panelGo.transform, "TitleText", "Nome do Móvel", 30, FontStyles.Bold, Color.white, 42f);
        TMP_Text brandText = CreateLabel(panelGo.transform, "BrandText", "Marca: -", 22, FontStyles.Normal, new Color(0.75f, 0.88f, 1f), 30f);
        TMP_Text dimText = CreateLabel(panelGo.transform, "DimensionsText", "Dimensões: -", 22, FontStyles.Normal, Color.white, 30f);
        TMP_Text priceText = CreateLabel(panelGo.transform, "PriceText", "Valor: -", 24, FontStyles.Bold, new Color(0.55f, 0.95f, 0.65f), 34f);
        TMP_Text descText = CreateLabel(panelGo.transform, "DescriptionText", "Descrição do item.", 19, FontStyles.Normal, new Color(0.85f, 0.85f, 0.85f), 85f);

        Button closeBtn = CreateCloseButton(panelGo.transform);

        FurnitureInfoUI infoUI = canvasGo.AddComponent<FurnitureInfoUI>();
        infoUI.panelRoot = panelGo;
        infoUI.titleText = titleText;
        infoUI.brandText = brandText;
        infoUI.dimensionsText = dimText;
        infoUI.priceText = priceText;
        infoUI.descriptionText = descText;

        UnityEventTools.AddPersistentListener(closeBtn.onClick, infoUI.Hide);

        Undo.RegisterCreatedObjectUndo(canvasGo, "Criar FurnitureInfoCanvas");
        Debug.Log("[Trabalho RV] FurnitureInfoCanvas criado e configurado.");
    }

    private static TMP_Text CreateLabel(Transform parent, string name, string text, float fontSize, FontStyles style, Color color, float height)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        RectTransform rect = go.AddComponent<RectTransform>();
        rect.sizeDelta = new Vector2(460f, height);

        TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.fontStyle = style;
        tmp.color = color;
        tmp.textWrappingMode = TextWrappingModes.Normal;
        return tmp;
    }

    private static Button CreateCloseButton(Transform parent)
    {
        GameObject btnGo = new GameObject("CloseButton");
        btnGo.transform.SetParent(parent, false);
        RectTransform rect = btnGo.AddComponent<RectTransform>();
        rect.sizeDelta = new Vector2(180f, 44f);

        Image img = btnGo.AddComponent<Image>();
        img.color = new Color(0.8f, 0.25f, 0.25f, 1f);

        Button btn = btnGo.AddComponent<Button>();

        GameObject txtGo = new GameObject("Text");
        txtGo.transform.SetParent(btnGo.transform, false);
        RectTransform txtRect = txtGo.AddComponent<RectTransform>();
        txtRect.anchorMin = Vector2.zero;
        txtRect.anchorMax = Vector2.one;
        txtRect.offsetMin = Vector2.zero;
        txtRect.offsetMax = Vector2.zero;

        TextMeshProUGUI tmp = txtGo.AddComponent<TextMeshProUGUI>();
        tmp.text = "Fechar";
        tmp.fontSize = 22;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color = Color.white;
        tmp.alignment = TextAlignmentOptions.Center;

        return btn;
    }

    [MenuItem("Trabalho RV/6. Importar Todos os Móveis e Objetos da Cozinha")]
    public static void ImportAllKitchenItems()
    {
        const string itemsFolder = "Assets/Models/Cozinha/Itens";
        if (!AssetDatabase.IsValidFolder(itemsFolder))
        {
            EditorUtility.DisplayDialog("Pasta não encontrada", "Não encontrei Assets/Models/Cozinha/Itens.", "OK");
            return;
        }

        GameObject kitchenRoot = GameObject.Find("Cozinha_Ambiente");
        if (kitchenRoot == null)
        {
            EditorUtility.DisplayDialog("Cozinha não montada", "Execute primeiro 'Trabalho RV > 5. Montar Cozinha (Piso, Paredes e Porta)'.", "OK");
            return;
        }

        Transform oldItems = kitchenRoot.transform.Find("Cozinha_Itens");
        if (oldItems != null) Undo.DestroyObjectImmediate(oldItems.gameObject);

        GameObject itemsRoot = new GameObject("Cozinha_Itens");
        itemsRoot.transform.SetParent(kitchenRoot.transform, false);
        Undo.RegisterCreatedObjectUndo(itemsRoot, "Importar Itens da Cozinha");

        string[] fbxGuids = AssetDatabase.FindAssets("t:Model", new[] { itemsFolder });
        Type grabType = FindType("UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable");
        int importedCount = 0;

        try
        {
            for (int i = 0; i < fbxGuids.Length; i++)
            {
                string fbxPath = AssetDatabase.GUIDToAssetPath(fbxGuids[i]);
                if (!fbxPath.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase)) continue;

                string rawName = Path.GetFileNameWithoutExtension(fbxPath);
                EditorUtility.DisplayProgressBar("Importando Cozinha", $"Configurando {rawName} ({i + 1}/{fbxGuids.Length})...", (float)i / fbxGuids.Length);

                // Corrige escala (1:1 em metros)
                ModelImporter imp = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
                if (imp != null && (imp.useFileScale || Math.Abs(imp.globalScale - 1f) > 0.001f))
                {
                    imp.useFileScale = false;
                    imp.globalScale = 1f;
                    imp.SaveAndReimport();
                }

                // Otimiza e extrai materiais/texturas da pasta correspondente (se existir)
                string texSubFolder = $"{itemsFolder}/{rawName}";
                OptimizeFolderTextures(texSubFolder, 1024);
                ExtractMaterialsToFolder(fbxPath, $"Assets/Materials/Cozinha/{SanitizeFileName(rawName)}");

                GameObject fbxPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
                if (fbxPrefab == null) continue;

                // Instancia na posição exata da cozinha para ler o Bounds montado no ambiente
                GameObject visual = (GameObject)PrefabUtility.InstantiatePrefab(fbxPrefab);
                visual.transform.position = kitchenRoot.transform.position;
                visual.transform.rotation = kitchenRoot.transform.rotation;
                Physics.SyncTransforms();

                Bounds b = CalculateHierarchyBounds(visual);
                string cleanName = FormatKitchenDisplayName(rawName);

                // Cria o pai centralizado na base do objeto (assim o Prefab funciona bem no Catálogo e na cena!)
                GameObject itemRoot = new GameObject(cleanName);
                itemRoot.transform.position = new Vector3(b.center.x, b.min.y, b.center.z);
                itemRoot.transform.rotation = Quaternion.identity;
                visual.transform.SetParent(itemRoot.transform, true);

                BindTexturesFromFolder(itemRoot, texSubFolder);

                BoxCollider box = itemRoot.AddComponent<BoxCollider>();
                box.center = new Vector3(0f, b.size.y * 0.5f, 0f);
                box.size = new Vector3(Mathf.Max(0.05f, b.size.x), Mathf.Max(0.05f, b.size.y), Mathf.Max(0.05f, b.size.z));

                Rigidbody rb = itemRoot.AddComponent<Rigidbody>();
                rb.useGravity = true;
                rb.isKinematic = false;
                rb.linearDamping = 4f;
                rb.angularDamping = 4f;
                rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
                rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;

                FurnitureData data = itemRoot.AddComponent<FurnitureData>();
                data.furnitureName = cleanName;
                data.brand = "Projeto Cozinha";
                data.dimensions = $"{b.size.x * 100f:F0} x {b.size.y * 100f:F0} x {b.size.z * 100f:F0} cm";
                data.price = "A definir";
                data.description = $"Item importado do SketchUp ({rawName}).";

                FloorSnapConstraint snap = itemRoot.AddComponent<FloorSnapConstraint>();
                snap.floorY = Mathf.Max(0f, b.min.y);

                if (grabType != null)
                {
                    Component grab = itemRoot.AddComponent(grabType);
                    var movementProp = grabType.GetProperty("movementType");
                    if (movementProp != null && movementProp.PropertyType.IsEnum)
                    {
                        movementProp.SetValue(grab, Enum.Parse(movementProp.PropertyType, "VelocityTracking"));
                    }
                    var throwProp = grabType.GetProperty("throwOnDetach");
                    if (throwProp != null && throwProp.PropertyType == typeof(bool))
                    {
                        throwProp.SetValue(grab, false);
                    }

                    var selectEnteredProp = grabType.GetProperty("selectEntered");
                    var selectExitedProp = grabType.GetProperty("selectExited");
                    if (selectEnteredProp?.GetValue(grab) is UnityEngine.Events.UnityEventBase enterEvent)
                    {
                        UnityEventTools.AddVoidPersistentListener(enterEvent, data.OpenInfoCard);
                    }
                    if (selectExitedProp?.GetValue(grab) is UnityEngine.Events.UnityEventBase exitEvent)
                    {
                        UnityEventTools.AddVoidPersistentListener(exitEvent, snap.SnapToFloor);
                    }
                }

                // Salva Prefab em Assets/Prefabs/Furniture e cadastra no CatalogDefinition
                SavePrefabAndRegisterInCatalog(itemRoot, data);

                // Coloca dentro de Cozinha_Itens mantendo a posição exata na cozinha
                itemRoot.transform.SetParent(itemsRoot.transform, true);
                importedCount++;
            }
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }

        EditorSceneManager.MarkSceneDirty(kitchenRoot.scene);
        EditorUtility.DisplayDialog(
            "Itens da Cozinha Importados!",
            $"{importedCount} móveis e objetos foram configurados automaticamente:\n" +
            "• Já posicionados nos lugares certos dentro da cozinha\n" +
            "• Cada um virou um objeto interativo separado (pegar, ver info, apagar)\n" +
            "• Todos foram cadastrados na aba FURNITURE do Catálogo VR!",
            "Show!"
        );
    }

    private static string FormatKitchenDisplayName(string rawName)
    {
        string result = rawName;
        string[] prefixes = { "Cozinha - moveis - ", "Cozinha - movel - ", "Cozinha - obj - ", "cozinha - moveis - ", "cozinha - movel - ", "cozinha - obj - " };
        foreach (string p in prefixes)
        {
            if (result.StartsWith(p, StringComparison.OrdinalIgnoreCase))
            {
                result = result.Substring(p.Length);
                break;
            }
        }
        result = result.Trim();
        if (result.Length > 0)
        {
            result = char.ToUpper(result[0]) + result.Substring(1);
        }
        return result;
    }

    private static Type FindType(string fullName)
    {
        foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
        {
            Type t = asm.GetType(fullName);
            if (t != null) return t;
        }
        return null;
    }
}
