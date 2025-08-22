using Tools.Pool.enums;
using Unity.Entities;

namespace Tools.Pool.Components
{
    public struct PrefabType : ISharedComponentData
    {
        public EntityType TypeId;
    }
}