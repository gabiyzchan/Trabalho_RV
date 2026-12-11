using UnityEngine;

namespace Planta
{
    /// <summary>
    /// Marca uma superfície gerada pela planta como válida para posicionamento.
    /// O componente é adicionado aos pisos e patamares, não a paredes ou tetos.
    /// </summary>
    public class PlantaPlacementSurface : MonoBehaviour
    {
        public bool acceptsFurniture = true;
        public bool acceptsBlueprints = true;
    }
}
