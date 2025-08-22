using Tools.Pool.enums;
using Unity.Entities;

namespace Tools.Pool.Components
{
    public struct SeparationSetting : IComponentData
    {
        public bool IsBuild;
        public float Size;

    }
}