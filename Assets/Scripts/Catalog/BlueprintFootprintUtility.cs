using UnityEngine;
using Planta;

namespace Catalog
{
    /// <summary>
    /// Le o JSON de uma planta sem gerar a geometria e extrai o polígono de piso
    /// usado pela prévia de posicionamento.
    /// </summary>
    public static class BlueprintFootprintUtility
    {
        public static bool TryGetMainFloor(TextAsset asset, out Vector2[] polygon, out float elevation)
        {
            return TryGetMainFloor(asset != null ? asset.text : null, out polygon, out elevation);
        }

        public static bool TryGetMainFloor(string json, out Vector2[] polygon, out float elevation)
        {
            polygon = null;
            elevation = 0f;

            if (string.IsNullOrWhiteSpace(json)) return false;

            try
            {
                string prepared = PlantaBuilder.PreprocessPolygons(json);
                PlantaRoot root = JsonUtility.FromJson<PlantaRoot>(prepared);
                if (root?.floors == null) return false;

                float largestArea = 0f;
                foreach (var floor in root.floors)
                {
                    if (floor == null || floor.type != "floor") continue;
                    Vector2[] candidate = floor.PolygonPoints();
                    float area = Mathf.Abs(SignedArea(candidate));
                    if (candidate.Length >= 3 && area > largestArea)
                    {
                        largestArea = area;
                        polygon = candidate;
                        elevation = floor.elevation + floor.thickness;
                    }
                }

                return polygon != null && polygon.Length >= 3;
            }
            catch (System.Exception exception)
            {
                Debug.LogError("[BlueprintFootprintUtility] Falha ao ler o JSON: " + exception.Message);
                return false;
            }
        }

        public static float SignedArea(Vector2[] polygon)
        {
            if (polygon == null || polygon.Length < 3) return 0f;

            float area = 0f;
            for (int i = 0; i < polygon.Length; i++)
            {
                Vector2 a = polygon[i];
                Vector2 b = polygon[(i + 1) % polygon.Length];
                area += a.x * b.y - b.x * a.y;
            }
            return area * 0.5f;
        }

        public static Bounds GetBounds(Vector2[] polygon)
        {
            if (polygon == null || polygon.Length == 0) return new Bounds();

            Vector3 first = new Vector3(polygon[0].x, 0f, polygon[0].y);
            Bounds bounds = new Bounds(first, Vector3.zero);
            for (int i = 1; i < polygon.Length; i++)
            {
                bounds.Encapsulate(new Vector3(polygon[i].x, 0f, polygon[i].y));
            }
            return bounds;
        }
    }
}
