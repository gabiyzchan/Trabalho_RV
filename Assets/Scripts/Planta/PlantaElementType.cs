namespace Planta
{
    public enum PlantaElementType
    {
        SolidWall,
        DoorWall,
        WindowWall,
        HalfWall,
        Island,
        GlassWall,
        Column,
        Floor,
        Ceiling,
        Void,
        StraightStair,
        Ramp,
        Landing
    }

    public static class PlantaElementTypeUtility
    {
        public static PlacementOrientationFlags DefaultPlacementSurface(PlantaElementType type)
        {
            switch (type)
            {
                case PlantaElementType.Floor:
                case PlantaElementType.Landing:
                    return PlacementOrientationFlags.Horizontal;
                case PlantaElementType.SolidWall:
                case PlantaElementType.DoorWall:
                case PlantaElementType.WindowWall:
                    return PlacementOrientationFlags.Vertical;
                case PlantaElementType.HalfWall:
                case PlantaElementType.Island:
                case PlantaElementType.Column:
                    return PlacementOrientationFlags.Both;
                default:
                    return PlacementOrientationFlags.None;
            }
        }

        public static PlacementOrientationFlags ParseSurface(string value, PlacementOrientationFlags fallback)
        {
            if (string.IsNullOrEmpty(value)) return fallback;
            switch (value.Trim().ToLowerInvariant())
            {
                case "none": return PlacementOrientationFlags.None;
                case "horizontal": return PlacementOrientationFlags.Horizontal;
                case "vertical": return PlacementOrientationFlags.Vertical;
                case "both": return PlacementOrientationFlags.Both;
                default: return fallback;
            }
        }

        public static string ToJsonSurface(PlacementOrientationFlags flags)
        {
            if (flags == PlacementOrientationFlags.Both) return "both";
            if (flags == PlacementOrientationFlags.Horizontal) return "horizontal";
            if (flags == PlacementOrientationFlags.Vertical) return "vertical";
            return "none";
        }
    }
}
