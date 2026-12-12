using UnityEngine;

namespace Planta
{
    /// <summary>
    /// Vínculo de um móvel a uma superfície arquitetônica.
    /// A implementação inicial mantém a referência sem parentear o móvel ao
    /// cubo escalado, evitando distorção de escala.
    /// </summary>
    public class SurfaceMountedAttachment : MonoBehaviour
    {
        public PlantaElementHandle hostElement;
        public PlacementOrientationFlags mountedFace;
        public Vector3 localAnchor;
        public Vector3 localNormal = Vector3.up;

        public void Attach(PlantaElementHandle handle, PlacementOrientationFlags face, Vector3 worldPoint, Vector3 worldNormal)
        {
            Detach();
            hostElement = handle;
            mountedFace = face;

            if (hostElement != null)
            {
                localAnchor = hostElement.transform.InverseTransformPoint(worldPoint);
                localNormal = hostElement.transform.InverseTransformDirection(worldNormal);
                hostElement.RegisterAttachment(this);
            }
        }

        public void Detach()
        {
            if (hostElement != null)
            {
                hostElement.UnregisterAttachment(this);
            }
            hostElement = null;
        }

        private void OnDestroy()
        {
            if (hostElement != null) hostElement.UnregisterAttachment(this);
        }
    }
}
