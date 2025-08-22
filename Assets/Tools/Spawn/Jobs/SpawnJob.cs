using Tools.Pool.Components;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Jobs;
using Unity.Mathematics;
using Unity.Transforms;

[BurstCompile]
public struct SpawnJob : IJobFor
{
    [ReadOnly] public NativeArray<Entity> PooledEntities;
    [ReadOnly] public NativeArray<float3> SpawnPositions;
    public EntityCommandBuffer.ParallelWriter ECB;

    public void Execute(int index)
    {
        var entity = PooledEntities[index];
        var position = SpawnPositions[index];

        ECB.SetComponent(index, entity, new LocalTransform
        {
            Position = position,
            Rotation = quaternion.identity,
            Scale    = 1f
        });
        ECB.SetComponent(index, entity, new ActiveTag()
        {
            Active = true
        });
    }
}