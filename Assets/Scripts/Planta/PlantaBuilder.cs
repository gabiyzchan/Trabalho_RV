using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;

namespace Planta
{
    /// <summary>
    /// Componente principal. Lê o JSON de uma planta baixa (conforme a especificação)
    /// e gera a estrutura 3D na cena usando primitivas padrão da Unity.
    ///
    /// Uso:
    /// 1. Adicione este componente a um GameObject vazio na cena.
    /// 2. Preencha o campo "Json File" (TextAsset) OU "Json Path" (arquivo em disco),
    ///    ou chame BuildFromJson(string) por código.
    /// 3. Opcional: adicione um PlantaMaterialLibrary no mesmo objeto para mapear materiais.
    /// 4. Clique em "Gerar Planta" (botão do Inspector) ou chame Build() em Play.
    ///
    /// Requer o módulo com.unity.modules.jsonserialize (JsonUtility), já presente no projeto.
    /// Projeto em Built-in Render Pipeline: materiais gerados usam o shader "Standard".
    /// </summary>
    [RequireComponent(typeof(PlantaMaterialLibrary))]
    public class PlantaBuilder : MonoBehaviour
    {
        [Header("Fonte do JSON")]
        [Tooltip("Arraste um arquivo .json (TextAsset) do projeto. Tem prioridade sobre o caminho em disco.")]
        public TextAsset jsonFile;

        [Tooltip("Caminho absoluto ou relativo a Application.dataPath para um .json em disco (usado se jsonFile estiver vazio).")]
        public string jsonPath = "";

        [Header("Opções de geração")]
        [Tooltip("Nome do objeto raiz que conterá tudo que for gerado.")]
        public string generatedRootName = "PlantaGerada";

        [Tooltip("Se marcado, apaga a planta anterior antes de gerar uma nova.")]
        public bool clearBeforeBuild = true;

        [Tooltip("Se marcado, move/instancia o ponto de spawn do jogador conforme player_spawn do JSON.")]
        public bool applyPlayerSpawn = true;

        [Tooltip("Objeto do jogador/rig XR a ser reposicionado no spawn (opcional).")]
        public Transform playerRig;

        [Tooltip("Gerar automaticamente ao iniciar o Play.")]
        public bool buildOnStart = false;

        [Tooltip("Configura o CharacterController para colidir com paredes e subir rampas/escadas geradas.")]
        public bool configurePlayerCollision = true;
        public float playerSlopeLimit = 50f;
        public float playerStepOffset = 0.45f;

        private PlantaMaterialLibrary _materials;
        private Transform _root;
        private PlantaEditableDocument _document;

        public Transform GeneratedRoot => _root;
        public PlantaEditableDocument EditableDocument => _document;

        public void ClearGenerated()
        {
            ClearPrevious();
            _root = null;
            _document = null;
        }

        private void Awake()
        {
            _materials = GetComponent<PlantaMaterialLibrary>();
        }

        private void Start()
        {
            if (buildOnStart) Build();
        }

        /// <summary>
        /// Lê a fonte configurada (TextAsset ou arquivo em disco) e gera a planta.
        /// </summary>
        public void Build()
        {
            string json = LoadJsonText();
            if (string.IsNullOrEmpty(json))
            {
                Debug.LogError("[PlantaBuilder] Nenhum JSON encontrado. Defina 'jsonFile' ou 'jsonPath'.");
                return;
            }
            BuildFromJson(json);
        }

        /// <summary>
        /// Gera a planta a partir de uma string JSON.
        /// </summary>
        public void BuildFromJson(string json)
        {
            if (_materials == null) _materials = GetComponent<PlantaMaterialLibrary>();

            PlantaRoot data;
            try
            {
                string prepared = PreprocessPolygons(json);
                data = JsonUtility.FromJson<PlantaRoot>(prepared);
            }
            catch (System.Exception e)
            {
                Debug.LogError("[PlantaBuilder] Falha ao interpretar o JSON: " + e.Message);
                return;
            }

            if (data == null)
            {
                Debug.LogError("[PlantaBuilder] JSON inválido ou vazio.");
                return;
            }

            if (clearBeforeBuild) ClearPrevious();
            CreateRoot(data);

            int walls = BuildWalls(data.walls);
            int floors = BuildFloors(data.floors);
            int stairs = BuildStairs(data.stairs);

            PlayerSpawn spawn = data.player_spawn != null
                ? data.player_spawn
                : data.project_info != null ? data.project_info.player_spawn : null;
            if (applyPlayerSpawn && spawn != null)
            {
                ApplySpawn(spawn);
            }

            ConfigureGeneratedColliders();
            EnsureCollisionBody();
            RefreshGeneratedPhysics();
            ConfigurePlayerCollision();

            _document = _root.GetComponent<PlantaEditableDocument>();
            if (_document == null) _document = _root.gameObject.AddComponent<PlantaEditableDocument>();
            _document.Initialize(data);

            Debug.Log($"[PlantaBuilder] Planta '{(data.project_info != null ? data.project_info.name : "?")}' gerada: " +
                      $"{walls} paredes, {floors} pisos/tetos, {stairs} escadas/rampas.");
        }

        // ------------------------------------------------------------------
        // Carregamento e pré-processamento do JSON
        // ------------------------------------------------------------------
        private string LoadJsonText()
        {
            if (jsonFile != null) return jsonFile.text;

            if (!string.IsNullOrEmpty(jsonPath))
            {
                string path = System.IO.Path.IsPathRooted(jsonPath)
                    ? jsonPath
                    : System.IO.Path.Combine(Application.dataPath, jsonPath);

                if (System.IO.File.Exists(path))
                {
                    return System.IO.File.ReadAllText(path);
                }
                Debug.LogError("[PlantaBuilder] Arquivo não encontrado: " + path);
            }
            return null;
        }

        /// <summary>
        /// JsonUtility não desserializa arrays de arrays ("polygon": [[x,z],...]).
        /// Este passo converte cada "polygon": [[a,b],[c,d]] em
        /// "polygon_flat": [a,b,c,d], que o schema consegue ler.
        /// </summary>
        public static string PreprocessPolygons(string json)
        {
            // Captura: "polygon": [ [x,z], [x,z], ... ]
            // O corpo aceita colchetes internos de um nível (os pares [x,z]); o colchete
            // final casado é o externo do array.
            var regex = new Regex("\"polygon\"\\s*:\\s*\\[(?<body>(?:[^\\[\\]]|\\[[^\\]]*\\])*)\\]",
                                  RegexOptions.Singleline);

            return regex.Replace(json, match =>
            {
                string body = match.Groups["body"].Value;
                // Remove todos os colchetes internos, deixando apenas a lista plana de números.
                string flat = body.Replace("[", "").Replace("]", "");
                // Normaliza espaços
                flat = Regex.Replace(flat, "\\s+", "");
                return "\"polygon_flat\":[" + flat + "]";
            });
        }

        // ------------------------------------------------------------------
        // Hierarquia
        // ------------------------------------------------------------------
        private void CreateRoot(PlantaRoot data)
        {
            var go = new GameObject(generatedRootName);
            go.transform.SetParent(transform, false);
            go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            _root = go.transform;

            CreateChildGroup("Walls");
            CreateChildGroup("Floors");
            CreateChildGroup("Stairs");
        }

        private Transform CreateChildGroup(string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_root, false);
            return go.transform;
        }

        private Transform Group(string name)
        {
            Transform t = _root.Find(name);
            return t != null ? t : CreateChildGroup(name);
        }

        private void ClearPrevious()
        {
            // Não use um while com Transform.Find após Destroy em Play Mode:
            // o objeto destruído pode continuar visível na hierarquia até o fim do frame.
            // Uma passagem pelos filhos evita ciclos ao trocar de planta.
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                Transform child = transform.GetChild(i);
                if (child == null || child.name != generatedRootName) continue;

                if (Application.isPlaying) Destroy(child.gameObject);
                else DestroyImmediate(child.gameObject);
            }
        }

        // ------------------------------------------------------------------
        // Paredes
        // ------------------------------------------------------------------
        private int BuildWalls(WallData[] walls)
        {
            if (walls == null) return 0;
            Transform group = Group("Walls");
            int count = 0;

            foreach (var w in walls)
            {
                if (w == null) continue;
                switch (w.type)
                {
                    case "solid":
                        PlantaGeometry.CreateWallSegment(WallName(w), w.StartXZ(), w.EndXZ(), w.elevation, w.height, w.thickness,
                            _materials.Resolve(w.material), group, WallSurfaceFlags(w), true);
                        count++;
                        break;

                    case "half_wall":
                        PlantaGeometry.CreateWallSegment(WallName(w), w.StartXZ(), w.EndXZ(), w.elevation, w.height, w.thickness,
                            _materials.Resolve(w.material), group, WallSurfaceFlags(w), true);
                        count++;
                        break;

                    case "glass_wall":
                        PlantaGeometry.CreateWallSegment(WallName(w), w.StartXZ(), w.EndXZ(), w.elevation, w.height, w.thickness,
                            _materials.ResolveGlass(w.opacity), group, WallSurfaceFlags(w), false);
                        count++;
                        break;

                    case "door":
                        // Abertura começa no chão (bottom = 0).
                        PlantaGeometry.CreateWallWithOpening(WallName(w), w.StartXZ(), w.EndXZ(), w.elevation, w.height, w.thickness,
                            w.offset, w.opening_width, 0f, w.opening_height,
                            _materials.Resolve(w.material), group, WallSurfaceFlags(w), true);
                        count++;
                        break;

                    case "window":
                        // Abertura elevada: base no sill_height.
                        PlantaGeometry.CreateWallWithOpening(WallName(w), w.StartXZ(), w.EndXZ(), w.elevation, w.height, w.thickness,
                            w.offset, w.opening_width, w.sill_height, w.opening_height,
                            _materials.Resolve(w.material), group, WallSurfaceFlags(w), true);
                        count++;
                        break;

                    case "column":
                        Vector2 p = w.PositionXZ();
                        Vector3 center = new Vector3(p.x, w.elevation + w.height * 0.5f, p.y);
                        PlantaGeometry.CreateBox(WallName(w), center, new Vector3(w.width, w.height, w.depth),
                            _materials.Resolve(w.material), group, WallSurfaceFlags(w), true);
                        count++;
                        break;

                    default:
                        Debug.LogWarning($"[PlantaBuilder] Tipo de parede desconhecido: '{w.type}' (id {w.id}). Ignorado.");
                        break;
                }
            }
            return count;
        }

        // ------------------------------------------------------------------
        // Pisos, tetos e vãos (void)
        // ------------------------------------------------------------------
        private int BuildFloors(FloorData[] floors)
        {
            if (floors == null) return 0;
            Transform group = Group("Floors");

            // Coleta os vãos (void) para subtração aproximada de pisos/tetos retangulares.
            var voids = new List<FloorData>();
            foreach (var f in floors)
            {
                if (f != null && f.type == "void") voids.Add(f);
            }

            int count = 0;
            foreach (var f in floors)
            {
                if (f == null) continue;
                Vector2[] poly = f.PolygonPoints();

                switch (f.type)
                {
                    case "floor":
                        if (BuildSurfaceWithVoids(FloorName(f), poly, f.elevation + f.thickness, f.thickness,
                                _materials.Resolve(f.material), group, voids, f.elevation, true))
                            count++;
                        break;

                    case "ceiling":
                        // O teto tem seu topo na elevação informada (fecha o ambiente por cima).
                        if (BuildSurfaceWithVoids(FloorName(f), poly, f.elevation, f.thickness,
                                _materials.Resolve(f.material), group, voids, f.elevation, false))
                            count++;
                        break;

                    case "void":
                        // Tratado como recorte dos pisos/tetos; não gera geometria própria.
                        break;

                    default:
                        Debug.LogWarning($"[PlantaBuilder] Tipo de piso desconhecido: '{f.type}' (id {f.id}). Ignorado.");
                        break;
                }
            }
            return count;
        }

        /// <summary>
        /// Gera a superfície. Se existir um 'void' retangular totalmente contido numa
        /// superfície retangular, a superfície é recortada em até 4 faixas ao redor do furo.
        /// Caso contrário gera a laje inteira (e avisa sobre void não aplicável).
        /// </summary>
        private bool BuildSurfaceWithVoids(string name, Vector2[] poly, float topY, float thickness, Material mat, Transform group, List<FloorData> voids, float surfaceElevation, bool placementSurface)
        {
            if (poly == null || poly.Length < 3) return false;

            // Procura um void na mesma elevação e contido no retângulo da superfície.
            Rect surfRect = BoundingRect(poly, out bool surfIsRect);

            foreach (var v in voids)
            {
                if (v == null || Mathf.Abs(v.elevation - surfaceElevation) > 0.01f) continue;
                Vector2[] vp = v.PolygonPoints();
                if (vp.Length < 3) continue;
                Rect voidRect = BoundingRect(vp, out bool voidIsRect);

                const float containmentTolerance = 0.001f;
                bool contained =
                    voidRect.xMin >= surfRect.xMin - containmentTolerance &&
                    voidRect.yMin >= surfRect.yMin - containmentTolerance &&
                    voidRect.xMax <= surfRect.xMax + containmentTolerance &&
                    voidRect.yMax <= surfRect.yMax + containmentTolerance;

                if (surfIsRect && voidIsRect && contained)
                {
                    BuildRectWithRectHole(name, surfRect, voidRect, topY, thickness, mat, group, placementSurface);
                    return true;
                }
            }

            PlantaGeometry.CreateSlab(name, poly, topY, thickness, mat, group, true, placementSurface);
            return true;
        }

        /// <summary>
        /// Recorta um furo retangular de uma superfície retangular gerando 4 faixas.
        /// </summary>
        private void BuildRectWithRectHole(string name, Rect outer, Rect hole, float topY, float thickness, Material mat, Transform group, bool placementSurface)
        {
            // Faixa inferior (zMin..hole.yMin)
            if (hole.yMin > outer.yMin + 0.001f)
                PlantaGeometry.CreateSlab(name + "_s", RectToPoly(outer.xMin, outer.yMin, outer.xMax, hole.yMin), topY, thickness, mat, group, true, placementSurface);
            // Faixa superior (hole.yMax..zMax)
            if (hole.yMax < outer.yMax - 0.001f)
                PlantaGeometry.CreateSlab(name + "_n", RectToPoly(outer.xMin, hole.yMax, outer.xMax, outer.yMax), topY, thickness, mat, group, true, placementSurface);
            // Faixa esquerda (xMin..hole.xMin) na altura do furo
            if (hole.xMin > outer.xMin + 0.001f)
                PlantaGeometry.CreateSlab(name + "_w", RectToPoly(outer.xMin, hole.yMin, hole.xMin, hole.yMax), topY, thickness, mat, group, true, placementSurface);
            // Faixa direita (hole.xMax..xMax) na altura do furo
            if (hole.xMax < outer.xMax - 0.001f)
                PlantaGeometry.CreateSlab(name + "_e", RectToPoly(hole.xMax, hole.yMin, outer.xMax, hole.yMax), topY, thickness, mat, group, true, placementSurface);
        }

        private static Vector2[] RectToPoly(float xMin, float zMin, float xMax, float zMax)
        {
            return new[]
            {
                new Vector2(xMin, zMin),
                new Vector2(xMax, zMin),
                new Vector2(xMax, zMax),
                new Vector2(xMin, zMax),
            };
        }

        private static Rect BoundingRect(Vector2[] poly, out bool isAxisRect)
        {
            float minX = float.MaxValue, minZ = float.MaxValue, maxX = float.MinValue, maxZ = float.MinValue;
            foreach (var p in poly)
            {
                minX = Mathf.Min(minX, p.x); maxX = Mathf.Max(maxX, p.x);
                minZ = Mathf.Min(minZ, p.y); maxZ = Mathf.Max(maxZ, p.y);
            }
            var rect = Rect.MinMaxRect(minX, minZ, maxX, maxZ);

            // Considera retângulo alinhado aos eixos se tem 4 pontos nos cantos do bounding box.
            isAxisRect = poly.Length == 4;
            if (isAxisRect)
            {
                foreach (var p in poly)
                {
                    bool onCorner =
                        (Mathf.Approximately(p.x, minX) || Mathf.Approximately(p.x, maxX)) &&
                        (Mathf.Approximately(p.y, minZ) || Mathf.Approximately(p.y, maxZ));
                    if (!onCorner) { isAxisRect = false; break; }
                }
            }
            return rect;
        }

        // ------------------------------------------------------------------
        // Escadas e rampas
        // ------------------------------------------------------------------
        private int BuildStairs(StairData[] stairs)
        {
            if (stairs == null) return 0;
            Transform group = Group("Stairs");
            int count = 0;

            foreach (var s in stairs)
            {
                if (s == null) continue;
                switch (s.type)
                {
                    case "straight":
                        PlantaGeometry.CreateStraightStair(StairName(s), s.StartXZ(), s.EndXZ(), s.width,
                            s.start_elevation, s.end_elevation, s.steps, _materials.Resolve(s.material), group);
                        count++;
                        break;

                    case "ramp":
                        PlantaGeometry.CreateRamp(StairName(s), s.StartXZ(), s.EndXZ(), s.width,
                            s.start_elevation, s.end_elevation, _materials.Resolve(s.material), group);
                        count++;
                        break;

                    case "landing":
                        PlantaGeometry.CreateSlab(StairName(s), s.PolygonPoints(), s.elevation, s.thickness,
                            _materials.Resolve(s.material), group, true, true, true);
                        count++;
                        break;

                    default:
                        Debug.LogWarning($"[PlantaBuilder] Tipo de escada desconhecido: '{s.type}' (id {s.id}). Ignorado.");
                        break;
                }
            }
            return count;
        }

        // ------------------------------------------------------------------
        // Spawn do jogador
        // ------------------------------------------------------------------
        private void ApplySpawn(PlayerSpawn spawn)
        {
            Vector3 pos = spawn.PositionVector();
            Quaternion rot = Quaternion.Euler(0f, spawn.rotation_y, 0f);

            if (playerRig != null)
            {
                playerRig.SetPositionAndRotation(pos, rot);
            }
            else
            {
                // Marcador visual para posicionar o rig XR manualmente.
                var marker = new GameObject("PlayerSpawn");
                marker.transform.SetParent(_root, false);
                marker.transform.SetPositionAndRotation(pos, rot);
            }
        }

        private void ConfigureGeneratedColliders()
        {
            if (_root == null) return;

            foreach (var collider in _root.GetComponentsInChildren<Collider>(true))
            {
                if (collider == null) continue;
                if (collider.GetComponent<PlantaVisualOnly>() != null)
                {
                    collider.enabled = false;
                    continue;
                }
                collider.enabled = true;
                collider.isTrigger = false;
            }

            Physics.SyncTransforms();
        }

        public void RefreshGeneratedPhysics()
        {
            if (_root == null) return;

            foreach (var collider in _root.GetComponentsInChildren<Collider>(true))
            {
                if (collider == null) continue;
                if (collider.GetComponent<PlantaVisualOnly>() != null)
                {
                    collider.enabled = false;
                    continue;
                }
                collider.enabled = false;
                collider.enabled = true;
            }

            foreach (var body in _root.GetComponentsInChildren<Rigidbody>(true))
            {
                if (body == null) continue;
                body.detectCollisions = false;
                body.detectCollisions = true;
            }

            Physics.SyncTransforms();
            Debug.Log("[PlantaBuilder] Física atualizada: " +
                      _root.GetComponentsInChildren<Collider>(true).Length + " colliders, " +
                      _root.GetComponentsInChildren<Rigidbody>(true).Length + " rigidbodies.");
        }

        private void EnsureCollisionBody()
        {
            if (_root == null) return;

            // Cria corpos cinemáticos nos blocos verticais/inclinados. O XR Origin
            // detecta esses colliders como obstáculos físicos independentes.
            foreach (var collider in _root.GetComponentsInChildren<Collider>(true))
            {
                if (collider == null || !collider.enabled || !(collider is BoxCollider) ||
                    collider.GetComponent<PlantaVisualOnly>() != null) continue;
                if (collider.attachedRigidbody != null) continue;

                Rigidbody body = collider.gameObject.AddComponent<Rigidbody>();
                body.isKinematic = true;
                body.useGravity = false;
                body.detectCollisions = true;
                body.collisionDetectionMode = CollisionDetectionMode.Discrete;
            }
        }

        private void ConfigurePlayerCollision()
        {
            if (!configurePlayerCollision) return;

            CharacterController controller = FindFirstObjectByType<CharacterController>();
            if (controller == null)
            {
                Debug.LogWarning("[PlantaBuilder] Nenhum CharacterController encontrado no XR Origin.");
                return;
            }

            controller.enabled = true;
            controller.detectCollisions = true;
            controller.slopeLimit = Mathf.Max(controller.slopeLimit, playerSlopeLimit);
            controller.stepOffset = Mathf.Max(controller.stepOffset, playerStepOffset);

            int playerLayer = controller.gameObject.layer;
            foreach (var collider in _root.GetComponentsInChildren<Collider>(true))
            {
                if (collider == null || !collider.enabled) continue;
                Physics.IgnoreLayerCollision(playerLayer, collider.gameObject.layer, false);
            }

            Physics.SyncTransforms();
            Debug.Log("[PlantaBuilder] CharacterController ativo. Layer do jogador: " + playerLayer +
                      ", detectCollisions: " + controller.detectCollisions);
        }

        private static PlacementOrientationFlags WallSurfaceFlags(WallData wall)
        {
            PlacementOrientationFlags fallback;
            switch (wall.type)
            {
                case "solid":
                case "door":
                case "window":
                    fallback = PlacementOrientationFlags.Vertical;
                    break;
                case "glass_wall":
                    fallback = PlacementOrientationFlags.None;
                    break;
                case "half_wall":
                case "column":
                    fallback = PlacementOrientationFlags.Both;
                    break;
                default:
                    fallback = PlacementOrientationFlags.None;
                    break;
            }

            return PlantaElementTypeUtility.ParseSurface(wall.placement_surface, fallback);
        }

        // ------------------------------------------------------------------
        private static string WallName(WallData w) => $"Wall_{w.type}_{(string.IsNullOrEmpty(w.id) ? "x" : w.id)}";
        private static string FloorName(FloorData f) => $"Floor_{f.type}_{(string.IsNullOrEmpty(f.id) ? "x" : f.id)}";
        private static string StairName(StairData s) => $"Stair_{s.type}_{(string.IsNullOrEmpty(s.id) ? "x" : s.id)}";
    }
}
