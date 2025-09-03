using Unity.Burst;
using Unity.Burst.Intrinsics;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Rendering;
using Unity.Transforms;

namespace Tools.Build.Jobs
{
    [BurstCompile]
    struct PaintCellsJob : IJobChunk
    {
        [ReadOnly] public NativeArray<int> TargetIndices;
        [ReadOnly] public EntityTypeHandle EntityType;
        [ReadOnly] public BufferLookup<LinkedEntityGroup> LinkedLookup;
        public EntityCommandBuffer.ParallelWriter ECB;

        public void Execute(in ArchetypeChunk chunk, int unfilteredChunkIndex, bool useEnabledMask, in v128 chunkEnabledMask)
        {
            var entities = chunk.GetNativeArray(EntityType);
            

            for (int i = 0; i < chunk.Count; i++)
            {
                if(!TargetIndices.Contains(i)) continue;
                var entity = entities[i];
                var buffer = LinkedLookup[entity];

                var child = buffer[1].Value;

                ECB.SetComponent(unfilteredChunkIndex, child, new URPMaterialPropertyBaseColor
                {
                    Value = new float4(0f, 1f, 0f, 0.5f)
                });
            }

        }
    }
}