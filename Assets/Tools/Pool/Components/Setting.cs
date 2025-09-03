using Tools.Pool.enums;
using Unity.Entities;

namespace Tools.Pool.Components
{
    public struct Setting : ISharedComponentData
    {
        public EntityType Type;
        public float Size;
    }
}