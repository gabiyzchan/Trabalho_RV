using System.Collections.Generic;
using UnityEngine;

namespace Planta
{
    /// <summary>
    /// Documento vivo da planta durante o runtime. Mantém os dados desserializados
    /// e fornece identidade lógica para os elementos gerados.
    /// </summary>
    public class PlantaEditableDocument : MonoBehaviour
    {
        public ProjectInfo projectInfo;
        public readonly List<WallData> walls = new List<WallData>();
        public readonly List<FloorData> floors = new List<FloorData>();
        public readonly List<StairData> stairs = new List<StairData>();

        private readonly Dictionary<string, PlantaElementHandle> _handles = new Dictionary<string, PlantaElementHandle>();
        private bool _initialized;

        public IReadOnlyDictionary<string, PlantaElementHandle> Handles => _handles;
        public bool IsInitialized => _initialized;

        public void Initialize(PlantaRoot data)
        {
            if (data == null) return;

            projectInfo = data.project_info;
            walls.Clear();
            floors.Clear();
            stairs.Clear();
            _handles.Clear();

            if (data.walls != null) walls.AddRange(data.walls);
            if (data.floors != null) floors.AddRange(data.floors);
            if (data.stairs != null) stairs.AddRange(data.stairs);

            CreateHandlesForData();
            _initialized = true;
        }

        public bool TryGetHandle(string elementId, out PlantaElementHandle handle)
        {
            return _handles.TryGetValue(elementId, out handle) && handle != null;
        }

        public PlantaElementHandle GetHandle(string elementId)
        {
            TryGetHandle(elementId, out PlantaElementHandle handle);
            return handle;
        }

        public PlantaElementHandle FindHandleForCollider(Collider collider)
        {
            if (collider == null) return null;
            foreach (var handle in _handles.Values)
            {
                if (handle == null) continue;
                foreach (var visual in handle.visualObjects)
                {
                    if (visual == null) continue;
                    if (collider.gameObject == visual || collider.transform.IsChildOf(visual.transform))
                        return handle;
                }
            }
            return null;
        }

        /// <summary>
        /// Remove um elemento e seus móveis vinculados. O histórico Undo/Redo será
        /// adicionado na fase de edição, mas a exclusão em cascata já fica centralizada aqui.
        /// </summary>
        public bool DeleteElement(string elementId)
        {
            if (!TryGetHandle(elementId, out PlantaElementHandle handle)) return false;

            foreach (var attachment in new List<SurfaceMountedAttachment>(handle.attachments))
            {
                if (attachment != null) Destroy(attachment.gameObject);
            }

            foreach (var visual in handle.visualObjects)
            {
                if (visual != null) Destroy(visual);
            }

            if (handle != null) Destroy(handle.gameObject);
            _handles.Remove(elementId);
            walls.RemoveAll(item => item != null && item.id == elementId);
            floors.RemoveAll(item => item != null && item.id == elementId);
            stairs.RemoveAll(item => item != null && item.id == elementId);
            Physics.SyncTransforms();
            return true;
        }

        private void CreateHandlesForData()
        {
            foreach (var wall in walls)
            {
                if (wall != null) CreateHandle(wall.id, wall.type, "Wall", WallOrientation(wall));
            }

            foreach (var floor in floors)
            {
                if (floor != null) CreateHandle(floor.id, floor.type, "Floor", FloorOrientation(floor));
            }

            foreach (var stair in stairs)
            {
                if (stair != null) CreateHandle(stair.id, stair.type, "Stair", StairOrientation(stair));
            }
        }

        private void CreateHandle(string id, string type, string category, PlacementOrientationFlags orientations)
        {
            if (string.IsNullOrEmpty(id) || _handles.ContainsKey(id)) return;

            var handleObject = new GameObject("ElementHandle_" + id);
            handleObject.transform.SetParent(transform, false);
            var handle = handleObject.AddComponent<PlantaElementHandle>();
            handle.Initialize(id, type, category, orientations);
            if (category == "Wall") handle.wallData = walls.Find(item => item != null && item.id == id);
            if (category == "Floor") handle.floorData = floors.Find(item => item != null && item.id == id);
            if (category == "Stair") handle.stairData = stairs.Find(item => item != null && item.id == id);

            string[] prefixes =
            {
                "Wall_" + type + "_" + id,
                "Floor_" + type + "_" + id,
                "Stair_" + type + "_" + id
            };

            foreach (var child in GetComponentsInChildren<Transform>(true))
            {
                if (child == transform || child == handleObject.transform) continue;
                foreach (string prefix in prefixes)
                {
                    if (child.name == prefix || child.name.StartsWith(prefix + "_"))
                    {
                        handle.RegisterVisual(child.gameObject);
                        var surface = child.GetComponent<PlantaPlacementSurface>();
                        if (surface != null) surface.elementHandle = handle;
                        break;
                    }
                }
            }

            foreach (var visual in handle.visualObjects)
            {
                if (visual != null)
                {
                    visual.transform.SetParent(handle.transform, true);
                }
            }

            _handles.Add(id, handle);
        }

        private static PlacementOrientationFlags WallOrientation(WallData wall)
        {
            PlacementOrientationFlags fallback = PlantaElementTypeUtility.DefaultPlacementSurface(ToElementType(wall.type));
            return PlantaElementTypeUtility.ParseSurface(wall.placement_surface, fallback);
        }

        private static PlacementOrientationFlags FloorOrientation(FloorData floor)
        {
            PlacementOrientationFlags fallback = PlantaElementTypeUtility.DefaultPlacementSurface(ToElementType(floor.type));
            return PlantaElementTypeUtility.ParseSurface(floor.placement_surface, fallback);
        }

        private static PlacementOrientationFlags StairOrientation(StairData stair)
        {
            PlacementOrientationFlags fallback = PlantaElementTypeUtility.DefaultPlacementSurface(ToElementType(stair.type));
            return PlantaElementTypeUtility.ParseSurface(stair.placement_surface, fallback);
        }

        private static PlantaElementType ToElementType(string type)
        {
            switch (type)
            {
                case "solid": return PlantaElementType.SolidWall;
                case "door": return PlantaElementType.DoorWall;
                case "window": return PlantaElementType.WindowWall;
                case "half_wall": return PlantaElementType.HalfWall;
                case "glass_wall": return PlantaElementType.GlassWall;
                case "column": return PlantaElementType.Column;
                case "floor": return PlantaElementType.Floor;
                case "ceiling": return PlantaElementType.Ceiling;
                case "void": return PlantaElementType.Void;
                case "straight": return PlantaElementType.StraightStair;
                case "ramp": return PlantaElementType.Ramp;
                case "landing": return PlantaElementType.Landing;
                default: return PlantaElementType.SolidWall;
            }
        }
    }
}
