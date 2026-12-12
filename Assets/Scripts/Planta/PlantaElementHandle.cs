using System.Collections.Generic;
using UnityEngine;

namespace Planta
{
    /// <summary>
    /// Identidade lógica de um elemento arquitetônico gerado.
    /// Os visuais permanecem como filhos da planta, mas não são parentados
    /// diretamente ao cubo escalado da parede ou do bloco.
    /// </summary>
    public class PlantaElementHandle : MonoBehaviour
    {
        public string elementId;
        public string elementType;
        public string category;
        public PlacementOrientationFlags supportedOrientations;
        public WallData wallData;
        public FloorData floorData;
        public StairData stairData;

        [System.NonSerialized]
        public readonly List<GameObject> visualObjects = new List<GameObject>();

        [System.NonSerialized]
        public readonly List<SurfaceMountedAttachment> attachments = new List<SurfaceMountedAttachment>();

        public void Initialize(string id, string type, string elementCategory, PlacementOrientationFlags orientations)
        {
            elementId = id;
            elementType = type;
            category = elementCategory;
            supportedOrientations = orientations;
        }

        public void RegisterVisual(GameObject visual)
        {
            if (visual != null && !visualObjects.Contains(visual)) visualObjects.Add(visual);
        }

        public void RegisterAttachment(SurfaceMountedAttachment attachment)
        {
            if (attachment != null && !attachments.Contains(attachment)) attachments.Add(attachment);
        }

        public void UnregisterAttachment(SurfaceMountedAttachment attachment)
        {
            attachments.Remove(attachment);
        }
    }
}
