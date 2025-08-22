using Tools.Pool.enums;
using Unity.Entities;

namespace Tools.Pool.Components
{
    public struct SignalsPool : IBufferElementData
    {
        public Entity Prefab;
        public float Size;
        public bool Build;
        public int Count;
        public EntityType TypeId;
    }
}