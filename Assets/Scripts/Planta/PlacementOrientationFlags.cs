using System;

namespace Planta
{
    [Flags]
    public enum PlacementOrientationFlags
    {
        None = 0,
        Horizontal = 1 << 0,
        Vertical = 1 << 1,
        Both = Horizontal | Vertical
    }
}
