using Unity.Collections;
using Unity.Entities;

namespace Tools.Spawn.Buffer
{
    public struct SignalDeSpawn : IComponentData
    {
        public NativeList<Entity> EntityList;
    }
}