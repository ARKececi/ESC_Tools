using Unity.Mathematics;

namespace Tools.Grid.Utility
{
    public static class GridUtility
    {
        public static int2 ToCell(float3 position, float cellSize = 1.0f)
        {
            return new int2(
                (int)math.floor(position.x / cellSize),
                (int)math.floor(position.y / cellSize)
            );
        }
    }
}