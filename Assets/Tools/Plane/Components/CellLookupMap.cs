using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

namespace Tools.Plane.Components
{
    public struct CellLookupMap : IComponentData
    {
        public NativeParallelHashMap<float3, int> Map;
    }
}