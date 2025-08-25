using Tools.Pool.Components;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace Tools.Spawn.Jobs
{
    [BurstCompile]
    public partial struct DespawnJob : IJobEntity
    {
        [ReadOnly] public NativeParallelHashSet<Entity> EntitySet;
        public EntityCommandBuffer ECB;

        private void Execute(Entity entity, ref LocalTransform transform)
        {
            if (!EntitySet.Contains(entity)) return;

            // Soft despawn (isteğe bağlı)
            transform.Position = new float3(-999f, -999f, -999f);
            transform.Rotation = quaternion.identity;
            transform.Scale = 1f;
            
            // ActiveTag'i disable et (sinyal zinciri)
            ECB.SetComponentEnabled<ActiveTag>(entity, false);
        }
    }
}