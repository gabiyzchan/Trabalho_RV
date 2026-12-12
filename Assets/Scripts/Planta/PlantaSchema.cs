using System;
using UnityEngine;

/// <summary>
/// Classes de dados que espelham o JSON da planta baixa descrito na especificação.
/// Usadas por JsonUtility (nativo da Unity) para desserializar o arquivo.
///
/// Observação sobre coordenadas: a especificação usa pares [x, z] (plano horizontal).
/// JsonUtility não desserializa arrays de arrays ([[x,z],[x,z]]), então o polygon
/// é lido como uma lista plana de floats e convertido em pontos pelo PlantaBuilder.
/// Já os pares simples start/end/position são float[] de tamanho 2.
/// </summary>
namespace Planta
{
    [Serializable]
    public class PlantaRoot
    {
        public ProjectInfo project_info;
        public PlayerSpawn player_spawn;
        public WallData[] walls;
        public FloorData[] floors;
        public StairData[] stairs;
    }

    [Serializable]
    public class ProjectInfo
    {
        public string name = "Projeto_VR";
        public string unit = "meters";
        public float default_wall_height = 2.8f;
        public float default_wall_thickness = 0.15f;
        public PlayerSpawn player_spawn;
    }

    [Serializable]
    public class PlayerSpawn
    {
        public float[] position; // [x, y, z]
        public float x;
        public float y;
        public float z;
        public float rotation_y;

        public Vector3 PositionVector()
        {
            if (position != null && position.Length >= 3)
            {
                return new Vector3(position[0], position[1], position[2]);
            }
            return new Vector3(x, y, z);
        }
    }

    // ---------------------------------------------------------------------
    // Paredes e estrutura vertical
    // ---------------------------------------------------------------------
    [Serializable]
    public class WallData
    {
        public string id;
        public string type;      // solid | door | window | half_wall | glass_wall | column

        public float[] start;    // [x, z]
        public float[] end;      // [x, z]
        public float[] position; // [x, z] (apenas para column)

        public float elevation;
        public float height;
        public float thickness;
        public string material;
        public string placement_surface; // none | horizontal | vertical | both
        public float opening_width;
        public float opening_height;
        public float sill_height;  // somente window
        public float offset;       // deslocamento da abertura ao longo da parede

        // glass_wall
        public float opacity = 0.3f;

        // column
        public float width;
        public float depth;

        public Vector2 StartXZ() => ToXZ(start);
        public Vector2 EndXZ() => ToXZ(end);
        public Vector2 PositionXZ() => ToXZ(position);

        private static Vector2 ToXZ(float[] p)
        {
            if (p != null && p.Length >= 2) return new Vector2(p[0], p[1]);
            return Vector2.zero;
        }
    }

    // ---------------------------------------------------------------------
    // Pisos, tetos e vãos
    // ---------------------------------------------------------------------
    [Serializable]
    public class FloorData
    {
        public string id;
        public string type;   // floor | ceiling | void

        // JsonUtility não lê [[x,z],...]. O PlantaBuilder faz um pré-processamento
        // que achata o polygon original para "polygon_flat": [x0,z0,x1,z1,...].
        public float[] polygon_flat;

        public float elevation;
        public float thickness;
        public string material;
        public string placement_surface;

        public Vector2[] PolygonPoints()
        {
            if (polygon_flat == null || polygon_flat.Length < 6) return Array.Empty<Vector2>();
            int count = polygon_flat.Length / 2;
            var pts = new Vector2[count];
            for (int i = 0; i < count; i++)
            {
                pts[i] = new Vector2(polygon_flat[i * 2], polygon_flat[i * 2 + 1]);
            }
            return pts;
        }
    }

    // ---------------------------------------------------------------------
    // Escadas, patamares e rampas
    // ---------------------------------------------------------------------
    [Serializable]
    public class StairData
    {
        public string id;
        public string type;   // straight | landing | ramp

        public float[] start;  // [x, z]
        public float[] end;    // [x, z]
        public float width;
        public float start_elevation;
        public float end_elevation;
        public int steps;

        // landing
        public float[] polygon_flat;
        public float elevation;
        public float thickness;
        public string material;
        public string placement_surface;

        public Vector2 StartXZ() => (start != null && start.Length >= 2) ? new Vector2(start[0], start[1]) : Vector2.zero;
        public Vector2 EndXZ() => (end != null && end.Length >= 2) ? new Vector2(end[0], end[1]) : Vector2.zero;

        public Vector2[] PolygonPoints()
        {
            if (polygon_flat == null || polygon_flat.Length < 6) return Array.Empty<Vector2>();
            int count = polygon_flat.Length / 2;
            var pts = new Vector2[count];
            for (int i = 0; i < count; i++)
            {
                pts[i] = new Vector2(polygon_flat[i * 2], polygon_flat[i * 2 + 1]);
            }
            return pts;
        }
    }
}
