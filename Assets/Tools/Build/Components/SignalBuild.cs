using Unity.Entities;

namespace Tools.Build.Components
{
    public struct SignalBuild : IComponentData
    {
        public int Type;      // Build tipini temsil eder
        public bool First;
        public bool IsValid;
    }
}