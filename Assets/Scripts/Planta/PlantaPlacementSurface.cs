using UnityEngine;

namespace Planta
{
    /// <summary>
    /// Marca uma superfície da planta como válida para colocação de móveis
    /// e/ou novas plantas.
    /// </summary>
    public class PlantaPlacementSurface : MonoBehaviour
    {
        public bool acceptsFurniture = true;
        public bool acceptsBlueprints = true;
        public PlacementOrientationFlags supportedOrientations = PlacementOrientationFlags.Horizontal;
        public PlantaElementHandle elementHandle;

        public PlacementOrientationFlags ResolveHitOrientation(Vector3 hitNormal)
        {
            if (Vector3.Dot(hitNormal.normalized, Vector3.up) > 0.85f)
                return PlacementOrientationFlags.Horizontal;

            if (Mathf.Abs(hitNormal.y) < 0.25f)
                return PlacementOrientationFlags.Vertical;

            return PlacementOrientationFlags.None;
        }

        public bool AcceptsFurniture(PlacementOrientationFlags allowed, Vector3 hitNormal, out PlacementOrientationFlags face)
        {
            face = ResolveHitOrientation(hitNormal);
            return acceptsFurniture && face != PlacementOrientationFlags.None &&
                   (supportedOrientations & face) != 0 && (allowed & face) != 0;
        }
    }
}
