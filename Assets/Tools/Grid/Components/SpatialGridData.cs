using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

namespace Tools.Grid.Components
{
    public struct SpatialGridData : IComponentData
    {
        public NativeParallelMultiHashMap<int2, int> Grid;
    }
}