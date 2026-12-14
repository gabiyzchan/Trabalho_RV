using Planta;
using UnityEngine;

namespace Catalog
{
    /// <summary>
    /// Marca uma estrutura avulsa criada pela aba Construir (parede, pilar, piso...).
    /// Diferente das estruturas de uma planta gerada, estas não têm PlantaElementHandle,
    /// então este marcador permite que o modo Editar as reconheça para trocar a textura.
    /// </summary>
    public class PlacedStructure : MonoBehaviour
    {
        public PlantaElementType elementType;
        public string materialName;
    }
}
