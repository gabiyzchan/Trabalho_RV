using UnityEngine;

namespace Catalog
{
    /// <summary>
    /// Raycast de mundo usado durante o arraste de móveis e a colocação de plantas.
    /// Atribua o Ray Origin do controller que opera o catálogo. Se ficar vazio,
    /// usa a câmera principal como fallback para testes rápidos.
    /// </summary>
    public class CatalogPlacementRay : MonoBehaviour
    {
        public Transform rayOrigin;
        public Camera fallbackCamera;
        public float maxDistance = 30f;
        public LayerMask raycastMask = ~0;

        public bool TryGetHit(out RaycastHit hit)
        {
            Transform origin = rayOrigin != null ? rayOrigin : GetFallbackCamera()?.transform;
            if (origin == null)
            {
                hit = default;
                return false;
            }

            Ray ray = new Ray(origin.position, origin.forward);
            return Physics.Raycast(ray, out hit, maxDistance, raycastMask, QueryTriggerInteraction.Ignore);
        }

        public Ray GetRay()
        {
            Transform origin = rayOrigin != null ? rayOrigin : GetFallbackCamera()?.transform;
            return origin != null ? new Ray(origin.position, origin.forward) : default;
        }

        private Camera GetFallbackCamera()
        {
            return fallbackCamera != null ? fallbackCamera : Camera.main;
        }
    }
}
