using UnityEngine;

namespace Catalog
{
    /// <summary>
    /// Raycast de mundo usado durante o arraste de móveis e a colocação de plantas.
    /// Atribua o Ray Origin do controller que opera o catálogo. Se ficar vazio,
    /// tenta localizar automaticamente o controle/ray interactor; em último caso
    /// usa a câmera principal.
    ///
    /// Se o raycast físico não acertar nenhum collider, projeta o ponto num plano
    /// horizontal na altura 'groundFallbackY', para que a prévia sempre acompanhe a
    /// mira em vez de ficar parada.
    /// </summary>
    public class CatalogPlacementRay : MonoBehaviour
    {
        public Transform rayOrigin;
        public Camera fallbackCamera;
        public float maxDistance = 30f;
        public LayerMask raycastMask = ~0;

        [Tooltip("Altura usada quando o ray não acerta nenhum collider (chão virtual).")]
        public float groundFallbackY = 0f;

        [Tooltip("Liga logs de diagnóstico no Console para investigar a mira.")]
        public bool debugLog = false;

        private Transform _resolvedOrigin;
        private bool _loggedOnce;

        public bool TryGetHit(out RaycastHit hit)
        {
            Transform origin = ResolveOrigin();
            if (origin == null)
            {
                hit = default;
                if (debugLog && !_loggedOnce)
                {
                    Debug.LogWarning("[CatalogPlacementRay] Sem rayOrigin e sem câmera. Defina o Ray Origin.");
                    _loggedOnce = true;
                }
                return false;
            }

            Ray ray = new Ray(origin.position, origin.forward);

            if (Physics.Raycast(ray, out hit, maxDistance, raycastMask, QueryTriggerInteraction.Ignore))
            {
                return true;
            }

            // Fallback: projeta num plano horizontal na altura do chão virtual.
            Plane ground = new Plane(Vector3.up, new Vector3(0f, groundFallbackY, 0f));
            if (ground.Raycast(ray, out float enter) && enter <= maxDistance * 2f)
            {
                hit = new RaycastHit
                {
                    point = ray.GetPoint(enter),
                    normal = Vector3.up,
                    distance = enter
                };
                return true;
            }

            hit = default;
            return false;
        }

        public Ray GetRay()
        {
            Transform origin = ResolveOrigin();
            return origin != null ? new Ray(origin.position, origin.forward) : default;
        }

        private Transform ResolveOrigin()
        {
            if (rayOrigin != null) return rayOrigin;
            if (_resolvedOrigin != null) return _resolvedOrigin;

            // Tenta localizar um ray interactor (XRI) para usar como origem/direção.
            _resolvedOrigin = FindRayInteractorTransform();
            if (_resolvedOrigin != null)
            {
                if (debugLog) Debug.Log("[CatalogPlacementRay] Ray origin automático: " + _resolvedOrigin.name);
                return _resolvedOrigin;
            }

            Camera cam = fallbackCamera != null ? fallbackCamera : Camera.main;
            _resolvedOrigin = cam != null ? cam.transform : null;
            return _resolvedOrigin;
        }

        private static Transform FindRayInteractorTransform()
        {
            // Procura por um objeto cujo nome sugira um ray interactor da mão direita.
            Transform best = null;
            foreach (var t in FindObjectsByType<Transform>(FindObjectsSortMode.None))
            {
                string n = t.name.ToLowerInvariant();
                bool isRay = n.Contains("ray") && (n.Contains("interactor") || n.Contains("controller"));
                if (!isRay) continue;
                if (n.Contains("right")) return t; // prioriza a mão direita
                if (best == null) best = t;
            }
            return best;
        }
    }
}
