using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Jobs;
using Unity.Mathematics;
using Unity.Transforms;

namespace Tools.Separation.Jobs
{
    [BurstCompile]
    public struct ApplyJob : IJobParallelFor
    {
        [ReadOnly] public NativeArray<int> ActiveIndex;
        [ReadOnly] public NativeArray<float3> CorrectedPositions;
        [ReadOnly] public NativeArray<Entity> Entities;
        public EntityCommandBuffer.ParallelWriter ECB;

        public void Execute(int index)
        {
            int entityIndex = ActiveIndex[index];
            Entity entity = Entities[entityIndex];

            ECB.SetComponent(index, entity, new LocalTransform
            {
                Position = CorrectedPositions[index],
                Rotation = quaternion.identity,
                Scale = 1f
            });
        }
    }
}