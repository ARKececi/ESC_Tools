using Unity.Entities;

namespace Tools.Build.Components
{
    public struct SignalBuild : IComponentData
    {
        public Entity Entity;
        public bool IsValid;

    }
}