using System.Runtime.CompilerServices;

namespace STOLON
{
    [Flags]
    public enum TileAttributes
    {
        None = 0,
        Player0Occupied = 1 << 0,
        Player1Occupied = 1 << 1,
        GravDown = 1 << 2,
        GravUp = 1 << 3,
        Solid = 1 << 4,

        Disabled0 = 1 << 5,
        Disabled1 = 1 << 6,

        Unusable = 1 << 10,

        Disabled = Disabled0 | Disabled1,
    }

    public static class TileAttribute
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static TileAttributes GetOccupiedTileAttributeFor(int playerIndex) => playerIndex == 0 ? TileAttributes.Player0Occupied : TileAttributes.Player1Occupied;
    }
}
