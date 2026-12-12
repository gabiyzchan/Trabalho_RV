using System.Collections.Generic;
using UnityEngine;

namespace Planta
{
    /// <summary>
    /// Funções utilitárias que constroem as primitivas geométricas da planta
    /// usando os assets/primitivas padrão da Unity (Cube) e malhas geradas.
    ///
    /// Convenção de coordenadas: a planta trabalha no plano XZ (X = largura,
    /// Z = profundidade) e Y = altura, igual ao mundo da Unity.
    /// </summary>
    public static class PlantaGeometry
    {
        /// <summary>
        /// Cria um bloco (cubo) entre dois pontos no plano XZ, com espessura e altura.
        /// O bloco vai de baseY até baseY + height. Útil para paredes sólidas e segmentos.
        /// </summary>
        public static GameObject CreateWallSegment(string name, Vector2 a, Vector2 b, float baseY, float height, float thickness, Material mat, Transform parent, PlacementOrientationFlags surfaceOrientations = PlacementOrientationFlags.None, bool acceptsFurniture = true)
        {
            if (height <= 0f) return null;

            Vector3 pa = new Vector3(a.x, 0f, a.y);
            Vector3 pb = new Vector3(b.x, 0f, b.y);
            Vector3 dir = pb - pa;
            float length = dir.magnitude;
            if (length < 0.0001f) return null;

            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);

            Vector3 center = (pa + pb) * 0.5f;
            center.y = baseY + height * 0.5f;
            go.transform.position = center;
            go.transform.rotation = Quaternion.LookRotation(new Vector3(dir.x, 0f, dir.z).normalized, Vector3.up);
            // Com LookRotation apontando +Z ao longo do comprimento: escala Z = comprimento, X = espessura.
            go.transform.localScale = new Vector3(thickness, height, length);
            ApplyMaterial(go, mat);
            if (surfaceOrientations != PlacementOrientationFlags.None)
            {
                var surface = go.AddComponent<PlantaPlacementSurface>();
                surface.supportedOrientations = surfaceOrientations;
                surface.acceptsFurniture = acceptsFurniture;
                surface.acceptsBlueprints = false;
            }
            return go;
        }

        /// <summary>
        /// Cria uma caixa (cubo) genérica centrada em 'center' com dimensões 'size'.
        /// Usado para colunas/pilares.
        /// </summary>
        public static GameObject CreateBox(string name, Vector3 center, Vector3 size, Material mat, Transform parent, PlacementOrientationFlags surfaceOrientations = PlacementOrientationFlags.None, bool acceptsFurniture = true)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = center;
            go.transform.localScale = size;
            ApplyMaterial(go, mat);
            if (surfaceOrientations != PlacementOrientationFlags.None)
            {
                var surface = go.AddComponent<PlantaPlacementSurface>();
                surface.supportedOrientations = surfaceOrientations;
                surface.acceptsFurniture = acceptsFurniture;
                surface.acceptsBlueprints = false;
            }
            return go;
        }

        /// <summary>
        /// Constrói uma parede com uma abertura (porta ou janela) ao longo do comprimento.
        /// A abertura começa em 'openingStart' (metros a partir do ponto 'a') e tem
        /// largura 'openingWidth'. A base da abertura fica em 'openingBottom' (0 = chão)
        /// e topo em 'openingBottom + openingHeight'.
        /// Gera: painel esquerdo, painel direito, verga (acima) e peitoril (abaixo, se houver).
        /// Todos filhos de 'parent'.
        /// </summary>
        public static void CreateWallWithOpening(
            string baseName, Vector2 a, Vector2 b, float baseY, float wallHeight, float thickness,
            float openingStart, float openingWidth, float openingBottom, float openingHeight,
            Material mat, Transform parent, PlacementOrientationFlags surfaceOrientations = PlacementOrientationFlags.None, bool acceptsFurniture = true)
        {
            Vector3 pa = new Vector3(a.x, 0f, a.y);
            Vector3 pb = new Vector3(b.x, 0f, b.y);
            Vector3 dir3 = pb - pa;
            float length = dir3.magnitude;
            if (length < 0.0001f) return;

            Vector2 dir = (b - a).normalized;

            float openingEnd = openingStart + openingWidth;
            openingStart = Mathf.Clamp(openingStart, 0f, length);
            openingEnd = Mathf.Clamp(openingEnd, 0f, length);

            float openingTop = openingBottom + openingHeight;
            openingTop = Mathf.Min(openingTop, wallHeight);

            // Painel esquerdo (do início da parede até o início da abertura)
            if (openingStart > 0.001f)
            {
                Vector2 segA = a;
                Vector2 segB = a + dir * openingStart;
                CreateWallSegment(baseName + "_left", segA, segB, baseY, wallHeight, thickness, mat, parent, surfaceOrientations, acceptsFurniture);
            }

            // Painel direito (do fim da abertura até o fim da parede)
            if (openingEnd < length - 0.001f)
            {
                Vector2 segA = a + dir * openingEnd;
                Vector2 segB = b;
                CreateWallSegment(baseName + "_right", segA, segB, baseY, wallHeight, thickness, mat, parent, surfaceOrientations, acceptsFurniture);
            }

            Vector2 openA = a + dir * openingStart;
            Vector2 openB = a + dir * openingEnd;

            // Peitoril (abaixo da abertura) — ex.: parte baixa de uma janela
            if (openingBottom > 0.001f)
            {
                CreateWallSegment(baseName + "_sill", openA, openB, baseY, openingBottom, thickness, mat, parent, surfaceOrientations, acceptsFurniture);
            }

            // Verga (acima da abertura) — fecha o trecho entre o topo da abertura e o teto
            if (openingTop < wallHeight - 0.001f)
            {
                float lintelHeight = wallHeight - openingTop;
                CreateWallSegment(baseName + "_lintel", openA, openB, baseY + openingTop, lintelHeight, thickness, mat, parent, surfaceOrientations, acceptsFurniture);
            }
        }

        /// <summary>
        /// Gera uma laje (piso ou teto) a partir de um polígono no plano XZ.
        /// Cria uma malha triangulada (fan simples, adequada a polígonos convexos/simples)
        /// com espessura dada por 'thickness', cujo topo fica em 'topY'.
        /// Adiciona MeshCollider para navegação/colisão.
        /// </summary>
        public static GameObject CreateSlab(string name, Vector2[] polygon, float topY, float thickness, Material mat, Transform parent, bool faceUp, bool placementSurface = false, bool topOnlyCollision = false)
        {
            if (polygon == null || polygon.Length < 3) return null;

            var go = new GameObject(name);
            if (placementSurface)
            {
                go.AddComponent<PlantaPlacementSurface>();
            }
            go.transform.SetParent(parent, false);

            var mf = go.AddComponent<MeshFilter>();
            var mr = go.AddComponent<MeshRenderer>();

            Mesh mesh = BuildPrismMesh(polygon, topY, thickness);
            mf.sharedMesh = mesh;

            var mc = go.AddComponent<MeshCollider>();
            mc.sharedMesh = topOnlyCollision ? BuildSurfaceMesh(polygon, topY) : mesh;

            ApplyMaterial(mr, mat);
            return go;
        }

        private static Mesh BuildSurfaceMesh(Vector2[] poly, float y)
        {
            int n = poly.Length;
            var vertices = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                vertices[i] = new Vector3(poly[i].x, y, poly[i].y);
            }

            var triangles = new List<int>((n - 2) * 3);
            bool ccw = SignedArea(poly) > 0f;
            for (int i = 1; i < n - 1; i++)
            {
                if (ccw)
                {
                    // Coordenadas da planta usam X/Z; esta ordem aponta a normal para +Y.
                    triangles.Add(0); triangles.Add(i + 1); triangles.Add(i);
                }
                else
                {
                    triangles.Add(0); triangles.Add(i); triangles.Add(i + 1);
                }
            }

            var mesh = new Mesh { name = "PlantaTopSurfaceMesh" };
            mesh.vertices = vertices;
            mesh.triangles = triangles.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>
        /// Constrói uma malha de prisma: a tampa (polígono) em topY e a base em topY - thickness,
        /// com as paredes laterais fechando o volume. Triangulação em leque (fan).
        /// </summary>
        private static Mesh BuildPrismMesh(Vector2[] poly, float topY, float thickness)
        {
            int n = poly.Length;
            float bottomY = topY - Mathf.Max(0.001f, thickness);

            var verts = new List<Vector3>();
            var tris = new List<int>();

            // Tampa superior
            int topStart = verts.Count;
            for (int i = 0; i < n; i++) verts.Add(new Vector3(poly[i].x, topY, poly[i].y));

            // Base inferior
            int botStart = verts.Count;
            for (int i = 0; i < n; i++) verts.Add(new Vector3(poly[i].x, bottomY, poly[i].y));

            bool ccw = SignedArea(poly) > 0f;

            // Triângulos da tampa (voltados para cima)
            for (int i = 1; i < n - 1; i++)
            {
                if (ccw)
                {
                    tris.Add(topStart); tris.Add(topStart + i); tris.Add(topStart + i + 1);
                }
                else
                {
                    tris.Add(topStart); tris.Add(topStart + i + 1); tris.Add(topStart + i);
                }
            }

            // Triângulos da base (voltados para baixo, ordem invertida)
            for (int i = 1; i < n - 1; i++)
            {
                if (ccw)
                {
                    tris.Add(botStart); tris.Add(botStart + i + 1); tris.Add(botStart + i);
                }
                else
                {
                    tris.Add(botStart); tris.Add(botStart + i); tris.Add(botStart + i + 1);
                }
            }

            // Paredes laterais
            for (int i = 0; i < n; i++)
            {
                int next = (i + 1) % n;
                int t0 = topStart + i;
                int t1 = topStart + next;
                int b0 = botStart + i;
                int b1 = botStart + next;

                if (ccw)
                {
                    tris.Add(t0); tris.Add(b0); tris.Add(t1);
                    tris.Add(t1); tris.Add(b0); tris.Add(b1);
                }
                else
                {
                    tris.Add(t0); tris.Add(t1); tris.Add(b0);
                    tris.Add(t1); tris.Add(b1); tris.Add(b0);
                }
            }

            var mesh = new Mesh { name = "PlantaSlabMesh" };
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static float SignedArea(Vector2[] poly)
        {
            float area = 0f;
            int n = poly.Length;
            for (int i = 0; i < n; i++)
            {
                Vector2 p = poly[i];
                Vector2 q = poly[(i + 1) % n];
                area += (p.x * q.y - q.x * p.y);
            }
            return area * 0.5f;
        }

        /// <summary>
        /// Cria uma escada reta com degraus (cubos) do ponto 'a' ao ponto 'b',
        /// subindo de startY até endY, dividida em 'steps' degraus.
        /// Adiciona também uma rampa de colisão invisível para caminhada suave em VR.
        /// </summary>
        public static GameObject CreateStraightStair(string name, Vector2 a, Vector2 b, float width, float startY, float endY, int steps, Material mat, Transform parent)
        {
            steps = Mathf.Max(1, steps);
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);

            Vector3 pa = new Vector3(a.x, 0f, a.y);
            Vector3 pb = new Vector3(b.x, 0f, b.y);
            Vector3 run = pb - pa;
            float runLength = run.magnitude;
            if (runLength < 0.0001f) return root;

            Vector3 runDir = run.normalized;
            float totalRise = endY - startY;
            float stepRun = runLength / steps;
            float stepRise = totalRise / steps;

            for (int i = 0; i < steps; i++)
            {
                // Cada degrau é um bloco maciço do chão (startY) até o topo daquele degrau.
                float stepTopY = startY + stepRise * (i + 1);
                float stepHeight = stepTopY - startY;
                Vector3 stepCenterFlat = pa + runDir * (stepRun * (i + 0.5f));

                var step = GameObject.CreatePrimitive(PrimitiveType.Cube);
                step.name = name + "_step_" + i;
                step.transform.SetParent(root.transform, false);
                step.transform.rotation = Quaternion.LookRotation(runDir, Vector3.up);
                step.transform.position = new Vector3(stepCenterFlat.x, startY + stepHeight * 0.5f, stepCenterFlat.z);
                step.transform.localScale = new Vector3(width, stepHeight, stepRun);
                // Os degraus permanecem visíveis, mas a colisão do lance fica somente
                // na rampa contínua para evitar que o CharacterController enrosque.
                step.AddComponent<PlantaVisualOnly>();
                Collider stepCollider = step.GetComponent<Collider>();
                if (stepCollider != null) stepCollider.enabled = false;
                ApplyMaterial(step, mat);
            }

            // Rampa de colisão invisível sobre os degraus (locomoção suave em VR)
            CreateRampCollider(name + "_collisionRamp", a, b, width, startY, endY, root.transform);

            return root;
        }

        /// <summary>
        /// Cria uma rampa sólida inclinada (sem degraus) de 'a'/startY até 'b'/endY.
        /// </summary>
        public static GameObject CreateRamp(string name, Vector2 a, Vector2 b, float width, float startY, float endY, Material mat, Transform parent)
        {
            Vector3 pa = new Vector3(a.x, startY, a.y);
            Vector3 pb = new Vector3(b.x, endY, b.y);
            Vector3 delta = pb - pa;
            float slopeLength = delta.magnitude;
            if (slopeLength < 0.0001f) return null;

            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);

            Vector3 center = (pa + pb) * 0.5f;
            float thickness = 0.1f;
            go.transform.rotation = Quaternion.LookRotation(delta.normalized, Vector3.up);
            center -= go.transform.up * (thickness * 0.5f);
            go.transform.position = center;
            go.transform.localScale = new Vector3(width, thickness, slopeLength);

            var visualCollider = go.GetComponent<Collider>();
            if (visualCollider != null)
            {
                if (Application.isPlaying) Object.Destroy(visualCollider);
                else Object.DestroyImmediate(visualCollider);
            }

            ApplyMaterial(go, mat);
            CreateRampCollider(name + "_collisionSurface", a, b, width, startY, endY, parent);
            return go;
        }

        /// <summary>
        /// Cria somente a superfície inclinada da rampa. Ao contrário de um BoxCollider,
        /// não possui tampas verticais nas extremidades que possam prender o CharacterController.
        /// </summary>
        private static void CreateRampCollider(string name, Vector2 a, Vector2 b, float width, float startY, float endY, Transform parent)
        {
            Vector3 pa = new Vector3(a.x, startY, a.y);
            Vector3 pb = new Vector3(b.x, endY, b.y);
            Vector3 delta = pb - pa;
            if (delta.sqrMagnitude < 0.000001f) return;

            Vector3 direction = delta.normalized;
            Vector3 right = Vector3.Cross(Vector3.up, direction).normalized;
            Vector3 halfWidth = right * (width * 0.5f);

            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;

            var mesh = new Mesh { name = name + "Mesh" };
            mesh.vertices = new[]
            {
                pa - halfWidth,
                pa + halfWidth,
                pb + halfWidth,
                pb - halfWidth
            };
            mesh.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            var collider = go.AddComponent<MeshCollider>();
            collider.sharedMesh = mesh;
        }

        // ------------------------------------------------------------------
        private static void ApplyMaterial(GameObject go, Material mat)
        {
            var mr = go.GetComponent<MeshRenderer>();
            ApplyMaterial(mr, mat);
        }

        private static void ApplyMaterial(MeshRenderer mr, Material mat)
        {
            if (mr != null && mat != null) mr.sharedMaterial = mat;
        }
    }
}
