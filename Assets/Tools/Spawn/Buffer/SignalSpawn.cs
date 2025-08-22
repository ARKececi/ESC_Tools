using Tools.Pool.enums;
using Unity.Entities;
using Unity.Mathematics;

namespace Tools.Spawn.Buffer
{
    public struct SignalSpawn : IBufferElementData
    {
        public EntityType TypeId;
        public float3 Position;
        public float TotalTime;
        public int TotalCount;

        public float Timer;
        public int SpawnIndex;
    }
}