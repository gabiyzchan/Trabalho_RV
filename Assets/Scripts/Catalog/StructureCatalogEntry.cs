using System;
using Planta;
using UnityEngine;

namespace Catalog
{
    [Serializable]
    public class StructureCatalogEntry
    {
        public string id;
        public string displayName;
        public Sprite previewSprite;
        public PlantaElementType elementType = PlantaElementType.SolidWall;
        public string material = "plaster_white";
        public PlacementOrientationFlags placementSurface = PlacementOrientationFlags.None;
        public float defaultLength = 2f;
        public float defaultWidth = 0.15f;
        public float defaultHeight = 2.8f;
    }
}
